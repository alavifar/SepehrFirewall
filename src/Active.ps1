$ErrorActionPreference='Stop'
[Console]::OutputEncoding=[System.Text.UTF8Encoding]::new($false)
Import-Module "$env:SystemRoot\System32\WindowsPowerShell\v1.0\Modules\NetSecurity\NetSecurity.psd1"
$profiles=@(Get-NetFirewallProfile -PolicyStore ActiveStore)
if($profiles.Count -ne 3){throw 'profile'}
$on=@($profiles | Where-Object {[string]$_.Enabled -ne 'True' -or [string]$_.AllowLocalFirewallRules -eq 'False'}).Count -eq 0
$blocked=@($profiles | Where-Object {[string]$_.DefaultOutboundAction -eq 'Block'}).Count
$matched=@(Get-NetFirewallRule -PolicyStore ActiveStore | Where-Object {$_.DisplayName -like '__PREFIX__*'})
$result=foreach($rule in $matched){
 $app=$rule|Get-NetFirewallApplicationFilter
 $ports=$rule|Get-NetFirewallPortFilter
 $svc=$rule|Get-NetFirewallServiceFilter
 $addr=$rule|Get-NetFirewallAddressFilter
 $flags=@($rule.EnforcementStatus|ForEach-Object {$_.ToString()})
 $ok=([string]$rule.Action -eq 'Block' -and [string]$rule.Enabled -eq 'True' -and [string]$rule.Profile -eq 'Any' -and [string]$rule.PrimaryStatus -eq 'OK' -and [string]$rule.PolicyStoreSourceType -eq 'Local' -and $flags -contains 'Enforced' -and [string]$ports.Protocol -eq 'Any' -and [string]$svc.Service -eq 'Any' -and ($addr.RemoteAddress -join ',') -eq 'Any' -and ($addr.LocalAddress -join ',') -eq 'Any')
 [pscustomobject]@{Id=$rule.DisplayName;Path=[Environment]::ExpandEnvironmentVariables($app.Program);Direction=[string]$rule.Direction;OK=$ok}
}
[pscustomobject]@{Profiles=$on;DefaultBlock=$blocked;Rules=@($result)}|ConvertTo-Json -Compress -Depth 5
