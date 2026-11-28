$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Security.Cryptography.ProtectedData
$repo='C:\Users\Nekovih\dev\DungeonMarketplace'
$seeds=[Collections.Generic.List[string]]::new()
foreach($fixture in @('functional-history-20261128-01','functional-popup-accounts-20261128-01')){
 foreach($name in @('synthetic-account.dpapi','fresh-demo.dpapi')){
  $bytes=[Security.Cryptography.ProtectedData]::Unprotect([IO.File]::ReadAllBytes((Join-Path $repo ('work/fresh-demo/'+$fixture+'/'+$name))),$null,[Security.Cryptography.DataProtectionScope]::CurrentUser)
  try{$value=[Text.Encoding]::UTF8.GetString($bytes);$seeds.Add($value);if($name-eq'fresh-demo.dpapi'){$configuration=$value|ConvertFrom-Json;foreach($property in $configuration.PSObject.Properties){if($property.Name-match'Connection|Password'-and$property.Value-is[string]-and$property.Value.Length-gt8){$seeds.Add($property.Value);$match=[regex]::Match($property.Value,'(?i)(?:password|pwd)\s*=\s*([^;]+)');if($match.Success-and$match.Groups[1].Value.Length-gt8){$seeds.Add($match.Groups[1].Value.Trim('"'))}}}}}
  finally{[Security.Cryptography.CryptographicOperations]::ZeroMemory($bytes);$value=$null;$configuration=$null;$match=$null}
 }
}
$environmentSecret=[Environment]::GetEnvironmentVariable('NEKOLIB_SQLSERVER_PASSWORD');if($environmentSecret-and$environmentSecret.Length-gt8){$seeds.Add($environmentSecret)};$environmentSecret=$null
$leaks=@();$scanned=0;$roots=@($PSScriptRoot)+@(1..4|ForEach-Object{Join-Path $repo ('qualification/desktop/stock-inline-restock-20261128-01/judge-final16-'+$_.ToString('00'))})
foreach($root in $roots){foreach($file in Get-ChildItem -LiteralPath $root -File -Recurse){if($file.Extension-notin@('.json','.jsonl','.txt','.log','.md','.ps1','.stdout','.stderr')){continue};$text=[IO.File]::ReadAllText($file.FullName);$scanned++;if(@($seeds|Where-Object{$text.Contains($_,[StringComparison]::Ordinal)}).Count){$leaks+=$file.FullName}}}
$seedCount=$seeds.Count;$seeds.Clear();$text=$null
$result=[ordered]@{Utc=[datetime]::UtcNow.ToString('o');Passed=$leaks.Count-eq0;FilesScanned=$scanned;ProtectedValuesChecked=$seedCount;LeakFiles=$leaks;Scope='Own packet and four passive runtime evidence roots scanned for actual protected synthetic password/configuration/connection material and existing SQL environment password, decrypted only in memory. No values printed/written/copied. Fixed public demonstration staff password intentionally excluded.'}
ConvertTo-Json -InputObject $result -Depth 5|Set-Content -LiteralPath (Join-Path $PSScriptRoot 'redaction-check.json') -Encoding utf8
$result|ConvertTo-Json -Depth 5
if(-not$result.Passed){throw 'Evidence secret redaction failed'}
