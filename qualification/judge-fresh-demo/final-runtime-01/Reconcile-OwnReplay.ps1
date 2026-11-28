$ErrorActionPreference='Stop'
$root='C:\Users\Nekovih\dev\DungeonMarketplace\qualification\judge-fresh-demo\final-runtime-01'
function Json([string]$name){Get-Content -LiteralPath (Join-Path $root $name) -Raw|ConvertFrom-Json}
function Canonical($value){if($null -eq $value){return '<null>'};if($value -is [DateTime]){return $value.ToUniversalTime().ToString('o')};if($value -is [DateTimeOffset]){return $value.ToUniversalTime().ToString('o')};[string]$value}
$final=Json 'after-final-fatal-converged-external.json'
$local=$final.Local;$remote=$final.Remote
$receipts=@(foreach($event in $local.OutboxRow){
    $match=@($remote.DmpInbox|Where-Object EventId -eq $event.EventId)
    $bad=@('EventId','TransactionId','StreamId','StreamVersion','EventType','PayloadHash'|Where-Object{$match.Count -eq 1 -and (Canonical $event.$_) -cne (Canonical $match[0].$_)})
    [pscustomobject]@{EventId=$event.EventId;RemoteMatches=$match.Count;FieldsMatch=($match.Count -eq 1 -and $bad.Count -eq 0);DifferentFields=$bad}
})
$projectionChecks=@(foreach($table in @('LedgerRow','MovementRow','PurchaseRow','UnitRow','HoldRow','SlotRow')){
    $key=switch($table){'LedgerRow'{'EntryId'}'MovementRow'{'MovementId'}'PurchaseRow'{'PurchaseId'}'UnitRow'{'UnitId'}'HoldRow'{'UnitId'}'SlotRow'{'SlotId'}}
    $comparisons=@(foreach($left in @($local.$table)){
        $right=@($remote.('Dmp'+$table)|Where-Object{$_.$key -eq $left.$key})
        # Unchanged empty topology slots have never emitted a remote projection.
        if($table -eq 'SlotRow' -and $right.Count -eq 0 -and $left.OnHand -eq 0 -and @($local.OutboxRow|Where-Object StreamId -eq ('slot:'+$left.SlotId)).Count -eq 0){continue}
        $bad=@($left.PSObject.Properties.Name|Where-Object{ $right.Count -eq 1 -and $_ -ne 'TerminalId' -and (Canonical $left.$_) -cne (Canonical $right[0].$_)})
        [pscustomobject]@{Key=$left.$key;Matches=$right.Count;DifferentFields=$bad}
    })
    [pscustomobject]@{Table=$table;Compared=$comparisons.Count;Mismatches=@($comparisons|Where-Object{$_.Matches -ne 1 -or $_.DifferentFields.Count -ne 0}).Count;Details=$comparisons}
})
$scenes=@('populate','business','offline','reopen-sync','native-session','receive-no-reply','dispatcher-final')
$traffic=@(foreach($scene in $scenes){foreach($wrapper in @(Json ($scene+'\serial-lifecycle.json'))){[pscustomobject]@{Scene=$scene;Traffic=$wrapper.Traffic;OnDispatcher=$wrapper.OnDispatcher}}})
$withdrawals=@($traffic|Where-Object{$_.Traffic.Direction -eq 'TX' -and $_.Traffic.Purpose -eq 'Actuation'})
$wire=@(foreach($row in $withdrawals){
    $t=$row.Traffic;$bytes=[byte[]]@(for($i=0;$i -lt $t.Hex.Length;$i+=2){[Convert]::ToByte($t.Hex.Substring($i,2),16)})
    $duration=if($t.BoardId -eq 'PCB-A'){[int]([Text.Encoding]::ASCII.GetString($bytes) -replace '^.*true (\d+);$','$1')}else{([int]$bytes[10] -shl 8) -bor [int]$bytes[11]}
    $attempt=@($local.AttemptRow|Where-Object AttemptId -eq $t.AttemptId)
    $unit=@($local.UnitRow|Where-Object AttemptId -eq $t.AttemptId)
    $charge=@($local.LedgerRow|Where-Object{$unit.Count -eq 1 -and $_.UnitId -eq $unit[0].UnitId -and $_.Kind -eq 'Charge'})
    [pscustomobject]@{Scene=$row.Scene;BoardId=$t.BoardId;AttemptId=$t.AttemptId;DurationMs=$duration;MatchesAttempt=($attempt.Count -eq 1 -and $attempt[0].DurationMs -eq $duration);UnitCount=$unit.Count;FinalUnitState=if($unit.Count -eq 1){$unit[0].State}else{$null};ChargeCount=$charge.Count;Charge=if($charge.Count -eq 1){$charge[0].Amount}else{$null}}
})
$pacingStep=(Json 'business\spring-three-real-units.json').Evidence
$wallets=@($local.LedgerRow|Group-Object UserId|ForEach-Object{[pscustomobject]@{UserId=$_.Name;Username=($local.AccountRow|Where-Object UserId -eq $_.Name).Username;PostedCredits=($_.Group|Measure-Object Amount -Sum).Sum;WelcomeCount=@($_.Group|Where-Object Kind -eq 'Welcome').Count;ChargeCount=@($_.Group|Where-Object Kind -eq 'Charge').Count}})
$stages=@(foreach($name in @('after-business-external.json','after-offline-before-reopen-external.json','after-reopen-converged-external.json','after-d10-pending-external.json','after-d10-reopen-converged-external.json','after-final-fatal-converged-external.json')){$s=Json $name;[pscustomobject]@{Snapshot=$name;Sha256=(Get-FileHash -LiteralPath (Join-Path $root $name) -Algorithm SHA256).Hash;LocalEvents=$s.Local.OutboxRow.Count;RemoteReceipts=$s.Remote.DmpInbox.Count;RemoteDistinct=@($s.Remote.DmpInbox.EventId|Select-Object -Unique).Count;LedgerRows=$s.Local.LedgerRow.Count}})
$copied=@(Json 'correctly-paired-new-copy-manifest.json'|ForEach-Object{[pscustomobject]@{Name=$_.Name;Unchanged=((Get-FileHash -LiteralPath (Join-Path 'C:\Users\Nekovih\dev\DungeonMarketplace\work\fresh-demo\functional-judge-20261125-01-copy' $_.Name) -Algorithm SHA256).Hash -eq $_.CopySha256)}})
$facts=[ordered]@{
    Utc=[DateTimeOffset]::UtcNow;TerminalId=$final.TerminalId;DatabaseName=$final.DatabaseName;Stages=$stages
    Receipts=[ordered]@{Local=$local.OutboxRow.Count;Remote=$remote.DmpInbox.Count;Distinct=@($remote.DmpInbox.EventId|Select-Object -Unique).Count;Mismatches=@($receipts|Where-Object FieldsMatch -ne $true).Count;Checks=$receipts}
    Projections=$projectionChecks;UnemittedBootstrapSlots=@($local.SlotRow|Where-Object{$slot=$_;@($local.OutboxRow|Where-Object StreamId -eq ('slot:'+$slot.SlotId)).Count -eq 0}|Select-Object SlotId,Label,OnHand,Revision);Wallets=$wallets;ActiveHolds=@($local.HoldRow|Where-Object Status -eq 0).Count;LedgerEffectDuplicates=@($local.LedgerRow|Group-Object EffectKey|Where-Object Count -ne 1).Count;MovementEffectDuplicates=@($local.MovementRow|Group-Object EffectKey|Where-Object Count -ne 1).Count;Resolutions=$local.ResolutionRow
    Wire=[ordered]@{TotalRows=$traffic.Count;OffDispatcher=@($traffic|Where-Object OnDispatcher -ne $false).Count -eq 0;WithdrawalTx=$withdrawals.Count;StatusTx=@($traffic|Where-Object{$_.Traffic.Direction -eq 'TX' -and $_.Traffic.Purpose -eq 'StatusSignal'}).Count;ProbeTx=@($traffic|Where-Object{$_.Traffic.Direction -eq 'TX' -and $_.Traffic.Purpose -in @('Probe','StateProbe')}).Count;Units=$wire;SpringPacing=$pacingStep.IntervalsAfterAckMs}
    DuplicateAuthority=[ordered]@{Processes=(Json 'duplicate-process-results.json');PairedFiles=$copied}
    InterruptedScopes=@('Receive WPF case closed at its native gate by judge AutomaticQualificationClose invocation; no complete scenario PASS.','Initial judge D10 helper local settlement passed, combined result FALSE because omitted SNI dependency left17 pending. Same resolved state then reopened/converged after exact delivered SNI copy; no product change/resend.')
    Scope='Own exact-final02 replay plus independent external SELECT-only reconciliation. Compared overlapping exported projection fields; omitted allocation/topology columns not inferred. Thirty-nine unchanged zero-stock bootstrap slots have no emitted slot stream and therefore no remote projection; the two emitted slot projections are compared. Initial analysis wrongly assumed bootstrap Revision0; actual initial Revision1 was retained, not a product mismatch.'
}
$facts|ConvertTo-Json -Depth 20|Set-Content -LiteralPath (Join-Path $root 'own-replay-reconciliation.json') -Encoding UTF8
[pscustomobject]@{Events=$facts.Receipts.Local;ReceiptMismatches=$facts.Receipts.Mismatches;ProjectionMismatches=($projectionChecks.Mismatches|Measure-Object -Sum).Sum;ProjectionDetails=@($projectionChecks|Where-Object Mismatches -gt 0);WireWithdrawals=$wire.Count;WireMappingFailures=@($wire|Where-Object{-not $_.MatchesAttempt -or $_.UnitCount -ne 1 -or $_.ChargeCount -ne 1}).Count;LedgerRows=$local.LedgerRow.Count;Wallets=$wallets;PairedCopyMismatches=@($copied|Where-Object Unchanged -ne $true).Count}|ConvertTo-Json -Depth 8 -Compress
