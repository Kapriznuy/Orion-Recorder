$ErrorActionPreference='Stop'
New-Item -ItemType Directory Payload,Delivery\Portable|Out-Null
Copy-Item Guide.txt,START.txt Delivery
Copy-Item Tray0.ico Orion.ico -Force
.\build.cmd;if($LASTEXITCODE){throw 'build'}
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /win32icon:Orion.ico OrionTray.cs
Copy-Item Orion.ico,Small.png,Large.png,Store.png,OrionTray.exe,OrionHUD.exe,Orion.Recorder.dll,AppxManifest.xml Payload
Copy-Item OrionHUD.exe,Preview.exe,Orion.Recorder.dll,Orion.ico Delivery\Portable
.\Release.ps1


