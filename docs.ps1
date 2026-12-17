$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
. "$PSScriptRoot\version.ps1"
$head=@"
<!doctype html><html lang="fa" dir="rtl" data-theme="dark"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>سپهر $faVersion | تیک لب</title>
<style>
:root{color-scheme:dark;--bg:#08131f;--card:#102131;--ink:#e1eafa;--accent:#56dfcd;--line:#294256}
:root[data-theme=light]{color-scheme:light;--bg:#edf3f8;--card:white;--ink:#173550;--accent:#006d65;--line:#c6d6df}
body{margin:auto;padding:3vw;max-width:980px;background:var(--bg);color:var(--ink);text-align:right;font:19px/1.95 Calibri,sans-serif}
main{padding:clamp(16px,4vw,55px);border-radius:20px;background:var(--card);border:1px solid var(--line)}
nav{display:flex;align-items:center;gap:8px;margin-bottom:18px;flex-wrap:wrap}
button{font:inherit;color:inherit;background:var(--card);border:1px solid var(--line);border-radius:12px;padding:3px 18px;cursor:pointer}
button[aria-pressed=true]{background:var(--accent);color:var(--card)}
h1,h2,a,strong{color:var(--accent)}h1{margin:0;font-size:1.75em}h2{font-size:1.35em;margin-top:1.6em}
img{vertical-align:middle;border-radius:10px;max-width:100%}code{font:inherit;direction:ltr;unicode-bidi:isolate;overflow-wrap:anywhere}hr{border:1px solid var(--line)}li{margin-bottom:12px}
</style><body><nav><span id="themeLabel">پوسته</span> <button data-mode="dark">تاریک</button><button data-mode="light">روشن</button><button data-mode="system">سیستم</button></nav>
<script>
const media=matchMedia('(prefers-color-scheme:light)');let mode='dark';
try{mode=localStorage.getItem('sepehr-theme')||mode}catch{}
function update(){document.documentElement.dataset.theme=mode==='system'?(media.matches?'light':'dark'):mode;document.querySelectorAll('[data-mode]').forEach(b=>b.setAttribute('aria-pressed',b.dataset.mode===mode))}
document.querySelectorAll('[data-mode]').forEach(b=>b.onclick=()=>{mode=b.dataset.mode;update();try{localStorage.setItem('sepehr-theme',mode)}catch{}});
media.addEventListener('change',update);update();
</script><main>
"@
$switch=@"
<script>
const root=document.documentElement, toggle=document.getElementById('language');
function switchLanguage(lang){
 const en=lang==='en';
 root.lang=en?'en':'fa';
 root.dir=en?'ltr':'rtl';
 document.title=en?'Sepehr $version | Tick Lab':'سپهر $faVersion | تیک لب';
 document.getElementById('themeLabel').textContent=en?'Theme':'پوسته';
 document.querySelectorAll('[data-mode]').forEach((b,i)=>b.textContent=(en?['Dark','Light','System']:['تاریک','روشن','سیستم'])[i]);
 document.querySelectorAll('main>div').forEach(el=>el.hidden=el.lang!==root.lang);
 toggle.textContent=en?'فارسی':'English';
 toggle.lang=en?'fa':'en';
}
let initial='fa';
try{initial=localStorage.getItem('sepehr-language')||initial}catch{}
switchLanguage(initial);
toggle.onclick=()=>{switchLanguage(root.lang==='fa'?'en':'fa');try{localStorage.setItem('sepehr-language',root.lang)}catch{}};
</script>
"@
foreach($file in 'README.en','Share.en','README','AGENTS','PROJECT_LOG','Share'){
 if(Test-Path "$file.md"){
  $content=Get-Content "$file.md" -Encoding UTF8 -Raw
  $content=$content.TrimEnd()
  $content=$content -replace '<p data-version="sepehr">.*?</p>\s*',''
  $content=$content -replace '</h1>\s*','</h1>'
  $heading='<p data-version="sepehr"><strong>سپهر • نسخهٔ '+$faVersion+'</strong></p>'
  if($file.EndsWith('.en')){$heading='<p data-version="sepehr"><strong>Sepehr • Version '+$version+'</strong></p>'}
  $content=$content.Replace('</h1>',"</h1>"+[Environment]::NewLine+$heading+[Environment]::NewLine)
  if($file.StartsWith('README')){
   $content=$content -replace '/download/v\d+\.\d+\.\d+/',"/download/v$version/"
   $content=$content -replace 'Sepehr(?:-v\d+\.\d+\.\d+)?\.exe',"$baseName.exe"
   $content=$content -replace 'Sepehr(?:-v\d+\.\d+\.\d+)?\.zip',"$baseName.zip"
   $content=$content -replace 'SepehrProbe(?:-v\d+\.\d+\.\d+)?\.exe',"SepehrProbe-v$version.exe"
   $content=$content -replace 'Guide(?:-v\d+\.\d+\.\d+)?\.html',"Guide-v$version.html"
  }
  $content|Set-Content "$file.md" -Encoding UTF8
  if($file.EndsWith('.en')){continue}
  $intro=$head
  $end=''
  if($file -in 'README','Share'){
   $intro=$head.Replace('</nav>','<button id="language" lang="en">English</button></nav>')
   $content=$content+(Get-Content "$file.en.md" -Raw -Encoding UTF8)
   $content=$content.Replace('<p><a href="README.en.md">English</a></p>','').Replace('<a href="README.md">فارسی</a> · ','')
   $end=$switch
  }
  $name=if($file.StartsWith('README')){'Guide'}else{$file}
  if($file -eq 'Share'){
   $name="Share-v$version"
   $content=$content.Replace('src/TickLab.png','data:image/png;base64,'+[Convert]::ToBase64String([IO.File]::ReadAllBytes("$PSScriptRoot/src/TickLab.png")))
  }
  ($intro+$content+'</main>'+$end+'</body></html>')|Set-Content "$name.html" -Encoding UTF8
 }
}
