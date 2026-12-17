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
 internal string PrimaryIconFile(){
  if(!Tree)return Target;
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
  foreach(var candidate in candidates)try{
   if(candidate.helper&&!candidate.exact&&candidates.Count>1)continue;
   string path=candidate.path;
   Engine.Guard(path,false);
   if(File.Exists(path))return path;
  }catch(Exception){continue;}
  return null;
 }
 internal void RefreshIcon(){
  try{
   var file=PrimaryIconFile();
   if(file!=null){
    Engine.Guard(file,false);
    var stamp=File.GetLastWriteTimeUtc(file).Ticks;
    if(Engine.CI.Equals(file,iconFile)&&stamp==iconStamp&&AppIcon!=null)return;
    IntPtr handle=IntPtr.Zero;
    try{
     if(ExtractIconExW(file,0,out handle,IntPtr.Zero,1)==1&&handle!=IntPtr.Zero){
      var bitmap=Imaging.CreateBitmapSourceFromHIcon(handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
      bitmap.Freeze();
      AppIcon=bitmap;iconFile=file;iconStamp=stamp;
      return;
     }
    }finally{if(handle!=IntPtr.Zero)DestroyIcon(handle);}
   }
  }catch(Exception){ /* A missing or unreadable icon must not affect firewall sync. */ }
  iconFile=null;
  AppIcon=IconArt.Default(Tree);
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
 static readonly DrawingImage Folder=Badge("#AE690B","M4,6 H10 L12,8 H20 V18 H4 Z");
 static readonly DrawingImage FileIcon=Badge("#536D8B","M4,5 H20 V19 H4 Z M6,9 V17 H18 V9 Z");
 internal static ImageSource Default(bool tree){return tree?Folder:FileIcon;}
 internal static ImageSource Preview(int index){
  switch(index){
   case 0:return Badge("#7551CD","M3,18 L10,5 14,12 16,9 21,18 Z M9,15 H12 L10.5,12 Z");
   case 1:return Badge("#167A9F","M6,4 H18 V20 H6 Z M8,8 V10 H16 V8 Z M8,12 V14 H15 V12 Z");
   case 2:return Badge("#15816F","M12,4 L20,12 H15 V19 H9 V12 H4 Z");
   default:return Badge("#C34B65","M8,5 L19,12 8,19 Z");
  }
 }
}
