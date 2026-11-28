[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$ManifestPath,
    [Parameter(Mandatory)][string]$PathBaseDirectory,
    [Parameter(Mandatory)][string]$ArtifactDirectory,
    [Parameter(Mandatory)][string]$EvidencePath
)

$ErrorActionPreference = 'Stop'
$judgeRoot = [IO.Path]::GetFullPath($PSScriptRoot).TrimEnd('\') + '\'
$destination = [IO.Path]::GetFullPath($EvidencePath)
if (-not $destination.StartsWith($judgeRoot, [StringComparison]::OrdinalIgnoreCase)) { throw 'Evidence must remain under the independent judge directory.' }
if (Test-Path -LiteralPath $destination) { throw 'Evidence already exists; use a new phase name.' }
$artifactRoot = [IO.Path]::GetFullPath($ArtifactDirectory).TrimEnd('\') + '\'
$baseRoot = [IO.Path]::GetFullPath($PathBaseDirectory)
if ($destination.StartsWith($artifactRoot, [StringComparison]::OrdinalIgnoreCase)) { throw 'Evidence may not be written inside the artifact.' }
$manifest = Get-Content -LiteralPath $ManifestPath -Raw | ConvertFrom-Json
$expected = @($manifest.Files)
if ($expected.Count -eq 0) { throw 'A nonempty Files manifest is required.' }
$seen = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
$checks = foreach ($entry in $expected) {
    if ([string]$entry.Sha256 -notmatch '^[0-9A-Fa-f]{64}$' -or [long]$entry.Bytes -lt 0) { throw 'Invalid manifest digest or byte count.' }
    $path = if ([IO.Path]::IsPathRooted($entry.Path)) { [IO.Path]::GetFullPath($entry.Path) } else { [IO.Path]::GetFullPath((Join-Path $baseRoot $entry.Path)) }
    if (-not $path.StartsWith($artifactRoot, [StringComparison]::OrdinalIgnoreCase)) { throw 'A manifest entry escapes the exact artifact directory.' }
    if (-not $seen.Add($path)) { throw 'Duplicate normalized manifest path.' }
    $exists = Test-Path -LiteralPath $path -PathType Leaf
    $bytes = if ($exists) { (Get-Item -LiteralPath $path).Length } else { $null }
    $hash = if ($exists) { (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash } else { $null }
    [pscustomobject]@{Path=$entry.Path; Exists=$exists; ExpectedBytes=$entry.Bytes; ActualBytes=$bytes; ExpectedSha256=$entry.Sha256; ActualSha256=$hash; Matches=($exists -and $bytes -eq $entry.Bytes -and $hash -eq $entry.Sha256)}
}
$unexpected = @(Get-ChildItem -LiteralPath $artifactRoot -Recurse -File -Force | Where-Object { -not $seen.Contains($_.FullName) } | ForEach-Object { $_.FullName.Substring($artifactRoot.Length) })
$failures = @($checks | Where-Object { -not $_.Matches })
New-Item -ItemType Directory -Path (Split-Path -Parent $destination) -Force | Out-Null
[pscustomobject]@{
    Utc=[DateTimeOffset]::UtcNow; Manifest=[IO.Path]::GetFullPath($ManifestPath)
    ManifestSha256=(Get-FileHash -LiteralPath $ManifestPath -Algorithm SHA256).Hash
    ArtifactDirectory=$artifactRoot; CheckedFiles=$checks.Count; FailureCount=$failures.Count
    UnexpectedFiles=$unexpected; Files=$checks; Passed=($failures.Count -eq 0 -and $unexpected.Count -eq 0)
    Scope='Read-only exact file identity and complete artifact inventory; no product execution'
} | ConvertTo-Json -Depth 7 | Set-Content -LiteralPath $destination -Encoding utf8
if ($failures.Count -gt 0 -or $unexpected.Count -gt 0) { throw 'Exact artifact identity verification failed; inspect independent evidence.' }
