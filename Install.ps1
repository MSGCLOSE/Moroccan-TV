param(
 [ValidateSet('setup','restore','check')][string]$Mode='setup',
 [Parameter(Position=0)][string]$Game,
 [switch]$Staged
)
$ErrorActionPreference='Stop'
if(!$Game){
 Add-Type -AssemblyName System.Windows.Forms
 $picker=New-Object Windows.Forms.OpenFileDialog
 $picker.Title='Select your story runner (vodka.exe, larp.exe or compatible fork)'
 $picker.Filter='Game runner (*.exe)|*.exe'
 if($picker.ShowDialog() -ne 'OK'){return}
 $Game=$picker.FileName
}
$exe=Get-Item -LiteralPath $Game
if($exe.Extension -ne '.exe'){throw 'Select the actual .exe file beside your VISE install.'}
$root=$exe.DirectoryName
$base=Join-Path $PSScriptRoot 'payload'
$backupRoot=Join-Path $root 'MoroccanTV-backups'
$targets=@('TV-Maroc\Legacy.txt')
foreach($f in Get-ChildItem -LiteralPath $base -File -Recurse){
 $targets+=$f.FullName.Substring($base.Length+1)
}
if($Staged){$targets=$targets -replace '^plugins\\TVRoom\.asi$','TV-Maroc\TVSound.asi'}
$targets+='Play-Moroccan-TV.cmd'
$targets+='Moroccan-TV-version.txt'
$targets+='TV-Maroc\Decoder.txt'
function Assert-LocalFile([string]$relative) {
 if([IO.Path]::IsPathRooted($relative) -or $relative -match '\.\.|:'){throw 'Invalid file path'}
 $full=[IO.Path]::GetFullPath((Join-Path $root $relative))
 if(!$full.StartsWith($root+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Path escapes the game folder'}
 for($p=$full;$p -ne $root;$p=Split-Path $p -Parent){
  if((Test-Path -LiteralPath $p) -and ((Get-Item -LiteralPath $p -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)){throw "Linked path refused: $p"}
 }
}
function Put-File($from,$to) {
 [IO.Directory]::CreateDirectory((Split-Path $to -Parent))|Out-Null
 [IO.File]::Copy($from,$to,$true)
 if((Get-FileHash -LiteralPath $from).Hash -ne (Get-FileHash -LiteralPath $to).Hash){throw "Copy check failed: $to"}
}
function Restore-Files($dir){
 $list=Get-Content -LiteralPath "$dir\files.txt"
 foreach($rel in $list){
  if($rel -notin $targets){throw "Unexpected file in backup: $rel"}
  Assert-LocalFile $rel
  Assert-LocalFile ($dir.Substring($root.Length+1)+'\old\'+$rel)
  if(Test-Path -LiteralPath "$root\$rel" -PathType Leaf){Put-File "$root\$rel" "$dir\replaced\$rel"}
 }
 foreach($rel in $list){
  $to="$root\$rel"
  if(Test-Path -LiteralPath "$dir\old\$rel"){Put-File "$dir\old\$rel" $to}
  elseif(Test-Path -LiteralPath $to -PathType Leaf){Remove-Item -LiteralPath $to}
 }
 Rename-Item -LiteralPath "$dir\files.txt" -NewName 'restored.txt'
}
if($Mode -ne 'check' -and (Get-Process -Name @($exe.BaseName,'TVRoom') -ErrorAction SilentlyContinue)){throw 'Close the game and TV player first.'}
Assert-LocalFile 'MoroccanTV-backups'
if($Mode -eq 'restore'){
 $last=Get-ChildItem -LiteralPath $backupRoot -Directory|Where-Object {Test-Path -LiteralPath "$($_.FullName)\files.txt"}|Sort-Object Name -Descending|Select-Object -First 1
 if(!$last){throw 'No pending backup found.'}
 Restore-Files $last.FullName
 Write-Host "Previous files restored. Replaced files kept under $($last.FullName)"
 return
}
$bytes=[Text.Encoding]::ASCII.GetString([IO.File]::ReadAllBytes($exe.FullName))
$hd=$bytes.Contains('TVMarocHD-')
$legacy=$bytes.Contains('TVMarocRC4-')
$bytes=$null
if(!$hd -and !$legacy){throw 'No compatible TV renderer found. See README.md and src\renderer before installing. No files changed.'}
if(!(Test-Path -LiteralPath "$root\vise_core.dll")){throw 'VISE required alongside the game executable. See README.md.'}
if(!$Staged -and (Test-Path -LiteralPath "$root\TV-Maroc\TVSound.asi")){throw 'Found a launcher-managed TV plugin. See the staged install instructions to avoid duplicate plugins.'}
if($Staged -and (Test-Path -LiteralPath "$root\plugins\TVRoom.asi")){throw 'An active TVRoom plugin already exists.'}
Write-Host "Moroccan TV | $($exe.Name) | HD=$hd Legacy=$legacy | VISE detected"
if(!(Test-Path -LiteralPath "$root\plugins\gta6-custom-radio\radio-ffmpeg.exe") -and !(Test-Path -LiteralPath "$root\TV-Maroc\ffmpeg.exe")){
 Write-Warning 'Radio needs a trusted FFmpeg build at TV-Maroc\ffmpeg.exe. TV and apps can be used without it.'
}
if($Mode -eq 'check'){return}
foreach($item in Get-Content -LiteralPath "$PSScriptRoot\SHA256SUMS"){
 $hash,$name=$item -split '  ',2
 if((Get-FileHash -LiteralPath "$base\$name").Hash -ne $hash){throw "Damaged file: $name"}
}
if(Test-Path -LiteralPath "$root\Moroccan-TV-version.txt"){
 $targets=$targets|Where-Object {$_ -notmatch '(Channels|Radio|StartupVolume)\.txt$' -or !(Test-Path -LiteralPath "$root\$_")}
}
foreach($rel in $targets){Assert-LocalFile $rel}
$bak=Join-Path $backupRoot (Get-Date -Format 'yyyyMMdd-HHmmss-fff')
New-Item -ItemType Directory -Path $bak|Out-Null
foreach($rel in $targets){
 if(Test-Path -LiteralPath "$root\$rel" -PathType Leaf){Put-File "$root\$rel" "$bak\old\$rel"}
}
$targets|Set-Content -LiteralPath "$bak\files.txt" -Encoding UTF8
try{
 foreach($rel in $targets){
  $dst="$root\$rel"
  switch($rel){
   'TV-Maroc\Legacy.txt' {
    if(!$hd){[IO.File]::WriteAllText($dst,'640x360')}
    elseif(Test-Path -LiteralPath $dst){Remove-Item -LiteralPath $dst}
   }
   'TV-Maroc\Decoder.txt' { [IO.File]::WriteAllText($dst,'0 0 0') }
   'Moroccan-TV-version.txt' { [IO.File]::WriteAllText($dst,'MSGCLOSE Moroccan TV 1.0 beta') }
   'TV-Maroc\TVSound.asi' { Put-File "$base\plugins\TVRoom.asi" $dst }
   'Play-Moroccan-TV.cmd' {
    $lines=@('@echo off','setlocal','cd /d "%~dp0"','set "TV_MAROC_NATIVE=1"','if not exist logs mkdir logs','set "MOROCCAN_TV_LOG=%CD%\logs\moroccan-tv.err"')
    $lines+='"%~dp0'+$exe.Name+'" %* 2>"%MOROCCAN_TV_LOG%"'
    $lines|Set-Content -LiteralPath $dst -Encoding ASCII
   }
   default { Put-File "$base\$rel" $dst }
  }
 }
 Write-Host "Installed. Backup: $bak"
 Write-Host 'Use your existing TV-enabled launcher or see README.md to enable the renderer. Press F8 at a playing TV.'
}catch{Restore-Files $bak;throw}
