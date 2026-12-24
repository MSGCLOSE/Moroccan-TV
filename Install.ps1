param(
 [ValidateSet('setup','restore','check')][string]$Mode='setup',
 [Parameter(Position=0)][string]$Game,
 [switch]$Staged,
 [string]$Launcher,
 [string]$FFmpeg,
 [switch]$InstallVISE,
 [switch]$InstallFFmpeg,
 [switch]$InstallWebView2
)
$ErrorActionPreference='Stop'
. "$PSScriptRoot\Dependencies.ps1"
$interactive=!$Game
if($interactive){
 Add-Type -AssemblyName System.Windows.Forms
 $near=@(foreach($dir in @($PSScriptRoot,(Split-Path $PSScriptRoot -Parent))){
  foreach($sub in 'vodka.exe','larp.exe','bin\vodka.exe','bin\larp.exe'){
   $candidate=Join-Path $dir $sub
   if(Test-Path -LiteralPath $candidate -PathType Leaf){$candidate}
  }
 })
 $picker=New-Object Windows.Forms.OpenFileDialog
 $picker.Title='Select your story runner (vodka.exe, larp.exe or compatible fork)'
 $picker.Filter='Game runner (*.exe)|*.exe'
 if($near.Count -eq 1 -and [Windows.Forms.MessageBox]::Show("Use this runner for $Mode at $($near[0])?",'Moroccan TV','YesNo') -eq 'Yes'){
  $Game=$near[0]
 }else{
  if($picker.ShowDialog() -ne 'OK'){return}
  $Game=$picker.FileName
 }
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
  Assert-LocalFile ($dir.Substring($root.Length+1)+'\replaced\'+$rel)
  if($rel -in $viseFiles -and (Test-Path -LiteralPath "$root\$rel") -and $rel -ne 'vise.ini'){
   $expected=Get-Content -LiteralPath "$dir\vise-hashes.json" -Raw|ConvertFrom-Json
   if((Get-FileHash -LiteralPath "$root\$rel").Hash -ne $expected.$rel){throw "VISE changed after setup ($rel). Preserve the newer installation before restoring."}
  }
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
 $targets+=$viseFiles
 $targets+='TV-Maroc\ffmpeg.exe'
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
$needsVise=!(Test-Path -LiteralPath "$root\vise_core.dll" -PathType Leaf)
if(!$Staged -and (Test-Path -LiteralPath "$root\TV-Maroc\TVSound.asi")){throw 'Found a launcher-managed TV plugin. See the staged install instructions to avoid duplicate plugins.'}
if($Staged -and (Test-Path -LiteralPath "$root\plugins\TVRoom.asi")){throw 'An active TVRoom plugin already exists.'}
Write-Host "Moroccan TV | $($exe.Name) | HD=$hd Legacy=$legacy | VISE present=$(!$needsVise)"
if(![Environment]::Is64BitProcess){throw 'Use Windows x64 and 64-bit PowerShell.'}
if($exe.Name -notmatch '^[a-zA-Z0-9_. -]+\.exe$'){throw 'Unsupported runner filename.'}
foreach($item in Get-Content -LiteralPath "$PSScriptRoot\SHA256SUMS"){
 $hash,$name=$item -split '  ',2
 if((Get-FileHash -LiteralPath "$base\$name").Hash -ne $hash){throw "Damaged file: $name"}
}
if($needsVise){
 if($Mode -eq 'check'){throw 'Missing VISE. Setup can offer VISE 0.9.8 for a clean 1.0.2.1 build.'}
 foreach($rel in ($viseFiles+@('ViceHook.dll','mods\ViceHook.dll','plugins\ViceHook.dll'))){
  Assert-LocalFile $rel
  if(Test-Path -LiteralPath "$root\$rel"){throw "Loader conflict at $rel. Install compatible VISE manually. No files replaced."}
 }
 if(!$InstallVISE -and !(Confirm-Dependency 'Install the third-party VISE 0.9.8 runtime for story 1.0.2.1? Includes xinput1_4.dll. Use only with a compatible clean offline build. Existing plugins may load on startup.')){throw 'VISE required. Setup cancelled.'}
}
$stage=$null
try{
if($Mode -eq 'setup'){
 $stage=Join-Path ([IO.Path]::GetTempPath()) ('MoroccanTV-'+[guid]::NewGuid().ToString('N'))
 New-Item -ItemType Directory -Path $stage|Out-Null
}
try{$runtime=Get-WebRuntime}catch [Microsoft.Web.WebView2.Core.WebView2RuntimeNotFoundException]{$runtime=$null}
if(!$runtime){
 if($Mode -eq 'check' -or (!$InstallWebView2 -and !(Confirm-Dependency 'Install Microsoft WebView2 Evergreen now? This shared runtime stays installed after TV rollback.'))){throw 'WebView2 required. https://developer.microsoft.com/microsoft-edge/webview2/'}
 Install-WebRuntime $stage
 $runtime=Get-WebRuntime
 if(!$runtime){throw 'WebView2 unavailable after installation. Restart Windows and retry.'}
}
Write-Host "WebView2 $runtime"
$hasRadio=(Test-Path -LiteralPath "$root\plugins\gta6-custom-radio\radio-ffmpeg.exe" -PathType Leaf) -or (Test-Path -LiteralPath "$root\TV-Maroc\ffmpeg.exe" -PathType Leaf)
if($hasRadio){Write-Host 'Radio decoder already present.'}
else{Write-Host 'Optional radio decoder missing. Setup can copy a trusted standalone ffmpeg.exe.'}
if($Mode -eq 'check'){return}
if($interactive -and !$Staged -and !$Launcher){
 $picker.Title='Choose your usual trusted game launcher or Cancel for direct EXE launch'
 $picker.Filter='Game launcher (*.cmd, *.bat)|*.cmd;*.bat'
 $picker.FileName=''
 $picker.InitialDirectory=$root
 if($picker.ShowDialog() -eq 'OK'){$Launcher=$picker.FileName}
}
if($Launcher){
 $batch=Get-Item -LiteralPath $Launcher
 if($batch.Name -notmatch '^[a-zA-Z0-9_(). -]+\.(cmd|bat)$' -or $batch.Name -in 'Play-Moroccan-TV.cmd','setup.cmd','check.cmd','restore.cmd'){throw 'Choose the original launcher with a simple filename.'}
 if($batch.DirectoryName -eq $root){$prefix=''}
 elseif($batch.DirectoryName -eq (Split-Path $root -Parent)){$prefix='..\'}
 else{throw 'Choose a launcher beside the runner or one folder above it.'}
}
if(!$hasRadio){
 if(!$FFmpeg -and ($InstallFFmpeg -or (Confirm-Dependency 'Download FFmpeg 9.1 Essentials from GyanD for radio? Choose No to select a local copy or skip radio.'))){
  Expand-Dependency FFmpeg $stage
  $FFmpeg=Join-Path $stage 'ffmpeg.exe'
 }
 if($interactive -and !$FFmpeg){
  $candidate=Get-Command ffmpeg.exe -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
  $picker.Title='Radio only - select a trusted standalone ffmpeg.exe or Cancel to skip radio'
  $picker.Filter='FFmpeg|ffmpeg.exe'
  $picker.FileName='ffmpeg.exe'
  if($candidate){$picker.InitialDirectory=Split-Path $candidate.Source}
  if($picker.ShowDialog() -eq 'OK'){$FFmpeg=$picker.FileName}
 }
 if($FFmpeg){
  $decoder=Get-Item -LiteralPath $FFmpeg
  if($decoder.PSIsContainer -or $decoder.Name -ne 'ffmpeg.exe'){throw 'Select ffmpeg.exe.'}
  $targets+='TV-Maroc\ffmpeg.exe'
 }else{Write-Warning 'Radio unavailable until you supply ffmpeg.exe.'}
}
if(Test-Path -LiteralPath "$root\Moroccan-TV-version.txt"){
 $targets=$targets|Where-Object {$_ -notmatch '(Channels|Radio|StartupVolume)\.txt$' -or !(Test-Path -LiteralPath "$root\$_")}
}
if($needsVise){
 Expand-Dependency VISE $stage
 $targets+=$viseFiles
}
foreach($rel in $targets){Assert-LocalFile $rel}
$bak=Join-Path $backupRoot (Get-Date -Format 'yyyyMMdd-HHmmss-fff')
New-Item -ItemType Directory -Path $bak|Out-Null
if($needsVise){
 $hashes=@{}
 foreach($rel in $viseFiles){
  if(Test-Path -LiteralPath "$root\$rel"){throw "VISE file appeared during setup: $rel"}
  $hashes[$rel]=(Get-FileHash -LiteralPath "$stage\$rel").Hash
 }
 $hashes|ConvertTo-Json|Set-Content -LiteralPath "$bak\vise-hashes.json"
}
foreach($rel in $targets){
 if(Test-Path -LiteralPath "$root\$rel" -PathType Leaf){Put-File "$root\$rel" "$bak\old\$rel"}
}
$targets|Set-Content -LiteralPath "$bak\files.txt" -Encoding UTF8
try{
 [IO.Directory]::CreateDirectory("$root\TV-Maroc")|Out-Null
 foreach($rel in $targets){
  $dst="$root\$rel"
  switch($rel){
   'TV-Maroc\Legacy.txt' {
    if(!$hd){[IO.File]::WriteAllText($dst,'640x360')}
    elseif(Test-Path -LiteralPath $dst){Remove-Item -LiteralPath $dst}
   }
   'TV-Maroc\Decoder.txt' { [IO.File]::WriteAllText($dst,'0 0 0') }
   'Moroccan-TV-version.txt' { [IO.File]::WriteAllText($dst,'MSGCLOSE Moroccan TV 1.0.0') }
   'TV-Maroc\ffmpeg.exe' { Put-File $decoder.FullName $dst }
   'TV-Maroc\TVSound.asi' { Put-File "$base\plugins\TVRoom.asi" $dst }
   'Play-Moroccan-TV.cmd' {
    $lines=@('@echo off','setlocal','cd /d "%~dp0"','set "TV_MAROC_NATIVE=1"','if not exist logs mkdir logs','set "MOROCCAN_TV_LOG=%CD%\logs\moroccan-tv.err"')
    if($Launcher){
     $lines+='cd /d "%~dp0'+$prefix+'" || exit /b 1'
     $lines+='"%~dp0'+$prefix+$batch.Name+'" %* 2>"%MOROCCAN_TV_LOG%"'
    }else{$lines+='"%~dp0'+$exe.Name+'" %* 2>"%MOROCCAN_TV_LOG%"'}
    $lines|Set-Content -LiteralPath $dst -Encoding ASCII
   }
   default {
    if($rel -in $viseFiles){Put-File "$stage\$rel" $dst}
    else{Put-File "$base\$rel" $dst}
   }
  }
 }
 Write-Host "Installed. Backup: $bak"
 Write-Host "Start with $root\Play-Moroccan-TV.cmd or your existing TV-enabled launcher. Press F8 at a playing TV. Use restore.cmd to undo."
}catch{Restore-Files $bak;throw}
}finally{
 if($stage -and (Test-Path -LiteralPath $stage)){
  foreach($file in ($viseFiles+@('VISE.zip','FFmpeg.zip','ffmpeg.exe','MicrosoftEdgeWebview2Setup.exe'))){
   Remove-Item -LiteralPath "$stage\$file" -ErrorAction SilentlyContinue
  }
  foreach($d in @("$stage\profiles",$stage)){try{[IO.Directory]::Delete($d,$false)}catch{Write-Verbose "Retained $d"}}
 }
}
