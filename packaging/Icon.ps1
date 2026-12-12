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
    $brush = [Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(21,43,65))
    $g.FillPath($brush, $path)
    $pen = [Drawing.Pen]::new([Drawing.Color]::FromArgb(101,231,201), 10)
    $pen.LineJoin = [Drawing.Drawing2D.LineJoin]::Round
    $pen.StartCap = $pen.EndCap = [Drawing.Drawing2D.LineCap]::Round
    $g.DrawLines($pen,[Drawing.Point[]]@([Drawing.Point]::new(19,68), [Drawing.Point]::new(37,68),
        [Drawing.Point]::new(50,33), [Drawing.Point]::new(69,96), [Drawing.Point]::new(84,53),
        [Drawing.Point]::new(94,68), [Drawing.Point]::new(109,68)))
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
