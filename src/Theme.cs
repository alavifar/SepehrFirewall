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
 void ApplyTheme(){
  dark=mode==0||(mode==2&&!object.Equals(ReadSetting(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme"),1));
  var keys="CanvasBg Card Ink Muted Soft Hint Link".Split(' ');
  var colors=(dark?"#091420 #101F2E #E8F2FF #ADC3D9 #203549 #15374B #59D8E9":"#F2F5F9 #FFFFFF #172D48 #506880 #E6EDF6 #DFEBF9 #0666AB").Split(' ');
  for(int i=0;i<keys.Length;i++)w.Resources[keys[i]]=new SolidColorBrush((Color)ColorConverter.ConvertFromString(colors[i]));
  Btn("Theme").Content="پوسته • "+new[]{"تاریک","روشن","سیستم"}[mode];
  if(rows!=null)ShowRows();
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
   using(var k=Registry.CurrentUser.CreateSubKey(Settings))k.SetValue("Theme",mode);
   Sync(false);
  };
 }
 MessageBoxResult Prompt(string message,bool confirm,bool cancel){
  var d=new Window{Title=Release.Caption,Owner=w,Icon=w.Icon,WindowStartupLocation=WindowStartupLocation.CenterOwner,Width=565,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,FlowDirection=FlowDirection.RightToLeft,FontFamily=w.FontFamily,FontSize=17,Background=Paint("Card"),Foreground=Paint("Ink")};
  var panel=new StackPanel{Margin=new Thickness(24)};
  var body=new TextBlock{Text=message,TextWrapping=TextWrapping.Wrap,LineHeight=28};
  panel.Children.Add(new ScrollViewer{Content=body,MaxHeight=390,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
  var buttons=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,20,0,0)};
  var answer=MessageBoxResult.Cancel;
  foreach(var value in cancel?new[]{MessageBoxResult.Yes,MessageBoxResult.No,MessageBoxResult.Cancel}:confirm?new[]{MessageBoxResult.Yes,MessageBoxResult.No}:new[]{MessageBoxResult.OK}){
   var b=new Button{Style=(Style)w.Resources[typeof(Button)],Foreground=Paint("Ink"),Background=Paint("Soft"),MinWidth=95,Content=value==MessageBoxResult.Yes?"بله":value==MessageBoxResult.No?"خیر":value==MessageBoxResult.Cancel?"انصراف":"متوجه شدم"};
   b.Click+=delegate{answer=value;d.Close();};buttons.Children.Add(b);
  }
  panel.Children.Add(buttons);d.Content=panel;d.ShowDialog();return answer;
 }
}
