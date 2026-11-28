param([string]$Repository = 'C:\Users\Nekovih\dev\DungeonMarketplace')
$ErrorActionPreference = 'Stop'
$base = Join-Path $Repository 'qualification\desktop\functional-wave-20261125-01'
$out = Join-Path $Repository 'qualification\judge-fresh-demo\status5000-review'
$names = @('functional06-status5000-native-attempt02','functional06-status5000-observers-absent01','functional06-receive-no-reply01','functional06-receive-io-error01')
function Read-Json([string]$directory,[string]$name) { Get-Content -LiteralPath (Join-Path $directory $name) -Raw | ConvertFrom-Json }
function Bytes([string]$hex) { [byte[]]@(for($i=0;$i -lt $hex.Length;$i+=2){[Convert]::ToByte($hex.Substring($i,2),16)}) }
function Crc16([byte[]]$values) {
    $crc=65535
    foreach($value in $values){
        $crc=$crc -bxor ([int]$value -shl 8)
        for($i=0;$i -lt 8;$i++){
            if(($crc -band 32768) -ne 0){$crc=(($crc -shl 1) -bxor 4129) -band 65535}
            else{$crc=($crc -shl 1) -band 65535}
        }
    }
    $crc
}
function Decode($row) {
    $bytes=Bytes $row.Hex
    $value=[ordered]@{Utc=$row.Utc;MonotonicTimestamp=$row.MonotonicTimestamp;BoardId=$row.BoardId;Direction=$row.Direction;Purpose=$row.Purpose;AttemptId=$row.AttemptId;SignalId=$row.SignalId;ByteCount=$bytes.Length}
    if($row.BoardId -eq 'PCB-A'){$value.Ascii=[Text.Encoding]::ASCII.GetString($bytes)}
    else {
        $value.Sequence=[int]$bytes[3]; $value.Opcode=('0x{0:X2}' -f $bytes[4])
        $value.HeaderValid=($bytes[0] -eq 165 -and $bytes[1] -eq 90)
        $value.LengthValid=($bytes.Length -eq ([int]$bytes[2]+5))
        $value.CrcValid=((Crc16 ([byte[]]$bytes[2..($bytes.Length-3)])) -eq (([int]$bytes[-2] -shl 8) -bor [int]$bytes[-1]))
        if($bytes[4] -eq 1 -and $row.Direction -eq 'TX'){
            $value.Address=[int]$bytes[5]; $value.RgbaHex=(($bytes[6..9]|ForEach-Object{'{0:X2}' -f $_}) -join '')
            $value.DurationMs=([int]$bytes[10] -shl 8) -bor [int]$bytes[11]
        }
        if($bytes[4] -eq 145 -and $row.Direction -eq 'RX'){
            $start=5+2*7
            $value.Address2=[ordered]@{On=($bytes[$start] -eq 1);RgbaHex=(($bytes[($start+1)..($start+4)]|ForEach-Object{'{0:X2}' -f $_}) -join '');RemainingMs=([int]$bytes[$start+5] -shl 8) -bor [int]$bytes[$start+6]}
        }
    }
    [pscustomobject]$value
}
function Sum-Bytes($rows){[int](($rows|ForEach-Object{$_.Hex.Length/2}|Measure-Object -Sum).Sum)}
$reviews=@(foreach($name in $names){
    $dir=Join-Path $base $name
    $files=@(Get-ChildItem -LiteralPath $dir -File | Sort-Object Name | ForEach-Object{[pscustomobject]@{File=$_.Name;Bytes=$_.Length;Sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash}})
    $captures=@(Get-ChildItem -LiteralPath $dir -File -Filter '*.jpg'|ForEach-Object{
        $meta=Read-Json $dir ($_.Name+'.json'); $hash=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash
        [pscustomobject]@{File=$_.Name;Sha256=$hash;MetadataHashMatch=($hash -eq $meta.Sha256);ObservedUtc=$meta.ObservedUtc;Window=$meta.Window;Screenshot=$meta.Screenshot}
    })
    $lifecycle=@(Read-Json $dir 'serial-lifecycle.json'); $traffic=@($lifecycle|ForEach-Object{$_.Traffic}); $decoded=@($traffic|ForEach-Object{Decode $_})
    $isStatus=$name -like '*status5000*'
    $before=if($isStatus){Read-Json $dir 'before-auto-error.json'}else{Read-Json $dir 'before-receive-fault.json'}
    $after=if($isStatus){Read-Json $dir 'after-auto-error.json'}else{Read-Json $dir 'after-receive-reconciliation.json'}
    $finalCounters=if($name -eq $names[0]){(Read-Json $dir 'status-expiry-off-no-finance.json').Evidence.Counters}else{$after.Counters}
    $counterChecks=@(foreach($counter in $finalCounters){
        $boardRows=@($traffic|Where-Object BoardId -eq $counter.BoardId)
        $tx=@($boardRows|Where-Object Direction -eq 'TX'); $act=@($tx|Where-Object Purpose -eq 'Actuation'); $status=@($tx|Where-Object Purpose -eq 'StatusSignal')
        $probes=@($tx|Where-Object Purpose -in @('Probe','StateProbe')); $rx=@($boardRows|Where-Object Direction -eq 'RX')
        $matches=($act.Count -eq $counter.ActuationCommands -and (Sum-Bytes $act) -eq $counter.ActuationTxBytes -and $status.Count -eq $counter.StatusCommands -and (Sum-Bytes $status) -eq $counter.StatusTxBytes -and $probes.Count -eq $counter.ReadOnlyProbes -and (Sum-Bytes $probes) -eq $counter.ProbeTxBytes -and (Sum-Bytes $rx) -eq $counter.RxBytes -and $act.Count+$status.Count -eq $counter.TotalLedCommands)
        [pscustomobject]@{BoardId=$counter.BoardId;ActuationTx=$act.Count;StatusTx=$status.Count;ProbeTx=$probes.Count;ActuationTxBytes=(Sum-Bytes $act);StatusTxBytes=(Sum-Bytes $status);ProbeTxBytes=(Sum-Bytes $probes);RxBytes=(Sum-Bytes $rx);Reported=$counter;Match=$matches}
    })
    $smoke=Read-Json $dir 'application-smoke.json'; $scenario=Read-Json $dir 'scenario-results.json'
    $extra=[ordered]@{}
    if($name -eq $names[0]){
        $pacing=(Read-Json $dir 'actual-three-unit-five-second-pacing.json').Evidence
        $acks=@($traffic|Where-Object{$_.Purpose -eq 'Actuation' -and $_.Direction -eq 'RX'})
        $sends=@($traffic|Where-Object{$_.Purpose -eq 'Actuation' -and $_.Direction -eq 'TX'})
        $extra.Pacing=[ordered]@{ReportedMs=$pacing.IntervalsAfterAckMs;CalculatedUtcMs=@(for($i=1;$i -lt $sends.Count;$i++){([DateTimeOffset]$sends[$i].Utc-[DateTimeOffset]$acks[$i-1].Utc).TotalMilliseconds});MonotonicDeltas=@(for($i=1;$i -lt $sends.Count;$i++){[long]$sends[$i].MonotonicTimestamp-[long]$acks[$i-1].MonotonicTimestamp});Evidence=$pacing}
        $extra.ExpiredAdmission=(Read-Json $dir 'actual-admitted-expired-zero-status-tx.json').Evidence
        $extra.Amber=(Read-Json $dir 'eligible-amber5000.json').Evidence
        $extra.NewRed=(Read-Json $dir 'explicit-new-red-phase5000.json').Evidence
        $extra.AfterAmberExpiry=(Read-Json $dir 'red-new-expiry-is-not-old-expiry.json').Evidence
        $extra.StatusExpiry=(Read-Json $dir 'status-expiry-off-no-finance.json').Evidence
        $extra.PacketErratum=Read-Json $dir 'capture-erratum.json'
    }
    if($isStatus){$extra.Automatic=(Read-Json $dir 'normal-zero-byte-automatic-red5000.json').Evidence; $extra.Composition=(Read-Json $dir 'verified-emulator-composition.json').Evidence}
    else {
        $reason=(Read-Json $dir 'reason-ui-unknown-hold-and-zero-status.json').Evidence
        $resolution=(Read-Json $dir 'original-hold-d10-no-new-frame.json').Evidence
        $extra.Reason=$reason; $extra.Resolution=$resolution
        $extra.ResolutionReplaySame=(($resolution.Resolution|ConvertTo-Json -Depth 5 -Compress) -ceq ($resolution.Replay|ConvertTo-Json -Depth 5 -Compress))
        $extra.QuarantineDenial=Read-Json $dir 'actual-quarantine-no-status-bypass.json'
        $extra.MissingEvidenceDenial=Read-Json $dir 'missing-evidence-still-denied.json'
        $extra.ColourDoesNotRefund=Read-Json $dir 'error-colour-is-not-refund-or-evidence.json'
    }
    [pscustomobject]@{
        Packet=$name;Files=$files;Captures=$captures
        Binding=[ordered]@{Target=$smoke.Target;Pid=$smoke.ConsumerPid;Runtime=$smoke.Runtime;Architecture=$smoke.ProcessArchitecture;SmokePassed=$smoke.Passed;NativePlacementPassed=$smoke.NativePlacementPassed;NativeWindowEvents=$smoke.NativeWindowEvents}
        Scenario=[ordered]@{Passed=$scenario.Passed;Mode=$scenario.Mode;Steps=@($scenario.Steps|Select-Object Id,Passed,Utc)}
        TrafficRows=$traffic.Count;AllTrafficOffDispatcher=(@($lifecycle|Where-Object OnDispatcher -ne $false).Count -eq 0);Decoded=$decoded;CounterChecks=$counterChecks
        SavedState=[ordered]@{BeforeWallet=$before.Wallet;AfterWallet=$after.Wallet;BeforeS1=($before.Slots|Where-Object Label -eq 'S1');AfterS1=($after.Slots|Where-Object Label -eq 'S1');NewHistory=@($after.History|Where-Object PurchaseId -notin @($before.History.PurchaseId))}
        Extra=$extra
        Closure=[ordered]@{Launcher=(Read-Json $dir 'launcher-ownership.json');Application=(Read-Json $dir 'application-cleanup.json');Operations=if(Test-Path -LiteralPath (Join-Path $dir 'operations-cleanup.json')){Read-Json $dir 'operations-cleanup.json'}else{$null}}
    }
})
$focusedPath=Join-Path $Repository 'qualification\core-data\status-five-focused-20261125-01\results.json'
$focused=Get-Content -LiteralPath $focusedPath -Raw|ConvertFrom-Json
$result=[ordered]@{
    ReviewedUtc=[DateTimeOffset]::UtcNow.ToString('o')
    Scope='Independent read-only saved-evidence review. No judge runtime, UI, build, source review or provider access. Not final acceptance.'
    Packets=$reviews
    Focused=[ordered]@{Path=$focusedPath;Sha256=(Get-FileHash -LiteralPath $focusedPath -Algorithm SHA256).Hash;RunId=$focused.RunId;RunComplete=$focused.RunComplete;ExpectedCases=$focused.ExpectedCases;Passed=$focused.Passed;Cases=@($focused.Cases|ForEach-Object{[pscustomobject]@{Id=$_.Id;Passed=$_.Passed;Dependencies=$_.Dependencies;Evidence=$_.Evidence}})}
    CaptureInterpretation=[ordered]@{
        'a-normal-green5000-expired.jpg'='Still green; not expiry evidence.'
        'a-normal-green5000-off-confirmed.jpg'='A LIGHT[0] occluded by B; not A-off evidence.'
        'a-normal-green5000-off-visible.jpg'='Unoccluded later A LIGHT[0] off; valid later visual observation.'
        'a-before-auto-red.jpg'='Different foreground application; not an A baseline despite metadata.'
        'a-before-auto-red-reselected.jpg'='Actual unoccluded A off baseline.'
        'no-reply-ui-amber.jpg'='Restored/cropped native Account image; supports visible warning/hold, not whole maximized layout.'
        'io-error-ui-red.jpg'='Full maximized Account image; red connection failure still explicitly says physical result uncertain and hold retained.'
    }
    Limits=@('Path/PID identity only; final source/output freeze and own replay pending.','COM release emulator and explicit fault injection; not physical PCB hardware.','Saved consumer state is not an independent full SQL/Access ledger/event-set export.','Focused substitutes and explicit scripted COM peers retain their declared dependencies.','Earlier 2500/7500 evidence remains historical and unmodified.','Older-installation maintenance excluded.')
}
if(@($reviews|ForEach-Object{$_.Captures}|Where-Object MetadataHashMatch -ne $true).Count){throw 'Capture hash mismatch.'}
if(@($reviews|ForEach-Object{$_.CounterChecks}|Where-Object Match -ne $true).Count){throw 'Counter reconciliation failed.'}
if(@($reviews|ForEach-Object{$_.Decoded}|Where-Object{$_.BoardId -eq 'PCB-B' -and (-not $_.HeaderValid -or -not $_.LengthValid -or -not $_.CrcValid)}).Count){throw 'Packet B frame validation failed.'}
$result|ConvertTo-Json -Depth 35|Set-Content -LiteralPath (Join-Path $out 'evidence-review.json') -Encoding UTF8
[pscustomobject]@{Packets=$reviews.Count;Files=($reviews.Files|Measure-Object).Count;Captures=($reviews.Captures|Measure-Object).Count;TrafficRows=($reviews.TrafficRows|Measure-Object -Sum).Sum;BFrames=@($reviews.Decoded|Where-Object BoardId -eq 'PCB-B').Count;FocusedCases=$focused.Cases.Count}|ConvertTo-Json -Compress
