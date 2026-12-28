param(
  [string]$Keys = "esc",                     # 逗号分隔序列，元素如 up / down / enter / esc / ctrl+shift+2
  [int]$HoldMs = 60,
  [string]$TitlePart = "VMware Workstation"
)

$sig = @'
using System;
using System.Runtime.InteropServices;
using System.Text;
public class W32K {
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, IntPtr extra);
  [DllImport("user32.dll")] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, IntPtr p);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  public delegate bool EnumProc(IntPtr h, IntPtr p);
}
'@
if (-not ("W32K" -as [type])) { Add-Type -TypeDefinition $sig }

$found = New-Object System.Collections.ArrayList
$cb = [W32K+EnumProc]{
  param($h, $p)
  if ([W32K]::IsWindowVisible($h)) {
    $sb = New-Object System.Text.StringBuilder 512
    [void][W32K]::GetWindowText($h, $sb, 512)
    $t = $sb.ToString()
    if ($t -and $t -like "*$TitlePart*") { [void]$found.Add($h) }
  }
  return $true
}
[void][W32K]::EnumWindows($cb, [IntPtr]::Zero)
if ($found.Count -eq 0) { Write-Output "NOWINDOW"; exit 1 }
[void][W32K]::SetForegroundWindow($found[0])
Start-Sleep -Milliseconds 150

$map = @{
  'esc'=0x1B; 'enter'=0x0D; 'tab'=0x09; 'space'=0x20; 'back'=0x08; 'del'=0x2E;
  'up'=0x26; 'down'=0x28; 'left'=0x25; 'right'=0x27;
  'home'=0x24; 'end'=0x23; 'pgup'=0x21; 'pgdn'=0x22;
  'ctrl'=0x11; 'shift'=0x10; 'alt'=0x12; 'win'=0x5B
}
for ($i = 1; $i -le 12; $i++) { $map["f$i"] = 0x6F + $i }
foreach ($c in [char[]]'abcdefghijklmnopqrstuvwxyz') { $map["$c"] = [byte][char]([string]$c).ToUpper() }
for ($d = 0; $d -le 9; $d++) { $map["$d"] = 0x30 + $d }

$KEYUP = 0x0002

foreach ($combo in ($Keys -split ',')) {
  $parts = $combo.Trim().ToLower() -split '\+'
  $vks = @()
  foreach ($p in $parts) {
    if (-not $map.ContainsKey($p)) { Write-Output "UNKNOWN_KEY=$p"; exit 1 }
    $vks += [byte]$map[$p]
  }
  foreach ($vk in $vks) { [W32K]::keybd_event($vk, 0, 0, [IntPtr]::Zero); Start-Sleep -Milliseconds $HoldMs }
  for ($j = $vks.Count - 1; $j -ge 0; $j--) { [W32K]::keybd_event($vks[$j], 0, $KEYUP, [IntPtr]::Zero); Start-Sleep -Milliseconds 30 }
  Start-Sleep -Milliseconds 120
}
Start-Sleep -Milliseconds 200
Write-Output "SENT=$Keys"
