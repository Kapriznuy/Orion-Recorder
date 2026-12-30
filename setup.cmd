@echo off
cd /d "%~dp0"
set "fx=%windir%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%fx%\csc.exe" set "fx=%windir%\Microsoft.NET\Framework\v4.0.30319"
set "wm=%windir%\System32\WinMetadata"
set "rt=%windir%\Microsoft.NET\assembly\GAC_MSIL\System.Runtime.WindowsRuntime\v4.0_4.0.0.0__b77a5c561934e089\System.Runtime.WindowsRuntime.dll"
set "refs=/lib:%wm% /r:System.Runtime.dll,System.Runtime.InteropServices.WindowsRuntime.dll,Windows.Graphics.winmd,Windows.Foundation.winmd,Windows.Storage.winmd,Windows.System.winmd,Windows.UI.winmd,Windows.Media.winmd,Windows.Devices.winmd,Windows.Security.winmd,Windows.ApplicationModel.winmd /r:%rt%"
"%fx%\csc.exe" /nologo %refs% /r:Windows.Management.winmd,Windows.Foundation.winmd,Windows.ApplicationModel.winmd,Windows.System.winmd,System.Security.dll,System.IO.Compression.dll,System.Windows.Forms.dll /r:System.Drawing.dll /platform:x64 /optimize+ /win32icon:Tray0.ico /target:winexe /out:Delivery\Orion.exe Setup.cs


