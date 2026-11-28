param(
    [Parameter(Mandatory)][string]$Packet,
    [Parameter(Mandatory)][string]$Publication,
    [Parameter(Mandatory)][string]$ToolsPublication,
    [Parameter(Mandatory)][string]$Output
)
$ErrorActionPreference = 'Stop'
$repositoryRoot = 'C:\Users\Nekovih\dev\DungeonMarketplace'
$mismatches = [System.Collections.Generic.List[string]]::new()
function Read-Manifest([string]$name) {
    return @(Get-Content -LiteralPath (Join-Path $Packet $name) -Raw | ConvertFrom-Json)
}
function Check-Files([object[]]$entries, [string]$root, [string]$scope) {
    foreach ($entry in $entries) {
        $path = Join-Path $root $entry.Path
        if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
            $mismatches.Add("${scope}:missing:$($entry.Path)")
            continue
        }
        $file = Get-Item -LiteralPath $path
        if ($file.Length -ne $entry.Bytes -or (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $entry.Sha256) {
            $mismatches.Add("${scope}:identity:$($entry.Path)")
        }
    }
    if (@($entries.Path | Sort-Object -Unique).Count -ne $entries.Count) {
        $mismatches.Add("${scope}:duplicate-manifest-path")
    }
}
$source = Read-Manifest 'source-manifest.json'
$application = Read-Manifest 'output-manifest.json'
$tools = Read-Manifest 'mcp-tools-manifest.json'
Check-Files $source $repositoryRoot 'source'
Check-Files $application $Publication 'application'
Check-Files $tools $ToolsPublication 'tools'
$actualApplicationCount = @(Get-ChildItem -LiteralPath $Publication -File -Recurse).Count
$actualToolsCount = @(Get-ChildItem -LiteralPath $ToolsPublication -File -Recurse).Count
if ($actualApplicationCount -ne $application.Count) { $mismatches.Add('application:actual-count') }
if ($actualToolsCount -ne $tools.Count) { $mismatches.Add('tools:actual-count') }
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::OpenRead((Join-Path $Packet 'reviewed-source.zip'))
try {
    foreach ($entry in $source) {
        $archived = $archive.GetEntry($entry.Path.Replace('\', '/'))
        if ($null -eq $archived) { $mismatches.Add("archive:missing:$($entry.Path)"); continue }
        $stream = $archived.Open()
        try { $hash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream)) }
        finally { $stream.Dispose() }
        if ($archived.Length -ne $entry.Bytes -or $hash -ne $entry.Sha256) {
            $mismatches.Add("archive:identity:$($entry.Path)")
        }
    }
    $archiveCount = @($archive.Entries | Where-Object { $_.Name -ne '' }).Count
    if ($archiveCount -ne $source.Count) { $mismatches.Add('archive:actual-count') }
}
finally { $archive.Dispose() }
$baseline = Get-Content -LiteralPath (Join-Path $repositoryRoot 'qualification\desktop\stock-inline-restock-20261128-01\final16b\source-manifest.json') -Raw | ConvertFrom-Json
$guardedPaths = @('src/DungeonMarketplace.Persistence/Schema/AccessV1.sql','src/DungeonMarketplace.Persistence/Schema/AccessV2.sql','src/DungeonMarketplace.Persistence/Schema/AccessUpgradeV2.sql','src/DungeonMarketplace.Persistence/Schema/SqlV1.sql','src/DungeonMarketplace.Persistence/Schema/SqlV2.sql','src/DungeonMarketplace.Persistence/Schema/SqlUpgradeV2.sql','src/DungeonMarketplace.Persistence/Stores/SqlSchemaMaintenance.cs')
foreach ($guardedPath in $guardedPaths) {
    $old = $baseline | Where-Object Path -eq $guardedPath
    $now = $source | Where-Object Path -eq $guardedPath
    if ($null -eq $old -or $null -eq $now -or $old.Sha256 -ne $now.Sha256) { $mismatches.Add("immutable-base-or-excluded-maintenance:$guardedPath") }
}
$identities = @('source-manifest.json','output-manifest.json','mcp-tools-manifest.json','reviewed-source.zip') | ForEach-Object {
    $path = Join-Path $Packet $_
    [pscustomobject]@{ Path = $_; Bytes = (Get-Item -LiteralPath $path).Length; Sha256 = (Get-FileHash -LiteralPath $path).Hash }
}
$runtime = @(Get-CimInstance Win32_Process | Where-Object {
    $_.ExecutablePath -like "$repositoryRoot\*" -and
    ($_.Name -like 'DungeonMarketplace*' -or $_.Name -like 'NekoPcbEmulator*' -or $_.Name -eq 'NekoLib.Watchdog.Host.exe')
} | Select-Object ProcessId,Name,ExecutablePath)
$result = [ordered]@{
    Utc = [DateTime]::UtcNow.ToString('o')
    Passed = ($mismatches.Count -eq 0 -and $source.Count -ge 220 -and $application.Count -ge 76 -and $tools.Count -ge 66 -and $runtime.Count -eq 0)
    Packet = $Packet
    SourceFiles = $source.Count
    ArchiveFiles = $archiveCount
    ApplicationFiles = $application.Count
    ActualApplicationFiles = $actualApplicationCount
    ToolsFiles = $tools.Count
    ActualToolsFiles = $actualToolsCount
    DesktopSha256 = (Get-FileHash -LiteralPath (Join-Path $Publication 'DungeonMarketplace.Desktop.dll')).Hash
    Identities = $identities
    Runtime = $runtime
    Mismatches = $mismatches.ToArray()
}
$result | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $Output -Encoding utf8
$result | ConvertTo-Json -Depth 8
if (-not $result.Passed) { throw 'Frozen delivery verification failed.' }
