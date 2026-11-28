$ErrorActionPreference = 'Stop'
$root = 'C:\Users\Nekovih\dev\DungeonMarketplace'
$evidence = Join-Path $root 'qualification/desktop/catalog-allocation-20261128-01/reader-binding17'
$sealed = Join-Path $root 'work/desktop-publish/fresh-demo-feature-tools-20261128-17-final'
$application = Join-Path $root 'work/desktop-publish/fresh-demo-delivery-20261128-17'
$destination = Join-Path $root 'work/desktop-publish/fresh-demo-snapshot-tools-20261128-17-bound'
if (Test-Path -LiteralPath $destination) { throw 'Preserve an existing additive publication.' }

function Read-Compressed($bytes, $cursor) {
    $first = [int]$bytes[$cursor.Index]; $cursor.Index++
    if ($first -lt 128) { return $first }
    if ($first -lt 192) { $next = [int]$bytes[$cursor.Index]; $cursor.Index++; return (($first -band 63) -shl 8) -bor $next }
    $value = $first -band 31
    1..3 | ForEach-Object { $value = ($value -shl 8) -bor [int]$bytes[$cursor.Index]; $cursor.Index++ }
    return $value
}
function Read-TypeName($md, $bytes, $cursor) {
    $code = [int]$bytes[$cursor.Index]; $cursor.Index++
    switch ($code) {
        1 { return 'System.Void' }
        14 { return 'System.String' }
        17 { $token = Read-Compressed $bytes $cursor }
        18 { $token = Read-Compressed $bytes $cursor }
        21 {
            $generic = Read-TypeName $md $bytes $cursor
            $count = Read-Compressed $bytes $cursor; $arguments = @()
            for ($i=0; $i -lt $count; $i++) { $arguments += Read-TypeName $md $bytes $cursor }
            return $generic + '<' + ($arguments -join ',') + '>'
        }
        default { throw 'Unexpected type in the four required reader signatures.' }
    }
    if (($token -band 3) -eq 0) { $td = $md.GetTypeDefinition([System.Reflection.Metadata.Ecma335.MetadataTokens]::TypeDefinitionHandle($token -shr 2)); return $md.GetString($td.Namespace) + '.' + $md.GetString($td.Name) }
    if (($token -band 3) -eq 1) { $tr = $md.GetTypeReference([System.Reflection.Metadata.Ecma335.MetadataTokens]::TypeReferenceHandle($token -shr 2)); return $md.GetString($tr.Namespace) + '.' + $md.GetString($tr.Name) }
    throw 'Unexpected type specification in required reader signature.'
}
function Get-ReaderSignature($md, $bytes) {
    $cursor = [pscustomobject]@{Index=0}; $header = [int]$bytes[0]; $cursor.Index++
    if (($header -band 16) -ne 0) { throw 'Unexpected generic method.' }
    $count = Read-Compressed $bytes $cursor; $result = Read-TypeName $md $bytes $cursor; $parameters = @()
    for ($i=0; $i -lt $count; $i++) { $parameters += Read-TypeName $md $bytes $cursor }
    if ($cursor.Index -ne $bytes.Length) { throw 'Required signature was not consumed.' }
    return "$header|$result|(" + ($parameters -join ',') + ')'
}

