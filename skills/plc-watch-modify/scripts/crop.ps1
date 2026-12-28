param(
  [string]$Src = "$env:TEMP\tia_cu\full.png",
  [int]$X = 26,
  [int]$Y = 45,
  [int]$W = 1420,
  [int]$H = 952,
  [double]$Scale = 1.0,
  [string]$Out = "$env:TEMP\tia_cu\clip.png"
)

Add-Type -AssemblyName System.Drawing

$srcImg = [System.Drawing.Image]::FromFile($Src)
$rect = New-Object System.Drawing.Rectangle($X, $Y, $W, $H)
$crop = New-Object System.Drawing.Bitmap($W, $H)
$gc = [System.Drawing.Graphics]::FromImage($crop)
$gc.DrawImage($srcImg, (New-Object System.Drawing.Rectangle(0, 0, $W, $H)), $rect, [System.Drawing.GraphicsUnit]::Pixel)
$gc.Dispose()
$srcImg.Dispose()

if ($Scale -ne 1.0) {
  $nw = [int]($W * $Scale)
  $nh = [int]($H * $Scale)
  $big = New-Object System.Drawing.Bitmap($nw, $nh)
  $gb = [System.Drawing.Graphics]::FromImage($big)
  $gb.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
  $gb.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
  $gb.DrawImage($crop, 0, 0, $nw, $nh)
  $gb.Dispose()
  $crop.Dispose()
  $crop = $big
}

$crop.Save($Out, [System.Drawing.Imaging.ImageFormat]::Png)
Write-Output "SRC_RECT=$X,$Y,${W}x${H}"
Write-Output "OUT_SIZE=$($crop.Width)x$($crop.Height)"
Write-Output "SCALE=$Scale"
Write-Output "FILE=$Out"
$crop.Dispose()
