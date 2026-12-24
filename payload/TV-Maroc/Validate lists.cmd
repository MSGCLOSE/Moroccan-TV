@echo off
setlocal
cd /d "%~dp0"
start "" /wait "%~dp0TVRoom.exe" check
if errorlevel 1 (
  echo Check Channels.txt and Radio.txt. See Native.log for details.
) else (
  echo Channel and station syntax passed. This does not test stream availability.
)
pause
