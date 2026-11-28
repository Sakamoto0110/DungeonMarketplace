param(
    [string]$DataDirectory = 'C:\Users\Nekovih\dev\DungeonMarketplace\work\fresh-demo\installation-20261125-01',
    [string]$Publication = 'C:\Users\Nekovih\dev\DungeonMarketplace\work\desktop-publish\fresh-demo-delivery-20261128-19',
    [switch]$Initialize,
    [switch]$WithEmulator,
    [switch]$DevelopmentTools,
    [switch]$WithoutOptionalObservers,
    [switch]$AutomaticQualificationClose,
    [string]$QualificationDirectory,
    [string]$Scenario,
    [string]$QualificationCrashOutput,
    [string]$QualificationMediaSource,
    [ValidateRange(0,60)][int]$EmulatorObservationSeconds = 0,
    [switch]$ObserveHostStatus,
    [switch]$McpQualification,
    [string]$McpLease
)
$ErrorActionPreference = 'Stop'
$executable = Join-Path $Publication 'DungeonMarketplace.Desktop.exe'
if (-not (Test-Path -LiteralPath $executable)) { throw 'Publish the fresh demo candidate first.' }
$executable = [IO.Path]::GetFullPath($executable)
$hostExecutable = [IO.Path]::GetFullPath((Join-Path $Publication 'NekoLib.Watchdog.Host\NekoLib.Watchdog.Host.exe'))
function Get-OwnedFamily {
    @(Get-CimInstance Win32_Process | Where-Object { $_.ExecutablePath -eq $executable -or $_.ExecutablePath -eq $hostExecutable })
}
if (@(Get-OwnedFamily).Count -gt 0) { throw 'This publication already has a running target or Host; preserve that session.' }
$seenTargets = [Collections.Generic.HashSet[int]]::new()
$seenHosts = [Collections.Generic.HashSet[int]]::new()
$familyClosed = $false
$emulatorStopped = $false
$application = $null
$emulatorProcess = $null
$streamTasks = [Collections.Generic.List[object]]::new()
if (-not ('DungeonMarketplace.Tools.SafeStreamDrain' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.IO;
using System.Threading.Tasks;
namespace DungeonMarketplace.Tools {
    public sealed class SafeStreamSummary { public long CharacterCount; public bool RawContentSuppressed = true; }
    public static class SafeStreamDrain {
        public static async Task<SafeStreamSummary> ConsumeAsync(StreamReader reader) {
            var buffer = new char[2048]; long total = 0; int count;
            while ((count = await reader.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false)) > 0) {
                total += count; Array.Clear(buffer, 0, count);
            }
            return new SafeStreamSummary { CharacterCount = total };
        }
    }
}
'@
}
function Start-OwnedProcess([string]$Path, [string[]]$Arguments, [bool]$AllowProvisioningCredential) {
    $start = [Diagnostics.ProcessStartInfo]::new($Path)
    $start.UseShellExecute = $false; $start.CreateNoWindow = $true; $start.WindowStyle = [Diagnostics.ProcessWindowStyle]::Hidden
    $start.RedirectStandardOutput = $true; $start.RedirectStandardError = $true
    foreach ($argument in $Arguments) { [void]$start.ArgumentList.Add($argument) }
    if (-not $AllowProvisioningCredential) { [void]$start.Environment.Remove('NEKOLIB_SQLSERVER_PASSWORD'); [void]$start.Environment.Remove('SQLCMDPASSWORD') }
    $process = [Diagnostics.Process]::Start($start)
    $streamTasks.Add([pscustomobject]@{Pid=$process.Id;Stream='stdout';Task=[DungeonMarketplace.Tools.SafeStreamDrain]::ConsumeAsync($process.StandardOutput)})
    $streamTasks.Add([pscustomobject]@{Pid=$process.Id;Stream='stderr';Task=[DungeonMarketplace.Tools.SafeStreamDrain]::ConsumeAsync($process.StandardError)})
    return $process
}
$launchArguments = @('--data-dir', $DataDirectory)
if ($Initialize) { $launchArguments += '--initialize-fresh-demo' }
if ($WithoutOptionalObservers) { $launchArguments += '--no-optional-observers' }
if ($QualificationCrashOutput) { if (-not $DevelopmentTools -or -not $QualificationDirectory) { throw 'Synthetic qualification is required for an incident-output fault.' }; $launchArguments += @('--qualification-crash-output', $QualificationCrashOutput) }
if ($DevelopmentTools) { $launchArguments += '--synthetic-demo-tools' }
if ($QualificationDirectory) { $launchArguments += @('--qualification-run', $QualificationDirectory); if (-not $AutomaticQualificationClose) { $launchArguments += '--qualification-manual-close' } }
if ($QualificationMediaSource) { if (-not $QualificationDirectory) { throw 'Media override requires an explicit qualification directory.' }; $launchArguments += @('--qualification-media-source', $QualificationMediaSource) }
if ($Scenario) { $launchArguments += @('--qualification-scenario', $Scenario) }
if ($McpQualification) {
    if (-not $QualificationDirectory -or -not $McpLease -or $Initialize -or $Scenario) { throw 'MCP requires a run directory and new protected lease, without initialization or an internal campaign.' }
    $launchArguments += @('--qualification-mcp','--qualification-mcp-lease',$McpLease)
}
if ($WithEmulator) {
    $releasePath = 'C:\Users\Nekovih\dev\DungeonMarketplace\work\integrations\emulator-v1.2.1\NekoPcbEmulator.App.exe'
    if ((Get-FileHash -LiteralPath $releasePath -Algorithm SHA256).Hash -ne '6B84A438463833AD76438AC0F63C675B8F6F2945AD9DA16C8B64E922638C5477') { throw 'Emulator release hash mismatch.' }
    $existing = Get-Process -Name 'NekoPcbEmulator.App' -ErrorAction SilentlyContinue
    if ($existing) { throw 'An emulator is already running; preserve that session.' }
    $emulatorProcess = Start-OwnedProcess $releasePath @('--serial','--com-a','COM5','--com-b','COM4','--power','all','--no-main') $false
    Start-Sleep -Milliseconds 1200
    $launchArguments += @('--emulator-pid', $emulatorProcess.Id)
}
try {
    $application = Start-OwnedProcess $executable $launchArguments ([bool]$Initialize)
    Write-Output ('Marketplace PID: ' + $application.Id)
    [void]$seenTargets.Add($application.Id)
    $quiet = [Diagnostics.Stopwatch]::StartNew()
    $statusClock = [Diagnostics.Stopwatch]::StartNew(); $statusProcess = $null; $statusIndex = 0
    $statusProbe = Join-Path $PSScriptRoot 'DungeonMarketplace.FunctionalProbe\bin\Release\net9.0-windows\win-x64\DungeonMarketplace.FunctionalProbe.dll'
    if ($ObserveHostStatus -and (-not $QualificationDirectory -or -not (Test-Path -LiteralPath $statusProbe))) { throw 'Build the read-only functional probe and supply an evidence directory for Host observation.' }
    while ($true) {
        $family = @(Get-OwnedFamily)
        foreach ($member in $family) {
            if ($member.ExecutablePath -eq $executable) { [void]$seenTargets.Add([int]$member.ProcessId) }
            else { [void]$seenHosts.Add([int]$member.ProcessId) }
        }
        if ($ObserveHostStatus -and $family.Count -gt 0 -and $statusClock.ElapsedMilliseconds -ge 1000 -and (-not $statusProcess -or $statusProcess.HasExited)) {
            $statusIndex++; $statusClock.Restart()
            $statusFile = Join-Path $QualificationDirectory ('host-status-{0:D4}.json' -f $statusIndex)
            $statusProcess = Start-OwnedProcess (Get-Command dotnet).Source @($statusProbe,'watchdog-status',$executable,$statusFile) $false
        }
        # The Host may replace the initial PID. Keep the same owned emulator/anchor alive
        # until every exact-path target and its Host have closed, with a quiet boundary.
        if ($family.Count -gt 0 -or -not $application.HasExited) { $quiet.Restart() }
        elseif ($quiet.Elapsed.TotalSeconds -ge 2) { $familyClosed = $true; break }
        Start-Sleep -Milliseconds 250
    }
    if ($statusProcess -and -not $statusProcess.HasExited) { if (-not $statusProcess.WaitForExit(5000)) { $statusProcess.Kill(); $statusProcess.WaitForExit() } }
    if ($emulatorProcess -and $EmulatorObservationSeconds -gt 0) { Start-Sleep -Seconds $EmulatorObservationSeconds }
    $application.Refresh()
    if ($application.ExitCode -ne 0 -and $seenTargets.Count -lt 2) { throw ('Marketplace exited without observed replacement; code ' + $application.ExitCode) }
}
finally {
    # Never tear the physical dependency out from under a replacement target. On an
    # interrupted runner, preserve and report an active family instead of killing it.
    $remaining = @(Get-OwnedFamily)
    if ($emulatorProcess -and -not $emulatorProcess.HasExited -and $remaining.Count -eq 0) {
        $emulatorProcess.Refresh()
        if ($emulatorProcess.Path -eq $releasePath) { Stop-Process -Id $emulatorProcess.Id; $emulatorProcess.WaitForExit(); $emulatorStopped = $true }
    }
    if ($QualificationDirectory) {
        $safeStreams=@($streamTasks|ForEach-Object {if(-not $_.Task.IsCompleted){[void]$_.Task.Wait(1000)};[pscustomobject]@{Pid=$_.Pid;Stream=$_.Stream;Complete=$_.Task.IsCompleted;RawContentSuppressed=$true;CharacterCount=if($_.Task.Status -eq 'RanToCompletion'){$_.Task.Result.CharacterCount}else{$null}}})
        [pscustomobject]@{Utc=[DateTimeOffset]::UtcNow;InitialPid=if($application){$application.Id}else{$null};InitialExitCode=if($application -and $application.HasExited){$application.ExitCode}else{$null};ObservedTargetPids=@($seenTargets);ObservedHostPids=@($seenHosts);EmulatorPid=if($emulatorProcess){$emulatorProcess.Id}else{$null};FamilyClosed=$familyClosed;EmulatorStoppedAfterFamilyClosed=$emulatorStopped;RemainingExactFamily=@($remaining|Select-Object Name,ProcessId,ExecutablePath);RawClrStreamsPersisted=$false;SafeStreams=$safeStreams} |
            ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $QualificationDirectory 'launcher-ownership.json')
    }
}
