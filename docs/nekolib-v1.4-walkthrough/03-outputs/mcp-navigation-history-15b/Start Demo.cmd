@echo off
setlocal
rem Reopen the retained fresh demonstration without initialization or reset.
pushd "C:\Users\Nekovih\dev\DungeonMarketplace"
if errorlevel 1 (
  pause
  exit /b 1
)
"C:\Program Files\WindowsApps\OpenAI.CodexPrimaryRuntime.v26-1123-915-0_26.1123.915.0_x64__3k8sg7r9htsxt\dependencies\native\powershell\pwsh.exe" -NoLogo -NoProfile -File "C:\Users\Nekovih\dev\DungeonMarketplace\tools\start-fresh-demo.ps1" -Publication "C:\Users\Nekovih\dev\DungeonMarketplace\work\desktop-publish\fresh-demo-delivery-20261128-15b" -DataDirectory "C:\Users\Nekovih\dev\DungeonMarketplace\work\fresh-demo\installation-20261125-01" -WithEmulator
if errorlevel 1 pause
popd
endlocal

