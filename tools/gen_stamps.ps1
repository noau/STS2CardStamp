# Generates the 11 placeholder->final stamp icons: assets/stamps/a0.png .. a10.png (128x128, transparent).
# Run with Windows PowerShell 5.1 (System.Drawing):
#   powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\gen_stamps.ps1
Add-Type -AssemblyName System.Drawing

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$outDir = Join-Path $root 'assets\stamps'
New-Item -ItemType Directory -Force -Path $outDir | Out-Null

function Hex([string]$h) { return [System.Drawing.ColorTranslator]::FromHtml("#$h") }
function WithAlpha([System.Drawing.Color]$c, [int]$a) { return [System.Drawing.Color]::FromArgb($a, $c.R, $c.G, $c.B) }
function Mix([System.Drawing.Color]$a, [System.Drawing.Color]$b, [double]$t) {
    return [System.Drawing.Color]::FromArgb(
        [int][Math]::Round($a.R + ($b.R - $a.R) * $t),
        [int][Math]::Round($a.G + ($b.G - $a.G) * $t),
        [int][Math]::Round($a.B + ($b.B - $a.B) * $t))
}
function Lighten([System.Drawing.Color]$c, [double]$t) { return Mix $c ([System.Drawing.Color]::White) $t }
function Darken([System.Drawing.Color]$c, [double]$t) { return Mix $c ([System.Drawing.Color]::Black) $t }

# Enamel colors per ascension A0..A10 (same palette as the earlier placeholder).
$enamelHex = @('D9D9D2','B8C4CC','8FB3C7','6FAE8F','4F9E6E','4F8FC0','6B6FD1','9A64C8','C95FA8','E0A03A','E0483E')

# Rim metal per tier range.
function Get-Rim($tier) {
    if ($tier -eq 0) { return @((Hex 'FBFBF7'), (Hex 'C6CBCB'), (Hex '7E8589')) }        # pearl silver
    if ($tier -le 3) { return @((Hex 'F2C08A'), (Hex 'B06A2E'), (Hex '5E3410')) }        # bronze
    if ($tier -le 6) { return @((Hex 'FFFFFF'), (Hex 'C3C9CF'), (Hex '6F7780')) }        # silver
    if ($tier -le 9) { return @((Hex 'FFE9A6'), (Hex 'E0A93A'), (Hex '7C5310')) }        # gold
    return @((Hex 'FFD0AE'), (Hex 'D9534F'), (Hex '6E1515'))                            # crimson gold (A10)
}

$W = 128
$CX = 64.0
$CY = 64.0
$R_OUTER = 58.0
$R_ENAMEL = 45.0

