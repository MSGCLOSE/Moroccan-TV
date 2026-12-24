@echo off
setlocal
cd /d "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Install.ps1" -Mode restore %*
set "result=%errorlevel%"
if "%~1"=="" pause
exit /b %result%
