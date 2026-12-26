using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using Microsoft.Win32;
partial class App{
 const string Settings=@"Software\TickLab\Sepehr";
 int mode;bool dark;
 Brush Paint(string key){return (Brush)w.Resources[key];}
 static object ReadSetting(string key,string value){
  try{return Registry.GetValue(key,value,0);}
  catch(System.Security.SecurityException){return 0;}
  catch(UnauthorizedAccessException){return 0;}
 }
 void SavePreference(string key,object value){
  try{using(var k=Registry.CurrentUser.CreateSubKey(Settings))k.SetValue(key,value);}
  catch(Exception e){Say(L.T("ذخیرهٔ تنظیمات ظاهری ممکن نشد.")+"\n"+e.Message);}
 }
 void ApplyTheme(){
  dark=mode==0||(mode==2&&!object.Equals(ReadSetting(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme"),1));
  var keys="CanvasBg Card Ink Muted Soft Hint Link Header Seal Success GeoBg Failure SelectedRow".Split(' ');
  var colors=(dark?"#091420 #101F2E #E8F2FF #ADC3D9 #203549 #15374B #59D8E9 #112940 #31D2BC #66EDD1 #21425E #FFB399 #183B52":"#F2F5F9 #FFFFFF #172D48 #506880 #E6EDF6 #DFEBF9 #0666AB #FFFFFF #087668 #00695C #DCEBFA #A63423 #DBEBFD").Split(' ');
  for(int i=0;i<keys.Length;i++)w.Resources[keys[i]]=new SolidColorBrush((Color)ColorConverter.ConvertFromString(colors[i]));
  Btn("Theme").Content=L.T("پوسته • ")+new[]{L.T("تاریک"),L.T("روشن"),L.T("سیستم")}[mode];
  if(viewsReady)ApplyView();else if(rows!=null)ShowRows();
 }
 void ThemeInit(bool demo){
  if(!demo){
   object saved=ReadSetting(@"HKEY_CURRENT_USER\"+Settings,"Theme");
   mode=saved is int?(int)saved:0;
  }
  if(mode<0||mode>2)mode=0;
  ApplyTheme();
  Btn("Theme").Click+=delegate{
   mode=(mode+1)%3;ApplyTheme();
   if(!demo)SavePreference("Theme",mode);

  };
 }
 MessageBoxResult Prompt(string message,bool confirm,bool cancel,bool help=false,Window parent=null){
  var d=new Window{Title=Release.Caption+(help?"  |  "+L.T("راهنما"):""),Owner=parent??w,Icon=w.Icon,WindowStartupLocation=WindowStartupLocation.CenterOwner,Width=565,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,FlowDirection=L.Direction,FontFamily=w.FontFamily,FontSize=17,Background=Paint("Card"),Foreground=Paint("Ink")};
  var panel=new StackPanel{Margin=new Thickness(24)};
  var body=new TextBlock{Text=message,TextWrapping=TextWrapping.Wrap,LineHeight=28};
  var content=new StackPanel();
  content.Children.Add(body);
  if(help){
   var footer=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,18,0,4)};
   footer.Children.Add(new Image{Source=logo,Width=34,Height=34,Margin=new Thickness(0,0,8,0)});
   var line=new TextBlock{Text=L.T("تهیه شده در گروه تیک لب - ادمین علوی فر   "),FontSize=16,Foreground=Paint("Muted"),VerticalAlignment=VerticalAlignment.Center};
   var id=new System.Windows.Documents.Span{FlowDirection=FlowDirection.LeftToRight};
   id.Inlines.Add("Telegram:");
   var link=new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run("ShrAlavifar")){Foreground=Paint("Link")};
   link.Click+=delegate{try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://t.me/ShrAlavifar"){UseShellExecute=true});}catch{Prompt(L.T("پیوند تلگرام باز نشد."),false,false,false,d);}};
   id.Inlines.Add(link);line.Inlines.Add(id);footer.Children.Add(line);content.Children.Add(footer);
  }
  panel.Children.Add(new ScrollViewer{Content=content,MaxHeight=390,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
  var buttons=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,20,0,0)};
  var answer=MessageBoxResult.Cancel;
  foreach(var value in cancel?new[]{MessageBoxResult.Yes,MessageBoxResult.No,MessageBoxResult.Cancel}:confirm?new[]{MessageBoxResult.Yes,MessageBoxResult.No}:new[]{MessageBoxResult.OK}){
   var b=new Button{Style=(Style)w.Resources[typeof(Button)],Foreground=Paint("Ink"),Background=Paint("Soft"),MinWidth=95,Content=value==MessageBoxResult.Yes?L.T("بله"):value==MessageBoxResult.No?L.T("خیر"):value==MessageBoxResult.Cancel?L.T("انصراف"):L.T("متوجه شدم")};
   b.Click+=delegate{answer=value;d.Close();};buttons.Children.Add(b);
  }
  panel.Children.Add(buttons);d.Content=panel;d.ShowDialog();return answer;
 }
}
