# Genera el logo por defecto de EcclesiaCast (tanda Q de la 1.6.1): el ícono de
# sitio/img/logo.svg con el nombre al lado, centrado en un PNG de 1920x1080 con
# fondo transparente, así se proyecta al tamaño justo. El PNG queda en el repositorio
# (src/EcclesiaCast.App/Assets/logo-ecclesiacast.png); sólo hace falta correrlo si
# cambia el dibujo:
#
#   powershell -File installer\make-logo.ps1 -Out src\EcclesiaCast.App\Assets\logo-ecclesiacast.png

param([string]$Out, [int]$W = 1920, [int]$H = 1080)
Add-Type -AssemblyName System.Drawing

$bmp = New-Object System.Drawing.Bitmap $W, $H, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
$g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
$g.Clear([System.Drawing.Color]::Transparent)

$iconSize = 300.0
$s = $iconSize / 200.0
$font = New-Object System.Drawing.Font("Segoe UI", 150, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
$fmt = [System.Drawing.StringFormat]::GenericTypographic
$text = "EcclesiaCast"
$size = $g.MeasureString($text, $font, 100000, $fmt)
$gap = 56.0
$total = $iconSize + $gap + $size.Width
$x0 = ($W - $total) / 2.0
$y0 = ($H - $iconSize) / 2.0

function P([double]$x, [double]$y) { New-Object System.Drawing.PointF ([float]($x0 + $x * $s)), ([float]($y0 + $y * $s)) }

function RoundRect([double]$x, [double]$y, [double]$w, [double]$h, [double]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = 2 * $r * $s
    $X = $x0 + $x * $s; $Y = $y0 + $y * $s; $Wd = $w * $s; $Hd = $h * $s
    $p.AddArc([float]$X, [float]$Y, [float]$d, [float]$d, 180, 90)
    $p.AddArc([float]($X + $Wd - $d), [float]$Y, [float]$d, [float]$d, 270, 90)
    $p.AddArc([float]($X + $Wd - $d), [float]($Y + $Hd - $d), [float]$d, [float]$d, 0, 90)
    $p.AddArc([float]$X, [float]($Y + $Hd - $d), [float]$d, [float]$d, 90, 90)
    $p.CloseFigure()
    $p
}

# Fondo del ícono, azul de la marca
$bg = RoundRect 0 0 200 200 44
$g.FillPath((New-Object System.Drawing.SolidBrush ([System.Drawing.ColorTranslator]::FromHtml("#13294B"))), $bg)

# La pantalla
$screen = RoundRect 38 54 124 92 13
$pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), ([float](10 * $s))
$g.DrawPath($pen, $screen)

# Llama: M100 66 C107 79 124 92 124 110 C124 124 113 134 100 134 C87 134 76 124 76 110 C76 99 83 91 88 83 C89 91 93 96 98 97 C95 87 96 76 100 66 Z
$f = New-Object System.Drawing.Drawing2D.GraphicsPath
$f.AddBezier((P 100 66), (P 107 79), (P 124 92), (P 124 110))
$f.AddBezier((P 124 110), (P 124 124), (P 113 134), (P 100 134))
$f.AddBezier((P 100 134), (P 87 134), (P 76 124), (P 76 110))
$f.AddBezier((P 76 110), (P 76 99), (P 83 91), (P 88 83))
$f.AddBezier((P 88 83), (P 89 91), (P 93 96), (P 98 97))
$f.AddBezier((P 98 97), (P 95 87), (P 96 76), (P 100 66))
$f.CloseFigure()
$g.FillPath((New-Object System.Drawing.SolidBrush ([System.Drawing.ColorTranslator]::FromHtml("#F4B942"))), $f)

# M100 106 C104 112 111 116 111 122 C111 128 106 132 100 132 C94 132 89 128 89 122 C89 116 95 112 100 106 Z
$c = New-Object System.Drawing.Drawing2D.GraphicsPath
$c.AddBezier((P 100 106), (P 104 112), (P 111 116), (P 111 122))
$c.AddBezier((P 111 122), (P 111 128), (P 106 132), (P 100 132))
$c.AddBezier((P 100 132), (P 94 132), (P 89 128), (P 89 122))
$c.AddBezier((P 89 122), (P 89 116), (P 95 112), (P 100 106))
$c.CloseFigure()
$g.FillPath((New-Object System.Drawing.SolidBrush ([System.Drawing.ColorTranslator]::FromHtml("#FFE2A0"))), $c)

# El nombre, centrado en alto con el ícono
$tx = $x0 + $iconSize + $gap
$ty = $y0 + ($iconSize - $size.Height) / 2.0 - 6
$g.DrawString($text, $font, [System.Drawing.Brushes]::White, [float]$tx, [float]$ty, $fmt)

$g.Dispose()
$bmp.Save($Out, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
"ok $total x $($size.Height)"
