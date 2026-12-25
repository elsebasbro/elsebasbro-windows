@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if exist "%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
 echo No se encuentra el compilador de .NET Framework.
 exit /b 1
)
set "REF=/nologo /codepage:65001 /optimize+ /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll /r:System.Core.dll"
set "ASSETS=/resource:Logos\clip.png,clip.png /resource:Logos\companion.png,companion.png /resource:Logos\copilot.png,copilot.png /resource:Logos\feedback.png,feedback.png /resource:Logos\maps.png,maps.png /resource:Logos\news.png,news.png /resource:Logos\onedrive.png,onedrive.png /resource:Logos\skype.png,skype.png /resource:Logos\sol.png,sol.png /resource:Logos\tips.png,tips.png /resource:Logos\todo.png,todo.png /resource:Logos\weather.png,weather.png /resource:Logos\xbox.png,xbox.png"
set "SRC=Actions.cs Cleanup.cs Comprobacion.cs Core.cs Details.cs Device.cs Home.cs Lists.cs Pages.cs Program.cs Selection.cs View.cs Win10.cs Windows.cs"
set "ARCH=x86"
if /i "%PROCESSOR_ARCHITECTURE%"=="AMD64" set "ARCH=x64"
if /i "%PROCESSOR_ARCHITEW6432%"=="AMD64" set "ARCH=x64"
echo Las pruebas crean y borran sus propios archivos en una subcarpeta de pruebas.
echo No se aplican cambios al equipo ni se limpian las carpetas Temp.
set "OUT=Pruebas-%ARCH%-%RANDOM%-%RANDOM%"
mkdir "%OUT%" || exit /b 1
"%CSC%" %REF% /target:exe /platform:%ARCH% /out:"%OUT%\Pruebas.exe" /main:Test %ASSETS% %SRC% Tests\Pruebas.cs Tests\Lotes.cs Tests\Limpieza.cs Tests\Compatibilidad.cs
if errorlevel 1 exit /b 1
cd "%OUT%" || exit /b 1
Pruebas.exe %ARCH% >resultado.txt 2>&1
set "RC=%ERRORLEVEL%"
type resultado.txt
echo Registro en %OUT%\resultado.txt
pause
exit /b %RC%
