using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Management;
using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;

partial class App {
 internal static string ServiceExe(string command){
  if(string.IsNullOrWhiteSpace(command))return null;
  string raw=Environment.ExpandEnvironmentVariables(command.Trim());
  if(raw.StartsWith("\"")){
   int end=raw.IndexOf('"',1);if(end<0)return null;
   raw=raw.Substring(1,end-1);
  }else{
   int end=raw.IndexOf(".exe",StringComparison.OrdinalIgnoreCase);
   if(end<0)return null;
   raw=raw.Substring(0,end+4);
  }
  if(raw.StartsWith(@"\??\"))raw=raw.Substring(4);
  if(raw.Length<4||raw[1]!=':'||raw[2]!='\\'||!raw.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))return null;
  return Path.GetFullPath(raw);
 }
 internal static void Candidates(Entry row,Dictionary<string,string> choices,List<string> warnings){
  var basePaths=new HashSet<string>(row.Known,Engine.CI);
  basePaths.ExceptWith(row.Extras);
  foreach(var file in row.Extras)choices[file]="پیوست فعلی";
  Action<string,string> add=(path,caption)=>{
   if(path==null||basePaths.Contains(path)||choices.ContainsKey(path))return;
   try{Engine.Guard(path,false);if(File.Exists(path))choices[path]=caption;}catch{}
  };
  try{
   using(var query=new ManagementObjectSearcher("SELECT ProcessId,ParentProcessId,ExecutablePath FROM Win32_Process"))
   using(var all=query.Get()){
    var procs=new Dictionary<uint,Tuple<uint,string>>();
    foreach(ManagementObject p in all)using(p){
     procs[(uint)p["ProcessId"]]=Tuple.Create((uint)p["ParentProcessId"],(string)p["ExecutablePath"]);
    }
    var ids=new HashSet<uint>(procs.Where(x=>row.Known.Contains(x.Value.Item2,Engine.CI)).Select(x=>x.Key));
    bool more;
    do{
     more=false;
     foreach(var pair in procs)if(ids.Contains(pair.Value.Item1)&&ids.Add(pair.Key)){
      more=true;add(pair.Value.Item2,"فرایند فرزندِ احتمالی");
     }
    }while(more);
   }
  }catch{warnings.Add("فهرست فرایندها ناقص است.");}
  try{
   using(var services=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services")){
    foreach(var id in services.GetSubKeyNames())try{
     using(var svc=services.OpenSubKey(id)){
      if(svc==null||((int)svc.GetValue("Type",0)&0x30)==0)continue;
      add(ServiceExe(svc.GetValue("ImagePath") as string),"سرویس • "+id);
     }
    }catch{if(!warnings.Contains("برخی سرویس‌ها خوانده نشدند."))warnings.Add("برخی سرویس‌ها خوانده نشدند.");}
   }
  }catch{warnings.Add("فهرست سرویس‌ها ناقص است.");}
 }
 async void Helpers(){
  if(Table.SelectedItems.Count!=1){Say("ابتدا یک ردیف را برای مدیریت فایل‌های همراه انتخاب کنید.");return;}
  var row=(Entry)Table.SelectedItem;
  var options=new Dictionary<string,string>(Engine.CI);
  var warnings=new List<string>();
  busy=true;tick.Stop();Get<Grid>("PanelBody").IsEnabled=false;
  try{
   await System.Threading.Tasks.Task.Run(()=>Candidates(row,options,warnings));
   var d=new Window{Title="فایل‌های همراه • "+row.Name,Owner=w,Icon=w.Icon,Width=850,Height=560,WindowStartupLocation=WindowStartupLocation.CenterOwner,FontFamily=w.FontFamily,FontSize=16,FlowDirection=FlowDirection.RightToLeft,Background=Paint("CanvasBg"),Foreground=Paint("Ink")};
   var panel=new DockPanel{Margin=new Thickness(20)};
   var note=new TextBlock{Text="سرویس‌های غیرسیستمی می‌توانند متعلق به برنامه‌های دیگر باشند. فقط فایل‌های مرتبط را علامت بزنید. محدودیت بر کل فایل اعمال می‌شود. برای حذف پیوست ابتدا رفع قطع کنید. "+string.Join(" ",warnings),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,12)};
   var search=new TextBox{Background=Paint("Card"),Foreground=Paint("Ink"),Padding=new Thickness(9),Margin=new Thickness(0,0,0,10),ToolTip="جست‌وجو در نام سرویس یا مسیر"};
   var list=new StackPanel{Background=Paint("Card")};
   var scroll=new ScrollViewer{Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto};
   var buttons=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,10,0,0)};
   var checks=new List<CheckBox>();
   Action<string,string,bool> append=(p,title,mark)=>{
    var cb=new CheckBox{Content=title+"   •   \u200e"+p,Tag=p,Foreground=Paint("Ink"),IsChecked=mark,Margin=new Thickness(8),IsEnabled=!(row.Block&&row.Extras.Contains(p,Engine.CI))};
    checks.Add(cb);list.Children.Add(cb);
   };
   foreach(var item in options)append(item.Key,item.Value,row.Extras.Contains(item.Key,Engine.CI));
   search.TextChanged+=delegate{foreach(var c in checks)c.Visibility=c.Content.ToString().IndexOf(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)>=0?Visibility.Visible:Visibility.Collapsed;};
   var manual=new Button{Content="افزودن فایل دیگر",Style=(Style)w.Resources[typeof(Button)],Background=Paint("Soft"),Foreground=Paint("Ink")};
   manual.Click+=delegate{
    var f=new OpenFileDialog{Filter="فایل اجرایی|*.exe;*.com;*.scr",Multiselect=true};
    if(f.ShowDialog(d)!=true)return;
    search.Text="";
    foreach(var p in f.FileNames)try{
     Engine.Guard(p,false);
     var existing=checks.FirstOrDefault(c=>Engine.CI.Equals(c.Tag,p));
     if(existing==null)append(p,"انتخاب دستی",true);else existing.IsChecked=true;
    }catch(Exception ex){MessageBox.Show(d,ex.Message);}
    scroll.ScrollToEnd();
   };
   var ok=new Button{Content="ذخیرهٔ پیوست‌ها",Style=(Style)w.Resources[typeof(Button)],Background=Paint("Soft"),Foreground=Paint("Ink")};
   ok.Click+=delegate{d.DialogResult=true;};
   buttons.Children.Add(manual);buttons.Children.Add(ok);
   foreach(var el in new FrameworkElement[]{note,search,buttons}){DockPanel.SetDock(el,el==buttons?Dock.Bottom:Dock.Top);panel.Children.Add(el);}
   panel.Children.Add(scroll);d.Content=panel;
   if(d.ShowDialog()!=true)return;
   var nextFiles=checks.Where(c=>c.IsChecked==true).Select(c=>(string)c.Tag).ToList();
   if(row.Block&&!Ask("قوانین قطع همین حالا به فایل‌های همراه اعمال می‌شوند. ادامه می‌دهید؟\n"+string.Join("\n",nextFiles)))return;
   row.Extras=nextFiles;
  }catch(Exception ex){Say(ex.Message);return;}
  finally{busy=false;Get<Grid>("PanelBody").IsEnabled=true;tick.Start();}
  Sync(true);
 }
}

