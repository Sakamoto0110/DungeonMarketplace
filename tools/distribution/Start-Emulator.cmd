@echo off
setlocal
set "NEKOLIB_SQLSERVER_PASSWORD="
set "SQLCMDPASSWORD="
start "" /d "%~dp0Emulator" "%~dp0Emulator\NekoPcbEmulator.App.exe" --serial --com-a COM5 --com-b COM4 --power all
endlocal
