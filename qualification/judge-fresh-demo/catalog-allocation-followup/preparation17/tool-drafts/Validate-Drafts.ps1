$ErrorActionPreference='Stop'
$tools=@(Get-Content -LiteralPath (Join-Path $PSScriptRoot 'reference-tools25.json') -Raw|ConvertFrom-Json -DateKind String)
$files=@(Get-ChildItem -LiteralPath $PSScriptRoot -File -Filter '*.draft.calls.json'|Sort-Object Name)
$issues=[Collections.Generic.List[string]]::new();$all=@();$groups=@()
$safeCommands=@('allocation.refresh','allocation.cancel','allocation.open-api','allocation.open-stock','catalog-api.search')
foreach($file in $files){
 $raw=Get-Content -LiteralPath $file.FullName -Raw
 if(-not$raw.TrimStart().StartsWith('[')){$issues.Add('Expected JSON array: '+$file.Name)}
 $calls=@(ConvertFrom-Json -InputObject $raw -DateKind String);$all+=$calls
 foreach($call in $calls){
  $tool=@($tools|Where-Object name -eq $call.Tool)
  if($tool.Count-ne1){$issues.Add('Unknown reference tool: '+$call.Tool);continue}
  $argumentNames=@($call.Arguments.PSObject.Properties.Name)
  foreach($required in @($tool[0].inputSchema.required)){if(-not[string]::IsNullOrWhiteSpace([string]$required)-and$required-notin$argumentNames){$issues.Add($call.Id+': missing '+$required)}}
  foreach($argument in $call.Arguments.PSObject.Properties){
   $definition=$tool[0].inputSchema.properties.PSObject.Properties[$argument.Name]
   if($null-eq$definition){$issues.Add($call.Id+': unexpected '+$argument.Name);continue}
   $type=$definition.Value.type
   if($type-eq'string'-and$argument.Value-isnot[string]){$issues.Add($call.Id+': string required '+$argument.Name)}
   if($type-eq'integer'-and$argument.Value-isnot[int]-and$argument.Value-isnot[long]){$issues.Add($call.Id+': integer required '+$argument.Name)}
   if($type-eq'boolean'-and$argument.Value-isnot[bool]){$issues.Add($call.Id+': bool required '+$argument.Name)}
  }
  if($call.Arguments.correlation){$parsed=[guid]::Empty;if(-not[guid]::TryParse($call.Arguments.correlation,[ref]$parsed)){$issues.Add($call.Id+': invalid correlation')}}
  if($call.Tool-eq'market_invoke'-and$call.Arguments.command-notin$safeCommands){$issues.Add($call.Id+': forbidden invoke '+$call.Arguments.command)}
  if($call.Tool-eq'market_purchase'-and$call.Arguments.action-notin@('open','cancel')){$issues.Add($call.Id+': purchase admission forbidden')}
  if($call.Tool-in@('market_stock_action','market_stock_step','market_stock_note','market_emulator_state')){$issues.Add($call.Id+': outside default readonly/local-control scope')}
 }
 $groups+=[pscustomobject]@{File=$file.Name;Calls=$calls.Count;SHA256=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash}
}
if(@($all.Id|Select-Object -Unique).Count-ne$all.Count){$issues.Add('Duplicate call IDs')}
$replays=@($all|Where-Object{$_.Arguments.correlation}|Group-Object {$_.Arguments.correlation}|Where-Object Count -gt 1)
foreach($replay in $replays){if($replay.Count-ne2-or$replay.Group[0].Tool-ne'market_set_field'-or$replay.Group[1].ExpectedCode-ne'AlreadyCompleted'-or(ConvertTo-Json -InputObject $replay.Group[0].Arguments -Compress)-cne(ConvertTo-Json -InputObject $replay.Group[1].Arguments -Compress)){$issues.Add('Unexpected duplicate correlation '+$replay.Name)}}
$tokens=@([regex]::Matches(($files|ForEach-Object{Get-Content -LiteralPath $_.FullName -Raw})-join'\n','__[A-Z0-9_]+__')|ForEach-Object Value|Select-Object -Unique)
$result=[ordered]@{Status='PREPARED_ONLY_PENDING_FINAL17_BINDING';SyntaxAndReferenceSchemaPassed=$issues.Count-eq0;ReferenceTools=$tools.Count;Files=$files.Count;DraftCalls=$all.Count;UniqueCallIds=@($all.Id|Select-Object -Unique).Count;IntentionalLocalReplayPairs=$replays.Count;UnresolvedTokens=$tokens;McpCallsExecuted=0;ProvidersOpened=0;ApplicationControlled=$false;ProductEdited=$false;BuildExecuted=$false;FrozenArtifactBound=$false;FixtureStateBound=$false;AdditionalDomainEffectsProposed=0;AllowedPurchaseActions=@('open','cancel');ForbiddenPurchaseAction='confirm';Groups=$groups;Issues=$issues}
ConvertTo-Json -InputObject $result -Depth 12|Set-Content -LiteralPath (Join-Path $PSScriptRoot 'static-draft-validation.json') -Encoding utf8
[pscustomobject]@{Status=$result.Status;SyntaxAndReferenceSchemaPassed=$result.SyntaxAndReferenceSchemaPassed;Tools=$tools.Count;Files=$files.Count;DraftCalls=$all.Count;Issues=$issues;McpCallsExecuted=0;ProvidersOpened=0}|ConvertTo-Json -Depth 6
if($issues.Count){throw 'Draft static validation failed; no runtime was invoked'}
