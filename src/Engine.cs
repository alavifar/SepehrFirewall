using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;
using System.Web.Script.Serialization;
using System.Diagnostics;

public partial class Entry {
 public string Name {get;set;}
 [ScriptIgnore] public string DisplayName {
  get{
   foreach(var suffix in new[]{"  •  در حال اجرا","  •  Running"})
    if(Name!=null&&Name.EndsWith(suffix,StringComparison.Ordinal))
     return Name.Substring(0,Name.Length-suffix.Length)+L.T("  •  در حال اجرا");
   return Name;
  }
 }
 public string Target {get;set;}
 public bool Tree {get;set;}
 public bool Block {get;set;}
 public bool AutoReviewed {get;set;}
 public bool IsolatedOnly;
 public bool AutoStrict {get;set;}
 public List<string> Folders=new List<string>();
 public List<string> Services=new List<string>();
 [ScriptIgnore] public string Mode {get{return IsolatedOnly&&Block?App.Words("اجرای جدا","Isolated"):AutoStrict?L.T("خودکار"):Folders.Count+Services.Count+Extras.Count==0?L.T("عادی"):L.T("پیشرفته");}}
 public List<string> Extras = new List<string>();
 public List<string> Known = new List<string>();
 [ScriptIgnore] public string Status {get;set;}
 [ScriptIgnore] public string Tone {get;set;}
 [ScriptIgnore] public string Kind {get{return Tree?L.T("پوشه و زیرپوشه‌ها"):L.T("فایل");}}
 [ScriptIgnore] public int Count {get{return Known.Count;}}
 [ScriptIgnore] public string Warning;
 [ScriptIgnore] public int RestrictedPid;
 public List<string> Unresolved=new List<string>();
 [ScriptIgnore] public HashSet<string> Pending=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 public override string ToString(){return DisplayName+"    —    "+Target;}
}
static class Engine {
 public const string Key=@"SOFTWARE\SepehrPersonalFirewall";
 // Populate reflection metadata before WPF bindings can reorder serialized members.
 public static JavaScriptSerializer Json(){typeof(Entry).GetProperties();typeof(Entry).GetFields();return new JavaScriptSerializer{MaxJsonLength=8000000};}
 public static List<Entry> Read(){
  using(var k=Registry.LocalMachine.OpenSubKey(Key)){
   var items=k==null?new List<Entry>():Json().Deserialize<List<Entry>>((string)k.GetValue("List","[]"));
   foreach(var item in items)item.Pending.UnionWith(item.Unresolved);
   return items;
  }
 }
 public static void Save(List<Entry> rows){
  using(var k=Registry.LocalMachine.CreateSubKey(Key)){k.SetValue("List",Json().Serialize(rows));k.Flush();}
 }
 public static string Self=Process.GetCurrentProcess().MainModule.FileName;
 public static StringComparer CI=StringComparer.OrdinalIgnoreCase;
 static string Norm(string s){return Path.GetFullPath(s).TrimEnd('\\');}
 static bool Under(string s,string p){return CI.Equals(s,p)||s.StartsWith(p+"\\",StringComparison.OrdinalIgnoreCase);}
 public static void Guard(string path,bool tree){
  var s=Norm(path);
  if(s.Length<4||s[1]!=':'||s.Substring(2).Contains(":")||new DriveInfo(s.Substring(0,3)).DriveType!=DriveType.Fixed)throw new Exception(L.T("مسیر باید روی دیسک محلی و خارج از ریشه باشد."));
  if(Under(s,Environment.GetFolderPath(Environment.SpecialFolder.Windows))||Under(Self,s))throw new Exception(L.T("مسیر ویندوز یا خود سپهر قابل انتخاب نیست."));
  if(!tree && !Executable(s))throw new Exception(L.T("فقط فایل اجرایی پشتیبانی می‌شود."));
  if(tree){
   foreach(var id in new[]{Environment.SpecialFolder.ProgramFiles,Environment.SpecialFolder.ProgramFilesX86,Environment.SpecialFolder.UserProfile,Environment.SpecialFolder.LocalApplicationData,Environment.SpecialFolder.ApplicationData,Environment.SpecialFolder.CommonApplicationData,Environment.SpecialFolder.DesktopDirectory,Environment.SpecialFolder.MyDocuments,Environment.SpecialFolder.CommonProgramFiles,Environment.SpecialFolder.CommonProgramFilesX86}){
    var p=Environment.GetFolderPath(id); if(p!=""&&Under(p,s))throw new Exception(L.T("یک زیرپوشهٔ اختصاصی برنامه را انتخاب کنید."));
   }
  }
  for(var p=s;p!=null;p=Path.GetDirectoryName(p))if((File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)throw new Exception(L.T("پیوند یا مسیر ارجاعی باید از مسیر واقعی اضافه شود."));
 }
 static bool Executable(string s){return new[]{".exe",".com",".scr"}.Contains(Path.GetExtension(s),CI);}
 internal static string ServicePath(string id){
  if(string.IsNullOrWhiteSpace(id)||id.Contains("\\"))throw new Exception(L.T("شناسهٔ سرویس نامعتبر است."));
  using(var k=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\"+id)){
   if(k==null||((int)k.GetValue("Type",0)&0x30)==0)throw new Exception(L.T("سرویس در دسترس نیست."));
   var p=App.ServiceExe(k.GetValue("ImagePath") as string);
   if(p==null)throw new Exception(L.T("مسیر اجرایی سرویس تشخیص داده نشد."));
   Guard(p,false);return p;
  }
 }
 public static void Scan(Entry e){
  e.Issues.Clear();e.Replacement=null;
  var errors=new List<string>();
  var combined=new HashSet<string>(e.Block?e.Known:new List<string>(),CI);
  foreach(string id in e.Services){
   try{combined.Add(ServicePath(id));}catch(Exception ex){e.Record(Entry.Problem.Service,id);errors.Add(id+" • "+ex.Message);}
  }
  foreach(string folder in e.Folders){
   var extra=new Entry{Tree=true,Target=folder};
   ScanOne(extra);e.Issues.AddRange(extra.Issues);
   combined.UnionWith(extra.Known);
   if(extra.Warning!=null)errors.Add(folder+" • "+extra.Warning);
  }
  ScanOne(e);
  if(e.Warning!=null)errors.Add(e.Warning);
  combined.UnionWith(e.Known);
  e.Known=combined.OrderBy(p=>p,CI).ToList();
  e.Warning=errors.Count==0?null:string.Join("\n",errors);
 }
 static void ScanOne(Entry e){
  var files=new HashSet<string>(CI);
  e.Warning=null;
  foreach(var extra in e.Extras){
   try{Guard(extra,false);files.Add(extra);}
   catch{e.Record(Entry.Problem.Extra,extra);e.Warning=L.T("مسیر همراه قابل بررسی نیست. ")+extra;}
  }
  try{
   Guard(e.Target,e.Tree);
   if(!e.Tree){if(!File.Exists(e.Target))throw new Exception(L.T("فایل پیدا نشد."));files.Add(e.Target);}
   else{
    var stack=new Stack<string>(); stack.Push(e.Target); int n=0,skip=0;
    while(stack.Count>0){
     if(++n>5000||files.Count>1000)throw new Exception(L.T("پوشه بسیار بزرگ است. محدوده را کوچک کنید."));
     var dir=stack.Pop();
     try{
      foreach(var f in Directory.EnumerateFileSystemEntries(dir)){
       FileAttributes a;
       try{a=File.GetAttributes(f);}catch(Exception){e.Record(Entry.Problem.Access,f);skip++;continue;}
       if((a&FileAttributes.ReparsePoint)!=0){e.Record(Entry.Problem.Link,f);skip++;continue;}
       if((a&FileAttributes.Directory)!=0)stack.Push(f);
       else if(Executable(f))files.Add(f);
      }
     }catch(Exception){e.Record(Entry.Problem.Access,dir);skip++;}
    }
    if(skip>0)e.Warning=skip+L.T(" مسیر خوانده نشد یا پیوند بود.");
    if(files.Count>1000)throw new Exception(L.T("بیش از هزار فایل، پوشهٔ کوچک‌تری انتخاب کنید."));
   }
   e.Known=files.OrderBy(x=>x,CI).ToList();
   if(e.Count==0&&e.Folders.Count+e.Services.Count==0){e.Record(Entry.Problem.Empty,e.Target);e.Warning=L.T("فایل اجرایی یافت نشد.");}
  }catch(Exception x){
   var kind=x is UnauthorizedAccessException?Entry.Problem.Access:
    x.Message==L.T("پوشه بسیار بزرگ است. محدوده را کوچک کنید.")||x.Message==L.T("بیش از هزار فایل، پوشهٔ کوچک‌تری انتخاب کنید.")?Entry.Problem.Limit:Entry.Problem.Path;
   e.Record(kind,e.Target);
   e.Warning=x is FileNotFoundException||x is DirectoryNotFoundException?L.T("فایل پیدا نشد."):x.Message;e.Known=files.Take(1000).ToList();
  }
 }
 public static List<Entry> Catalog(){
  var map=new Dictionary<string,Entry>(CI);
  foreach(var h in new[]{RegistryHive.LocalMachine,RegistryHive.CurrentUser})
  foreach(var v in new[]{RegistryView.Registry64,RegistryView.Registry32})
  using(var b=RegistryKey.OpenBaseKey(h,v))
  using(var r=b.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall")){
   if(r==null)continue;
   foreach(var id in r.GetSubKeyNames())try{
    using(var k=r.OpenSubKey(id)){
     var name=Convert.ToString(k.GetValue("DisplayName")).Trim();
     if(name==""||Convert.ToString(k.GetValue("SystemComponent"))=="1")continue;
     var p=Convert.ToString(k.GetValue("InstallLocation")).Trim(' ','"');
     var icon=Convert.ToString(k.GetValue("DisplayIcon")).Trim();
     int end=icon.IndexOf(".exe",StringComparison.OrdinalIgnoreCase);
     if(end>=0)icon=icon.Substring(0,end+4).Trim('"',' ');
     if(!Local(p)||!Directory.Exists(p))p=Local(icon)&&File.Exists(icon)&&end>=0?Path.GetDirectoryName(icon):"";
     if(p!="")p=Norm(p);
     map[name+"|"+p]=new Entry{Name=name,Target=p,Tree=true};
    }
   }catch{}
  }
  foreach(var proc in Process.GetProcesses())using(proc)try{
   var p=proc.MainModule.FileName;
   if(Local(p)&&!Under(p,Environment.GetFolderPath(Environment.SpecialFolder.Windows)))
    map["#"+p]=new Entry{Name=proc.ProcessName+L.T("  •  در حال اجرا"),Target=p};
  }catch{}
  return map.Values.OrderBy(e=>e.Name).ToList();
 }
 static bool Local(string p){return p.Length>3&&p[1]==':'&&p[2]=='\\'&&new DriveInfo(p.Substring(0,3)).DriveType==DriveType.Fixed;}
 internal static string RulePrefix{get{return Prefix;}}
 static string Prefix="Sepehr.PFW.1.";
 public static string Id(string path,int direction){
  using(var sha=SHA256.Create())return Prefix+direction+"."+BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(path.ToUpperInvariant()))).Replace("-","");
 }
 static dynamic Com(string s){return Activator.CreateInstance(Type.GetTypeFromProgID("HNetCfg."+s,true));}
 static bool Matches(dynamic r,string p,int d){
  return r.Enabled && r.Action==0 && r.Direction==d && (r.Profiles&7)==7 && r.Protocol==256 &&
   CI.Equals((string)r.ApplicationName,p) && r.LocalAddresses=="*" && r.RemoteAddresses=="*" &&
   string.IsNullOrEmpty((string)r.ServiceName) && string.Equals((string)r.InterfaceTypes,"All",StringComparison.OrdinalIgnoreCase) && r.Interfaces==null;
 }
 public static Dictionary<string,Tuple<string,int>> Plan(List<Entry> rows){
  var wanted=new Dictionary<string,Tuple<string,int>>();
  foreach(var path in rows.Where(x=>x.Block).SelectMany(x=>x.Known).Distinct(CI))
   foreach(int d in new[]{2,1})wanted[Id(path,d)]=Tuple.Create(path,d);
  return wanted;
 }
 public static void SetTestNamespace(){Prefix="Sepehr.Integration."+Guid.NewGuid().ToString("N")+".";}
 public static void Check(){
   dynamic policy=Com("FwPolicy2");
   bool enabled=policy.FirewallEnabled[1] && policy.FirewallEnabled[2] && policy.FirewallEnabled[4];
   int n=0;foreach(dynamic r in policy.Rules){string key=r.Name;if(key!=null)n++;}
   var active=EffectivePolicy.Load(Prefix);Console.Error.WriteLine("Active "+active.Profiles+" rules "+active.Rules.Length+" default "+active.DefaultBlock);
   var choices=new Dictionary<string,string>(CI);var warnings=new List<string>();
   App.Candidates(new Entry(),choices,warnings);
   Console.Error.WriteLine("Services "+choices.Count+" Warnings "+warnings.Count);
   dynamic test=Com("FWRule");test.Description="Sepehr - "+Release.Probe;test.Name="Sepehr check";test.ApplicationName=Self;test.Protocol=256;test.Direction=2;test.Profiles=Int32.MaxValue;test.Action=0;test.Enabled=true;
   Console.Error.WriteLine("Profiles "+enabled+" Rules "+n+" Catalog "+Catalog().Count+" Match "+Matches(test,Self,2)+" Addresses "+test.LocalAddresses+" "+test.RemoteAddresses+" Interfaces "+test.InterfaceTypes);
 }
 public static string Sync(List<Entry> rows,bool preview,bool integration=false,bool staging=false){
  string before=Json().Serialize(rows);
  if(!staging)foreach(var e in rows)Scan(e);
  if(!preview&&!integration&&!staging&&before!=Json().Serialize(rows))Save(rows);
  var wanted=Plan(rows);
  var valid=new HashSet<string>();
  var owned=new HashSet<string>();
  string issue=null;
  if(!preview){
   dynamic policy=Com("FwPolicy2");
   if(policy.LocalPolicyModifyState!=0||!policy.FirewallEnabled[1]||!policy.FirewallEnabled[2]||!policy.FirewallEnabled[4])issue=L.T("دیوارهٔ آتش خاموش است یا سیاست ویندوز محدودیت دارد.");
   dynamic rules=policy.Rules;
   foreach(dynamic r in rules){
    string name=r.Name;
    if(name==null||!name.StartsWith(Prefix,StringComparison.Ordinal))continue;
    if(name.Length!=Prefix.Length+66 || !((string)r.Description??"").StartsWith("Sepehr - ",StringComparison.Ordinal))continue;
    if(!owned.Add(name)){issue=L.T("قوانین هم‌نام یافت شدند. تطبیق مؤثر را بررسی کنید.");continue;}
    Tuple<string,int> pair;
    if(wanted.TryGetValue(name,out pair)&&Matches(r,pair.Item1,pair.Item2))valid.Add(name);
   }
   if(staging&&(issue!=null||owned.Intersect(wanted.Keys).Except(valid).Any()))
    return issue??App.Words("یک قانون قبلی ناسازگار است. ابتدا تطبیق را بررسی کنید.","A previous rule conflicts. Verify rules first.");
   foreach(var kv in wanted){
    if(valid.Contains(kv.Key))continue;
    var path=kv.Value.Item1;int d=kv.Value.Item2;
    try{
     if(owned.Contains(kv.Key))rules.Remove(kv.Key);
     dynamic r=Com("FWRule");r.Name=kv.Key;r.Description="Sepehr - v"+Release.Number+" - "+Path.GetFileName(path);
     r.ApplicationName=path;r.Protocol=256;r.Direction=d;r.Profiles=Int32.MaxValue;r.Action=0;r.Enabled=true;
     rules.Add(r);
     if(!Matches(rules.Item(kv.Key),path,d))throw new Exception(L.T("مشخصات قانون با درخواست یکسان نیست."));
     valid.Add(kv.Key);
    }catch(Exception ex){if(integration)throw; if(issue==null)issue=path+" • "+ex.Message;}
   }
   if(!integration){
    var autoError=Automatic.Apply(rows,false,staging);
    if(autoError!=null)issue=(issue==null?"":issue+"\n")+autoError;
   }
   var obsolete=staging?new HashSet<string>():new HashSet<string>(owned.Except(wanted.Keys));
   foreach(var name in obsolete)try{rules.Remove(name);}catch(Exception ex){issue=ex.Message;}
   if(obsolete.Count>0)foreach(dynamic rule in rules)if(obsolete.Contains((string)rule.Name))issue=L.T("حذف برخی قوانین تأیید نشد.");
  }
  foreach(var e in rows){
   int covered=e.Known.Count(p=>wanted.ContainsKey(Id(p,2)));
   bool bad=issue!=null||e.Warning!=null||preview;
   e.Status=preview?L.T("پیش‌نمایش"):issue!=null?L.T("تأیید نشد"):e.Warning!=null?L.T("بررسی ناقص"):e.Block?(e.AutoStrict?L.T("قطع و منع فرزند"):L.T("ثبت محلی")):covered>0?L.T("هم‌پوشانی"):L.T("بدون قانون سپهر");
   e.Tone=bad?"#BA5217":e.Block?"#04796A":covered>0?"#BA5217":"#475C77";
  }
  return issue??(rows.Any(e=>e.Warning!=null)?L.T("برخی مسیرها کامل بررسی نشدند. جزئیات ردیف را ببینید."):null);
 }
}
