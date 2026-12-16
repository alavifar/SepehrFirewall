$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$frames=@{}
$sizes=16,20,24,32,40,48,64,96,128,256
foreach($n in $sizes){
 $bmp=[Drawing.Bitmap]::new($n,$n)
 $g=[Drawing.Graphics]::FromImage($bmp)
 $g.SmoothingMode='AntiAlias'
 $g.ScaleTransform($n/256.0,$n/256.0)
 function Get-SepehrPoints([int[]]$a){for($i=0;$i -lt $a.Count;$i+=2){[Drawing.Point]::new($a[$i],$a[$i+1])}}
 $shape=[Drawing.Drawing2D.GraphicsPath]::new()
 $shape.AddLines([Drawing.Point[]](Get-SepehrPoints @(16,48,128,5,240,48,238,113)))
 $shape.AddBezier(238,113,236,178,199,223,128,252)
 $shape.AddBezier(128,252,57,223,20,178,18,113)
 $shape.CloseFigure()
 $grad=[Drawing.Drawing2D.LinearGradientBrush]::new([Drawing.Point]::new(0,0),[Drawing.Point]::new(155,246),[Drawing.Color]::FromArgb(90,255,221),[Drawing.Color]::FromArgb(0,165,178))
 $g.FillPath($grad,$shape)
 $g.TranslateTransform(128,128)
 $g.ScaleTransform(.84,.84)
 $g.TranslateTransform(-128,-128)
 $navy=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(12,34,59))
 $g.FillPath($navy,$shape)
 $pen=[Drawing.Pen]::new($grad,31)
 $pen.StartCap='Round';$pen.EndCap='Round';$pen.LineJoin='Round'
 $g.DrawLines($pen,[Drawing.Point[]](Get-SepehrPoints @(63,120,108,165,194,76)))
 $stream=[IO.MemoryStream]::new()
 $bmp.Save($stream,[Drawing.Imaging.ImageFormat]::Png)
 $frames[$n]=$stream.ToArray()
 foreach($o in $stream,$pen,$grad,$shape,$navy,$g,$bmp){$o.Dispose()}
}
$writer=[IO.BinaryWriter]::new([IO.File]::Create("$PSScriptRoot\src\Sepehr.ico"))
$writer.Write([uint16]0);$writer.Write([uint16]1);$writer.Write([uint16]$sizes.Count)
$offset=6+16*$sizes.Count
foreach($n in $sizes){
 $writer.Write([byte]($n%256));$writer.Write([byte]($n%256));$writer.Write([uint16]0)
 $writer.Write([uint16]1);$writer.Write([uint16]32);$writer.Write([int]$frames[$n].Length);$writer.Write([int]$offset)
 $offset+=$frames[$n].Length
}
foreach($n in $sizes){$writer.Write([byte[]]$frames[$n])}
$writer.Dispose()
