using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

internal class AdapterAddress{
 public int Index;
 public bool Physical,Gateway;
 public string Name,Address;
 public int Metric=int.MaxValue;
 public override string ToString(){return Name+"    "+Address;}
}
partial class App{
 [DllImport("iphlpapi.dll")]
 static extern uint GetBestInterface(uint destination,out uint index);
 internal static int BestRoute(){
  uint index;
  return GetBestInterface(BitConverter.ToUInt32(IPAddress.Parse("1.1.1.1").GetAddressBytes(),0),out index)==0?(int)index:-1;
 }
 internal static AdapterAddress LocalAddress(IEnumerable<AdapterAddress> list,int best){
  return list.Where(a=>a.Physical).OrderByDescending(a=>a.Index==best).ThenByDescending(a=>a.Gateway).ThenBy(a=>a.Metric).ThenBy(a=>a.Index).FirstOrDefault();
 }
 internal static List<AdapterAddress> Addresses(){
  var all=new List<AdapterAddress>();
  var physical=new HashSet<int>();
  var costs=new Dictionary<int,int>();
  var src=new ManagementScope(@"\\.\root\StandardCimv2");
  using(var q=new ManagementObjectSearcher(src,new ObjectQuery("SELECT InterfaceIndex,HardwareInterface FROM MSFT_NetAdapter")))
  using(var items=q.Get())foreach(ManagementObject obj in items)using(obj){
   if(Convert.ToBoolean(obj["HardwareInterface"]))physical.Add(Convert.ToInt32(obj["InterfaceIndex"]));
  }
  try{
   using(var q=new ManagementObjectSearcher(src,new ObjectQuery("SELECT InterfaceIndex,InterfaceMetric FROM MSFT_NetIPInterface WHERE AddressFamily=2")))
   using(var items=q.Get())foreach(ManagementObject obj in items)using(obj)costs[Convert.ToInt32(obj["InterfaceIndex"])]=Convert.ToInt32(obj["InterfaceMetric"]);
  }catch(ManagementException){}
  foreach(var card in NetworkInterface.GetAllNetworkInterfaces()){
   if(card.OperationalStatus!=OperationalStatus.Up||card.NetworkInterfaceType==NetworkInterfaceType.Loopback||!card.Supports(NetworkInterfaceComponent.IPv4))continue;
   try{
    var data=card.GetIPProperties();
    int i=data.GetIPv4Properties().Index;
    bool gateway=data.GatewayAddresses.Any(g=>g.Address.AddressFamily==AddressFamily.InterNetwork&&!g.Address.Equals(IPAddress.Any));
    foreach(var ip in data.UnicastAddresses){
     if(ip.Address.AddressFamily!=AddressFamily.InterNetwork||IPAddress.IsLoopback(ip.Address)||ip.Address.ToString().StartsWith("169.254.")||ip.Address.Equals(IPAddress.Any))continue;
     all.Add(new AdapterAddress{Index=i,Name=card.Name,Physical=physical.Contains(i),Gateway=gateway,Address=ip.Address.ToString(),Metric=costs.ContainsKey(i)?costs[i]:int.MaxValue});
    }
   }catch(NetworkInformationException){}
  }
  return all;
 }
 bool readingAddresses;
 string lastRoute="";
 async void ReadAddresses(){
  if(readingAddresses)return;
  readingAddresses=true;
  try{
   var all=await Task.Run(()=>Addresses());
   int best=BestRoute();
   var lan=LocalAddress(all,best);
   var route=all.FirstOrDefault(x=>x.Index==best);
   string current=route==null?"":route.ToString();
   if(lastRoute!=current&&lastRoute!=""){next=DateTime.MinValue;Text("PublicIp").Text="—";}
   lastRoute=current;
   Text("IpTitle").Text=lan==null?L.T("آی‌پی محلی"):L.T("محلی • ")+lan.Name;
   Text("Ip").Text=lan==null?"—":lan.Address;
   Text("Route").Text=route==null?"—":route.Address;
   Text("RouteTitle").Text=route==null?L.T("مسیر خروجی"):(route.Physical?L.T("مسیر • "):L.T("مجازی • "))+route.Name;
   Text("Ip").ToolTip=string.Join("\n",all.Where(x=>x.Physical));
   Text("Route").ToolTip=L.T("مسیر انتخابی ویندوز برای 1.1.1.1\n")+string.Join("\n",all);
  }catch{
   Text("IpTitle").Text=L.T("آی‌پی محلی");Text("RouteTitle").Text=L.T("مسیر خروجی");
   Text("Ip").Text=Text("Route").Text=L.T("نامشخص");
  }finally{readingAddresses=false;}
 }
}
