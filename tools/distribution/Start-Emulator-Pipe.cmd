@echo off
setlocal
set "NEKOLIB_SQLSERVER_PASSWORD="
set "SQLCMDPASSWORD="
start "" /d "%~dp0Emulator" "%~dp0Emulator\NekoPcbEmulator.App.exe" --pipe --power all
endlocal
