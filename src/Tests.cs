using System;
using System.IO;
using System.Collections.Generic;
static class Tests {
 static void Check(bool ok){if(!ok)throw new Exception("آزمون ناموفق");}
 public static int Probe(){
  using(var tcp=new System.Net.Sockets.TcpClient()){
   try{var task=tcp.ConnectAsync("github.com",443);return task.Wait(4000)&&tcp.Connected?0:2;}
   catch(Exception ex){var err=ex.GetBaseException() as System.Net.Sockets.SocketException;return err!=null&&err.SocketErrorCode==System.Net.Sockets.SocketError.AccessDenied?3:2;}
  }
 }
 public static int Integration(){
  if(!new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent()).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator))return 10;
  if(Path.GetFileName(Engine.Self)!="SepehrProbe.exe")return 11;
  Engine.SetTestNamespace();
  var e=new Entry{Target=Engine.Self,Block=true};
  var items=new List<Entry>{e};
  Engine.Self=Path.Combine(Path.GetDirectoryName(Engine.Self),"Sepehr.exe");
  int result=0;
  try{
   if(Probe()!=0)return 12;
   string error=Engine.Sync(items,false,true);
   if(error!=null||e.Count!=1){Console.Error.WriteLine(error+" "+e.Warning+" "+e.Count);result=e.Count==0?17:13;}
   else if(Probe()!=3)result=14;
  }finally{
   items.Clear();
   if(Engine.Sync(items,false,true)!=null)result=15;
  }
  if(result==0&&Probe()!=0)result=16;
  return result;
 }
 public static void Run(){
  var root=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(Path.Combine(root,"Help"));
  var a=Path.Combine(root,"main.exe");var b=Path.Combine(root,@"Help\updater.EXE");
  var c=Path.Combine(root,"new.exe");var d=Path.Combine(root,"note.txt");
  try{
   foreach(string p in new[]{a,b,d})File.WriteAllText(p,"");
   var one=new Entry{Target=root,Tree=true,Block=true};var two=new Entry{Target=a,Block=true};
   var rows=new List<Entry>{one,two};Engine.Sync(rows,true);
   Check(one.Count==2&&two.Count==1&&Engine.Plan(rows).Count==4);
   File.WriteAllText(c,"");Engine.Sync(rows,true);Check(Engine.Plan(rows).Count==6);
   File.Delete(b);Engine.Sync(rows,true);Check(Engine.Plan(rows).Count==6);
   one.Block=false;Engine.Sync(rows,true);Check(Engine.Plan(rows).Count==2);
   Check(Engine.Id(a,1)==Engine.Id(a.ToUpperInvariant(),1)&&Engine.Id(a,1)!=Engine.Id(a,2));
   two.Block=false;Check(Engine.Plan(rows).Count==0);
   var bad=new Entry{Target=Environment.SystemDirectory,Tree=true};Engine.Scan(bad);Check(bad.Warning!=null&&bad.Count==0);
   Check(Engine.Json().Deserialize<List<Entry>>(Engine.Json().Serialize(rows))[0].Count==2);
   Console.WriteLine("آزمون‌ها موفق بودند");
  }finally{
   foreach(var p in new[]{a,b,c,d})File.Delete(p);
   Directory.Delete(Path.Combine(root,"Help"));Directory.Delete(root);
  }
 }
}



