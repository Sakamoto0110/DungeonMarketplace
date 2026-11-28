$ErrorActionPreference='Stop'
$base=$PSScriptRoot
function Sha([string]$p){(Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash}
function Save([string]$p,$x){$x|ConvertTo-Json -Depth 25|Set-Content -LiteralPath $p -Encoding utf8}
$matrix=Get-Content -Raw -LiteralPath (Join-Path $base 'disposition10.json')|ConvertFrom-Json
$verification=Get-Content -Raw -LiteralPath (Join-Path $base 'final-verification.json')|ConvertFrom-Json
if(@($matrix.Rows).Count-ne10-or@($matrix.Rows.Id|Sort-Object -Unique).Count-ne10-or@($matrix.Rows|Where-Object Status -ne 'PASS').Count){throw 'Disposition matrix incomplete'}
if(!$verification.Native.OwnA2ThenA1Selected-or!$verification.FamilyClosed-or$verification.PreservationMismatches-or$verification.ReceiptMismatches-or!$verification.CoordinatorClosure.Passed){throw 'Acceptance gate incomplete'}
if((Sha $verification.CoordinatorSqlClosure)-ne$verification.CoordinatorSqlClosureSha256){throw 'Coordinator closure identity changed'}
$excluded=@('evidence-manifest.json','report-identity.json','seal-verification.json')
$entries=@(Get-ChildItem -LiteralPath $base -Recurse -File|ForEach-Object{
    $relative=[IO.Path]::GetRelativePath($base,$_.FullName).Replace('\','/')
    if($relative-notin$excluded-and$relative-notmatch'(^|/)(bin|obj)/'){
        [ordered]@{Path=$relative;Bytes=$_.Length;Sha256=Sha $_.FullName}
    }
}|Sort-Object Path)
Save (Join-Path $base 'evidence-manifest.json') ([ordered]@{Utc=[DateTimeOffset]::UtcNow.ToString('o');Root=$base;Scope='Independent final12 own evidence. Three seal/identity files and generated bin/obj excluded to avoid recursive identity. Original interrupted checkpoint preserved.';Files=$entries})
$identity=[ordered]@{
    Utc=[DateTimeOffset]::UtcNow.ToString('o')
    Verdict=$matrix.Verdict
    BoundedDispositions=10
    Pass=10
    OpenMaterialProductFailures=@($matrix.OpenMaterialProductFailures).Count
    ReportSha256=Sha (Join-Path $base 'independent-review.md')
    MatrixSha256=Sha (Join-Path $base 'disposition10.json')
    VerificationSha256=Sha (Join-Path $base 'final-verification.json')
    EvidenceEntries=$entries.Count
    EvidenceManifestSha256=Sha (Join-Path $base 'evidence-manifest.json')
    SourceManifestSha256=$verification.Source.SourceManifestSha256
    OutputManifestSha256=$verification.Source.OutputManifestSha256
    SourceArchiveSha256=$verification.Source.ArchiveSha256
    MoveLedgerSha256=$verification.Source.LedgerSha256
    DesktopDllSha256=$verification.DesktopSha256
    CoordinatorSqlClosure=$verification.CoordinatorSqlClosure
    CoordinatorSqlClosureSha256=$verification.CoordinatorSqlClosureSha256
    OriginalInterruptedCheckpointSha256=Sha (Join-Path $base 'runtime-blocked-checkpoint.md')
    ApiDisposition=[ordered]@{UnitTelemetry='Corrected production observer';CatalogHttp='Corrected production typed adapter';RelayCommandT='Normal Locker production command';QueryBuilder='Experiment only';HardwareEngine='Identification experiment only';IHardwareProtocol='Identification experiment only'}
    OwnNative='Same original normal DevOFF app; native A2 then A1, normal Close'
    LocalSelectedColumnsets=14
    RemoteSelectedColumnsets=10
    RetainedReceiptIdentities='11/11 unchanged existing receipts, state2'
    IdentityTx=4
    ActuationTx=0
    RemainingRuntime=@($verification.OwnClosure.RemainingRuntime).Count
}
Save (Join-Path $base 'report-identity.json') $identity
$mismatches=@($entries|ForEach-Object{$p=Join-Path $base $_.Path;if(!(Test-Path -LiteralPath $p)-or(Get-Item -LiteralPath $p).Length-ne$_.Bytes-or(Sha $p)-ne$_.Sha256){$_.Path}})
$seal=[ordered]@{Utc=[DateTimeOffset]::UtcNow.ToString('o');Entries=$entries.Count;Mismatches=$mismatches.Count;Paths=$mismatches;ReportIdentitySha256=Sha (Join-Path $base 'report-identity.json');Passed=($mismatches.Count-eq0)}
Save (Join-Path $base 'seal-verification.json') $seal
if($mismatches.Count){throw 'Own seal mismatch'}
$identity|ConvertTo-Json -Depth 8
$seal|ConvertTo-Json -Depth 8
