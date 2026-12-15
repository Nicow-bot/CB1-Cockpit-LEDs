@echo off
rem Compile CB1Leds.dll from src\*.cs with the .NET Framework 4 compiler included in Windows.
setlocal
if "%SIMHUB_DIR%"=="" set "SIMHUB_DIR=C:\Program Files (x86)\SimHub"
set "FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FW%\csc.exe" set "FW=%WINDIR%\Microsoft.NET\Framework\v4.0.30319"
if not exist "%SIMHUB_DIR%\SimHub.Plugins.dll" (
  echo SimHub not found in "%SIMHUB_DIR%". Set SIMHUB_DIR to your SimHub folder.
  exit /b 1
)
"%FW%\csc.exe" /nologo /warn:4 /target:library /optimize+ /out:"%~dp0CB1Leds.dll" ^
  /r:"%SIMHUB_DIR%\SimHub.Plugins.dll" /r:"%SIMHUB_DIR%\GameReaderCommon.dll" ^
  /r:"%SIMHUB_DIR%\BA63Driver.dll" /r:"%SIMHUB_DIR%\SerialDash.dll" /r:"%SIMHUB_DIR%\Newtonsoft.Json.dll" ^
  /r:"%FW%\WPF\PresentationFramework.dll" /r:"%FW%\WPF\PresentationCore.dll" /r:"%FW%\WPF\WindowsBase.dll" ^
  /r:"%FW%\System.Xaml.dll" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:System.Core.dll ^
  /resource:"%~dp0assets\pxn-cb1-thumbnail.png",PxnCb1.thumbnail.png ^
  "%~dp0src\*.cs"
exit /b %ERRORLEVEL%
