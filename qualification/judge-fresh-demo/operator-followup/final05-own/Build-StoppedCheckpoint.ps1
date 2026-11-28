$ErrorActionPreference = 'Stop'
$evidenceRoot = $PSScriptRoot
$projectRoot = 'C:\Users\Nekovih\dev\DungeonMarketplace'
$dataRoot = Join-Path $projectRoot 'work\fresh-demo\functional-judge-operator-20261125-01'
$publication = Join-Path $projectRoot 'work\desktop-publish\fresh-demo-delivery-20261125-05'
function Read-Facts([string]$Name) { Get-Content -LiteralPath (Join-Path $evidenceRoot $Name) -Raw | ConvertFrom-Json }
function Business([object]$Facts) {
    [ordered]@{
        Slots = @($Facts.Local.SlotRow | ForEach-Object { [ordered]@{ SlotId=$_.SlotId; Label=$_.Label; OnHand=$_.OnHand; Enabled=$_.Enabled } })
        Ledger = @($Facts.Local.LedgerRow)
        Holds = @($Facts.Local.HoldRow)
        Purchases = @($Facts.Local.PurchaseRow)
        Units = @($Facts.Local.UnitRow)
        Attempts = @($Facts.Local.AttemptRow)
        Movements = @($Facts.Local.MovementRow)
        Resolutions = @($Facts.Local.ResolutionRow)
    } | ConvertTo-Json -Depth 20 -Compress
}
$before = Read-Facts 'after-populate-before-native-external.json'
$afterBatch = Read-Facts 'after-native41-external.json'
$preview = Read-Facts 'native-preview-before-commit.json'
$rejected = Read-Facts 'native-stale-rejected.json'
$final = Read-Facts 'stopped-final-external.json'
$wire = @(Read-Facts 'native-normal\serial-lifecycle.json')
$tx = @($wire | Where-Object { $_.Traffic.Direction -eq 'TX' })
$rx = @($wire | Where-Object { $_.Traffic.Direction -eq 'RX' })
$diagTx = @($tx | Where-Object { $_.Traffic.Purpose -eq 'EmulatorDiagnostic' })
$diagRx = @($rx | Where-Object { $_.Traffic.Purpose -eq 'EmulatorDiagnostic' })
$frames = @($diagTx | ForEach-Object {
    $traffic = $_.Traffic
    $bytes = [Convert]::FromHexString($traffic.Hex)
    if ($traffic.BoardId -eq 'PCB-A') {
        $ascii = [Text.Encoding]::ASCII.GetString($bytes)
        if ($ascii -notmatch '^LIGHT\[(\d+)\] 0x00FF00FF true (\d+);$') { throw 'Unexpected A frame' }
        $address=[int]$Matches[1]; $duration=[int]$Matches[2]
    } else {
        $ascii=$null; $address=[int]$bytes[5]; $duration=([int]$bytes[10]*256)+[int]$bytes[11]
        if ($bytes.Length -ne 14 -or $bytes[4] -ne 1 -or $bytes[6] -ne 0 -or $bytes[7] -ne 255 -or $bytes[8] -ne 0 -or $bytes[9] -ne 255) { throw 'Unexpected B diagnostic frame' }
    }
    $reply=@($diagRx | Where-Object { $_.Traffic.SignalId -eq $traffic.SignalId })
    [ordered]@{Board=$traffic.BoardId;Address=$address;DurationMs=$duration;SignalId=$traffic.SignalId;TxUtc=$traffic.Utc;Hex=$traffic.Hex;Ascii=$ascii;ReplyCount=$reply.Count;ReplyHex=@($reply | ForEach-Object {$_.Traffic.Hex});ReplyUtc=@($reply | ForEach-Object {$_.Traffic.Utc})}
})
$manifest = Get-Content -LiteralPath (Join-Path $projectRoot 'qualification\desktop\operator-followup-20261125-01\final05\output-manifest.json') -Raw | ConvertFrom-Json
$identity=@($manifest | ForEach-Object {
    $path=Join-Path $publication $_.Path
    $hash=(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
    [ordered]@{Path=$_.Path;Expected=$_.Sha256;Actual=$hash;Match=($hash -eq $_.Sha256 -and (Get-Item -LiteralPath $path).Length -eq $_.Bytes)}
})
$lockResults=@('marketplace.accdb','marketplace.accdb.writer.lock') | ForEach-Object {
    $path=Join-Path $dataRoot $_
    $stream=[IO.File]::Open($path,[IO.FileMode]::Open,[IO.FileAccess]::Read,[IO.FileShare]::None)
    $stream.Dispose()
    [ordered]@{File=$_;ExclusiveReadSucceeded=$true}
}
$owned=@(Get-CimInstance Win32_Process | Where-Object { $_.Name -in @('DungeonMarketplace.Desktop.exe','NekoLib.Watchdog.Host.exe','NekoPcbEmulator.App.exe') } | Select-Object ProcessId,Name,ExecutablePath)
$summary=[ordered]@{
    Utc=[DateTimeOffset]::UtcNow
    Disposition='STOPPED_FOR_NARROW_PRODUCT_CORRECTION'
    Terminal=$final.TerminalId
    Database=$final.DatabaseName
    NormalDevelopmentToolsRequested=$false
    DiagnosticBatchBusinessUnchanged=((Business $before) -eq (Business $afterBatch))
    PreviewBusinessUnchanged=((Business $afterBatch) -eq (Business $preview))
    RejectedStaleAttemptBusinessUnchanged=((Business $preview) -eq (Business $rejected))
    BeforeMovementCount=@($before.Local.MovementRow).Count
    AfterBatchMovementCount=@($afterBatch.Local.MovementRow).Count
    AfterRejectedMovementCount=@($rejected.Local.MovementRow).Count
    FinalMovementCount=@($final.Local.MovementRow).Count
    FinalS1=@($final.Local.SlotRow | Where-Object Label -eq 'S1')
    FinalSlotCount=@($final.Local.SlotRow).Count
    FinalLedgerCount=@($final.Local.LedgerRow).Count
    FinalPurchaseCount=@($final.Local.PurchaseRow).Count
    FinalHoldCount=@($final.Local.HoldRow).Count
    WireCounts=@($wire | Group-Object { "$($_.Traffic.Purpose)/$($_.Traffic.Direction)/$($_.Traffic.BoardId)" } | Select-Object Name,Count)
    ActualDiagnosticFrames=$frames
    All41UniqueAddresses=(@($frames | ForEach-Object { "$($_.Board)/$($_.Address)" } | Sort-Object -Unique).Count -eq 41)
    All41Replies=($frames.Count -eq 41 -and @($frames | Where-Object ReplyCount -ne 1).Count -eq 0)
    All41Durations=(@($frames | Where-Object { ($_.Board -eq 'PCB-A' -and $_.DurationMs -ne 5000) -or ($_.Board -eq 'PCB-B' -and $_.DurationMs -ne 7500) }).Count -eq 0)
    PublicationFiles=$identity.Count
    PublicationMismatches=@($identity | Where-Object Match -eq $false)
    RemainingOwnedProcesses=$owned
    ExclusiveLocks=$lockResults
    AccessSidecarExists=(Test-Path -LiteralPath (Join-Path $dataRoot 'marketplace.laccdb'))
    NativeObserver='FAILED_INDEPENDENT_HARNESS: observation.partial.json write sharing violation; raw partial preserved; only first-SHOW evidence, not full-session exclusivity'
    PendingOwnChecks=@('Narrow Testes-to-Estoque refresh fix','Real-COM partial cancel and drain','Single-row S4 allocation/replay/reopen','Locker optional fields and name-only-on-replenish','Explicit Sair and sensitive cleanup','Reopen and no diagnostic replay')
}
$summary | ConvertTo-Json -Depth 30 | Set-Content -LiteralPath (Join-Path $evidenceRoot 'stopped-checkpoint.json') -Encoding utf8
$identity | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $evidenceRoot 'publication-stopped-check.json') -Encoding utf8
$summary | Select-Object Disposition,DiagnosticBatchBusinessUnchanged,PreviewBusinessUnchanged,RejectedStaleAttemptBusinessUnchanged,All41UniqueAddresses,All41Replies,All41Durations,FinalMovementCount,FinalSlotCount,FinalLedgerCount,FinalPurchaseCount,FinalHoldCount,PublicationFiles
