Set-Location "$PSScriptRoot\..\assets\icons"
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$sizes=16,20,24,28,32,36,40,48,56,60,64,72,80,96,128,160,192,256
$source=[Drawing.Bitmap]::FromFile((Resolve-Path Jade39.png))
$file=[IO.BinaryWriter]::new([IO.File]::Create("$pwd\Jade39.ico"))
$file.Write([uint16]0);$file.Write([uint16]1);$file.Write([uint16]$sizes.Count)
$offset=6+16*$sizes.Count
foreach($n in $sizes){
 $img=[Drawing.Bitmap]::new($n,$n)
 $g=[Drawing.Graphics]::FromImage($img)
 $g.InterpolationMode='HighQualityBicubic'
 $g.PixelOffsetMode='Half'
 if($n -lt 32){
  # Optical master for small notification icons.
  $g.SmoothingMode='AntiAlias'
  $g.ScaleTransform($n/100.0,$n/100.0)
  $path=[Drawing.Drawing2D.GraphicsPath]::new()
  $path.AddArc(2,2,42,42,180,90);$path.AddArc(56,2,42,42,270,90)
  $path.AddArc(56,56,42,42,0,90);$path.AddArc(2,56,42,42,90,90);$path.CloseFigure()
  $fill=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(37,99,86))
  $pen=[Drawing.Pen]::new([Drawing.Color]::FromArgb(246,250,245),16)
  $pen.StartCap=$pen.EndCap='Round';$pen.LineJoin='Round'
  $g.FillPath($fill,$path)
  $g.DrawLines($pen,[Drawing.Point[]]@([Drawing.Point]::new(24,53),[Drawing.Point]::new(40,69),[Drawing.Point]::new(77,30)))
  $path.Dispose();$fill.Dispose();$pen.Dispose()
 }else{
  $g.DrawImage($source,[Drawing.Rectangle]::new(0,0,$n,$n),68,72,1110,1110,[Drawing.GraphicsUnit]::Pixel)
 }
 $g.Dispose()
 $stream=[IO.MemoryStream]::new()
 $img.Save($stream,[Drawing.Imaging.ImageFormat]::Png)
 $buf=$stream.ToArray()
 $stream.Dispose();$img.Dispose()
 $file.Write([byte]($n%256));$file.Write([byte]($n%256));$file.Write([uint16]0)
 $file.Write([uint16]1);$file.Write([uint16]32);$file.Write([int]$buf.Length);$file.Write([int]$offset)
 $next=$file.BaseStream.Position
 $file.BaseStream.Position=$offset;$file.Write($buf);$offset+=$buf.Length
 $file.BaseStream.Position=$next
}
$file.Dispose();$source.Dispose()
