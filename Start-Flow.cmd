@echo off
setlocal
cd /d "%~dp0"
set "APP=%LOCALAPPDATA%\FlowKeys"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if exist "%APP%\Flow.exe" if exist "%APP%\version-1.4.0" goto launch
if not exist "%CSC%" (
    echo Microsoft .NET Framework 4.x compiler was not found.
    pause
    exit /b 1
)
if not exist "%APP%" mkdir "%APP%"
echo Installing Flow 1.4.0...
echo If updating, exit the previous Flow using its tray icon first.
echo.
"%CSC%" /nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Xml.dll /win32manifest:"%~dp0Flow.manifest" /win32icon:"%~dp0Flow.ico" /out:"%APP%\Flow.new.exe" "%~dp0Flow.cs"
if errorlevel 1 goto failed
move /y "%APP%\Flow.new.exe" "%APP%\Flow.exe" >nul
if errorlevel 1 goto failed
type nul > "%APP%\version-1.4.0"
if exist "%APP%\version-1.0.0" del "%APP%\version-1.0.0"
if exist "%APP%\version-1.1.0" del "%APP%\version-1.1.0"
if exist "%APP%\version-1.1.1" del "%APP%\version-1.1.1"
if exist "%APP%\version-1.2.0" del "%APP%\version-1.2.0"
if exist "%APP%\version-1.2.1" del "%APP%\version-1.2.1"
if exist "%APP%\version-1.3.0" del "%APP%\version-1.3.0"
if exist "%APP%\version-1.3.1" del "%APP%\version-1.3.1"
if exist "%APP%\version-1.3.2" del "%APP%\version-1.3.2"
:launch
start "" "%APP%\Flow.exe"
exit /b 0
:failed
echo Update failed. Exit Flow using the tray icon and rerun this file.
echo Existing settings have not been deleted.
pause
exit /b 1
