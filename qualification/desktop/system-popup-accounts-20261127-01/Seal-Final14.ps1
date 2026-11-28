$ErrorActionPreference = 'Stop'
$repository = 'C:\Users\Nekovih\dev\DungeonMarketplace'
$runRoot = Join-Path $repository 'qualification\desktop\system-popup-accounts-20261127-01'
$packet = Join-Path $runRoot 'final14'
$publication = Join-Path $repository 'work\desktop-publish\fresh-demo-delivery-20261127-14'
$fixture = Join-Path $repository 'work\fresh-demo\functional-popup-accounts-20261128-01'
if (Test-Path -LiteralPath $packet) { throw 'Never overwrite an existing frozen packet.' }
$runtime = @(Get-CimInstance Win32_Process | Where-Object { $_.ExecutablePath -like ($repository + '\*') -and $_.Name -match 'DungeonMarketplace|NekoPcbEmulator|Host' })
if ($runtime.Count) { throw 'Project runtime must close before handoff.' }
$ui = Get-Content -LiteralPath (Join-Path $runRoot 'owner-ui14-run04\scenario-results.json') -Raw | ConvertFrom-Json
$reopen = Get-Content -LiteralPath (Join-Path $runRoot 'owner-reopen14-final\scenario-results.json') -Raw | ConvertFrom-Json
$effects = Get-Content -LiteralPath (Join-Path $runRoot 'expected-ui14-effects-and-sql.json') -Raw | ConvertFrom-Json
$copy = Get-Content -LiteralPath (Join-Path $runRoot 'final14-tested-publication-binding.json') -Raw | ConvertFrom-Json
if (-not $ui.Passed -or $ui.Steps.Count -ne 64 -or -not $reopen.Passed -or $reopen.Steps.Count -ne 7 -or -not $effects.Passed -or -not $copy.Passed) { throw 'Required own validation is incomplete.' }
New-Item -ItemType Directory -Path $packet | Out-Null
function File-Identity([string]$path, [string]$relative) {
    $file = Get-Item -LiteralPath $path
    [ordered]@{ Path = $relative.Replace('\','/'); Bytes = $file.Length; Sha256 = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash }
}
function Save-Json([string]$name, $value) { $value | ConvertTo-Json -Depth 20 | Set-Content -LiteralPath (Join-Path $packet $name) -Encoding utf8 }
$oldPacket = Join-Path $repository 'qualification\desktop\system-navigation-20261127-01\final13'
$oldSources = @(Get-Content -LiteralPath (Join-Path $oldPacket 'source-manifest.json') -Raw | ConvertFrom-Json)
$authored = @(Get-ChildItem -LiteralPath (Join-Path $repository 'src'),(Join-Path $repository 'tests'),(Join-Path $repository 'tools') -File -Recurse | Where-Object { $_.Extension -in @('.cs','.csproj','.xaml') -and $_.FullName -notmatch '\\(bin|obj)\\' } | ForEach-Object { $_.FullName.Substring($repository.Length + 1).Replace('\','/') })
$sourcePaths = @((@($oldSources.Path) + $authored) | ForEach-Object { $_.Replace('\','/') } | Where-Object { Test-Path -LiteralPath (Join-Path $repository $_) -PathType Leaf } | Sort-Object -Unique)
$sources = @($sourcePaths | ForEach-Object { File-Identity (Join-Path $repository $_) $_ })
$outputs = @(Get-ChildItem -LiteralPath $publication -File -Recurse | Sort-Object FullName | ForEach-Object { File-Identity $_.FullName $_.FullName.Substring($publication.Length + 1) })
foreach ($output in $outputs) { $tested = $copy.Rows | Where-Object Path -eq $output.Path; if (-not $tested -or $tested.AfterSha256 -ne $output.Sha256 -or $tested.Bytes -ne $output.Bytes) { throw "Final publication differs: $($output.Path)" } }
if ($outputs.Count -ne 76) { throw 'Unexpected publication count.' }
Save-Json 'source-manifest.json' $sources
Save-Json 'output-manifest.json' $outputs
$sourceDelta = @($sources | ForEach-Object {
    $row = $_; $old = $oldSources | Where-Object { $_.Path.Replace('\','/') -eq $row.Path }
    [ordered]@{ Path = $row.Path; Change = if (-not $old) { 'Added' } elseif ($old.Sha256 -ne $row.Sha256) { 'Changed' } else { 'Unchanged' }; BeforeSha256 = $old.Sha256; AfterSha256 = $row.Sha256 }
})
$removed = @($oldSources | Where-Object { $_.Path.Replace('\','/') -notin $sourcePaths } | ForEach-Object { [ordered]@{ Path = $_.Path; Change = 'Removed'; BeforeSha256 = $_.Sha256; AfterSha256 = $null } })
Save-Json 'source-delta-from13.json' @($sourceDelta + $removed)
$oldOutputs = @(Get-Content -LiteralPath (Join-Path $oldPacket 'output-manifest.json') -Raw | ConvertFrom-Json)
Save-Json 'output-delta-from13.json' @($outputs | ForEach-Object {
    $row = $_; $old = $oldOutputs | Where-Object { $_.Path.Replace('\','/') -eq $row.Path }
    [ordered]@{ Path = $row.Path; Equal = $old.Sha256 -eq $row.Sha256; BeforeSha256 = $old.Sha256; AfterSha256 = $row.Sha256 }
})
$archive = [IO.Compression.ZipFile]::Open((Join-Path $packet 'reviewed-source.zip'), [IO.Compression.ZipArchiveMode]::Create)
try { foreach ($row in $sources) { [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, (Join-Path $repository $row.Path), $row.Path, [IO.Compression.CompressionLevel]::NoCompression) } } finally { $archive.Dispose() }
$sources | Where-Object { $_.Path -match '^(src|tests|tools)/' } | ForEach-Object { $_.Path } | Set-Content -LiteralPath (Join-Path $packet 'source-tree.txt') -Encoding utf8
$exclusive = @()
foreach ($name in @('marketplace.accdb','marketplace.accdb.writer.lock')) {
    $handle = [IO.File]::Open((Join-Path $fixture $name), [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::None)
    $handle.Dispose(); $exclusive += $name
}
$before = Get-Content -LiteralPath (Join-Path $runRoot 'before-ui14-external.json') -Raw | ConvertFrom-Json
$protected = @(Get-ChildItem -LiteralPath $fixture -Filter '*.dpapi' -File | ForEach-Object { File-Identity $_.FullName $_.Name })
Save-Json 'runtime-handoff.json' ([ordered]@{ Utc = [DateTimeOffset]::UtcNow.ToString('o'); Publication = $publication; Fixture = $fixture; TerminalId = $before.TerminalId; DatabaseName = $before.DatabaseName; Runtime = @(); Scope = 'Project-scoped executable paths; unrelated Host processes outside DungeonMarketplace are not controlled.'; ExclusiveReadableFiles = $exclusive; AccessSidecarAbsent = -not (Test-Path -LiteralPath (Join-Path $fixture 'marketplace.laccdb')); ProtectedFileIdentitiesAtHandoff = $protected; CustomerUsername = 'popup-customer'; CredentialRoute = 'DesktopCampaign.Credential: fixture/synthetic-account.dpapi; decrypt only in memory, never print or persist plaintext. Existing documented staff-seed route unchanged.'; Setup = 'Already performed once, resumed without reset. 212 accounts, 3 ledger entries, 250 converged receipts. Never Initialize or replay setup/full popup account-creation campaign.'; NormalLaunch = 'tools/start-fresh-demo.ps1 defaults to final14; use explicit DataDirectory fixture, no Initialize and no DevelopmentTools.'; RuntimeOwnership = 'Owner releases all runtime. Root controls transfer; owner starts no app/provider/probe after freeze.'; LastCleanup = [ordered]@{ Ui = 'owner-ui14-run04/application-cleanup.json'; Reopen = 'owner-reopen14-final/application-cleanup.json'; PendingWorkers = 0; OpenProviderSessions = 0; ScrollChromeRegistrations = 0 } })
Copy-Item -LiteralPath (Join-Path $runRoot 'final14-tested-publication-binding.json') -Destination (Join-Path $packet 'tested-publication-binding.json')
Copy-Item -LiteralPath (Join-Path $runRoot 'expected-ui14-effects-and-sql.json') -Destination (Join-Path $packet 'expected-ui-effects-and-sql.json')
$testDirectory = Join-Path $repository 'tests\DungeonMarketplace.Core.Data.Tests\bin\Release\net9.0-windows\win-x64'
$testFiles = @('DungeonMarketplace.Core.Data.Tests.dll','DungeonMarketplace.Core.dll','DungeonMarketplace.Persistence.dll','DungeonMarketplace.Integrations.dll')
$testBindings = @($testFiles | ForEach-Object { File-Identity (Join-Path $testDirectory $_) $_ })
$relevantSources = @($sources | Where-Object { $_.Path -match '^src/DungeonMarketplace\.(Core|Persistence)/|^tests/DungeonMarketplace.Core.Data.Tests/' })
Save-Json 'core-case-source-artifact-binding.json' ([ordered]@{ Results = File-Identity (Join-Path $repository 'qualification\core-data\accounts14-core01\results.json') 'qualification/core-data/accounts14-core01/results.json'; Cases = @('B02-WELCOME','B03-ACCOUNT-CREATE'); Passed = $true; CapturedUtc = [DateTimeOffset]::UtcNow.ToString('o'); Scope = 'Current retained test output and source identities captured at freeze, not a claim that hashes were recorded at the original case start. Sole writer continuity: no Core/Persistence/test scenario edits since these passing cases. Final full build retained deterministic Core/Persistence/test binaries; subsequent readonly FunctionalProbe rebuild is not a published application change.'; TestArtifacts = $testBindings; FinalArtifactMatches = @($testBindings | Where-Object { $_.Path -ne 'DungeonMarketplace.Core.Data.Tests.dll' } | ForEach-Object { $row = $_; $output = $outputs | Where-Object Path -eq $row.Path; [ordered]@{ Path = $row.Path; TestSha256 = $row.Sha256; FinalSha256 = $output.Sha256; Equal = $row.Sha256 -eq $output.Sha256 } }); Sources = $relevantSources })
$freeze = [ordered]@{ Utc = [DateTimeOffset]::UtcNow.ToString('o'); Status = 'FROZEN_FOR_INDEPENDENT_REVIEW'; Publication = $publication; SourceFiles = $sources.Count; OutputFiles = $outputs.Count; AuthoredCsFiles = @($sources | Where-Object { $_.Path -match '^(src|tests|tools)/.+\.cs$' }).Count; Added = @($sourceDelta | Where-Object Change -eq 'Added').Count; Changed = @($sourceDelta | Where-Object Change -eq 'Changed').Count; Removed = $removed.Count; ArtifactIdentities = @($outputs | Where-Object Path -in @('DungeonMarketplace.Desktop.dll','DungeonMarketplace.Core.dll','DungeonMarketplace.Persistence.dll')); SourceManifestSha256 = (Get-FileHash -LiteralPath (Join-Path $packet 'source-manifest.json')).Hash; OutputManifestSha256 = (Get-FileHash -LiteralPath (Join-Path $packet 'output-manifest.json')).Hash; SourceArchiveSha256 = (Get-FileHash -LiteralPath (Join-Path $packet 'reviewed-source.zip')).Hash; ProductWriters = 'Stopped; owner report/evidence only after freeze.'; OwnValidation = 'Core2/2; WPF64/64 in6610ms on test09; all76 final output files exact copy; final readonly reopen7/7 in515ms; expected-effects27/27 and250/250 exact SQL receipts. These are separate scopes, not a merged acceptance count.'; Pending = 'Independent final native WPF acceptance: hidden-scrollbar native input/reachability, route/context/help/emulator diagnostics and final visual fixes. Native preview01 is earlier and is not final acceptance.' }
Save-Json 'freeze.json' $freeze
$freeze | ConvertTo-Json -Depth 10
