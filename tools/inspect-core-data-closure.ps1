param(
    [Parameter(Mandatory=$true)][ValidatePattern('^[a-zA-Z0-9-]{1,48}$')][string]$RunId,
    [ValidateRange(1,10)][int]$Attempt=1
)
$ErrorActionPreference='Stop'
$taskRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$taskEvidence=Join-Path $taskRoot ('qualification\core-data\'+$RunId)
$taskResults=Get-Content -LiteralPath (Join-Path $taskEvidence 'results.json') -Raw | ConvertFrom-Json
$taskOutput=Join-Path $taskEvidence ('closure-observation-'+$Attempt.ToString('00')+'.json')
if(Test-Path -LiteralPath $taskOutput){throw 'Closure observation exists; select a fresh Attempt.'}
$taskPassword=[Environment]::GetEnvironmentVariable('NEKOLIB_SQLSERVER_PASSWORD')
if([string]::IsNullOrEmpty($taskPassword)){throw 'Authorized SQL credential route missing.'}
$taskOldSqlPassword=[Environment]::GetEnvironmentVariable('SQLCMDPASSWORD')
try{
    [Environment]::SetEnvironmentVariable('SQLCMDPASSWORD',$taskPassword)
    $taskQuery="SET NOCOUNT ON; SELECT (SELECT COUNT(*) FROM sys.dm_exec_sessions WHERE login_name LIKE N'dmp[_]core[_]%') AS WaveRuntimeSessions, (SELECT state_desc FROM sys.databases WHERE name=N'"+$taskResults.SqlDatabase+"') AS CanonicalDatabaseState FOR JSON PATH,WITHOUT_ARRAY_WRAPPER;"
    $taskSqlRaw=& sqlcmd -S '127.0.0.1,1433' -U sa -C -d master -h -1 -W -w 2000 -Q $taskQuery 2>&1
    if($LASTEXITCODE -ne 0){throw 'Closure SQL metadata query failed; no raw diagnostic emitted.'}
    $taskSql=($taskSqlRaw -join '') | ConvertFrom-Json
}
finally{[Environment]::SetEnvironmentVariable('SQLCMDPASSWORD',$taskOldSqlPassword)}
$taskProcesses=@(Get-CimInstance Win32_Process | Where-Object {
    ($_.Name -like 'DungeonMarketplace*' -or $_.Name -like 'NekoLib.Watchdog.Host*' -or $_.Name -eq 'dotnet.exe') -and
    ($_.ExecutablePath -like ($taskRoot+'\*') -or $_.CommandLine -like ('*'+$taskRoot+'*'))
} | Select-Object ProcessId,Name)
$taskLocks=@(Get-ChildItem -LiteralPath (Join-Path $taskRoot 'work\core-data') -Filter '*.laccdb' -Recurse -File | ForEach-Object {[IO.Path]::GetRelativePath($taskRoot,$_.FullName)})
$taskDocker=@(& docker ps --format '{{.Names}}|{{.Status}}|{{.Ports}}' 2>$null | Where-Object {$_ -match ':1433->'})
if($LASTEXITCODE -ne 0){throw 'Shared-server container metadata query failed.'}
$taskSecrets=[Collections.Generic.List[string]]::new()
$taskSecrets.Add($taskPassword)
$taskCredentialCount=0
foreach($taskProtected in Get-ChildItem -LiteralPath (Join-Path $taskRoot 'work\core-data') -Filter 'sql-credential.dpapi' -Recurse -File){
    $taskPlain=[Security.Cryptography.ProtectedData]::Unprotect([IO.File]::ReadAllBytes($taskProtected.FullName),$null,[Security.Cryptography.DataProtectionScope]::CurrentUser)
    try{$taskSecrets.Add([Text.Encoding]::UTF8.GetString($taskPlain));$taskCredentialCount++}
    finally{[Security.Cryptography.CryptographicOperations]::ZeroMemory($taskPlain)}
}
$taskTextFiles=@(Get-ChildItem -LiteralPath $taskRoot -File)
foreach($taskArea in @('src','tests','tools','contracts','qualification\core-data','qualification\core-data-correction','qualification\integrations')){
    $taskTextFiles+=Get-ChildItem -LiteralPath (Join-Path $taskRoot $taskArea) -Recurse -File | Where-Object {$_.FullName -notmatch '\\(bin|obj)\\'}
}
$taskScanned=0
$taskFindings=[Collections.Generic.List[string]]::new()
foreach($taskFile in $taskTextFiles | Where-Object {$_.Extension -in '.cs','.ps1','.py','.md','.json','.log','.sql','.props','.config','.csproj','.sln' -or $_.Name -eq 'NuGet.Config'}){
    $taskText=[IO.File]::ReadAllText($taskFile.FullName);$taskScanned++
    foreach($taskSecret in $taskSecrets){if(-not [string]::IsNullOrEmpty($taskSecret) -and $taskText.Contains($taskSecret,[StringComparison]::Ordinal)){$taskFindings.Add([IO.Path]::GetRelativePath($taskRoot,$taskFile.FullName));break}}
}
$taskSecrets.Clear();$taskPassword=$null
$taskPassed=$taskProcesses.Count -eq 0 -and $taskLocks.Count -eq 0 -and $taskSql.WaveRuntimeSessions -eq 0 -and $taskSql.CanonicalDatabaseState -eq 'ONLINE' -and $taskDocker.Count -ge 1 -and $taskFindings.Count -eq 0
[pscustomobject]@{
    Utc=[DateTime]::UtcNow.ToString('o');RunId=$RunId;Passed=$taskPassed
    Scope='Read-only owned-process, all CoreData runtime login sessions, ACE lock files, shared-server running metadata and exact-secret text scan'
    OwnedProcesses=$taskProcesses;AccessLockFiles=$taskLocks;Sql=$taskSql;SharedSqlContainerRunning=$taskDocker
    SecretScan=[pscustomobject]@{FilesScanned=$taskScanned;ScopedApplicationCredentialsChecked=$taskCredentialCount;InfrastructureCredentialChecked=$true;MatchedPaths=@($taskFindings);SecretsPrinted=$false;Scope='Exact authorized infrastructure/generated app values; not a general independent audit'}
} | ConvertTo-Json -Depth 7 | Set-Content -LiteralPath $taskOutput -Encoding utf8
if(-not $taskPassed){throw 'Closure observation failed; see safe structured evidence.'}
Write-Output ('Closure observation passed: '+$taskOutput)
