using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

partial class App {
 static string SeparationNotice(){
  return Words("فقط اجرای سپهر و میان‌بر جداگانهٔ همین نسخه از ویندوز موقت بدون شبکه استفاده می‌کنند. اجرای مستقیم، میان‌برهای قدیمی و آغاز عادی ویندوز همچنان روی میزبان هستند. آن‌ها را کنار بگذارید. برنامه و همراهانش را روی میزبان ببندید. این گزینه قوانین موجود را تغییر نمی‌دهد.",
   "Only launches through Sepehr and this version's isolated shortcuts use temporary Windows without networking. Direct launches, old shortcuts and normal startup still run on the host. Avoid those routes. Close the app and its helpers on the host. Existing rules are unchanged.");
 }
 internal static void RejectHostLaunch(List<Entry> items,string path){
  if(items.Any(r=>r.Block&&r.IsolatedOnly&&(AllowedTarget(r,path)||r.Known.Contains(path,Engine.CI))))
   throw new InvalidOperationException(Words("این فایل در سپهر فقط با اجرای جدا مجاز است.","This file is restricted to isolated launches in Sepehr."));
 }
 internal static Entry IsolatedTarget(List<Entry> items,string key,out string path){
  foreach(var row in items.Where(r=>r.Block&&r.IsolatedOnly))
   foreach(var file in row.Known)
    if(AllowedTarget(row,file)&&LinkKey(row,file)==key){path=file;return row;}
  path=null;return null;
 }
 static void ValidateIsolated(Entry row,string path){
  if(!row.IsolatedOnly||!AllowedTarget(row,path)||!row.Known.Contains(path,Engine.CI))
   throw new InvalidOperationException(L.T("فایل در محدودهٔ مسدود این ردیف نیست."));
  var known=new HashSet<string>(row.Known,Engine.CI);
  if(Snapshot().Values.Any(p=>p.Item2!=null&&known.Contains(p.Item2)))
   throw new InvalidOperationException(Words("برنامه یا یکی از همراهان شناخته‌شده روی میزبان در حال اجراست. پیش از اجرای جدا آن را ببندید. سرویس مشترک را متوقف نکنید.","A known executable is running on the host. Close the app before launching separately. Do not stop shared services."));
 }
 static int FromIsolatedLink(string[] args){
  try{
   if(args.Length!=2||args[1].Length!=65)throw new Exception(L.T("میان‌بر معتبر نیست."));
   string path;
   var row=IsolatedTarget(Engine.Read(),args[1],out path);
   if(row==null)throw new Exception(L.T("میان‌بر معتبر نیست."));
   ValidateIsolated(row,path);
   StartIsolated(Path.Combine(Environment.SystemDirectory,"WindowsSandbox.exe"),path);
   return 0;
  }catch(Exception ex){
   MessageBox.Show(L.T("محیط جدا راه‌اندازی نشد. برنامه روی میزبان اجرا نشد.\n")+ex.Message,Release.Caption,MessageBoxButton.OK,MessageBoxImage.Warning,MessageBoxResult.OK,L.Options);
   return 1;
  }
 }
 void IsolatedLink(Entry row,bool login,Window owner){
  if(isPreview||!row.Block||!row.IsolatedOnly)return;
  try{
   string path=row.Target;
   if(row.Tree){
    var pick=new Microsoft.Win32.OpenFileDialog{Title=Release.Caption+L.T(" • فایل اصلی"),InitialDirectory=path,Filter=L.T("برنامه|*.exe")};
    if(pick.ShowDialog(owner)!=true)return;
    path=pick.FileName;
   }
   Engine.Guard(path,false);Engine.Guard(Path.GetDirectoryName(path),true);
   if(!AllowedTarget(row,path)||!row.Known.Contains(path,Engine.CI))throw new Exception(L.T("فایل در محدودهٔ مسدود این ردیف نیست."));
   string key=LinkKey(row,path);
   string dir=Environment.GetFolderPath(login?Environment.SpecialFolder.Startup:Environment.SpecialFolder.DesktopDirectory);
   if(!Directory.Exists(dir))throw new Exception(L.T("پوشهٔ میان‌بر در دسترس نیست."));
   var dest=Path.Combine(dir,Release.Caption+" - "+Words("جدا","Isolated")+" - "+Path.GetFileNameWithoutExtension(path)+" - "+key.Substring(33,8)+".lnk");
   string question=SeparationNotice()+"\n\n"+Words("در هر اجرا، کل پوشهٔ فایل و زیرپوشه‌ها فقط خواندنی در اختیار محیط موقت قرار می‌گیرند. پوشه باید اختصاصی باشد.","The entire program folder and subfolders are shared read-only on each launch. Use a dedicated folder.")+"\n"+path+"\n\n"+
    (login?Words("میان‌بر اجرای جدا هنگام ورود ساخته شود؟","Create isolated sign-in shortcut?"):Words("میان‌بر اجرای جدا روی دسکتاپ ساخته شود؟","Create isolated desktop shortcut?"))+"\n"+dest;
   if(Prompt(question,true,false,false,owner)!=MessageBoxResult.Yes)return;
   WriteLink(dest,key,true);
   Prompt(L.T("میان‌بر ساخته شد. پس از تغییر نسخه یا جابه‌جایی سپهر آن را دوباره بسازید.\n")+dest,false,false,false,owner);
  }catch(Exception ex){Prompt(ex.Message,false,false,false,owner);}
 }
 void AddSeparation(ContextMenu menu,Entry row){
  Func<bool> valid=()=>!isPreview&&!busy&&Table.SelectedItems.Count==1&&Table.SelectedItem==row&&row.Block;
  var toggle=new MenuItem{Name="Separate",Header=Words("فقط اجرای جدا در سپهر","Isolated launches only in Sepehr"),IsChecked=row.IsolatedOnly,Style=(Style)w.Resources["RowCommand"],Foreground=Paint("Link")};
  toggle.Header=(row.IsolatedOnly?"✓  ":"")+toggle.Header;
  toggle.Click+=delegate{
   if(!valid())return;
   var question=row.IsolatedOnly?Words("اجرای محفظه روی میزبان دوباره مجاز شود؟ میان‌برهای اجرای جدا متوقف می‌شوند.","Allow the host container again? Isolated shortcuts will stop working."):SeparationNotice()+"\n\n"+Words("فقط اجرای جدا برای این ردیف فعال شود؟","Restrict this entry to isolated launches?");
   if(!Ask(row.DisplayName+"\n"+question)||!valid())return;
   row.IsolatedOnly=!row.IsolatedOnly;
   try{Engine.Save(rows);}catch(Exception ex){row.IsolatedOnly=!row.IsolatedOnly;Say(ex.Message);return;}
   ShowRows();
  };
  menu.Items.Add(toggle);
  if(!row.IsolatedOnly)return;
  AddCommand(menu,"Offline",Words("اجرای جدا بدون شبکه","Launch isolated offline"));
  foreach(bool login in new[]{false,true}){
   var item=new MenuItem{Name=login?"IsolatedLogin":"IsolatedDesktop",Header=login?Words("اجرای جدا هنگام ورود…","Isolated sign-in shortcut…"):Words("میان‌بر اجرای جدا…","Isolated desktop shortcut…"),Style=(Style)w.Resources["RowCommand"],Foreground=Paint("Ink")};
   item.Click+=delegate{if(valid())IsolatedLink(row,login,w);};menu.Items.Add(item);
  }
 }
}
