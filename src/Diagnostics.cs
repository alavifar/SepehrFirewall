using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Text.RegularExpressions;

public partial class Entry {
 internal enum Problem { Path, Access, Link, Limit, Empty, Service, Extra }
 internal readonly List<Tuple<Problem,string>> Issues=new List<Tuple<Problem,string>>();
 internal void Record(Problem kind,string path){
  if(Issues.Count<30||!Issues.Any(x=>x.Item1==kind))Issues.Add(Tuple.Create(kind,path));
 }
 [ScriptIgnore] public bool Incomplete {get{return Warning!=null&&Status==L.T("بررسی ناقص");}}
 [ScriptIgnore] public string StatusTip {get{return Incomplete?App.Words("برای دیدن علت و راه رفع، روی ردیف کلیک کنید.","Click this row for the cause and next steps."):Status;}}
 internal static string PackageKey(string path){
  if(string.IsNullOrEmpty(path))return null;
  var root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"WindowsApps")+"\\";
  if(!path.StartsWith(root,StringComparison.OrdinalIgnoreCase))return null;
  var m=Regex.Match(path.Substring(root.Length),@"^([^\\]+)_\d+\.\d+\.\d+\.\d+_([^\\]+)\\(.+)$");
  return m.Success?m.Groups[1].Value+"_"+m.Groups[2].Value+"\\"+m.Groups[3].Value:null;
 }
 internal string Replacement;
 internal void FindRunningCopy(IEnumerable<string> paths){
  Replacement=null;
  var key=PackageKey(Target);
  if(key==null)return;
  Replacement=paths.Where(p=>!string.IsNullOrEmpty(p)).FirstOrDefault(p=>{
   var actual=Tree?Path.GetDirectoryName(p):p;
   return !Engine.CI.Equals(actual,Target)&&Engine.CI.Equals(key,PackageKey(actual))&&
    (!Tree||NormalizeName(Name).StartsWith(NormalizeName(Path.GetFileNameWithoutExtension(p)),StringComparison.Ordinal));
  });
 }
 internal string RepairMessage(){
  var lines=new List<string>{DisplayName+"  •  "+L.T("بررسی ناقص"),
   App.Words("سپهر نتوانست همهٔ مسیرها را بررسی کند. حتی اگر برخی قوانین ثبت شده باشند، قطع کامل این ردیف تأیید نشده است.","Sepehr could not check every path. Some rules may exist, but complete coverage is unverified.")};
  if(Replacement!=null)lines.Add(App.Words("نسخهٔ دیگری در حال اجراست. این مسیر فقط پیشنهاد است و قوانین خودکار منتقل نشده‌اند.","Another version is running. This is a suggestion only. Rules have not been transferred.")+"\n"+Replacement);
  foreach(var group in Issues.GroupBy(x=>x.Item1)){
   string action;
   switch(group.Key){
    case Problem.Service:action=App.Words("سرویس یا فایل اجرایی آن در دسترس نیست. نام و مسیر سرویس را در «حالت پیشرفته» بازبینی کنید.","A service or its executable is unavailable. Check the service name and path in Advanced.");break;
    case Problem.Extra:action=App.Words("پیوست در دسترس نیست. در «حالت پیشرفته» مسیر فعلی را اضافه کنید. برای حذف پیوست قدیمی ابتدا برنامه را ببندید و پس از پوشش مسیر جدید رفع قطع کنید.","A companion is unavailable. Add its current path under Advanced. Before removing an old attachment, close the app and cover its replacement before unblocking.");break;
    case Problem.Access:action=App.Words("خواندن مسیر ممکن نشد. دسترسی و موجود بودن مسیر را بررسی کنید یا فایل اجرایی را جداگانه اضافه کنید.","Cannot read this path. Check access and availability or add the executable separately.");break;
    case Problem.Link:action=App.Words("این مسیر پیوند است. در صورت نیاز مسیر واقعی مقصد را از «حالت پیشرفته» اضافه کنید.","A link was skipped. If required, add the actual destination in Advanced.");break;
    case Problem.Limit:action=App.Words("محدوده بیش از حد بزرگ است. زیرپوشه‌های کوچک‌تر را جداگانه اضافه کنید.","The scope is too large. Add smaller subfolders separately.");break;
    case Problem.Empty:action=App.Words("فایل اجرایی پیدا نشد. فایل اصلی یا پوشهٔ نصب فعلی را اضافه کنید.","No executable found. Add the main executable or current installation folder.");break;
    default:action=App.Words("مسیر اصلی در دسترس نیست یا پشتیبانی نمی‌شود. اگر برنامه به‌روز یا جابه‌جا شده، از «افزودن فایل» مسیر جدید را ثبت کنید. تنظیمات و قطع ردیف جدید را پیش از حذف ردیف قدیمی بررسی کنید.","The main path is unavailable or unsupported. After an update or move, use Add file for the new path. Verify the new entry and its protection before removing the old one.");break;
   }
   if(group.Key==Problem.Path&&!group.Any(g=>Engine.CI.Equals(g.Item2,Target)))
    action=App.Words("پوشهٔ همراه در دسترس نیست. مسیر فعلی را در «حالت پیشرفته» بررسی کنید.","A companion folder is unavailable. Review its current path in Advanced.");
   lines.Add(action+"\n"+string.Join("\n",group.Select(g=>g.Item2).Distinct(Engine.CI)));
  }
  if(Issues.Count>=30)lines.Add(App.Words("فهرست مسیرهای مشکل‌دار ممکن است کوتاه شده باشد.","Some affected paths may be omitted."));
  lines.Add(Warning);
  lines.Add(App.Words("پس از اصلاح، «بازبینی» و سپس «تطبیق با ویندوز» را بزنید.","After correcting the issue, select Refresh and then Verify rules."));
  return string.Join("\n\n",lines);
 }
}
