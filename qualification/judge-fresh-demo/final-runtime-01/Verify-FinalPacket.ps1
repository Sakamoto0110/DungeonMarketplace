$ErrorActionPreference='Stop'
$repo='C:\Users\Nekovih\dev\DungeonMarketplace'
$packet=Join-Path $repo 'qualification\desktop\fresh-demo-final-20261125-02'
$publication=Join-Path $repo 'work\desktop-publish\fresh-demo-delivery-20261125-02'
$output=Join-Path $repo 'qualification\judge-fresh-demo\final-runtime-01\final-packet-verification.json'
function Check-Manifest([string]$name,[string]$root){
    $manifest=Join-Path $packet $name
    $rows=@(Get-Content -LiteralPath $manifest -Raw|ConvertFrom-Json)
    $failures=@(foreach($row in $rows){
        $path=Join-Path $root $row.Path
        if(-not(Test-Path -LiteralPath $path -PathType Leaf)){[pscustomobject]@{Path=$row.Path;Reason='Missing'};continue}
        $file=Get-Item -LiteralPath $path
        $hash=(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
        if($file.Length -ne $row.Bytes -or $hash -ne $row.Sha256){[pscustomobject]@{Path=$row.Path;Reason='SizeOrHash';ActualHash=$hash}}
    })
    [pscustomobject]@{Manifest=$name;ManifestSha256=(Get-FileHash -LiteralPath $manifest -Algorithm SHA256).Hash;Root=$root;Entries=$rows.Count;Mismatches=$failures.Count;Failures=$failures}
}
$checks=@(
    Check-Manifest 'publication-manifest.json' $publication
    Check-Manifest 'source-manifest.json' $repo
    Check-Manifest 'source-manifest.json' (Join-Path $packet 'reviewed-source')
    Check-Manifest 'evidence-manifest.json' $repo
)
$r9Path=Join-Path $repo 'qualification\core-data\final-current-five-20261125-01\results.json'
$r9=Get-Content -LiteralPath $r9Path -Raw|ConvertFrom-Json
$r32Path=Join-Path $repo 'qualification\core-data\fresh-demo-functional-20261125-01\results.json'
$r32=Get-Content -LiteralPath $r32Path -Raw|ConvertFrom-Json
$backend=@(Get-Content -LiteralPath (Join-Path $packet 'backend-binary-applicability.json') -Raw|ConvertFrom-Json)
$bindings=@(foreach($row in $backend){
    $file=Join-Path $publication $row.Name
    $actual=(Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash
    [pscustomobject]@{Name=$row.Name;Actual=$actual;RecordedFinalMatch=($actual -eq $row.Final);StatusNativeMatch=($actual -eq $row.StatusNative03);Delivery01Match=($actual -eq $row.Delivery01)}
})
$focusedInputs=@(Get-Content -LiteralPath (Join-Path $packet 'final-focused-test-inputs.json') -Raw|ConvertFrom-Json)
$focusedBindings=@($focusedInputs|Where-Object DeliverySha256|ForEach-Object{[pscustomobject]@{Name=$_.Name;Match=((Get-FileHash -LiteralPath (Join-Path $publication $_.Name) -Algorithm SHA256).Hash -eq $_.Sha256)}})
$facts=[ordered]@{
    Utc=[DateTimeOffset]::UtcNow;Checks=$checks;BackendBinaryBindings=$bindings;FocusedBackendBindings=$focusedBindings
    R9=[ordered]@{Path=$r9Path;Sha256=(Get-FileHash -LiteralPath $r9Path -Algorithm SHA256).Hash;RunComplete=$r9.RunComplete;Expected=$r9.ExpectedCases;Passed=$r9.Passed;Cases=@($r9.Cases|Select-Object Id,Name,Passed,Dependencies)}
    R32=[ordered]@{Path=$r32Path;Sha256=(Get-FileHash -LiteralPath $r32Path -Algorithm SHA256).Hash;RunComplete=$r32.RunComplete;Expected=$r32.ExpectedCases;Passed=$r32.Passed;Cases=@($r32.Cases|Select-Object Id,Name,Passed,Dependencies);ExcludedMaintenancePresent=@($r32.Cases|Where-Object Id -in @('I04-KEYS','T03-SCHEMA')).Count}
    Scope='Independent hashes and metadata review only; recorded case PASS values are not own executions. Changed-input applicability assessed separately; no previous-installation maintenance executed.'
}
$facts|ConvertTo-Json -Depth 18|Set-Content -LiteralPath $output -Encoding UTF8
$checks|Select-Object Manifest,Entries,Mismatches,Root|ConvertTo-Json -Compress
