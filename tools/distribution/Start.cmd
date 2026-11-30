@echo off
setlocal
set "NEKOLIB_SQLSERVER_PASSWORD="
set "SQLCMDPASSWORD="
set "DMP_PACKAGE_ROOT=%~dp0"
powershell.exe -NoLogo -NoProfile -Command "$ErrorActionPreference='Stop'; $root=$env:DMP_PACKAGE_ROOT; $app=Join-Path $root 'DungeonMarketplace.Desktop.exe'; $data=Join-Path $root 'demo-data'; if (-not (Test-Path -LiteralPath (Join-Path $data 'fresh-demo.dpapi'))) { Write-Host 'Execute Initialize.cmd para criar uma instalacao nova primeiro.'; exit 2 }; if (@(Get-CimInstance Win32_Process -Filter 'Name=''DungeonMarketplace.Desktop.exe''' | Where-Object { $_.ExecutablePath -eq $app }).Count -gt 0) { Write-Host 'Este Marketplace ja esta aberto.'; exit 2 }; $info=[Diagnostics.ProcessStartInfo]::new($app); $info.UseShellExecute=$false; $info.CreateNoWindow=$true; $info.WindowStyle=[Diagnostics.ProcessWindowStyle]::Hidden; $info.WorkingDirectory=$root; $info.Arguments='--data-dir '+[char]34+$data+[char]34; [void][Diagnostics.Process]::Start($info)"
if errorlevel 1 pause
endlocal
