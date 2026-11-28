param(
    [ValidatePattern('^[a-zA-Z0-9-]{1,48}$')]
    [string]$RunId = ('core-data-' + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss'))
)
$ErrorActionPreference='Stop'
$taskProjectRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$taskEvidence=Join-Path $taskProjectRoot ('qualification\core-data\'+$RunId)
$taskFixtures=Join-Path $taskProjectRoot ('work\core-data\'+$RunId)
$taskBuildLogs=Join-Path $taskProjectRoot ('work\core-data-buildlogs\'+$RunId)
$taskPublished=Join-Path $taskProjectRoot ('work\core-data-publish\'+$RunId)
foreach($taskPath in @($taskEvidence,$taskFixtures,$taskBuildLogs,$taskPublished)){if(Test-Path -LiteralPath $taskPath){throw 'Run ID already exists; choose a fresh value. No previous evidence was changed.'}}
New-Item -ItemType Directory -Path $taskBuildLogs | Out-Null
Push-Location -LiteralPath $taskProjectRoot
try{
    & dotnet restore DungeonMarketplace.sln --configfile NuGet.Config --locked-mode --verbosity minimal *> (Join-Path $taskBuildLogs 'restore.log')
    if($LASTEXITCODE -ne 0){throw 'Locked restore failed; see the retained build log.'}
    & dotnet build DungeonMarketplace.sln -c Release --no-restore --verbosity minimal *> (Join-Path $taskBuildLogs 'build.log')
    if($LASTEXITCODE -ne 0){throw 'Build failed; see the retained build log.'}
    & dotnet publish tests\DungeonMarketplace.Core.Data.Tests\DungeonMarketplace.Core.Data.Tests.csproj -c Release --no-restore --self-contained false -o $taskPublished --verbosity minimal *> (Join-Path $taskBuildLogs 'publish.log')
    if($LASTEXITCODE -ne 0){throw 'Headless publish failed; see the retained build log.'}
    $taskInputNames=@('DungeonMarketplace.Core.dll','DungeonMarketplace.Persistence.dll','DungeonMarketplace.Core.Data.Tests.dll','DungeonMarketplace.Core.Data.Tests.exe')
    $taskInputs=foreach($taskName in $taskInputNames){$taskFile=Get-Item -LiteralPath (Join-Path $taskPublished $taskName);[pscustomobject]@{Path=$taskFile.FullName;Bytes=$taskFile.Length;Sha256=(Get-FileHash -LiteralPath $taskFile.FullName -Algorithm SHA256).Hash}}
    [pscustomobject]@{CapturedBeforeRunUtc=[DateTime]::UtcNow.ToString('o');Files=$taskInputs} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $taskBuildLogs 'run-inputs.json') -Encoding utf8
    & (Join-Path $taskPublished 'DungeonMarketplace.Core.Data.Tests.exe') $RunId
    $taskRunExit=$LASTEXITCODE
    if(Test-Path -LiteralPath $taskEvidence){Copy-Item -LiteralPath $taskBuildLogs -Destination (Join-Path $taskEvidence 'build') -Recurse}
    if($taskRunExit -ne 0){throw 'Core/Data qualification failed; review the retained per-case report.'}
    Write-Output ('Headless Core/Data qualification passed: '+$taskEvidence)
}
finally{Pop-Location}
