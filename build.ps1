$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$framework=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
& "$framework\csc.exe" /nologo /optimize+ /target:winexe /platform:x64 /out:Sepehr.exe /resource:src\Main.xaml,Main.xaml /resource:src\TickLab.png,TickLab.png "/lib:$framework\WPF" /reference:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,System.Web.Extensions.dll,System.ServiceProcess.dll,System.Windows.Forms.dll,Microsoft.CSharp.dll src\*.cs
if($LASTEXITCODE){throw 'ساخت ناموفق بود'}
foreach($arg in '--test','--preview'){
 $job=Start-Process -FilePath "$PSScriptRoot\Sepehr.exe" -ArgumentList $arg -WindowStyle Hidden -PassThru -Wait -RedirectStandardError "$PSScriptRoot\build.log"
 if($job.ExitCode){Get-Content build.log; throw "خطا در $arg"}
}
Write-Output 'ساخت و آزمون موفق بود'

