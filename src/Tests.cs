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
  var dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(dir);
  var e=new Entry{Target=dir,Tree=true,Block=true};
  e.Extras.Add(Engine.Self);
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
   Directory.Delete(dir);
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
   var xml=App.SandboxConfig(@"C:\Test & Foo\demo & app.exe");
   var parsed=System.Xml.Linq.XElement.Parse(xml.ToString());
   Check(System.Xml.Linq.XNode.DeepEquals(parsed,xml));
   foreach(string key in new[]{"Networking","ClipboardRedirection","PrinterRedirection","AudioInput","VideoInput","vGPU"})Check(parsed.Element(key).Value=="Disable");
   var folder=parsed.Element("MappedFolders").Element("MappedFolder");
   Check(folder.Element("ReadOnly").Value=="true" && folder.Element("HostFolder").Value==@"C:\Test & Foo");
   var command=parsed.Element("LogonCommand").Element("Command").Value;
   var script=System.Text.Encoding.Unicode.GetString(Convert.FromBase64String(command.Substring(command.LastIndexOf(' ')+1)));
   Check(!script.Contains("__FILENAME__") && script.LastIndexOf("Assert-Offline")<script.IndexOf("[Diagnostics.Process]::Start") && script.Contains("Assert-Offline"));
   Console.WriteLine("آزمون‌ها موفق بودند");
  }finally{
   foreach(var p in new[]{a,b,c,d})File.Delete(p);
   Directory.Delete(Path.Combine(root,"Help"));Directory.Delete(root);
  }
 }
}





