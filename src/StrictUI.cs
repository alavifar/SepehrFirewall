using System;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Controls;

partial class App{
 internal static bool AllowedTarget(Entry row,string path){
  if(row==null||!row.Block||string.IsNullOrEmpty(path)||!path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))return false;
  var actual=Path.GetFullPath(path);
  return row.Tree?actual.StartsWith(Path.GetFullPath(row.Target).TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase):Engine.CI.Equals(actual,Path.GetFullPath(row.Target));
 }
 internal static void RequireReady(Entry row,string path,EffectivePolicy policy,Dictionary<string,Tuple<string,int>> plan){
  if(!AllowedTarget(row,path)||!row.Known.Contains(path,Engine.CI)||!plan.ContainsKey(Engine.Id(path,1))||!plan.ContainsKey(Engine.Id(path,2)))
   throw new Exception(L.T("فایل در محدودهٔ مسدود این ردیف نیست."));
  if(row.Warning!=null||row.Pending.Count>0)throw new Exception(L.T("ابتدا هشدارهای ردیف و فرایندهای همراه را بررسی کنید."));
  var mismatch=policy.Compare(plan);
  if(mismatch.Count>0)throw new Exception(L.T("سیاست مؤثر ویندوز تأیید نشد.\n")+mismatch.First());
 }
 async void RunStrict(){
  if(busy)return;
  var row=Table.SelectedItem as Entry;
  if(Table.SelectedItems.Count!=1||row==null||!row.Block){
   Say(L.T("ابتدا برنامه و همراهانش را ببندید، ردیف را مسدود کنید و فقط همان ردیف را انتخاب کنید."));return;
  }
  if(row.IsolatedOnly){Offline();return;}
  busy=true;tick.Stop();Get<Grid>("PanelBody").IsEnabled=false;
  try{
   string path=row.Target;
   if(row.Tree){
    var file=new Microsoft.Win32.OpenFileDialog{Title=Release.Caption+L.T(" • فایل اصلی در پوشهٔ مسدود"),InitialDirectory=path,Filter=L.T("برنامهٔ ویندوز|*.exe"),CheckFileExists=true};
    if(file.ShowDialog(w)!=true)return;
    path=file.FileName;
   }
   if(!AllowedTarget(row,path))throw new Exception(L.T("فقط فایل اجرایی اصلی یا فایلی داخل پوشهٔ اصلی همین ردیف مجاز است."));
   Engine.Guard(path,false);
   if(!Ask(L.T("اجرای سخت‌گیرانه روی ویندوز اصلی\n\n")+path+L.T("\n\nقبل از شروع، دسترسی مستقیم شبکه و ایجاد فرزند مستقیم محدود می‌شود. برنامهٔ چندفرایندی ممکن است کار نکند. اجرای عادی جایگزین نمی‌شود.\n\nمحفظه فقط با این دکمه یا میان‌بر محفظه فعال است. میان‌بر عادی، سرویس‌های مستقل و ارتباط از طریق برنامه‌های دیگر مشمول این محفظه نیستند. اگر جداسازی کامل لازم دارید از محیط ایزولهٔ بدون شبکه استفاده کنید.\n\nادامه می‌دهید؟")))return;
   Text("Log").Text=L.T("در حال بررسی مسیرها، قوانین مؤثر و محدودیت‌های پیش از اجرای برنامه…");
   int pid=await Task.Run(()=>{
    string err=Engine.Sync(rows,false);
    if(err!=null&&row.Status!=L.T("ثبت محلی")&&row.Status!=L.T("قطع و منع فرزند"))throw new Exception(err);
    return LaunchChecked(rows,row,path);
   });
   row.RestrictedPid=pid;
   Text("Log").Foreground=Paint("Link");Text("Log").Text=L.T("اجرای سخت‌گیرانه آغاز شد. شناسهٔ فرایند ")+pid+L.T("  •  محدودیت فقط برای همین اجراست.");
  }catch(Exception ex){
   Text("Log").Foreground=System.Windows.Media.Brushes.DarkOrange;
   Text("Log").Text=L.T("اجرای سخت‌گیرانه ادامه نیافت. اجرای عادی انجام نشد.");
   Say(Text("Log").Text+"\n\n"+ex.Message);
  }finally{busy=false;Get<Grid>("PanelBody").IsEnabled=true;ShowRows();tick.Start();}
 }
 static int LaunchChecked(List<Entry> rows,Entry row,string path,string saved=null){
    var policy=EffectivePolicy.Load(Engine.RulePrefix);
    RequireReady(row,path,policy,Engine.Plan(rows));
    var known=new HashSet<string>(row.Known,Engine.CI);
    var running=Snapshot().Values.FirstOrDefault(p=>p.Item2!=null&&known.Contains(p.Item2));
    if(running!=null)throw new Exception(L.T("یک نمونه یا همراه شناخته‌شده هنوز اجراست. ابتدا آن را ببندید.\n")+running.Item2);
    Engine.Guard(path,false);
    if(saved!=null&&saved!=Engine.Json().Serialize(Engine.Read()))throw new Exception(L.T("تنظیمات تغییر کرده است."));
    RejectHostLaunch(Engine.Read(),path);
    return Strict.Run(path,false);
 }
}
