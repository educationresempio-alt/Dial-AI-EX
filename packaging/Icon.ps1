param([Parameter(Mandatory=$true)][string]$OutputPath)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$sizes = @(16, 24, 32, 48, 64, 128, 256)
$frames = [Collections.Generic.List[byte[]]]::new()
foreach ($size in $sizes) {
    $bmp = [Drawing.Bitmap]::new($size,$size)
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.ScaleTransform($size / 128.0,$size / 128.0)
    $path = [Drawing.Drawing2D.GraphicsPath]::new()
    $path.AddArc(2,2,43,43,180,90)
    $path.AddArc(83,2,43,43,270,90)
    $path.AddArc(83,83,43,43,0,90)
    $path.AddArc(2,83,43,43,90,90)
    $path.CloseFigure()
    $brush = [Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(22,25,29))
    $g.FillPath($brush, $path)
    $brush.Color = [Drawing.Color]::FromArgb(190,245,104)
    $pen = [Drawing.Pen]::new($brush.Color,12)
    $pen.StartCap = $pen.EndCap = [Drawing.Drawing2D.LineCap]::Round
    $g.DrawArc($pen,21,24,86,86,148,192)
    $g.DrawArc($pen,21,24,86,86,9,23)
    $g.FillPolygon($brush,[Drawing.Point[]]@([Drawing.Point]::new(56,60), [Drawing.Point]::new(100,33), [Drawing.Point]::new(73,75)))
    $g.FillEllipse($brush,52,55,24,24)
    $stream = [IO.MemoryStream]::new()
    $bmp.Save($stream, [Drawing.Imaging.ImageFormat]::Png)
    $frames.Add($stream.ToArray())
    $stream.Dispose(); $pen.Dispose(); $brush.Dispose(); $path.Dispose(); $g.Dispose(); $bmp.Dispose()
}
$writer = [IO.BinaryWriter]::new([IO.File]::Create($OutputPath))
try {
    $writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$frames.Count)
    $offset = 6 + 16 * $frames.Count
    for ($i=0; $i -lt $frames.Count; $i++) {
        $dim = [byte]($sizes[$i] % 256)
        $writer.Write($dim); $writer.Write($dim); $writer.Write([uint16]0)
        $writer.Write([uint16]1); $writer.Write([uint16]32)
        $writer.Write([int]$frames[$i].Length); $writer.Write([int]$offset)
        $offset += $frames[$i].Length
    }
    foreach ($frame in $frames) { $writer.Write([byte[]]$frame) }
} finally { $writer.Dispose() }
