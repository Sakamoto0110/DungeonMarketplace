param(
    [ValidatePattern('^[a-zA-Z0-9-]{1,64}$')]
    [string]$RunId = ('t01-' + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss'))
)

$ErrorActionPreference = 'Stop'
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$runRoot = Join-Path $projectRoot ('qualification\foundation\' + $RunId)
if (Test-Path -LiteralPath $runRoot) { throw 'Run directory already exists; choose a new RunId.' }
New-Item -ItemType Directory -Path $runRoot | Out-Null
Push-Location -LiteralPath $projectRoot
try {
    & dotnet restore DungeonMarketplace.sln --configfile NuGet.Config --locked-mode --verbosity minimal *> (Join-Path $runRoot 'restore.log')
    if ($LASTEXITCODE -ne 0) { throw 'Locked restore failed; see the run log.' }
    & dotnet build DungeonMarketplace.sln -c Release --no-restore --verbosity minimal *> (Join-Path $runRoot 'build.log')
    if ($LASTEXITCODE -ne 0) { throw 'Build failed; see the run log.' }
    $probePath = Join-Path $projectRoot 'tools\DungeonMarketplace.FoundationProbe\bin\Release\net9.0-windows\win-x64\DungeonMarketplace.FoundationProbe.exe'
    & $probePath providers (Join-Path $runRoot 'providers') (Join-Path $projectRoot 'work\foundation')
    if ($LASTEXITCODE -ne 0) { throw 'Real provider checks failed; see providers.json.' }
    $publishRoot = Join-Path $projectRoot ('work\foundation\publish\' + $RunId)
    & dotnet publish src\DungeonMarketplace.Desktop\DungeonMarketplace.Desktop.csproj -c Release --no-restore --self-contained false -o $publishRoot --verbosity minimal *> (Join-Path $runRoot 'publish.log')
    if ($LASTEXITCODE -ne 0) { throw 'Publish failed; see the run log.' }
    & $probePath wpf (Join-Path $publishRoot 'DungeonMarketplace.Desktop.exe') (Join-Path $runRoot 'wpf-published')
    if ($LASTEXITCODE -ne 0) { throw 'Published WPF smoke failed; see the application/external observer reports.' }
    Write-Output ('Foundation qualification passed: ' + $runRoot)
}
finally { Pop-Location }
