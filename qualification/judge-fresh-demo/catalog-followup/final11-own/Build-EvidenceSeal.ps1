$ErrorActionPreference = 'Stop'
$base = $PSScriptRoot
$projectRoot = 'C:\Users\Nekovih\dev\DungeonMarketplace'
$publication = Join-Path $projectRoot 'work\desktop-publish\fresh-demo-delivery-20261125-11'
$closure = 'C:\Users\Nekovih\Documents\Codex\2026-11-25\dungeonmarketplace-demo-coordination\outputs\catalog-stock-01\coordinator-sql-closure-final.json'
function Get-Sha([string] $path) { (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash }
function Save-Json([string] $path, $value) { $value | ConvertTo-Json -Depth 25 | Set-Content -LiteralPath $path -Encoding utf8 }
$matrix = Get-Content -Raw -LiteralPath (Join-Path $base 'disposition8.json') | ConvertFrom-Json
$verification = Get-Content -Raw -LiteralPath (Join-Path $base 'final-verification.json') | ConvertFrom-Json
if (@($matrix.Rows).Count -ne 8 -or @($matrix.Rows.Id | Sort-Object -Unique).Count -ne 8 -or @($matrix.Rows | Where-Object Status -ne 'PASS').Count -ne 0) { throw 'Unexpected disposition matrix' }
if ($verification.ReopenSelectedColumnsetCount -ne 14 -or $verification.ReceiptMismatches -ne 0 -or !$verification.SupplementalLocalAssignmentMatchesSql) { throw 'Verification facts are incomplete' }
if ((Get-Sha $closure) -ne $verification.CoordinatorClosureSha256) { throw 'Coordinator closure changed after final verification' }
$helperDir = Join-Path $base 'local-select-helper'
$helperDll = Get-ChildItem -LiteralPath (Join-Path $helperDir 'bin') -Filter 'LocalAssignmentSelect.dll' -File -Recurse | Where-Object FullName -NotMatch '\\ref(int)?\\' | Select-Object -First 1
if (!$helperDll) { throw 'Judge SELECT helper output is missing' }
$helperIdentity = [ordered]@{
    Scope = 'Evidence-only read-only ACE helper; no product source or binary modified. Generated bin/obj files are excluded from the own evidence manifest.'
    Sources = @('LocalAssignmentSelect.csproj','Program.cs' | ForEach-Object { $p = Join-Path $helperDir $_; [ordered]@{ Path = $_; Sha256 = Get-Sha $p } })
    CompiledOutput = [ordered]@{ Path = [IO.Path]::GetRelativePath($base,$helperDll.FullName).Replace('\','/'); Sha256 = Get-Sha $helperDll.FullName }
    ReleaseOleDb = [ordered]@{ Path = 'System.Data.OleDb.dll'; Sha256 = Get-Sha (Join-Path $publication 'System.Data.OleDb.dll') }
}
Save-Json (Join-Path $base 'local-select-helper-identity.json') $helperIdentity
$excluded = @('evidence-manifest.json','report-identity.json','seal-verification.json')
$entries = @(Get-ChildItem -LiteralPath $base -File -Recurse | ForEach-Object {
    $relative = [IO.Path]::GetRelativePath($base,$_.FullName).Replace('\','/')
    if ($relative -notmatch '(^|/)(bin|obj)/' -and $relative -notin $excluded) {
        [ordered]@{ Path = $relative; Size = $_.Length; Sha256 = Get-Sha $_.FullName }
    }
} | Sort-Object Path)
$manifest = [ordered]@{ Utc = [DateTimeOffset]::UtcNow.ToString('o'); Root = $base; Scope = 'Own final11 evidence; generated helper bin/obj and three seal/identity files excluded to avoid recursive identity'; Files = $entries }
Save-Json (Join-Path $base 'evidence-manifest.json') $manifest
$identity = [ordered]@{
    Utc = [DateTimeOffset]::UtcNow.ToString('o')
    Verdict = $matrix.Verdict
    Dispositions = 8
    BoundedPass = 8
    OpenMaterialFailures = @($matrix.OpenMaterialFailures).Count
    ReportSha256 = Get-Sha (Join-Path $base 'independent-review.md')
    MatrixSha256 = Get-Sha (Join-Path $base 'disposition8.json')
    VerificationSha256 = Get-Sha (Join-Path $base 'final-verification.json')
    EvidenceManifestSha256 = Get-Sha (Join-Path $base 'evidence-manifest.json')
    EvidenceEntries = $entries.Count
    ExactDesktopExeSha256 = Get-Sha (Join-Path $publication 'DungeonMarketplace.Desktop.exe')
    ExactDesktopDllSha256 = Get-Sha (Join-Path $publication 'DungeonMarketplace.Desktop.dll')
    LocalEvents = $verification.LocalEvents
    RemoteDistinctReceipts = $verification.DistinctRemoteIds
    ReceiptMismatches = $verification.ReceiptMismatches
    ReopenSelectedColumnsets = 14
    SupplementalLocalAssignmentSha256 = Get-Sha (Join-Path $base 'local-s4-assignment-selectonly.json')
    CoordinatorSqlClosure = $closure
    CoordinatorSqlClosureSha256 = Get-Sha $closure
    PriorHeld10ReportSha256 = Get-Sha (Join-Path $projectRoot 'qualification\judge-fresh-demo\catalog-followup\final10-own\stopped-review.md')
    PriorAccepted09ReportSha256 = Get-Sha (Join-Path $projectRoot 'qualification\judge-fresh-demo\operator-followup\final09-own\independent-review.md')
    PriorAccepted02ReportSha256 = Get-Sha (Join-Path $projectRoot 'qualification\judge-fresh-demo\final-runtime-01\independent-review.md')
}
Save-Json (Join-Path $base 'report-identity.json') $identity
$errorsFound = @($entries | ForEach-Object {
    $p = Join-Path $base $_.Path
    if (!(Test-Path -LiteralPath $p) -or (Get-Item -LiteralPath $p).Length -ne $_.Size -or (Get-Sha $p) -ne $_.Sha256) { $_.Path }
})
$sealVerification = [ordered]@{ Utc = [DateTimeOffset]::UtcNow.ToString('o'); Entries = $entries.Count; Mismatches = $errorsFound.Count; Paths = $errorsFound; ReportIdentitySha256 = Get-Sha (Join-Path $base 'report-identity.json'); Passed = ($errorsFound.Count -eq 0) }
Save-Json (Join-Path $base 'seal-verification.json') $sealVerification
if ($errorsFound.Count) { throw 'Own evidence seal has mismatches' }
$identity | ConvertTo-Json -Depth 6
$sealVerification | ConvertTo-Json -Depth 6
