param(
    [string]$OutputPath = ""
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    $OutputPath = Join-Path (Split-Path -Parent $PSScriptRoot) "assets\app.ico"
}

# Keep the icon intentionally small: 16, 32 and 48 px cover the title bar,
# taskbar and normal Explorer views. The old 256 px frame dominated the exe.
$Sizes = @(16, 32, 48)

function New-IconPng {
    param([int]$Size)

    $bitmap = [System.Drawing.Bitmap]::new(
        $Size,
        $Size,
        [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.Clear([System.Drawing.Color]::Transparent)

    $margin = [single][Math]::Max(1.0, $Size * 0.035)
    $rect = [System.Drawing.RectangleF]::new(
        $margin,
        $margin,
        $Size - $margin * 2,
        $Size - $margin * 2)
    $radius = [single][Math]::Max(2.0, $Size * 0.22)
    $diameter = $radius * 2
    $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $path.AddArc($rect.X, $rect.Y, $diameter, $diameter, 180, 90)
    $path.AddArc($rect.Right - $diameter, $rect.Y, $diameter, $diameter, 270, 90)
    $path.AddArc($rect.Right - $diameter, $rect.Bottom - $diameter, $diameter, $diameter, 0, 90)
    $path.AddArc($rect.X, $rect.Bottom - $diameter, $diameter, $diameter, 90, 90)
    $path.CloseFigure()

    # Flat fill instead of a gradient. It looks the same at icon sizes and
    # compresses to a much smaller PNG.
    $background = [System.Drawing.SolidBrush]::new(
        [System.Drawing.Color]::FromArgb(37, 99, 235))
    $graphics.FillPath($background, $path)

    $x = $rect.X
    $y = $rect.Y
    $w = $rect.Width
    $h = $rect.Height
    $bolt = [System.Drawing.PointF[]]@(
        [System.Drawing.PointF]::new($x + $w * 0.55, $y + $h * 0.15),
        [System.Drawing.PointF]::new($x + $w * 0.24, $y + $h * 0.56),
        [System.Drawing.PointF]::new($x + $w * 0.46, $y + $h * 0.56),
        [System.Drawing.PointF]::new($x + $w * 0.39, $y + $h * 0.86),
        [System.Drawing.PointF]::new($x + $w * 0.76, $y + $h * 0.43),
        [System.Drawing.PointF]::new($x + $w * 0.53, $y + $h * 0.43)
    )
    $white = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::White)
    $graphics.FillPolygon($white, $bolt)

    $memory = [System.IO.MemoryStream]::new()
    $bitmap.Save($memory, [System.Drawing.Imaging.ImageFormat]::Png)
    $bytes = $memory.ToArray()

    $white.Dispose()
    $background.Dispose()
    $path.Dispose()
    $graphics.Dispose()
    $bitmap.Dispose()
    $memory.Dispose()
    return $bytes
}

$images = @()
foreach ($size in $Sizes) {
    $images += ,(New-IconPng -Size $size)
}

$stream = [System.IO.File]::Open($OutputPath, [System.IO.FileMode]::Create)
$writer = [System.IO.BinaryWriter]::new($stream)
$offset = 6 + 16 * $images.Count

$writer.Write([UInt16]0)
$writer.Write([UInt16]1)
$writer.Write([UInt16]$images.Count)

for ($i = 0; $i -lt $images.Count; $i++) {
    $size = $Sizes[$i]
    $data = [byte[]]$images[$i]
    $dimension = if ($size -ge 256) { 0 } else { $size }
    $writer.Write([byte]$dimension)
    $writer.Write([byte]$dimension)
    $writer.Write([byte]0)
    $writer.Write([byte]0)
    $writer.Write([UInt16]1)
    $writer.Write([UInt16]32)
    $writer.Write([UInt32]$data.Length)
    $writer.Write([UInt32]$offset)
    $offset += $data.Length
}

foreach ($image in $images) {
    $writer.Write([byte[]]$image)
}

$writer.Flush()
$writer.Dispose()
$stream.Dispose()

Write-Host ("Created {0} ({1:N0} bytes)" -f $OutputPath, (Get-Item $OutputPath).Length)
