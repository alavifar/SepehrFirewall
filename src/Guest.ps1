$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework
function Assert-Offline {
    $adapters=[System.Net.NetworkInformation.NetworkInterface]::GetAllNetworkInterfaces()
    if($null -eq $adapters){throw 'وضعیت شبکه قابل تشخیص نیست.'}
    foreach($adapter in $adapters){
        if($adapter.NetworkInterfaceType -ne [System.Net.NetworkInformation.NetworkInterfaceType]::Loopback -and $adapter.OperationalStatus -notin @('Down','NotPresent','LowerLayerDown')){
            throw 'رابط شبکهٔ فعال پیدا شد. اجرای برنامه متوقف شد.'
        }
    }
}
try{
    Assert-Offline
    $name=[Text.Encoding]::Unicode.GetString([Convert]::FromBase64String('__FILENAME__'))
    if([IO.Path]::GetFileName($name) -ne $name -or [IO.Path]::GetExtension($name) -ne '.exe'){throw 'نام فایل معتبر نیست.'}
    $dir='C:\SepehrRun'
    New-Item -ItemType Directory -Path $dir | Out-Null
    & "$env:SystemRoot\System32\robocopy.exe" 'C:\SepehrInput' $dir /E /XJ /R:0 /W:0 /NFL /NDL /NJH /NJS
    if($LASTEXITCODE -ge 8){throw 'کپی پوشه در محیط موقت کامل نشد.'}
    $exe=[IO.Path]::Combine($dir,$name)
    if(![IO.File]::Exists($exe)){throw 'فایل در محیط موقت پیدا نشد.'}
    Assert-Offline
    if((Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash -ne '__DIGEST__'){throw 'فایل برنامه تغییر کرده است.'}
    Assert-Offline
    $start=New-Object System.Diagnostics.ProcessStartInfo
    $start.FileName=$exe
    $start.WorkingDirectory=$dir
    $start.UseShellExecute=$false
    [Diagnostics.Process]::Start($start) | Out-Null
}catch{
    [System.Windows.MessageBox]::Show("اجرا در محیط جدا متوقف شد. فایل را روی سیستم اصلی اجرا نکنید."+[Environment]::NewLine+$_.Exception.Message,'__CAPTION__') | Out-Null
}
