using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

internal static class PathRepair {
 internal static bool Inside(string p,string root){
  return Engine.CI.Equals(p,root)||p.StartsWith(root+"\\",StringComparison.OrdinalIgnoreCase);
 }
 static string Pattern(string name){
  return Regex.Replace(name,@"(?<!\d)\d+(?:\.\d+){1,4}(?!\d)","#");
 }
 internal static List<string> Find(string path,bool tree,IEnumerable<Entry> catalog,string title=null){
  var result=new HashSet<string>(Engine.CI);
  string package=Entry.PackageKey(path);
  Action<string> add=p=>{
   try{
    if(string.IsNullOrEmpty(p)||Engine.CI.Equals(p,path)||(tree?!Directory.Exists(p):!File.Exists(p)))return;
    if(package!=null&&!Engine.CI.Equals(package,Entry.PackageKey(p)))return;
    Engine.Guard(p,tree);result.Add(p);
   }catch(Exception){}
  };
  for(string part=tree?path:Path.GetDirectoryName(path);part!=null;part=Path.GetDirectoryName(part)){
   string leaf=Path.GetFileName(part),pattern=Pattern(leaf);
   if(pattern==leaf)continue;
   try{
    foreach(var dir in Directory.EnumerateDirectories(Path.GetDirectoryName(part)))
     if(Engine.CI.Equals(pattern,Pattern(Path.GetFileName(dir))))add(dir+path.Substring(part.Length));
   }catch(IOException){}catch(UnauthorizedAccessException){}
  }
  foreach(var item in catalog){
   if(string.IsNullOrEmpty(item.Target))continue;
   var folder=item.Tree?item.Target:Path.GetDirectoryName(item.Target);
   if(tree){
    if(item.Tree&&package==null&&!string.IsNullOrWhiteSpace(title)&&Engine.CI.Equals(Pattern(title),Pattern(item.Name??"")))add(folder);
    for(var dir=folder;dir!=null;dir=Path.GetDirectoryName(dir)){
     if(package!=null){if(Engine.CI.Equals(package,Entry.PackageKey(dir)))add(dir);}
     else if(Engine.CI.Equals(Pattern(Path.GetFileName(dir)),Pattern(Path.GetFileName(path)))&&
      (dir==folder||Engine.CI.Equals(Pattern(dir),Pattern(path))))add(dir);
    }
   }else if(item.Tree)add(Path.Combine(folder,Path.GetFileName(path)));
   else if(Engine.CI.Equals(Path.GetFileName(path),Path.GetFileName(item.Target)))add(item.Target);
  }
  return result.OrderByDescending(p=>p,Engine.CI).ToList();
 }
 internal static string Map(string p,Dictionary<string,string> moves){
  if(p==null)return null;
  var root=moves.Keys.Where(k=>Inside(p,k)).OrderByDescending(k=>k.Length).FirstOrDefault();
  return root==null?p:moves[root]+p.Substring(root.Length);
 }
 internal static Entry Prepare(Entry old,Dictionary<string,string> moves,IEnumerable<Entry> rows){
  var json=Engine.Json();
  var next=json.Deserialize<Entry>(json.Serialize(old));
  Func<string,string> map=p=>Map(p,moves);
  next.Target=map(old.Target);
  if(!Engine.CI.Equals(next.Target,old.Target)&&rows.Any(r=>r!=old&&Engine.CI.Equals(next.Target,r.Target)))throw new Exception(L.T("این مسیر در فهرست هست."));
  next.Folders=old.Folders.Select(map).Distinct(Engine.CI).ToList();
  next.Extras=old.Extras.Select(map).Distinct(Engine.CI).ToList();
  next.Unresolved=old.Unresolved.Concat(old.Pending).Select(map).Distinct(Engine.CI).ToList();
  next.Pending.UnionWith(next.Unresolved);
  next.CustomIcon=map(old.CustomIcon);
  // Keep historical blocks outside the replaced scope, including shared helpers.
  next.Known=old.Known.Where(p=>!moves.Keys.Any(root=>Inside(p,root))).ToList();
  Engine.Scan(next);
  if(next.Warning!=null)throw new Exception(next.Warning);
  if(!next.Known.Any(p=>Inside(p,next.Target)&&File.Exists(p)))throw new Exception(L.T("فایل اجرایی یافت نشد."));
  return next;
 }
 internal static void Protect(Entry next){
  if(!next.Block)return;
  var target=new List<Entry>{next};
  var error=Engine.Sync(target,false,false,true);
  if(error!=null)throw new Exception(error);
  var wanted=Engine.Plan(target);
  var policy=EffectivePolicy.Load(Engine.RulePrefix);
  policy.Rules=policy.Rules.Where(r=>wanted.ContainsKey(r.Id)).ToArray();
  var errors=policy.Compare(wanted);
  error=Automatic.Apply(target,true,true);
  if(error!=null)errors.Add(error);
  if(errors.Count>0)throw new Exception(string.Join("\n",errors));
 }
 internal static void Commit(Entry proposal,Func<Entry> rescan,Action<Entry> protect,Action<Entry> save){
  var json=Engine.Json();
  string expected=json.Serialize(proposal);
  Action check=()=>{
   if(json.Serialize(rescan())!=expected)throw new Exception(App.Words("مسیرها یا فایل‌ها تغییر کردند. دوباره بررسی کنید.","Paths or files changed. Review again."));
  };
  check();protect(proposal);check();save(proposal);
 }
}

