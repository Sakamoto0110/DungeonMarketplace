param()
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$fixture = 'C:\Users\Nekovih\dev\DungeonMarketplace\work\fresh-demo\functional-popup-accounts-20261128-01'
$before = Get-Content -LiteralPath (Join-Path $root 'before-native-external.json') -Raw | ConvertFrom-Json
$after = Get-Content -LiteralPath (Join-Path $root 'after-resumed-close-external.json') -Raw | ConvertFrom-Json
$identity = Get-Content -LiteralPath (Join-Path $root 'native-before-identity.json') -Raw | ConvertFrom-Json
$checks = [Collections.Generic.List[object]]::new()
function Check([string]$name, [bool]$passed, $detail) { $checks.Add([pscustomobject]@{ Name=$name; Passed=$passed; Detail=$detail }) }
function Same($left, $right) { (ConvertTo-Json -InputObject @($left) -Depth 20 -Compress) -ceq (ConvertTo-Json -InputObject @($right) -Depth 20 -Compress) }
foreach ($name in @('SlotRow','HoldRow','PurchaseRow','UnitRow','AttemptRow','MovementRow','ResolutionRow','ProductRow','ExemplarRow')) {
    Check "Unchanged local selected set $name" (Same $before.Local.$name $after.Local.$name) @($after.Local.$name).Count
}
foreach ($name in @('DmpMovementRow','DmpPurchaseRow','DmpUnitRow','DmpHoldRow','DmpSlotRow','DmpProductRow','DmpCatalogMaster','DmpExemplarRow')) {
    Check "Unchanged remote selected set $name" (Same $before.Remote.$name $after.Remote.$name) @($after.Remote.$name).Count
}
foreach ($set in @(@('AccountRow','UserId'),@('LedgerRow','EntryId'),@('AuditRow','AuditId'),@('OperationRow','OperationKey'),@('OutboxRow','EventId'))) {
    $oldIds = @($before.Local.($set[0]) | ForEach-Object { $_.($set[1]) })
    $retained = @($after.Local.($set[0]) | Where-Object { $_.($set[1]) -in $oldIds })
    Check "Existing local selected rows retained $($set[0])" (Same $before.Local.($set[0]) $retained) $retained.Count
}
foreach ($set in @(@('DmpAccountProjectionRow','UserId'),@('DmpLedgerRow','EntryId'),@('DmpAuditRow','AuditId'),@('DmpInbox','EventId'))) {
    $oldIds = @($before.Remote.($set[0]) | ForEach-Object { $_.($set[1]) })
    $retained = @($after.Remote.($set[0]) | Where-Object { $_.($set[1]) -in $oldIds })
    Check "Existing remote selected rows retained $($set[0])" (Same $before.Remote.($set[0]) $retained) $retained.Count
}
$newAccounts = @($after.Local.AccountRow | Where-Object { $_.UserId -notin @($before.Local.AccountRow.UserId) })
$newLedger = @($after.Local.LedgerRow | Where-Object { $_.EntryId -notin @($before.Local.LedgerRow.EntryId) })
$newAudits = @($after.Local.AuditRow | Where-Object { $_.AuditId -notin @($before.Local.AuditRow.AuditId) })
$newOperations = @($after.Local.OperationRow | Where-Object { $_.OperationKey -notin @($before.Local.OperationRow.OperationKey) })
$newEvents = @($after.Local.OutboxRow | Where-Object { $_.EventId -notin @($before.Local.OutboxRow.EventId) })
$account = $newAccounts | Select-Object -First 1
$admin = $before.Local.AccountRow | Where-Object Username -eq 'neko-adm'
Check 'Exactly one authorized native account effect' ($newAccounts.Count -eq 1 -and $account.Username -eq 'judge14-created-operator-01' -and $account.Role -eq 1 -and $account.PersonalName -eq 'Independent account' -and $account.Enabled -eq 1) $newAccounts
Check 'Exactly one initial credit of 1000' ($newLedger.Count -eq 1 -and $newLedger[0].UserId -eq $account.UserId -and $newLedger[0].Amount -eq 1000 -and $newLedger[0].Kind -eq 'InitialCredit') $newLedger
Check 'Exactly one actor-bound account audit' ($newAudits.Count -eq 1 -and $newAudits[0].SubjectId -eq $account.UserId -and $newAudits[0].ActorId -eq $admin.UserId -and $newAudits[0].ActorRole -eq 2 -and $newAudits[0].Kind -eq 'CreateAccount') $newAudits
Check 'Exactly one idempotency operation' ($newOperations.Count -eq 1 -and $newOperations[0].ResultId -eq $account.UserId -and $newOperations[0].Kind -eq 'CreateAccount') $newOperations
Check 'Registration and credit share one transaction and operation' ($newEvents.Count -eq 2 -and @($newEvents.TransactionId | Select-Object -Unique).Count -eq 1 -and @($newEvents.OperationId | Select-Object -Unique).Count -eq 1 -and $newEvents[0].OperationId -eq $newLedger[0].OperationId -and $newEvents[0].OperationId -eq $newAudits[0].OperationId) $newEvents
$outIds = @($after.Local.OutboxRow.EventId)
$inIds = @($after.Remote.DmpInbox.EventId)
$receiptMismatch = @()
foreach ($event in $after.Local.OutboxRow) {
    $receipt = @($after.Remote.DmpInbox | Where-Object EventId -eq $event.EventId)
    if ($receipt.Count -ne 1) { $receiptMismatch += $event.EventId; continue }
    foreach ($field in @('TransactionId','StreamId','StreamVersion','EventType','PayloadHash')) { if ($event.$field -ne $receipt[0].$field) { $receiptMismatch += "$($event.EventId):$field" } }
}
Check '252 unique delivered events match 252 exact SQL receipts' ($outIds.Count -eq 252 -and $inIds.Count -eq 252 -and @($outIds | Select-Object -Unique).Count -eq 252 -and @($inIds | Select-Object -Unique).Count -eq 252 -and @(Compare-Object $outIds $inIds).Count -eq 0 -and @($after.Local.OutboxRow | Where-Object State -ne 2).Count -eq 0 -and $receiptMismatch.Count -eq 0) $receiptMismatch
$remoteAccount = @($after.Remote.DmpAccountProjectionRow | Where-Object UserId -eq $account.UserId)
$remoteLedger = @($after.Remote.DmpLedgerRow | Where-Object EntryId -eq $newLedger[0].EntryId)
$remoteAudit = @($after.Remote.DmpAuditRow | Where-Object AuditId -eq $newAudits[0].AuditId)
Check 'SQL projection preserves new account role' ($remoteAccount.Count -eq 1 -and $remoteAccount[0].Role -eq 1 -and $remoteAccount[0].Username -eq $account.Username) $remoteAccount
Check 'SQL credit preserves amount and actor' ($remoteLedger.Count -eq 1 -and $remoteLedger[0].Amount -eq 1000 -and $remoteLedger[0].ActorId -eq $admin.UserId) $remoteLedger
Check 'SQL audit preserves actor and operation' ($remoteAudit.Count -eq 1 -and $remoteAudit[0].ActorId -eq $admin.UserId -and $remoteAudit[0].OperationId -eq $newAudits[0].OperationId) $remoteAudit
$protected = foreach ($file in $identity.ProtectedFiles) {
    $path = Join-Path $fixture $file.Path
    $hash = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
    [pscustomobject]@{ Path=$file.Path; Bytes=(Get-Item -LiteralPath $path).Length; Sha256=$hash; Unchanged=($hash -eq $file.Sha256) }
}
Check 'All three protected DPAPI files unchanged' (@($protected | Where-Object { -not $_.Unchanged }).Count -eq 0) $protected
$exclusive = foreach ($name in @('marketplace.accdb','marketplace.accdb.writer.lock')) {
    $stream = [IO.File]::Open((Join-Path $fixture $name),[IO.FileMode]::Open,[IO.FileAccess]::ReadWrite,[IO.FileShare]::None)
    $stream.Dispose()
    [pscustomobject]@{ Path=$name; ExclusiveOpen=$true }
}
Check 'Access and consumer writer-lock files are exclusively openable' ($exclusive.Count -eq 2 -and @(Get-ChildItem -LiteralPath $fixture -Filter '*.laccdb').Count -eq 0) $exclusive
$cleanup = Get-Content -LiteralPath (Join-Path $root 'native-runtime\application-cleanup.30304.json') -Raw | ConvertFrom-Json
Check 'Passive product cleanup completed without worker/provider/scroll watcher leak' ($cleanup.CleanupCompletedBeforeWatchdogShutdown -and $cleanup.PendingWorkers -eq 0 -and $cleanup.OpenProviderSessions -eq 0 -and $cleanup.ScrollChromeRegistrations -eq 0) $cleanup
$result = [ordered]@{ Utc=[DateTime]::UtcNow.ToString('o'); Disposition='UNACCEPTED_SUPERSEDED_NATIVE_PARTIAL'; BeforeAccounts=212; AfterAccounts=@($after.Local.AccountRow).Count; LedgerCount=@($after.Local.LedgerRow).Count; LedgerSum=($after.Local.LedgerRow | Measure-Object Amount -Sum).Sum; Checks=$checks; Passed=@($checks | Where-Object { -not $_.Passed }).Count -eq 0; Scope='Read-only selected-column snapshots after the manual interval and observed process exit. Only the confirmed native Admin-to-Operator registration occurred: one account and one initial credit1000. No zero-credit Super registration was attempted. Local LedgerRow export does not include ActorId; actor evidence is SQL ledger plus both audit exports, not an unrecorded local column. Not whole-database equivalence.' }
$result | ConvertTo-Json -Depth 18 | Set-Content -LiteralPath (Join-Path $root 'partial-state-preservation-closure.json') -Encoding utf8
$checks | Select-Object Name,Passed | Format-Table -AutoSize
if (-not $result.Passed) { throw 'One or more partial closure checks failed; preserve evidence and inspect.' }
