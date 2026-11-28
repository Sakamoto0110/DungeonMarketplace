$ErrorActionPreference = 'Stop'
$databaseName = 'DungeonMarketplace_CoreData_de82ee09893d'
$loginName = 'dmp_core_de82ee09893d'
$credential = [Environment]::GetEnvironmentVariable('NEKOLIB_SQLSERVER_PASSWORD')
if ([string]::IsNullOrEmpty($credential)) { throw 'Prepared SQL credential route unavailable' }
$previous = [Environment]::GetEnvironmentVariable('SQLCMDPASSWORD')
try {
    [Environment]::SetEnvironmentVariable('SQLCMDPASSWORD',$credential)
    $query = "SET NOCOUNT ON; SELECT N'$databaseName' AS DatabaseName,(SELECT state_desc FROM sys.databases WHERE name=N'$databaseName') AS DatabaseState,(SELECT COUNT(*) FROM sys.dm_exec_sessions WHERE is_user_process=1 AND (database_id=DB_ID(N'$databaseName') OR login_name=N'$loginName')) AS ScopedSessions FOR JSON PATH, WITHOUT_ARRAY_WRAPPER;"
    $raw = @(& sqlcmd -S '127.0.0.1,1433' -U sa -C -d master -h -1 -W -w 65535 -b -l 5 -t 10 -Q $query 2>&1)
    if ($LASTEXITCODE -ne 0) { throw 'Read-only core SQL inspection failed' }
    $facts = ($raw -join '') | ConvertFrom-Json
}
finally { [Environment]::SetEnvironmentVariable('SQLCMDPASSWORD',$previous); $credential=$null }
$result = [ordered]@{ Utc=[DateTime]::UtcNow.ToString('o'); Sql=$facts; Passed=($facts.DatabaseState -eq 'ONLINE' -and $facts.ScopedSessions -eq 0); Scope='SELECT-only final scoped session inspection for the own B03 retained Core fixture; no provider startup, server stop, reset or credential disclosure.' }
$result | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'own-core-sql-closure.json') -Encoding utf8
$result | ConvertTo-Json -Depth 5
if (-not $result.Passed) { throw 'Core scoped SQL closure not established' }
