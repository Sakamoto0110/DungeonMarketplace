$ErrorActionPreference = 'Stop'
$projectRoot = 'C:\Users\Nekovih\dev\DungeonMarketplace'
$baseline = Join-Path $projectRoot 'qualification\desktop\catalog-stock-followup-20261125-01\final11\reviewed-source'
$ledgerPath = Join-Path $projectRoot 'qualification\desktop\organization-adoption-20261125-01\final12\move-ledger.json'
$ledgerBytes = [IO.File]::ReadAllBytes($ledgerPath)
$ledger = [Text.Encoding]::UTF8.GetString($ledgerBytes) | ConvertFrom-Json
$sourceFacts = [Collections.Generic.List[object]]::new()
function Read-Source([string] $root, [string] $relative) {
    $bytes = [IO.File]::ReadAllBytes((Join-Path $root $relative))
    $hash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes))
    $sourceFacts.Add([pscustomobject]@{Root=$root;Path=$relative;Sha256=$hash})
    [Text.Encoding]::UTF8.GetString($bytes).TrimStart([char]0xFEFF).Replace("`r`n","`n")
}
function Get-Types([string] $text) {
    $pattern = '(?m)^(?:\[[^\n]*\]\n)*(?:public|internal)(?:[ \t]+(?:sealed|static|abstract|partial))*[ \t]+(?:record|class|enum|interface)[ \t]+(?<name>[A-Za-z_]\w*(?:<[^>\n]+>)?)'
    $matches = [regex]::Matches($text,$pattern)
    for ($i=0; $i -lt $matches.Count; $i++) {
        $end = if ($i+1 -lt $matches.Count) { $matches[$i+1].Index } else { $text.Length }
        [pscustomobject]@{Name=$matches[$i].Groups['name'].Value;Text=$text.Substring($matches[$i].Index,$end-$matches[$i].Index).Trim()}
    }
}
function Get-Members([string] $text) {
    $outer = [regex]::Match($text,'(?m)^public sealed partial class Marketplace[^\n]*')
    if (!$outer.Success) { throw 'Expected Marketplace partial declaration' }
    $start=$text.IndexOf('{',$outer.Index+$outer.Length)
    $body=$text.Substring($start+1,$text.LastIndexOf('}')-$start-1)
    $matches=[regex]::Matches($body,'(?m)^    (?:public|private|internal|protected)[ \t]+[^\n]*')
    for ($i=0; $i -lt $matches.Count; $i++) {
        $end = if ($i+1 -lt $matches.Count) { $matches[$i+1].Index } else { $body.Length }
        $name=[regex]::Match($matches[$i].Value,'(?<name>\w+)(?:<[^>]*>)?\(').Groups['name'].Value
        if (!$name) { throw 'Unexpected member declaration' }
        [pscustomobject]@{Name=$name;Text=$body.Substring($matches[$i].Index,$end-$matches[$i].Index).Trim()}
    }
}
$groups=@($ledger | Where-Object Classification -eq 'MechanicalSplit' | Group-Object OldPath)
$checks=@(foreach ($group in $groups) {
    $old=Read-Source $baseline $group.Name
    $expectedNamespace=[regex]::Match($old,'(?m)^namespace\s+([^;]+);').Groups[1].Value
    $newTexts=@(foreach ($entry in $group.Group) { Read-Source $projectRoot $entry.NewPath })
    $namespaceMismatches=@($newTexts | Where-Object { [regex]::Match($_,'(?m)^namespace\s+([^;]+);').Groups[1].Value -ne $expectedNamespace }).Count
    $members = $group.Name.EndsWith('/Marketplace.Inventory.cs')
    $oldBlocks = if ($members) { @(Get-Members $old) } else { @(Get-Types $old) }
    $newBlocks = @(foreach ($text in $newTexts) { if ($members) { Get-Members $text } else { Get-Types $text } })
    $changes=@(foreach ($block in $oldBlocks) {
        $found=@($newBlocks | Where-Object Name -eq $block.Name)
        if ($found.Count -ne 1 -or $found[0].Text -cne $block.Text) { [pscustomobject]@{Name=$block.Name;Matches=$found.Count;ExactTextEqual=($found.Count -eq 1 -and $found[0].Text -ceq $block.Text)} }
    })
    $extras=@($newBlocks | Where-Object Name -NotIn $oldBlocks.Name | ForEach-Object Name)
    $oldUsings=@([regex]::Matches($old,'(?m)^using[^\n]+;') | ForEach-Object Value)
    $usingChanges=@(for ($i=0; $i -lt $newTexts.Count; $i++) {
        $usings=@([regex]::Matches($newTexts[$i],'(?m)^using[^\n]+;') | ForEach-Object Value)
        if (@(Compare-Object $oldUsings $usings).Count) { $group.Group[$i].NewPath }
    })
    $outerChanged=if($members){@($newTexts | Where-Object { [regex]::Match($_,'(?m)^public sealed partial class Marketplace[^\n]*').Value -cne [regex]::Match($old,'(?m)^public sealed partial class Marketplace[^\n]*').Value }).Count}else{0}
    [pscustomobject][ordered]@{OldPath=$group.Name;NewPaths=@($group.Group.NewPath);Unit=if($members){'Marketplace member blocks'}else{'Top-level declaration blocks, attributes included'};OldCount=$oldBlocks.Count;NewCount=$newBlocks.Count;NamespaceMismatches=$namespaceMismatches;OuterDeclarationChanges=$outerChanged;UsingSetChangedFiles=$usingChanges;ChangedOrMissing=$changes;Extra=$extras;ExactBlockEquality=($oldBlocks.Count -eq $newBlocks.Count -and $namespaceMismatches -eq 0 -and $outerChanged -eq 0 -and $changes.Count -eq 0 -and $extras.Count -eq 0)}
})
$oldHashMismatches=@($ledger | Where-Object { (Get-FileHash -LiteralPath (Join-Path $baseline $_.OldPath) -Algorithm SHA256).Hash -ne $_.OldSha256 } | Select-Object OldPath -Unique)
$currentPureMoveChanges=@($ledger | Where-Object Classification -eq 'PureMove' | Where-Object { (Get-FileHash -LiteralPath (Join-Path $projectRoot $_.NewPath) -Algorithm SHA256).Hash -ne $_.NewSha256 } | Select-Object NewPath)
$facts=[ordered]@{Utc=[DateTimeOffset]::UtcNow.ToString('o');Scope='Frozen final12 static text comparison only. Evaluated Compile/build/provider/native validation is recorded separately.';LedgerSha256=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($ledgerBytes));InitialLedgerRows=$ledger.Count;InitialPureMoveRows=@($ledger | Where-Object Classification -eq 'PureMove').Count;SplitOutputRows=@($ledger | Where-Object Classification -eq 'MechanicalSplit').Count;LedgerOldHashMismatches=$oldHashMismatches;SplitChecks=$checks;CapturedSourceIdentities=$sourceFacts.ToArray();CurrentFilesDifferentFromInitialPureMoveHash=$currentPureMoveChanges;Limit='Column-aligned text block extraction validates the inspected split form. It is not Roslyn/evaluated-Compile proof. Final freeze, semantic changes and full build remain separate gates; current semantic edits must not be mistaken for failed initial moves.'}
$facts | ConvertTo-Json -Depth 15 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'final-split-review.json') -Encoding utf8
$checks | Select-Object OldPath,OldCount,NewCount,NamespaceMismatches,OuterDeclarationChanges,ExactBlockEquality | ConvertTo-Json -Depth 5
if (@($checks | Where-Object ExactBlockEquality -eq $false).Count) { $checks | Where-Object ExactBlockEquality -eq $false | ConvertTo-Json -Depth 10 }
$currentPureMoveChanges | ConvertTo-Json -Depth 3