partial class App {
 string ChooseRepair(string old,bool tree,List<string> paths){
  string result=null;
  var d=new Window{Owner=w,Icon=w.Icon,Title=Release.Caption+"  |  "+Words("اصلاح مسیر","Repair path"),FlowDirection=L.Direction,Width=Math.Min(680,SystemParameters.WorkArea.Width-30),SizeToContent=SizeToContent.Height,FontFamily=w.FontFamily,FontSize=17,Background=Paint("Card"),Foreground=Paint("Ink"),WindowStartupLocation=WindowStartupLocation.CenterOwner};
  var box=new StackPanel{Margin=new Thickness(22)};
  box.Children.Add(new TextBlock{Text=Words("مسیر قبلی","Previous path"),Foreground=Paint("Muted")});
  box.Children.Add(new TextBlock{Text=old,TextWrapping=TextWrapping.Wrap,FlowDirection=FlowDirection.LeftToRight,Margin=new Thickness(0,6,0,16)});
  box.Children.Add(new TextBlock{Text=paths.Count==0?Words("پیشنهادی پیدا نشد. مسیر جدید را انتخاب کنید.","No match found. Browse to the new location."):Words("برای بازبینی، یکی از مسیرهای احتمالی را انتخاب کنید.","Choose a possible match to review."),TextWrapping=TextWrapping.Wrap,Foreground=Paint("Link")});
  var list=new StackPanel();
  Func<object,Button> button=label=>new Button{Content=label,Style=(Style)w.Resources[typeof(Button)],Foreground=Paint("Ink"),Background=Paint("Soft"),Margin=new Thickness(0,8,6,0)};
  foreach(var path in paths){
   var b=button(new TextBlock{Text=path,FlowDirection=FlowDirection.LeftToRight,TextWrapping=TextWrapping.Wrap,MaxWidth=d.Width-130});
   b.Click+=delegate{result=path;d.DialogResult=true;};list.Children.Add(b);
  }
  box.Children.Add(new ScrollViewer{Content=list,MaxHeight=Math.Min(295,SystemParameters.WorkArea.Height*0.4),VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
  var actions=new WrapPanel{Margin=new Thickness(0,14,0,0)};
  var browse=button(tree?Words("انتخاب پوشه…","Browse folder…"):Words("انتخاب فایل…","Browse file…"));
  browse.Click+=delegate{
   if(tree){
    using(var dialog=new System.Windows.Forms.FolderBrowserDialog{ShowNewFolderButton=false,Description=d.Title})
     if(dialog.ShowDialog()==System.Windows.Forms.DialogResult.OK)result=dialog.SelectedPath;
   }else{
    var file=new OpenFileDialog{CheckFileExists=true,Filter=L.T("فایل اجرایی|*.exe;*.com;*.scr")};
    if(file.ShowDialog(d)==true)result=file.FileName;
   }
   if(result!=null)d.DialogResult=true;
  };
  actions.Children.Add(browse);
  var cancel=button(L.T("انصراف"));cancel.IsCancel=true;actions.Children.Add(cancel);
  box.Children.Add(actions);d.Content=box;
  return d.ShowDialog()==true?result:null;
 }

 async void RepairPath(Entry old){
  if(busy||isPreview||!rows.Contains(old)||!old.Incomplete)return;
  busy=true;tick.Stop();Get<Grid>("PanelBody").IsEnabled=false;
  bool attempted=false,saved=false;
  string status=Words("اصلاح مسیر لغو شد.","Path repair cancelled.");
  try{
   Text("Log").Text=Words("در حال جست‌وجوی مسیر جدید…","Searching for a new path…");
   var catalog=await Task.Run(()=>{try{return Engine.Catalog();}catch{return new List<Entry>();}});
   var moves=new Dictionary<string,string>(Engine.CI);
   var roots=new Dictionary<string,bool>(Engine.CI){{old.Target,old.Tree}};
   foreach(var f in old.Folders)roots[f]=true;
   foreach(var f in old.Extras)roots[f]=false;
   foreach(var pair in roots.OrderBy(k=>k.Key.Length)){
    var path=pair.Key;
    bool tree=pair.Value;
    var mapped=PathRepair.Map(path,moves);
    bool exists=tree?Directory.Exists(mapped):File.Exists(mapped);
    bool affected=old.Issues.Any(i=>i.Item1!=Entry.Problem.Service&&
     (Engine.CI.Equals(i.Item2,path)||(tree&&PathRepair.Inside(i.Item2,path)&&
      !roots.Keys.Any(root=>!Engine.CI.Equals(root,path)&&PathRepair.Inside(root,path)&&PathRepair.Inside(i.Item2,root)))));
    if(exists&&(!Engine.CI.Equals(path,mapped)||!affected))continue;
    var matches=await Task.Run(()=>PathRepair.Find(path,tree,catalog,path==old.Target?old.Name:null));
    var choice=ChooseRepair(path,tree,matches);
    if(choice==null)return;
    Engine.Guard(choice,tree);
    if(!Engine.CI.Equals(choice,mapped))moves[path]=choice;
   }
   if(moves.Count==0){
    Say(Words("هیچ مسیر جابه‌جاشده‌ای انتخاب نشد. اگر مشکل از دسترسی یا سرویس است، راهنمای زیر را دنبال کنید.","No changed path was selected. For service or access issues, follow the guidance below.")+"\n\n"+old.RepairMessage());return;
   }
   var source=Engine.Json().Deserialize<Entry>(Engine.Json().Serialize(old));
   source.Pending.UnionWith(old.Pending);source.CustomIcon=old.CustomIcon;
   Func<Entry> scan=()=>PathRepair.Prepare(source,moves,rows.Where(r=>r!=old));
   var next=await Task.Run(scan);
   var chosen=new Dictionary<string,string>(Engine.CI);
   if(next.Block){
    var catalogServices=await Task.Run(()=>ServiceReview.Read());
    chosen=PickServices(next,catalogServices);
    if(chosen==null)return;
    if(chosen.Count>0){
     source.Services.AddRange(chosen.Keys);
     next=await Task.Run(scan);
     ServiceReview.Check(chosen);
    }
   }
   var after=rows.Select(r=>r==old?next:r).ToList();
   var removed=old.Block?old.Known.Except(after.Where(r=>r.Block).SelectMany(r=>r.Known),Engine.CI).ToArray():new string[0];
   string summary=old.DisplayName+"  •  "+next.Mode+"\n"+
    Words("ابتدا برنامه را ببندید. هویت برنامه و مسیرها را بررسی کنید. تغییر برای همهٔ کاربران است.","Close the app first. Verify its identity and paths. Changes affect all users.")+"\n\n"+
    string.Join("\n\n",moves.Select(m=>Words("قبلی","Previous")+"\n"+m.Key+"\n"+Words("جدید","New")+"\n"+m.Value))+"\n\n"+
    (next.Block?Words("قطع ورودی و خروجی شبکه و حفظ تنظیمات حفاظت","Block inbound and outbound traffic and retain protection settings"):Words("بدون درخواست قطع اختصاصی","No individual block requested"))+
    (next.AutoStrict&&next.Block?Words(" • منع ساخت فرزند"," • Prevent child processes"):"")+
    "\n"+Words("فایل‌های مسیر جدید و همراه‌ها","New scope including companions")+" ("+next.Count+")\n"+string.Join("\n",next.Known)+
    (removed.Length==0?"":"\n\n"+Words("قوانین اختصاصی این مسیرها برداشته می‌شوند","Individual rules will be retired for")+"\n"+string.Join("\n",removed))+
    "\n\n"+Words("میان‌بر محفظه را برای مسیر جدید دوباره بسازید. انتقال انجام شود؟","Recreate strict shortcuts for the new location. Transfer now?");
   if(chosen.Count>0)summary=Words("سرویس‌های اضافه‌شده","Added services")+"\n"+ServiceReview.Describe(chosen)+"\n\n"+summary;
   if(!Ask(summary))return;
   Text("Log").Text=Words("در حال انتقال و تطبیق قوانین…","Transferring and verifying rules…");
   attempted=true;
   await Task.Run(()=>PathRepair.Commit(next,scan,PathRepair.Protect,r=>{Engine.Save(after);saved=true;}));
   rows=after;
   if(!Engine.CI.Equals(next.Target,old.Target)||next.CustomIcon!=old.CustomIcon)
    using(var key=Registry.CurrentUser.CreateSubKey(Settings)){
     string id="Icon."+Strict.Profile(next.Target);
     if(next.CustomIcon==null)key.DeleteValue(id,false);else key.SetValue(id,next.CustomIcon,RegistryValueKind.String);
    }
   status=Words("مسیر ذخیره شد. نتیجهٔ تطبیق را بررسی کنید.","Path saved. Review the synchronization result.");
  }catch(Exception ex){
   status=saved?Words("مسیر ذخیره شد اما انتقال تنظیمات کامل نشد.","Path saved, but some settings could not be transferred."):Words("انتقال انجام نشد. مسیر قبلی حفظ شد.","Transfer failed. Previous path retained.");
   Say(status+"\n"+ex.Message);
  }finally{
   busy=false;Get<Grid>("PanelBody").IsEnabled=true;tick.Start();Text("Log").Text=status;
   if(attempted)Sync(false,saved?status:null);
  }
 }
}
