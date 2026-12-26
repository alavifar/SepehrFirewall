using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Web.Script.Serialization;

public partial class Entry {
 [ScriptIgnore] public bool SimpleDisplay;
 [ScriptIgnore] public string VisibleStatus { get {
  if(Block&&IsolatedOnly&&(Status==L.T("ثبت محلی")||Status==L.T("قطع و منع فرزند")))return App.Words("قطع • اجرای جدا","Block • Isolated");
  if(SimpleDisplay){
   if(Status==L.T("ثبت محلی")||Status==L.T("قطع و منع فرزند"))return App.Words("قانون قطع ثبت شده","Block rule set");
   if(Status==L.T("بدون قانون سپهر"))return App.Words("بدون محدودیت سپهر","No Sepehr block");
  }
  return Status;
 }}
}

partial class App {
 bool professional,viewsReady;
 ContextMenu popup;
 bool MenuOpen {get{return popup!=null&&popup.IsOpen;}}
 void InitViews(bool demo){
  viewsReady=true;
  professional=!demo&&object.Equals(ReadSetting(@"HKEY_CURRENT_USER\"+Settings,"ProfessionalView"),1);
  Btn("BasicView").Click+=delegate{ChooseView(false);};
  Btn("ProView").Click+=delegate{ChooseView(true);};
  Btn("AddMenu").Click+=delegate{
   if(busy||!Btn("Apps").IsEnabled)return;
   var menu=NewPopup(Btn("AddMenu"),PlacementMode.Bottom);
   foreach(var key in new[]{"Apps","FileBtn","Folder"})AddCommand(menu,key);
   menu.IsOpen=true;
  };
  Table.SelectionChanged+=delegate{UpdateActions();};
  Table.PreviewMouseRightButtonDown+=(s,e)=>{
   var target=RowAt(e);
   if(target==null||busy)return;
   SelectForMenu(target.Item as Entry);
   e.Handled=true;
  };
  Table.PreviewMouseRightButtonUp+=(s,e)=>{
   var target=RowAt(e);
   if(target==null||busy)return;
   var entry=target.Item as Entry;
   if(!Table.SelectedItems.Contains(entry))return;
   e.Handled=true;
   RowPopup(target,PlacementMode.MousePoint).IsOpen=true;
  };
  Table.PreviewKeyDown+=(s,e)=>{
   if(busy||Table.SelectedItem==null)return;
   if(e.Key==Key.Apps||(e.Key==Key.F10&&Keyboard.Modifiers==ModifierKeys.Shift)){
    e.Handled=true;
    Table.ScrollIntoView(Table.SelectedItem);Table.UpdateLayout();
    var target=Table.ItemContainerGenerator.ContainerFromItem(Table.SelectedItem) as DataGridRow;
    if(target!=null)RowPopup(target,PlacementMode.Bottom).IsOpen=true;
   }
  };
  ApplyView();
 }
 DataGridRow RowAt(MouseButtonEventArgs args){
  var direct=args.OriginalSource as DependencyObject;
  var row=direct==null?null:ItemsControl.ContainerFromElement(Table,direct) as DataGridRow;
  if(row!=null)return row;
  var hit=Table.InputHitTest(args.GetPosition(Table)) as DependencyObject;
  return hit==null?null:ItemsControl.ContainerFromElement(Table,hit) as DataGridRow;
 }
 void SelectForMenu(Entry row){
  if(row==null||Table.SelectedItems.Contains(row))return;
  Table.UnselectAll();Table.SelectedItem=row;
 }
 void ChooseView(bool pro){
  if(professional==pro||busy)return;
  professional=pro;ApplyView();
  if(!isPreview)SavePreference("ProfessionalView",professional?1:0);
 }
 void ApplyView(){
  var pro=professional?Visibility.Visible:Visibility.Collapsed;
  var basic=professional?Visibility.Collapsed:Visibility.Visible;
  foreach(string name in new[]{"GlobalTools","ExpertTools","AddGroup","RouteBox","Details","Delete"})Get<FrameworkElement>(name).Visibility=pro;
  Get<ColumnDefinition>("RouteCol").Width=new GridLength(professional?1.07:0,GridUnitType.Star);
  Get<ColumnDefinition>("ExpertCol").Width=new GridLength(professional?1:0,GridUnitType.Star);
  Btn("AddMenu").Visibility=Text("SimpleHint").Visibility=basic;
  Table.Columns[1].Visibility=Table.Columns[4].Visibility=pro;
  Table.Columns[0].Width=professional?new DataGridLength(220):new DataGridLength(2,DataGridLengthUnitType.Star);
  Table.Columns[2].Width=professional?new DataGridLength(136):new DataGridLength(1,DataGridLengthUnitType.Star);
  Table.Columns[3].Width=new DataGridLength(professional?75:108);
  Table.Columns[5].Width=new DataGridLength(professional?177:224);
  Table.Columns[4].MinWidth=professional?100:0;
  Btn("BasicView").Content=Words("ساده","Simple");
  Btn("ProView").Content=Words("حرفه‌ای","Professional");
  Btn("AddMenu").Content=Words("＋  افزودن برنامه   ▾","＋  Add app   ▾");
  foreach(var b in new[]{Btn("BasicView"),Btn("ProView")}){
   bool active=b==Btn(professional?"ProView":"BasicView");
   b.Background=active?Paint("Success"):Brushes.Transparent;
   b.Foreground=Paint(active?"Card":"Muted");
   b.FontWeight=active?FontWeights.Bold:FontWeights.Normal;
   System.Windows.Automation.AutomationProperties.SetItemStatus(b,active?Words("فعال","Active"):"");
  }
  Text("ListLabel").Text=Words("کل فهرست","Entire list");
  Text("ReviewLabel").Text=Words("بررسی قوانین","Rule checks");
  Text("ExpertLabel").Text=Words("حفاظت و اجرای محدود","Protection and restricted launch");
  Text("SelectLabel").Text=Words("برنامه‌های انتخابی","Selected apps");
  Text("SimpleHint").Text=Words("برای جزئیات و حذف روی ردیف راست‌کلیک کنید.","Right-click a row for details or removal.");
  Get<StackPanel>("Support").FlowDirection=L.Direction;
  if(rows!=null)ShowRows();else UpdateActions();
 }
 void UpdateActions(){
  var items=Table.SelectedItems.Cast<Entry>().ToArray();
  bool one=items.Length==1;
  Btn("Stop").IsEnabled=items.Any(x=>!x.Block);
  Btn("Allow").IsEnabled=items.Any(x=>x.Block);
  Btn("Details").IsEnabled=Btn("Helpers").IsEnabled=one;
  Btn("StrictRun").Visibility=one&&items[0].Block&&items[0].IsolatedOnly?Visibility.Collapsed:Visibility.Visible;
  Btn("StrictRun").IsEnabled=one&&items[0].Block;
  Btn("Offline").IsEnabled=items.Length<=1;
  Btn("Delete").IsEnabled=items.Length>0;
  Btn("StopAll").IsEnabled=rows!=null&&rows.Any(x=>!x.Block);
  Btn("FreeAll").IsEnabled=rows!=null&&rows.Any(x=>x.Block);
  Text("SelectionCount").Text=items.Length==0?Words("یک یا چند ردیف انتخاب کنید","Select one or more rows"):items.Length+Words(" انتخاب"," selected");
 }
 ContextMenu NewPopup(FrameworkElement anchor,PlacementMode placement){
  if(MenuOpen)popup.IsOpen=false;
  var m=new ContextMenu{PlacementTarget=anchor,Placement=placement,FlowDirection=L.Direction,FontFamily=w.FontFamily,FontSize=16,MinWidth=215,Style=(Style)w.Resources["PopupBox"],Foreground=Paint("Ink")};
  foreach(string key in new[]{"Card","Hint","Soft"})m.Resources[key]=Paint(key);
  m.Closed+=delegate{if(popup==m)popup=null;};
  popup=m;return m;
 }
 void Divider(ContextMenu menu){
  menu.Items.Add(new Separator{Background=Paint("Soft"),Height=1,Margin=new Thickness(6,4,6,4)});
 }
 void AddCommand(ContextMenu menu,string key,string label=null){
  var button=Btn(key);
  var selection=Table.SelectedItems.Cast<Entry>().ToArray();
  var item=new MenuItem{Name=key,Header=label??button.Content,Style=(Style)w.Resources["RowCommand"],IsEnabled=button.IsEnabled,Foreground=key=="Delete"?Paint("Failure"):Paint("Ink")};
  item.Click+=delegate{
   if(busy||!button.IsEnabled||selection.Length!=Table.SelectedItems.Count||selection.Any(r=>!Table.SelectedItems.Contains(r)))return;
   button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  };
  menu.Items.Add(item);
 }
 ContextMenu RowPopup(FrameworkElement anchor,PlacementMode placement){
  var menu=NewPopup(anchor,placement);
  var chosen=Table.SelectedItems.Cast<Entry>().ToArray();
  if(chosen.Length==0)return menu;
  menu.Items.Add(new MenuItem{Header=new TextBlock{Text=chosen.Length==1?chosen[0].DisplayName:Text("SelectionCount").Text,MaxWidth=260,TextTrimming=TextTrimming.CharacterEllipsis,FontWeight=FontWeights.Bold},IsEnabled=false,Style=(Style)w.Resources["RowCommand"],Foreground=Paint("Link")});
  if(chosen.Length==1&&chosen[0].Incomplete){
   var move=new MenuItem{Name="Repair",Header=Words("اصلاح مسیر…","Repair path…"),Style=(Style)w.Resources["RowCommand"],Foreground=Paint("Link")};
   move.Click+=delegate{if(!busy&&Table.SelectedItems.Count==1&&Table.SelectedItem==chosen[0]&&chosen[0].Incomplete)RepairPath(chosen[0]);};
   menu.Items.Add(move);
   var repair=new MenuItem{Name="Explain",Header=Words("راهنمای رفع نقص","Resolve incomplete scan"),Style=(Style)w.Resources["RowCommand"],Foreground=Paint("Failure")};
   repair.Click+=delegate{if(!busy&&chosen[0].Incomplete&&Table.SelectedItem==chosen[0])Say(chosen[0].RepairMessage());};menu.Items.Add(repair);
  }
  Divider(menu);
  if(chosen.Any(x=>!x.Block))AddCommand(menu,"Stop");
  if(chosen.Any(x=>x.Block))AddCommand(menu,"Allow");
  if(chosen.Length==1){
   Divider(menu);
   AddCommand(menu,"Details");
   AddCommand(menu,"Options",Words("تنظیمات و آیکون","Settings and icon"));
   if(chosen[0].Block)AddSeparation(menu,chosen[0]);
   if(professional){
    Divider(menu);
    AddCommand(menu,"Helpers");
    if(!chosen[0].Block||!chosen[0].IsolatedOnly){
     if(chosen[0].Block)AddCommand(menu,"StrictRun");
     AddCommand(menu,"Offline");
    }
   }
  }
  Divider(menu);AddCommand(menu,"Delete",Words("حذف از فهرست","Remove from list"));
  return menu;
 }

 void CheckViews(){
  // Use synthetic entries in the startup test. Do not invoke firewall commands.
  var free=new Entry{Name="Example",Target=@"C:\Example\a.exe"};
  var blocked=new Entry{Name="Blocked",Target=@"C:\Example\b.exe",Block=true};
  var warning=new Entry{Name="Missing",Target=@"C:\Example\c.exe",Warning="missing",Status=L.T("بررسی ناقص")};
  rows=new System.Collections.Generic.List<Entry>{free,blocked,warning};
  string prior=Engine.Json().Serialize(rows);
  Func<string> commands=()=>string.Join(",",RowPopup(Table,PlacementMode.Bottom).Items.OfType<MenuItem>().Where(i=>i.IsEnabled).Select(i=>i.Name));
  ChooseView(false);ShowRows();SelectForMenu(free);
  if(commands()!="Stop,Details,Options,Delete"||Btn("AddMenu").Visibility!=Visibility.Visible||
     Get<Grid>("GlobalTools").Visibility!=Visibility.Collapsed||Table.Columns[4].Visibility!=Visibility.Collapsed)throw new Exception("basic menu");
  Table.SelectedItems.Add(blocked);SelectForMenu(free);
  if(commands()!="Stop,Allow,Delete")throw new Exception("multi menu");
  SelectForMenu(warning);
  if(Table.SelectedItems.Count!=1||Table.SelectedItem!=warning||!commands().StartsWith("Repair,Explain,"))throw new Exception("warning menu");
  ChooseView(true);SelectForMenu(warning);
  if(!commands().StartsWith("Repair,Explain,"))throw new Exception("professional repair");
  SelectForMenu(blocked);
  if(commands()!="Allow,Details,Options,Separate,Helpers,StrictRun,Offline,Delete"||Table.Columns[4].Visibility!=Visibility.Visible)throw new Exception("professional menu");
  blocked.IsolatedOnly=true;
  if(commands().Contains("StrictRun")||!commands().Contains("Separate,Offline,IsolatedDesktop,IsolatedLogin"))throw new Exception("isolated menu");
  blocked.IsolatedOnly=false;
  int dispatched=0;
  Btn("Details").Click+=delegate{dispatched++;};
  var item=RowPopup(Table,PlacementMode.Bottom).Items.OfType<MenuItem>().First(i=>i.Name=="Details");
  SelectForMenu(free);
  item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
  if(dispatched!=0||commands().Contains("StrictRun")||Engine.Json().Serialize(rows)!=prior)throw new Exception("stale selection");
 }
}
