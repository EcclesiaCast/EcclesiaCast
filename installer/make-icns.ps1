# Generates the Mac icon (EcclesiaCast.icns) from the same artwork as the
# Windows .ico: sitio/img/logo.svg, a screen with a flame on a navy rounded
# square. The logo is simple enough to be drawn here as shapes, so every size
# is sharp (the .ico scales down a 512 px picture; a Mac wants 1024).
#
# macOS draws its icons on a grid: the rounded square is 824 of 1024 points,
# centered, with the rest transparent. Without that margin the icon looks
# bigger than every other one in the Dock and in Applications, so the
# artwork is drawn at that size, not edge to edge.
#
# The .icns is committed, so this only needs to run when the artwork changes:
#
#   powershell -ExecutionPolicy Bypass -File installer\make-icns.ps1
#
# Every entry is a PNG (allowed by macOS since 10.7), so no other tool is
# needed. It also leaves the 1024 px picture next to it to look at.

param(
    [string]$IcnsPath = (Join-Path $PSScriptRoot '..\src\EcclesiaCast.Desktop\mac\EcclesiaCast.icns'),
    [string]$PreviewPath = (Join-Path $PSScriptRoot '..\docs\img\icono-mac-1024.png')
)

Add-Type -AssemblyName System.Drawing

# The colors of logo.svg.
$navy = [System.Drawing.ColorTranslator]::FromHtml('#13294B')
$white = [System.Drawing.Color]::White
$flame = [System.Drawing.ColorTranslator]::FromHtml('#F4B942')
$core = [System.Drawing.ColorTranslator]::FromHtml('#FFE2A0')

function New-RoundedRect([single]$x, [single]$y, [single]$w, [single]$h, [single]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = 2 * $r
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return ,$p
}

# A path of logo.svg: a start point and cubic curves, each as six numbers.
function New-CurvePath([single[]]$start, [single[][]]$curves) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $x = $start[0]; $y = $start[1]
    foreach ($c in $curves) {
        $p.AddBezier($x, $y, $c[0], $c[1], $c[2], $c[3], $c[4], $c[5])
        $x = $c[4]; $y = $c[5]
    }
    $p.CloseFigure()
    return ,$p
}

function New-MacIcon([int]$s) {
    $bmp = New-Object System.Drawing.Bitmap($s, $s, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    # logo.svg is 200 units wide; on the Mac grid it fills 824 of 1024.
    $unit = ($s * 824.0 / 1024.0) / 200.0
    $offset = ($s - 200.0 * $unit) / 2.0
    $g.TranslateTransform([single]$offset, [single]$offset)
    $g.ScaleTransform([single]$unit, [single]$unit)

    $back = New-RoundedRect 0 0 200 200 44
    $brush = New-Object System.Drawing.SolidBrush($navy)
    $g.FillPath($brush, $back); $brush.Dispose(); $back.Dispose()

    $screen = New-RoundedRect 38 54 124 92 13
    $pen = New-Object System.Drawing.Pen($white, 10)
    $g.DrawPath($pen, $screen); $pen.Dispose(); $screen.Dispose()

    $outer = New-CurvePath @(100, 66) @(
        @(107, 79, 124, 92, 124, 110),
        @(124, 124, 113, 134, 100, 134),
        @(87, 134, 76, 124, 76, 110),
        @(76, 99, 83, 91, 88, 83),
        @(89, 91, 93, 96, 98, 97),
        @(95, 87, 96, 76, 100, 66))
    $brush = New-Object System.Drawing.SolidBrush($flame)
    $g.FillPath($brush, $outer); $brush.Dispose(); $outer.Dispose()

    $inner = New-CurvePath @(100, 106) @(
        @(104, 112, 111, 116, 111, 122),
        @(111, 128, 106, 132, 100, 132),
        @(94, 132, 89, 128, 89, 122),
        @(89, 116, 95, 112, 100, 106))
    $brush = New-Object System.Drawing.SolidBrush($core)
    $g.FillPath($brush, $inner); $brush.Dispose(); $inner.Dispose()

    $g.Dispose()
    return ,$bmp
}

function Get-PngBytes([System.Drawing.Bitmap]$bmp) {
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    return ,$ms.ToArray()
}

function Write-BigEndian([System.IO.BinaryWriter]$bw, [int]$value) {
    $b = [BitConverter]::GetBytes($value)
    [Array]::Reverse($b)
    $bw.Write($b)
}

# The entries macOS reads: the size in pixels of each kind. ic11 to ic14 are
# the "@2x" ones (twice the pixels for the same points on a Retina screen).
$entries = @(
    @{ Type = 'icp4'; Size = 16 },
    @{ Type = 'icp5'; Size = 32 },
    @{ Type = 'icp6'; Size = 64 },
    @{ Type = 'ic07'; Size = 128 },
    @{ Type = 'ic08'; Size = 256 },
    @{ Type = 'ic09'; Size = 512 },
    @{ Type = 'ic10'; Size = 1024 },
    @{ Type = 'ic11'; Size = 32 },
    @{ Type = 'ic12'; Size = 64 },
    @{ Type = 'ic13'; Size = 256 },
    @{ Type = 'ic14'; Size = 512 }
)

$pngs = @{}
foreach ($e in $entries) {
    if (-not $pngs.ContainsKey($e.Size)) {
        $bmp = New-MacIcon $e.Size
        $pngs[$e.Size] = Get-PngBytes $bmp
        if ($e.Size -eq 1024) {
            $dir = Split-Path -Parent $PreviewPath
            if ($dir -and -not (Test-Path $dir)) { New-Item -ItemType Directory -Path $dir | Out-Null }
            $bmp.Save($PreviewPath, [System.Drawing.Imaging.ImageFormat]::Png)
        }
        $bmp.Dispose()
    }
}

$body = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter($body)
foreach ($e in $entries) {
    $bytes = $pngs[$e.Size]
    $bw.Write([System.Text.Encoding]::ASCII.GetBytes($e.Type))
    Write-BigEndian $bw (8 + $bytes.Length)
    $bw.Write([byte[]]$bytes, 0, $bytes.Length)
}
$bw.Flush()
$content = $body.ToArray()

$out = New-Object System.IO.MemoryStream
$ow = New-Object System.IO.BinaryWriter($out)
$ow.Write([System.Text.Encoding]::ASCII.GetBytes('icns'))
Write-BigEndian $ow (8 + $content.Length)
$ow.Write([byte[]]$content, 0, $content.Length)
$ow.Flush()

$dir = Split-Path -Parent $IcnsPath
if ($dir -and -not (Test-Path $dir)) { New-Item -ItemType Directory -Path $dir | Out-Null }
[System.IO.File]::WriteAllBytes($IcnsPath, $out.ToArray())
Write-Output ("icns: {0} bytes, {1} entries" -f (Get-Item $IcnsPath).Length, $entries.Count)