for ($tier = 0; $tier -le 10; $tier++) {
    $bmp = New-Object System.Drawing.Bitmap $W, $W
    $bmp.SetResolution(96, 96)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAlias
    $g.Clear([System.Drawing.Color]::Transparent)

    $enamel = Hex $enamelHex[$tier]
    $rim = Get-Rim $tier
    $rimLight = $rim[0]; $rimBase = $rim[1]; $rimDark = $rim[2]

    # 1. Soft drop shadow
    foreach ($s in @(@(3.0, 30), @(5.0, 22), @(7.0, 14))) {
        $b = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb($s[1], 0, 0, 0))
        $g.FillEllipse($b, [single]($CX - $R_OUTER - $s[0] * 0.3), [single]($CY - $R_OUTER + $s[0]), [single](2 * $R_OUTER + $s[0] * 0.6), [single](2 * $R_OUTER + $s[0] * 0.6))
        $b.Dispose()
    }

    # A10: faint outer glow ring
    if ($tier -eq 10) {
        $gp = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(90, 255, 196, 110)), 3.0
        $g.DrawEllipse($gp, [single]($CX - $R_OUTER - 2), [single]($CY - $R_OUTER - 2), [single](2 * $R_OUTER + 4), [single](2 * $R_OUTER + 4))
        $gp.Dispose()
    }

    # 2. Metal rim (vertical gradient)
    $rimRect = [System.Drawing.RectangleF]::new([single]($CX - $R_OUTER), [single]($CY - $R_OUTER), [single](2 * $R_OUTER), [single](2 * $R_OUTER))
    $lgb = New-Object System.Drawing.Drawing2D.LinearGradientBrush ([System.Drawing.Point]::new(0, 4)), ([System.Drawing.Point]::new(0, 124)), $rimBase, $rimBase
    $cb = New-Object System.Drawing.Drawing2D.ColorBlend
    $cb.Colors = [System.Drawing.Color[]]@($rimLight, $rimBase, $rimBase, $rimDark)
    $cb.Positions = [single[]]@(0.0, 0.36, 0.64, 1.0)
    $lgb.InterpolationColors = $cb
    $g.FillEllipse($lgb, $rimRect)
    $lgb.Dispose()

    # Rim outline
    $pOut = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(150, 20, 14, 10)), 2.2
    $g.DrawEllipse($pOut, $rimRect)
    $pOut.Dispose()

    # Rim specular arc (top-left)
    $pHl = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(130, 255, 255, 255)), 2.2
    $pHl.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pHl.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $g.DrawArc($pHl, [single]($CX - 52), [single]($CY - 52), 104.0, 104.0, 205.0, 62.0)
    $pHl.Dispose()
    $pHl2 = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(60, 255, 255, 255)), 1.6
    $g.DrawArc($pHl2, [single]($CX - 52), [single]($CY - 52), 104.0, 104.0, 30.0, 40.0)
    $pHl2.Dispose()

    # 3. Groove between rim and enamel
    $pGr = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(150, 15, 12, 10)), 2.0
    $g.DrawEllipse($pGr, [single]($CX - $R_ENAMEL - 2.0), [single]($CY - $R_ENAMEL - 2.0), [single](2 * $R_ENAMEL + 4.0), [single](2 * $R_ENAMEL + 4.0))
    $pGr.Dispose()

    # 4. Enamel disc (radial gradient)
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddEllipse([single]($CX - $R_ENAMEL), [single]($CY - $R_ENAMEL), [single](2 * $R_ENAMEL), [single](2 * $R_ENAMEL))
    $pgb = New-Object System.Drawing.Drawing2D.PathGradientBrush $path
    $pgb.CenterPoint = [System.Drawing.PointF]::new([single]($CX - 11), [single]($CY - 14))
    $pgb.CenterColor = Lighten $enamel 0.55
    $pgb.SurroundColors = [System.Drawing.Color[]]@((Darken $enamel 0.34))
    $g.FillPath($pgb, $path)
    $pgb.Dispose()

    # Enamel top gloss
    $gloss = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(58, 255, 255, 255))
    $g.FillEllipse($gloss, [single]($CX - 27), [single]($CY - 37), [single]54, [single]22)
    $gloss.Dispose()
    # Thin inner rim light at bottom
    $pIn = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(55, 255, 255, 255)), 1.4
    $g.DrawArc($pIn, [single]($CX - $R_ENAMEL + 3), [single]($CY - $R_ENAMEL + 3), [single](2 * $R_ENAMEL - 6), [single](2 * $R_ENAMEL - 6), 35.0, 110.0)
    $pIn.Dispose()

    # 5. Numeral
    $text = if ($tier -eq 10) { 'A10' } else { "A$tier" }
    $fontSize = if ($tier -eq 10) { 34.0 } else { 40.0 }
    $family = [System.Drawing.FontFamily]::new('Segoe UI')
    $style = [int][System.Drawing.FontStyle]::Bold
    $sf = New-Object System.Drawing.StringFormat
    $sf.Alignment = [System.Drawing.StringAlignment]::Center
    $sf.LineAlignment = [System.Drawing.StringAlignment]::Center
    $textRect = [System.Drawing.RectangleF]::new([single]($CX - 50), [single]($CY - 40 - 1), 100.0, 80.0)
    $tp = New-Object System.Drawing.Drawing2D.GraphicsPath
    $tp.AddString($text, $family, $style, [single]$fontSize, $textRect, $sf)

    # shadow
    $mShadow = New-Object System.Drawing.Drawing2D.Matrix
    $mShadow.Translate(0, 2.5)
    $tpShadow = $tp.Clone()
    $tpShadow.Transform($mShadow)
    $shadowBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(110, 0, 0, 0))
    $g.FillPath($shadowBrush, $tpShadow)
    $shadowBrush.Dispose(); $tpShadow.Dispose(); $mShadow.Dispose()

    # dark outline + white fill
    $outlinePen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(215, 22, 18, 16)), 4.2
    $outlinePen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
    $g.DrawPath($outlinePen, $tp)
    $outlinePen.Dispose()
    $fillBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 255, 255, 252))
    $g.FillPath($fillBrush, $tp)
    $fillBrush.Dispose(); $tp.Dispose(); $sf.Dispose(); $family.Dispose()

    $g.Dispose()
    $dest = Join-Path $outDir ("a{0}.png" -f $tier)
    $bmp.Save($dest, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    Write-Output "wrote $dest"
}

