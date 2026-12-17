$ErrorActionPreference='Stop'
$WarningPreference='SilentlyContinue'
Import-Module "$env:SystemRoot\System32\WindowsPowerShell\v1.0\Modules\ProcessMitigations\ProcessMitigations.psd1"
while(($line=[Console]::ReadLine()) -ne $null){
 try{
  $path=[Text.Encoding]::Unicode.GetString([Convert]::FromBase64String($line))
  if(![IO.File]::Exists($path) -or [IO.Path]::GetExtension($path) -ne '.exe'){throw 'path'}
  $old=Get-ProcessMitigation -Name $path
  if($null -ne $old){[Console]::WriteLine('existing');continue}
  Set-ProcessMitigation -Name $path -Enable DisallowChildProcessCreation -ErrorAction Stop
  $new=Get-ProcessMitigation -Name $path
  if($new.ProcessName -eq $path -and [string]$new.ChildProcess.DisallowChildProcessCreation -eq 'ON'){[Console]::WriteLine('confirmed')}
  else{[Console]::WriteLine('unverified')}
 }catch{[Console]::WriteLine('error')}
}
