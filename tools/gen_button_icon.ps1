# Generates assets/ui/card_stamp_icon.png (224x139, transparent): compendium "Card Stamps" button icon.
# Concept: bold hand-drawn "A10" lettering (top ascension = the highest stamp).
# Style follows the other compendium bottom-button icons:
#   - thick semi-transparent BLACK outline (alpha ~130, like submenu_history/stats/trophy_icon.png)
#   - muted two-tone fills with inner shading / rim light (hand-painted look)
#   - slight per-letter rotation & baseline jitter + small gold sparkles
# Run: powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\gen_button_icon.ps1
Add-Type -AssemblyName System.Drawing

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$outDir = Join-Path $root 'assets\ui'
New-Item -ItemType Directory -Force -Path $outDir | Out-Null

function Hex([string]$h) { return [System.Drawing.ColorTranslator]::FromHtml("#$h") }
function WithAlpha([System.Drawing.Color]$c, [int]$a) { return [System.Drawing.Color]::FromArgb($a, $c.R, $c.G, $c.B) }

function New-SparklePoints([double]$cx, [double]$cy, [double]$r) {
    $pts = New-Object System.Collections.Generic.List[System.Drawing.PointF]
    for ($i = 0; $i -lt 8; $i++) {
        $rr = if ($i % 2 -eq 0) { $r } else { $r * 0.3 }
        $a = ($i * 45.0 - 90.0) * [Math]::PI / 180.0
        $pts.Add([System.Drawing.PointF]::new([single]($cx + $rr * [Math]::Cos($a)), [single]($cy + $rr * [Math]::Sin($a))))
    }
    return $pts.ToArray()
}

# Builds a glyph path in its own local space (top-left of the glyph bounds at 0,0) together with its size.
function New-Glyph([string]$ch, $family, [int]$style, [double]$emSize) {
    $sf = New-Object System.Drawing.StringFormat ([System.Drawing.StringFormat]::GenericTypographic)
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $p.AddString($ch, $family, $style, [single]$emSize, [System.Drawing.PointF]::new(0, 0), $sf)
    $b = $p.GetBounds()
    $m = New-Object System.Drawing.Drawing2D.Matrix
    $m.Translate(-$b.X, -$b.Y)
    $p.Transform($m)
    $m.Dispose(); $sf.Dispose()
    return [pscustomobject]@{ Path = $p; W = [double]$b.Width; H = [double]$b.Height }
}

$W = 224; $H = 139
$bmp = New-Object System.Drawing.Bitmap $W, $H
$bmp.SetResolution(96, 96)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
$g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
$g.Clear([System.Drawing.Color]::Transparent)

# Muted palette sampled from the existing compendium icons (trophy gold + history bookmark red).
$gold = Hex 'e8c04a';       $goldShade = Hex 'b98a2c';  $goldLight = Hex 'f8e59a'
$coral = Hex 'd26a4c';      $coralShade = Hex '9f4631'; $coralLight = Hex 'f0a98f'
$outline = [System.Drawing.Color]::Black
$sparkle = Hex 'e8c04a'

# ---- Lettering: "A" (gold) + "1" "0" (coral), slightly rotated/jittered like hand lettering ----------
$family = New-Object System.Drawing.FontFamily 'Comic Sans MS'
$style = [int][System.Drawing.FontStyle]::Bold
$em = 100.0
$targetH = 94.0

$specs = @(
    @{ Ch = 'A'; Fill = $gold;  Shade = $goldShade;  Light = $goldLight;  Rot = -5.0; Dy = 2.0;  GapAfter = 5.0 },
    @{ Ch = '1'; Fill = $coral; Shade = $coralShade; Light = $coralLight; Rot = 4.0;  Dy = -3.0; GapAfter = -1.0 },
    @{ Ch = '0'; Fill = $coral; Shade = $coralShade; Light = $coralLight; Rot = 3.0;  Dy = 2.0;  GapAfter = 0.0 }
)

