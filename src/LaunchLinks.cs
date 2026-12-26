using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Threading;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

partial class App {
 internal static string LinkKey(Entry row,string path){
  return Strict.Profile(row.Target).Split('.').Last()+"-"+Strict.Profile(path).Split('.').Last();
 }
 internal static Entry ResolveLink(List<Entry> rows,string key,out string path){
  foreach(var row in rows.Where(r=>r.Block&&r.AutoStrict&&!r.IsolatedOnly))
   foreach(var file in row.Known)
    if(AllowedTarget(row,file)&&LinkKey(row,file)==key){path=file;return row;}
  path=null;return null;
 }
 static int FromLink(string[] args){
  try{
   if(args.Length!=2||args[1].Length!=65)throw new Exception(L.T("میان‌بر معتبر نیست."));
   var rows=Engine.Read();
   string path;
   var row=ResolveLink(rows,args[1],out path);
   if(row==null)throw new Exception(L.T("ردیف مسدود با حفاظت خودکار پیدا نشد. تنظیمات و میان‌بر را بررسی کنید."));
   bool owner;
   using(var gate=new Mutex(true,@"Local\Sepehr.Strict."+Strict.Profile(path),out owner)){
    if(!owner)throw new Exception(L.T("اجرای دیگری در حال بررسی است."));
    var saved=Engine.Json().Serialize(rows);
    if(row.Unresolved.Count>0)throw new Exception(L.T("همراه ناشناخته را در سپهر بررسی کنید."));
    Engine.Scan(row);
    if(saved!=Engine.Json().Serialize(rows))throw new Exception(L.T("فهرست فایل‌ها تغییر کرده است. در سپهر بازبینی کنید."));
    var error=Automatic.Apply(rows,true)??Discover(rows);
    if(error!=null)throw new Exception(error);
    LaunchChecked(rows,row,path,saved);
    return 0;
   }
  }catch(Exception ex){
   MessageBox.Show(L.T("اجرای محفظه متوقف شد. اجرای عادی انجام نشد.\n")+ex.Message,Release.Caption,MessageBoxButton.OK,MessageBoxImage.Warning,MessageBoxResult.OK,L.Options);
   return 1;
  }
 }
 [ComImport,Guid("000214F9-0000-0000-C000-000000000046"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IShellLinkW {
  void GetPath([Out,MarshalAs(UnmanagedType.LPWStr)]StringBuilder path,int length,IntPtr data,uint flags);
  void GetIDList(out IntPtr id);void SetIDList(IntPtr id);
  void GetDescription(IntPtr text,int length);void SetDescription([MarshalAs(UnmanagedType.LPWStr)]string text);
  void GetWorkingDirectory(IntPtr path,int length);void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)]string path);
  void GetArguments([Out,MarshalAs(UnmanagedType.LPWStr)]StringBuilder text,int length);
  void SetArguments([MarshalAs(UnmanagedType.LPWStr)]string text);
  void GetHotkey(out short key);void SetHotkey(short key);
  void GetShowCmd(out int cmd);void SetShowCmd(int cmd);
  void GetIconLocation(IntPtr path,int length,out int index);void SetIconLocation(IntPtr path,int index);
  void SetRelativePath(IntPtr path,uint flags);void Resolve(IntPtr parent,uint flags);
  void SetPath([MarshalAs(UnmanagedType.LPWStr)]string path);
 }
 internal static void WriteLink(string dest,string key,bool isolated=false){
  var command=(isolated?"--isolated ":"--strict ")+key;
  if(File.Exists(dest)||Directory.Exists(dest))throw new Exception(L.T("این میان‌بر از قبل وجود دارد. برای جایگزینی، ابتدا میان‌بر پیشین را حذف کنید."));
  var type=Type.GetTypeFromCLSID(new Guid("00021401-0000-0000-C000-000000000046"),true);
  var link=(IShellLinkW)Activator.CreateInstance(type);
  link.SetPath(Engine.Self);
  link.SetWorkingDirectory(Path.GetDirectoryName(Engine.Self));
  link.SetArguments(command);
  link.SetDescription(Release.Caption+(isolated?Words(" • اجرای جدا"," • Isolated launch"):L.T(" • محفظهٔ اختصاصی")));
  ((IPersistFile)link).Save(dest,true);
  var saved=(IShellLinkW)Activator.CreateInstance(type);
  ((IPersistFile)saved).Load(dest,0);
  var target=new StringBuilder(32768);var args=new StringBuilder(1024);
  saved.GetPath(target,target.Capacity,IntPtr.Zero,4);
  saved.GetArguments(args,args.Capacity);
  if(!Engine.CI.Equals(target.ToString(),Engine.Self)||args.ToString()!=command)
   throw new Exception(L.T("ذخیرهٔ میان‌بر تأیید نشد."));
 }
 void MakeLink(Window d,Entry row,bool login){
  try{
   if(row.IsolatedOnly){IsolatedLink(row,login,d);return;}
   string path=row.Target;
   if(row.Tree){
    var pick=new Microsoft.Win32.OpenFileDialog{Title=Release.Caption+L.T(" • فایل اصلی"),InitialDirectory=path,Filter=L.T("برنامه|*.exe")};
    if(pick.ShowDialog(d)!=true)return;
    path=pick.FileName;
   }
   if(!AllowedTarget(row,path)||!row.Known.Contains(path,Engine.CI)||row.Warning!=null||row.Pending.Count>0)
    throw new Exception(L.T("فایل اصلی مسدود و بدون هشدار را انتخاب کنید."));
   Engine.Guard(path,false);
   var key=LinkKey(row,path);
   string dir=Environment.GetFolderPath(login?Environment.SpecialFolder.Startup:Environment.SpecialFolder.DesktopDirectory);
   if(!Directory.Exists(dir))throw new Exception(L.T("پوشهٔ میان‌بر در دسترس نیست."));
   string dest=Path.Combine(dir,L.T("سپهر - ")+Path.GetFileNameWithoutExtension(path)+" - "+key.Substring(33,8)+".lnk");
   string question=(login?L.T("هنگام ورود به این حساب، ویندوز این برنامه را از میان‌بر محفظه باز کند؟ ابتدا اجرای عادی آن را در آغاز ویندوز غیرفعال کنید."):L.T("میان‌بر محفظه روی دسکتاپ ساخته شود؟"))+
    "\n"+path+L.T("\nفقط این میان‌بر از محفظه استفاده می‌کند. میان‌برهای قبلی تغییر نمی‌کنند. برای لغو، فایل زیر را حذف کنید.\n")+dest;
   if(Prompt(question,true,false,false,d)!=MessageBoxResult.Yes)return;
   WriteLink(dest,key);
   Prompt(L.T("میان‌بر ساخته شد. پس از تغییر نسخه یا جابه‌جایی سپهر آن را دوباره بسازید.\n")+dest,false,false,false,d);
  }catch(Exception ex){Prompt(ex.Message,false,false,false,d);}
 }
}
