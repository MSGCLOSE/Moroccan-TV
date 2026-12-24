@echo off
setlocal
cd /d "%~dp0"
if not "%~2"=="" goto args
if defined MOROCCAN_TV_TEST goto args
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Install.ps1" -Mode restore -Wizard %*
set "result=%errorlevel%"
if not defined MOROCCAN_TV_TEST pause
exit /b %result%
:args
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Install.ps1" -Mode restore %*
exit /b %errorlevel%
