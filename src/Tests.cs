using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
static class Tests {
 static void Check(bool ok){if(!ok)throw new Exception(L.T("آزمون ناموفق"));}
 public static int Probe(){
  using(var tcp=new System.Net.Sockets.TcpClient()){
   try{var task=tcp.ConnectAsync("github.com",443);return task.Wait(4000)&&tcp.Connected?0:2;}
   catch(Exception ex){var err=ex.GetBaseException() as System.Net.Sockets.SocketException;return err!=null&&err.SocketErrorCode==System.Net.Sockets.SocketError.AccessDenied?3:2;}
  }
 }
 public static int Integration(){
  if(!new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent()).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator))return 10;
  if(Path.GetFileName(Engine.Self)!=Release.Probe)return 11;
  Engine.SetTestNamespace();
  var dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(dir);
  var e=new Entry{Target=dir,Tree=true,Block=true};
  e.Extras.Add(Engine.Self);
  var items=new List<Entry>{e};
  Engine.Self=Path.Combine(Path.GetDirectoryName(Engine.Self),Release.FileName);
  int result=0;
  try{
   if(Probe()!=0&&Probe()!=0)return 12;
   string error=Engine.Sync(items,false,true);
   if(error!=null||e.Count!=1){Console.Error.WriteLine(error+" "+e.Warning+" "+e.Count);result=e.Count==0?17:13;}
   else if(Probe()!=3)result=14;
   else if(EffectivePolicy.Load(Engine.RulePrefix).Compare(Engine.Plan(items)).Count!=0)result=18;
  }finally{
   items.Clear();
   if(Engine.Sync(items,false,true)!=null)result=15;
   Directory.Delete(dir);
  }
  if(result==0&&Probe()!=0)result=16;
  if(result==0&&EffectivePolicy.Load(Engine.RulePrefix).Rules.Length!=0)result=19;
  return result;
 }
 public static void Run(){
  Check(new Entry{Name="Sample  •  در حال اجرا"}.DisplayName==(L.English?"Sample  •  Running":"Sample  •  در حال اجرا"));
  Check(L.Message(L.English?"12:00   •   ثبت محلی":"12:00   •   Local rules")=="12:00   •   "+L.T("ثبت محلی"));
  var root=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(Path.Combine(root,"Help"));
  var a=Path.Combine(root,"main.exe");var b=Path.Combine(root,@"Help\updater.EXE");
  var c=Path.Combine(root,"new.exe");var d=Path.Combine(root,"note.txt");
  try{
   foreach(string p in new[]{a,b,d})File.WriteAllText(p,"");
   var one=new Entry{Target=root,Tree=true,Block=true};var two=new Entry{Target=a,Block=true};
   var rows=new List<Entry>{one,two};Engine.Sync(rows,true);
   Check(one.Count==2&&two.Count==1&&Engine.Plan(rows).Count==4);
   var v1=Path.Combine(root,"app-1.0.0");
   var v2=Path.Combine(root,"app-2.0.0");
   var first=Path.Combine(v1,"tool.exe");var second=Path.Combine(v2,"tool.exe");
   Directory.CreateDirectory(v2);
   try{
    File.WriteAllText(second,"");
    var source=new Entry{Name="Test",Target=v1,Tree=true,Block=true,AutoStrict=true,AutoReviewed=true,CustomIcon=first};
    source.Extras.AddRange(new[]{first,a});source.Folders.Add(Path.Combine(root,"Help"));
    source.Known.AddRange(new[]{first,a,b});source.Pending.Add(first);
    var move=new Dictionary<string,string>(Engine.CI){{v1,v2}};
    Check(PathRepair.Find(v1,true,new Entry[0]).Single()==v2);
    Check(PathRepair.Find(first,false,new[]{new Entry{Target=second}}).Single()==second);
    Check(PathRepair.Map(v1+"1",move)==v1+"1");
    Func<Entry> scan=()=>PathRepair.Prepare(source,move,rows);
    var next=scan();
    Check(next.Target==v2&&next.Block&&next.AutoStrict&&next.AutoReviewed&&next.Tree&&next.CustomIcon==second);
    Check(next.Extras.SequenceEqual(new[]{second,a})&&next.Pending.Contains(second)&&next.Folders.SequenceEqual(source.Folders));
    Check(Engine.Plan(new List<Entry>{next,two}).Count==6&&next.Known.Contains(second)&&!next.Known.Contains(first));
    Check(source.Target==v1&&source.Known.Contains(first)&&source.Extras.Contains(first));
    bool duplicate=false;
    try{PathRepair.Prepare(source,move,new[]{next});}catch(Exception){duplicate=true;}Check(duplicate);
    int commits=0,checks=0;
    PathRepair.Commit(next,scan,x=>checks++,x=>{Check(checks==1);commits++;});
    try{PathRepair.Commit(next,scan,x=>{throw new IOException();},x=>commits++);}catch(IOException){}
    try{PathRepair.Commit(next,scan,x=>File.WriteAllText(Path.Combine(v2,"extra.exe"),""),x=>commits++);}catch(Exception){}
    Check(commits==1);
    var free=new Entry{Target=first};
    var fixedFile=PathRepair.Prepare(free,new Dictionary<string,string>{{first,second}},rows);
    Check(!fixedFile.Block&&fixedFile.Target==second&&Engine.Plan(new List<Entry>{fixedFile}).Count==0);
   }finally{File.Delete(second);File.Delete(Path.Combine(v2,"extra.exe"));Directory.Delete(v2);}
   var review=new Entry{Target=a,Known=new List<string>{a}};
   var candidates=new Dictionary<string,string>{{"self",a},{"helper",b},{"other",Path.Combine(Path.GetTempPath(),"outside.exe")}};
   Check(ServiceReview.Find(review,candidates).Single().Key=="helper"&&review.Services.Count==0);
   review.Services.Add("HELPER");
   Check(ServiceReview.Find(review,candidates).Count==0);
   int interval;
   Check(Preferences.Seconds("۱۲",out interval)&&interval==12&&!Preferences.Seconds("4",out interval)&&!Preferences.Seconds("3601",out interval));
   Check(Preferences.Decode("bad").ScanSeconds==30&&Preferences.Decode("{\"ScanSeconds\":12}").ScanSeconds==12);
   var gone=new Entry{Target=Path.Combine(root,"absent"),Tree=true,Name="Example",Status=L.T("بررسی ناقص")};
   Engine.Scan(gone);gone.RefreshIcon();
   Check(gone.Incomplete&&gone.RepairMessage().Contains(gone.Target)&&gone.AppIcon.IsFrozen&&gone.AppIcon!=IconArt.Default(true));
   var package=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"WindowsApps",@"Sample_1.2.3.4_x64__publisher\app");
   var old=new Entry{Target=package,Tree=true,Name="Example"};
   string newer=Path.Combine(package.Replace("1.2.3.4","1.2.3.5"),"Example.exe");
   old.FindRunningCopy(new[]{newer.Replace("publisher","other"),newer});
   Check(old.Replacement==newer&&old.Target==package);
   old.FindRunningCopy(new[]{newer.Replace("publisher","other")});Check(old.Replacement==null);
   var resolved=new Entry{Target=c,Block=false,Status=L.T("بررسی ناقص")};
   Engine.Scan(resolved);Check(resolved.Incomplete);
   File.WriteAllText(c,"");Engine.Scan(resolved);Check(!resolved.Incomplete&&resolved.Issues.Count==0);File.Delete(c);
   string beforeIcons=Engine.Json().Serialize(rows);
   Check(one.PrimaryIconFile()==a&&two.PrimaryIconFile()==a);
   two.RefreshIcon();Check(two.AppIcon==IconArt.Default(false));
   var missing=new Entry{Tree=true,Target=Path.Combine(root,"Help"),Known=new List<string>{a,b}};
   Check(missing.PrimaryIconFile()==b);
   missing.RefreshIcon();Check(missing.AppIcon==IconArt.Default(true));
   File.Copy(Engine.Self,a,true);
   gone.CustomIcon=a;gone.RefreshIcon();Check(gone.AppIcon is System.Windows.Media.Imaging.BitmapSource);
   var fallback=new Entry{Name="Another",Target=root,Tree=true,Known=new List<string>{a,c}};
   File.WriteAllText(c,"");fallback.Name="new";fallback.RefreshIcon();
   Check(fallback.AppIcon is System.Windows.Media.Imaging.BitmapSource);
   File.Delete(c);
   one.RefreshIcon();two.RefreshIcon();
   Check(one.AppIcon is System.Windows.Media.Imaging.BitmapSource&&one.AppIcon.IsFrozen);
   Check(two.AppIcon is System.Windows.Media.Imaging.BitmapSource&&two.AppIcon.IsFrozen);
   File.Copy(a,b,true);
   missing.RefreshIcon();Check(missing.AppIcon is System.Windows.Media.Imaging.BitmapSource);
   File.WriteAllText(b,"");
   var original=two.AppIcon;two.RefreshIcon();Check(two.AppIcon==original);
   Check(beforeIcons==Engine.Json().Serialize(rows));
   File.WriteAllText(a,"");
   string linked;
   var linkId=App.LinkKey(one,a);
   Check(App.ResolveLink(rows,linkId,out linked)==null);
   one.AutoStrict=true;
   Check(App.ResolveLink(rows,linkId,out linked)==one&&linked==a);
   one.IsolatedOnly=true;
   Check(Engine.Json().Deserialize<Entry>(Engine.Json().Serialize(one)).IsolatedOnly);
   Check(!Engine.Json().Deserialize<Entry>("{\"Block\":true}").IsolatedOnly);
   Check(App.IsolatedTarget(rows,linkId,out linked)==one&&linked==a&&App.ResolveLink(rows,linkId,out linked)==null);
   bool rejected=false;
   try{App.RejectHostLaunch(rows,a);}catch(InvalidOperationException){rejected=true;}
   Check(rejected);
   one.IsolatedOnly=false;
   Check(App.IsolatedTarget(rows,linkId,out linked)==null);
   Check(App.ResolveLink(rows,App.LinkKey(one,c),out linked)==null);
   Check(App.ResolveLink(rows,App.LinkKey(two,a),out linked)==null);
   one.Block=false;Check(App.ResolveLink(rows,linkId,out linked)==null);
   one.Block=true;one.AutoStrict=false;
   var fake=new Dictionary<uint,Tuple<uint,string,string>>{
    {1,Tuple.Create(0u,a,"10")},{2,Tuple.Create(1u,b,"12")},{3,Tuple.Create(2u,c,"14")},{4,Tuple.Create(1u,d,"01")}};
   Check(new HashSet<string>(App.ChildPaths(fake,new[]{a})).SetEquals(new[]{b,c}));
   var wifi=new AdapterAddress{Index=6,Physical=true,Gateway=true};
   var tunnel=new AdapterAddress{Index=42,Physical=false,Gateway=true};
   Check(App.LocalAddress(new[]{tunnel,wifi},42)==wifi&&App.LocalAddress(new[]{tunnel},42)==null);
   var sampleRow=new Entry{AutoStrict=true,Block=true};sampleRow.Known.Add(a);
   Check(Automatic.Targets(new[]{sampleRow,sampleRow}).Count==1);
   sampleRow.Block=false;Check(Automatic.Targets(new[]{sampleRow}).Count==0);
   var attached=new Entry{Target=a,Block=true};attached.Folders.Add(Path.GetDirectoryName(b));
   Engine.Scan(attached);
   Check(attached.Mode==L.T("پیشرفته")&&attached.Known.Contains(b)&&attached.Count==2);
   Check(App.Roots(new[]{one,attached,attached}).Count()==2);
   var wanted=Engine.Plan(rows);
   var effective=new EffectivePolicy{Profiles=true,Rules=wanted.Select(pair=>new EffectiveRule{OK=true,Id=pair.Key,Path=pair.Value.Item1,Direction=pair.Value.Item2==1?"Inbound":"Outbound"}).ToArray()};
   Check(effective.Compare(wanted).Count==0);
   App.RequireReady(one,a,effective,wanted);
   Check(App.AllowedTarget(one,b)&&App.AllowedTarget(two,a)&&!App.AllowedTarget(two,b));
   Check(!App.AllowedTarget(one,root+"more\\file.exe")&&!App.AllowedTarget(one,Path.Combine(root,@"..\other.exe")));
   Check(!App.AllowedTarget(new Entry{Target=a},a));
   Check(Strict.Profile(a)==Strict.Profile(a.ToUpperInvariant())&&Strict.Profile(a)!=Strict.Profile(b));
   effective.Profiles=false;
   bool stopped=false;
   try{App.RequireReady(one,a,effective,wanted);}catch{stopped=true;}
   Check(stopped);effective.Profiles=true;
   one.Pending.Add(c);stopped=false;
   try{App.RequireReady(one,a,effective,wanted);}catch{stopped=true;}
   Check(stopped);one.Pending.Clear();
   effective.Rules[0].OK=false;
   effective.Rules[1].Path=c;
   effective.Rules[2].Id="unknown";
   effective.Rules[3].Direction="wrong";
   Check(effective.Compare(wanted).Count==5);
   using(var watch=new FileSystemWatcher(root))
   using(var evt=new System.Threading.ManualResetEvent(false)){
    watch.Created+=(sender,args)=>{if(args.FullPath==c)evt.Set();};watch.EnableRaisingEvents=true;
    File.WriteAllText(c,"");Check(evt.WaitOne(4000));
   }
   Engine.Sync(rows,true);Check(Engine.Plan(rows).Count==6);
   File.Delete(b);Engine.Sync(rows,true);Check(Engine.Plan(rows).Count==6);
   Engine.Scan(attached);Check(attached.Known.Contains(b)&&attached.Warning!=null);
   attached.Block=false;Engine.Scan(attached);Check(!attached.Known.Contains(b));
   attached.Services.Add("Invalid\\Service");Engine.Scan(attached);Check(attached.Warning!=null);
   one.Block=false;Engine.Sync(rows,true);Check(Engine.Plan(rows).Count==2);
   Check(Engine.Id(a,1)==Engine.Id(a.ToUpperInvariant(),1)&&Engine.Id(a,1)!=Engine.Id(a,2));
   two.Block=false;Check(Engine.Plan(rows).Count==0);
   var bad=new Entry{Target=Environment.SystemDirectory,Tree=true};Engine.Scan(bad);Check(bad.Warning!=null&&bad.Count==0);
   Check(Engine.Json().Deserialize<List<Entry>>(Engine.Json().Serialize(rows))[0].Count==2);
   var external=new Entry{Target=a,Block=true};
   external.Extras.Add(c);
   var grouped=new List<Entry>{external};
   Engine.Sync(grouped,true);
   Check(Engine.Plan(grouped).Count==4 && external.Known.Contains(c));
   var backed=Engine.Json().Deserialize<List<Entry>>(Engine.Json().Serialize(grouped));
   Check(backed[0].Extras[0]==c);
   Check(Engine.Json().Deserialize<Entry>("{}").Extras.Count==0);
   external.Block=false;Engine.Sync(grouped,true);Check(Engine.Plan(grouped).Count==0);
   Check(App.ServiceExe("\"C:\\Apps\\Demo 2\\worker.exe\" -s")==@"C:\Apps\Demo 2\worker.exe");
   Check(App.ServiceExe(@"C:\Tools\service.exe -k")==@"C:\Tools\service.exe");
   Check(App.ServiceExe(@"\\server\share\worker.exe")==null);
   var xml=App.SandboxConfig(@"C:\Test & Foo\demo & app.exe",new string('A',64));
   var parsed=System.Xml.Linq.XElement.Parse(xml.ToString());
   Check(System.Xml.Linq.XNode.DeepEquals(parsed,xml));
   foreach(string key in new[]{"Networking","ClipboardRedirection","PrinterRedirection","AudioInput","VideoInput","vGPU"})Check(parsed.Element(key).Value=="Disable");
   Check(parsed.Element("ProtectedClient").Value=="Enable");
   var folder=parsed.Element("MappedFolders").Element("MappedFolder");
   Check(folder.Element("ReadOnly").Value=="true" && folder.Element("HostFolder").Value==@"C:\Test & Foo");
   var command=parsed.Element("LogonCommand").Element("Command").Value;
   var script=System.Text.Encoding.Unicode.GetString(Convert.FromBase64String(command.Substring(command.LastIndexOf(' ')+1)));
   Check(!L.English||!System.Text.RegularExpressions.Regex.IsMatch(script,@"[\u0600-\u06ff]"));
   Check(script.Contains(new string('A',64))&&!script.Contains("__DIGEST__")&&!script.Contains("__FILENAME__") && script.LastIndexOf("Assert-Offline")<script.IndexOf("[Diagnostics.Process]::Start") && script.Contains("Assert-Offline"));
   Console.WriteLine(L.T("آزمون‌ها موفق بودند"));
  }finally{
   foreach(var p in new[]{a,b,c,d})File.Delete(p);
   Directory.Delete(Path.Combine(root,"Help"));Directory.Delete(root);
  }
 }
}
