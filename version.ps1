$version=(Get-Content -LiteralPath "$PSScriptRoot\VERSION" -Raw -Encoding UTF8).Trim()
if($version -notmatch '^(0|[1-9]\d{0,4})\.(0|[1-9]\d{0,4})\.(0|[1-9]\d{0,4})$'){throw 'شمارهٔ نسخه معتبر نیست.'}
foreach($piece in $version.Split('.')){if([int]$piece -gt 65534){throw 'شمارهٔ نسخه خارج از محدوده است.'}}
$faVersion=$version.Replace('.','٫')
for($index=0;$index -le 9;$index++){$faVersion=$faVersion.Replace([char](48+$index),[char](1776+$index))}
$baseName="Sepehr-v$version"
