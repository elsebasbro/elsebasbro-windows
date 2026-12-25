@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
 echo No se encuentra el compilador de .NET Framework x64.
 exit /b 1
)
if not exist compilado mkdir compilado
if not exist compilado exit /b 1
"%CSC%" /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /win32icon:Elsebasbro.ico /r:System.Drawing.dll /r:System.Windows.Forms.dll /out:compilado\Elsebasbro-4.2-Windows11-x64.exe /resource:Logos\clip.png,clip.png /resource:Logos\companion.png,companion.png /resource:Logos\copilot.png,copilot.png /resource:Logos\feedback.png,feedback.png /resource:Logos\maps.png,maps.png /resource:Logos\news.png,news.png /resource:Logos\onedrive.png,onedrive.png /resource:Logos\skype.png,skype.png /resource:Logos\sol.png,sol.png /resource:Logos\tips.png,tips.png /resource:Logos\todo.png,todo.png /resource:Logos\weather.png,weather.png /resource:Logos\xbox.png,xbox.png Core.cs Windows.cs View.cs Program.cs Pages.cs Home.cs Device.cs Details.cs Actions.cs Selection.cs Cleanup.cs Lists.cs
if errorlevel 1 exit /b 1
echo Compilacion completada.
endlocal
