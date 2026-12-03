@echo off
setlocal
cd /d "%~dp0"
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo .NET Framework 4.x compiler not found.
  exit /b 1
)
if not exist "..\dist" mkdir "..\dist"
"%CSC%" /nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 /out:"..\dist\RelayBalance.exe" /win32icon:app.ico /win32manifest:app.manifest /resource:app.ico,app.ico /r:System.dll /r:System.Core.dll /r:System.Web.Extensions.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll app.cs
if errorlevel 1 exit /b 1
echo Built dist\RelayBalance.exe
