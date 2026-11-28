$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$hits=@()
$files=@(Get-ChildItem -LiteralPath $root -Recurse -File|Where-Object{$_.Extension-in@('.json','.md','.ps1')-and$_.Name-notin@('artifact-redaction-check.json','Check-ArtifactRedaction.ps1')})
$patterns=@('(?i)"(?:password|pwd|sqlpassword|access_token|refresh_token|client_secret)"\s*:\s*"(?!\s*")[^"]+"','(?i)(?:Password|Pwd)\s*=\s*[^;\s''"\x60]+','-----BEGIN (?:RSA |EC |OPENSSH )?PRIVATE KEY-----')
foreach($f in $files){$t=[IO.File]::ReadAllText($f.FullName);for($i=0;$i-lt$patterns.Count;$i++){if([regex]::IsMatch($t,$patterns[$i])){$hits+=[pscustomobject]@{File=[IO.Path]::GetRelativePath($root,$f.FullName).Replace('\','/');PatternId=$i}}}}
[pscustomobject]@{Passed=($hits.Count-eq0);Scope='Artifact-only heuristic scan of own current packet; no protected data/providers read after release.';TextFiles=$files.Count;Findings=$hits;CredentialHandling='MCP used protected credential references; no lease/protected configuration/decrypted credential included.';Limit='Not exhaustive DLP or comparison against decrypted secret values.'}|ConvertTo-Json -Depth 6|Set-Content -LiteralPath (Join-Path $root 'artifact-redaction-check.json') -Encoding utf8
[pscustomobject]@{TextFiles=$files.Count;Findings=$hits.Count}|ConvertTo-Json
if($hits.Count){throw 'Review artifact findings without printing matched values'}

