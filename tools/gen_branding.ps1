# Generates the mod's branding images:
#   - STS2CardStamp/mod_image.png   (256x256, in-game Mods list icon inside the PCK): slate tile + A10 stamp + "CARD STAMP"
#   - workshop/upload/image.png     (512x512, Steam Workshop cover): slate tile + big A10 stamp & title on top,
#                                    and the in-game card crop (上勾拳 with an A2 stamp) on the bottom half so the
#                                    sticker-on-card idea reads at a glance.
# Run: powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\gen_branding.ps1
Add-Type -AssemblyName System.Drawing

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$stampPath = Join-Path $root 'assets\stamps\a10.png'
$cardCropPath = Join-Path $root 'workshop\design\card_crop.png'
$modImagePath = Join-Path $root 'STS2CardStamp\mod_image.png'
$workshopImagePath = Join-Path $root 'workshop\upload\image.png'
New-Item -ItemType Directory -Force -Path (Split-Path -Parent $modImagePath) | Out-Null
New-Item -ItemType Directory -Force -Path (Split-Path -Parent $workshopImagePath) | Out-Null

function Hex([string]$h) { return [System.Drawing.ColorTranslator]::FromHtml("#$h") }

function New-RoundedRect([double]$x, [double]$y, [double]$w, [double]$h, [double]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2.0
    $p.AddArc([single]$x, [single]$y, [single]$d, [single]$d, 180, 90)
    $p.AddArc([single]($x + $w - $d), [single]$y, [single]$d, [single]$d, 270, 90)
    $p.AddArc([single]($x + $w - $d), [single]($y + $h - $d), [single]$d, [single]$d, 0, 90)
    $p.AddArc([single]$x, [single]($y + $h - $d), [single]$d, [single]$d, 90, 90)
    $p.CloseFigure()
    return $p
}

function Draw-TileBackground($g, [int]$size, [double]$s) {
    $inset = 14.0 * $s
    $radius = 92.0 * $s
    $tile = New-RoundedRect $inset $inset ($size - 2 * $inset) ($size - 2 * $inset) $radius
    $bg = New-Object System.Drawing.Drawing2D.LinearGradientBrush ([System.Drawing.Point]::new(0, [int]$inset)), ([System.Drawing.Point]::new(0, [int]($size - $inset))), (Hex '24333a'), (Hex '121a1e')
    $g.FillPath($bg, $tile)
    $bg.Dispose()
    $borderPen = New-Object System.Drawing.Pen (Hex 'c9a24a'), ([single](4.0 * $s))
    $g.DrawPath($borderPen, $tile)
    $borderPen.Dispose()
    $tile.Dispose()
}

# Draws outlined text (dark outline + cream/gold fill) at the given top-left position.
function Draw-OutlinedText($g, [string]$text, $family, [double]$fontPx, [double]$x, [double]$y, $fillColor, [double]$outlinePx, [double]$scale, [System.Drawing.StringAlignment]$align = [System.Drawing.StringAlignment]::Near) {
    $sf = New-Object System.Drawing.StringFormat
    $sf.Alignment = $align
    $sf.LineAlignment = [System.Drawing.StringAlignment]::Near
    $rect = [System.Drawing.RectangleF]::new([single]$x, [single]$y, 600.0, [single]($fontPx * 1.6))
    $style = [int][System.Drawing.FontStyle]::Bold
    $tp = New-Object System.Drawing.Drawing2D.GraphicsPath
    $tp.AddString($text, $family, $style, [single]$fontPx, $rect, $sf)
    if ($align -eq [System.Drawing.StringAlignment]::Center) {
        $b = $tp.GetBounds()
        $m = New-Object System.Drawing.Drawing2D.Matrix
        $m.Translate([single](-$b.X - $b.Width / 2.0), 0)
        $tp.Transform($m); $m.Dispose()
    }
    if ($outlinePx -gt 0) {
        $pen = New-Object System.Drawing.Pen (Hex '0d1214'), ([single]$outlinePx)
        $pen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
        $g.DrawPath($pen, $tp)
        $pen.Dispose()
    }
    $brush = New-Object System.Drawing.SolidBrush $fillColor
    $g.FillPath($brush, $tp)
    $brush.Dispose(); $tp.Dispose(); $sf.Dispose()
}

$titleFamily = New-Object System.Drawing.FontFamily 'Segoe UI'
$cjkFamily = New-Object System.Drawing.FontFamily 'Microsoft YaHei'

