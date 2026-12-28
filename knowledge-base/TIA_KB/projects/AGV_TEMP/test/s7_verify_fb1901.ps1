$ErrorActionPreference = 'Continue'
$Target = '192.168.2.150'
$Db = 1902
$results = New-Object System.Collections.ArrayList
function Log([string]$m) { [void]$results.Add($m); Write-Host $m }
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
    $o = [pscustomobject]@{ S7Err = 'n/a'; ItemRc = $null; Data = $null; DataLen = $null }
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
function ReadDb($ctx) {
    $p = [byte[]](0x04, 0x01, 0x12, 0x0A, 0x10, 0x02, 0x00, 0x01, [byte]([Math]::Floor($Db / 256)), [byte]($Db -band 0xFF), 0x84, 0x00, 0x00, 0x00)
    return (ParseRead (S7Send $ctx.St $p 0))
}
function WriteDb($ctx, [byte]$val) {
    $p = [byte[]](0x05, 0x01, 0x12, 0x0A, 0x10, 0x02, 0x00, 0x01, [byte]([Math]::Floor($Db / 256)), [byte]($Db -band 0xFF), 0x84, 0x00, 0x00, 0x00)
    $d = [byte[]](0x00, 0x04, 0x00, 0x08, $val, 0x00)
    $r = S7Send $ctx.St $p $d
    $rc = 'n/a'
    for ($i = 15; $i -lt ($r.Length - 2); $i++) { if ($r[$i] -eq 0x05 -and $r[$i + 1] -eq 0x01) { $rc = ('0x{0:X2}' -f $r[$i + 2]); break } }
    return $rc
}
function Snapshot($ctx) {
    $r = ReadDb $ctx
    if ($null -eq $r.Data) { return [pscustomobject]@{ ok = $false; raw = $r } }
    $b = $r.Data[0]
    return [pscustomobject]@{
        ok = $true
        iEnable = [bool]($b -band 0x01)
        iReset = [bool]($b -band 0x02)
        iForce = [bool]($b -band 0x04)
        qRun = [bool]($b -band 0x08)
        qLamp = [bool]($b -band 0x10)
    }
}
function Fmt($s) {
    if (-not $s.ok) { return 'READ_FAILED' }
    return ('iEnable={0} iReset={1} iForce={2} qRun={3} qLamp={4}' -f [int]$s.iEnable, [int]$s.iReset, [int]$s.iForce, [int]$s.qRun, [int]$s.qLamp)
}
$script:pass = 0
$script:total = 0
function Case([string]$id, [string]$desc, [byte]$writeVal, [bool]$eRun, [bool]$eLamp, [string]$pre = '') {
    if ($pre -ne '') { [void](WriteDb $ctx ([byte]$pre)); Start-Sleep -Milliseconds 250 }
    $rc = WriteDb $ctx $writeVal
    Start-Sleep -Milliseconds 250
    $s = Snapshot $ctx
    $script:total++
    $ok = $s.ok -and ($s.qRun -eq $eRun) -and ($s.qLamp -eq $eLamp)
    if ($ok) { $script:pass++ }
    Log ("{0} {1} | write=0x{2:X2} rc={3} => {4} | expect qRun={5} qLamp={6} | {7}" -f $id, $desc, $writeVal, $rc, (Fmt $s), [int]$eRun, [int]$eLamp, $(if ($ok) { 'PASS' } else { 'FAIL' }))
}

Log ("[VER1] S7 verify FB1901 09_10_AI_TEST  DB{0} target={1} at {2}" -f $Db, $Target, (Get-Date -Format 'HH:mm:ss'))
Log 'DB1902 layout: bit0=iEnable bit1=iReset bit2=iForce bit3=qRun bit4=qLamp'
$ctx = $null
try {
    $ctx = OpenS7 $Target
    Log 'connect: COTP + S7 setup OK'

    # self-seed: clear inputs, then reset to guarantee known baseline
    [void](WriteDb $ctx 0x02)
    Start-Sleep -Milliseconds 250
    [void](WriteDb $ctx 0x00)
    Start-Sleep -Milliseconds 250
    $b0 = Snapshot $ctx
    Log ('baseline after reset: ' + (Fmt $b0))

    Case 'TC01' 'all inputs 0'                0x00 $false $false
    Case 'TC02' 'iEnable=1'                   0x01 $true  $true
    Case 'TC03' 'iEnable released (hold)'     0x00 $true  $true
    Case 'TC04' 'iReset=1'                    0x02 $false $false
    Case 'TC05' 'iReset released'             0x00 $false $false
    Case 'TC06' 'iForce=1'                    0x04 $true  $false
    Case 'TC07' 'iForce released (hold)'      0x00 $true  $false
    Case 'TC08' 'iReset=1 with iForce=1'      0x06 $false $false
    Case 'TC09' 'iEnable=1 with iReset=1'     0x03 $false $false
    Case 'TC10' 'after reset, iEnable=1'      0x01 $true  $true
    Case 'TC11' 'iEnable released (hold)'     0x00 $true  $true
    Case 'TC12' 'iForce=1 while normal hold'  0x04 $true  $false
    Case 'TC13' 'iForce released (hold)'      0x00 $true  $false
    Case 'TC14' 'iReset=1'                    0x02 $false $false
    Case 'TC15' 'iReset released'             0x00 $false $false

    # cleanup: reset then release so FB ends stopped
    [void](WriteDb $ctx 0x02)
    Start-Sleep -Milliseconds 250
    [void](WriteDb $ctx 0x00)
    Start-Sleep -Milliseconds 250
    $bf = Snapshot $ctx
    Log ('final state (expect all 0): ' + (Fmt $bf))
    Log ("SUMMARY pass={0}/{1}" -f $script:pass, $script:total)
}
catch { Log ('EXCEPTION: ' + $_.Exception.Message) }
Log 'verify done'
$outFile = 'C:\TIA19_MCP\tmp\fb1901_result.txt'
[IO.File]::WriteAllLines($outFile, $results, (New-Object Text.UTF8Encoding($false)))
