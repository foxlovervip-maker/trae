param(
  [Parameter(Mandatory=$true)][int]$X,
  [Parameter(Mandatory=$true)][int]$Y,
  [Parameter(Mandatory=$true)][string]$Value,
  [int]$MenuDx = 90,
  [int]$MenuDy = 10,
  [int]$MenuWait = 650,
  [int]$DlgWait = 850,
  [string]$Shot = ""
)

# Modify an online DB watch value in TIA Portal running inside a VMware guest.
# Notes:
#   1. Without VMware Tools, consecutive mouse injections in one process get swallowed,
#      so each injection must run in its own powershell process.
#   2. Never left-click or double-click the watch value cell first (a slow double click
#      drops TIA into inline edit and the context menu disappears). Right-click directly.
#   3. The guest IME must be in English mode, otherwise letters become IME candidates.
# Keep this file ASCII-only: PowerShell 5 misreads UTF-8 without BOM comments.

$dir = $PSScriptRoot

function Invoke-Step([string]$scriptName, [string[]]$extra) {
  & powershell -NoProfile -ExecutionPolicy Bypass -File "$dir\$scriptName" @extra | Out-Null
}

$keyList = ($Value.ToCharArray() -join ',')
Write-Output ("KEYLIST=[{0}] LEN={1}" -f $keyList, $keyList.Length)

Invoke-Step "mouse.ps1" @("-X", "$X", "-Y", "$Y", "-Mode", "right")
Start-Sleep -Milliseconds $MenuWait

Invoke-Step "mouse.ps1" @("-X", "$($X + $MenuDx)", "-Y", "$($Y + $MenuDy)", "-Mode", "click")
Start-Sleep -Milliseconds $DlgWait

Invoke-Step "keys.ps1" @("-Keys", "$keyList")
Start-Sleep -Milliseconds 350
Invoke-Step "keys.ps1" @("-Keys", "enter")
Start-Sleep -Milliseconds 350

Write-Output ("DONE value={0} cell={1},{2} menu={3},{4}" -f $Value, $X, $Y, ($X + $MenuDx), ($Y + $MenuDy))

if ($Shot -ne "") {
  Add-Type -AssemblyName System.Drawing
  Add-Type -AssemblyName System.Windows.Forms
  $vs = [System.Windows.Forms.SystemInformation]::VirtualScreen
  $bmp = New-Object System.Drawing.Bitmap($vs.Width, $vs.Height)
  $g = [System.Drawing.Graphics]::FromImage($bmp)
  $g.CopyFromScreen($vs.X, $vs.Y, 0, 0, $bmp.Size)
  $g.Dispose()
  $bmp.Save($Shot, [System.Drawing.Imaging.ImageFormat]::Png)
  $bmp.Dispose()
  Write-Output "SHOT=$Shot"
}
