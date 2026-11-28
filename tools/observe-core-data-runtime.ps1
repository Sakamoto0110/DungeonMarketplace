param(
    [Parameter(Mandatory=$true)][ValidatePattern('^[a-zA-Z0-9-]{1,48}$')][string]$RunId,
    [ValidateRange(1,10)][int]$Attempt=1
)
$ErrorActionPreference='Stop'
$taskRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$taskEvidence=Join-Path $taskRoot ('qualification\core-data\'+$RunId)
$taskResult=Get-Content -LiteralPath (Join-Path $taskEvidence 'results.json') -Raw | ConvertFrom-Json
$taskTerminal=($taskResult.Cases | Where-Object Id -eq 'B02-WELCOME').Evidence.Counts.Terminal
$taskDatabase=Join-Path $taskRoot ('work\core-data\'+$RunId+'\identity\local.accdb')
$taskExecutable=Join-Path $taskRoot ('work\core-data-publish\'+$RunId+'\DungeonMarketplace.Core.Data.Tests.exe')
$taskOutput=Join-Path $taskEvidence ('runtime-observation-'+$Attempt.ToString('00')+'.json')
if(Test-Path -LiteralPath $taskOutput){throw 'Runtime observation output exists; choose another Attempt.'}
if(-not ('DungeonMarketplaceRuntimeMetadata' -as [type])){
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class DungeonMarketplaceRuntimeMetadata {
    [DllImport("kernel32.dll", SetLastError=true)] public static extern bool IsWow64Process2(IntPtr process, out ushort processMachine, out ushort nativeMachine);
}
'@
}
$taskStart=[Diagnostics.ProcessStartInfo]::new($taskExecutable)
$taskStart.UseShellExecute=$false;$taskStart.CreateNoWindow=$true;$taskStart.WindowStyle=[Diagnostics.ProcessWindowStyle]::Hidden
$taskStart.RedirectStandardOutput=$true;$taskStart.RedirectStandardError=$true;$taskStart.WorkingDirectory=$taskRoot
$taskStart.Environment.Remove('NEKOLIB_SQLSERVER_PASSWORD') | Out-Null
$taskStart.Environment.Remove('SQLCMDPASSWORD') | Out-Null
$taskStart.ArgumentList.Add('lease');$taskStart.ArgumentList.Add($taskDatabase);$taskStart.ArgumentList.Add($taskTerminal)
$taskProcess=[Diagnostics.Process]::Start($taskStart)
$taskRuntime=$null;$taskNative=0;$taskMachine=0;$taskNativeObserved=$false
$taskTimer=[Diagnostics.Stopwatch]::StartNew()
while(-not $taskProcess.HasExited -and $taskTimer.Elapsed.TotalSeconds -lt 5){
    try{
        $taskProcess.Refresh()
        [UInt16]$taskObservedMachine=0;[UInt16]$taskObservedNative=0
        if([DungeonMarketplaceRuntimeMetadata]::IsWow64Process2($taskProcess.Handle,[ref]$taskObservedMachine,[ref]$taskObservedNative)){
            $taskMachine=$taskObservedMachine;$taskNative=$taskObservedNative;$taskNativeObserved=$true
        }
        $taskModule=$taskProcess.Modules | Where-Object ModuleName -eq 'coreclr.dll' | Select-Object -First 1
        if($taskModule){$taskRuntime=$taskModule.FileName}
    }catch [ComponentModel.Win32Exception]{}catch [InvalidOperationException]{}
    Start-Sleep -Milliseconds 5
}
if(-not $taskProcess.HasExited){$taskProcess.Kill($true)}
$taskProcess.WaitForExit()
$taskPassed=$taskProcess.ExitCode -eq 0 -and $taskRuntime -and $taskNativeObserved -and $taskMachine -eq 0 -and $taskNative -eq 0x8664
[pscustomobject]@{Utc=[DateTime]::UtcNow.ToString('o');Scope='Separate read-only reopen/runtime observation of the exact published binary after the full suite; this is not the original campaign PID';ProcessId=$taskProcess.Id;Executable=$taskExecutable;ActualCoreClrModule=$taskRuntime;NativeMachine=('0x{0:X4}' -f $taskNative);ProcessMachine=('0x{0:X4}' -f $taskMachine);NativeX64=($taskNativeObserved -and $taskMachine -eq 0 -and $taskNative -eq 0x8664);ExitCode=$taskProcess.ExitCode;Headless=$true;ReopenedExistingDatabaseWithoutMigration=$true;InfrastructureCredentialRemoved=$true;Passed=[bool]$taskPassed} | ConvertTo-Json | Set-Content -LiteralPath $taskOutput -Encoding utf8
$taskProcess.Dispose()
Get-Content -LiteralPath $taskOutput
if(-not $taskPassed){throw 'Runtime metadata was not fully observed; see retained result.'}
