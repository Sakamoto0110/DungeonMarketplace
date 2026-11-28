param([Parameter(Mandatory)][string]$Name,[string]$Run='judge-final16b-01')
$ErrorActionPreference='Stop'
if($Name-notmatch'^[A-Za-z0-9-]+$'-or$Run-notmatch'^judge-final16b-[0-9]+$'){throw 'Own bounded name required'}
$repo='C:\Users\Nekovih\dev\DungeonMarketplace'
$tools=Join-Path $repo 'work/desktop-publish/fresh-demo-tools-20261128-16-final'
$lease=Join-Path $repo ('qualification/desktop/stock-inline-restock-20261128-01/'+$Run+'/bridge.dpapi')
$calls=Join-Path $PSScriptRoot ('calls/'+$Name+'.calls.json');$output=Join-Path $PSScriptRoot ($Name+'-transcript.json')
if(Test-Path -LiteralPath $output){throw 'Preserve prior transcript; use a new name'}
& (Join-Path $tools 'client/DungeonMarketplace.McpClient.exe') (Join-Path $tools 'server/DungeonMarketplace.McpServer.exe') $lease $calls $output
$code=$LASTEXITCODE
$t=Get-Content -LiteralPath $output -Raw|ConvertFrom-Json -DateKind String
[pscustomobject]@{Name=$Name;ExitCode=$code;Passed=$t.Passed;Complete=$t.Complete;Tools=@($t.Tools).Count;Calls=@($t.Calls).Count;Failed=@($t.Calls|Where-Object{-not$_.Passed}|Select-Object Id,Checks,SafeError);FinalPage=$t.Calls[-1].Result.structuredContent.data.Page}|ConvertTo-Json -Depth 10
exit $code