# Measure & scale each glyph to the same cap height, then lay them out horizontally.
$glyphs = @()
$totalW = 0.0
foreach ($s in $specs) {
    $gl = New-Glyph $s.Ch $family $style $em
    $sc = $targetH / $gl.H
    $m = New-Object System.Drawing.Drawing2D.Matrix
    $m.Scale([single]$sc, [single]$sc)
    $gl.Path.Transform($m); $m.Dispose()
    $gl.W = $gl.W * $sc; $gl.H = $targetH
    $glyphs += [pscustomobject]@{ Spec = $s; Path = $gl.Path; W = $gl.W; H = $gl.H }
    $totalW += $gl.W + $s.GapAfter
}

$startX = ($W - $totalW) / 2.0
$cy = $H / 2.0
$cursorX = $startX

$penOutline1 = New-Object System.Drawing.Pen (WithAlpha $outline 132), 17.0
$penOutline1.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
$penOutline2 = New-Object System.Drawing.Pen (WithAlpha $outline 58), 14.0
$penOutline2.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
$penInk = New-Object System.Drawing.Pen (WithAlpha $outline 90), 3.2
$penInk.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round

foreach ($gl in $glyphs) {
    $s = $gl.Spec
    $cx = $cursorX + $gl.W / 2.0
    $cyy = $cy + $s.Dy
    # place glyph: rotate around its own centre, then move into position
    $m = New-Object System.Drawing.Drawing2D.Matrix
    $m.Translate([single](-$gl.W / 2.0), [single](-$gl.H / 2.0))
    $m.Rotate([single]$s.Rot)
    $m.Translate([single]$cx, [single]$cyy)
    $gl.Path.Transform($m); $m.Dispose()

    # 1) thick semi-transparent black outline (drawn twice with a tiny offset for a sketchy marker edge)
    $g.DrawPath($penOutline1, $gl.Path)
    $ghost = $gl.Path.Clone()
    $mg = New-Object System.Drawing.Drawing2D.Matrix
    $mg.Translate(1.4, 1.0)
    $ghost.Transform($mg); $mg.Dispose()
    $g.DrawPath($penOutline2, $ghost)
    $ghost.Dispose()

    # 2) flat base fill
    $bFill = New-Object System.Drawing.SolidBrush $s.Fill
    $g.FillPath($bFill, $gl.Path)
    $bFill.Dispose()

    # 3) hand-painted shading clipped inside the glyph: bottom-right shadow + top-left rim light
    $g.SetClip($gl.Path, [System.Drawing.Drawing2D.CombineMode]::Intersect)
    $shade = $gl.Path.Clone()
    $ms = New-Object System.Drawing.Drawing2D.Matrix
    $ms.Translate(-3.2, -4.0)
    $shade.Transform($ms); $ms.Dispose()
    $bShade = New-Object System.Drawing.SolidBrush (WithAlpha $s.Shade 235)
    $g.FillPath($bShade, $shade)
    $bShade.Dispose(); $shade.Dispose()

    $light = $gl.Path.Clone()
    $ml = New-Object System.Drawing.Drawing2D.Matrix
    $ml.Translate(2.4, 3.0)
    $light.Transform($ml); $ml.Dispose()
    $bLight = New-Object System.Drawing.SolidBrush (WithAlpha $s.Light 150)
    $g.FillPath($bLight, $light)
    $bLight.Dispose(); $light.Dispose()
    $g.ResetClip()

    # 4) thin hand-inked edge line
    $g.DrawPath($penInk, $gl.Path)

    $cursorX += $gl.W + $s.GapAfter
}

$penOutline1.Dispose(); $penOutline2.Dispose(); $penInk.Dispose()

# ---- Small gold sparkles (like the trophy icon) ------------------------------------------------------
$bSp = New-Object System.Drawing.SolidBrush $sparkle
$s1 = New-Object System.Drawing.Drawing2D.GraphicsPath; $s1.AddPolygon([System.Drawing.PointF[]](New-SparklePoints 24 34 9.5)); $g.FillPath($bSp, $s1); $s1.Dispose()
$s2 = New-Object System.Drawing.Drawing2D.GraphicsPath; $s2.AddPolygon([System.Drawing.PointF[]](New-SparklePoints 205 104 7.5)); $g.FillPath($bSp, $s2); $s2.Dispose()
$bSp.Dispose()

$g.Dispose()
$dest = Join-Path $outDir 'card_stamp_icon.png'
$bmp.Save($dest, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
Write-Output "wrote $dest"
