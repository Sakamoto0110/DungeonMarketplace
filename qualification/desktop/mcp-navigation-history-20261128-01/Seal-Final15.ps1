$ErrorActionPreference = 'Stop'
$repository = 'C:\Users\Nekovih\dev\DungeonMarketplace'
$runRoot = Join-Path $repository 'qualification\desktop\mcp-navigation-history-20261128-01'
$packet = Join-Path $runRoot 'final15'
$publication = Join-Path $repository 'work\desktop-publish\fresh-demo-delivery-20261128-15'
$toolsPublication = Join-Path $repository 'work\desktop-publish\fresh-demo-tools-20261128-15'
if (Test-Path -LiteralPath $packet) { throw 'Preserve an existing frozen packet.' }
$runtime = @(Get-CimInstance Win32_Process | Where-Object { $_.ExecutablePath -like ($repository + '\*') -and $_.Name -match 'DungeonMarketplace|NekoPcbEmulator|Host' })
if ($runtime.Count) { throw 'Product, tools and emulator runtime must close before freeze.' }
foreach ($lane in @('history-ui01','context01','emulator01','evaluation01','final-reopen01')) {
    $result = Get-Content -LiteralPath (Join-Path $runRoot ($lane + '\mcp-transcript.json')) -Raw | ConvertFrom-Json
    if (-not $result.Passed -or -not $result.Complete -or @($result.Calls | Where-Object { -not $_.Passed }).Count) { throw "Incomplete actual MCP lane: $lane" }
}
foreach ($name in @('business-and-emulator-comparison.json','evaluation-verification.json','retained-provider-reconciliation.json','final15-tested-publication-binding.json')) {
    if (-not (Get-Content -LiteralPath (Join-Path $runRoot $name) -Raw | ConvertFrom-Json).Passed) { throw "Required verification failed: $name" }
}
New-Item -ItemType Directory -Path $packet | Out-Null
function Identity([string]$path, [string]$relative) { $file = Get-Item -LiteralPath $path; [ordered]@{ Path = $relative.Replace('\','/'); Bytes = $file.Length; Sha256 = (Get-FileHash -LiteralPath $path).Hash } }
function Save([string]$name, $value) { $value | ConvertTo-Json -Depth 24 | Set-Content -LiteralPath (Join-Path $packet $name) -Encoding utf8 }
$oldPacket = Join-Path $repository 'qualification\desktop\system-popup-accounts-20261127-01\final14'
$oldSources = @(Get-Content -LiteralPath (Join-Path $oldPacket 'source-manifest.json') -Raw | ConvertFrom-Json)
$sourcePaths = @($oldSources.Path) + @(Get-ChildItem -LiteralPath (Join-Path $repository 'src'),(Join-Path $repository 'tests'),(Join-Path $repository 'tools') -File -Recurse | Where-Object { $_.Extension -in @('.cs','.csproj','.xaml') -and $_.FullName -notmatch '\\(bin|obj)\\' } | ForEach-Object { $_.FullName.Substring($repository.Length + 1).Replace('\','/') })
$sourcePaths += @('tools/DungeonMarketplace.McpServer/packages.lock.json','tools/DungeonMarketplace.McpClient/packages.lock.json','tools/DungeonMarketplace.McpServer/README.md')
$sourcePaths = @($sourcePaths | ForEach-Object { $_.Replace('\','/') } | Where-Object { Test-Path -LiteralPath (Join-Path $repository $_) -PathType Leaf } | Sort-Object -Unique)
$sources = @($sourcePaths | ForEach-Object { Identity (Join-Path $repository $_) $_ })
$outputs = @(Get-ChildItem -LiteralPath $publication -File -Recurse | Sort-Object FullName | ForEach-Object { Identity $_.FullName $_.FullName.Substring($publication.Length + 1) })
$toolOutputs = @(Get-ChildItem -LiteralPath $toolsPublication -File -Recurse | Sort-Object FullName | ForEach-Object { Identity $_.FullName $_.FullName.Substring($toolsPublication.Length + 1) })
$copy = Get-Content -LiteralPath (Join-Path $runRoot 'final15-tested-publication-binding.json') -Raw | ConvertFrom-Json
foreach ($row in $outputs) { if (($copy.Rows | Where-Object Path -eq $row.Path).AfterSha256 -ne $row.Sha256) { throw 'Final application drift from tested artifact.' } }
if ($outputs.Count -ne 76 -or @($outputs | Where-Object Path -match 'ModelContextProtocol').Count) { throw 'Normal publication must retain76 files and no MCP dependency.' }
Save 'source-manifest.json' $sources
Save 'output-manifest.json' $outputs
Save 'mcp-tools-manifest.json' $toolOutputs
$delta = @($sources | ForEach-Object { $row = $_; $old = $oldSources | Where-Object { $_.Path.Replace('\','/') -eq $row.Path }; [ordered]@{ Path = $row.Path; Change = if (-not $old) { 'Added' } elseif ($old.Sha256 -ne $row.Sha256) { 'Changed' } else { 'Unchanged' }; BeforeSha256 = $old.Sha256; AfterSha256 = $row.Sha256 } })
$removed = @($oldSources | Where-Object { $_.Path.Replace('\','/') -notin $sourcePaths } | ForEach-Object { [ordered]@{ Path = $_.Path; Change = 'Removed'; BeforeSha256 = $_.Sha256 } })
Save 'source-delta-from14.json' @($delta + $removed)
$archive = [IO.Compression.ZipFile]::Open((Join-Path $packet 'reviewed-source.zip'), [IO.Compression.ZipArchiveMode]::Create)
try { foreach ($row in $sources) { [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, (Join-Path $repository $row.Path), $row.Path, [IO.Compression.CompressionLevel]::NoCompression) } } finally { $archive.Dispose() }
$sources | Where-Object { $_.Path -match '^(src|tests|tools)/' } | ForEach-Object { $_.Path } | Set-Content -LiteralPath (Join-Path $packet 'source-tree.txt') -Encoding utf8
$fixtures = @()
foreach ($name in @('functional-history-20261128-01','functional-popup-accounts-20261128-01')) {
    $fixture = Join-Path $repository ('work\fresh-demo\' + $name); $exclusive = @()
    foreach ($file in @('marketplace.accdb','marketplace.accdb.writer.lock')) { $handle = [IO.File]::Open((Join-Path $fixture $file), [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::None); $handle.Dispose(); $exclusive += $file }
    $fixtures += [ordered]@{ Path = $fixture; ExclusiveReadable = $exclusive; AccessSidecarAbsent = -not (Test-Path -LiteralPath (Join-Path $fixture 'marketplace.laccdb')); ProtectedFiles = @(Get-ChildItem -LiteralPath $fixture -Filter '*.dpapi' -File | ForEach-Object { Identity $_.FullName $_.Name }); Setup = 'Already prepared. Never Initialize or replay history-demo-setup/full account campaign. Reopen retained records only.' }
}
$remainingLeases = @(Get-ChildItem -LiteralPath $runRoot -Filter '*.dpapi' -File -Recurse)
if ($remainingLeases.Count) { throw 'Remove only owned temporary test leases before handoff.' }
Save 'runtime-handoff.json' ([ordered]@{ Utc = [DateTimeOffset]::UtcNow.ToString('o'); Runtime = @(); Publication = $publication; McpTools = $toolsPublication; Fixtures = $fixtures; TemporaryLeasesRemaining = 0; BridgeMode = 'Normal demo defaults OFF. Judge may explicitly start a new run below qualification/desktop/mcp-navigation-history-20261128-01 with a new nested DPAPI lease path. CLI tools output transcripts can belong to the judge packet.'; Credentials = 'Existing documented staff-seed reference; fixture-customer decrypts fixture/synthetic-account.dpapi only in memory. Never print or copy plaintext.'; JudgeVisualBoundary = 'Arrange functional states through sealed MCP client/server. Computer Use only for visual captures; main window anchor2700,-200, maximize normally.'; Ownership = 'Owner releases all app/provider/tools/emulator runtime. Root controls transfer. Owner evidence/report work only after freeze.' })
Copy-Item -LiteralPath (Join-Path $runRoot 'final15-tested-publication-binding.json') -Destination (Join-Path $packet 'tested-publication-binding.json')
$read = Get-Content -LiteralPath (Join-Path $runRoot 'history-read02\results.json') -Raw | ConvertFrom-Json
$bindings = @($read.Assemblies | Where-Object { [IO.Path]::GetFileName($_.Location) -in @('DungeonMarketplace.Core.dll','DungeonMarketplace.Persistence.dll') } | ForEach-Object { $row = $_; $name = [IO.Path]::GetFileName($row.Location); $published = $outputs | Where-Object Path -eq $name; [ordered]@{ Path = $name; ReadOnlyProviderSha256 = $row.Sha256; FinalSha256 = $published.Sha256; Equal = $row.Sha256 -eq $published.Sha256; LoadedMvid = $row.Mvid } })
if (@($bindings | Where-Object { -not $_.Equal }).Count) { throw 'Read-only final-provider bindings differ.' }
Save 'provider-read-final-binding.json' $bindings
Save 'freeze.json' ([ordered]@{ Utc = [DateTimeOffset]::UtcNow.ToString('o'); Status = 'FROZEN_FOR_INDEPENDENT_REVIEW'; SourceFiles = $sources.Count; AuthoredCsFiles = @($sources | Where-Object { $_.Path -match '^(src|tests|tools)/.+\.cs$' }).Count; PublicationFiles = $outputs.Count; McpToolsFiles = $toolOutputs.Count; Added = @($delta | Where-Object Change -eq Added).Count; Changed = @($delta | Where-Object Change -eq Changed).Count; Removed = $removed.Count; DesktopDllSha256 = ($outputs | Where-Object Path -eq 'DungeonMarketplace.Desktop.dll').Sha256; SourceManifestSha256 = (Get-FileHash (Join-Path $packet 'source-manifest.json')).Hash; OutputManifestSha256 = (Get-FileHash (Join-Path $packet 'output-manifest.json')).Hash; McpToolsManifestSha256 = (Get-FileHash (Join-Path $packet 'mcp-tools-manifest.json')).Hash; SourceArchiveSha256 = (Get-FileHash (Join-Path $packet 'reviewed-source.zip')).Hash; SourceWriter = 'Stopped; only owner REPORT/evidence copies/seal after freeze.'; NativeFinalAcceptance = 'Pending independent judge. Owner performed actual SDK MCP functional tests, no native Computer Use actions or substitute screenshot claims.'; PriorDeliveries = '12 accepted,13/14 partial/unaccepted preserved as immutable references; no old-installation maintenance.' })
Get-Content -LiteralPath (Join-Path $packet 'freeze.json') -Raw
