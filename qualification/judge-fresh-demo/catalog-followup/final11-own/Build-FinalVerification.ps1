$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$project='C:\Users\Nekovih\dev\DungeonMarketplace'
$packet=Join-Path $project 'qualification\desktop\catalog-stock-followup-20261125-01\final11'
$publication=Join-Path $project 'work\desktop-publish\fresh-demo-delivery-20261125-11'
$data=Join-Path $project 'work\fresh-demo\functional-judge-catalog-20261125-01'
function Json([string]$Path){Get-Content -LiteralPath $Path -Raw|ConvertFrom-Json}
function Manifest([string]$Path,[string]$Base){@(Json $Path|ForEach-Object{$file=Get-Item -LiteralPath (Join-Path $Base $_.Path);$hash=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash;[pscustomobject]@{Path=$_.Path;Hash=$hash;Match=($hash -eq $_.Sha256 -and $file.Length -eq $_.Bytes)}})}
$source=Manifest (Join-Path $packet 'source-manifest.json') $project
$output=Manifest (Join-Path $packet 'output-manifest.json') $publication
$ownerEvidence=Manifest (Join-Path $packet 'evidence-manifest.json') $project
$priorEvidence=@(Json (Join-Path $packet 'prior-evidence-roots.json')|ForEach-Object{[pscustomobject]@{Path=$_.Path;Match=((Get-FileHash -LiteralPath (Join-Path $project $_.Path) -Algorithm SHA256).Hash -eq $_.Sha256)}})
$zip=[IO.Compression.ZipFile]::OpenRead((Join-Path $packet 'reviewed-source.zip'));$zipHashes=@{}
try{$archive=@(Json (Join-Path $packet 'source-manifest.json')|ForEach-Object{$expected=$_;$entry=@($zip.Entries|Where-Object{$_.FullName.Replace('/','\') -eq $expected.Path});if($entry.Count -ne 1){throw 'Archive entry identity'};$stream=$entry[0].Open();try{$hash=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream))}finally{$stream.Dispose()};$zipHashes[$expected.Path]=$hash;[pscustomobject]@{Path=$expected.Path;Hash=$hash;Match=($hash -eq $expected.Sha256 -and $entry[0].Length -eq $expected.Bytes)}})}finally{$zip.Dispose()}
$oldPacket=Join-Path $project 'qualification\desktop\catalog-stock-followup-20261125-01\final10'
$oldZip=[IO.Compression.ZipFile]::OpenRead((Join-Path $oldPacket 'reviewed-source.zip'))
try{$binding=@(Json (Join-Path $packet 'unchanged-input-binding.json')|ForEach-Object{
    $item=$_
    if($item.Path.EndsWith('.dll')){$old=(Get-FileHash -LiteralPath (Join-Path (Join-Path $project 'work\desktop-publish\fresh-demo-delivery-20261125-10') $item.Path) -Algorithm SHA256).Hash;$new=(Get-FileHash -LiteralPath (Join-Path $publication $item.Path) -Algorithm SHA256).Hash}
    else{$entry=@($oldZip.Entries|Where-Object{$_.FullName.Replace('/','\') -eq $item.Path});if($entry.Count -ne 1){throw 'Old archive identity'};$stream=$entry[0].Open();try{$old=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream))}finally{$stream.Dispose()};$new=$zipHashes[$item.Path]}
    [pscustomobject]@{Path=$item.Path;OldHash=$old;FinalHash=$new;Match=($old -eq $new -and $old -eq $item.Previous -and $new -eq $item.Current)}
})}finally{$oldZip.Dispose()}
foreach($name in @('source','output','archive','ownerEvidence','priorEvidence','binding')){$rows=Get-Variable -Name $name -ValueOnly;$rows|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $root ($name+'-verification.json')) -Encoding utf8;if(@($rows|Where-Object Match -eq $false).Count){throw "Identity mismatch in $name"}}
$before=Json (Join-Path $root 'after-native-sync-before-reopen.json')
$after=Json (Join-Path $root 'after-native-reopen-final.json')
$reopen=@($before.Local.PSObject.Properties|ForEach-Object{$name=$_.Name;[pscustomobject]@{Table=$name;Rows=@($_.Value).Count;Equal=(($_.Value|ConvertTo-Json -Depth 15 -Compress) -eq ($after.Local.$name|ConvertTo-Json -Depth 15 -Compress))}})
$remote=@{};foreach($row in $after.Remote.DmpInbox){$remote[$row.EventId]=$row}
$receipts=@($after.Local.OutboxRow|ForEach-Object{$row=$_;$r=$remote[$row.EventId];$match=$null -ne $r;foreach($field in @('EventId','TransactionId','StreamId','StreamVersion','PayloadHash','EventType')){$match=$match -and $row.$field -eq $r.$field};[pscustomobject]@{EventId=$row.EventId;State=$row.State;Match=$match}})
$receipts|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $root 'receipt-reconciliation.json') -Encoding utf8
$identities=@($after.Local.ProductRow|ForEach-Object{$p=$_;$replica=@($after.Remote.DmpProductRow|Where-Object ProductId -eq $p.ProductId);$master=@($after.Remote.DmpCatalogMaster|Where-Object SourceKey -eq $p.SourceKey);$match=$replica.Count -eq 1 -and $master.Count -eq 1;foreach($field in @('ProductId','SourceKey','Provider','Ruleset','Collection','ResourceIndex','Name','Approved','Price')){$match=$match -and $p.$field -eq $replica[0].$field};foreach($field in @('ProductId','SourceKey','Provider','Ruleset','Collection','ResourceIndex','Name')){$match=$match -and $p.$field -eq $master[0].$field};[pscustomobject]@{ProductId=$p.ProductId;SourceKey=$p.SourceKey;Name=$p.Name;Approved=$p.Approved;Price=$p.Price;ReplicaCount=$replica.Count;MasterCount=$master.Count;Match=$match}})
$s4=@($after.Local.SlotRow|Where-Object Label -eq 'S4')[0]
$sqlS4=@($after.Remote.DmpSlotRow|Where-Object SlotId -eq $s4.SlotId)[0]
$localSupplement=Json (Join-Path $root 'local-s4-assignment-selectonly.json')
$localS4=$localSupplement.Rows[0]
$localAssignmentMatch=$localSupplement.ConnectionClosed -and $localSupplement.Rows.Count -eq 1
foreach($field in @('SlotId','Kind','BoardId','Address','Label','ProductId','ExemplarId','Capacity','OnHand','Enabled','PendingDisable','Revision','BusyUntilUtc')){$localAssignmentMatch=$localAssignmentMatch -and $localS4.$field -eq $sqlS4.$field}
$allocation=Json (Join-Path $root 's4-allocated-before-replenish.json')
$import=Json (Join-Path $root 'target-imported-zero-stock.json')
$denials=Json (Join-Path $root 'after-empty-validation.json')
$initialKeys=Json (Join-Path $project 'qualification\judge-fresh-demo\catalog-followup\final10-own\initial-key-identity.json')
$keys=@($initialKeys|ForEach-Object{[pscustomobject]@{File=$_.File;Match=((Get-FileHash -LiteralPath (Join-Path $data $_.File) -Algorithm SHA256).Hash -eq $_.Sha256)}})
$locks=@('marketplace.accdb','marketplace.accdb.writer.lock')|ForEach-Object{$stream=[IO.File]::Open((Join-Path $data $_),[IO.FileMode]::Open,[IO.FileAccess]::Read,[IO.FileShare]::None);$stream.Dispose();[pscustomobject]@{File=$_;ExclusiveRead=$true}}
$observer=Json (Join-Path $root 'native-observer\native-observation.json')
$lanes=@('native-normal','native-reopen')|ForEach-Object{$lane=$_;$ownership=Json (Join-Path $root "$lane\launcher-ownership.json");$cleanup=Json (Join-Path $root "$lane\application-cleanup.json");$wire=@(Json (Join-Path $root "$lane\serial-lifecycle.json"));[pscustomobject]@{Lane=$lane;Pid=$ownership.InitialPid;ExitCode=$ownership.InitialExitCode;HostPids=$ownership.ObservedHostPids;FamilyClosed=$ownership.FamilyClosed;EmulatorPid=$ownership.EmulatorPid;Remaining=$ownership.RemainingExactFamily;Workers=$cleanup.PendingWorkers;Providers=$cleanup.OpenProviderSessions;SerialObservations=$wire.Count}}
$closure='C:\Users\Nekovih\Documents\Codex\2026-11-25\dungeonmarketplace-demo-coordination\outputs\catalog-stock-01\coordinator-sql-closure-final.json'
$summary=[ordered]@{
 Utc=[DateTimeOffset]::UtcNow;Publication=$publication;Terminal=$after.TerminalId;Database=$after.DatabaseName
 SourceEntries=$source.Count;SourceMismatches=@($source|Where-Object Match -eq $false).Count;OutputEntries=$output.Count;OutputMismatches=@($output|Where-Object Match -eq $false).Count;ArchiveEntries=$archive.Count;ArchiveMismatches=@($archive|Where-Object Match -eq $false).Count;ReviewedOwnerEvidenceEntries=$ownerEvidence.Count;OwnerEvidenceMismatches=@($ownerEvidence|Where-Object Match -eq $false).Count;Bindings=$binding.Count;BindingMismatches=@($binding|Where-Object Match -eq $false).Count
 ProductIdentities=$identities;ProductIdentityMismatches=@($identities|Where-Object Match -eq $false).Count
 TargetAtImport=@($import.Local.ProductRow|Where-Object ResourceIndex -eq 'rope-silk-50-feet');ImportStockMovements=@($import.Local.MovementRow).Count
 NoTargetValidation=[ordered]@{Products=@($denials.Local.ProductRow).Count;Movements=@($denials.Local.MovementRow).Count;Ledger=@($denials.Local.LedgerRow).Count}
 BeforeReplenish=[ordered]@{S4=@($allocation.Local.SlotRow|Where-Object Label -eq 'S4');MovementCount=@($allocation.Local.MovementRow).Count;SlotCount=@($allocation.Local.SlotRow).Count}
 FinalS4LocalSelectedColumns=$s4;SupplementalLocalS4=$localS4;SupplementalLocalAssignmentMatchesSql=$localAssignmentMatch;FinalS4Sql=$sqlS4;FinalMovementRows=$after.Local.MovementRow;FinalSlots=@($after.Local.SlotRow).Count;PositiveStockSlots=@($after.Local.SlotRow|Where-Object OnHand -gt 0).Count
 Ledger=@($after.Local.LedgerRow).Count;Purchases=@($after.Local.PurchaseRow).Count;Units=@($after.Local.UnitRow).Count;Holds=@($after.Local.HoldRow).Count;Attempts=@($after.Local.AttemptRow).Count;Exemplars=@($after.Local.ExemplarRow).Count
 ReopenSelectedColumnsets=$reopen;ReopenSelectedColumnsetCount=$reopen.Count;ReopenSelectedColumnsetMismatches=@($reopen|Where-Object Equal -eq $false).Count;ReopenScope='Equality of14explicitSELECTcolumnsets only, not full-table equivalence; localS4assignment/capacity supplied by a separate final SELECT-only supplement'
 LocalEvents=@($after.Local.OutboxRow).Count;RemoteEvents=@($after.Remote.DmpInbox).Count;DistinctLocalIds=@($after.Local.OutboxRow.EventId|Sort-Object -Unique).Count;DistinctRemoteIds=@($after.Remote.DmpInbox.EventId|Sort-Object -Unique).Count;ReceiptMismatches=@($receipts|Where-Object Match -eq $false).Count;AllAcknowledged=(@($receipts|Where-Object State -ne 2).Count -eq 0)
 Keys=$keys;Lanes=$lanes;NativeObserver=[ordered]@{FirstShows=$observer.FirstShowByProcess;MaxPrimary=$observer.Snapshot.MaximumVisiblePrimaryWindows;Samples=$observer.Snapshot.SampleCount;IdentityResolutionFailures=$observer.Snapshot.IdentityResolutionFailures;Limit=$observer.ObservationLimit};ExclusiveLocks=$locks;SidecarExists=(Test-Path -LiteralPath (Join-Path $data 'marketplace.laccdb'));RemainingRuntime=@(Get-CimInstance Win32_Process|Where-Object{$_.Name -in @('DungeonMarketplace.Desktop.exe','NekoLib.Watchdog.Host.exe','NekoPcbEmulator.App.exe')}|Select-Object ProcessId,Name,ExecutablePath)
 CoordinatorSqlClosure=$closure;CoordinatorClosureSha256=(Get-FileHash -LiteralPath $closure -Algorithm SHA256).Hash;ClosureBasis='Separately attributed independent coordinator SELECT-only after judge runtime closed; shared server preserved'
}
$summary|ConvertTo-Json -Depth 25|Set-Content -LiteralPath (Join-Path $root 'final-verification.json') -Encoding utf8
[pscustomobject]$summary|Select-Object SourceEntries,SourceMismatches,OutputEntries,OutputMismatches,ArchiveEntries,ArchiveMismatches,ReviewedOwnerEvidenceEntries,OwnerEvidenceMismatches,Bindings,BindingMismatches,ProductIdentityMismatches,SupplementalLocalAssignmentMatchesSql,FinalSlots,ReopenSelectedColumnsetCount,ReopenSelectedColumnsetMismatches,LocalEvents,RemoteEvents,ReceiptMismatches,AllAcknowledged
