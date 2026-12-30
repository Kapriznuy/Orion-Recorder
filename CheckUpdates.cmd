@echo off
cd /d "%~dp0"
set "fx=%windir%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%fx%\csc.exe" set "fx=%windir%\Microsoft.NET\Framework\v4.0.30319"
set "wm=%windir%\System32\WinMetadata"
set "rt=%windir%\Microsoft.NET\assembly\GAC_MSIL\System.Runtime.WindowsRuntime\v4.0_4.0.0.0__b77a5c561934e089\System.Runtime.WindowsRuntime.dll"
set "refs=/lib:%wm% /r:System.Runtime.dll,System.Runtime.InteropServices.WindowsRuntime.dll,Windows.Graphics.winmd,Windows.Foundation.winmd,Windows.Storage.winmd,Windows.System.winmd,Windows.UI.winmd,Windows.Media.winmd,Windows.Devices.winmd,Windows.Security.winmd,Windows.ApplicationModel.winmd /r:%rt%"
"%fx%\csc.exe" /nologo %refs% /lib:"%fx%\WPF" /r:PresentationCore.dll,WindowsBase.dll,System.Xaml.dll /target:exe /out:CheckUpdates.exe CheckUpdates.cs /r:Windows.Management.winmd,System.IO.Compression.dll,System.Security.dll,System.Web.Extensions.dll UpdateFeed.cs Core.cs Engine.cs Audio.cs BorderPolicy.cs



