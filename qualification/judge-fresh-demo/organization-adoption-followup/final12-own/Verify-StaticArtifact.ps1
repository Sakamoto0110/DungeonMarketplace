$ErrorActionPreference='Stop'
$root='C:\Users\Nekovih\dev\DungeonMarketplace'
$packet=Join-Path $root 'qualification\desktop\organization-adoption-20261125-01\final12'
$publication=Join-Path $root 'work\desktop-publish\fresh-demo-delivery-20261125-12'
$oldRoot=Join-Path $root 'qualification\desktop\catalog-stock-followup-20261125-01\final11\reviewed-source'
function Sha([string]$p){(Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash}
function JsonSave([string]$p,$x){$x|ConvertTo-Json -Depth 20|Set-Content -LiteralPath $p -Encoding utf8}
$source=Get-Content -Raw -LiteralPath (Join-Path $packet 'source-manifest.json')|ConvertFrom-Json
$output=Get-Content -Raw -LiteralPath (Join-Path $packet 'output-manifest.json')|ConvertFrom-Json
$sourceCheck=@(foreach($row in $source){$p=Join-Path $root $row.Path;[pscustomobject]@{Path=$row.Path;Match=((Get-Item -LiteralPath $p).Length-eq$row.Bytes-and(Sha $p)-eq$row.Sha256)}})
$outputCheck=@(foreach($row in $output){$p=Join-Path $publication $row.Path;[pscustomobject]@{Path=$row.Path;Match=((Get-Item -LiteralPath $p).Length-eq$row.Bytes-and(Sha $p)-eq$row.Sha256)}})
$zip=[IO.Compression.ZipFile]::OpenRead((Join-Path $packet 'reviewed-source.zip'))
try{$archiveCheck=@(foreach($row in $source){$e=$zip.GetEntry($row.Path.Replace('\','/'));if(!$e){throw "Archive entry absent: $($row.Path)"};$s=$e.Open();try{$h=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($s))}finally{$s.Dispose()};[pscustomobject]@{Path=$row.Path;Match=($e.Length-eq$row.Bytes-and$h-eq$row.Sha256)}})}finally{$zip.Dispose()}
$ledger=Get-Content -Raw -LiteralPath (Join-Path $packet 'move-ledger.json')|ConvertFrom-Json
$ledgerCheck=@(foreach($row in $ledger){[pscustomobject]@{OldPath=$row.OldPath;NewPath=$row.NewPath;Classification=$row.Classification;OldMatch=((Sha (Join-Path $oldRoot $row.OldPath))-eq$row.OldSha256);NewMatch=((Sha (Join-Path $root $row.NewPath))-eq$row.NewSha256);PureBytesMatch=if($row.Classification-in@('PureMove','UnmovedIdentity')){$row.OldSha256-eq$row.NewSha256}else{$null}}})
$authored=@(Get-ChildItem -LiteralPath (Join-Path $root 'src'),(Join-Path $root 'tests'),(Join-Path $root 'tools') -Filter '*.cs' -Recurse -File|Where-Object FullName -NotMatch '\\(bin|obj)\\'|ForEach-Object{[IO.Path]::GetRelativePath($root,$_.FullName).Replace('\','/')})
$oldAuthored=@(Get-ChildItem -LiteralPath (Join-Path $oldRoot 'src'),(Join-Path $oldRoot 'tests'),(Join-Path $oldRoot 'tools') -Filter '*.cs' -Recurse -File|Where-Object FullName -NotMatch '\\(bin|obj)\\'|ForEach-Object{[IO.Path]::GetRelativePath($oldRoot,$_.FullName).Replace('\','/')})
$oldCovered=@($ledger.OldPath|Sort-Object -Unique)
$newCovered=@($ledger.NewPath|Sort-Object -Unique)
$summary=[ordered]@{Utc=[DateTimeOffset]::UtcNow.ToString('o');SourceCount=$source.Count;SourceMismatches=@($sourceCheck|Where-Object Match -eq $false).Count;OutputCount=$output.Count;OutputMismatches=@($outputCheck|Where-Object Match -eq $false).Count;ArchiveCount=$archiveCheck.Count;ArchiveMismatches=@($archiveCheck|Where-Object Match -eq $false).Count;LedgerRows=$ledger.Count;LedgerMismatches=@($ledgerCheck|Where-Object{!$_.OldMatch-or!$_.NewMatch-or$_.PureBytesMatch-eq$false}).Count;OldAuthored=$oldAuthored.Count;CurrentAuthored=$authored.Count;OldUnaccounted=@($oldAuthored|Where-Object{$_-notin$oldCovered});NewAdditions=@($authored|Where-Object{$_-notin$newCovered});LedgerTargetsAbsent=@($newCovered|Where-Object{$_-notin$authored});ExeSha256=Sha (Join-Path $publication 'DungeonMarketplace.Desktop.exe');DesktopSha256=Sha (Join-Path $publication 'DungeonMarketplace.Desktop.dll');SourceManifestSha256=Sha (Join-Path $packet 'source-manifest.json');OutputManifestSha256=Sha (Join-Path $packet 'output-manifest.json');ArchiveSha256=Sha (Join-Path $packet 'reviewed-source.zip');LedgerSha256=Sha (Join-Path $packet 'move-ledger.json')}
JsonSave (Join-Path $PSScriptRoot 'source-check.json') $sourceCheck
JsonSave (Join-Path $PSScriptRoot 'output-check.json') $outputCheck
JsonSave (Join-Path $PSScriptRoot 'archive-check.json') $archiveCheck
JsonSave (Join-Path $PSScriptRoot 'ledger-check.json') $ledgerCheck
JsonSave (Join-Path $PSScriptRoot 'static-identity.json') $summary
$summary|ConvertTo-Json -Depth 8
if($summary.SourceMismatches-or$summary.OutputMismatches-or$summary.ArchiveMismatches-or$summary.LedgerMismatches-or$summary.OldUnaccounted.Count-or$summary.LedgerTargetsAbsent.Count){throw 'Static identity mismatch'}
