$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot
$env:MOROCCAN_TV_TEST='1'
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
 & "$repo\Install.ps1" -Mode update -Game $exe
 if(!(Select-String -LiteralPath $list -SimpleMatch -Pattern 'Local sample=')){throw 'Lost custom list'}
 Add-Content $list -Value @('Local sample=https://example.invalid/dup','bad=file:///test','no equals sign')
 Run-Player check 2
 & "$repo\Install.ps1" -Mode restore -Game $exe
 & "$repo\Install.ps1" -Mode restore -Game $exe
 if((Test-Path "$folder\plugins\TVRoom.asi") -or (Get-Content "$folder\TV-Maroc\StartupVolume.txt") -ne '12'){throw 'Rollback failed'}
}
[IO.File]::WriteAllText($exe,'unpatched')
$blocked=$false
try{& "$repo\Install.ps1" -Mode setup -Game $exe}catch{if($_.Exception.Message -like 'No matching TV renderer*'){$blocked=$true}else{throw}}
if(!$blocked){throw 'Incompatible build accepted'}
$folder=Join-Path $dir 'Fresh bin'
New-Item -ItemType Directory -Path $folder|Out-Null
$exe="$folder\vodka.exe"
[IO.File]::WriteAllText($exe,'TVMarocRC4-')
[IO.File]::WriteAllText("$folder\vise_core.dll",'fixture')
[IO.File]::WriteAllText("$dir\ffmpeg.exe",'decoder fixture')
$launcher="$dir\Start Story (S).bat"
Set-Content -LiteralPath $launcher -Encoding ASCII -Value @('@echo off','echo %TV_MAROC_NATIVE%-%1>test.txt','echo log 1>&2')
$before=(Get-FileHash -LiteralPath $launcher).Hash
& "$repo\check.cmd" $exe
if($LASTEXITCODE -or (Test-Path "$folder\TV-Maroc")){throw 'Preflight failed'}
& "$repo\setup.cmd" $exe -Launcher $launcher -FFmpeg "$dir\ffmpeg.exe"
if($LASTEXITCODE -or !(Test-Path "$folder\TV-Maroc\ffmpeg.exe")){throw 'Fresh install failed'}
& "$folder\Play-Moroccan-TV.cmd" sample
if((Get-Content "$dir\test.txt") -ne '1-sample' -or !(Select-String -Path "$folder\logs\moroccan-tv.err" -Pattern 'log')){throw 'Launch failed'}
& "$repo\restore.cmd" $exe
if($LASTEXITCODE -or (Test-Path "$folder\TV-Maroc\ffmpeg.exe") -or (Test-Path "$folder\Play-Moroccan-TV.cmd") -or (Get-FileHash -LiteralPath $launcher).Hash -ne $before){throw 'Fresh rollback failed'}
$clean=Join-Path $dir 'Loader conflict'
New-Item -ItemType Directory -Path $clean|Out-Null
[IO.File]::WriteAllText("$clean\test.exe",'TVMarocHD-')
[IO.File]::WriteAllText("$clean\xinput1_4.dll",'other loader')
try{
 & "$repo\Install.ps1" -Game "$clean\test.exe" -InstallVISE
 throw 'Loader conflict missed'
}catch{if($_.Exception.Message -notlike 'Loader conflict at*'){throw}}
if((Get-Content "$clean\xinput1_4.dll") -ne 'other loader' -or (Test-Path "$clean\TV-Maroc")){throw 'Loader overwritten'}
. "$repo\Dependencies.ps1"
$packages['VISE'][1]='wrong'
function Receive-Dependency($url,$file){[IO.File]::WriteAllText($file,'bad package')}
try{Expand-Dependency VISE $clean;throw 'Invalid download allowed'}catch{if($_.Exception.Message -notlike '*checksum mismatch*'){throw}}
Write-Host 'PASS: both formats, custom lists, invalid URLs, preserved edits, unsupported port, fresh install, launcher, decoder, rollback, loader conflict and bad package.'
