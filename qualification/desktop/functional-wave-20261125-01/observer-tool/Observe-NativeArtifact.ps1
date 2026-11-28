[CmdletBinding()]
param(
    [Parameter(Mandatory)][string[]]$ExecutablePaths,
    [Parameter(Mandatory)][string]$EvidenceDirectory,
    [ValidateRange(1, 1800)][int]$DurationSeconds = 300,
    [switch]$AllowExistingProcesses
)

$ErrorActionPreference = 'Stop'
$judgeRoot = [IO.Path]::GetFullPath($PSScriptRoot).TrimEnd('\') + '\'
$evidenceRoot = [IO.Path]::GetFullPath($EvidenceDirectory).TrimEnd('\')
if (-not ($evidenceRoot + '\').StartsWith($judgeRoot, [StringComparison]::OrdinalIgnoreCase) -or $evidenceRoot -eq $judgeRoot.TrimEnd('\')) {
    throw 'Evidence must be in a new child directory of the independent judge directory.'
}
if (Test-Path -LiteralPath $evidenceRoot) { throw 'Evidence directory already exists; earlier evidence is preserved.' }
$exactPaths = @($ExecutablePaths | ForEach-Object { [IO.Path]::GetFullPath($_) })
foreach ($exactPath in $exactPaths) {
    if (-not (Test-Path -LiteralPath $exactPath -PathType Leaf)) { throw 'An exact executable path does not exist.' }
}
$prior = @(Get-Process -ErrorAction SilentlyContinue | Where-Object {
    try { $exactPaths -contains $_.MainModule.FileName } catch { $false }
} | Select-Object Id, StartTime, Path)
if ($prior.Count -gt 0 -and -not $AllowExistingProcesses) {
    throw 'A process from a specified output already exists; observer launch must precede product launch.'
}
New-Item -ItemType Directory -Path $evidenceRoot | Out-Null
$observer = $null
try {
    Add-Type -Path (Join-Path $PSScriptRoot 'NativeArtifactObserver.cs')
    $observer = [FreshDemoJudge.NativeArtifactObserver]::new([string[]]$exactPaths)
    [pscustomobject]@{
        Utc = [DateTimeOffset]::UtcNow
        ObserverPid = $PID
        Ready = $true
        ExactExecutablePaths = $exactPaths
        PriorProcesses = $prior
        StopRequestPath = Join-Path $evidenceRoot 'stop.request'
        Scope = 'Passive observer only; does not launch or control the product'
    } | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $evidenceRoot 'ready.json') -Encoding utf8
    $watch = [Diagnostics.Stopwatch]::StartNew()
    while ($watch.Elapsed.TotalSeconds -lt $DurationSeconds -and -not (Test-Path -LiteralPath (Join-Path $evidenceRoot 'stop.request'))) {
        $observer.Snapshot() | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $evidenceRoot 'observation.partial.json') -Encoding utf8
        Start-Sleep -Milliseconds 500
    }
    $observer.Dispose()
    $snapshot = $observer.Snapshot()
    $observer = $null
    $shows = @($snapshot.WindowEvents | Where-Object { $_.Event -eq 'SHOW' -and $_.IsRootWindow -and $_.IsUnowned })
    $firstShows = @($shows | Group-Object Pid, ProcessStartUtc | ForEach-Object { $_.Group | Select-Object -First 1 })
    $badFirstPresentation = @($firstShows | Where-Object { -not $_.RectRead -or -not $_.IsZoomed -or -not $_.IsTargetMonitor -or -not $_.MonitorInfoRead -or $_.Dpi -eq 0 })
    [pscustomobject]@{
        Utc = [DateTimeOffset]::UtcNow
        Snapshot = $snapshot
        FirstShowByProcess = $firstShows
        PrimaryShowCount = $shows.Count
        UnexpectedFirstPresentationCount = $badFirstPresentation.Count
        AllFirstShowsMaximizedOnTargetMonitor = ($firstShows.Count -gt 0 -and $badFirstPresentation.Count -eq 0 -and $snapshot.PerMonitorV2ThreadContext -and $snapshot.TargetMonitorRead)
        WorkAreaAssessment = 'Inspect each first SHOW native/DWM frame against recorded target work area. Invisible resize borders may extend native GetWindowRect beyond that area.'
        RestoreAnchorAssessment = 'Raw WINDOWPLACEMENT normal bounds are retained in their native coordinate space; independently verify physical restore origin (2700,-200) without treating maximized Left/Top as that origin.'
        MaximumOnePrimaryObserved = ($snapshot.MaximumVisiblePrimaryWindows -eq 1)
        ObservationLimit = 'Window enumeration is sampled; SHOW event delivery is asynchronous. Maximized first presentation and restore placement are separate checks. This is native evidence, not business or recovery acceptance.'
    } | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $evidenceRoot 'native-observation.json') -Encoding utf8
}
catch {
    [pscustomobject]@{Utc=[DateTimeOffset]::UtcNow; SafeError=$_.Exception.GetType().Name; HResult=$_.Exception.HResult; Passed=$false} |
        ConvertTo-Json | Set-Content -LiteralPath (Join-Path $evidenceRoot 'observer-failure.json') -Encoding utf8
    throw
}
finally {
    if ($null -ne $observer) { $observer.Dispose() }
}
