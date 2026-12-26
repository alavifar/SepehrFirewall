using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Security.Principal;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Threading.Tasks;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;
using System.ServiceProcess;
using Forms=System.Windows.Forms;

[assembly:AssemblyCompany("Tick Lab")]

partial class App{
 Window w; List<Entry> rows; bool _busy,geo,fetching;
 bool busy{get{return _busy;}set{_busy=value;Btn("Options").IsEnabled=Btn("Help").IsEnabled=Btn("LanguageButton").IsEnabled=Btn("Theme").IsEnabled=!value;}} DateTime next;
 DispatcherTimer tick=new DispatcherTimer{Interval=TimeSpan.FromSeconds(30)};
 T Get<T>(string name) where T:class{return w.FindName(name) as T;}
 TextBlock Text(string n){return Get<TextBlock>(n);}
 Button Btn(string n){return Get<Button>(n);}
 DataGrid Table{get{return Get<DataGrid>("Table");}}
 void Say(string s){Prompt(s,false,false);}
 bool Ask(string s){return Prompt(s,true,false)==MessageBoxResult.Yes;}
 [STAThread] public static int Main(string[] args){
  try{
   L.English=args.Contains("--preview")||args.Contains("--test")||args.Contains("--startup-test")
    ?args.Contains("--en"):object.Equals(ReadSetting(@"HKEY_CURRENT_USER\"+Settings,"Language"),"en");
   if(args.Length>0&&args[0]=="--isolated")return FromIsolatedLink(args);
   if(args.Length>0&&args[0]=="--strict")return FromLink(args);
   if(args.Contains("--startup-test")){new Application();var startup=new App();startup.Init(false);startup.ShowRows();startup.CheckLanguages();startup.CheckViews();return 0;}
   if(args.Contains("--addresses")){var all=Addresses();var best=BestRoute();Console.Error.WriteLine("LAN="+LocalAddress(all,best)+" Route="+all.FirstOrDefault(a=>a.Index==best));return 0;}
   if(args.Contains("--probe"))return Tests.Probe();if(args.Contains("--test")){Tests.Run();return 0;}
   if(args.Contains("--integration")){try{return Tests.Integration();}catch(Exception exc){return exc.HResult;}}if(args.Contains("--check")){Engine.Check();return 0;} var demo=args.Contains("--preview");
   if(!demo&&!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator)){
    Process.Start(new ProcessStartInfo(Engine.Self){UseShellExecute=true,Verb="runas"});return 0;
   }
   bool first;
   using(var gate=new Mutex(true,@"Global\Sepehr.PFW.1"+(demo?".Demo":""),out first)){
    if(!first){MessageBox.Show(L.T("یک نسخه از سپهر در حال اجراست."),Release.Caption);return 1;}
    var application=new Application();
    var app=new App();app.Init(demo);
    if(demo){app.ChooseView(args.Contains("--pro"));if(args.Contains("--light")){app.mode=1;app.ApplyTheme();}app.Render();return 0;}
    application.Run(app.w);
   }
   return 0;
  }catch(Exception ex){if(args.Length>0)Console.Error.WriteLine(ex);else MessageBox.Show(L.T("اجرای سپهر ممکن نشد.\n")+ex.Message,Release.Caption);return 1;}
 }
 BitmapImage logo;
 void Init(bool demo){
  using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Main.xaml"))w=(Window)XamlReader.Load(stream);
  w.Title=Release.Caption+L.T("  |  دیوارهٔ آتش شخصی");Text("ProductTitle").Text=Release.Caption;
  logo=new BitmapImage();
  using(var img=Assembly.GetExecutingAssembly().GetManifestResourceStream("TickLab.png")){
   logo.BeginInit();logo.CacheOption=BitmapCacheOption.OnLoad;logo.StreamSource=img;logo.EndInit();logo.Freeze();
  }
  using(var ico=Assembly.GetExecutingAssembly().GetManifestResourceStream("Sepehr.ico")){
   var frames=new IconBitmapDecoder(ico,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad).Frames;
   w.Icon=frames.First(f=>f.PixelWidth==32);
  }
  ThemeInit(demo);LanguageInit(demo);InitPreferences(demo);InitViews(demo);if(demo)return;
  rows=Engine.Read();
  MonitorInit();Btn("Verify").Click+=delegate{Verify();};
  Btn("Offline").Click+=delegate{Offline();};
  Btn("StrictRun").Click+=delegate{RunStrict();};
  Btn("Helpers").Click+=delegate{Helpers();};
  Btn("Apps").Click+=async delegate{
   try{
    Btn("AddMenu").IsEnabled=Btn("LanguageButton").IsEnabled=Btn("Apps").IsEnabled=false;
    var list=await Task.Run(()=>Engine.Catalog());
    var item=Pick(list);
    if(item==null)return;
    if(item.Target==""){Say(L.T("مسیر نصب در ویندوز ثبت نشده است. فایل اجرایی را انتخاب کنید."));BrowseFile(item.Name);}
    else if(item.Tree)Add(item.Name,item.Target,true);
    else FileChoice(item.Name,item.Target);
   }catch(Exception x){Say(x.Message);}finally{Btn("AddMenu").IsEnabled=Btn("Apps").IsEnabled=true;Btn("LanguageButton").IsEnabled=!busy;}
  };
  Btn("Folder").Click+=delegate{
   using(var d=new Forms.FolderBrowserDialog{Description=Release.Caption+L.T(" • پوشهٔ اختصاصی برنامه را انتخاب کنید"),ShowNewFolderButton=false})
   if(d.ShowDialog()==Forms.DialogResult.OK)Add(Path.GetFileName(d.SelectedPath),d.SelectedPath,true);
  };
  Btn("FileBtn").Click+=delegate{BrowseFile(null);};
  Btn("Stop").Click+=delegate{Change(true,false,false);};
  Btn("Allow").Click+=delegate{Change(false,false,false);};
  Btn("StopAll").Click+=delegate{Change(true,true,false);};
  Btn("FreeAll").Click+=delegate{Change(false,true,false);};
  Btn("Delete").Click+=delegate{Change(false,false,true);};
  Btn("Details").Click+=delegate{Details();};
  Table.MouseDoubleClick+=(sender,ev)=>{if(ev.ChangedButton!=System.Windows.Input.MouseButton.Left||RowAt(ev)==null)return;var r=Table.SelectedItem as Entry;if(r==null||!r.Incomplete)Details();};
  Btn("Refresh").Click+=delegate{next=DateTime.MinValue;Network();Sync(false);};
  Btn("Help").Click+=delegate{Prompt(Words("نمای ساده برای افزودن، قطع و رفع قطع است. برای فایل و پوشه از «افزودن برنامه» استفاده کنید. برای جزئیات، آیکون یا حذف روی ردیف راست‌کلیک کنید. اگر مسیر برنامه تغییر کرده، روی ردیف «بررسی ناقص» راست‌کلیک کنید و «اصلاح مسیر» را بزنید. پیش از تأیید، برنامه را ببندید و مسیر و فایل‌های پیشنهادی را بررسی کنید. برای جدا شدن از سرویس‌های مشترک روی ردیف مسدود راست‌کلیک و «فقط اجرای جدا در سپهر» را فعال کنید. فقط از اجرای جدا یا میان‌بر تازه استفاده کنید. اجرای مستقیم فایل روی میزبان شامل این گزینه نیست. پیش از قطع، سرویس‌های پیشنهادی را بررسی کنید. برای ردیف‌های قبلی از «تطبیق با ویندوز» و «حالت پیشرفته» استفاده کنید. برای ابزارهای کل فهرست، تطبیق قوانین، حالت پیشرفته و اجرای محدود به نمای حرفه‌ای بروید.","In Simple view, use Add app to choose installed apps, files or folders. Select rows to block or unblock. Right-click for details, icon settings or removal. After an update, right-click an Incomplete row and choose Repair path. Close the target app and check the proposed paths before confirming. For shared services, right-click a blocked row and enable Isolated launches only in Sepehr. Use the isolated command or its new shortcut. Direct host launches are outside this setting. Review suggested services before blocking. For existing blocks, use Verify rules and Advanced. Switch to Professional for bulk actions, verification, advanced settings and restricted launches.")+"\n\n"+L.T("ردیف جدید ابتدا آزاد است. پس از بررسی جزئیات، «قطع» را بزنید. قوانین برای ورود و خروج در تمام نمایه‌ها باقی می‌مانند. پیش از قطع، برنامهٔ هدف را کاملاً ببندید و بعد از تأیید قوانین دوباره اجرا کنید.\n\nدر «تنظیمات» فاصلهٔ پایش و آیکون ردیف را تغییر دهید. برای راهنمای رفع «بررسی ناقص» روی ردیف کلیک کنید. تغییرات پوشه جداگانه پایش می‌شوند. فایل جدید ممکن است پیش از پایش متصل شود. برای افزودن مسیرهای بیرونی «حالت پیشرفته» و برای جداسازی شبکه «اجرای ایزوله» را انتخاب کنید. اجرای ایزوله فقط نسخهٔ داخل محیط موقت را پوشش می‌دهد. «ثبت محلی» یعنی مشخصات قوانین محلی خوانده شده است و تضمین قطع تمام ترافیک نیست.\n\nبرای منع فرزند از همهٔ میان‌برها، حفاظت خودکار را در حالت پیشرفته ذخیره کنید و پیش از اجرای مجدد تطبیق را بزنید. برای محفظهٔ جداگانه، یک ردیف مسدود را انتخاب و «اجرای سخت‌گیرانه» را بزنید. در حالت پیشرفته می‌توانید برای دسکتاپ یا آغاز ویندوز میان‌بر محفظه بسازید. اجرای مستقیم و میان‌برهای عادی محفظه ندارند.\n\nبرای پاک‌سازی قوانین، رفع قطع همه را بزنید و نتیجه را بررسی کنید. برای حذف اطلاعات فهرست، همهٔ ردیف‌ها را انتخاب و حذف کنید."),false,false,true);};
  Btn("Geo").Click+=delegate{
   if(geo)geo=false;
   else geo=Ask(L.T("برای دریافت آی‌پی عمومی و موقعیت تقریبی، هر پنج دقیقه در این نشست به ipinfo.io درخواست ارسال شود؟ سرویس آی‌پی خروجی شما را می‌بیند. برای توقف دوباره همین دکمه را بزنید."));
   next=DateTime.MinValue;Network();
  };
  w.Closing+=(s,e)=>{if(busy){e.Cancel=true;return;}if(rows.Any(r=>r.Block))e.Cancel=!Ask(L.T("قوانین قبلی باقی می‌مانند. با بستن سپهر، شناسایی فایل‌های جدید متوقف می‌شود. خارج می‌شوید؟"));};
  w.Loaded+=delegate{Network();Sync(false);tick.Tick+=delegate{if(busy||!w.IsEnabled)return;Sync(false);};tick.Start();networkTick.Start();};
 }
 void BrowseFile(string title){
  var d=new Microsoft.Win32.OpenFileDialog{Title=Release.Caption+L.T(" • انتخاب فایل"),Filter=L.T("فایل اجرایی|*.exe;*.com;*.scr"),CheckFileExists=true};
  if(d.ShowDialog(w)==true)FileChoice(title??Path.GetFileNameWithoutExtension(d.FileName),d.FileName);
 }
 void FileChoice(string name,string path){
  var res=Prompt(L.T("پوشه و تمام زیرپوشه‌های این فایل هم بررسی شوند؟\nبله برای پوشهٔ اختصاصی برنامه و خیر برای همین فایل\n\n")+Path.GetDirectoryName(path),true,true);
  if(res==MessageBoxResult.Yes)Add(name,Path.GetDirectoryName(path),true);
  if(res==MessageBoxResult.No)Add(name,path,false);
 }
 Entry Pick(List<Entry> list){
  var dialog=new Window{Owner=w,Title=Release.Caption+L.T("  |  برنامه‌های نصب‌شده و در حال اجرا"),Width=790,Height=540,WindowStartupLocation=WindowStartupLocation.CenterOwner,FlowDirection=L.Direction,FontFamily=w.FontFamily,FontSize=15,Background=w.Background};
  var layout=new DockPanel{Margin=new Thickness(18)};
  var search=new TextBox{Background=Paint("Card"),Foreground=Paint("Ink"),Padding=new Thickness(10),Margin=new Thickness(0,8,0,10)};
  var box=new ListBox{Background=Paint("Card"),Foreground=Paint("Ink"),ItemsSource=list,Padding=new Thickness(6)};
  var label=new TextBlock{Text=L.T("نام برنامه یا بخشی از مسیر را بنویسید"),Foreground=Paint("Ink")};
  var ok=new Button{Content=L.T("انتخاب برنامه"),IsDefault=true,Background=Paint("Soft"),Foreground=Paint("Ink"),Style=(Style)w.Resources[typeof(Button)],Margin=new Thickness(0,10,0,0)};
  foreach(var c in new FrameworkElement[]{label,search,ok}){DockPanel.SetDock(c,c==ok?Dock.Bottom:Dock.Top);layout.Children.Add(c);}
  layout.Children.Add(box);dialog.Content=layout;
  search.TextChanged+=delegate{box.ItemsSource=list.Where(a=>a.ToString().IndexOf(search.Text.Trim(),StringComparison.CurrentCultureIgnoreCase)>=0).ToList();box.SelectedIndex=0;};
  ok.Click+=delegate{if(box.SelectedItem!=null)dialog.DialogResult=true;};
  box.MouseDoubleClick+=delegate{if(box.SelectedItem!=null)dialog.DialogResult=true;};
  dialog.Loaded+=delegate{search.Focus();};
  return dialog.ShowDialog()==true?(Entry)box.SelectedItem:null;
 }
 async void Add(string name,string path,bool tree){
  if(busy)return;
  var e=new Entry{Name=name,Target=path,Tree=tree};
  if(rows.Any(a=>Engine.CI.Equals(a.Target,path))){Say(L.T("این مسیر در فهرست هست."));return;}
  busy=true;Get<Grid>("PanelBody").IsEnabled=false;Text("Log").Text=L.T("در حال بررسی مسیرها…");
  try{await Task.Run(()=>Engine.Scan(e));}finally{busy=false;Get<Grid>("PanelBody").IsEnabled=true;}
  if(e.Count==0){Text("Log").Text=e.Warning;Say(e.Warning);return;}
  if(!Ask(name+"\n"+path+"\n\n"+e.Count+L.T(" فایل اجرایی شناسایی شد. ")+e.Warning+L.T("\nبه فهرست اضافه شود؟ هنوز محدودیتی اعمال نمی‌شود."))){Text("Log").Text=L.T("افزودن لغو شد.");return;}
  rows.Add(e);Sync(true);
 }
 void Details(){
  var e=Table.SelectedItem as Entry;if(e==null){Say(L.T("ابتدا یک ردیف را انتخاب کنید."));return;}
  var d=new Window{Owner=w,Title=Release.Caption+"  |  "+e.DisplayName,FlowDirection=L.Direction,Width=800,Height=480,WindowStartupLocation=WindowStartupLocation.CenterOwner,FontFamily=w.FontFamily,FontSize=14};
  var plan=Engine.Plan(rows);
  string info=e.DisplayName+"  •  "+e.Mode+"  •  "+e.Status+"\r\n"+e.Target+"\r\n"+e.Warning+"\r\n";
  if(e.RestrictedPid!=0)info+=L.T("آخرین اجرای سخت‌گیرانه در این نشست • شناسهٔ فرایند ")+e.RestrictedPid+L.T(" (ممکن است بسته شده باشد)\r\n");
  if(e.AutoStrict)info+=L.T("حفاظت خودکار • منع فرزند مستقیم در اجرای بعدی مسیرهای ثبت‌شدهٔ مسدود\r\n");
  foreach(var file in e.Pending)info+=L.T("فرزند بدون قانون سپهر    ")+file+"\r\n";
  foreach(var f in e.Folders)info+=L.T("پوشهٔ همراه    ")+f+"\r\n";
  foreach(var id in e.Services)info+=L.T("سرویس    ")+id+"\r\n";
  var owners=rows.Where(r=>r.Block).SelectMany(r=>r.Known.Select(p=>new {Path=p,Name=r.DisplayName})).ToLookup(x=>x.Path,x=>x.Name,Engine.CI);
  d.Content=new TextBox{Background=Paint("Card"),Foreground=Paint("Ink"),Text=info+"\r\n"+string.Join("\r\n",e.Known.Select(p=>(plan.ContainsKey(Engine.Id(p,2))?L.T("[قطع به درخواست ")+string.Join(L.T("، "),owners[p])+"]  ":L.T("[بدون درخواست سپهر]  "))+p)),IsReadOnly=true,Padding=new Thickness(14),HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
  d.ShowDialog();
 }
 async void Change(bool block,bool all,bool delete){
  if(busy||isPreview)return;
  var set=all?rows.ToList():Table.SelectedItems.Cast<Entry>().ToList();
  if(set.Count==0){Say(L.T("ردیفی انتخاب نشده است."));return;}
  var chosen=new Dictionary<Entry,Dictionary<string,string>>();
  busy=true;Get<Grid>("PanelBody").IsEnabled=false;
  try{
  if(block){
   var services=await Task.Run(()=>ServiceReview.Read());
   foreach(var row in set){
    var selected=PickServices(row,services);
    if(selected==null)return;
    if(selected.Count>0)chosen.Add(row,selected);
   }
  }
  int count=set.SelectMany(e=>e.Known).Concat(chosen.Values.SelectMany(d=>d.Values)).Distinct(Engine.CI).Count();
  string warning=block&&set.Any(r=>r.AutoStrict)?L.T("اجرای بعدی مسیرهای خودکار، از جمله میان‌بر و آغاز ویندوز، اجازهٔ ایجاد فرزند مستقیم نخواهد داشت. برنامه‌های چندفرایندی ممکن است کار نکنند. ابتدا همهٔ نمونه‌ها را ببندید.\n"):"";
  if(block)warning+=Words("سرویس‌های مستقلِ انتخاب‌نشده ممکن است همچنان ارتباط داشته باشند. موارد دیگر را در حالت پیشرفته بررسی کنید.","Unselected independent services may still communicate. Check other services in Advanced.")+"\n";
  foreach(var pair in chosen)warning+=pair.Key.DisplayName+"\n"+ServiceReview.Describe(pair.Value)+"\n";
  if(!Ask(warning+(delete?L.T("حذف ردیف‌ها و رفع محدودیت اختصاصی آن‌ها"):block?L.T("قطع ورودی و خروجی اینترنت و شبکهٔ محلی"):L.T("رفع قوانین اختصاصی سپهر"))+"\n"+set.Count+L.T(" ردیف و ")+count+L.T(" فایل شناسایی‌شده\n")+string.Join("\n",set.Take(6).Select(e=>e.Target))+(set.Count>6?"\n…":"")+"\n"+(block?L.T("ابتدا برنامه‌های هدف را ببندید. فایل‌های جدید پوشه هم مشمول می‌شوند."):L.T("قوانین مشترک و سایر سیاست‌های ویندوز باقی می‌مانند. رفع قطع، دسترسی به اینترنت را تضمین نمی‌کند."))+L.T("\nادامه می‌دهید؟")))return;
  foreach(var d in chosen.Values)ServiceReview.Check(d);
  foreach(var pair in chosen)pair.Key.Services.AddRange(pair.Value.Keys);
  foreach(var e in set)if(delete)rows.Remove(e);else e.Block=block;
  }catch(Exception ex){Say(ex.Message);return;}
  finally{busy=false;Get<Grid>("PanelBody").IsEnabled=true;}
  Sync(true);
 }
 void ShowRows(){
  foreach(var item in rows)item.SimpleDisplay=!professional;
  foreach(var item in rows)item.Tone=(item.Status==L.T("ثبت محلی")||item.Status==L.T("قطع و منع فرزند"))?(dark?"#4BE0C3":"#04796A"):item.Status==L.T("بدون قانون سپهر")?(dark?"#B5CADF":"#475C77"):(dark?"#FFC37B":"#BA5217");
  var chosen=Table.SelectedItems.Cast<Entry>().ToList();Table.ItemsSource=rows;Table.Items.Refresh();foreach(var e in chosen)if(rows.Contains(e)&&!Table.SelectedItems.Contains(e))Table.SelectedItems.Add(e);
  Get<StackPanel>("Empty").Visibility=rows.Count==0?Visibility.Visible:Visibility.Collapsed;
  UpdateActions();
  int total=rows.Count,blocked=rows.Count(x=>x.Block),files=rows.SelectMany(e=>e.Known).Distinct(Engine.CI).Count();
  Text("Summary").Text=total+Words(" برنامه  •  ",total==1?" app  •  ":" apps  •  ")+blocked+Words(" درخواست قطع",blocked==1?" block requested":" blocks requested")+
   (professional?"  •  "+files+Words(" فایل یکتا",files==1?" file":" files"):"");
 }
 async void Sync(bool save,string success=null){
  if(busy)return;busy=true;
  Get<Grid>("PanelBody").IsEnabled=false;
  Text("Log").Text=L.T("در حال تطبیق قوانین با دیوارهٔ آتش ویندوز…");
  string error=null;
  try{
   if(save)Engine.Save(rows);
   bool watching=UpdateWatch();
   error=await Task.Run(()=>{
    using(var svc=new ServiceController("MpsSvc"))if(svc.Status!=ServiceControllerStatus.Running)throw new Exception(L.T("سرویس دیوارهٔ آتش اجرا نیست."));
    var local=Engine.Sync(rows,false);
    var pending=Discover(rows);
    bool changed=false;
    foreach(var r in rows)if(!r.Pending.SetEquals(r.Unresolved)){
     r.Unresolved=r.Pending.OrderBy(file=>file,Engine.CI).ToList();changed=true;
    }
    if(changed)Engine.Save(rows);
    return local??pending??(watching?null:L.T("پایش فوری بعضی پوشه‌ها فعال نیست. بازبینی دوره‌ای ادامه دارد."));
   });
  }catch(Exception ex){
   error=ex.Message;
   try{rows=Engine.Read();}catch{tick.Stop();}
   foreach(var e in rows){e.Status=L.T("تأیید نشد");e.Tone="#BA5217";}
  }
  try{await Task.Run(()=>{
   string[] running=null;
   foreach(var row in rows){
    try{
     if(row.Warning!=null&&Entry.PackageKey(row.Target)!=null){
      if(running==null)running=Snapshot().Values.Select(v=>v.Item2).ToArray();
      row.FindRunningCopy(running);
     }
     row.CustomIcon=ReadSetting(@"HKEY_CURRENT_USER\"+Settings,"Icon."+Strict.Profile(row.Target)) as string;
    }catch(Exception){}
    row.RefreshIcon();
   }
  });}
  finally{
   ShowRows();busy=false;Get<Grid>("PanelBody").IsEnabled=true;
   Text("Log").SetResourceReference(TextBlock.ForegroundProperty,error==null?"Success":"Failure");
   Text("Log").Text=DateTime.Now.ToString("HH:mm:ss")+"   •   "+(error??success??L.T("تطبیق محلی انجام شد. پایش پوشه‌ها و بازبینی دوره‌ای فعال است."));
   Text("Log").ToolTip=Text("Log").Text;
  }
 }
 async void Network(){
  ReadAddresses();
  bool online=false;
  try{dynamic n=Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("DCB00C01-570F-4A9B-8D69-199FDBA5723B")));online=n.IsConnectedToInternet;Text("Net").Text=online?L.T("●  متصل"):L.T("○  بدون اینترنت");}
  catch{Text("Net").Text=L.T("نامشخص");}
  Text("Net").SetResourceReference(TextBlock.ForegroundProperty,online?"Success":"Failure");
  if(!geo||!online){
   next=DateTime.MinValue;Btn("Geo").Content=geo?L.T("توقف دریافت موقعیت"):L.T("نمایش موقعیت");
   Text("PublicIp").Text=geo?L.T("نامشخص"):L.T("غیرفعال");
   Btn("Geo").ToolTip=null;
   return;
  }
  if(fetching||DateTime.UtcNow<next)return;
  fetching=true;next=DateTime.UtcNow.AddMinutes(5);
  Text("PublicIp").Text="…";Btn("Geo").Content=L.T("در حال دریافت…");
  try{
   var req=WebRequest.CreateHttp("https://ipinfo.io/json"); req.AllowAutoRedirect=false;
   var job=Task.Run(()=>{using(var resp=req.GetResponse())using(var reader=new StreamReader(resp.GetResponseStream()))return Engine.Json().Deserialize<Dictionary<string,string>>(reader.ReadToEnd());});
   if(await Task.WhenAny(job,Task.Delay(8000))!=job){req.Abort();throw new System.TimeoutException();}
   var info=await job;
   if(!geo||next==DateTime.MinValue)return;
   Text("PublicIp").Text=IPAddress.Parse(info["ip"]).ToString();
   Btn("Geo").Content=info["city"]+" · "+info["country"];
   Btn("Geo").ToolTip=L.T("برای توقف دریافت کلیک کنید");
  }catch{if(geo){Text("PublicIp").Text="—";Btn("Geo").Content=L.T("نامشخص • توقف");}}
  finally{fetching=false;}
 }
 void CheckLanguages(){
  bool original=L.English;
  var saved=Engine.Json().Serialize(rows);
  foreach(bool english in new[]{!original,original}){
   L.English=english;
   isPreview=true;
   ApplyLanguage();
   if(Get<System.Windows.Shapes.Path>("HeaderShield").FlowDirection!=FlowDirection.LeftToRight||Table.Columns.Count!=6||Table.Columns.Any(c=>string.IsNullOrWhiteSpace(c.Header as string))||
     (string)Table.Columns[0].Header!=(english?"Application":"نام برنامه")||
     (string)Btn("Help").Content!=(english?"Help":"راهنما")||w.FlowDirection!=L.Direction||
     saved!=Engine.Json().Serialize(rows))throw new Exception("Language switch failed");
  }
 }
 void Render(){
  rows=new List<Entry>();
  foreach(var name in new[]{"Aurora Studio","Atlas Notes","Orbit Updater","Nimbus Player"}){
   int i=rows.Count;
   var e=new Entry{Name=name,Tree=i!=2,Target=@"C:\Apps\"+name+(i==2?@"\Update.exe":""),Block=i%2==0};
   if(i==0)e.Services.Add(L.T("نمونه"));if(i==2)e.Folders.Add(L.T("نمونه"));e.Known=Enumerable.Range(0,new[]{12,5,1,8}[i]).Select(j=>name+j).ToList();
   e.AppIcon=IconArt.Preview(i);
   if(i==3){
    e.Warning=L.T("فایل پیدا نشد.");e.Record(Entry.Problem.Path,e.Target);e.AppIcon=IconArt.Initial(name);
   }
   e.AutoStrict=i==0;e.Status=e.Warning!=null?L.T("بررسی ناقص"):e.AutoStrict?L.T("قطع و منع فرزند"):e.Block?L.T("ثبت محلی"):L.T("بدون قانون سپهر");e.Tone=e.Block?"#04796A":"#475C77";rows.Add(e);
  }
  ShowRows();Table.SelectedIndex=1;Text("Net").Text=L.T("●  متصل");Text("IpTitle").Text=L.T("محلی • وای‌فای");Text("Ip").Text="192.168.1.24";Text("RouteTitle").Text=L.T("مجازی • تونل");Text("Route").Text="10.0.0.8";Text("PublicIp").Text="203.0.113.42";Btn("Geo").Content=L.T("تهران، ایران");
  Text("Log").Text=L.T("پیش‌نمایش با داده‌های نمونه   •   پایش تغییرات پوشه و بازبینی دوره‌ای");
  var v=(FrameworkElement)w.Content;w.Content=null;v.FlowDirection=L.Direction;v.FontFamilyValue(w);
  var size=new Size(1140,720);v.Measure(size);v.Arrange(new Rect(size));v.UpdateLayout();w.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(()=>{}));v.UpdateLayout();
  var bmp=new RenderTargetBitmap(1140,720,96,96,PixelFormats.Pbgra32);var dv=new DrawingVisual();
  using(var c=dv.RenderOpen()){c.DrawRectangle(w.Background,null,new Rect(size));c.DrawRectangle(new VisualBrush(v),null,new Rect(size));}
  bmp.Render(dv);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bmp));
  using(var f=File.Create("preview"+(professional?"-pro":"")+(L.English?"-en":"")+(dark?"":"-light")+".png"))encoder.Save(f);
 }
}
static class PreviewStyle{
 public static void FontFamilyValue(this FrameworkElement element,Window window){
  element.Resources=window.Resources;TextElementHelper(element,window);
 }
 static void TextElementHelper(FrameworkElement e,Window w){
  e.SetValue(System.Windows.Documents.TextElement.FontFamilyProperty,w.FontFamily);
  e.SetValue(System.Windows.Documents.TextElement.FontSizeProperty,w.FontSize);
  e.SetValue(System.Windows.Documents.TextElement.ForegroundProperty,w.Foreground);
 }
}
