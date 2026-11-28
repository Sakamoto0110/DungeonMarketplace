$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$before = Get-Content -LiteralPath (Join-Path $root 'before-history-external.json') -Raw | ConvertFrom-Json -DateKind String
$transcript = Get-Content -LiteralPath (Join-Path $root '03-readonly-evaluations-transcript.json') -Raw | ConvertFrom-Json -DateKind String
$checks = [Collections.Generic.List[object]]::new()
function Check([string]$name,[bool]$passed,$detail) { $checks.Add([pscustomobject]@{Name=$name;Passed=$passed;Detail=$detail}) }
function ReadAnswer([string]$id) { ($transcript.Calls | Where-Object Id -eq $id).Result.structuredContent.data }
function SetEqual($left,$right) { @($left).Count -eq @($right).Count -and @(Compare-Object @($left) @($right)).Count -eq 0 }
$feed = (ReadAnswer 'E06-complete-credit-and-withdrawal-feed').Page
$ledger = @($feed.Entries | Where-Object Kind -ne 'Withdrawal')
$withdrawals = @($feed.Entries | Where-Object Kind -eq 'Withdrawal')
Check 'Exact feed identities equal independently selected ledger plus purchases' (SetEqual $feed.Entries.Id (@($before.Local.LedgerRow.EntryId)+@($before.Local.PurchaseRow.PurchaseId))) @($feed.Entries.Id)
Check 'Seven ledger rows, four zero-amount summaries, signed sum966' ($ledger.Count -eq 7 -and $withdrawals.Count -eq 4 -and @($withdrawals | Where-Object Amount -ne 0).Count -eq 0 -and ($feed.Entries | Measure-Object Amount -Sum).Sum -eq 966) $null
foreach($entry in $ledger) {
    $sql = @($before.Remote.DmpLedgerRow | Where-Object EntryId -eq $entry.Id)
    $local = @($before.Local.LedgerRow | Where-Object EntryId -eq $entry.Id)
    $account = $before.Local.AccountRow | Where-Object UserId -eq $entry.UserId
    $actor = $before.Local.AccountRow | Where-Object UserId -eq $entry.ActorId
    $original = if([string]::IsNullOrEmpty($sql[0].OriginalChargeId)){$null}else{$sql[0].OriginalChargeId}
    $ok = $sql.Count -eq 1 -and $local.Count -eq 1 -and $entry.Amount -eq $sql[0].Amount -and $entry.Kind -eq $sql[0].Kind -and $entry.UserId -eq $sql[0].UserId -and $entry.ActorId -eq $sql[0].ActorId -and $entry.ActorId -eq $local[0].ActorId -and $entry.Reason -ceq $sql[0].Reason -and $entry.OperationId -eq $sql[0].OperationId -and $entry.OriginalChargeId -eq $original -and $entry.Username -ceq $account.Username -and $entry.ActorUsername -ceq $actor.Username -and [DateTimeOffset]::Parse($entry.OccurredUtc) -eq [DateTimeOffset]::Parse($local[0].PostedUtc)
    Check ('SQL/local ledger detail '+$entry.Id) $ok $entry.Kind
    if($entry.RelatedItem) {
        $linkedLedger = if($entry.Kind -eq 'Refund'){$before.Local.LedgerRow | Where-Object EntryId -eq $entry.OriginalChargeId}else{$local[0]}
        $unit = $before.Local.UnitRow | Where-Object UnitId -eq $linkedLedger.UnitId
        $purchase = $before.Remote.DmpPurchaseRow | Where-Object PurchaseId -eq $unit.PurchaseId
        $slot = $before.Remote.DmpSlotRow | Where-Object SlotId -eq $purchase.SlotId
        $product = $before.Remote.DmpProductRow | Where-Object ProductId -eq $purchase.ProductId
        $item = $entry.RelatedItem
        Check ('Exact credit item link '+$entry.Id) ($item.UnitId -eq $unit.UnitId -and $item.UnitIndex -eq $unit.UnitIndex -and $item.PurchaseId -eq $unit.PurchaseId -and $item.Position -eq $slot.Label -and $item.ProductName -ceq $product.Name -and $item.OriginalUnitPrice -eq $unit.UnitPrice) $item
    }
}
foreach($entry in $withdrawals) {
    $purchase = $before.Local.PurchaseRow | Where-Object PurchaseId -eq $entry.Id
    $units = @($before.Local.UnitRow | Where-Object PurchaseId -eq $entry.Id)
    $slot = $before.Local.SlotRow | Where-Object SlotId -eq $purchase.SlotId
    $charges = @($before.Local.LedgerRow | Where-Object { $_.Kind -eq 'Charge' -and $_.UnitId -in @($units.UnitId) })
    $holds = @($before.Local.HoldRow | Where-Object { $_.UnitId -in @($units.UnitId) -and $_.Status -eq 0 })
    $charged = -[long](($charges | Measure-Object Amount -Sum).Sum)
    $held = [long](($holds | Measure-Object Credits -Sum).Sum)
    $detail = $entry.Withdrawal
    Check ('Exact withdrawal summary '+$entry.Id) ($detail.Quantity -eq $purchase.RequestedQuantity -and $detail.State -eq $purchase.State -and $detail.Position -eq $slot.Label -and $detail.AuthorizedCredits -eq $purchase.RequestedQuantity*$purchase.UnitPrice -and $detail.ChargedCredits -eq $charged -and $detail.HeldCredits -eq $held) $detail.Position
    foreach($unit in $detail.Units) {
        $persisted = $units | Where-Object UnitId -eq $unit.UnitId
        $hold = $holds | Where-Object UnitId -eq $unit.UnitId
        $charge = $charges | Where-Object UnitId -eq $unit.UnitId
        $unitHeld = if($hold){$hold.Credits}else{0}
        $unitCharge = if($charge){-$charge.Amount}else{0}
        Check ('Exact one-based unit identity/state/price/charge/hold '+$unit.UnitId) ($persisted -and $unit.Index -eq $persisted.UnitIndex -and $unit.State -eq $persisted.State -and $unit.OriginalUnitPrice -eq $persisted.UnitPrice -and $unit.HeldCredits -eq $unitHeld -and $unit.ChargedCredits -eq $unitCharge) $unit.Index
    }
}
$accounts = (ReadAnswer 'E05-full-small-fixture-account-population').Page
Check 'Exact six permitted account identities' (SetEqual $accounts.Accounts.UserId $before.Local.AccountRow.UserId) $accounts.TotalCount
foreach($account in $accounts.Accounts) {
    $stored = $before.Local.AccountRow | Where-Object UserId -eq $account.UserId
    $posted = [long](($before.Local.LedgerRow | Where-Object UserId -eq $account.UserId | Measure-Object Amount -Sum).Sum)
    $held = [long](($before.Local.HoldRow | Where-Object { $_.UserId -eq $account.UserId -and $_.Status -eq 0 } | Measure-Object Credits -Sum).Sum)
    Check ('Account role and wallet '+$account.UserId) ($account.Role -eq $stored.Role -and $account.Username -eq $stored.Username -and $account.Wallet.PostedCredits -eq $posted -and $account.Wallet.HeldCredits -eq $held -and $account.Wallet.AvailableCredits -eq $posted-$held) $account.Username
}
$bound = (ReadAnswer 'E09-exact-earliest-timestamp-boundary').Page
$facts = Get-Content -LiteralPath (Join-Path $root 'independent-before-facts.json') -Raw | ConvertFrom-Json -DateKind String
$instant = [DateTimeOffset]::Parse($facts.HistoryBoundary.Earliest)
$boundaryIds = @($before.Local.LedgerRow | Where-Object { [DateTimeOffset]::Parse($_.PostedUtc) -eq $instant } | ForEach-Object EntryId)+@($before.Local.PurchaseRow | Where-Object { [DateTimeOffset]::Parse($_.CreatedUtc) -eq $instant } | ForEach-Object PurchaseId)
Check 'Exact half-open one-tick boundary identities' (SetEqual $bound.Entries.Id $boundaryIds) $boundaryIds
$ordered = @($feed.Entries | Sort-Object @{Expression={[DateTimeOffset]::Parse($_.OccurredUtc)};Descending=$true},Kind,Id | ForEach-Object Id)
Check 'Deterministic timestamp descending, kind/id tie ordering' ((ConvertTo-Json -InputObject @($feed.Entries.Id) -Compress) -ceq (ConvertTo-Json -InputObject $ordered -Compress)) $null
$result = [ordered]@{Utc=[DateTime]::UtcNow.ToString('o');Passed=@($checks | Where-Object {-not $_.Passed}).Count -eq 0;Checks=$checks;Scope='Pure saved-evidence comparison after MCP closure; no provider/process execution. Own actual18-tool readonly MCP answers against own actual ACE/SQL selected exports. E10 exposed initial-operation relation partial; unexposed audit/idempotency/receipt-read capability remains PENDING, not a tool expansion. The rejected original15 display evidence remains preserved; corrected15b formatting and native images are verified in separate records.'}
$result | ConvertTo-Json -Depth 15 | Set-Content -LiteralPath (Join-Path $root 'readonly-answer-reconciliation.json') -Encoding utf8
[ordered]@{Passed=$result.Passed;Checks=$checks.Count;Failed=@($checks | Where-Object {-not $_.Passed})} | ConvertTo-Json -Depth 10

