param([Parameter(Mandatory)][string]$ReaderPublication,[Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_-]+\.json$')][string]$OutputName)
$ErrorActionPreference='Stop'
$repo='C:\Users\Nekovih\dev\DungeonMarketplace'
$app=Join-Path $repo 'work/desktop-publish/fresh-demo-delivery-20261128-17'
$fixture=Join-Path $repo 'work/fresh-demo/functional-position-offer17-20261128-01'
$reader=[IO.Path]::GetFullPath($ReaderPublication)
if(-not$reader.StartsWith($repo+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Coordinator-approved reader must be inside the consumer workspace'}
$destination=Join-Path $PSScriptRoot $OutputName
if(Test-Path -LiteralPath $destination){throw 'Preserve existing observer output; choose a new name'}
$bindings=@(foreach($name in @('DungeonMarketplace.Core.dll','DungeonMarketplace.Persistence.dll')){
 [pscustomobject]@{Name=$name;Application=(Get-FileHash -LiteralPath (Join-Path $app $name) -Algorithm SHA256).Hash;Reader=(Get-FileHash -LiteralPath (Join-Path $reader $name) -Algorithm SHA256).Hash}
})
$bindingFile=Join-Path $PSScriptRoot ($OutputName.Replace('.json','-reader-bindings.json'))
if(Test-Path -LiteralPath $bindingFile){throw 'Preserve prior binding evidence'}
ConvertTo-Json -InputObject $bindings|Set-Content -LiteralPath $bindingFile -Encoding utf8
if(@($bindings|Where-Object{$_.Application-ne$_.Reader}).Count){throw 'STOP BEFORE READER EXECUTION: dependency binding differs from frozen app'}
# No provider process is started until every binding above succeeds.
& (Join-Path $reader 'DungeonMarketplace.FunctionalProbe.exe') $fixture $destination offers
if($LASTEXITCODE-ne0){throw 'SELECT-only reader failed; dependent app/SDK steps must not run'}
if(-not(Test-Path -LiteralPath $destination)){throw 'Reader produced no output; stop dependent work'}
Write-Output 'BOUND_SELECT_ONLY_SNAPSHOT_WRITTEN'
