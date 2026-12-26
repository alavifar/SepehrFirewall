$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
. "$PSScriptRoot\version.ps1"
$meta=Join-Path ([IO.Path]::GetTempPath()) ("Sepehr-"+[guid]::NewGuid().ToString("N")+".cs")
@"
using System.Reflection;
[assembly:AssemblyTitle("Sepehr v$version")]
[assembly:AssemblyProduct("Sepehr Firewall v$version")]
[assembly:AssemblyVersion("$version.0")]
[assembly:AssemblyFileVersion("$version.0")]
[assembly:AssemblyInformationalVersion("$version")]
internal static class Release {
 public const string Number="$version";
 public static string Caption{get{return L.English?"Sepehr $version":"سپهر $faVersion";}}
 public const string FileName="$baseName.exe";
 public const string Probe="SepehrProbe-v$version.exe";
}
"@ | Set-Content -LiteralPath $meta -Encoding UTF8
try{
$framework=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
& "$framework\csc.exe" /nologo /optimize+ /target:winexe /platform:x64 /win32icon:src\Sepehr.ico /resource:src\Sepehr.ico,Sepehr.ico /resource:src\Guest.ps1,Guest.ps1 /resource:src\Active.ps1,Active.ps1 /resource:src\ChildPolicy.ps1,ChildPolicy.ps1 "/out:$baseName.exe" /resource:src\Main.xaml,Main.xaml /resource:src\TickLab.png,TickLab.png "/lib:$framework\WPF" /reference:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,System.Web.Extensions.dll,System.ServiceProcess.dll,System.Windows.Forms.dll,Microsoft.CSharp.dll,System.Xml.Linq.dll,System.Management.dll src\*.cs $meta
if($LASTEXITCODE){throw 'ساخت ناموفق بود'}
 }finally{Remove-Item -LiteralPath $meta}
foreach($arg in '--test','--startup-test','--preview','--preview --light','--test --en','--startup-test --en','--preview --en','--preview --en --light','--preview --pro','--preview --pro --light','--preview --pro --en','--preview --pro --en --light'){
 $job=Start-Process -FilePath "$PSScriptRoot\$baseName.exe" -ArgumentList $arg -WindowStyle Hidden -PassThru -Wait -RedirectStandardError "$PSScriptRoot\build.log"
 if($job.ExitCode){Get-Content build.log; throw "خطا در $arg"}
}
$details=(Get-Item "$baseName.exe").VersionInfo
if($details.ProductVersion -ne $version -or $details.OriginalFilename -ne "$baseName.exe" -or $details.FileVersion -ne "$version.0"){throw 'مشخصات نسخه در فایل اجرایی درست نیست.'}
& "$PSScriptRoot\docs.ps1"
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -AssemblyName System.IO.Compression
$tempZip=Join-Path $PSScriptRoot ("$baseName-"+[guid]::NewGuid().ToString("N")+".zip")
$zip=[IO.Compression.ZipFile]::Open($tempZip,[IO.Compression.ZipArchiveMode]::Create)
try{
 foreach($item in "$baseName.exe","Guide.html","Share-v$version.html","src/TickLab.png","preview.png","preview-light.png","preview-en.png","preview-en-light.png","preview-pro.png","preview-pro-light.png","preview-pro-en.png","preview-pro-en-light.png","src/Sepehr.ico"){
  $target=if($item -eq "Guide.html"){"Guide-v$version.html"}else{$item}
  [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,"$PSScriptRoot\$item",$target)
 }
}finally{$zip.Dispose()}
Move-Item -LiteralPath $tempZip -Destination "$PSScriptRoot\$baseName.zip" -Force
Write-Output "ساخت و آزمون سپهر $faVersion موفق بود"
