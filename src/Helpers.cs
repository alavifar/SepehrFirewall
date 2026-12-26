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
 internal static void ReadTasks(dynamic folder,Action<string,string> add,List<string> warnings){
  try{
   foreach(dynamic task in folder.GetTasks(1))try{
    foreach(dynamic action in task.Definition.Actions)if((int)action.Type==0){
     string path=(string)action.Path;
     add(ServiceExe(path),L.T("زمان‌بندی • ")+(string)task.Name);
    }
   }catch{if(!warnings.Contains(L.T("برخی وظایف خوانده نشدند.")))warnings.Add(L.T("برخی وظایف خوانده نشدند."));}
   foreach(dynamic sub in folder.GetFolders(0)){
    string path=sub.Path;
    if(!path.Equals(@"\Microsoft",StringComparison.OrdinalIgnoreCase))ReadTasks(sub,add,warnings);
   }
  }catch{if(!warnings.Contains(L.T("زمان‌بندی ناقص است.")))warnings.Add(L.T("زمان‌بندی ناقص است."));}
 }
 internal static Dictionary<uint,Tuple<uint,string,string>> Snapshot(){
  var map=new Dictionary<uint,Tuple<uint,string,string>>();
  using(var query=new ManagementObjectSearcher("SELECT ProcessId,ParentProcessId,ExecutablePath,CreationDate FROM Win32_Process"))
  using(var all=query.Get())foreach(ManagementObject p in all)using(p){
   map[(uint)p["ProcessId"]]=Tuple.Create((uint)p["ParentProcessId"],(string)p["ExecutablePath"],(string)p["CreationDate"]);
  }
  return map;
 }
 internal static IEnumerable<string> ChildPaths(Dictionary<uint,Tuple<uint,string,string>> map,IEnumerable<string> paths){
  var owned=new HashSet<string>(paths,Engine.CI);
  var ids=new HashSet<uint>(map.Where(x=>owned.Contains(x.Value.Item2)).Select(x=>x.Key));
  bool more;
  do{
   more=false;
   foreach(var pair in map){
    var parent=pair.Value.Item1;
    if(!ids.Contains(parent)||ids.Contains(pair.Key))continue;
    if(map[parent].Item3!=null&&pair.Value.Item3!=null&&string.CompareOrdinal(map[parent].Item3,pair.Value.Item3)>0)continue;
    ids.Add(pair.Key);more=true;
    if(pair.Value.Item2!=null&&!owned.Contains(pair.Value.Item2))yield return pair.Value.Item2;
   }
  }while(more);
 }
 internal static string Discover(List<Entry> items){
  foreach(var e in items.Where(r=>!r.Block))e.Pending.Clear();
  if(!items.Any(r=>r.Block))return null;
  try{
   var state=Snapshot();
   var protectedFiles=new HashSet<string>(items.Where(r=>r.Block).SelectMany(r=>r.Known),Engine.CI);
   foreach(var row in items.Where(r=>r.Block)){
    row.Pending.RemoveWhere(file=>protectedFiles.Contains(file)||!File.Exists(file));
    foreach(var path in ChildPaths(state,row.Known)){
     if(protectedFiles.Contains(path))continue;
     try{Engine.Guard(path,false);row.Pending.Add(path);}catch{}
    }
    if(row.Pending.Count>0&&row.Warning==null&&(row.Status==L.T("ثبت محلی")||row.Status==L.T("قطع و منع فرزند")))row.Status=L.T("همراه ناشناخته");
   }
   int count=items.Sum(e=>e.Pending.Count);
   return count==0?null:count+L.T(" مسیر فرزند بدون قانون سپهر دیده شد. ردیف‌های هشدار را در حالت پیشرفته بررسی کنید.");
  }catch{return L.T("فهرست فرایندهای فرزند در دسترس نیست. قوانین فایل‌ها جداگانه بررسی شده‌اند.");}
 }
 internal static void Candidates(Entry row,Dictionary<string,string> choices,List<string> warnings){
  var basePaths=new HashSet<string>(row.Known,Engine.CI);
  basePaths.ExceptWith(row.Extras);
  foreach(var root in row.Folders)choices["dir:"+root]=L.T("پوشهٔ همراه");
  foreach(var id in row.Services)choices["svc:"+id]=L.T("سرویس • ")+id+L.T(" • انتخاب فعلی");
  foreach(var file in row.Extras)choices[file]=L.T("پیوست فعلی");
  Action<string,string> add=(path,caption)=>{
   if(path==null||basePaths.Contains(path)||choices.ContainsKey(path))return;
   try{Engine.Guard(path,false);if(File.Exists(path))choices[path]=caption;}catch{}
  };
  foreach(var pending in row.Pending)add(pending,L.T("فرایند • نیازمند بررسی"));
  try{foreach(var path in ChildPaths(Snapshot(),row.Known))add(path,L.T("فرایند فرزند احتمالی"));}
  catch{warnings.Add(L.T("فهرست فرایندها ناقص است."));}
  try{
   using(var services=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services")){
    foreach(var id in services.GetSubKeyNames())try{
     using(var svc=services.OpenSubKey(id)){
      if(svc==null||((int)svc.GetValue("Type",0)&0x30)==0)continue;
      var path=ServiceExe(svc.GetValue("ImagePath") as string);
      if(path==null)continue;
      try{Engine.Guard(path,false);}catch{continue;}
      choices["svc:"+id]=L.T("سرویس • ")+id+"     "+path;
     }
    }catch{if(!warnings.Contains(L.T("برخی سرویس‌ها خوانده نشدند.")))warnings.Add(L.T("برخی سرویس‌ها خوانده نشدند."));}
   }
  }catch{warnings.Add(L.T("فهرست سرویس‌ها ناقص است."));}
  foreach(var hive in new[]{Registry.CurrentUser,Registry.LocalMachine})
   foreach(var key in new[]{@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run",@"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Run"})
    try{using(var startup=hive.OpenSubKey(key))if(startup!=null)foreach(var name in startup.GetValueNames())add(ServiceExe(startup.GetValue(name) as string),L.T("آغاز ویندوز • ")+name);}
    catch{if(!warnings.Contains(L.T("برخی موارد آغازین خوانده نشدند.")))warnings.Add(L.T("برخی موارد آغازین خوانده نشدند."));}
  try{
   dynamic manager=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service",true));
   manager.Connect();ReadTasks(manager.GetFolder(@"\"),add,warnings);
  }catch{warnings.Add(L.T("دسترسی به زمان‌بندی ممکن نشد."));}
 }
 async void Helpers(){
  if(Table.SelectedItems.Count!=1){Say(L.T("ابتدا یک ردیف را برای مدیریت فایل‌های همراه انتخاب کنید."));return;}
  var row=(Entry)Table.SelectedItem;
  var options=new Dictionary<string,string>(Engine.CI);
  var warnings=new List<string>();
  busy=true;tick.Stop();Get<Grid>("PanelBody").IsEnabled=false;
  try{
   if(!isPreview)await System.Threading.Tasks.Task.Run(()=>Candidates(row,options,warnings));
   var d=new Window{Title=Release.Caption+L.T("  |  حالت پیشرفته • ")+row.DisplayName,Owner=w,Icon=w.Icon,Width=940,Height=630,WindowStartupLocation=WindowStartupLocation.CenterOwner,FontFamily=w.FontFamily,FontSize=16,FlowDirection=L.Direction,Background=Paint("CanvasBg"),Foreground=Paint("Ink")};
   var panel=new DockPanel{Margin=new Thickness(20)};
   var note=new TextBlock{Text=L.T("با کادر زیر نام یا مسیر را جست‌وجو کنید و فقط موارد مرتبط را علامت بزنید. انتخاب سرویس، مسیر کنونی و تغییرات بعدی فایل آن را پوشش می‌دهد. همهٔ استفاده‌کنندگان فایل مشترک محدود می‌شوند. برای جداکردن پیوست، ابتدا رفع قطع کنید. ")+string.Join(" ",warnings),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,12)};
   var auto=new CheckBox{Content=L.T("حفاظت خودکار هنگام قطع • منع ساخت فرزند مستقیم برای مسیرهای اجرایی از میان‌بر، آغاز ویندوز و اجرای مستقیم"),IsChecked=!row.AutoReviewed||row.AutoStrict,Margin=new Thickness(0,0,0,10),Foreground=Paint("Link")};
   var search=new TextBox{Background=Paint("Card"),Foreground=Paint("Ink"),Padding=new Thickness(9),Margin=new Thickness(0,0,0,10),ToolTip=L.T("جست‌وجو در نام سرویس یا مسیر")};
   var list=new StackPanel{Background=Paint("Card")};
   var scroll=new ScrollViewer{Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto};
   var buttons=new WrapPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,10,0,0)};
   var checks=new List<CheckBox>();
   Action<string,string,bool> append=(p,title,mark)=>{
    var cb=new CheckBox{Content=title+(p.StartsWith("svc:")?"":"    •    \u200e"+(p.StartsWith("dir:")?p.Substring(4):p)),Tag=p,Foreground=Paint("Ink"),IsChecked=mark,Margin=new Thickness(8),IsEnabled=!(row.Block&&mark)};
    checks.Add(cb);list.Children.Add(cb);
   };
   Func<string,bool> current=key=>key.StartsWith("svc:")?row.Services.Contains(key.Substring(4),Engine.CI):key.StartsWith("dir:")||row.Extras.Contains(key,Engine.CI);
   string product=Path.GetFileNameWithoutExtension(row.Target);
   foreach(var item in options.OrderByDescending(k=>current(k.Key)).ThenByDescending(k=>k.Value.StartsWith(L.T("فرایند"))).ThenByDescending(k=>product.Length>=3&&(k.Key+" "+k.Value).IndexOf(product,StringComparison.OrdinalIgnoreCase)>=0).ThenBy(k=>k.Value))
    append(item.Key,item.Value,current(item.Key));
   var filter=new WrapPanel{Margin=new Thickness(0,8,0,6)};
   string category="";
   var count=new TextBlock{Foreground=Paint("Muted"),VerticalAlignment=VerticalAlignment.Center};
   Action refresh=()=>{
    int shown=0;
    foreach(var c in checks){
     string title=(string)c.Content;
     bool visible=(category==""||(category==L.T("انتخاب‌ها")?c.IsChecked==true:title.StartsWith(category)))&&title.IndexOf(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)>=0;
     c.Visibility=visible?Visibility.Visible:Visibility.Collapsed;
     if(visible)shown++;
    }
    count.Text=shown+L.T(" مورد  •  ")+checks.Count(c=>c.IsChecked==true)+L.T(" انتخاب");
   };
   foreach(string label in new[]{L.T("همه"),L.T("انتخاب‌ها"),L.T("فرایند"),L.T("سرویس"),L.T("زمان‌بندی"),L.T("آغاز ویندوز"),L.T("پوشه")}){
    var tab=new Button{Content=label,Style=(Style)w.Resources[typeof(Button)],Padding=new Thickness(10,6,10,6),Background=Paint("Soft"),Foreground=Paint("Ink")};
    tab.Click+=delegate{category=label==L.T("همه")?"":label;refresh();scroll.ScrollToTop();};
    filter.Children.Add(tab);
   }
   filter.Children.Add(count);
   search.TextChanged+=delegate{refresh();};
   list.AddHandler(CheckBox.CheckedEvent,new RoutedEventHandler((o,args)=>refresh()));
   list.AddHandler(CheckBox.UncheckedEvent,new RoutedEventHandler((o,args)=>refresh()));
   refresh();
   var folder=new Button{Content=L.T("پوشهٔ همراه"),Style=(Style)w.Resources[typeof(Button)],Background=Paint("Soft"),Foreground=Paint("Ink")};
   folder.Click+=delegate{
    using(var f=new System.Windows.Forms.FolderBrowserDialog{Description=Release.Caption+L.T(" • پوشهٔ اختصاصی همراه را انتخاب کنید"),ShowNewFolderButton=false}){
     if(f.ShowDialog()!=System.Windows.Forms.DialogResult.OK)return;
     try{
      var path=f.SelectedPath;
      Engine.Guard(path,true);
      if(row.Tree&&Engine.CI.Equals(path,row.Target))throw new Exception(L.T("این پوشه از قبل محدودهٔ اصلی است."));
      string key="dir:"+path;
      var existing=checks.FirstOrDefault(c=>Engine.CI.Equals(c.Tag,key));
      if(existing!=null)existing.IsChecked=true;else append(key,L.T("پوشهٔ همراه"),true);
      category="";search.Text="";refresh();scroll.ScrollToEnd();
     }catch(Exception ex){Prompt(ex.Message,false,false,false,d);}
    }
   };
   var manual=new Button{Content=L.T("افزودن فایل دیگر"),Style=(Style)w.Resources[typeof(Button)],Background=Paint("Soft"),Foreground=Paint("Ink")};
   manual.Click+=delegate{
    var f=new OpenFileDialog{Title=Release.Caption+L.T(" • فایل‌های همراه"),Filter=L.T("فایل اجرایی|*.exe;*.com;*.scr"),Multiselect=true};
    if(f.ShowDialog(d)!=true)return;
    category="";search.Text="";
    foreach(var p in f.FileNames)try{
     Engine.Guard(p,false);
     var existing=checks.FirstOrDefault(c=>Engine.CI.Equals(c.Tag,p));
     if(existing==null)append(p,L.T("انتخاب دستی"),true);else existing.IsChecked=true;
    }catch(Exception ex){Prompt(ex.Message,false,false,false,d);}
    refresh();scroll.ScrollToEnd();
   };
   var ok=new Button{Content=L.T("ذخیرهٔ تنظیمات"),Style=(Style)w.Resources[typeof(Button)],Background=Paint("Soft"),Foreground=Paint("Ink")};
   ok.Click+=delegate{d.DialogResult=true;};
   bool launch=false;
   var strict=new Button{Content=L.T("اجرای سخت‌گیرانه"),Style=(Style)w.Resources[typeof(Button)],Background=Paint("Soft"),Foreground=Paint("Ink"),IsEnabled=row.Block,ToolTip=L.T("پس از ذخیرهٔ پیوست‌ها و قطع ردیف استفاده کنید")};
   strict.Click+=delegate{
    var selected=checks.Where(c=>c.IsChecked==true).Select(c=>(string)c.Tag);
    if(row.AutoStrict!=(auto.IsChecked==true)||!new HashSet<string>(selected,Engine.CI).SetEquals(options.Keys.Where(k=>current(k)))){
     Prompt(L.T("ابتدا تغییرات پیوست‌ها را ذخیره کنید."),false,false,false,d);return;
    }
    launch=true;d.DialogResult=false;
   };
   var links=new WrapPanel{Margin=new Thickness(0,0,0,9)};
   foreach(bool login in new[]{false,true}){
    var link=new Button{Content=login?L.T("محفظه در آغاز ویندوز"):L.T("میان‌بر محفظه روی دسکتاپ"),Style=(Style)w.Resources[typeof(Button)],Background=Paint("Hint"),Foreground=Paint("Link"),IsEnabled=row.Block&&row.AutoStrict&&!row.IsolatedOnly};
    link.Click+=delegate{
     if(auto.IsChecked!=true||!new HashSet<string>(checks.Where(c=>c.IsChecked==true).Select(c=>(string)c.Tag),Engine.CI).SetEquals(options.Keys.Where(k=>current(k)))){
      Prompt(L.T("ابتدا تنظیمات را ذخیره کنید."),false,false,false,d);return;
     }
     MakeLink(d,row,login);
    };
    links.Children.Add(link);
   }
   links.Children.Add(new TextBlock{Text=L.T("پس از ذخیره و قطع فعال می‌شود. میان‌بر عادی محفظه ندارد."),VerticalAlignment=VerticalAlignment.Center,Foreground=Paint("Muted")});
   var addFiles=new WrapPanel{Margin=new Thickness(0,0,0,9)};
   addFiles.Children.Add(folder);addFiles.Children.Add(manual);
   addFiles.Children.Add(new TextBlock{Text=Words("افزودن پیوست به همین برنامه","Attach to this app"),Foreground=Paint("Muted"),VerticalAlignment=VerticalAlignment.Center});
   ok.Background=System.Windows.Media.Brushes.Teal;ok.Foreground=System.Windows.Media.Brushes.White;
   buttons.Children.Add(ok);
   buttons.Children.Add(new Button{Content=L.T("انصراف"),IsCancel=true,Style=(Style)w.Resources[typeof(Button)],Background=Paint("Soft"),Foreground=Paint("Ink")});
   strict.Margin=new Thickness(16,0,16,0);
   buttons.Children.Add(strict);
   foreach(var el in new FrameworkElement[]{note,auto,links,addFiles,filter,search,buttons}){DockPanel.SetDock(el,el==buttons?Dock.Bottom:Dock.Top);panel.Children.Add(el);}
   panel.Children.Add(scroll);d.Content=panel;
   if(d.ShowDialog()!=true){if(launch)System.Threading.SynchronizationContext.Current.Post(delegate{RunStrict();},null);return;}
   var nextFiles=checks.Where(c=>c.IsChecked==true).Select(c=>(string)c.Tag).ToList();
   if(row.Block&&!Ask((auto.IsChecked==true?L.T("برای تمام مسیرهای اجرایی این ردیف، منع ساخت فرزند در اجراهای بعدی فعال می‌شود. برنامه‌های چندفرایندی ممکن است کار نکنند."):L.T("منع فرزند این ردیف برداشته می‌شود و قوانین شبکه باقی می‌مانند."))+L.T("\nاین تغییر برای همهٔ کاربران ویندوز است. ادامه می‌دهید؟\n")+string.Join("\n",checks.Where(c=>c.IsChecked==true).Select(c=>c.Content.ToString()))))return;
   row.AutoReviewed=true;row.AutoStrict=auto.IsChecked==true;
   row.Services=nextFiles.Where(k=>k.StartsWith("svc:")).Select(k=>k.Substring(4)).ToList();
   row.Folders=nextFiles.Where(k=>k.StartsWith("dir:")).Select(k=>k.Substring(4)).ToList();
   row.Extras=nextFiles.Where(k=>!k.StartsWith("svc:")&&!k.StartsWith("dir:")).ToList();
  }catch(Exception ex){Say(ex.Message);return;}
  finally{busy=false;Get<Grid>("PanelBody").IsEnabled=true;tick.Start();}
  Sync(true);
 }
}
