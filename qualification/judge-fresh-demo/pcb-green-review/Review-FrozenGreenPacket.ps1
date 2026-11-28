param(
    [string]$Repository = 'C:\Users\Nekovih\dev\DungeonMarketplace'
)
$ErrorActionPreference = 'Stop'
$packet = Join-Path $Repository 'qualification\desktop\functional-wave-20261125-01\functional06-pcb-green-native-attempt02'
$constraint = Join-Path $Repository 'qualification\desktop\functional-wave-20261125-01\pcb-green-and-red-constraint.md'
$destination = Join-Path $Repository 'qualification\judge-fresh-demo\pcb-green-review'

function Read-Json([string]$name) {
    Get-Content -LiteralPath (Join-Path $packet $name) -Raw | ConvertFrom-Json
}
function Get-Bytes([string]$hex) {
    [byte[]]@(for ($offset = 0; $offset -lt $hex.Length; $offset += 2) {
        [Convert]::ToByte($hex.Substring($offset, 2), 16)
    })
}
function Get-Crc16([byte[]]$bytes) {
    $crc = 65535
    foreach ($value in $bytes) {
        $crc = $crc -bxor ([int]$value -shl 8)
        for ($bit = 0; $bit -lt 8; $bit++) {
            if (($crc -band 32768) -ne 0) { $crc = (($crc -shl 1) -bxor 4129) -band 65535 }
            else { $crc = ($crc -shl 1) -band 65535 }
        }
    }
    $crc
}
function Decode-B($traffic) {
    $bytes = Get-Bytes $traffic.Hex
    $storedCrc = ([int]$bytes[-2] -shl 8) -bor [int]$bytes[-1]
    $calculatedCrc = Get-Crc16 ([byte[]]$bytes[2..($bytes.Length - 3)])
    $decoded = [ordered]@{
        Utc = $traffic.Utc; Direction = $traffic.Direction; Purpose = $traffic.Purpose
        ByteCount = $bytes.Length; Sequence = [int]$bytes[3]; Opcode = ('0x{0:X2}' -f $bytes[4])
        HeaderValid = ($bytes[0] -eq 165 -and $bytes[1] -eq 90)
        LengthValid = ($bytes.Length -eq ([int]$bytes[2] + 5))
        CrcValid = ($storedCrc -eq $calculatedCrc)
    }
    if ($bytes[4] -eq 1 -and $traffic.Direction -eq 'TX') {
        $decoded.Address = [int]$bytes[5]
        $decoded.RgbaHex = (($bytes[6..9] | ForEach-Object { '{0:X2}' -f $_ }) -join '')
        $decoded.DurationMs = ([int]$bytes[10] -shl 8) -bor [int]$bytes[11]
    }
    if ($bytes[4] -eq 145 -and $traffic.Direction -eq 'RX') {
        $start = 5 + 7 # Address 1, following the documented seven-byte address 0 state.
        $decoded.Address1 = [ordered]@{
            On = ($bytes[$start] -eq 1)
            RgbaHex = (($bytes[($start + 1)..($start + 4)] | ForEach-Object { '{0:X2}' -f $_ }) -join '')
            RemainingMs = ([int]$bytes[$start + 5] -shl 8) -bor [int]$bytes[$start + 6]
        }
    }
    [pscustomobject]$decoded
}

