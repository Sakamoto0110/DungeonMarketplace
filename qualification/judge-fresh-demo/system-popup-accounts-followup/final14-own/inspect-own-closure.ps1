param([Parameter(Mandatory)][string]$DatabaseName,[Parameter(Mandatory)][string]$Output)
$ErrorActionPreference = 'Stop'
if ($DatabaseName -notmatch '^DungeonMarketplace_FreshDemo_([0-9a-f]{16})$') { throw 'Unexpected catalog qualification database name' }
$catalogSuffix = $Matches[1]
$catalogPassword = [Environment]::GetEnvironmentVariable('NEKOLIB_SQLSERVER_PASSWORD')
if ([string]::IsNullOrEmpty($catalogPassword)) { throw 'The existing SQL credential environment route is unavailable' }
$previousSqlPassword = [Environment]::GetEnvironmentVariable('SQLCMDPASSWORD')
try {
    [Environment]::SetEnvironmentVariable('SQLCMDPASSWORD',$catalogPassword)
    $query = "SET NOCOUNT ON; SELECT N'$DatabaseName' AS DatabaseName,(SELECT state_desc FROM sys.databases WHERE name=N'$DatabaseName') AS DatabaseState,(SELECT COUNT(*) FROM sys.dm_exec_sessions WHERE is_user_process=1 AND (database_id=DB_ID(N'$DatabaseName') OR login_name=N'dmp_demo_$catalogSuffix')) AS ScopedSessions FOR JSON PATH, WITHOUT_ARRAY_WRAPPER;"
    $raw = @(& sqlcmd -S '127.0.0.1,1433' -U sa -C -d master -h -1 -W -w 65535 -b -l 5 -t 10 -Q $query 2>&1)
    if ($LASTEXITCODE -ne 0) { throw 'Read-only scoped SQL closure query failed' }
    $sqlFacts = ($raw -join '') | ConvertFrom-Json
}
finally { [Environment]::SetEnvironmentVariable('SQLCMDPASSWORD',$previousSqlPassword) }
$containerStatus = @(& docker inspect --format '{{.State.Status}}' nekolib-sqlserver 2>&1)
if ($LASTEXITCODE -ne 0) { throw 'Shared SQL container status inspection failed' }
$runtime = @(Get-CimInstance Win32_Process | Where-Object { $_.ExecutablePath -and $_.ExecutablePath.StartsWith('C:\Users\Nekovih\dev\DungeonMarketplace\', [StringComparison]::OrdinalIgnoreCase) } | Select-Object ProcessId,Name,ExecutablePath)
$result = [pscustomobject]@{
    Utc=[DateTimeOffset]::UtcNow.ToString('o');Sql=$sqlFacts;SharedContainer=($containerStatus -join '').Trim();Runtime=$runtime
    Passed=($sqlFacts.DatabaseState -eq 'ONLINE' -and $sqlFacts.ScopedSessions -eq 0 -and ($containerStatus -join '').Trim() -eq 'running' -and $runtime.Count -eq 0)
    Scope='SELECT-only sys.databases/sys.dm_exec_sessions and container status inspection. Existing credential environment restored. Runtime filtering is limited to the consumer repository path, excluding unrelated NekoLib smoke processes. No server/container stop, database reset or product input.'
}
$result | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $Output -Encoding utf8
$result | Select-Object Utc,Sql,SharedContainer,Passed | ConvertTo-Json -Depth 4
if (-not $result.Passed) { exit 1 }

