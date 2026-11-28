param([Parameter(Mandatory)][string]$Stage)
$ErrorActionPreference='Stop'
$repo='C:\Users\Nekovih\dev\DungeonMarketplace'
$packet=Join-Path $repo 'qualification/desktop/catalog-allocation-20261128-01/final17'
$pub=Join-Path $repo 'work/desktop-publish/fresh-demo-delivery-20261128-17'
$tools=Join-Path $repo 'work/desktop-publish/fresh-demo-tools-20261128-17-final'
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
 'source-manifest.json'='5D976C83C57A2D550D8341918EA6B53E06DD32858539E5FD64CA9FAF4C5519FE'
 'output-manifest.json'='CA0940EC517B645F311DC1C605C6DA39139D45C1F0F7C289026D0C1463CF5966'
 'mcp-tools-manifest.json'='719E96A3B2D8A1946121FC7AD6155CA6D6D87BD97A33826A038E363D6F91BD60'
 'reviewed-source.zip'='4A69F35E781CE3D96128717EFD2AA41520EEE77E77D030D34A8AC5A18E90A438'
}
foreach($entry in $bindings.GetEnumerator()){if((Get-FileHash -LiteralPath (Join-Path $packet $entry.Key) -Algorithm SHA256).Hash-ne$entry.Value){$bad.Add('Packet binding:'+ $entry.Key)}}
$desktop=(Get-FileHash -LiteralPath (Join-Path $pub 'DungeonMarketplace.Desktop.dll') -Algorithm SHA256).Hash
if($desktop-ne'F8183F68681BA633231B03465ACBFCC6FA27B8B9355D20BED87F1776F5591292'){$bad.Add('Desktop binding')}
$result=[ordered]@{Utc=[datetime]::UtcNow.ToString('o');Stage=$Stage;Passed=$bad.Count-eq0;Source=@($source).Count;Archive=$zipCount;Application=@($output).Count;ActualApplication=@(Get-ChildItem -LiteralPath $pub -File -Recurse).Count;Tools=@($toolEntries).Count;ActualTools=@(Get-ChildItem -LiteralPath $tools -File -Recurse).Count;DesktopSHA256=$desktop;Mismatches=$bad}
ConvertTo-Json -InputObject $result -Depth 8|Set-Content -LiteralPath (Join-Path $PSScriptRoot ($Stage+'-artifact.json')) -Encoding utf8
$result|ConvertTo-Json -Depth 5
if(-not$result.Passed){throw 'Frozen artifact identity mismatch'}


