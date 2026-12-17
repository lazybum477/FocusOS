$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,WindowsBase
$sizes=16,20,24,32,40,48,64,96,128,256
$stream=[IO.MemoryStream]::new()
$writer=[IO.BinaryWriter]::new($stream)
$writer.Write([uint16]0)
$writer.Write([uint16]1)
$writer.Write([uint16]$sizes.Count)
$offset=6+16*$sizes.Count
$data=[IO.MemoryStream]::new()
foreach($size in $sizes){
 $v=[Windows.Media.DrawingVisual]::new()
 $dc=$v.RenderOpen()
 $dc.PushTransform([Windows.Media.ScaleTransform]::new($size/256,$size/256))
 $bg=[Windows.Media.LinearGradientBrush]::new([Windows.Media.Color]::FromRgb(150,117,255),[Windows.Media.Color]::FromRgb(75,43,210),65)
 $dc.DrawRoundedRectangle($bg,$null,[Windows.Rect]::new(3,3,250,250),58,58)
 $fire=[Windows.Media.Geometry]::Parse('M 133,24 C 142,68 210,89 210,151 C 210,198 175,229 128,229 C 80,229 46,197 46,151 C 46,122 62,100 83,80 Q 81,105 96,114 C 97,83 137,65 133,24 Z')
 $dc.DrawGeometry([Windows.Media.Brushes]::White,$null,$fire)
 $stroke=[Windows.Media.Pen]::new([Windows.Media.SolidColorBrush]::new([Windows.Media.Color]::FromRgb(96,64,224)),21)
 $stroke.StartLineCap='Round';$stroke.EndLineCap='Round';$stroke.LineJoin='Round'
 $dc.DrawGeometry($null,$stroke,[Windows.Media.Geometry]::Parse('M 86,154 L 116,184 L 171,129'))
 $dc.Pop();$dc.Close()
 $bmp=[Windows.Media.Imaging.RenderTargetBitmap]::new($size,$size,96,96,[Windows.Media.PixelFormats]::Pbgra32)
 $bmp.Render($v)
 $encoder=[Windows.Media.Imaging.PngBitmapEncoder]::new()
 $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bmp))
 $png=[IO.MemoryStream]::new();$encoder.Save($png)
 if($size -eq 256){[IO.File]::WriteAllBytes("$PSScriptRoot\FocusOS.png",$png.ToArray())}
 $writer.Write([byte]($size%256));$writer.Write([byte]($size%256));$writer.Write([uint16]0)
 $writer.Write([uint16]1);$writer.Write([uint16]32);$writer.Write([uint32]$png.Length);$writer.Write([uint32]$offset)
 $offset+=$png.Length;$png.WriteTo($data)
}
$data.WriteTo($stream)
[IO.File]::WriteAllBytes("$PSScriptRoot\FocusOS.ico",$stream.ToArray())
