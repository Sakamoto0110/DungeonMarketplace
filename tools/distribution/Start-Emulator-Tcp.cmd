@echo off
setlocal
set "NEKOLIB_SQLSERVER_PASSWORD="
set "SQLCMDPASSWORD="
start "" /d "%~dp0Emulator" "%~dp0Emulator\NekoPcbEmulator.App.exe" --port-a 5001 --port-b 5002 --power all
endlocal
