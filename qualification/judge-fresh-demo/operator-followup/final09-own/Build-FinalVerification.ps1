$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$project='C:\Users\Nekovih\dev\DungeonMarketplace'
$pub=Join-Path $project 'work\desktop-publish\fresh-demo-delivery-20261125-09'
$packet=Join-Path $project 'qualification\desktop\operator-followup-20261125-01\final09'
$data=Join-Path $project 'work\fresh-demo\functional-judge-operator-20261125-01'
function ReadJson([string]$Path){Get-Content -LiteralPath $Path -Raw|ConvertFrom-Json}
function CheckManifest([string]$Manifest,[string]$Directory){
    @(ReadJson $Manifest|ForEach-Object{
        $path=Join-Path $Directory $_.Path
        $actual=(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
        [pscustomobject]@{Path=$_.Path;Sha256=$actual;Match=($actual -eq $_.Sha256 -and (Get-Item -LiteralPath $path).Length -eq $_.Bytes)}
    })
}
$sources=CheckManifest (Join-Path $packet 'source-manifest.json') $project
$archive=CheckManifest (Join-Path $packet 'source-manifest.json') (Join-Path $packet 'reviewed-source')
$outputs=CheckManifest (Join-Path $packet 'output-manifest.json') $pub
$sources|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $root 'source-check.json') -Encoding utf8
$archive|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $root 'archive-check.json') -Encoding utf8
$outputs|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $root 'publication-after.json') -Encoding utf8
$oldPub=Join-Path $project 'work\desktop-publish\fresh-demo-delivery-20261125-05'
$bindings=@(ReadJson (Join-Path $packet 'unchanged-input-binding.json')|ForEach-Object{
    if($_.Kind -eq 'Whole release binary'){$a=Join-Path $oldPub $_.Path;$b=Join-Path $pub $_.Path}
    else{$a=Join-Path (Join-Path $project 'qualification\desktop\operator-followup-20261125-01\final05\reviewed-source') $_.Path;$b=Join-Path (Join-Path $packet 'reviewed-source') $_.Path}
    $first=(Get-FileHash -LiteralPath $a -Algorithm SHA256).Hash;$last=(Get-FileHash -LiteralPath $b -Algorithm SHA256).Hash
    [pscustomobject]@{Path=$_.Path;First=$first;Final=$last;Match=($first -eq $last -and $first -eq $_.Final05 -and $last -eq $_.Final09)}
})
$bindings|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $root 'independent-reuse-binding.json') -Encoding utf8
$wireSets=@(
    @{Name='Native final09';Path='native-normal\serial-lifecycle.json'},
    @{Name='Service attempt01 safe refusal';Path='service-attempt01\service-wire.json'},
    @{Name='Service attempt02 partial cancellation';Path='service-attempt02\service-wire.json'},
    @{Name='Same-data final09 native reopen';Path='native-reopen\serial-lifecycle.json'}
)
$wireReport=@();$allTraffic=@()
foreach($set in $wireSets){
    $rows=@(ReadJson (Join-Path $root $set.Path)|ForEach-Object{if($_.Traffic){$_.Traffic}else{$_}})
    $allTraffic+=$rows
    $tx=@($rows|Where-Object Direction -eq 'TX')
    $wireReport+=[pscustomobject]@{Name=$set.Name;File=$set.Path;Counts=@($rows|Group-Object Purpose,Direction,BoardId|Select-Object Name,Count);DiagnosticTx=@($tx|Where-Object Purpose -eq 'EmulatorDiagnostic').Count;ProbeTx=@($tx|Where-Object Purpose -eq 'Probe').Count;OtherTx=@($tx|Where-Object Purpose -notin @('Probe','EmulatorDiagnostic')).Count}
}
$frames=@($allTraffic|Where-Object {$_.Direction -eq 'TX' -and $_.Purpose -eq 'EmulatorDiagnostic'}|ForEach-Object{
    $row=$_;$bytes=[Convert]::FromHexString($row.Hex)
    if($row.BoardId -eq 'PCB-A'){$text=[Text.Encoding]::ASCII.GetString($bytes);if($text -notmatch '^LIGHT\[(\d+)\] 0x00FF00FF true (\d+);$'){throw 'Unexpected A diagnostic'};$address=[int]$Matches[1];$duration=[int]$Matches[2]}
    else{$address=[int]$bytes[5];$duration=([int]$bytes[10]*256)+[int]$bytes[11];if($bytes.Length -ne 14 -or $bytes[4] -ne 1 -or $bytes[6] -ne 0 -or $bytes[7] -ne 255 -or $bytes[8] -ne 0 -or $bytes[9] -ne 255){throw 'Unexpected B diagnostic'}}
    $response=@($allTraffic|Where-Object {$_.Direction -eq 'RX' -and $_.Purpose -eq 'EmulatorDiagnostic' -and $_.SignalId -eq $row.SignalId})
    [pscustomobject]@{Utc=$row.Utc;Board=$row.BoardId;Address=$address;DurationMs=$duration;SignalId=$row.SignalId;Hex=$row.Hex;ResponseCount=$response.Count;ResponseHex=@($response|ForEach-Object Hex);ResponseUtc=@($response|ForEach-Object Utc)}
})
$frames|ConvertTo-Json -Depth 8|Set-Content -LiteralPath (Join-Path $root 'own-final09-frame-reconciliation.json') -Encoding utf8
$before=ReadJson (Join-Path $root 'before-final-reopen-external.json')
$after=ReadJson (Join-Path $root 'after-final-reopen-external.json')
$synced=ReadJson (Join-Path $root 'after-sync-final-external.json')
$syncResult=ReadJson (Join-Path $root 'service-attempt02\service-sync-only.json')
$syncBusiness=@($after.Local.PSObject.Properties|Where-Object Name -ne 'OutboxRow'|ForEach-Object{
    $name=$_.Name;[pscustomobject]@{Table=$name;Unchanged=(($_.Value|ConvertTo-Json -Depth 20 -Compress) -eq ($synced.Local.$name|ConvertTo-Json -Depth 20 -Compress))}
})
$remoteById=@{};foreach($receipt in $synced.Remote.DmpInbox){$remoteById[$receipt.EventId]=$receipt}
$receiptCheck=@($synced.Local.OutboxRow|ForEach-Object{
    $receipt=$remoteById[$_.EventId];$same=$null -ne $receipt
    foreach($field in @('EventId','TransactionId','StreamId','StreamVersion','PayloadHash','EventType')){$same=$same -and ($_.PSObject.Properties[$field].Value -eq $receipt.PSObject.Properties[$field].Value)}
    [pscustomobject]@{EventId=$_.EventId;Match=$same;State=$_.State}
})
$receiptCheck|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $root 'event-receipt-reconciliation.json') -Encoding utf8
$reopenTables=@($before.Local.PSObject.Properties|ForEach-Object{
    $name=$_.Name;$a=$_.Value|ConvertTo-Json -Depth 20 -Compress;$b=$after.Local.$name|ConvertTo-Json -Depth 20 -Compress
    [pscustomobject]@{Table=$name;BeforeRows=@($_.Value).Count;AfterRows=@($after.Local.$name).Count;ExactSelectedRowsEqual=($a -eq $b)}
})
$slotsBefore=ReadJson (Join-Path $root 'service-attempt02\service-slots-before.json')
$slotsAfter=ReadJson (Join-Path $root 'service-attempt02\service-slots-before-dispose.json')
$slotFields=@('SlotId','Kind','BoardId','Address','Label','ProductId','ExemplarId','Capacity','OnHand','Held','Enabled','HasUnknown')
$serviceSlotsEqual=(($slotsBefore|Select-Object $slotFields|ConvertTo-Json -Depth 8 -Compress) -eq ($slotsAfter|Select-Object $slotFields|ConvertTo-Json -Depth 8 -Compress))
$prior=ReadJson (Join-Path $project 'qualification\judge-fresh-demo\operator-followup\final05-own\sparse-initial-setup.json')
$keys=@('fresh-demo.dpapi','identity.dpapi')|ForEach-Object{$hash=(Get-FileHash -LiteralPath (Join-Path $data $_) -Algorithm SHA256).Hash;[pscustomobject]@{File=$_;Hash=$hash;Unchanged=($prior.KeysAfter.$_ -eq $hash)}}
$locks=@('marketplace.accdb','marketplace.accdb.writer.lock')|ForEach-Object{$stream=[IO.File]::Open((Join-Path $data $_),[IO.FileMode]::Open,[IO.FileAccess]::Read,[IO.FileShare]::None);$stream.Dispose();[pscustomobject]@{File=$_;ExclusiveRead=$true}}
$observer=ReadJson (Join-Path $root 'native-observer\native-observation.json')
$summary=[ordered]@{
    Utc=[DateTimeOffset]::UtcNow
    Publication=$pub
    SourceEntries=$sources.Count;SourceMismatches=@($sources|Where-Object Match -eq $false).Count
    ArchiveEntries=$archive.Count;ArchiveMismatches=@($archive|Where-Object Match -eq $false).Count
    OutputEntries=$outputs.Count;OutputMismatches=@($outputs|Where-Object Match -eq $false).Count
    ReuseBindingEntries=$bindings.Count;ReuseBindingMismatches=@($bindings|Where-Object Match -eq $false).Count
    WireByScope=$wireReport
    OwnFinal09DiagnosticTx=$frames.Count
    OwnFinal09DiagnosticReplies=@($frames|Where-Object ResponseCount -eq 1).Count
    OwnFinal09UniqueSignals=@($frames.SignalId|Sort-Object -Unique).Count
    DiagnosticDurationsCorrect=(@($frames|Where-Object{($_.Board -eq 'PCB-A' -and $_.DurationMs -ne 5000) -or ($_.Board -eq 'PCB-B' -and $_.DurationMs -ne 7500)}).Count -eq 0)
    SelectedReopenTables=$reopenTables
    ReopenAllSelectedRowsEqual=(@($reopenTables|Where-Object ExactSelectedRowsEqual -eq $false).Count -eq 0)
    ServiceCancelSlotBusinessFieldsUnchanged=$serviceSlotsEqual
    FinalSlots=@($after.Local.SlotRow).Count
    FinalSelectedSlots=@($after.Local.SlotRow|Where-Object{$_.Label -in @('S1','S4','A1','A2')})
    Ledger=@($after.Local.LedgerRow).Count;Purchases=@($after.Local.PurchaseRow).Count;Units=@($after.Local.UnitRow).Count;Holds=@($after.Local.HoldRow).Count;Attempts=@($after.Local.AttemptRow).Count;Movements=@($after.Local.MovementRow).Count
    LocalEvents=@($synced.Local.OutboxRow).Count;RemoteEvents=@($synced.Remote.DmpInbox).Count
    DistinctLocalEventIds=@($synced.Local.OutboxRow.EventId|Sort-Object -Unique).Count;DistinctRemoteEventIds=@($synced.Remote.DmpInbox.EventId|Sort-Object -Unique).Count
    ReceiptFieldMismatches=@($receiptCheck|Where-Object Match -eq $false).Count
    AllOutboxRowsAcknowledged=(@($receiptCheck|Where-Object State -ne 2).Count -eq 0)
    SyncResult=[ordered]@{Passed=$syncResult.Passed;NoWpf=$syncResult.NoWpf;NoEmulator=$syncResult.NoEmulator;NoSerialAdapter=$syncResult.NoSerialAdapter;TransportEventCount=@($syncResult.TransportEvents).Count;Ticks=$syncResult.Ticks;BusinessTables=$syncBusiness}
    KeyIdentity=$keys
    NativeObserver=[ordered]@{Pid=$observer.Snapshot.ObserverPid;FirstShows=$observer.FirstShowByProcess;SampleCount=$observer.Snapshot.SampleCount;AllFirstShowsMaximizedOnTarget=$observer.AllFirstShowsMaximizedOnTargetMonitor;UnexpectedFirstPresentations=$observer.UnexpectedFirstPresentationCount;MaximumOneSampledPrimary=$observer.MaximumOnePrimaryObserved;IdentityResolutionFailures=$observer.Snapshot.IdentityResolutionFailures;Limit=$observer.ObservationLimit}
    ExclusiveLocks=$locks
    AccessSidecarExists=(Test-Path -LiteralPath (Join-Path $data 'marketplace.laccdb'))
    RemainingOwnedProcesses=@(Get-CimInstance Win32_Process|Where-Object{$_.Name -in @('DungeonMarketplace.Desktop.exe','NekoLib.Watchdog.Host.exe','NekoPcbEmulator.App.exe','JudgeOperatorRuntime.exe')}|Select-Object ProcessId,Name,ExecutablePath)
    SharedSqlClosure='Coordinator independent SELECT-only outputs/operator-followup-01/coordinator-sql-closure-final.json at2026-11-25T21:00:29.4621479UTC; separately attributed; earlier20:56snapshot retained'
}
$summary|ConvertTo-Json -Depth 30|Set-Content -LiteralPath (Join-Path $root 'final-verification.json') -Encoding utf8
[pscustomobject]$summary|Select-Object SourceEntries,SourceMismatches,ArchiveEntries,ArchiveMismatches,OutputEntries,OutputMismatches,ReuseBindingMismatches,OwnFinal09DiagnosticTx,OwnFinal09DiagnosticReplies,ReopenAllSelectedRowsEqual,ServiceCancelSlotBusinessFieldsUnchanged,FinalSlots,Ledger,Purchases,Movements,LocalEvents,RemoteEvents
