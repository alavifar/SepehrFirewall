using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using Microsoft.Win32;

internal static class ServiceReview {
 internal static Dictionary<string,string> Read(){
  var result=new Dictionary<string,string>(Engine.CI);
  using(var root=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services")){
   if(root==null)throw new IOException(App.Words("فهرست سرویس‌ها در دسترس نیست.","Service list unavailable."));
   foreach(var id in root.GetSubKeyNames()){
    try{
     using(var svc=root.OpenSubKey(id)){
      // Only propose separate processes. Shared host services require manual review.
      if(svc==null||((int)svc.GetValue("Type",0)&0x30)!=0x10)continue;
      var path=App.ServiceExe(svc.GetValue("ImagePath") as string);
      if(path==null||path.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows)+"\\",StringComparison.OrdinalIgnoreCase))continue;
      Engine.Guard(path,false);
      if(File.Exists(path))result[id]=path;
     }
    }catch(Exception){continue;}
   }
  }
  return result;
 }
 internal static Dictionary<string,string> Find(Entry row,Dictionary<string,string> services){
  var result=new Dictionary<string,string>(Engine.CI);
  var folder=row.Tree?row.Target:Path.GetDirectoryName(row.Target);
  if(string.IsNullOrEmpty(folder))return result;
  string stem=row.Tree?Path.GetFileName(folder):Path.GetFileNameWithoutExtension(row.Target);
  var known=new HashSet<string>(row.Known,Engine.CI);
  foreach(var pair in services){
   if(row.Services.Contains(pair.Key,Engine.CI)||known.Contains(pair.Value))continue;
   bool nearby=folder.Length>3&&PathRepair.Inside(pair.Value,folder);
   bool named=stem.Length>=5&&(pair.Key.StartsWith(stem,StringComparison.OrdinalIgnoreCase)||
     Path.GetFileNameWithoutExtension(pair.Value).StartsWith(stem,StringComparison.OrdinalIgnoreCase));
   if(nearby||named)result.Add(pair.Key,pair.Value);
  }
  return result;
 }
 internal static void Check(Dictionary<string,string> selected){
  foreach(var pair in selected)
   if(!Engine.CI.Equals(Engine.ServicePath(pair.Key),pair.Value))
    throw new IOException(App.Words("مسیر سرویس تغییر کرد. دوباره بررسی کنید.","Service path changed. Review again.")+"\n"+pair.Key);
 }
 internal static string Describe(Dictionary<string,string> items){
  return string.Join("\n",items.Select(p=>p.Key+"\n"+p.Value));
 }
}
partial class App {
 Dictionary<string,string> PickServices(Entry row,Dictionary<string,string> catalog){
  var selected=new Dictionary<string,string>(Engine.CI);
  foreach(var pair in ServiceReview.Find(row,catalog)){
   var answer=Prompt(row.DisplayName+"\n\n"+Words("این سرویس بر اساس نام یا محل نصب پیشنهاد شده است. ارتباط آن با برنامه قطعی نیست.","This service has a similar name or location. Its relationship to the app is unverified.")+
    "\n\n"+pair.Key+"\n"+pair.Value+"\n\n"+
    Words("این سرویس را هم مسدود کنم؟ همهٔ کاربران و برنامه‌های وابسته به فایل آن تحت تأثیر قرار می‌گیرند. «خیر» سرویس را خارج از این درخواست نگه می‌دارد. «انصراف» کل عملیات را لغو می‌کند.","Block this service too? All users and apps relying on its executable are affected. No skips this service. Cancel aborts the entire operation."),true,true);
   if(answer==MessageBoxResult.Cancel)return null;
   if(answer==MessageBoxResult.Yes)selected.Add(pair.Key,pair.Value);
  }
  return selected;
 }
}
