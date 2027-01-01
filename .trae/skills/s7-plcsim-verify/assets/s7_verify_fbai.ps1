param(
    [string]$Target = '192.168.2.151',
    [int]$Db = 2991,
    [int]$RunMask = 8
)
# RunMask = 镜像使能位在 byte0 中的位掩码（必须按目标 DB 的真实布局填，见 SKILL.md 第 3 步）
$ErrorActionPreference = 'Continue'
$log = New-Object System.Collections.ArrayList
function Log([string]$m) { [void]$log.Add($m); Write-Host $m }
function Hex([byte[]]$b) { if ($null -eq $b) { return 'null' }; return (($b | ForEach-Object { '{0:X2}' -f $_ }) -join ' ') }

function ReadPdu($st) {
    $h = New-Object byte[] 4
    $g = 0
    while ($g -lt 4) { $x = $st.Read($h, $g, 4 - $g); if ($x -le 0) { throw 'connection closed' }; $g += $x }
    $len = [int]$h[2] * 256 + [int]$h[3]
    $b = New-Object byte[] ([Math]::Max($len - 4, 0))
    $g = 0
    while ($g -lt $b.Length) { $x = $st.Read($b, $g, $b.Length - $g); if ($x -le 0) { break }; $g += $x }
    return ($h + $b)
}
function Join2([byte[]]$a, [byte[]]$b) {
    $o = New-Object byte[] ($a.Length + $b.Length)
    [Array]::Copy($a, 0, $o, 0, $a.Length)
    [Array]::Copy($b, 0, $o, $a.Length, $b.Length)
    return $o
}
function S7Send($st, [byte[]]$p, [byte[]]$d) {
    $dl = 0; if ($null -ne $d) { $dl = $d.Length }
    $tot = 4 + 3 + 10 + $p.Length + $dl
    $h = [byte[]](0x03, 0x00, [byte]([Math]::Floor($tot / 256)), [byte]($tot -band 0xFF), 0x02, 0xF0, 0x80,
        0x32, 0x01, 0x00, 0x00, 0x00, 0x01,
        [byte]([Math]::Floor($p.Length / 256)), [byte]($p.Length -band 0xFF),
        [byte]([Math]::Floor($dl / 256)), [byte]($dl -band 0xFF))
    $pdu = Join2 $h $p
    if ($dl -gt 0) { $pdu = Join2 $pdu $d }
    $st.Write($pdu, 0, $pdu.Length); $st.Flush()
    return (ReadPdu $st)
}
function ParseRead([byte[]]$r) {
    # S7-1200 keeps the item return code in the data section: scan for FF 04 <lenHi> <lenLo>
    $o = [pscustomobject]@{ S7Err = 'n/a'; ItemRc = $null; Data = $null; ParamLen = $null; DataLen = $null; Raw = $r }
    for ($i = 19; $i -lt ($r.Length - 4); $i++) {
        if ($r[$i] -eq 0xFF -and $r[$i + 1] -eq 0x04) {
            $bits = [int]$r[$i + 2] * 256 + [int]$r[$i + 3]
            $cnt = [int][Math]::Floor($bits / 8)
            $start = $i + 4
            if ($cnt -gt 0 -and ($start + $cnt) -le $r.Length) {
                $o.ItemRc = '0xFF'
                $o.Data = $r[$start..($start + $cnt - 1)]
                $o.DataLen = $cnt
                return $o
            }
        }
    }
    return $o
}
function OpenS7([string]$ip) {
    $tcp = New-Object System.Net.Sockets.TcpClient
    $tcp.Connect($ip, 102)
    $st = $tcp.GetStream(); $st.ReadTimeout = 6000
    $cr = [byte[]](0x03, 0x00, 0x00, 0x16, 0x11, 0xE0, 0x00, 0x00, 0x00, 0x01, 0x00,
        0xC1, 0x02, 0x01, 0x00, 0xC2, 0x02, 0x03, 0x01, 0xC0, 0x01, 0x0A)
    $st.Write($cr, 0, $cr.Length); $st.Flush()
    $null = ReadPdu $st
    $su = [byte[]](0x03, 0x00, 0x00, 0x19, 0x02, 0xF0, 0x80, 0x32, 0x01, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x08, 0x00, 0x00, 0xF0, 0x00, 0x00, 0x01, 0x00, 0x01, 0x03, 0xC0)
    $st.Write($su, 0, $su.Length); $st.Flush()
    $r = ReadPdu $st
    if ($r[17] -ne 0) { throw ('setup failed err=0x{0:X2}{1:X2}' -f $r[17], $r[18]) }
    return @{ Tcp = $tcp; St = $st }
}
function ReadArea($ctx, [int]$area, [int]$db, [int]$offByte, [int]$cnt) {
    $ab = $offByte * 8
    $p = [byte[]](0x04, 0x01, 0x12, 0x0A, 0x10, 0x02,
        [byte]([Math]::Floor($cnt / 256)), [byte]($cnt -band 0xFF),
        [byte]([Math]::Floor($db / 256)), [byte]($db -band 0xFF),
        [byte]$area,
        [byte]([Math]::Floor($ab / 65536)), [byte](([Math]::Floor($ab / 256)) -band 0xFF), [byte]($ab -band 0xFF))
    return (ParseRead (S7Send $ctx.St $p 0))
}
function WriteDbBytes($ctx, [int]$db, [int]$off, [byte[]]$bytes) {
    $cnt = $bytes.Length; $bits = $cnt * 8; $ab = $off * 8
    $p = [byte[]](0x05, 0x01, 0x12, 0x0A, 0x10, 0x02,
        [byte]([Math]::Floor($cnt / 256)), [byte]($cnt -band 0xFF),
        [byte]([Math]::Floor($db / 256)), [byte]($db -band 0xFF),
        0x84,
        [byte]([Math]::Floor($ab / 65536)), [byte](([Math]::Floor($ab / 256)) -band 0xFF), [byte]($ab -band 0xFF))
    $d = [byte[]](0x00, 0x04, [byte]([Math]::Floor($bits / 256)), [byte]($bits -band 0xFF)) + $bytes
    if (($d.Length % 2) -ne 0) { $d = $d + [byte[]](0x00) }
    $r = S7Send $ctx.St $p $d
    $rc = 'n/a'
    for ($i = 15; $i -lt ($r.Length - 2); $i++) {
        if ($r[$i] -eq 0x05 -and $r[$i + 1] -eq 0x01) { $rc = ('0x{0:X2}' -f $r[$i + 2]); break }
    }
    return [pscustomobject]@{ Rc = $rc; S7Err = ('0x{0:X2}{1:X2}' -f $r[17], $r[18]) }
}
function State($ctx) {
    $r = ReadArea $ctx 0x84 $Db 0 4
    if ($null -eq $r.Data) {
        return [pscustomobject]@{ ok = $false; itemRc = $r.ItemRc; s7 = $r.S7Err; raw = (Hex $r.Raw) }
    }
    $b = $r.Data
    return [pscustomobject]@{
        ok = $true
        btn1 = [bool]($b[0] -band 0x01)
        btn2 = [bool]($b[0] -band 0x02)
        output = [bool]($b[0] -band 0x04)
        state = [int]$b[2] * 256 + [int]$b[3]
    }
}
function Fmt($s) {
    if (-not $s.ok) { return ('READ_FAILED itemRc={0} s7={1} raw={2}' -f $s.itemRc, $s.s7, $s.raw) }
    return ('btn1={0} btn2={1} output={2} statState={3}' -f $s.btn1, $s.btn2, $s.output, $s.state)
}
function Put($ctx, [byte]$b0) { $null = WriteDbBytes $ctx $Db 0 ([byte[]](($b0 -bor [byte]$RunMask), 0x00, 0x00, 0x00)) }

