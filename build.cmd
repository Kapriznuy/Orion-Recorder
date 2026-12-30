@echo off
cd /d "%~dp0"
set "fx=%windir%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%fx%\csc.exe" set "fx=%windir%\Microsoft.NET\Framework\v4.0.30319"
call recorder.cmd || exit /b 1
"%fx%\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /lib:"%fx%\WPF" /r:PresentationFramework.dll,PresentationCore.dll,WindowsBase.dll,System.Xaml.dll,System.Windows.Forms.dll,System.Drawing.dll /r:Orion.Recorder.dll /resource:Tray0.ico /resource:Tray1.ico /resource:Tray2.ico /resource:Tray3.ico /resource:Strings.txt /resource:Logo.xaml /resource:Latin.xaml /win32icon:Orion.ico /resource:Chibi.xaml /out:OrionHUD.exe Orion.cs Controls.cs Hud.cs AvatarMotion.cs
if errorlevel 1 exit /b 1
copy /y OrionHUD.exe Preview.exe >nul




