$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot
$dir=Join-Path ([IO.Path]::GetTempPath()) ("Moroccan TV checks "+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $dir|Out-Null
Write-Host "Fixtures: $dir"
function Run-Player($action,$expected){
 $p=Start-Process -FilePath "$folder\TV-Maroc\TVRoom.exe" -ArgumentList $action -WindowStyle Hidden -Wait -PassThru
 if($p.ExitCode -ne $expected){throw "Check $action exited $($p.ExitCode)"}
}
foreach($pipe in 'TVMarocHD-','TVMarocRC4-'){
 $folder=Join-Path $dir $pipe
 $exe="$folder\sample-runner.exe"
 New-Item -ItemType Directory -Path "$folder\TV-Maroc" | Out-Null
 [IO.File]::WriteAllText($exe,$pipe)
 [IO.File]::WriteAllText("$folder\vise_core.dll",'fixture')
 [IO.File]::WriteAllText("$folder\TV-Maroc\StartupVolume.txt",'12')
 & "$repo\Install.ps1" -Mode setup -Game $exe
 if((Test-Path "$folder\TV-Maroc\Legacy.txt") -ne ($pipe -eq 'TVMarocRC4-')){throw 'Wrong format selected'}
 Run-Player verify 0
 if(!(Select-String -Path "$folder\TV-Maroc\Native.log" -SimpleMatch '25 TV, 11 radio, 0 skipped')){throw 'Catalog counts'}
 $list="$folder\TV-Maroc\Channels.txt"
 Set-Content $list -Encoding UTF8 -Value @('# test','Local sample=https://example.invalid/live.m3u8?a=b&c=d')
 Set-Content "$folder\TV-Maroc\Radio.txt" -Encoding UTF8 -Value '# radio off'
 Run-Player verify 0
 & "$repo\Install.ps1" -Mode setup -Game $exe
 if(!(Select-String -LiteralPath $list -SimpleMatch -Pattern 'Local sample=')){throw 'Lost custom list'}
 Add-Content $list -Value @('Local sample=https://example.invalid/dup','bad=file:///test','no equals sign')
 Run-Player check 2
 & "$repo\Install.ps1" -Mode restore -Game $exe
 & "$repo\Install.ps1" -Mode restore -Game $exe
 if((Test-Path "$folder\plugins\TVRoom.asi") -or (Get-Content "$folder\TV-Maroc\StartupVolume.txt") -ne '12'){throw 'Rollback failed'}
}
[IO.File]::WriteAllText($exe,'unpatched')
$blocked=$false
try{& "$repo\Install.ps1" -Mode setup -Game $exe}catch{if($_.Exception.Message -like 'No compatible TV*'){$blocked=$true}else{throw}}
if(!$blocked){throw 'Incompatible build accepted'}
Write-Host 'PASS: both formats, custom lists, duplicates, invalid URLs, preserved edits, rollback, unsupported port.'
