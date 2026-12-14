# Generate a multi-resolution Windows icon: muted olive tile, ivory calendar, gold date.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$sizes=16,20,24,32,48,64,128,256
$images=@()
foreach($n in $sizes){
  $bmp=New-Object System.Drawing.Bitmap($n,$n)
  $g=[System.Drawing.Graphics]::FromImage($bmp)
  $g.SmoothingMode=[System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
  $g.ScaleTransform($n/64.0,$n/64.0)
  $g.Clear([System.Drawing.Color]::Transparent)
  $olive=New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(68,83,62))
  $cream=New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(245,239,220))
  $gold=New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(216,172,100))
  $p=New-Object System.Drawing.Drawing2D.GraphicsPath
  $p.AddArc(3,3,18,18,180,90);$p.AddArc(43,3,18,18,270,90);$p.AddArc(43,43,18,18,0,90);$p.AddArc(3,43,18,18,90,90);$p.CloseFigure()
  $g.FillPath($olive,$p)
  $g.FillRectangle($cream,13,18,38,32)
  $g.FillRectangle($olive,17,27,30,19)
  $g.FillRectangle($cream,21,13,5,10);$g.FillRectangle($cream,38,13,5,10)
  $g.FillRectangle($gold,29,32,8,9)
  $g.Dispose();$p.Dispose();$olive.Dispose();$cream.Dispose();$gold.Dispose()
  $ms=New-Object IO.MemoryStream
  $bmp.Save($ms,[System.Drawing.Imaging.ImageFormat]::Png)
  $images+=,@{Size=$n;Bytes=$ms.ToArray()}
  $ms.Dispose();$bmp.Dispose()
}
$stream=[IO.File]::Create((Join-Path $PSScriptRoot 'Tempo.ico'))
$writer=New-Object IO.BinaryWriter($stream)
try {
 $writer.Write([uint16]0);$writer.Write([uint16]1);$writer.Write([uint16]$images.Count)
 $offset=6+16*$images.Count
 foreach($im in $images){
  $d=$im.Size%256
  $writer.Write([byte]$d);$writer.Write([byte]$d);$writer.Write([byte]0);$writer.Write([byte]0)
  $writer.Write([uint16]1);$writer.Write([uint16]32);$writer.Write([uint32]$im.Bytes.Length);$writer.Write([uint32]$offset)
  $offset+=$im.Bytes.Length
 }
 foreach($im in $images){$writer.Write([byte[]]$im.Bytes)}
}finally{$writer.Dispose()}
