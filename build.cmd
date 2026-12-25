@echo off
setlocal
cd /d "%~dp0"
if not exist build mkdir build
set "TV=payload\TV-Maroc"
"%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /unsafe /optimize+ /platform:x64 /target:winexe /codepage:65001 /out:"build\TVRoom.exe" /r:"%TV%\Microsoft.Web.WebView2.Core.dll" /r:"%TV%\Microsoft.Web.WebView2.WinForms.dll" /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll src\MenuAudio.cs src\Cities.cs src\OS.cs src\TVFilter.cs src\Player.cs src\Catalog.cs src\Legacy.cs
if errorlevel 1 exit /b 1
if /i "%~1"=="player" exit /b 0
if not exist "%VISE_SOURCE%\sdk\include\vise_game.hpp" (
 echo Set VISE_SOURCE to the VISE source folder first.
 exit /b 1
)
where cl.exe >nul 2>&1 || call "%ProgramFiles%\Microsoft Visual Studio\2022\Community\VC\Auxiliary\Build\vcvars64.bat"
if errorlevel 1 exit /b 1
cd /d "%~dp0"
if not exist build mkdir build
cl /nologo /O2 /std:c++20 /EHsc /MT /LD /utf-8 /I"%VISE_SOURCE%\sdk\include" /I"%VISE_SOURCE%\core\include" /Fo:build\TVRoom.obj src\TVRoom.cpp /link user32.lib /IMPLIB:build\TVRoom.lib /OUT:build\TVRoom.asi
exit /b %errorlevel%
