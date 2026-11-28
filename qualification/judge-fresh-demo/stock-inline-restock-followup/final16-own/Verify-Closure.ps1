$ErrorActionPreference='Stop'
$repo='C:\Users\Nekovih\dev\DungeonMarketplace'
function ReadJson($name){Get-Content -LiteralPath (Join-Path $PSScriptRoot $name) -Raw|ConvertFrom-Json -DateKind String}
function Same($a,$b){(ConvertTo-Json -InputObject @($a) -Depth 35 -Compress)-ceq(ConvertTo-Json -InputObject @($b) -Depth 35 -Compress)}
$checks=[Collections.Generic.List[object]]::new()
function Check($name,[bool]$passed,$detail=$null){$checks.Add([pscustomobject]@{Name=$name;Passed=$passed;Detail=$detail})}
$before=ReadJson 'before-history-external.json';$after=ReadJson 'after-history-external.json'
foreach($name in @('AccountRow','LedgerRow','HoldRow','PurchaseRow','UnitRow','AttemptRow','ResolutionRow','ProductRow')){Check ('Unchanged local '+$name) (Same $before.Local.$name $after.Local.$name) @($after.Local.$name).Count}
foreach($name in @('DmpLedgerRow','DmpPurchaseRow','DmpUnitRow','DmpHoldRow','DmpAccountProjectionRow','DmpProductRow','DmpCatalogMaster')){Check ('Unchanged remote '+$name) (Same $before.Remote.$name $after.Remote.$name) @($after.Remote.$name).Count}
foreach($set in @(@{Name='MovementRow';Key='MovementId'},@{Name='ExemplarRow';Key='ExemplarId'},@{Name='OperationRow';Key='OperationKey'},@{Name='AuditRow';Key='AuditId'},@{Name='OutboxRow';Key='EventId'})){
 $name=$set.Name;$key=$set.Key;Check ('Existing local rows preserved '+$name) (Same $before.Local.$name @($after.Local.$name|Where-Object{$_.($key)-in@($before.Local.$name.$key)}))
}
$movements=@($after.Local.MovementRow|Where-Object MovementId -notin @($before.Local.MovementRow.MovementId))
$exemplars=@($after.Local.ExemplarRow|Where-Object ExemplarId -notin @($before.Local.ExemplarRow.ExemplarId))
$operations=@($after.Local.OperationRow|Where-Object OperationKey -notin @($before.Local.OperationRow.OperationKey))
$events=@($after.Local.OutboxRow|Where-Object EventId -notin @($before.Local.OutboxRow.EventId))
$audits=@($after.Local.AuditRow|Where-Object AuditId -notin @($before.Local.AuditRow.AuditId))
Check 'Exactly two additional replenishment movements' ($movements.Count-eq2 -and @($movements|Where-Object Delta -ne 1).Count-eq0) $movements
Check 'Exactly four authorized stock operations' ($operations.Count-eq4 -and @($operations|Where-Object Kind -eq 'Allocate').Count-eq2 -and @($operations|Where-Object Kind -eq 'Replenish').Count-eq2) $operations
Check 'Exactly one new exemplar' ($exemplars.Count-eq1) $exemplars
$spring=$movements|Where-Object SlotId -eq 'a38957fb-f843-4e0b-9081-6f7b451a97e9'
$locker=$movements|Where-Object SlotId -eq '688f60a1-89b0-4626-a1dd-eb270551874c'
$springNote=(ReadJson 'calls/08-note-cancel-and-reprepare.calls.json'|Where-Object Id -eq 'N15-sole-save-note').Arguments.value
$lockerCalls=ReadJson 'calls/18-A2-draft-cancel-and-prepare.calls.json'
$lockerName=($lockerCalls|Where-Object Id -eq 'L12-final-unique-name').Arguments.value
$lockerTrait=($lockerCalls|Where-Object Id -eq 'L13-final-trait-distinct').Arguments.value
$lockerNote=($lockerCalls|Where-Object Id -eq 'L15-final-movement-note').Arguments.value
Check 'S1 exact full128 note and bounded automatic audit reason' ($springNote.Length-eq128 -and $spring.Reason-ceq('Replenish S1: product 9a1b84af-94dc-4248-bd24-e986ca094a81, units 1. Observation: '+$springNote) -and $spring.Reason.Length-le256) @{NoteLength=$springNote.Length;FullReasonLength=$spring.Reason.Length}
Check 'S1 movement actor is actual Operator' ($spring.ActorId-eq($after.Local.AccountRow|Where-Object Username -eq 'neko-op').UserId)
Check 'A2 movement actor is actual Administrator' ($locker.ActorId-eq($after.Local.AccountRow|Where-Object Username -eq 'neko-adm').UserId)
Check 'A2 exact movement note distinct from exemplar trait' ($locker.Reason-ceq('Replenish A2: product 77b1eb4b-e1af-4990-92fb-d57249add3b2, units 1. Observation: '+$lockerNote) -and $exemplars[0].Name-ceq$lockerName -and $exemplars[0].Trait-ceq$lockerTrait -and $lockerNote-cne$lockerTrait -and $locker.ExemplarId-eq$exemplars[0].ExemplarId)
foreach($move in $movements){$audit=@($audits|Where-Object{$_.Kind-eq'Replenish'-and$_.OperationId-eq$move.OperationId});Check ('Movement exact actor/reason audit '+$move.MovementId) ($audit.Count-eq1 -and $audit[0].ActorId-eq$move.ActorId -and $audit[0].Reason-ceq$move.Reason);$remote=@($after.Remote.DmpMovementRow|Where-Object MovementId -eq $move.MovementId);Check ('Movement unique SQL projection '+$move.MovementId) ($remote.Count-eq1 -and $remote[0].SlotId-eq$move.SlotId -and $remote[0].Delta-eq1 -and $remote[0].Reason-ceq$move.Reason -and $remote[0].ActorId-eq$move.ActorId)}
Check 'Exactly declared ten additional outbox events' ($events.Count-eq10 -and @($events|Where-Object EventType -eq 'ConservativeReuseDeadline').Count-eq6 -and @($events|Where-Object EventType -eq 'AllocationChanged').Count-eq2 -and @($events|Where-Object EventType -eq 'StockReplenished').Count-eq2)
Check 'Exactly declared seven additional audits' ($audits.Count-eq7 -and @($audits|Where-Object Kind -eq 'Recover').Count-eq3 -and @($audits|Where-Object Kind -eq 'Allocate').Count-eq2 -and @($audits|Where-Object Kind -eq 'Replenish').Count-eq2)
foreach($slot in $before.Local.SlotRow){$current=$after.Local.SlotRow|Where-Object SlotId -eq $slot.SlotId;switch($slot.Label){
 'S1'{Check 'S1 onhand2 to3 exact revision+1' ($current.OnHand-eq3 -and $current.Revision-eq$slot.Revision+1 -and $current.ProductId-eq$slot.ProductId)}
 'S16'{Check 'S16 allocation only remains zero capacity5' ($current.OnHand-eq0 -and $current.Capacity-eq5 -and $current.ProductId-eq'9a1b84af-94dc-4248-bd24-e986ca094a81' -and $current.Revision-eq$slot.Revision+1)}
 'A2'{Check 'A2 one allocation and one placement' ($current.OnHand-eq1 -and $current.Capacity-eq1 -and $current.ProductId-eq'77b1eb4b-e1af-4990-92fb-d57249add3b2' -and $current.ExemplarId-eq$locker.ExemplarId -and $current.Revision-eq$slot.Revision+2)}
 {$_-in@('S2','S3')}{Check ('Only normal deadline fields '+$slot.Label) ($current.OnHand-eq$slot.OnHand -and $current.ProductId-eq$slot.ProductId -and $current.Capacity-eq$slot.Capacity -and $current.Enabled-eq$slot.Enabled -and $current.Revision-eq$slot.Revision+3)}
 default{Check ('Other physical slot preserved '+$slot.Label) (Same $slot $current)}
}}
$badReceipts=@();foreach($event in $after.Local.OutboxRow){$receipt=@($after.Remote.DmpInbox|Where-Object EventId -eq $event.EventId);if($receipt.Count-ne1){$badReceipts+=$event.EventId;continue};foreach($field in @('TransactionId','StreamId','StreamVersion','EventType','PayloadHash')){if($event.$field-ne$receipt[0].$field){$badReceipts+=($event.EventId+':'+$field)}}}
Check '112 delivered unique local events match112 exact SQL receipts' (@($after.Local.OutboxRow).Count-eq112 -and @($after.Remote.DmpInbox).Count-eq112 -and @($after.Local.OutboxRow.EventId|Select-Object -Unique).Count-eq112 -and @($after.Remote.DmpInbox.EventId|Select-Object -Unique).Count-eq112 -and @($after.Local.OutboxRow|Where-Object State -ne 2).Count-eq0 -and $badReceipts.Count-eq0) $badReceipts
$retainedBefore=ReadJson 'before-retained-external.json';$retainedAfter=ReadJson 'after-retained-closed-external.json'
Check 'Separate213-account fixture all selected local and remote sets unchanged' ((Same $retainedBefore.Local $retainedAfter.Local)-and(Same $retainedBefore.Remote $retainedAfter.Remote))
foreach($key in ReadJson 'before-protected-files.json'){Check ('Protected file preserved '+$key.Fixture+'/'+$key.Name) ((Get-FileHash -LiteralPath (Join-Path $key.Fixture $key.Name) -Algorithm SHA256).Hash-eq$key.SHA256)}
foreach($fixture in @('functional-history-20261128-01','functional-popup-accounts-20261128-01')){$path=Join-Path $repo ('work/fresh-demo/'+$fixture);foreach($name in @('marketplace.accdb','marketplace.accdb.writer.lock')){$stream=[IO.File]::Open((Join-Path $path $name),[IO.FileMode]::Open,[IO.FileAccess]::Read,[IO.FileShare]::None);$stream.Dispose();Check ('Exclusive file '+$fixture+'/'+$name) $true};Check ('No ACE sidecar '+$fixture) (@(Get-ChildItem -LiteralPath $path -Filter '*.laccdb').Count-eq0)}
foreach($number in 1..4){$run=Join-Path $repo ('qualification/desktop/stock-inline-restock-20261128-01/judge-final16-'+$number.ToString('00'));$cleanup=Get-Content -LiteralPath (Join-Path $run 'application-cleanup.json') -Raw|ConvertFrom-Json;$launcher=Get-Content -LiteralPath (Join-Path $run 'launcher-ownership.json') -Raw|ConvertFrom-Json;Check ('Session cleanup '+$number) ($cleanup.CleanupCompletedBeforeWatchdogShutdown-and$cleanup.PendingWorkers-eq0-and$cleanup.OpenProviderSessions-eq0-and$cleanup.ScrollChromeRegistrations-eq0) $cleanup;Check ('Normal launcher closure '+$number) ($launcher.InitialExitCode-eq0-and$launcher.FamilyClosed-and@($launcher.RemainingExactFamily).Count-eq0-and$null-eq$launcher.EmulatorPid);Check ('Lease removed '+$number) (-not(Test-Path -LiteralPath (Join-Path $run 'bridge.dpapi')))}
foreach($name in @('sql-history-closure.json','sql-retained-closure.json')){$sql=ReadJson $name;Check $name ($sql.Passed-and$sql.Sql.DatabaseState-eq'ONLINE'-and$sql.Sql.ScopedSessions-eq0-and$sql.SharedContainer-eq'running')}
$runtime=@(Get-CimInstance Win32_Process|Where-Object{$_.ExecutablePath-and$_.ExecutablePath.StartsWith($repo+'\',[StringComparison]::OrdinalIgnoreCase)}|Select-Object ProcessId,Name,ExecutablePath)
Check 'No consumer app/provider/client/server/emulator runtime' ($runtime.Count-eq0) $runtime
$result=[ordered]@{Utc=[datetime]::UtcNow.ToString('o');Passed=@($checks|Where-Object{-not$_.Passed}).Count-eq0;Checks=$checks;AdditionalCommands=4;AdditionalMovements=2;HistoryEventsBefore=102;HistoryEventsAfter=112;ExactSqlReceipts=112;RetainedReceipts=342;Runtime=$runtime;Scope='Independent actual SELECT reconciliation; four explicitly authorized commands, two movements; three ordinary f5 reopens cause six conservative deadline events and three Recover audits. No account/financial/hardware/reset/setup actions; original owner stock effects preserved.'}
ConvertTo-Json -InputObject $result -Depth 18|Set-Content -LiteralPath (Join-Path $PSScriptRoot 'final-closure.json') -Encoding utf8
[pscustomobject]@{Passed=$result.Passed;Checks=$checks.Count;Failed=@($checks|Where-Object{-not$_.Passed});Events=112;Receipts=112;Runtime=$runtime.Count}|ConvertTo-Json -Depth 8
if(-not$result.Passed){throw 'Independent closure assertion failed'}
