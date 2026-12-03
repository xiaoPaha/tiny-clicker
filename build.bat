@echo off
setlocal
chcp 65001 >nul
cd /d "%~dp0"

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo [ERROR] .NET Framework 4.x compiler not found.
    echo         Windows 10/11 normally includes it. Install .NET Framework 4.8 and retry.
    exit /b 1
)

if not exist "assets\app.ico" (
    echo [ERROR] assets\app.ico is missing.
    echo         Restore it from the repository, or run:
    echo         powershell -NoProfile -ExecutionPolicy Bypass -File scripts\make-icon.ps1
    exit /b 1
)

if not exist "dist" mkdir "dist"

echo [1/2] Compiling TinyClicker.exe ...
"%CSC%" /nologo /target:winexe /optimize+ /platform:anycpu /codepage:65001 /win32icon:"assets\app.ico" /win32manifest:"assets\app.manifest" /out:"dist\TinyClicker.exe" src\*.cs
if errorlevel 1 (
    echo.
    echo [ERROR] Build failed. If TinyClicker.exe is running, close it first.
    exit /b 1
)

echo [2/2] Done.
for %%F in ("dist\TinyClicker.exe") do echo       %%~fF  (%%~zF bytes)
echo.
echo Double-click dist\TinyClicker.exe to run it. No installation required.
exit /b 0
