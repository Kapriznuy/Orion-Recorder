$ErrorActionPreference='Stop'
$tools=$env:ORION_SDK_BIN
$name=$env:ORION_SIGNING_CONTAINER
if(!$tools -or !$name){throw 'Set ORION_SDK_BIN and ORION_SIGNING_CONTAINER'}
$provider=[Security.Cryptography.CngProvider]::MicrosoftSoftwareKeyStorageProvider
$cer=Join-Path $PSScriptRoot 'Orion-Alpha.cer'
if(!(Test-Path $cer)){throw 'Reuse existing public Orion-Alpha.cer'}
Copy-Item $cer Delivery
function Sign-Orion([string]$file){
& "$tools\signtool.exe" sign /fd SHA256 /f $cer /csp $provider.Provider /kc $name $file
if($LASTEXITCODE){throw 'sign'}
}
& "$tools\makeappx.exe" pack /d Payload /p Delivery\Orion.msix /o|Select-Object -Last 2
if($LASTEXITCODE){throw 'pack'}
Sign-Orion Delivery\Orion.msix
(Get-FileHash $cer).Hash
$template=[IO.File]::ReadAllText((Resolve-Path Setup.template));$template=$template.Replace('PKGHASH',(Get-FileHash Delivery\Orion.msix).Hash).Replace('CERHASH',(Get-FileHash Delivery\Orion-Alpha.cer).Hash);$template.Replace("EXEPIN",(Get-FileHash Delivery\Portable\OrionHUD.exe).Hash).Replace("DLLPIN",(Get-FileHash Delivery\Portable\Orion.Recorder.dll).Hash).Replace("ICOPIN",(Get-FileHash Orion.ico).Hash)|Set-Content Setup.cs -Encoding utf8BOM
.\setup.cmd;if($LASTEXITCODE){throw 'compile'}
Sign-Orion Delivery\Orion.exe

