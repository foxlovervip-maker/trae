param(
  [string]$OutFile = "$env:TEMP\tia_cu\full.png",
  [string]$TitlePart = "VMware Workstation"
)

Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Windows.Forms

$sig = @'
using System;
using System.Runtime.InteropServices;
using System.Text;
public class W32F {
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int n);
  [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr h, ref POINT p);
  [DllImport("user32.dll")] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, IntPtr p);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  public delegate bool EnumProc(IntPtr h, IntPtr p);
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
  [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
}
'@
if (-not ("W32F" -as [type])) { Add-Type -TypeDefinition $sig }

$found = New-Object System.Collections.ArrayList
$cb = [W32F+EnumProc]{
  param($h, $p)
  if ([W32F]::IsWindowVisible($h)) {
    $sb = New-Object System.Text.StringBuilder 512
    [void][W32F]::GetWindowText($h, $sb, 512)
    $t = $sb.ToString()
    if ($t -and $t -like "*$TitlePart*") { [void]$found.Add(@{H=$h;T=$t}) }
  }
  return $true
}
[void][W32F]::EnumWindows($cb, [IntPtr]::Zero)

if ($found.Count -eq 0) { Write-Output "NOWINDOW"; exit 1 }
$target = $found[0].H

if ([W32F]::IsIconic($target)) { [void][W32F]::ShowWindow($target, 9) }
[void][W32F]::SetForegroundWindow($target)
Start-Sleep -Milliseconds 400

$wr = New-Object W32F+RECT
[void][W32F]::GetWindowRect($target, [ref]$wr)

$cr = New-Object W32F+RECT
[void][W32F]::GetClientRect($target, [ref]$cr)
$p0 = New-Object W32F+POINT
$p0.X = 0; $p0.Y = 0
[void][W32F]::ClientToScreen($target, [ref]$p0)

$screen = [System.Windows.Forms.SystemInformation]::VirtualScreen
$bmp = New-Object System.Drawing.Bitmap($screen.Width, $screen.Height)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.CopyFromScreen($screen.X, $screen.Y, 0, 0, $bmp.Size)
$g.Dispose()

$dir = Split-Path -Parent $OutFile
if (-not (Test-Path $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
$bmp.Save($OutFile, [System.Drawing.Imaging.ImageFormat]::Png)

Write-Output "TITLE=$($found[0].T)"
Write-Output "WINDOW_RECT=$($wr.Left),$($wr.Top),$($wr.Right),$($wr.Bottom)"
Write-Output "CLIENT_SIZE=$($cr.Right)x$($cr.Bottom)"
Write-Output "CLIENT_ORIGIN=$($p0.X),$($p0.Y)"
Write-Output "SCREEN=$($screen.X),$($screen.Y),$($screen.Width)x$($screen.Height)"
Write-Output "FILE=$OutFile"

$bmp.Dispose()
