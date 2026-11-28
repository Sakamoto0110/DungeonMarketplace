#Requires -Version 7.0
param([Parameter(Mandatory)][string]$Package)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath($Package)
foreach ($relative in @('DungeonMarketplace.Desktop.exe','Initialize.cmd','Start.cmd','Start-Emulator.cmd','Start-Emulator-Tcp.cmd','Start-Emulator-Pipe.cmd','Emulator/NekoPcbEmulator.App.exe','Emulator/NekoPcbEmulator.TestClient.exe','Emulator/README.md','README.md','BUILD-COMMIT.txt','VERSION.txt','THIRD-PARTY-NOTICES.md','Assets/Media/neko-idle-amber-4k60.mp4','docs/Nekolib-2.0-walkthrough/FINAL-REPORT.md','docs/nekolib-v1.4-walkthrough/README.md')) {
    if (-not (Test-Path -LiteralPath (Join-Path $root $relative))) { throw "Required package file is missing: $relative" }
}
$files = @(Get-ChildItem -LiteralPath $root -Recurse -File)
if (@($files | Where-Object { $_.Extension -in @('.dll','.dpapi','.accdb','.laccdb','.dmp','.secret') -or $_.Name -match '^\.env(?:\.|$)' }).Count -gt 0) { throw 'The public package contains a loose DLL, local database, protected key or private file.' }
if (@($files | Where-Object Extension -eq '.exe').Count -ne 3) { throw 'Unexpected executable payload.' }
if (Test-Path -LiteralPath (Join-Path $root 'NekoLib.Watchdog.Host')) { throw 'The compact package must not deploy a Sidecar.' }
$media = Get-Item -LiteralPath (Join-Path $root 'Assets/Media/neko-idle-amber-4k60.mp4')
if ($media.Length -lt 1MB) { throw 'The Idle video is an unresolved Git LFS pointer or missing content.' }
foreach ($launcher in @('Start.cmd','Initialize.cmd')) {
    $line = Get-Content -LiteralPath (Join-Path $root $launcher) | Where-Object { $_.StartsWith('powershell.exe ') }
    $prefix = 'powershell.exe -NoLogo -NoProfile -Command "'
    $command = $line.Substring($prefix.Length, $line.Length - $prefix.Length - 1)
    $tokens = $null; $errors = $null
    [void][Management.Automation.Language.Parser]::ParseInput($command, [ref]$tokens, [ref]$errors)
    if ($errors.Count -gt 0) { throw "Invalid launcher syntax: $launcher" }
}
Write-Output 'PUBLIC_PACKAGE_PASS: three executables, zero loose DLLs, complete docs/emulator/media, no local database or keys.'
