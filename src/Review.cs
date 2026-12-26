using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Reflection;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

public class EffectiveRule{
 public string Id,Path,Direction;
 public bool OK;
}
public class EffectivePolicy{
 public bool Profiles;
 public int DefaultBlock;
 public EffectiveRule[] Rules;
 public static EffectivePolicy Load(string prefix){
  string script;
  using(var sr=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("Active.ps1")))
   script=sr.ReadToEnd().Replace("__PREFIX__",prefix);
  var start=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe"),
   "-NoLogo -NoProfile -NonInteractive -EncodedCommand "+Convert.ToBase64String(Encoding.Unicode.GetBytes(script))){
    WorkingDirectory=Environment.SystemDirectory,UseShellExecute=false,CreateNoWindow=true,
    StandardOutputEncoding=Encoding.UTF8,RedirectStandardOutput=true,RedirectStandardError=true};
  using(var p=Process.Start(start)){
   var data=p.StandardOutput.ReadToEndAsync();var err=p.StandardError.ReadToEndAsync();
   if(!p.WaitForExit(120000)){p.Kill();throw new Exception(L.T("مهلت خواندن قوانین مؤثر تمام شد."));}
   if(p.ExitCode!=0||string.IsNullOrWhiteSpace(data.Result))throw new Exception(L.T("خواندن قوانین مؤثر ویندوز ممکن نشد. وضعیت تأیید نشده است."));
   var policy=Engine.Json().Deserialize<EffectivePolicy>(data.Result);
   if(policy==null||policy.Rules==null)throw new Exception(L.T("پاسخ ویندوز ناقص است."));
   return policy;
  }
 }
 public List<string> Compare(Dictionary<string,Tuple<string,int>> plan){
  var errors=new List<string>();
  if(!Profiles)errors.Add(L.T("یک نمایه خاموش است یا اجازهٔ اعمال قواعد محلی ندارد."));
  var byId=Rules.ToLookup(x=>x.Id,Engine.CI);
  foreach(var pair in plan){
   var found=byId[pair.Key].ToList();
   var expected=pair.Value;
   if(found.Count!=1||!found[0].OK||!Engine.CI.Equals(expected.Item1,found[0].Path)||found[0].Direction!=(expected.Item2==1?"Inbound":"Outbound"))
    errors.Add((expected.Item2==1?L.T("ورودی"):L.T("خروجی"))+L.T(" تأیید نشد    ")+expected.Item1);
  }
  foreach(var r in Rules)if(!plan.ContainsKey(r.Id))errors.Add(L.T("قانون اضافی    ")+r.Path);
  return errors;
 }
}
partial class App {
 readonly Dictionary<string,FileSystemWatcher> watches=new Dictionary<string,FileSystemWatcher>(Engine.CI);
 readonly DispatcherTimer changes=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(400)};
 bool ended;
 void Notice(object sender,FileSystemEventArgs args){
  w.Dispatcher.BeginInvoke(new Action(()=>{if(!ended&&!changes.IsEnabled)changes.Start();}));
 }
 void MonitorInit(){
  changes.Tick+=delegate{if(busy||!w.IsEnabled)return;changes.Stop();Sync(false);};
  w.Closed+=delegate{ended=true;changes.Stop();tick.Stop();foreach(var watcher in watches.Values)watcher.Dispose();};
 }
 internal static IEnumerable<string> Roots(IEnumerable<Entry> entries){
  return entries.Where(e=>e.Block).SelectMany(e=>e.Tree?e.Folders.Concat(new[]{e.Target}):e.Folders).Distinct(Engine.CI);
 }
 bool UpdateWatch(){
  var wanted=new HashSet<string>(Roots(rows),Engine.CI);
  foreach(var key in watches.Keys.ToList())if(!wanted.Contains(key)||!Directory.Exists(key)||!watches[key].EnableRaisingEvents){
   watches[key].Dispose();watches.Remove(key);
  }
  bool healthy=true;
  foreach(var dir in wanted){
   if(watches.ContainsKey(dir))continue;
   FileSystemWatcher fs=null;
   try{
    Engine.Guard(dir,true);
    fs=new FileSystemWatcher(dir){IncludeSubdirectories=true,NotifyFilter=NotifyFilters.FileName|NotifyFilters.DirectoryName};
    fs.Created+=Notice;fs.Renamed+=Notice;fs.Deleted+=Notice;
    fs.Error+=delegate{w.Dispatcher.BeginInvoke(new Action(()=>{if(!ended&&watches.ContainsKey(dir)){watches[dir].Dispose();watches.Remove(dir);changes.Start();}}));};
    fs.EnableRaisingEvents=true;watches.Add(dir,fs);
   }catch{if(fs!=null)fs.Dispose();healthy=false;}
  }
  return healthy;
 }
 async void Verify(){
  if(busy)return;
  busy=true;Get<Grid>("PanelBody").IsEnabled=false;
  Text("Log").Text=L.T("در حال خواندن سیاست مؤثر ویندوز و مقایسهٔ هر دو جهت…");
  string summary=L.T("بررسی کامل نشد.");
  bool passed=false;
  try{
   var plan=Engine.Plan(rows);
   var policy=await Task.Run(()=>EffectivePolicy.Load(Engine.RulePrefix));
   var errors=policy.Compare(plan);
   var autoError=await Task.Run(()=>Automatic.Apply(rows,true));
   if(autoError!=null)errors.Add(autoError);
   foreach(var row in rows.Where(r=>r.Block&&r.Warning!=null))errors.Add(row.DisplayName+" • "+row.Warning);
   foreach(var row in rows.Where(r=>r.Block&&r.Pending.Count!=0))errors.Add(row.DisplayName+L.T(" • فرزند بدون قانون سپهر مشاهده شده است."));
   var services=await Task.Run(()=>ServiceReview.Read());
   var covered=new HashSet<string>(rows.Where(x=>x.Block).SelectMany(x=>x.Known),Engine.CI);
   foreach(var row in rows.Where(x=>x.Block)){
    var pending=ServiceReview.Find(row,services).Where(pair=>!covered.Contains(pair.Value)).ToDictionary(pair=>pair.Key,pair=>pair.Value);
    if(pending.Count>0)errors.Add(row.DisplayName+Words(" • سرویس احتمالی بدون قانون. در حالت پیشرفته بررسی کنید."," • Possible service without rules. Review in Advanced.")+"\n"+ServiceReview.Describe(pending));
   }
   passed=errors.Count==0;
   summary=passed?(plan.Count==0?L.T("سپهر قانون مسدودسازی فعالی ندارد."):L.T("قوانین ورودی و خروجی با سیاست مؤثر ویندوز تطبیق دارند.")):L.T("تطبیق کامل نیست. موارد نیازمند بررسی را ببینید.");
   var desc=summary+L.T("\n\nمسیرهای درخواستی برای قطع    ")+(plan.Count/2)+L.T("\nقوانین مورد انتظار    ")+plan.Count+L.T("\nقوانین سپهر در سیاست مؤثر    ")+policy.Rules.Length+
    L.T("\nنمایه‌های دارای سیاست پیش‌فرض قطع خروجی    ")+policy.DefaultBlock+L.T(" از ۳\n\nرفع قطع فقط قوانین سپهر را برمی‌دارد. این بررسی لحظه‌ای است و اتصال واقعی همهٔ برنامه‌ها را آزمایش نمی‌کند.\n\n")+Words("این بررسی سرویس‌های ناشناخته و واسطه‌های مشترک را تضمین نمی‌کند.","Unidentified services and shared intermediaries may remain outside coverage.")+"\n"+string.Join("\n",errors);
   Say(desc);
  }catch(Exception ex){summary=L.T("تطبیق تأیید نشد.");Say(summary+"\n"+ex.Message);}
  finally{busy=false;Get<Grid>("PanelBody").IsEnabled=true;Text("Log").Text=summary;Text("Log").Foreground=passed?Paint("Link"):System.Windows.Media.Brushes.DarkOrange;}
 }
}
