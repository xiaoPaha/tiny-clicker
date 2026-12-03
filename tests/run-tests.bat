@echo off
setlocal
chcp 65001 >nul
cd /d "%~dp0\.."

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo [ERROR] .NET Framework 4.x compiler not found.
    exit /b 1
)

if not exist "dist" mkdir "dist"

echo Building tests...
"%CSC%" /nologo /target:exe /platform:anycpu /codepage:65001 /out:"dist\TinyClicker.Tests.exe" /reference:System.dll,System.Drawing.dll,System.Windows.Forms.dll src\NativeMethods.cs src\HotkeyGesture.cs src\ClickEngine.cs src\AppSettings.cs src\TargetInspector.cs tests\SelfTest.cs
if errorlevel 1 (
    echo [ERROR] Test build failed.
    exit /b 1
)

"dist\TinyClicker.Tests.exe" %*
exit /b %ERRORLEVEL%