Log ("S7 verify FB_AI_Test DB{0} target={1} at {2}" -f $Db, $Target, (Get-Date -Format 'HH:mm:ss'))
$ctx = $null
try {
    $ctx = OpenS7 $Target
    Log 'connect: COTP + S7 setup OK'

    Log '[VER4] script revision 4'
    Log ('[VER4] RunMask=0x{0:X2} Db={1} Target={2}' -f $RunMask, $Db, $Target)

    $raw0 = ReadArea $ctx 0x84 $Db 0 4
    Log ('[VER4] db before: ' + (Hex $raw0.Data))
    # 使能位与按钮位同处 byte0，必须一并写，否则会被 Put 清零
    $wr = WriteDbBytes $ctx $Db 0 ([byte[]]([byte]$RunMask))
    Start-Sleep -Milliseconds 150
    $raw1 = ReadArea $ctx 0x84 $Db 0 4
    Log ('[VER4] write rc=' + $wr.Rc + ' s7=' + $wr.S7Err + ' db after: ' + (Hex $raw1.Data))

    foreach ($pdb in @(38, 200, 2990, 2991)) {
        $r1 = ReadArea $ctx 0x84 $pdb 0 1
        $r4 = ReadArea $ctx 0x84 $pdb 0 4
        Log ('probe DB' + $pdb + ': 1B rc=' + $r1.ItemRc + ' dl=' + $r1.DataLen + ' | 4B rc=' + $r4.ItemRc + ' dl=' + $r4.DataLen)
    }

    # 测试隔离：循环把 statState 拉回 0（FB 无复位引脚，用长按/短按组合自愈）
    for ($k = 1; $k -le 4; $k++) {
        $s0 = State $ctx
        if ($s0.ok -and $s0.state -eq 0 -and (-not $s0.output)) { Log ('[VER4] reset ok at try ' + $k); break }
        Put $ctx 0x01
        Start-Sleep -Milliseconds 3600
        Put $ctx 0x00
        Start-Sleep -Milliseconds 400
        $s1 = State $ctx
        Log ('[VER4] reset try ' + $k + ': before=' + $s0.state + ' after_long_press=' + $s1.state)
        if ($s1.ok -and $s1.state -eq 0) { break }
        if ($s1.state -eq 2) {
            Put $ctx 0x01
            Start-Sleep -Milliseconds 250
            Put $ctx 0x00
            Start-Sleep -Milliseconds 400
        }
    }

    $s = State $ctx
    Log ('TC01 baseline          : ' + (Fmt $s))
    Log ('TC01 pass(f=F f=F out=F state=0): ' + ($s.ok -and (-not $s.btn1) -and (-not $s.btn2) -and (-not $s.output) -and $s.state -eq 0))

    Put $ctx 0x01
    Start-Sleep -Milliseconds 250
    $s = State $ctx
    Log ('TC02 btn1 short press  : ' + (Fmt $s))
    Log ('TC02 pass(in=TRUE out=TRUE state=1): ' + ($s.ok -and $s.btn1 -and $s.output -and $s.state -eq 1))
    Put $ctx 0x00
    Start-Sleep -Milliseconds 250
    $s = State $ctx
    Log ('TC03 btn1 released     : ' + (Fmt $s))
    Log ('TC03 pass(state stays 1 out=TRUE): ' + ($s.ok -and $s.state -eq 1 -and $s.output))

    Put $ctx 0x02
    Start-Sleep -Milliseconds 200
    Put $ctx 0x00
    $flip = @()
    for ($i = 0; $i -lt 10; $i++) {
        $s = State $ctx
        if ($s.ok) { $flip += $s.output }
        Start-Sleep -Milliseconds 150
    }
    $s = State $ctx
    Log ('TC04 btn2 short press, samples: ' + (($flip | ForEach-Object { if ($_) { '1' } else { '0' } }) -join ''))
    Log ('TC04 state             : ' + (Fmt $s))
    Log ('TC04 pass(state=2 and output toggles): ' + ($s.ok -and $s.state -eq 2 -and ($flip | Select-Object -Unique).Count -ge 2))

    Put $ctx 0x02
    Start-Sleep -Milliseconds 200
    Put $ctx 0x00
    Start-Sleep -Milliseconds 200
    $s = State $ctx
    Log ('TC05 btn2 pressed again: ' + (Fmt $s))
    Log ('TC05 pass(state stays 2): ' + ($s.ok -and $s.state -eq 2))

    Put $ctx 0x01
    Start-Sleep -Milliseconds 250
    Put $ctx 0x00
    Start-Sleep -Milliseconds 250
    $s = State $ctx
    Log ('TC06 btn1 in blink mode: ' + (Fmt $s))
    Log ('TC06 pass(state=1 out=TRUE steady): ' + ($s.ok -and $s.state -eq 1 -and $s.output))

    Put $ctx 0x01
    Start-Sleep -Milliseconds 3200
    $s = State $ctx
    Log ('TC07 btn1 held 3.2s    : ' + (Fmt $s))
    Log ('TC07 pass(state=0 out=FALSE): ' + ($s.ok -and $s.state -eq 0 -and (-not $s.output)))
    Start-Sleep -Milliseconds 600
    $s = State $ctx
    Log ('TC08 still held        : ' + (Fmt $s))
    Log ('TC08 pass(state still 0): ' + ($s.ok -and $s.state -eq 0))
    Put $ctx 0x00
    Start-Sleep -Milliseconds 300
    $s = State $ctx
    Log ('TC09 released after long press: ' + (Fmt $s))
    Log ('TC09 pass(state stays 0): ' + ($s.ok -and $s.state -eq 0))

    Put $ctx 0x02
    Start-Sleep -Milliseconds 200
    Put $ctx 0x00
    $last = $null; $edges = @()
    $sw = [Diagnostics.Stopwatch]::StartNew()
    while ($sw.ElapsedMilliseconds -lt 3000) {
        $s = State $ctx
        if ($s.ok -and $null -ne $last -and $s.output -ne $last) { $edges += $sw.ElapsedMilliseconds }
        if ($s.ok) { $last = $s.output }
        Start-Sleep -Milliseconds 40
    }
    $sw.Stop()
    Log ('TC10 output edges(ms)  : ' + ($edges -join ', '))
    $s = State $ctx
    Log ('TC10 state             : ' + (Fmt $s))
    $periods = @()
    for ($i = 1; $i -lt $edges.Count; $i++) { $periods += ($edges[$i] - $edges[$i - 1]) }
    Log ('TC10 half periods(ms)  : ' + ($periods -join ', '))
    Log ('TC10 pass(~500ms half period): ' + (($periods.Count -ge 1) -and (($periods | Where-Object { $_ -ge 350 -and $_ -le 700 }).Count -ge 1)))

    Put $ctx 0x00
    Log 'cleanup: btn1/btn2 = 0'
}
catch {
    Log ('FATAL: ' + $_.Exception.Message)
}
finally {
    if ($null -ne $ctx) { try { $ctx.Tcp.Close() } catch { } }
}
$log | Out-File -FilePath (Join-Path $PSScriptRoot 's7_verify_result.txt') -Encoding UTF8
