using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

public partial class Entry {
 [ScriptIgnore] public ImageSource AppIcon {get;internal set;}
 string iconFile;
 long iconStamp;

 [DllImport("shell32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
 static extern uint ExtractIconExW(string file,int index,out IntPtr large,IntPtr small,uint count);
 [DllImport("user32.dll")]
 static extern bool DestroyIcon(IntPtr icon);

 static string NormalizeName(string name){
  return new string((name??"").Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
 }
 internal string CustomIcon;
 internal string PrimaryIconFile(){return IconCandidates().FirstOrDefault();}
 System.Collections.Generic.IEnumerable<string> IconCandidates(){
  if(!Tree){yield return Target;yield break;}
  string root=Path.GetFullPath(Target).TrimEnd('\\')+"\\";
  string folder=NormalizeName(Path.GetFileName(root.TrimEnd('\\')));
  string app=NormalizeName(Name);
  // Only consider executables under the primary folder, never attached services or helpers elsewhere.
  var candidates=(from file in Known
    where file.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)
    let path=Path.GetFullPath(file)
    where path.StartsWith(root,StringComparison.OrdinalIgnoreCase)
    let stem=NormalizeName(Path.GetFileNameWithoutExtension(path))
    let exact=stem==folder||stem==app
    let helper=new[]{"unins","setup","install","update","helper","crash","service","reporter","uninstall"}.Any(x=>stem.Contains(x))
    let match=stem.Length>=3&&(app.Contains(stem)||folder.Contains(stem))
    orderby exact descending,helper,match descending,path.Count(c=>c=='\\'),path.Length,path
    select new{path,exact,helper}).ToList();
  foreach(var candidate in candidates){
   if(candidate.helper&&!candidate.exact&&candidates.Count>1)continue;
   try{Engine.Guard(candidate.path,false);}catch(Exception){continue;}
   if(File.Exists(candidate.path))yield return candidate.path;
  }
 }
 static ImageSource ReadIcon(string file){
  if(string.IsNullOrEmpty(file)||file.Length<4||file[1]!=':'||file[2]!='\\'||file.Substring(2).Contains(":"))return null;
  if(new DriveInfo(file.Substring(0,3)).DriveType!=DriveType.Fixed)return null;
  for(var path=Path.GetFullPath(file);path!=null;path=Path.GetDirectoryName(path))
   if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)return null;
  if(!new[]{".ico",".exe",".scr",".com"}.Contains(Path.GetExtension(file),Engine.CI))return null;
  IntPtr handle=IntPtr.Zero;
  try{
   if(ExtractIconExW(file,0,out handle,IntPtr.Zero,1)!=1||handle==IntPtr.Zero)return null;
   var bitmap=Imaging.CreateBitmapSourceFromHIcon(handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
   bitmap.Freeze();return bitmap;
  }finally{if(handle!=IntPtr.Zero)DestroyIcon(handle);}
 }
 internal static bool ValidIcon(string file){
  try{return ReadIcon(file)!=null;}catch(Exception){return false;}
 }
 internal void RefreshIcon(){
  try{
   var choices=new[]{CustomIcon,Replacement}.Concat(IconCandidates().Take(8)).Where(x=>!string.IsNullOrWhiteSpace(x)).Distinct(Engine.CI);
   foreach(var file in choices)try{
    if(file.Length<4||file[1]!=':'||file[2]!='\\'||new DriveInfo(file.Substring(0,3)).DriveType!=DriveType.Fixed)continue;
    var stamp=File.GetLastWriteTimeUtc(file).Ticks;
    if(Engine.CI.Equals(file,iconFile)&&stamp==iconStamp&&AppIcon!=null)return;
    var bitmap=ReadIcon(file);
    if(bitmap==null)continue;
    AppIcon=bitmap;iconFile=file;iconStamp=stamp;
    return;
   }catch(Exception){continue;}
  }catch(Exception){}
  iconFile=null;
  try{AppIcon=IconArt.Initial(Name);}catch(Exception){AppIcon=IconArt.Default(false);}
 }
}

internal static class IconArt {
 static DrawingImage Badge(string color,string mark){
  var group=new DrawingGroup();
  using(var dc=group.Open()){
   dc.DrawRoundedRectangle((SolidColorBrush)new BrushConverter().ConvertFromString(color),null,new Rect(0,0,24,24),5,5);
   dc.DrawGeometry(Brushes.White,null,Geometry.Parse(mark));
  }
  var image=new DrawingImage(group);image.Freeze();return image;
 }
 internal static ImageSource Initial(string name){
  var c=(name??"").FirstOrDefault(char.IsLetterOrDigit);
  if(c==0)return FileIcon;
  var colors=new[]{"#176C91","#6260B9","#007A73","#975374","#4269A4"};
  var group=new DrawingGroup();
  var letter=new FormattedText(char.ToUpperInvariant(c).ToString(),System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI Bold"),15,Brushes.White,1.0);
  using(var dc=group.Open()){
   dc.DrawRoundedRectangle((SolidColorBrush)new BrushConverter().ConvertFromString(colors[c%colors.Length]),null,new Rect(0,0,24,24),6,6);
   dc.DrawGeometry(Brushes.White,null,letter.BuildGeometry(new Point((24-letter.Width)/2,(24-letter.Height)/2)));
  }
  var image=new DrawingImage(group);image.Freeze();return image;
 }
 static readonly DrawingImage FileIcon=Badge("#536D8B","M4,5 H20 V19 H4 Z M6,9 V17 H18 V9 Z");
 internal static ImageSource Default(bool tree){return FileIcon;}
 internal static ImageSource Preview(int index){
  switch(index){
   case 0:return Badge("#7551CD","M3,18 L10,5 14,12 16,9 21,18 Z M9,15 H12 L10.5,12 Z");
   case 1:return Badge("#167A9F","M6,4 H18 V20 H6 Z M8,8 V10 H16 V8 Z M8,12 V14 H15 V12 Z");
   case 2:return Badge("#15816F","M12,4 L20,12 H15 V19 H9 V12 H4 Z");
   default:return Badge("#C34B65","M8,5 L19,12 8,19 Z");
  }
 }
}
