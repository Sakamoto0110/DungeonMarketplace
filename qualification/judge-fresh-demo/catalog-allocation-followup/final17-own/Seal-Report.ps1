$ErrorActionPreference='Stop'
$repo='C:\Users\Nekovih\dev\DungeonMarketplace'
$root=$PSScriptRoot
$expectedRoot=Join-Path $repo 'qualification/judge-fresh-demo/catalog-allocation-followup/final17-own'
if([IO.Path]::GetFullPath($root)-ne[IO.Path]::GetFullPath($expectedRoot)){throw 'Wrong independent packet root'}
$manifestPath=Join-Path $root 'evidence-manifest.json'
$sealPath=Join-Path $root 'packet-seal.json'
if((Test-Path -LiteralPath $manifestPath)-or(Test-Path -LiteralPath $sealPath)){throw 'Preserve sealed output; no overwrite'}
& (Join-Path $root 'Check-ArtifactRedaction.ps1')
$red=Get-Content -LiteralPath (Join-Path $root 'artifact-redaction-check.json') -Raw|ConvertFrom-Json
if(-not$red.Passed){throw 'Artifact redaction check failed'}
$closure=Get-Content -LiteralPath (Join-Path $root 'final-closure.json') -Raw|ConvertFrom-Json
$index=@(Get-Content -LiteralPath (Join-Path $root 'transcript-index.json') -Raw|ConvertFrom-Json)
$matrix=Get-Content -LiteralPath (Join-Path $root 'acceptance-matrix.json') -Raw|ConvertFrom-Json
if(-not$closure.Passed-or$closure.Checks.Count-ne153-or$index.Count-ne13-or($index|Measure-Object Calls -Sum).Sum-ne89-or$matrix.Cases.Count-ne21){throw 'Saved result counts differ'}
$bindSpecs=@(
@('Report','qualification/judge-fresh-demo/catalog-allocation-followup/final17-own/independent-review.md',''),
@('AcceptanceMatrix','qualification/judge-fresh-demo/catalog-allocation-followup/final17-own/acceptance-matrix.json',''),
@('FinalClosure153','qualification/judge-fresh-demo/catalog-allocation-followup/final17-own/final-closure.json',''),
@('OwnTranscripts89','qualification/judge-fresh-demo/catalog-allocation-followup/final17-own/transcript-index.json',''),
@('OriginalNative10','qualification/judge-fresh-demo/catalog-allocation-followup/final17-own/native-frame-index.json',''),
@('BoundBeforeFacts','qualification/judge-fresh-demo/catalog-allocation-followup/final17-own/before-app-bound.json',''),
@('BoundAfterFacts','qualification/judge-fresh-demo/catalog-allocation-followup/final17-own/after-app-bound.json',''),
@('OwnActualModules','qualification/judge-fresh-demo/catalog-allocation-followup/final17-own/own-loaded-module-bindings.json',''),
@('BeforeArtifact','qualification/judge-fresh-demo/catalog-allocation-followup/final17-own/before-artifact.json',''),
@('AfterArtifact','qualification/judge-fresh-demo/catalog-allocation-followup/final17-own/after-artifact.json',''),
@('AdditiveReaderIdentity','qualification/judge-fresh-demo/catalog-allocation-followup/final17-own/bound-reader-identity.json',''),
@('SupplementalPostIdentity','qualification/judge-fresh-demo/catalog-allocation-followup/final17-own/after-supplemental-artifacts.json',''),
@('OwnerEvidenceReview73','qualification/judge-fresh-demo/catalog-allocation-followup/final17-own/owner-evidence-review.json',''),
@('InitialUnboundProvenance','qualification/judge-fresh-demo/catalog-allocation-followup/final17-own/initial-orchestration-failure.json',''),
@('ArtifactRedaction','qualification/judge-fresh-demo/catalog-allocation-followup/final17-own/artifact-redaction-check.json',''),
@('FrozenSource','qualification/desktop/catalog-allocation-20261128-01/final17/source-manifest.json','5D976C83C57A2D550D8341918EA6B53E06DD32858539E5FD64CA9FAF4C5519FE'),
@('FrozenApplication','qualification/desktop/catalog-allocation-20261128-01/final17/output-manifest.json','CA0940EC517B645F311DC1C605C6DA39139D45C1F0F7C289026D0C1463CF5966'),
@('FrozenSDK','qualification/desktop/catalog-allocation-20261128-01/final17/mcp-tools-manifest.json','719E96A3B2D8A1946121FC7AD6155CA6D6D87BD97A33826A038E363D6F91BD60'),
@('FrozenFeature191','qualification/desktop/catalog-allocation-20261128-01/final17/feature-tools-manifest.json','593EA720F7C3C8D2E82CECCDB9F9ED0C2C9F0AD228BDE6696372627FF2FB7992'),
@('FrozenZIP','qualification/desktop/catalog-allocation-20261128-01/final17/reviewed-source.zip','4A69F35E781CE3D96128717EFD2AA41520EEE77E77D030D34A8AC5A18E90A438'),
@('FrozenDesktop','work/desktop-publish/fresh-demo-delivery-20261128-17/DungeonMarketplace.Desktop.dll','F8183F68681BA633231B03465ACBFCC6FA27B8B9355D20BED87F1776F5591292'),
@('OwnerREPORT','qualification/desktop/catalog-allocation-20261128-01/final17/REPORT.md','D762E4B67F30C8361E6BB845705E801DDCEFE65350E3C9A623F1EE8F20187604'),
@('OwnerSeal244','qualification/desktop/catalog-allocation-20261128-01/final17/packet-seal.json','62B028939978CB29AB3703CBDA49FA6A21C15918E74F237EAD2F5EEC2FE98BDA'),
@('AdditiveReader50Manifest','qualification/desktop/catalog-allocation-20261128-01/reader-binding17/reader-manifest.json','F65D1FD51E72EC54F5350FA84E9A8123FF87232AC021A11C2198990FE09B4F82'),
@('AdditiveReaderProvenance','qualification/desktop/catalog-allocation-20261128-01/reader-binding17/provenance.json','F79A85EA15B8CD16315199D1896F0F3C793BD6E87DE3311BC1B39D47A1F7325F')
)
$bindings=@(foreach($s in $bindSpecs){$f=Join-Path $repo $s[1];$h=(Get-FileHash -LiteralPath $f -Algorithm SHA256).Hash;if($s[2]-and$h-ne$s[2]){throw ('Frozen binding changed: '+$s[0])};[pscustomobject]@{Name=$s[0];RepositoryRelativePath=$s[1];SHA256=$h}})
$files=@(foreach($f in Get-ChildItem -LiteralPath $root -Recurse -File|Sort-Object FullName){$r=[IO.Path]::GetRelativePath($root,$f.FullName).Replace('\','/');if($r.EndsWith('.dpapi')){throw 'Protected file unexpectedly copied into packet'};[pscustomobject]@{Path=$r;Bytes=$f.Length;SHA256=(Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash}})
$manifest=[pscustomobject]@{Schema='DungeonMarketplace.IndependentEvidenceManifest/1';Delivery='17';Root='qualification/judge-fresh-demo/catalog-allocation-followup/final17-own';Files=$files}
$manifest|ConvertTo-Json -Depth 8|Set-Content -LiteralPath $manifestPath -Encoding utf8
$manifestHash=(Get-FileHash -LiteralPath $manifestPath -Algorithm SHA256).Hash
$seal=[pscustomobject]@{
Schema='DungeonMarketplace.IndependentPacketSeal/1'
Delivery='17'
Utc=[DateTime]::UtcNow.ToString('O')
Disposition='ACCEPTED_SCOPED_WITH_DECLARED_LIMITS'
RuntimeProviderOwnership='EXPLICITLY_RELEASED_ACCEPTED_BEFORE_REPORT_SEAL'
NormalPreparedActivation='PENDING_COORDINATOR_AFTER_VALIDATING_REPORT'
EvidenceManifest=[pscustomobject]@{Path='evidence-manifest.json';SHA256=$manifestHash;Files=$files.Count}
Bindings=$bindings
Results=[pscustomobject]@{PreparedCases=21;PreparedCalls=69;OwnTranscripts=13;OwnMcpCalls=89;PassedOwnExpectations=88;PreservedHarnessExpectationFailures=1;OwnClosureChecks=153;ReviewedOwnerSupplementChecks=73;OwnBusinessAdmissions=0;LocalEvents=74;ExactSQLReceipts=74;NativeOriginalImages=10}
}
$seal|ConvertTo-Json -Depth 10|Set-Content -LiteralPath $sealPath -Encoding utf8
$bad=@()
foreach($f in $files){if((Get-FileHash -LiteralPath (Join-Path $root $f.Path)).Hash-ne$f.SHA256){$bad+=$f.Path}}
if($bad.Count){throw 'Own evidence changed during seal'}
[pscustomobject]@{ReportPath=(Join-Path $root 'independent-review.md');ReportSHA256=(Get-FileHash -LiteralPath (Join-Path $root 'independent-review.md')).Hash;ManifestPath=$manifestPath;ManifestSHA256=$manifestHash;SealPath=$sealPath;SealSHA256=(Get-FileHash -LiteralPath $sealPath).Hash;EvidenceFiles=$files.Count;Bindings=$bindings.Count;Mismatches=$bad}|ConvertTo-Json -Depth 5

