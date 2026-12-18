using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Win32;
using System.IO;
using System.Linq;

internal sealed class Preferences {
 public int ScanSeconds=30,NetworkSeconds=30;
 public bool Compact;
 internal static bool Seconds(string input,out int seconds){
  var digits=new string((input??"").Trim().Select(c=>c>='۰'&&c<='۹'?(char)('0'+c-'۰'):c>='٠'&&c<='٩'?(char)('0'+c-'٠'):c).ToArray());
  return int.TryParse(digits,System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out seconds)&&seconds>=5&&seconds<=3600;
 }
 internal static Preferences Decode(object raw){
  try{
   var p=Engine.Json().Deserialize<Preferences>((string)raw);
   if(p!=null&&p.ScanSeconds>=5&&p.ScanSeconds<=3600&&p.NetworkSeconds>=5&&p.NetworkSeconds<=3600)return p;
  }catch(Exception){}
  return new Preferences();
 }
}
partial class App {
 readonly DispatcherTimer networkTick=new DispatcherTimer();
 Preferences prefs=new Preferences();
 internal static string Words(string fa,string en){return L.English?en:fa;}
 void ApplyPreferences(Preferences value){
  prefs=value;
  tick.Interval=TimeSpan.FromSeconds(value.ScanSeconds);
  networkTick.Interval=TimeSpan.FromSeconds(value.NetworkSeconds);
  Table.RowHeight=value.Compact?40:55;
 }
 void InitPreferences(bool demo){
  ApplyPreferences(demo?new Preferences():Preferences.Decode(ReadSetting(@"HKEY_CURRENT_USER\"+Settings,"Preferences")));
  Btn("Options").Click+=delegate{if(!busy)ShowPreferences();};
  if(!demo){
   networkTick.Tick+=delegate{if(w.IsEnabled){if(mode==2&&!busy)ApplyTheme();Network();}};
   w.Closed+=delegate{networkTick.Stop();};
  }
   Table.AddHandler(System.Windows.Input.Mouse.PreviewMouseUpEvent,new System.Windows.Input.MouseButtonEventHandler((sender,args)=>{
    if(args.ChangedButton!=System.Windows.Input.MouseButton.Left||busy||System.Windows.Input.Keyboard.Modifiers!=System.Windows.Input.ModifierKeys.None)return;
    var source=args.OriginalSource as DependencyObject;
    var container=source==null?null:ItemsControl.ContainerFromElement(Table,source) as DataGridRow;
    if(container==null&&Table.IsMouseOver){
     var hit=Table.InputHitTest(args.GetPosition(Table)) as DependencyObject;
     if(hit!=null)container=ItemsControl.ContainerFromElement(Table,hit) as DataGridRow;
    }
    var row=container==null?null:container.Item as Entry;
    if(row==null||!row.Incomplete||!container.IsSelected)return;
    w.Dispatcher.BeginInvoke(DispatcherPriority.Input,new Action(()=>{if(!busy&&w.IsEnabled&&!ended&&row.Incomplete)Say(row.RepairMessage());}));
   }),true);
 }
 Button ActionButton(string caption,bool primary=false){
  return new Button{Content=caption,Style=(Style)w.Resources[typeof(Button)],Background=primary?System.Windows.Media.Brushes.Teal:Paint("Soft"),Foreground=primary?System.Windows.Media.Brushes.White:Paint("Ink"),MinWidth=88};
 }
 TextBlock LabelText(string text,bool bold=false){
  return new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,Foreground=Paint(bold?"Ink":"Muted"),FontWeight=bold?FontWeights.Bold:FontWeights.Normal,Margin=new Thickness(0,3,0,7)};
 }
 void ShowPreferences(){
  var row=Table.SelectedItems.Count==1?Table.SelectedItem as Entry:null;
  var title=Words("تنظیمات شخصی","Preferences");
  var d=new Window{Owner=w,Icon=w.Icon,Title=Release.Caption+"  |  "+title,FlowDirection=L.Direction,FontFamily=w.FontFamily,FontSize=16,Background=Paint("CanvasBg"),Foreground=Paint("Ink"),WindowStartupLocation=WindowStartupLocation.CenterOwner,Width=620,SizeToContent=SizeToContent.Height,MaxHeight=SystemParameters.WorkArea.Height*.89,ResizeMode=ResizeMode.NoResize};
  var panel=new StackPanel{Margin=new Thickness(22)};
  var heading=LabelText(title,true);heading.FontSize=23;panel.Children.Add(heading);
  var rates=new StackPanel();
  Func<string,int,TextBox> field=(caption,current)=>{
   var box=new TextBox{Text=current.ToString(),Width=86,Padding=new Thickness(8,5,8,5),TextAlignment=TextAlignment.Center,FlowDirection=FlowDirection.LeftToRight,Background=Paint("Soft"),Foreground=Paint("Ink"),BorderThickness=new Thickness(0),MaxLength=6};
   System.Windows.Automation.AutomationProperties.SetName(box,caption);
   var line=new DockPanel{Margin=new Thickness(0,3,0,8)};
   DockPanel.SetDock(box,Dock.Right);line.Children.Add(box);line.Children.Add(LabelText(caption,true));rates.Children.Add(line);
   return box;
  };
  var scan=field(Words("بازبینی برنامه‌ها و قوانین محلی (ثانیه)","App and local rule check (seconds)"),prefs.ScanSeconds);
  var net=field(Words("وضعیت اینترنت و نشانی‌های شبکه (ثانیه)","Internet status and network addresses (seconds)"),prefs.NetworkSeconds);
  rates.Children.Add(LabelText(Words("از ۵ تا ۳۶۰۰ ثانیه • پیش‌فرض ۳۰ ثانیه. پایش تغییر پوشه‌ها مستقل است. تطبیق با ویندوز دستی است. دریافت اختیاری موقعیت حداکثر هر پنج دقیقه به‌طور دوره‌ای انجام می‌شود.","5–3600 seconds • Default 30. Folder events are independent. Verify rules remains manual. Optional scheduled location requests run at most every five minutes.")));
  var compact=new CheckBox{Content=Words("ردیف‌های فشرده در جدول","Compact table rows"),IsChecked=prefs.Compact,Foreground=Paint("Ink"),Margin=new Thickness(0,8,0,4)};
  rates.Children.Add(compact);
  panel.Children.Add(new Border{Background=Paint("Card"),CornerRadius=new CornerRadius(12),Padding=new Thickness(16),Child=rates});
  var icons=new StackPanel();
  icons.Children.Add(LabelText(Words("آیکون ردیف انتخابی","Selected entry icon"),true));
  string icon=row==null?null:row.CustomIcon;
  var source=LabelText("");icons.Children.Add(source);
  Action refresh=()=>source.Text=row==null?Words("ابتدا یک ردیف در جدول انتخاب کنید.","Select one entry in the table first."):row.DisplayName+"  •  "+(icon??Words("انتخاب خودکار","Automatic"));
  refresh();
  var choose=ActionButton(Words("انتخاب آیکون","Choose icon"));
  var auto=ActionButton(Words("انتخاب خودکار","Automatic"));
  choose.IsEnabled=auto.IsEnabled=row!=null;
  choose.Click+=delegate{
   var file=new OpenFileDialog{Title=Release.Caption+" • "+choose.Content,Filter=Words("آیکون یا برنامه","Icon or app")+"|*.ico;*.exe",CheckFileExists=true};
   if(file.ShowDialog(d)!=true)return;
   if(!Entry.ValidIcon(file.FileName)){Prompt(Words("آیکون خوانده نشد. یک فایل آیکون یا برنامهٔ محلی دارای نشان را انتخاب کنید.","Could not read the icon. Choose a local icon or executable with an icon."),false,false,false,d);return;}
   icon=file.FileName;refresh();
  };
  auto.Click+=delegate{icon=null;refresh();};
  var iconButtons=new WrapPanel();iconButtons.Children.Add(choose);iconButtons.Children.Add(auto);icons.Children.Add(iconButtons);
  icons.Children.Add(LabelText(Words("این انتخاب فقط ظاهر جدول را تغییر می‌دهد.","This changes only the table image.")));
  panel.Children.Add(new Border{Background=Paint("Card"),CornerRadius=new CornerRadius(12),Padding=new Thickness(16),Margin=new Thickness(0,12,0,0),Child=icons});
  var actions=new WrapPanel{Margin=new Thickness(0,16,0,0)};
  var save=ActionButton(L.T("ذخیرهٔ تنظیمات"),true);var cancel=ActionButton(L.T("انصراف"));var reset=ActionButton(Words("پیش‌فرض پایش و جدول","Reset timing and rows"));
  cancel.IsCancel=true;save.IsDefault=true;
  reset.Click+=delegate{scan.Text=net.Text="30";compact.IsChecked=false;};
  save.Click+=delegate{
   var value=new Preferences{Compact=compact.IsChecked==true};
   if(!Preferences.Seconds(scan.Text,out value.ScanSeconds)||!Preferences.Seconds(net.Text,out value.NetworkSeconds)){
    Prompt(Words("هر دو فاصله باید عدد صحیح بین ۵ تا ۳۶۰۰ ثانیه باشند.","Enter whole numbers between 5 and 3600 for both intervals."),false,false,false,d);return;
   }
   try{
    if(!isPreview)using(var key=Registry.CurrentUser.CreateSubKey(Settings)){
     if(row!=null&&icon!=row.CustomIcon){
      var name="Icon."+Strict.Profile(row.Target);
      if(icon==null)key.DeleteValue(name,false);else key.SetValue(name,icon,RegistryValueKind.String);
     }
     key.SetValue("Preferences",Engine.Json().Serialize(value));
    }
    ApplyPreferences(value);
    if(row!=null&&icon!=row.CustomIcon){row.CustomIcon=icon;row.RefreshIcon();ShowRows();}
    d.DialogResult=true;
   }catch(Exception ex){Prompt(L.T("ذخیرهٔ تنظیمات ظاهری ممکن نشد.")+"\n"+ex.Message,false,false,false,d);}
  };
  actions.Children.Add(save);actions.Children.Add(cancel);actions.Children.Add(reset);panel.Children.Add(actions);
  d.Content=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
  d.ShowDialog();
 }
}