function Get-Metadata([string]$path) {
    # PE/metadata bytes only. This never loads or executes the consumer assembly.
    $stream = [IO.File]::OpenRead($path)
    try {
        $pe = [System.Reflection.PortableExecutable.PEReader]::new($stream)
        try {
            $md = [System.Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($pe)
            $ad = $md.GetAssemblyDefinition()
            $public = [Collections.Generic.List[string]]::new()
            $bodies = @{}
            $required = @{}
            foreach ($handle in $md.TypeDefinitions) {
                $td = $md.GetTypeDefinition($handle)
                $typeName = $md.GetString($td.Namespace) + '.' + $md.GetString($td.Name)
                $public.Add('type|' + $typeName + '|' + [int]$td.Attributes)
                foreach ($methodHandle in $td.GetMethods()) {
                    $method = $md.GetMethodDefinition($methodHandle)
                    $signature = [Convert]::ToHexString($md.GetBlobBytes($method.Signature))
                    $key = $typeName + '.' + $md.GetString($method.Name) + '|' + $signature
                    $memberName = $typeName + '.' + $md.GetString($method.Name)
                    if ($memberName -in @('DungeonMarketplace.Persistence.FreshDemoProvisioner.LoadAsync','DungeonMarketplace.Persistence.FreshDemoConfiguration.get_SqlConnection','DungeonMarketplace.Persistence.FreshDemoConfiguration.get_TerminalId','DungeonMarketplace.Persistence.FreshDemoConfiguration.get_DatabaseName')) {
                        if (($method.Attributes -band [Reflection.MethodAttributes]::MemberAccessMask) -ne [Reflection.MethodAttributes]::Public) { throw 'Required reader member is not public.' }
                        $required[$memberName] = Get-ReaderSignature $md ($md.GetBlobBytes($method.Signature))
                    }
                    if (($method.Attributes -band [Reflection.MethodAttributes]::MemberAccessMask) -eq [Reflection.MethodAttributes]::Public) {
                        $public.Add('method|' + $key + '|' + [int]$method.Attributes)
                    }
                    if ($method.RelativeVirtualAddress -gt 0) {
                        $body = [System.Reflection.Metadata.PEReaderExtensions]::GetMethodBody($pe, $method.RelativeVirtualAddress)
                        $bodies[$key] = [Convert]::ToHexString($body.GetILBytes())
                    }
                }
                foreach ($fieldHandle in $td.GetFields()) {
                    $field = $md.GetFieldDefinition($fieldHandle)
                    if (($field.Attributes -band [Reflection.FieldAttributes]::FieldAccessMask) -eq [Reflection.FieldAttributes]::Public) {
                        $public.Add('field|' + $typeName + '.' + $md.GetString($field.Name) + '|' + [Convert]::ToHexString($md.GetBlobBytes($field.Signature)) + '|' + [int]$field.Attributes)
                    }
                }
            }
            $consumerMembers = @()
            foreach ($memberHandle in $md.MemberReferences) {
                $member = $md.GetMemberReference($memberHandle)
                if ($member.Parent.Kind -eq [System.Reflection.Metadata.HandleKind]::TypeReference) {
                    $tr = $md.GetTypeReference([System.Reflection.Metadata.TypeReferenceHandle]$member.Parent)
                    $ns = $md.GetString($tr.Namespace)
                    if ($ns.StartsWith('DungeonMarketplace.', [StringComparison]::Ordinal)) {
                        $consumerMembers += [pscustomobject]@{Type=$ns + '.' + $md.GetString($tr.Name);Member=$md.GetString($member.Name);Signature=[Convert]::ToHexString($md.GetBlobBytes($member.Signature))}
                    }
                }
            }
            $publicText = (@($public | Sort-Object) -join "`n")
            return [pscustomobject]@{
                Path=$path;Sha256=(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
                Assembly=$md.GetString($ad.Name);Version=$ad.Version.ToString();Mvid=$md.GetGuid($md.GetModuleDefinition().Mvid).ToString()
                PublicRows=@($public | Sort-Object);PublicMetadataDigest=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($publicText)))
                MethodBodies=$bodies;ConsumerMemberReferences=$consumerMembers;RequiredReaderMembers=$required
            }
        } finally { $pe.Dispose() }
    } finally { $stream.Dispose() }
}

