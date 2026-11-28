$ErrorActionPreference = 'Stop'
$repository = 'C:\Users\Nekovih\dev\DungeonMarketplace'
$runRoot = Join-Path $repository 'qualification\desktop\system-navigation-20261127-01'
$packet = Join-Path $runRoot 'final13'
$publication = Join-Path $repository 'work\desktop-publish\fresh-demo-delivery-20261127-13'
$fixture = Join-Path $repository 'work\fresh-demo\functional-system-navigation-20261127-01'
if (Test-Path -LiteralPath $packet) { throw 'Never overwrite an existing sealed packet.' }
$runtime = @(Get-CimInstance Win32_Process | Where-Object { $_.Name -match 'DungeonMarketplace|NekoPcbEmulator' })
if ($runtime.Count) { throw 'Runtime must close before source/publication handoff.' }
$finalRun = Get-Content -LiteralPath (Join-Path $runRoot 'owner-navigation-final13-run02\scenario-results.json') -Raw | ConvertFrom-Json
if (-not $finalRun.Passed -or $finalRun.Steps.Count -ne 56 -or @($finalRun.Steps | Where-Object { -not $_.Passed }).Count) { throw 'Exact-final navigation campaign must pass.' }
New-Item -ItemType Directory -Path $packet | Out-Null
function File-Identity([string]$path, [string]$relative) {
    $file = Get-Item -LiteralPath $path
    [ordered]@{ Path = $relative.Replace('\','/'); Bytes = $file.Length; Sha256 = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash }
}
function Save-Json([string]$name, $value) { $value | ConvertTo-Json -Depth 14 | Set-Content -LiteralPath (Join-Path $packet $name) -Encoding utf8 }
$oldPacket = Join-Path $repository 'qualification\desktop\organization-adoption-20261125-01\final12'
$oldSources = @(Get-Content -LiteralPath (Join-Path $oldPacket 'source-manifest.json') -Raw | ConvertFrom-Json)
$sourcePaths = @($oldSources.Path) + @(Get-ChildItem -LiteralPath (Join-Path $repository 'src'),(Join-Path $repository 'tests'),(Join-Path $repository 'tools') -File -Recurse | Where-Object { $_.Extension -in @('.cs','.csproj','.xaml') -and $_.FullName -notmatch '\\(bin|obj)\\' } | ForEach-Object { $_.FullName.Substring($repository.Length + 1) })
$sourcePaths = @($sourcePaths | ForEach-Object { $_.Replace('\','/') } | Sort-Object -Unique)
$sources = @($sourcePaths | ForEach-Object { File-Identity (Join-Path $repository $_) $_ })
$outputs = @(Get-ChildItem -LiteralPath $publication -File -Recurse | Sort-Object FullName | ForEach-Object { File-Identity $_.FullName $_.FullName.Substring($publication.Length + 1) })
Save-Json 'source-manifest.json' $sources
Save-Json 'output-manifest.json' $outputs
$sourceDelta = @($sources | ForEach-Object {
    $row = $_; $old = $oldSources | Where-Object { $_.Path.Replace('\','/') -eq $row.Path }
    [ordered]@{ Path = $row.Path; Change = if (-not $old) { 'Added' } elseif ($old.Sha256 -ne $row.Sha256) { 'Changed' } else { 'Unchanged' }; BeforeSha256 = $old.Sha256; AfterSha256 = $row.Sha256 }
})
Save-Json 'source-delta-from12.json' $sourceDelta
$oldOutputs = @(Get-Content -LiteralPath (Join-Path $oldPacket 'output-manifest.json') -Raw | ConvertFrom-Json)
$outputDelta = @($outputs | ForEach-Object {
    $row = $_; $old = $oldOutputs | Where-Object { $_.Path.Replace('\','/') -eq $row.Path }
    [ordered]@{ Path = $row.Path; Equal = $old.Sha256 -eq $row.Sha256; BeforeSha256 = $old.Sha256; AfterSha256 = $row.Sha256 }
})
Save-Json 'output-delta-from12.json' $outputDelta
$archive = [IO.Compression.ZipFile]::Open((Join-Path $packet 'reviewed-source.zip'), [IO.Compression.ZipArchiveMode]::Create)
try { foreach ($row in $sources) { [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, (Join-Path $repository $row.Path), $row.Path, [IO.Compression.CompressionLevel]::NoCompression) } } finally { $archive.Dispose() }
$before = Get-Content -LiteralPath (Join-Path $runRoot 'before-navigation-external.json') -Raw | ConvertFrom-Json
$after = Get-Content -LiteralPath (Join-Path $runRoot 'after-navigation-final13-external.json') -Raw | ConvertFrom-Json
$sets = @()
foreach ($scope in @('Local','Remote')) {
    foreach ($table in $before.$scope.PSObject.Properties) {
        $oldRows = @($table.Value | ForEach-Object { $_ | ConvertTo-Json -Depth 12 -Compress } | Sort-Object)
        $newRows = @($after.$scope.($table.Name) | ForEach-Object { $_ | ConvertTo-Json -Depth 12 -Compress } | Sort-Object)
        $sets += [ordered]@{ Scope = $scope; Table = $table.Name; BeforeRows = $oldRows.Count; AfterRows = $newRows.Count; Equal = ($oldRows | ConvertTo-Json -Depth 14 -Compress) -eq ($newRows | ConvertTo-Json -Depth 14 -Compress) }
    }
}
if (@($sets | Where-Object { -not $_.Equal }).Count) { throw 'Selected navigation state changed.' }
Save-Json 'retained-state-comparison.json' ([ordered]@{ Passed = $true; TerminalId = $before.TerminalId; DatabaseName = $before.DatabaseName; Scope = 'Fourteen local and ten remote exported SELECT column sets. Baseline follows one-time setup convergence; not full-database byte identity or a claim about ephemeral authentication/session rows.'; Sets = $sets })
$exclusive = @()
foreach ($name in @('marketplace.accdb','marketplace.accdb.writer.lock')) {
    $handle = [IO.File]::Open((Join-Path $fixture $name), [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::None)
    $handle.Dispose(); $exclusive += $name
}
$protected = @(Get-ChildItem -LiteralPath $fixture -Filter '*.dpapi' -File | ForEach-Object { File-Identity $_.FullName $_.Name })
Save-Json 'runtime-handoff.json' ([ordered]@{ Utc = [DateTimeOffset]::UtcNow.ToString('o'); Publication = $publication; Fixture = $fixture; TerminalId = $before.TerminalId; DatabaseName = $before.DatabaseName; Runtime = @(); ExclusiveReadableFiles = $exclusive; AccessSidecarAbsent = -not (Test-Path -LiteralPath (Join-Path $fixture 'marketplace.laccdb')); ProtectedFileIdentitiesAtHandoff = $protected; CustomerUsername = 'navigation-customer'; CustomerCredentialRoute = 'DesktopCampaign.Credential: fixture/synthetic-account.dpapi, decrypt only in memory; never print or persist plaintext.'; StaffCredentialRoute = 'Existing documented synthetic staff-seed route; no credential reset or disclosure.'; Setup = 'Already performed once. Never Initialize or replay functional-operator-system-setup.'; NormalLaunch = 'tools/start-fresh-demo.ps1 with explicit Publication and DataDirectory; no Initialize, no DevelopmentTools. Judge chooses own retained fixture if preferred.'; RuntimeOwnership = 'Owner released all application/emulator/provider handles. Transfer is controlled by root; owner starts nothing further.' })
$bindingFiles = @($outputs | Where-Object { $_.Path -match 'NekoLib' -or $_.Path -in @('DungeonMarketplace.Core.dll','DungeonMarketplace.Persistence.dll','DungeonMarketplace.Integrations.dll','Assets/Media/neko-idle-amber-4k60.mp4') })
Save-Json 'unchanged-release-bindings.json' @($bindingFiles | ForEach-Object { $row = $_; $delta = $outputDelta | Where-Object { $_.Path -eq $row.Path }; [ordered]@{ Path = $row.Path; BeforeSha256 = $delta.BeforeSha256; AfterSha256 = $row.Sha256; Equal = $delta.Equal } })
Save-Json 'freeze.json' ([ordered]@{ Utc = [DateTimeOffset]::UtcNow.ToString('o'); Status = 'FROZEN_FOR_INDEPENDENT_REVIEW'; Publication = $publication; SourceFiles = $sources.Count; OutputFiles = $outputs.Count; AuthoredCsFiles = @($sources | Where-Object { $_.Path -match '^(src|tests|tools)/.+\.cs$' }).Count; DesktopDllSha256 = ($outputs | Where-Object { $_.Path -eq 'DungeonMarketplace.Desktop.dll' }).Sha256; SourceManifestSha256 = (Get-FileHash -LiteralPath (Join-Path $packet 'source-manifest.json') -Algorithm SHA256).Hash; OutputManifestSha256 = (Get-FileHash -LiteralPath (Join-Path $packet 'output-manifest.json') -Algorithm SHA256).Hash; SourceArchiveSha256 = (Get-FileHash -LiteralPath (Join-Path $packet 'reviewed-source.zip') -Algorithm SHA256).Hash; ProductWriters = 'Stopped; owner evidence/report only after freeze.'; CompletedOwnCampaign = 'owner-navigation-final13-run02:56 PASS steps, normal DevOFF real ACE/SQL, programmatic commands/events only.'; Pending = 'Independent native WPF acceptance and final coordinator reporting.' })
foreach ($file in Get-ChildItem -LiteralPath $runRoot -File -Recurse | Where-Object { -not $_.FullName.StartsWith($packet + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase) }) {
    $relative = $file.FullName.Substring($runRoot.Length + 1)
    $target = Join-Path (Join-Path $packet 'evidence') $relative
    New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force | Out-Null
    Copy-Item -LiteralPath $file.FullName -Destination $target
}
$sources | Where-Object { $_.Path -match '^(src|tests|tools)/.+\.cs$' } | Select-Object -ExpandProperty Path | Set-Content -LiteralPath (Join-Path $packet 'source-tree.txt') -Encoding utf8
Save-Json 'initial-seal-summary.json' ([ordered]@{ SourceFiles = $sources.Count; Outputs = $outputs.Count; Added = @($sourceDelta | Where-Object { $_.Change -eq 'Added' }).Count; Changed = @($sourceDelta | Where-Object { $_.Change -eq 'Changed' }).Count; OutputChanges = @($outputDelta | Where-Object { -not $_.Equal }); UnchangedReleaseBindings = $bindingFiles.Count; SelectedDataSets = $sets.Count; FinalSteps = $finalRun.Steps.Count; Runtime = @() })
Get-Content -LiteralPath (Join-Path $packet 'freeze.json') -Raw
