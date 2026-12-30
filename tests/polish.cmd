@echo off
cd /d "%~dp0"
set "fx=%windir%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%fx%\csc.exe" set "fx=%windir%\Microsoft.NET\Framework\v4.0.30319"
"%fx%\csc.exe" /nologo /target:exe /define:SYNTHETIC_UI /main:UiTest /optimize+ /lib:"%fx%\WPF" /r:PresentationFramework.dll,PresentationCore.dll,WindowsBase.dll,System.Xaml.dll,System.Windows.Forms.dll,System.Drawing.dll /r:Orion.Recorder.dll /resource:Tray0.ico /resource:Tray1.ico /resource:Tray2.ico /resource:Tray3.ico /resource:Strings.txt /resource:Logo.xaml /resource:Latin.xaml /win32icon:Orion.ico /resource:Chibi.xaml /out:Polish.exe Polish.cs Orion.cs Controls.cs Hud.cs AvatarMotion.cs || exit /b 1


