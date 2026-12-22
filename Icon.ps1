Add-Type -AssemblyName System.Drawing
$frames=@()
foreach($size in 16,20,24,32,48,64,128,256){
$b=[Drawing.Bitmap]::new($size,$size)
$g=[Drawing.Graphics]::FromImage($b)
$g.SmoothingMode='AntiAlias'
$g.ScaleTransform($size/64,$size/64)
function New-CatBrush($hex){[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml($hex))}
$ink=New-CatBrush '#392B49'
$gold=New-CatBrush '#FFDE7D'
$pink=New-CatBrush '#FF947F'
$path=[Drawing.Drawing2D.GraphicsPath]::new()
$path.AddBezier(5,28,3,16,4,3,7,3)
$path.AddLine(7,3,23,13)
$path.AddBezier(23,13,29,12,35,12,41,13)
$path.AddLine(41,13,57,3)
$path.AddBezier(57,3,60,4,61,16,59,28)
$path.AddBezier(59,28,69,49,54,60,32,60)
$path.AddBezier(32,60,10,60,-5,49,5,28)
$path.CloseFigure()
$g.FillPath($gold,$path)
$g.DrawPath([Drawing.Pen]::new($ink,4),$path)
$g.FillPolygon($pink,[Drawing.Point[]]@([Drawing.Point]::new(10,11),[Drawing.Point]::new(11,22),[Drawing.Point]::new(18,17)))
$g.FillPolygon($pink,[Drawing.Point[]]@([Drawing.Point]::new(54,11),[Drawing.Point]::new(53,22),[Drawing.Point]::new(46,17)))
foreach($x in 17,41){$g.FillEllipse($ink,$x,28,6,10)}
foreach($x in 10,45){$g.FillEllipse($pink,$x,39,9,5)}
$pen=[Drawing.Pen]::new($ink,3)
$g.DrawBezier($pen,24,41,24,47,31,47,32,41)
$g.DrawBezier($pen,32,41,33,47,40,47,40,41)
$g.FillEllipse($ink,29,37,6,5)
$stream=[IO.MemoryStream]::new()
$b.Save($stream,[Drawing.Imaging.ImageFormat]::Png)
$frames+=@{n=$size;data=$stream.ToArray()}
if($size -eq 128){$b.Save("$PWD\cat-icon.png",[Drawing.Imaging.ImageFormat]::Png)}
$g.Dispose();$b.Dispose();$stream.Dispose()
}
$w=[IO.BinaryWriter]::new([IO.File]::Create("$PWD\Sticky.ico"))
$w.Write([int16]0);$w.Write([int16]1);$w.Write([int16]$frames.Count)
$offset=6+16*$frames.Count
foreach($f in $frames){
$w.Write([byte]($f.n%256));$w.Write([byte]($f.n%256));$w.Write([int16]0);$w.Write([int16]1);$w.Write([int16]32)
$w.Write([int]$f.data.Length);$w.Write([int]$offset);$offset+=$f.data.Length
}
foreach($f in $frames){$w.Write([byte[]]$f.data)}
$w.Dispose()
