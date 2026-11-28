$ErrorActionPreference='Stop'
$root='C:\Users\Nekovih\dev\DungeonMarketplace'
$base=$PSScriptRoot
$fixture=Join-Path $root 'work\fresh-demo\functional-judge-catalog-20261125-01'
$publication=Join-Path $root 'work\desktop-publish\fresh-demo-delivery-20261125-12'
$packet=Join-Path $root 'qualification\desktop\organization-adoption-20261125-01\final12'
$sqlClosure='C:\Users\Nekovih\Documents\Codex\2026-11-25\dungeonmarketplace-demo-coordination\outputs\source-organization-adoption-12\coordinator-sql-closure-final.json'
function ReadJson([string]$p){Get-Content -Raw -LiteralPath $p|ConvertFrom-Json}
function Sha([string]$p){(Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash}
function Save([string]$p,$value){$value|ConvertTo-Json -Depth 25|Set-Content -LiteralPath $p -Encoding utf8}
$static=ReadJson (Join-Path $base 'final-identity\static-identity.json')
$compile=ReadJson (Join-Path $base 'compile-physical-reconciliation.json')
$reg=ReadJson (Join-Path $base 'regressions\result.json')
$query=ReadJson (Join-Path $base 'query\result.json')
$identity=ReadJson (Join-Path $base 'identity\result.json')
$resources=ReadJson (Join-Path $base 'resources\result.json')
$closed=ReadJson (Join-Path $base 'own-closure.json')
$preservation=ReadJson (Join-Path $base 'final-preservation.json')
$receipts=ReadJson (Join-Path $base 'retained-receipt-reconciliation.json')
$observer=ReadJson (Join-Path $base 'native-observer\native-observation.json')
$native=ReadJson (Join-Path $base 'native-resume\native-input-log.json')
$cleanup=ReadJson (Join-Path $base 'native-normal\application-cleanup.json')
$operations=ReadJson (Join-Path $base 'native-normal\operations-cleanup.json')
$launcher=ReadJson (Join-Path $base 'native-normal\launcher-ownership.json')
$smoke=ReadJson (Join-Path $base 'native-normal\application-smoke.json')
$baselineKeys=ReadJson (Join-Path $root 'qualification\judge-fresh-demo\catalog-followup\final10-own\initial-key-identity.json')
$keys=@(foreach($row in $baselineKeys){[pscustomobject]@{File=$row.File;Match=((Sha (Join-Path $fixture $row.File))-eq$row.Sha256)}})
$ownerManifest=ReadJson (Join-Path $packet 'evidence-manifest.json')
$ownerCheck=@(foreach($row in $ownerManifest){$p=Join-Path $packet $row.Path;[pscustomobject]@{Path=$row.Path;Match=((Get-Item -LiteralPath $p).Length-eq$row.Bytes-and(Sha $p)-eq$row.Sha256)}})
Save (Join-Path $base 'owner-evidence-final-check.json') $ownerCheck
$headers=@($reg.Result.EffectiveHttp.EffectiveTransportBoundaryRequests)
$telemetry=@($reg.Result.UnitTelemetry.Rows)
$bindingChecks=@(foreach($result in @($reg,$query,$identity,$resources)){foreach($binding in $result.Bindings){[pscustomobject]@{Mode=$result.Mode;Assembly=$binding.FullName;Match=($binding.LoadedSha256-eq$binding.DeliveredSha256-and$binding.DeliveredSha256-eq(Sha $binding.DeliveredPath))}}})
$nativeA2=@($native|Where-Object Name -eq 'native-a2-selected')[0]
$nativeA1=@($native|Where-Object Name -eq 'native-a1-selected')[0]
$nativeSelected=($nativeA2.Accessibility.tree.Contains('Compartimento A2 selecionado vazio')-and$nativeA2.Accessibility.tree.Contains('Selecionado: A2')-and$nativeA1.Accessibility.tree.Contains('Compartimento A1 selecionado vazio')-and$nativeA1.Accessibility.tree.Contains('Selecionado: A1'))
$wire=@(foreach($board in $identity.Result.Results){$writes=@($board.Calls|Where-Object Method -eq 'Write');[pscustomobject]@{Board=$board.Board;Port=$board.Port;WriteCount=$writes.Count;Hex=@($writes.Hex);IdentityOnly=if($board.Board-eq'A'){@($writes|Where-Object Hex -ne '5359532049443B').Count-eq0}else{@($writes|Where-Object{($_.Hex.Length-ne14)-or$_.Hex.Substring(8,2)-ne'12'}).Count-eq0};RepliesVerified=@($board.Responses|Where-Object{$_.Success-ne$true-or$_.Status-ne'VerifiedIdentity'}).Count-eq0;Quiet50Reads=@($board.Calls|Where-Object{$_.Method-eq'ReadAll'-and$_.QuietMs-eq50}).Count}})
$sql=ReadJson $sqlClosure
$final=[ordered]@{
    Utc=[DateTimeOffset]::UtcNow.ToString('o')
    Verdict='ACCEPTED_SCOPED_ORGANIZATION_ADOPTION_FINAL12'
    Publication=$publication
    ExeSha256=Sha (Join-Path $publication 'DungeonMarketplace.Desktop.exe')
    DesktopSha256=Sha (Join-Path $publication 'DungeonMarketplace.Desktop.dll')
    Source=$static
    EvaluatedProjects=8
    PhysicalAuthoredCs=$compile.Physical
    EvaluatedAuthoredCs=$compile.Evaluated
    CompileDifferences=@($compile.Differences).Count
    Build='Own full Release x64 solution build, zero warnings/errors; tests compiled only, no default scenario execution'
    OwnerEvidenceEntries=$ownerCheck.Count
    OwnerEvidenceMismatches=@($ownerCheck|Where-Object Match -eq $false).Count
    ActualReleaseBindingComparisons=$bindingChecks.Count
    ActualReleaseBindingMismatches=@($bindingChecks|Where-Object Match -eq $false).Count
    Telemetry=@($telemetry|Select-Object Expected,Actual,Purchase,Unit,Attempt)
    TelemetryMismatches=@($telemetry|Where-Object{$_.Expected-ne$_.Actual}).Count
    EffectiveRequests=$headers.Count
    EffectiveHeaderMismatches=@($headers|Where-Object{$_.Accept-ne'application/json'-or$_.AcceptLanguage-ne'pt-BR'}).Count
    PtBrQueryCount=@($headers|Where-Object{$_.Uri.Contains('lang=pt-BR')}).Count
    EnQueryCount=@($headers|Where-Object{$_.Uri.Contains('lang=en')}).Count
    SpellLevel1QueryCount=@($headers|Where-Object{$_.Uri.Contains('level=1')}).Count
    HeaderDependency='Actual delivered adapter with deterministic capturing transport; no new live public HTTP/import claim'
    Query=[ordered]@{Terminal=$query.Result.TerminalId;Database=$query.Result.DatabaseName;SelectedIdentity=$query.Result.SelectedIdentity;AccessPresentEqual=($query.Result.Access.Structured.ProductId-eq$query.Result.Access.Parameterized.ProductId-and$query.Result.Access.Structured.ProductId-eq$query.Result.SelectedIdentity.ProductId);SqlPresentEqual=($query.Result.SqlServer.Structured.ProductId-eq$query.Result.SqlServer.Parameterized.ProductId-and$query.Result.SqlServer.Structured.ProductId-eq$query.Result.SelectedIdentity.ProductId);AccessAbsent=$query.Result.Access.AbsentStructuredCount;SqlAbsent=$query.Result.SqlServer.AbsentStructuredCount;Dml=$query.Result.Dml;Adoption='Experiment only; no normal application read migrated'}
    IdentityWire=$wire
    TotalIdentityTx=($wire|Measure-Object WriteCount -Sum).Sum
    ActuationTx=$identity.Result.ActuationTx
    EngineAdoption='Experiment-only identification using exact owned release emulator and actual COM; no dispense migration or lost/late-ACK qualification'
    Native=[ordered]@{SameOriginalPid=32952;SameHwnd=29560682;OwnA2ThenA1Selected=$nativeSelected;CellCount=@([regex]::Matches($nativeA1.Accessibility.tree,'button Compartimento [A-E][1-5]')).Count;Input='Actual native indexed control clicks, normal DevOFF, empty cells on own retained87a8 fixture';MaximizedResume=@($native|Where-Object Name -eq 'native-a1-selected')[0].Accessibility.tree.Contains('button Restore');OriginalFirstShows=$observer.FirstShowByProcess;OriginalObserverUtc=$observer.Utc;OriginalMaxOne=$observer.MaximumOnePrimaryObserved;OriginalMaxVisible=$observer.Snapshot.MaximumVisiblePrimaryWindows;OriginalSamples=$observer.Snapshot.SampleCount;OriginalIdentityResolutionFailures=$observer.Snapshot.IdentityResolutionFailures;ObserverLimit='Original bounded15-minute sampled/event scope only; it ended before the resumed native choices and does not prove all six hours. No new first SHOW is claimed.'}
    TypedCommandAdoption='Normal Locker production path: one RelayCommand<SlotSnapshot> for25cells; own native valid choices, source guards, separately reviewed owner programmatic invalid/stale/inactive checks'
    LocalSelectedColumnsets=@($preservation|Where-Object Side -eq 'Local').Count
    RemoteSelectedColumnsets=@($preservation|Where-Object Side -eq 'Remote').Count
    PreservationMismatches=@($preservation|Where-Object Equal -eq $false).Count
    PreservationLimit='14 local and10 remote selected SELECT columnsets, not complete table/column equivalence'
    LocalEvents=$receipts.LocalEvents
    RemoteReceipts=$receipts.RemoteReceipts
    ReceiptMismatches=$receipts.MismatchCount
    KeyChecks=$keys
    SmokePassed=$smoke.Passed
    AppCleanup=$cleanup
    OperationsCleanup=$operations
    LauncherExitCode=$launcher.InitialExitCode
    FamilyClosed=$launcher.FamilyClosed
    OwnClosure=$closed
    CoordinatorSqlClosure=$sqlClosure
    CoordinatorSqlClosureSha256=Sha $sqlClosure
    CoordinatorClosure=$sql
    PriorGuard='Helper-reported user-input guard only; not evidence a human interacted. User explicitly resumed and stated they had been asleep. Original partial checkpoint remains unchanged.'
    OpenMaterialProductFailures=@()
    NoFurtherRuntime='All app/provider/emulator/native actions completed; evidence-only writes remain'
}
Save (Join-Path $base 'final-verification.json') $final
Save (Join-Path $base 'actual-release-binding-check.json') $bindingChecks
([pscustomobject]$final)|Select-Object Verdict,DesktopSha256,PhysicalAuthoredCs,EvaluatedAuthoredCs,OwnerEvidenceMismatches,ActualReleaseBindingMismatches,EffectiveRequests,EffectiveHeaderMismatches,TelemetryMismatches,TotalIdentityTx,ActuationTx,LocalSelectedColumnsets,RemoteSelectedColumnsets,PreservationMismatches,LocalEvents,RemoteReceipts,ReceiptMismatches,FamilyClosed|ConvertTo-Json -Depth 5
if(!$nativeSelected-or$final.TelemetryMismatches-or$final.EffectiveHeaderMismatches-or$final.ActualReleaseBindingMismatches-or$final.PreservationMismatches-or$final.ReceiptMismatches-or!$launcher.FamilyClosed-or$closed.RemainingRuntime.Count-or!$sql.Passed){throw 'Final evidence gate failed'}
