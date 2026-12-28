param(
  [int]$X,
  [int]$Y,
  [string]$Mode = "dbl",       # click | dbl | right
  [int]$SettleMs = 150,
  [string]$TitlePart = "VMware Workstation"
)

$sig = @'
using System;
using System.Runtime.InteropServices;
using System.Text;
public class W32S {
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern uint SendInput(uint n, INPUT[] p, int cb);
  [DllImport("user32.dll")] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, IntPtr p);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  public delegate bool EnumProc(IntPtr h, IntPtr p);

  [StructLayout(LayoutKind.Sequential)]
  public struct MOUSEINPUT { public int dx; public int dy; public uint mouseData; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }

  [StructLayout(LayoutKind.Sequential)]
  public struct INPUT { public uint type; public MOUSEINPUT mi; }

  public const uint INPUT_MOUSE = 0;
  public const uint LEFTDOWN = 0x0002, LEFTUP = 0x0004, RIGHTDOWN = 0x0008, RIGHTUP = 0x0010;
  public const uint MOVE = 0x0001, ABSOLUTE = 0x8000;

  public static uint Send(uint[] flags) {
    INPUT[] arr = new INPUT[flags.Length];
    for (int i = 0; i < flags.Length; i++) {
      arr[i].type = INPUT_MOUSE;
      arr[i].mi.dx = 0; arr[i].mi.dy = 0; arr[i].mi.mouseData = 0;
      arr[i].mi.dwFlags = flags[i];
      arr[i].mi.time = 0; arr[i].mi.dwExtraInfo = IntPtr.Zero;
    }
    return SendInput((uint)arr.Length, arr, Marshal.SizeOf(typeof(INPUT)));
  }
}
'@
if (-not ("W32S" -as [type])) { Add-Type -TypeDefinition $sig }

$found = New-Object System.Collections.ArrayList
$cb = [W32S+EnumProc]{
  param($h, $p)
  if ([W32S]::IsWindowVisible($h)) {
    $sb = New-Object System.Text.StringBuilder 512
    [void][W32S]::GetWindowText($h, $sb, 512)
    $t = $sb.ToString()
    if ($t -and $t -like "*$TitlePart*") { [void]$found.Add($h) }
  }
  return $true
}
[void][W32S]::EnumWindows($cb, [IntPtr]::Zero)
if ($found.Count -eq 0) { Write-Output "NOWINDOW"; exit 1 }

[void][W32S]::SetForegroundWindow($found[0])
Start-Sleep -Milliseconds 120

[void][W32S]::SetCursorPos($X, $Y)
Start-Sleep -Milliseconds $SettleMs

switch ($Mode) {
  "click" {
    $n = [W32S]::Send(@([W32S]::LEFTDOWN))
    Start-Sleep -Milliseconds 45
    $n += [W32S]::Send(@([W32S]::LEFTUP))
  }
  "dbl" {
    $n = [W32S]::Send(@([W32S]::LEFTDOWN))
    Start-Sleep -Milliseconds 40
    $n += [W32S]::Send(@([W32S]::LEFTUP))
    Start-Sleep -Milliseconds 60
    $n += [W32S]::Send(@([W32S]::LEFTDOWN))
    Start-Sleep -Milliseconds 40
    $n += [W32S]::Send(@([W32S]::LEFTUP))
  }
  "right" {
    $n = [W32S]::Send(@([W32S]::RIGHTDOWN))
    Start-Sleep -Milliseconds 45
    $n += [W32S]::Send(@([W32S]::RIGHTUP))
  }
}

Start-Sleep -Milliseconds 400
Write-Output "MODE=$Mode AT=$X,$Y INJECTED=$n"