$manifest = @(Read-Json 'native-image-manifest.json')
$imageChecks = @($manifest | ForEach-Object {
    $file = Get-Item -LiteralPath (Join-Path $packet $_.File)
    $actual = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
    $metadata = Read-Json ($_.File + '.json')
    [pscustomobject]@{
        File = $_.File; Bytes = $file.Length; Sha256 = $actual
        ManifestMatch = ($file.Length -eq $_.Bytes -and $actual -eq $_.Sha256)
        MetadataHashMatch = ($actual -eq $metadata.Sha256)
        ObservedUtc = $metadata.ObservedUtc; Window = $metadata.Window; Screenshot = $metadata.Screenshot
    }
})
$lifecycle = @(Read-Json 'serial-lifecycle.37712.json')
$traffic = @($lifecycle | ForEach-Object { $_.Traffic })
$binaryFrames = @($traffic | Where-Object BoardId -eq 'PCB-B' | ForEach-Object { Decode-B $_ })
$actuations = @($traffic | Where-Object { $_.Direction -eq 'TX' -and $_.Purpose -eq 'Actuation' })
$asciiCommand = [Text.Encoding]::ASCII.GetString((Get-Bytes ($actuations | Where-Object BoardId -eq 'PCB-A').Hex))
$timing = @('a','b' | ForEach-Object {
    $board = 'PCB-' + $_.ToUpperInvariant()
    $sent = [DateTimeOffset]($actuations | Where-Object BoardId -eq $board).Utc
    $duration = if ($_ -eq 'a') { 2500 } else { 7500 }
    $during = [DateTimeOffset]($imageChecks | Where-Object File -eq ('pcb-' + $_ + '-during.jpg')).ObservedUtc
    $after = [DateTimeOffset]($imageChecks | Where-Object File -eq ('pcb-' + $_ + '-after-expiry.jpg')).ObservedUtc
    [pscustomobject]@{
        Board = $board; ActuationTxUtc = $sent.ToUniversalTime().ToString('o'); RequestedDurationMs = $duration
        DuringCaptureAfterTxMs = ($during - $sent).TotalMilliseconds
        OffCaptureAfterTxMs = ($after - $sent).TotalMilliseconds
        Scope = 'Capture timestamp bounds only; neither a measured exact board expiry nor physical-hardware timing.'
    }
})
$sourceFiles = @(Get-ChildItem -LiteralPath $packet -File | Sort-Object Name | ForEach-Object {
    [pscustomobject]@{File=$_.Name;Bytes=$_.Length;Sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash}
})
$scenario = Read-Json 'scenario-results.json'
$smoke = Read-Json 'application-smoke.37712.json'
$finalA = Read-Json 'pcb-a-expiry-no-extra-command.json'
$finalB = Read-Json 'pcb-b-expiry-no-extra-command.json'
$summary = [ordered]@{
    ReviewedUtc = [DateTimeOffset]::UtcNow.ToString('o')
    Scope = 'Independent read-only review of saved worker native captures, protocol bytes, counters and closure; no judge runtime, provider connection, moving-source review or final demo acceptance.'
    Packet = $packet; ConstraintSha256 = (Get-FileHash -LiteralPath $constraint -Algorithm SHA256).Hash
    InputFiles = $sourceFiles; ImageChecks = $imageChecks
    Scenario = [ordered]@{Passed=$scenario.Passed;Scenario=$scenario.Scenario;Pid=$scenario.Pid;Mode=$scenario.Mode;Steps=@($scenario.Steps | Select-Object Id,Passed,Utc)}
    ProcessBinding = [ordered]@{ConsumerPid=$smoke.ConsumerPid;Target=$smoke.Target;Runtime=$smoke.Runtime;Architecture=$smoke.ProcessArchitecture;Hosts=$smoke.Hosts;Scope='Saved path/PID/runtime identity; no candidate source/publication hash manifest in this bounded packet.'}
    Traffic = [ordered]@{
        RowCount=$traffic.Count; AllRowsOffDispatcher=(@($lifecycle | Where-Object OnDispatcher -ne $false).Count -eq 0)
        Groups=@($traffic | Group-Object BoardId,Direction,Purpose | ForEach-Object {[pscustomobject]@{Key=$_.Name;Rows=$_.Count;Bytes=($_.Group | ForEach-Object {$_.Hex.Length/2} | Measure-Object -Sum).Sum}})
        ActuationRows=$actuations; AsciiActuation=$asciiCommand; BinaryFrames=$binaryFrames
        FinalCounters=$finalB.Evidence.Counters; Timing=$timing
    }
    FinanceScope = [ordered]@{
        FinalWallet=$finalB.Evidence.Wallet
        Scope='Worker admitted empty-slot inspection lane; saved zero-balance/zero-hold wallet and no extra transport. This packet is not an independent before/after durable financial-state comparison or a green customer purchase campaign.'
    }
    ExpiryScope = [ordered]@{
        AStateReadback=$finalA.Evidence.ExpiredStateReadback
        BOn=(Read-Json 'pcb-b-accepted-green-duration.json').Evidence.StateReadback
        BOff=$finalB.Evidence.ExpiredStateReadback
        Scope='Original configured 2500/7500 ms unchanged and no second actuation in lifecycle; exact expiry instant not measured.'
    }
    Cleanup = [ordered]@{Launcher=(Read-Json 'launcher-ownership.json');Application=(Read-Json 'application-cleanup.37712.json');Operations=(Read-Json 'operations-cleanup.json')}
    Limits = @('COM release emulator, not physical hardware.','No live replay by judge.','Red decision and final artifact/source binding pending.','No established initial-darkness/opacity cause.','B during frame includes an unrelated toast; LED1 remains visible.')
}
if (@($imageChecks | Where-Object { -not $_.ManifestMatch -or -not $_.MetadataHashMatch }).Count -ne 0) { throw 'Capture hash mismatch.' }
if (@($binaryFrames | Where-Object { -not $_.HeaderValid -or -not $_.LengthValid -or -not $_.CrcValid }).Count -ne 0) { throw 'Binary frame validation failed.' }
if ($actuations.Count -ne 2 -or @($actuations | Group-Object BoardId | Where-Object Count -ne 1).Count -ne 0) { throw 'Unexpected actuation count.' }
if ($asciiCommand -cne 'LIGHT[2] 0x00FF00FF true 2500;') { throw 'Unexpected A actuation.' }
$binaryActuation = $binaryFrames | Where-Object { $_.Direction -eq 'TX' -and $_.Purpose -eq 'Actuation' }
if ($binaryActuation.Address -ne 1 -or $binaryActuation.RgbaHex -cne '00FF00FF' -or $binaryActuation.DurationMs -ne 7500) { throw 'Unexpected B actuation.' }
$summary | ConvertTo-Json -Depth 18 | Set-Content -LiteralPath (Join-Path $destination 'evidence-review.json') -Encoding UTF8
[pscustomobject]@{InputFiles=$sourceFiles.Count;Images=$imageChecks.Count;BinaryFrames=$binaryFrames.Count;TrafficRows=$traffic.Count;Actuations=$actuations.Count;Output=(Join-Path $destination 'evidence-review.json')} | ConvertTo-Json -Compress