# Empty slot (cards without a stamp yet): same seal design as the tier stamps, but in dark iron / black metal
# (lighter steel rim + charcoal enamel) and without any numeral, so it stays visible on the dark panel
# without looking like an earned tier.
$bmp = New-Object System.Drawing.Bitmap $W, $W
$bmp.SetResolution(96, 96)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
$g.Clear([System.Drawing.Color]::Transparent)

$rimLight = Hex '99A3AB'
$rimBase = Hex '4A5158'
$rimDark = Hex '14171A'
$enamel = Hex '363D44'

# 1. Soft drop shadow
foreach ($s in @(@(3.0, 34), @(5.0, 26), @(7.0, 16))) {
    $b = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb($s[1], 0, 0, 0))
    $g.FillEllipse($b, [single]($CX - $R_OUTER - $s[0] * 0.3), [single]($CY - $R_OUTER + $s[0]), [single](2 * $R_OUTER + $s[0] * 0.6), [single](2 * $R_OUTER + $s[0] * 0.6))
    $b.Dispose()
}

# 2. Dark metal rim (vertical gradient)
$rimRect = [System.Drawing.RectangleF]::new([single]($CX - $R_OUTER), [single]($CY - $R_OUTER), [single](2 * $R_OUTER), [single](2 * $R_OUTER))
$lgb = New-Object System.Drawing.Drawing2D.LinearGradientBrush ([System.Drawing.Point]::new(0, 4)), ([System.Drawing.Point]::new(0, 124)), $rimBase, $rimBase
$cb = New-Object System.Drawing.Drawing2D.ColorBlend
$cb.Colors = [System.Drawing.Color[]]@($rimLight, $rimBase, $rimBase, $rimDark)
$cb.Positions = [single[]]@(0.0, 0.36, 0.64, 1.0)
$lgb.InterpolationColors = $cb
$g.FillEllipse($lgb, $rimRect)
$lgb.Dispose()

$pOut = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(170, 0, 0, 0)), 2.2
$g.DrawEllipse($pOut, $rimRect)
$pOut.Dispose()

# Steel specular arcs on the rim
$pHl = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(150, 255, 255, 255)), 2.2
$pHl.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
$pHl.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
$g.DrawArc($pHl, [single]($CX - 52), [single]($CY - 52), 104.0, 104.0, 205.0, 62.0)
$pHl.Dispose()
$pHl2 = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(70, 255, 255, 255)), 1.6
$g.DrawArc($pHl2, [single]($CX - 52), [single]($CY - 52), 104.0, 104.0, 30.0, 40.0)
$pHl2.Dispose()

# 3. Groove between rim and enamel
$pGr = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(170, 0, 0, 0)), 2.0
$g.DrawEllipse($pGr, [single]($CX - $R_ENAMEL - 2.0), [single]($CY - $R_ENAMEL - 2.0), [single](2 * $R_ENAMEL + 4.0), [single](2 * $R_ENAMEL + 4.0))
$pGr.Dispose()

# 4. Charcoal enamel disc (radial gradient)
$path = New-Object System.Drawing.Drawing2D.GraphicsPath
$path.AddEllipse([single]($CX - $R_ENAMEL), [single]($CY - $R_ENAMEL), [single](2 * $R_ENAMEL), [single](2 * $R_ENAMEL))
$pgb = New-Object System.Drawing.Drawing2D.PathGradientBrush $path
$pgb.CenterPoint = [System.Drawing.PointF]::new([single]($CX - 11), [single]($CY - 14))
$pgb.CenterColor = Lighten $enamel 0.45
$pgb.SurroundColors = [System.Drawing.Color[]]@((Darken $enamel 0.45))
$g.FillPath($pgb, $path)
$pgb.Dispose()

# Enamel top gloss + inner rim light
$gloss = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(44, 255, 255, 255))
$g.FillEllipse($gloss, [single]($CX - 27), [single]($CY - 37), [single]54, [single]22)
$gloss.Dispose()
$pIn = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(46, 255, 255, 255)), 1.4
$g.DrawArc($pIn, [single]($CX - $R_ENAMEL + 3), [single]($CY - $R_ENAMEL + 3), [single](2 * $R_ENAMEL - 6), [single](2 * $R_ENAMEL - 6), 35.0, 110.0)
$pIn.Dispose()

$g.Dispose()
$dest = Join-Path $outDir 'empty.png'
$bmp.Save($dest, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
Write-Output "wrote $dest"
