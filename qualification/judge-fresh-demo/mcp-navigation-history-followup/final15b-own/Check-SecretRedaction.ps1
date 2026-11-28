$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Security.Cryptography.ProtectedData
$fixture='C:\Users\Nekovih\dev\DungeonMarketplace\work\fresh-demo\functional-history-20261128-01'
$seeds=[Collections.Generic.List[string]]::new()
foreach($name in @('synthetic-account.dpapi','fresh-demo.dpapi')){
    $bytes=[Security.Cryptography.ProtectedData]::Unprotect([IO.File]::ReadAllBytes((Join-Path $fixture $name)),$null,[Security.Cryptography.DataProtectionScope]::CurrentUser)
    try{$value=[Text.Encoding]::UTF8.GetString($bytes);$seeds.Add($value);if($name -eq 'fresh-demo.dpapi'){$configuration=$value | ConvertFrom-Json;foreach($property in $configuration.PSObject.Properties){if($property.Name -match 'Connection|Password' -and $property.Value -is [string] -and $property.Value.Length -gt 8){$seeds.Add($property.Value);$match=[regex]::Match($property.Value,'(?i)(?:password|pwd)\s*=\s*([^;]+)');if($match.Success -and $match.Groups[1].Value.Length -gt 8){$seeds.Add($match.Groups[1].Value.Trim('"'))}}}}}
    finally{[Security.Cryptography.CryptographicOperations]::ZeroMemory($bytes);$value=$null;$configuration=$null;$match=$null}
}
$leaks=@();$scanned=0
foreach($file in Get-ChildItem -LiteralPath $PSScriptRoot -File -Recurse){if($file.Extension -notin @('.json','.jsonl','.txt','.log','.md','.ps1')){continue};$text=[IO.File]::ReadAllText($file.FullName);$scanned++;if(@($seeds | Where-Object {$text.Contains($_,[StringComparison]::Ordinal)}).Count){$leaks+=$file.FullName}}
$seedCount=$seeds.Count;$seeds.Clear();$text=$null
$result=[ordered]@{Utc=[DateTime]::UtcNow.ToString('o');Passed=$leaks.Count -eq 0;FilesScanned=$scanned;ProtectedValuesChecked=$seedCount;LeakFiles=$leaks;Scope='Own packet text scan for actual protected synthetic password/configuration/connection material decrypted only in memory. No secret values printed, written or copied. Fixed public demonstration staff password is intentionally excluded.'}
$result | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'redaction-check.json') -Encoding utf8
$result | ConvertTo-Json -Depth 5
if(-not $result.Passed){throw 'Own evidence secret redaction failed'}
