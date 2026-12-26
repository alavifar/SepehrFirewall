using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

// Only the Microsoft mitigation cmdlet enables policy. Never edit a pre-existing policy.
internal static class Automatic{
 const string Base=@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options";
 const string Store=Engine.Key+@"\ChildPolicyOwnership";
 internal class Receipt{
  public string Path,Child,Hash;
  public bool NewRoot;
 }
 internal static HashSet<string> Targets(IEnumerable<Entry> rows){
  return new HashSet<string>(rows.Where(r=>r.Block&&r.AutoStrict).SelectMany(e=>e.Known).Where(p=>p.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)),Engine.CI);
 }
 static string Name(string path){return Base+"\\"+Path.GetFileName(path);}
 static string Id(string path){return Strict.Profile(path);}
 static string Stamp(RegistryKey k){
  if(k.SubKeyCount!=0)return null;
  string[] allowed={"FilterFullPath","MitigationOptions","MitigationAuditOptions","EAFModules"};
  var names=k.GetValueNames().OrderBy(x=>x,StringComparer.Ordinal).ToArray();
  if(names.Except(allowed,Engine.CI).Any()||!names.Contains("MitigationOptions"))return null;
  var values=names.Select(n=>new {Name=n,Type=(int)k.GetValueKind(n),Data=k.GetValue(n,null,RegistryValueOptions.DoNotExpandEnvironmentNames)}).ToArray();
  using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(Engine.Json().Serialize(values))));
 }
 static Receipt Inspect(string path,out bool exists){
  using(var root=Registry.LocalMachine.OpenSubKey(Name(path))){
   exists=root!=null;
   if(!exists)return null;
   if(root.ValueCount!=1||!object.Equals(root.GetValue("UseFilter"),1))throw new Exception(L.T("تنظیم قبلی ویندوز برای این نام وجود دارد."));
   Receipt found=null;
   foreach(var child in root.GetSubKeyNames())using(var k=root.OpenSubKey(child)){
    if(k==null)throw new Exception(L.T("تنظیم هم‌زمان تغییر کرد."));
    if(!Engine.CI.Equals(k.GetValue("FilterFullPath") as string,path))continue;
    if(found!=null)throw new Exception(L.T("چند تنظیم برای مسیر وجود دارد."));
    found=new Receipt{Path=path,Child=child,Hash=Stamp(k)};
   }
   return found;
  }
 }
 static void RemoveOwned(Receipt saved){
  bool exists;
  var current=Inspect(saved.Path,out exists);
  if(current==null)return;
  if(saved.Hash==null||current.Hash!=saved.Hash||current.Child!=saved.Child)throw new Exception(L.T("سیاست ویندوز تغییر کرده و برای حفظ تنظیمات شما حذف نشد."));
  bool empty=false;
  using(var k=Registry.LocalMachine.OpenSubKey(Name(saved.Path),true)){
   using(var leaf=k.OpenSubKey(current.Child)){
    if(leaf==null||Stamp(leaf)!=saved.Hash)throw new Exception(L.T("سیاست در حال تغییر است."));
   }
   k.DeleteSubKey(current.Child);
   empty=saved.NewRoot&&k.SubKeyCount==0&&k.ValueCount==1&&object.Equals(k.GetValue("UseFilter"),1);
  }
  if(empty)using(var parent=Registry.LocalMachine.OpenSubKey(Base,true)){
   var name=Path.GetFileName(saved.Path);
   using(var r=parent.OpenSubKey(name)){
    if(r==null||r.SubKeyCount!=0||r.ValueCount!=1||!object.Equals(r.GetValue("UseFilter"),1))return;
   }
   parent.DeleteSubKey(name);
  }
  if(Inspect(saved.Path,out exists)!=null)throw new Exception(L.T("رفع منع فرزند تأیید نشد."));
 }
 static Process Worker(){
  string script;
  using(var sr=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("ChildPolicy.ps1")))script=sr.ReadToEnd();
  var info=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe"),
   "-NoLogo -NoProfile -NonInteractive -EncodedCommand "+Convert.ToBase64String(Encoding.Unicode.GetBytes(script))){
   WorkingDirectory=Environment.SystemDirectory,UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true};
  var proc=Process.Start(info);
  proc.BeginErrorReadLine();return proc;
 }
 internal static string Apply(List<Entry> rows,bool verify=false,bool keepExisting=false){
  var desired=Targets(rows);
  if(desired.Count==0)using(var prior=Registry.LocalMachine.OpenSubKey(Store)){
   if(prior==null||prior.ValueCount==0)return null;
  }
  using(var store=verify?Registry.LocalMachine.OpenSubKey(Store):Registry.LocalMachine.CreateSubKey(Store)){
   var owned=new Dictionary<string,Receipt>(Engine.CI);
   if(store!=null)foreach(var name in store.GetValueNames()){
    var entry=Engine.Json().Deserialize<Receipt>((string)store.GetValue(name));
    if(Id(entry.Path)!=name)throw new Exception(L.T("ثبت مالکیت سیاست معتبر نیست."));
    owned.Add(entry.Path,entry);
   }
   var errors=new List<string>();
   if(!keepExisting)foreach(var path in owned.Keys.Except(desired,Engine.CI))try{
    if(verify)throw new Exception(L.T("سیاست قبلی هنوز ثبت است."));
    RemoveOwned(owned[path]);store.DeleteValue(Id(path));
   }catch(Exception ex){errors.Add(path+" • "+ex.Message);}
   Process worker=null;
   try{
    foreach(var path in desired)try{
     bool exists;var current=Inspect(path,out exists);
     Receipt receipt;owned.TryGetValue(path,out receipt);
     if(current!=null){
      if(receipt==null||receipt.Hash==null||current.Hash!=receipt.Hash||current.Child!=receipt.Child)
       throw new Exception(L.T("سیاست قبلی یا تغییر یافته است. بازنویسی نشد."));
      continue;
     }
     if(verify)throw new Exception(L.T("منع ایجاد فرزند تأیید نشد."));
     Engine.Guard(path,false);
     if(worker==null)worker=Worker();
     worker.StandardInput.WriteLine(Convert.ToBase64String(Encoding.Unicode.GetBytes(path)));
     worker.StandardInput.Flush();
     var read=worker.StandardOutput.ReadLineAsync();
     if(!read.Wait(30000))throw new Exception(L.T("پاسخ ویندوز دیر رسید."));
     if(read.Result!="confirmed")throw new Exception(L.T("ثبت سیاست ویندوز تأیید نشد."));
     bool created;var saved=Inspect(path,out created);
     if(saved==null||saved.Hash==null)throw new Exception(L.T("تنظیم جدید قابل شناسایی نیست."));
     saved.NewRoot=!exists;
     store.SetValue(Id(path),Engine.Json().Serialize(saved));store.Flush();
    }catch(Exception ex){errors.Add(path+" • "+ex.Message);}
   }finally{
    if(worker!=null){try{worker.StandardInput.Close();if(!worker.WaitForExit(5000))worker.Kill();}finally{worker.Dispose();}}
   }
   foreach(var r in rows.Where(x=>x.Block&&x.AutoStrict))
    if(!r.Known.Any(p=>p.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))||r.Known.Any(p=>!p.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)))errors.Add(r.DisplayName+L.T(" • حفاظت خودکار فقط برای فایل اجرایی با پسوند exe پشتیبانی می‌شود."));
   return errors.Count==0?null:string.Join("\n",errors);
  }
 }
}
