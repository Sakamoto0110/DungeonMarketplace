param([Parameter(Mandatory)][string]$Stage)
$ErrorActionPreference='Stop'
$repo='C:\Users\Nekovih\dev\DungeonMarketplace'
$packet=Join-Path $repo 'qualification/desktop/stock-inline-restock-20261128-01/final16b'
$pub=Join-Path $repo 'work/desktop-publish/fresh-demo-delivery-20261128-16b'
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
 'source-manifest.json'='AA5EE75B6B8DF982AE7189C88F5D7182FA1D44DCCC2463EBB713CC428F6F4807'
 'output-manifest.json'='33FB11B757FD03E32CD5DB7ECD3156A8B97EC22E641D2E45DEE40846D5B40F0E'
 'mcp-tools-manifest.json'='530885C1FD7DC054FBC022A62BA0E110A95351181A56D67BDCDD2A239D22C6FE'
 'reviewed-source.zip'='A194D313B6FFA49A00AFB6BD1FA96EBCE056ABF187CB520D573E1A5EFE9B9163'
}
foreach($entry in $bindings.GetEnumerator()){if((Get-FileHash -LiteralPath (Join-Path $packet $entry.Key) -Algorithm SHA256).Hash-ne$entry.Value){$bad.Add('Packet binding:'+ $entry.Key)}}
$desktop=(Get-FileHash -LiteralPath (Join-Path $pub 'DungeonMarketplace.Desktop.dll') -Algorithm SHA256).Hash
if($desktop-ne'D6302E54B1F6E1746387831075E89609E49B6B9E1D016CF158A50B10F731C840'){$bad.Add('Desktop binding')}
$result=[ordered]@{Utc=[datetime]::UtcNow.ToString('o');Stage=$Stage;Passed=$bad.Count-eq0;Source=@($source).Count;Archive=$zipCount;Application=@($output).Count;ActualApplication=@(Get-ChildItem -LiteralPath $pub -File -Recurse).Count;Tools=@($toolEntries).Count;ActualTools=@(Get-ChildItem -LiteralPath $tools -File -Recurse).Count;DesktopSHA256=$desktop;Mismatches=$bad}
ConvertTo-Json -InputObject $result -Depth 8|Set-Content -LiteralPath (Join-Path $PSScriptRoot ($Stage+'-artifact.json')) -Encoding utf8
$result|ConvertTo-Json -Depth 5
if(-not$result.Passed){throw 'Frozen artifact identity mismatch'}