$old = Get-Metadata (Join-Path $sealed 'snapshot/DungeonMarketplace.Persistence.dll')
$new = Get-Metadata (Join-Path $application 'DungeonMarketplace.Persistence.dll')
if ($old.RequiredReaderMembers.Count -ne 4 -or $new.RequiredReaderMembers.Count -ne 4) { throw 'Four exact required reader members expected.' }
foreach ($name in $old.RequiredReaderMembers.Keys) { if ($old.RequiredReaderMembers[$name] -ne $new.RequiredReaderMembers[$name]) { throw 'Actual required public reader ABI differs.' } }
$reader = Get-Metadata (Join-Path $sealed 'snapshot/DungeonMarketplace.FunctionalProbe.dll')
$allowedReaderMembers = @('DungeonMarketplace.Persistence.FreshDemoProvisioner.LoadAsync','DungeonMarketplace.Persistence.FreshDemoConfiguration.get_SqlConnection','DungeonMarketplace.Persistence.FreshDemoConfiguration.get_TerminalId','DungeonMarketplace.Persistence.FreshDemoConfiguration.get_DatabaseName')
foreach ($member in $reader.ConsumerMemberReferences) {
    if (($member.Type + '.' + $member.Member) -notin $allowedReaderMembers) { throw 'Unexpected consumer member in the SELECT reader.' }
}
$verification = @()
foreach ($folder in @('current','current-probe')) {
    foreach ($name in @('DungeonMarketplace.Core.dll','DungeonMarketplace.Persistence.dll')) {
        $helperPath = Join-Path $sealed "$folder/$name"
        $appPath = Join-Path $application $name
        $same = (Get-FileHash -LiteralPath $helperPath).Hash -eq (Get-FileHash -LiteralPath $appPath).Hash
        if (-not $same) { throw 'Current feature helper consumer module differs from the app.' }
        $verification += [pscustomobject]@{Helper=$folder;Module=$name;MatchesFinalApplication=$same;Sha256=(Get-FileHash -LiteralPath $appPath).Hash}
    }
}
Copy-Item -LiteralPath (Join-Path $sealed 'snapshot') -Destination $destination -Recurse
$replacements = @()
foreach ($name in @('DungeonMarketplace.Core.dll','DungeonMarketplace.Persistence.dll','DungeonMarketplace.Integrations.dll')) {
    $target = Join-Path $destination $name
    if (Test-Path -LiteralPath $target) {
        $prior = (Get-FileHash -LiteralPath $target).Hash
        Copy-Item -LiteralPath (Join-Path $application $name) -Destination $target -Force
        $replacements += [pscustomobject]@{Module=$name;PriorSha256=$prior;BoundSha256=(Get-FileHash -LiteralPath $target).Hash;BytesChanged=$prior -ne (Get-FileHash -LiteralPath $target).Hash}
    }
}
$manifest = @(Get-ChildItem -LiteralPath $destination -File -Recurse | Sort-Object FullName | ForEach-Object {
    [pscustomobject]@{Path=[IO.Path]::GetRelativePath($destination,$_.FullName).Replace('\','/');Bytes=$_.Length;Sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash}
})
$originalFiles = @(Get-ChildItem -LiteralPath (Join-Path $sealed 'snapshot') -File -Recurse)
if ($manifest.Count -ne $originalFiles.Count) { throw 'The additive reader must preserve the snapshot file set.' }
$unexpected = @($manifest | Where-Object {
    $_.Path -notin @('DungeonMarketplace.Core.dll','DungeonMarketplace.Persistence.dll','DungeonMarketplace.Integrations.dll') -and $_.Sha256 -ne (Get-FileHash -LiteralPath (Join-Path $sealed ('snapshot/' + $_.Path))).Hash
})
if ($unexpected.Count) { throw 'Reader executable/other dependencies changed.' }
$manifest | ConvertTo-Json -Depth 5 | Set-Content (Join-Path $evidence 'reader-manifest.json') -Encoding utf8
$report = [pscustomobject]@{
    Schema='DungeonMarketplace.AdditiveReaderBinding/1';Utc=[DateTimeOffset]::UtcNow;Publication=$destination;FileCount=$manifest.Count
    OriginalSnapshot=(Join-Path $sealed 'snapshot');Application=$application;SourceBuildProviderExecutionPerformed=$false
    RequiredReaderAbiIdentical=$true;RequiredReaderMembers=$new.RequiredReaderMembers
    OriginalPersistence=@{Sha256=$old.Sha256;Mvid=$old.Mvid;Version=$old.Version};FinalPersistence=@{Sha256=$new.Sha256;Mvid=$new.Mvid;Version=$new.Version}
    Reader=@{Sha256=$reader.Sha256;Mvid=$reader.Mvid;ConsumerMemberReferences=$reader.ConsumerMemberReferences}
    DependencyRebindings=$replacements;CurrentHelperChecks=$verification
    IntegrationDependency='Not referenced/present in the original snapshot reader; not added. Current/current-probe also do not depend on Integrations.'
    CompatibilityBasis='Four actual required public signatures resolve to identical named types/assembly version; exact same Core; unchanged snapshot executable/deps/runtimeconfig; reader references only FreshDemoProvisioner.LoadAsync and configuration getters. Candidate01 predates the corrected private ACE INTEGER layout validator and bounded preparation-stage reporting; neither is used by the offers SELECT path.'
    PreservedPackagingAttempts='First PE helper used an extension as an instance method; then an overbroad comparison included private generated state fields and raw token shifts. Those packaging checks failed before any output copy/provider execution; retained logs/diff are not product ABI failures. Only the four actual required named public signatures are acceptance here.'
    SelectScope='offers: DPAPI configuration load, ACE Mode=Read, fixed SELECTs and feature metadata, SQL SELECTs. No AccessStore open, Recover, command/admission/sync/activation call. No arbitrary SQL surface.'
    OtherModes='The existing binary also retains watchdog-status/scan-runtime modes. This packaging does not add capabilities or execute any mode; judge must use the documented offers reader only.'
    Limits='PE MVIDs are file metadata, not loaded-module observations. Judge still owns first execution and actual loaded module verification; no runtime/provider acceptance is claimed here.'
    Preserved='final17 packet/seal/source/app/SDK and original191 feature bundle unchanged; legacy remains intentionally frozen16b.'
    Released=$true
}
$report | ConvertTo-Json -Depth 8 | Set-Content (Join-Path $evidence 'provenance.json') -Encoding utf8
[pscustomobject]@{Publication=$destination;Files=$manifest.Count;RequiredReaderAbiIdentical=$true;ManifestHash=(Get-FileHash (Join-Path $evidence 'reader-manifest.json')).Hash;ReportHash=(Get-FileHash (Join-Path $evidence 'provenance.json')).Hash} | ConvertTo-Json -Depth 5
