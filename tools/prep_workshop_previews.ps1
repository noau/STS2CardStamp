# Converts the raw fullscreen screenshots in workshop/screenshots_src into compressed Workshop preview JPGs
# (1920x1200, JPEG q90, each well under Steam's 1 MB limit) inside workshop/upload/previews/.
# previews/card_crop.png is NOT a preview - it is used by tools/gen_branding.ps1 to compose the cover image.
# Run: powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\prep_workshop_previews.ps1
Add-Type -AssemblyName System.Drawing

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$srcDir = Join-Path $root 'workshop\screenshots_src'
$outDir = Join-Path $root 'workshop\upload\previews'
New-Item -ItemType Directory -Force -Path $outDir | Out-Null

$jpeg = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object { $_.MimeType -eq 'image/jpeg' }
$encParams = New-Object System.Drawing.Imaging.EncoderParameters 1
$encParams.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter ([System.Drawing.Imaging.Encoder]::Quality), ([long]90)

# Output names are numbered in the display order we want on the Workshop page
# (Steam sorts the previews by filename): inspect -> reward -> card library -> compendium page.
$files = @(
    @{ Src = '03_inspect_card.png'; Out = '01_inspect_card.jpg' },
    @{ Src = '04_card_reward.png';  Out = '02_card_reward.jpg' },
    @{ Src = '02_card_library.png'; Out = '03_card_library.jpg' },
    @{ Src = '01_compendium.png';   Out = '04_compendium_page.jpg' }
)

foreach ($f in $files) {
    $srcPath = Join-Path $srcDir $f.Src
    if (-not (Test-Path $srcPath)) { Write-Output ("skip (missing): " + $f.Src); continue }
    $img = [System.Drawing.Image]::FromFile($srcPath)
    $scale = 1920.0 / $img.Width
    $w = 1920; $h = [int][Math]::Round($img.Height * $scale)
    $bmp = New-Object System.Drawing.Bitmap $w, $h
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
    $g.DrawImage($img, 0, 0, $w, $h)
    $g.Dispose(); $img.Dispose()
    $outPath = Join-Path $outDir $f.Out
    $bmp.Save($outPath, $jpeg, $encParams)
    $bmp.Dispose()
    Write-Output ("{0,-28} {1}x{2}  {3} bytes" -f $f.Out, $w, $h, (Get-Item $outPath).Length)
}
$encParams.Dispose()
