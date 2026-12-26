using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Reflection;
using System.Xml.Linq;
using System.Windows;
using Microsoft.Win32;
partial class App {
 static string GuestScript(string file){
  using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("Guest.ps1")))
   return L.Guest(reader.ReadToEnd()).Replace("__CAPTION__",Release.Caption).Replace("__FILENAME__",Convert.ToBase64String(Encoding.Unicode.GetBytes(file)));
 }
 internal static XElement SandboxConfig(string path,string digest){
  string script=GuestScript(Path.GetFileName(path)).Replace("__DIGEST__",digest);
  string command=@"C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe -NoProfile -NonInteractive -STA -EncodedCommand "+Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
  return new XElement("Configuration",
   new[]{"Networking","ClipboardRedirection","PrinterRedirection","AudioInput","VideoInput","vGPU"}.Select(k=>new XElement(k,"Disable")),
   new XElement("ProtectedClient","Enable"),
   new XElement("MappedFolders",new XElement("MappedFolder",
    new XElement("HostFolder",Path.GetDirectoryName(path)),
    new XElement("SandboxFolder",@"C:\SepehrInput"),new XElement("ReadOnly","true"))),
   new XElement("LogonCommand",new XElement("Command",command)));
 }
 void Offline(){
  try{
   string client=Path.Combine(Environment.SystemDirectory,"WindowsSandbox.exe");
   if(!File.Exists(client)){
    if(Ask(L.T("محیط ایزولهٔ ویندوز در دسترس نیست. اگر آن را تازه فعال کرده‌اید ابتدا در فرصت مناسب رایانه را راه‌اندازی مجدد کنید. هیچ فایلی روی میزبان اجرا نمی‌شود.\nپنجرهٔ قابلیت‌های اختیاری ویندوز باز شود؟")))
     Process.Start(Path.Combine(Environment.SystemDirectory,"OptionalFeatures.exe"));
    return;
   }
   var selected=Table.SelectedItem as Entry;
   var picker=new OpenFileDialog{Title=Release.Caption+L.T(" • انتخاب فایل اجرایی یا نصب‌کننده از پوشهٔ اختصاصی"),Filter=L.T("برنامهٔ ویندوز|*.exe"),CheckFileExists=true};
   if(selected!=null){
    picker.InitialDirectory=selected.Tree?selected.Target:Path.GetDirectoryName(selected.Target);
    if(!selected.Tree)picker.FileName=selected.Target;
   }
   if(picker.ShowDialog(w)!=true)return;
   var path=picker.FileName;
   var root=Path.GetDirectoryName(path);
   Engine.Guard(path,false);Engine.Guard(root,true);
   if(!Ask(L.T("فقط نسخهٔ موقت در محیط جدا اجرا می‌شود. اتصال شبکه و تبادل کلیپ‌بورد غیرفعال است. نسخه و سرویس‌های از قبل نصب‌شدهٔ میزبان تغییری نمی‌کنند.\n\nتمام این پوشه و زیرپوشه‌ها برای مهمان خواندنی و در آن کپی می‌شوند. پوشه باید اختصاصی و بدون دادهٔ خصوصی باشد.\n")+root+L.T("\n\nفایل انتخابی\n")+Path.GetFileName(path)+L.T("\n\nبا بستن محیط، تغییرات پاک می‌شوند. برای برنامه‌های وابسته به نصب، نصب‌کننده را انتخاب کنید. ادامه می‌دهید؟")))return;
   if(selected!=null&&selected.Block&&selected.IsolatedOnly)ValidateIsolated(selected,path);
   StartIsolated(client,path);
   Text("Log").Text=L.T("درخواست اجرای جدا به ویندوز ارسال شد. فقط در پنجرهٔ محیط ایزوله ادامه دهید.");
  }catch(Exception ex){Say(L.T("محیط جدا راه‌اندازی نشد. برنامه روی میزبان اجرا نشد.\n")+ex.Message);}
 }
 static void StartIsolated(string client,string path){
   Engine.Guard(path,false);
   Engine.Guard(Path.GetDirectoryName(path),true);
   if(!Engine.CI.Equals(Path.GetExtension(path),".exe"))throw new Exception(L.T("فقط فایل اجرایی پشتیبانی می‌شود."));
   var check=new Entry{Tree=true,Target=Path.GetDirectoryName(path)};
   Engine.Scan(check);
   if(check.Warning!=null||!check.Known.Contains(path,Engine.CI))throw new IOException(check.Warning??L.T("فایل پیدا نشد."));
   string digest;
   using(var sha=System.Security.Cryptography.SHA256.Create())
   using(var input=File.OpenRead(path))digest=BitConverter.ToString(sha.ComputeHash(input)).Replace("-","");
   var config=SandboxConfig(path,digest);
   var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TickLab","Sepehr","Sessions");
   Directory.CreateDirectory(dir);
   var file=Path.Combine(dir,Guid.NewGuid().ToString("N")+".wsb");
   using(var stream=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None))config.Save(stream);
   if(!XNode.DeepEquals(XElement.Load(file),config))throw new Exception(L.T("اعتبارسنجی تنظیمات اجرا ناموفق بود."));
   Process.Start(new ProcessStartInfo(client,"\""+file+"\""){UseShellExecute=false});
 }
}
