@echo off
setlocal
cd /d "%~dp0"
if not exist "out" mkdir out || exit /b 1
rem Preserve the compiler's resource names. Only known inputs are staged.
for %%F in (Orion.cs Controls.cs Hud.cs AvatarMotion.cs Audio.cs Core.cs Engine.cs UpdateFeed.cs BorderPolicy.cs) do copy /y "src\%%F" "out\%%F" >nul || exit /b 1
for %%F in (Chibi.xaml Latin.xaml Logo.xaml Strings.txt Orion.ico Tray0.ico Tray1.ico Tray2.ico Tray3.ico Small.png Large.png Store.png) do copy /y "assets\%%F" "out\%%F" >nul || exit /b 1
for %%F in (CheckUpdates.cs CheckUpdates.cmd EdgeTest.cs EdgeTest.ps1 Nav.ps1 NavTest.cs Polish.cs polish.cmd Screens.cs Screens.ps1 short.cmd ShortCheck.cs ui.cmd UiTest.cs) do copy /y "tests\%%F" "out\%%F" >nul || exit /b 1
for %%F in (AppxManifest.xml Make.ps1 OrionTray.cs Release.ps1 setup.cmd Setup.template VerifyOnly.ps1) do copy /y "packaging\%%F" "out\%%F" >nul || exit /b 1
for %%F in (START.txt Guide.txt) do copy /y "docs\%%F" "out\%%F" >nul || exit /b 1
for %%F in (build.cmd recorder.cmd) do copy /y "scripts\%%F" "out\%%F" >nul || exit /b 1
call out\build.cmd
exit /b %errorlevel%

