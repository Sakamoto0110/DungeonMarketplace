param([Parameter(Mandatory)][string]$Output)
$ErrorActionPreference = 'Stop'
$repositoryRoot = 'C:\Users\Nekovih\dev\DungeonMarketplace'
$coordination = Join-Path $repositoryRoot 'qualification\coordination\stock-inline-restock-20261128-01'
$baseline = Get-Content -LiteralPath (Join-Path $coordination 'prepared-six-file-baseline.json') -Raw | ConvertFrom-Json
$owner = Get-Content -LiteralPath (Join-Path $repositoryRoot 'qualification\desktop\stock-inline-restock-20261128-01\final16\runtime-handoff.json') -Raw | ConvertFrom-Json
$checks = [System.Collections.Generic.List[object]]::new()
foreach ($entry in $baseline.Files) {
    $path = Join-Path $baseline.Root $entry.Path
    $file = Get-Item -LiteralPath $path
    $checks.Add([pscustomobject]@{ Scope='Prepared original baseline16'; Path=$entry.Path; Passed=($file.Length -eq $entry.Bytes -and (Get-FileHash -LiteralPath $path).Hash -eq $entry.Sha256) })
}
foreach ($fixture in $owner.Fixtures) {
    foreach ($entry in $fixture.ProtectedFiles) {
        $path = Join-Path $fixture.Path $entry.Path
        $file = Get-Item -LiteralPath $path
        $checks.Add([pscustomobject]@{ Scope=(Split-Path $fixture.Path -Leaf); Path=$entry.Path; Passed=($file.Length -eq $entry.Bytes -and (Get-FileHash -LiteralPath $path).Hash -eq $entry.Sha256) })
    }
}
$exclusive = [System.Collections.Generic.List[object]]::new()
foreach ($fixture in $owner.Fixtures) {
    foreach ($name in @('marketplace.accdb','marketplace.accdb.writer.lock')) {
        $stream = [IO.File]::Open((Join-Path $fixture.Path $name),[IO.FileMode]::Open,[IO.FileAccess]::Read,[IO.FileShare]::None)
        try { $exclusive.Add([pscustomobject]@{ Fixture=(Split-Path $fixture.Path -Leaf); File=$name; Passed=$true }) }
        finally { $stream.Dispose() }
    }
}
$runtime = @(Get-CimInstance Win32_Process | Where-Object {
    $_.ExecutablePath -like "$repositoryRoot\*" -and
    ($_.Name -like 'DungeonMarketplace*' -or $_.Name -like 'NekoPcbEmulator*' -or $_.Name -eq 'NekoLib.Watchdog.Host.exe')
} | Select-Object ProcessId,Name,ExecutablePath)
$container = docker inspect --format '{{.State.Status}}' nekolib-sqlserver
if ($LASTEXITCODE -ne 0) { throw 'Shared SQL container status query failed.' }
$result = [ordered]@{
    Utc=[DateTime]::UtcNow.ToString('o')
    Scope='Hash-only original/protected preservation and closed runtime/file access; no decryption, SQL query, application launch or mutation.'
    Passed=($checks.Count -eq 12 -and @($checks | Where-Object { -not $_.Passed }).Count -eq 0 -and $exclusive.Count -eq 4 -and $runtime.Count -eq 0 -and $container -eq 'running')
    FileIdentityChecks=$checks.ToArray()
    ExclusiveReadChecks=$exclusive.ToArray()
    Runtime=$runtime
    SharedSqlContainer=$container
}
$result | ConvertTo-Json -Depth 7 | Set-Content -LiteralPath $Output -Encoding utf8
$result | ConvertTo-Json -Depth 7
if (-not $result.Passed) { throw 'Final preservation verification failed.' }
