param([Parameter(Mandatory)][string]$Name,[string]$Lease='C:\Users\Nekovih\dev\DungeonMarketplace\qualification\desktop\mcp-navigation-history-20261128-01\judge-final15b-01\bridge.dpapi')
$ErrorActionPreference = 'Stop'
if($Name -notmatch '^[A-Za-z0-9-]+$'){throw 'Bounded own script name required'}
$calls = Join-Path $PSScriptRoot ('calls\'+$Name+'.calls.json')
$output = Join-Path $PSScriptRoot ($Name+'-transcript.json')
if(Test-Path -LiteralPath $output){throw 'Preserve existing transcript; use a new adaptive script name'}
& 'C:\Users\Nekovih\dev\DungeonMarketplace\work\desktop-publish\fresh-demo-tools-20261128-15\client\DungeonMarketplace.McpClient.exe' 'C:\Users\Nekovih\dev\DungeonMarketplace\work\desktop-publish\fresh-demo-tools-20261128-15\server\DungeonMarketplace.McpServer.exe' $Lease $calls $output
$code = $LASTEXITCODE
$transcript = Get-Content -LiteralPath $output -Raw | ConvertFrom-Json -DateKind String
[ordered]@{Name=$Name;ExitCode=$code;Passed=$transcript.Passed;Complete=$transcript.Complete;Tools=@($transcript.Tools).Count;Calls=@($transcript.Calls).Count;Failed=@($transcript.Calls | Where-Object {-not $_.Passed} | Select-Object Id,Checks,SafeError);FinalPage=$transcript.Calls[-1].Result.structuredContent.data.Page} | ConvertTo-Json -Depth 10
exit $code
