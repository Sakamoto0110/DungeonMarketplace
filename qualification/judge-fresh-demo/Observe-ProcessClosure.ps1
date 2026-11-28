[CmdletBinding()]
param(
    [Parameter(Mandatory)][string[]]$ExecutablePaths,
    [Parameter(Mandatory)][string]$EvidencePath,
    [ValidateRange(0,30)][int]$WaitSeconds = 0
)

$ErrorActionPreference = 'Stop'
$judgeRoot = [IO.Path]::GetFullPath($PSScriptRoot).TrimEnd('\') + '\'
$destination = [IO.Path]::GetFullPath($EvidencePath)
if (-not $destination.StartsWith($judgeRoot, [StringComparison]::OrdinalIgnoreCase)) { throw 'Evidence must remain under the independent judge directory.' }
if (Test-Path -LiteralPath $destination) { throw 'Evidence already exists; preserve the earlier observation.' }
$exactPaths = @($ExecutablePaths | ForEach-Object { [IO.Path]::GetFullPath($_) })
$baseNames = @($exactPaths | ForEach-Object { [IO.Path]::GetFileNameWithoutExtension($_) } | Select-Object -Unique)
$watch = [Diagnostics.Stopwatch]::StartNew()
do {
    $unresolved = @()
    $remaining = @(foreach ($baseName in $baseNames) {
        foreach ($candidate in @(Get-Process -Name $baseName -ErrorAction SilentlyContinue)) {
            try {
                $path = $candidate.MainModule.FileName
                if ($exactPaths -contains $path) {
                    [pscustomobject]@{Pid=$candidate.Id; Executable=$path; StartUtc=$candidate.StartTime.ToUniversalTime()}
                }
            }
            catch {
                if (-not $candidate.HasExited) { $unresolved += [pscustomobject]@{Pid=$candidate.Id; Name=$baseName; SafeError=$_.Exception.GetType().Name} }
            }
            finally { $candidate.Dispose() }
        }
    })
    if (($remaining.Count -eq 0 -and $unresolved.Count -eq 0) -or $watch.Elapsed.TotalSeconds -ge $WaitSeconds) { break }
    Start-Sleep -Milliseconds 200
} while ($true)
New-Item -ItemType Directory -Path (Split-Path -Parent $destination) -Force | Out-Null
[pscustomobject]@{
    Utc=[DateTimeOffset]::UtcNow; ExactExecutablePaths=$exactPaths; WaitedMs=$watch.ElapsedMilliseconds
    RemainingProcesses=$remaining; UnresolvedSameNameProcesses=$unresolved
    Passed=($remaining.Count -eq 0 -and $unresolved.Count -eq 0)
    Scope='Read-only exact-path process closure observation; no process killed, no server/container action, no command line captured'
} | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $destination -Encoding utf8