# ---------------------------------------------------------------- 1) mod_image.png (in-game Mods list, 256x256)
function Draw-ModImage([int]$size, [string]$outPath) {
    $s = $size / 512.0
    $bmp = New-Object System.Drawing.Bitmap $size, $size
    $bmp.SetResolution(96, 96)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAlias
    $g.Clear([System.Drawing.Color]::Transparent)

    Draw-TileBackground $g $size $s

    $stamp = [System.Drawing.Image]::FromFile($stampPath)
    $stampSize = 318.0 * $s
    $g.DrawImage($stamp, [single](($size - $stampSize) / 2.0), [single](42.0 * $s), [single]$stampSize, [single]$stampSize)
    $stamp.Dispose()

    Draw-OutlinedText $g 'CARD STAMP' $titleFamily (52.0 * $s) ($size / 2.0) (374.0 * $s) (Hex 'f6ecd2') (8.0 * $s) $s ([System.Drawing.StringAlignment]::Center)

    $g.Dispose()
    $bmp.Save($outPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    Write-Output ("wrote {0} ({1} bytes)" -f $outPath, (Get-Item $outPath).Length)
}

# ---------------------------------------------------------------- 2) Workshop cover (512x512)
# No background tile and no frames: solid black canvas (opaque, so Steam always renders it correctly) with the
# stamp + title on top and the raw card crop stitched directly underneath.
function Draw-WorkshopCover([int]$size, [string]$outPath) {
    $s = $size / 512.0
    $bmp = New-Object System.Drawing.Bitmap $size, $size
    $bmp.SetResolution(96, 96)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAlias
    $g.Clear([System.Drawing.Color]::Black)

    # --- Top: big A10 stamp + two-line title + subtitle ------------------------------------------------
    $stamp = [System.Drawing.Image]::FromFile($stampPath)
    $stampSize = 178.0 * $s
    $g.DrawImage($stamp, [single](14.0 * $s), [single](18.0 * $s), [single]$stampSize, [single]$stampSize)
    $stamp.Dispose()

    Draw-OutlinedText $g 'CARD' $titleFamily (66.0 * $s) (200.0 * $s) (22.0 * $s) (Hex 'f6ecd2') (9.0 * $s) $s
    Draw-OutlinedText $g 'STAMP' $titleFamily (66.0 * $s) (200.0 * $s) (86.0 * $s) (Hex 'f6ecd2') (9.0 * $s) $s
    # "卡牌贴标" built from code points so this .ps1 stays ASCII-only (Windows PowerShell 5.1 reads BOM-less scripts as ANSI).
    $cnSubtitle = 'A0-A10  ' + [string]::new([char[]]@(0x00B7)) + '  ' + [string]::new([char[]]@(0x5361, 0x724C, 0x8D34, 0x6807))
    Draw-OutlinedText $g $cnSubtitle $cjkFamily (27.0 * $s) (202.0 * $s) (164.0 * $s) (Hex 'e8c04a') (6.0 * $s) $s

    # --- Bottom: the card crop (上勾拳 with A2 stamp), stitched directly (trim the faint dimmed text at its left) ---
    if (Test-Path $cardCropPath) {
        $crop = [System.Drawing.Image]::FromFile($cardCropPath)
        # Trim the faint leftovers of the dimmed page behind the inspect screen (tab bar at the top, list text on the left).
        $trimLeft = 58
        $trimTop = 24
        $cw = $crop.Width - $trimLeft
        $ch = $crop.Height - $trimTop
        $pw = 496.0 * $s
        $ph = $pw * ($ch / $cw)
        $px = ($size - $pw) / 2.0
        $py = 248.0 * $s
        $destRect = [System.Drawing.RectangleF]::new([single]$px, [single]$py, [single]$pw, [single]$ph)
        $srcRect = [System.Drawing.RectangleF]::new([single]$trimLeft, [single]$trimTop, [single]$cw, [single]$ch)
        $g.DrawImage($crop, $destRect, $srcRect, [System.Drawing.GraphicsUnit]::Pixel)
        $crop.Dispose()
    }

    $g.Dispose()
    $bmp.Save($outPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    Write-Output ("wrote {0} ({1} bytes)" -f $outPath, (Get-Item $outPath).Length)
}

Draw-ModImage 256 $modImagePath
Draw-WorkshopCover 512 $workshopImagePath

$titleFamily.Dispose(); $cjkFamily.Dispose()
