using System;


using System.IO;

using System.Runtime.InteropServices;
using System.Text;
using System.Security.Cryptography;




// Windows 10+ x64. Neither profile creation nor launch grants filesystem access.
internal static class Strict {
 [StructLayout(LayoutKind.Sequential)]
 struct Caps { public IntPtr Sid,Capabilities;public uint Count,Reserved; }
 [StructLayout(LayoutKind.Sequential)]
 struct Startup {
  public int cb; public IntPtr reserved,desktop,title;
  public int x,y,width,height,xChars,yChars,fill,flags;
  public short show,reservedSize;
  public IntPtr reservedBytes,input,output,error,attributes;
 }
 [StructLayout(LayoutKind.Sequential)]
 struct ProcessInfo { public IntPtr process,thread;public int pid,tid; }
 [DllImport("userenv.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
 static extern int CreateAppContainerProfile(string name,string display,string description,IntPtr capabilities,int count,out IntPtr sid);
 [DllImport("userenv.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
 static extern int DeriveAppContainerSidFromAppContainerName(string name,out IntPtr sid);
 [DllImport("advapi32.dll")]static extern IntPtr FreeSid(IntPtr sid);
 [DllImport("advapi32.dll")]static extern bool EqualSid(IntPtr a,IntPtr b);
 [DllImport("advapi32.dll",SetLastError=true)]static extern bool OpenProcessToken(IntPtr handle,uint desired,out IntPtr token);
 [DllImport("advapi32.dll",SetLastError=true)]static extern bool GetTokenInformation(IntPtr token,int type,IntPtr buffer,int size,out int used);
 [DllImport("kernel32.dll",SetLastError=true)]static extern bool InitializeProcThreadAttributeList(IntPtr list,int count,int flags,ref IntPtr size);
 [DllImport("kernel32.dll",SetLastError=true)]static extern bool UpdateProcThreadAttribute(IntPtr list,int flags,IntPtr key,IntPtr value,IntPtr size,IntPtr prev,IntPtr returned);
 [DllImport("kernel32.dll")]static extern void DeleteProcThreadAttributeList(IntPtr list);
 [DllImport("kernel32.dll",SetLastError=true,CharSet=CharSet.Unicode)]
 static extern bool CreateProcessW(string app,StringBuilder command,IntPtr processAttrs,IntPtr threadAttrs,bool inherit,uint flags,IntPtr environment,string cwd,ref Startup startup,out ProcessInfo info);
 [DllImport("kernel32.dll",SetLastError=true)]static extern bool GetProcessMitigationPolicy(IntPtr process,int kind,out uint flags,IntPtr size);
 [DllImport("kernel32.dll",SetLastError=true)]static extern uint ResumeThread(IntPtr thread);
 [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);
 [DllImport("kernel32.dll")]static extern bool TerminateProcess(IntPtr process,uint code);
 [DllImport("kernel32.dll")]static extern uint WaitForSingleObject(IntPtr handle,uint timeout);
 [DllImport("kernel32.dll",SetLastError=true)]static extern bool GetExitCodeProcess(IntPtr process,out int result);
 static void Require(bool ok,string text){
  if(!ok)throw new Exception(text+" • کد ویندوز "+Marshal.GetLastWin32Error());
 }
 internal static string Profile(string path){
  using(var sha=SHA256.Create())return "TickLab.Sepehr."+BitConverter.ToString(sha.ComputeHash(Encoding.Unicode.GetBytes(Path.GetFullPath(path).ToUpperInvariant()))).Replace("-","").Substring(0,32);
 }
 static IntPtr Identity(string path){
  string name=Profile(path);
  IntPtr sid;
  int hr=CreateAppContainerProfile(name,"سپهر • اجرای محدود",name,IntPtr.Zero,0,out sid);
  if(hr==unchecked((int)0x800700B7))hr=DeriveAppContainerSidFromAppContainerName(name,out sid);
  if(hr!=0||sid==IntPtr.Zero)throw new Exception("ساخت شناسهٔ محدود ممکن نشد. "+hr.ToString("X8"));
  return sid;
 }
 static void CheckToken(IntPtr process,IntPtr sid){
  IntPtr token;Require(OpenProcessToken(process,8,out token),"خواندن شناسهٔ امنیتی ممکن نشد");
  var data=Marshal.AllocHGlobal(4096);
  try{
   int used;
   foreach(int type in new[]{29,30,31}){
    Require(GetTokenInformation(token,type,data,4096,out used),"خواندن محدودیت‌ها ممکن نشد");
    if(type==29&&Marshal.ReadInt32(data)!=1)throw new Exception("محفظهٔ برنامه فعال نیست.");
    if(type==30&&Marshal.ReadInt32(data)!=0)throw new Exception("مجوز اضافی در محفظه وجود دارد.");
    if(type==31&&!EqualSid(sid,Marshal.ReadIntPtr(data)))throw new Exception("شناسهٔ محفظه مطابق انتظار نیست.");
   }
   uint child;
   Require(GetProcessMitigationPolicy(process,13,out child,new IntPtr(4)),"بررسی سیاست ایجاد فرزند ممکن نشد");
   if((child&7)!=1)throw new Exception("سیاست منع فرزند تأیید نشد.");
  }finally{Marshal.FreeHGlobal(data);CloseHandle(token);}
 }
 internal static int Run(string path,bool test){
  path=Path.GetFullPath(path);
  if(!path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)||!File.Exists(path))throw new Exception("فایل اجرایی در دسترس نیست.");
  IntPtr none=IntPtr.Zero,sid=Identity(path),memory=none,cap=none,restriction=none,size=none;
  bool ready=false,resumed=false;
  ProcessInfo pi=new ProcessInfo();
  try{
   InitializeProcThreadAttributeList(none,2,0,ref size);
   if(size==none)throw new Exception("ویندوز از این روش پشتیبانی نمی‌کند.");
   memory=Marshal.AllocHGlobal(size);
   Require(InitializeProcThreadAttributeList(memory,2,0,ref size),"ایجاد فهرست محدودیت‌ها ممکن نشد");
   ready=true;
   int bytes=Marshal.SizeOf(typeof(Caps));
   cap=Marshal.AllocHGlobal(bytes);Marshal.StructureToPtr(new Caps{Sid=sid},cap,false);
   restriction=Marshal.AllocHGlobal(4);Marshal.WriteInt32(restriction,1);
   Require(UpdateProcThreadAttribute(memory,0,new IntPtr(0x20009),cap,new IntPtr(bytes),none,none),"تنظیم محفظه ممکن نشد");
   Require(UpdateProcThreadAttribute(memory,0,new IntPtr(0x2000E),restriction,new IntPtr(4),none,none),"تنظیم منع ایجاد فرزند ممکن نشد");
   var si=new Startup{cb=Marshal.SizeOf(typeof(Startup)),attributes=memory};
   Require(CreateProcessW(path,new StringBuilder("\""+path+"\""),none,none,false,0x00080004,none,Path.GetDirectoryName(path),ref si,out pi),"ویندوز اجرای محدود را نپذیرفت");
   CheckToken(pi.process,sid);
   if(ResumeThread(pi.thread)!=1)throw new Exception("شروع کنترل‌شده ممکن نشد.");
   resumed=true;
   uint wait=WaitForSingleObject(pi.process,test?15000u:1200u);
   if(wait!=0&&wait!=258){TerminateProcess(pi.process,1);throw new Exception("وضعیت فرایند تأیید نشد.");}
   if(wait==0){
    int exit;Require(GetExitCodeProcess(pi.process,out exit),"خروجی برنامه خوانده نشد");
    if(test)return exit;
    throw new Exception("برنامه در محیط محدود بلافاصله بسته شد. کد خروج "+exit.ToString("X8"));
   }
   if(test)throw new Exception("پاسخ آزمون دریافت نشد.");
   return pi.pid;
  }finally{
   if(pi.process!=none&&!resumed)TerminateProcess(pi.process,1);
   if(pi.thread!=none)CloseHandle(pi.thread);if(pi.process!=none)CloseHandle(pi.process);
   if(ready)DeleteProcThreadAttributeList(memory);
   Marshal.FreeHGlobal(memory);Marshal.FreeHGlobal(cap);Marshal.FreeHGlobal(restriction);FreeSid(sid);
  }
 }
}
