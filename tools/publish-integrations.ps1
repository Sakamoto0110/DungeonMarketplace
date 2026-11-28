param([ValidatePattern('^[a-zA-Z0-9-]{1,36}$')][string]$BuildId='integrations-final-20261125-01')
$ErrorActionPreference='Stop'
$taskRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$taskPublished=Join-Path $taskRoot ('work\core-data-publish\'+$BuildId)
$taskEvidence=Join-Path $taskRoot ('qualification\integrations\builds\'+$BuildId)
if((Test-Path -LiteralPath $taskPublished)-or(Test-Path -LiteralPath $taskEvidence)){throw 'Fresh BuildId required; prior output retained.'}
New-Item -ItemType Directory -Path $taskEvidence | Out-Null
Push-Location -LiteralPath $taskRoot
try{
    & dotnet restore DungeonMarketplace.sln --configfile NuGet.Config --locked-mode --verbosity minimal *> (Join-Path $taskEvidence 'restore.log')
    if($LASTEXITCODE -ne 0){throw 'Locked restore failed; retained log.'}
    & dotnet build DungeonMarketplace.sln -c Release --no-restore --verbosity minimal *> (Join-Path $taskEvidence 'build.log')
    if($LASTEXITCODE -ne 0){throw 'Build failed; retained log.'}
    & dotnet publish tests\DungeonMarketplace.Core.Data.Tests\DungeonMarketplace.Core.Data.Tests.csproj -c Release --no-restore --self-contained false -o $taskPublished --verbosity minimal *> (Join-Path $taskEvidence 'publish.log')
    if($LASTEXITCODE -ne 0){throw 'Publish failed; retained log.'}
    $taskNames=@('DungeonMarketplace.Core.dll','DungeonMarketplace.Persistence.dll','DungeonMarketplace.Integrations.dll','DungeonMarketplace.Core.Data.Tests.dll','DungeonMarketplace.Core.Data.Tests.exe')
    $taskFiles=foreach($taskName in $taskNames){$taskFile=Get-Item -LiteralPath (Join-Path $taskPublished $taskName);[pscustomobject]@{Path=$taskFile.FullName;Bytes=$taskFile.Length;Sha256=(Get-FileHash -LiteralPath $taskFile.FullName -Algorithm SHA256).Hash}}
    [pscustomobject]@{CapturedBeforeRunsUtc=[DateTime]::UtcNow.ToString('o');BuildId=$BuildId;Files=$taskFiles} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $taskEvidence 'run-inputs.json') -Encoding utf8
    Write-Output ('Published exact integration qualification driver: '+$taskPublished)
}
finally{Pop-Location}
