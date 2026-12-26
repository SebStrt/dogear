param([string]$dir,[string]$out,[int]$w,[int]$cols,[string]$names)
$ErrorActionPreference="Stop"
Add-Type -AssemblyName System.Drawing
$f=@($names -split ',' | % { Get-ChildItem "$dir\*-$_.png" }); $rows=[math]::Ceiling($f.Count/$cols)
$b=New-Object Drawing.Bitmap ($w*$cols),($w*$rows); $g=[Drawing.Graphics]::FromImage($b); $g.InterpolationMode='HighQualityBicubic'
for($i=0;$i -lt $f.Count;$i++){ $im=[Drawing.Image]::FromFile($f[$i].FullName); $g.DrawImage($im,($i%$cols)*$w,[math]::Floor($i/$cols)*$w,$w-4,$w-4); $im.Dispose() }
$b.Save($out); 
