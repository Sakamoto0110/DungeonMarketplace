param([Parameter(Mandatory)][string]$Stage)
$ErrorActionPreference='Stop'
$repo='C:\Users\Nekovih\dev\DungeonMarketplace'
$packet=Join-Path $repo 'qualification/desktop/stock-inline-restock-20261128-01/final16'
$pub=Join-Path $repo 'work/desktop-publish/fresh-demo-delivery-20261128-16'
$tools=Join-Path $repo 'work/desktop-publish/fresh-demo-tools-20261128-16-final'
$source=Get-Content -LiteralPath (Join-Path $packet 'source-manifest.json') -Raw|ConvertFrom-Json
$output=Get-Content -LiteralPath (Join-Path $packet 'output-manifest.json') -Raw|ConvertFrom-Json
$toolEntries=Get-Content -LiteralPath (Join-Path $packet 'mcp-tools-manifest.json') -Raw|ConvertFrom-Json
$bad=[Collections.Generic.List[string]]::new()
foreach($group in @(@{Name='Source';Root=$repo;Items=$source},@{Name='Application';Root=$pub;Items=$output},@{Name='Tools';Root=$tools;Items=$toolEntries})){
 foreach($entry in $group.Items){$file=Join-Path $group.Root $entry.Path;if(-not(Test-Path -LiteralPath $file) -or (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -ne $entry.Sha256){$bad.Add($group.Name+':'+$entry.Path)}}
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip=[IO.Compression.ZipFile]::OpenRead((Join-Path $packet 'reviewed-source.zip'))
try{foreach($entry in $source){$z=$zip.GetEntry($entry.Path.Replace('\','/'));if($null-eq$z){$bad.Add('ZIP missing:'+ $entry.Path);continue};$stream=$z.Open();try{$hash=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream));if($hash-ne$entry.Sha256){$bad.Add('ZIP:'+ $entry.Path)}}finally{$stream.Dispose()}};$zipCount=@($zip.Entries|Where-Object{$_.Name}).Count}finally{$zip.Dispose()}
$bindings=@{
 'source-manifest.json'='09A6F3E7E8EF8F21D2EDDFB2A58C43B155AD30A19E24134E3007C2C982325D2D'
 'output-manifest.json'='95A2A860FF7037C7F3210B5969E5A1586116B72C42C1D01126978EEA41D6BB94'
 'mcp-tools-manifest.json'='530885C1FD7DC054FBC022A62BA0E110A95351181A56D67BDCDD2A239D22C6FE'
 'reviewed-source.zip'='A37DC6CD37D23884C9E3D9EDD1414B73FD4F2AC5F81B36B2625EF93C784CBAEA'
}
foreach($entry in $bindings.GetEnumerator()){if((Get-FileHash -LiteralPath (Join-Path $packet $entry.Key) -Algorithm SHA256).Hash-ne$entry.Value){$bad.Add('Packet binding:'+ $entry.Key)}}
$desktop=(Get-FileHash -LiteralPath (Join-Path $pub 'DungeonMarketplace.Desktop.dll') -Algorithm SHA256).Hash
if($desktop-ne'0599E770E3FFBD98AAD8C21DEA28915A975A5BF408B558CEA869DD7589826EDC'){$bad.Add('Desktop binding')}
$result=[ordered]@{Utc=[datetime]::UtcNow.ToString('o');Stage=$Stage;Passed=$bad.Count-eq0;Source=@($source).Count;Archive=$zipCount;Application=@($output).Count;ActualApplication=@(Get-ChildItem -LiteralPath $pub -File -Recurse).Count;Tools=@($toolEntries).Count;ActualTools=@(Get-ChildItem -LiteralPath $tools -File -Recurse).Count;DesktopSHA256=$desktop;Mismatches=$bad}
ConvertTo-Json -InputObject $result -Depth 8|Set-Content -LiteralPath (Join-Path $PSScriptRoot ($Stage+'-artifact.json')) -Encoding utf8
$result|ConvertTo-Json -Depth 5
if(-not$result.Passed){throw 'Frozen artifact identity mismatch'}
