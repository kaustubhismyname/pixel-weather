@echo off
rem Builds PixelWeather.exe with the C# compiler that is part of Windows. Nothing to install.
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist bin mkdir bin
"%CSC%" -nologo -target:winexe -platform:anycpu -optimize+ -unsafe -out:bin\PixelWeather.exe -win32icon:assets\icon.ico -win32manifest:src\app.manifest -resource:assets\HedvigLettersSans-Regular.ttf,font.ttf -r:System.dll,System.Drawing.dll,System.Windows.Forms.dll src\*.cs
if errorlevel 1 exit /b 1
echo Built bin\PixelWeather.exe
