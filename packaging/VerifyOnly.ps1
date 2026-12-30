$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$root=Join-Path $PWD 'Delivery'
$pin='236C52B2B5339D826C65A2758096D7169617FA736530DA57A1EC95CFC8ED5602'
function Test-OrionLaunch($folder,$expected){
$pr=Start-Process -FilePath (Join-Path $folder 'Orion.exe') -ArgumentList '--check','--log' -WindowStyle Hidden -Wait -PassThru
Get-Content (Join-Path $folder 'check.log')
if($pr.ExitCode -ne $expected){throw 'check'}
}
foreach($name in 'Orion.exe','Orion.msix'){
$s=Get-AuthenticodeSignature (Join-Path $root $name)
if($s.SignerCertificate.GetCertHashString([Security.Cryptography.HashAlgorithmName]::SHA256) -ne $pin){throw 'signer'}
$s.StatusMessage
}
$zip=Join-Path $PWD 'Orion-0.1.14-alpha.zip'
$clean=Join-Path $PWD ('Verify-'+[guid]::NewGuid().ToString('N'))
$files=Get-ChildItem $root -File -Recurse
if($files.Count -ne 9 -or ($files|Where-Object {$_.Extension -notin '.exe','.dll','.ico','.cer','.msix','.txt'})){throw 'payload'}
Compress-Archive -Path (Join-Path $root '*') -DestinationPath $zip
Expand-Archive $zip $clean
foreach($f in $files){$rel=[IO.Path]::GetRelativePath($root,$f.FullName);$rel;if((Get-FileHash $f.FullName).Hash -ne (Get-FileHash (Join-Path $clean $rel)).Hash){throw $rel}}
Test-OrionLaunch $clean 0
$bad=Join-Path $clean 'Negative'
New-Item -ItemType Directory $bad|Out-Null
Copy-Item "$clean\Orion.*","$clean\Orion-Alpha.cer" $bad
Add-Content "$bad\Orion.msix" 'test'
Test-OrionLaunch $bad 1
Copy-Item "$clean\Orion.msix" $bad -Force
Add-Content "$bad\Orion-Alpha.cer" 'test'
Test-OrionLaunch $bad 1
(Get-FileHash $zip).Hash




