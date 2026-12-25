param(
 [ValidateSet('setup','restore','check','update')][string]$Mode='setup',
 [Parameter(Position=0)][string]$Game,
 [switch]$Staged,
 [string]$Launcher,
 [string]$FFmpeg,
 [switch]$InstallVISE,
 [switch]$InstallFFmpeg,
 [switch]$Wizard,
 [switch]$DesktopShortcut,
 [switch]$InstallRenderer,
 [switch]$KeepVISE,
 [switch]$InstallWebView2
)
$ErrorActionPreference='Stop'
. "$PSScriptRoot\Dependencies.ps1"
. "$PSScriptRoot\Renderers.ps1"
$catalog=Get-Content -LiteralPath "$PSScriptRoot\renderers\catalog.json" -Raw|ConvertFrom-Json
$interactive=(!$Game -or $Wizard)
if($interactive){Add-Type -AssemblyName System.Windows.Forms}
if(!$Game){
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
$exe=Resolve-TVRunner $Game
$adapters=@()
Write-Host "Selected runner: $($exe.FullName)"
if($exe.Extension -ne '.exe'){throw 'Select the actual .exe file beside your VISE install.'}
$root=$exe.DirectoryName
$base=Join-Path $PSScriptRoot 'payload'
$backupRoot=Join-Path $root 'MoroccanTV-backups'
$targets=@('TV-Maroc\Legacy.txt','TV-Maroc\Home.wav')
foreach($entry in Get-Content -LiteralPath "$PSScriptRoot\SHA256SUMS"){
 if($entry -notmatch '^[A-Fa-f0-9]{64}  ((?:TV-Maroc|plugins)\\.+)$'){throw 'Invalid package manifest'}
 $targets+=$Matches[1]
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
function Set-TVShortcut($dir,[switch]$Undo){
 $desktop=[Environment]::GetFolderPath('DesktopDirectory')
 if(!$desktop -or !(Test-Path -LiteralPath $desktop -PathType Container)){throw 'Desktop unavailable'}
 $target=Join-Path $root 'Play-Moroccan-TV.cmd'
 $label=if($exe.Name -like 'larp*.exe'){'LARP'}elseif($exe.Name -eq 'vodka.exe'){'VODKA'}else{$exe.BaseName}
 $folder=Get-Item -LiteralPath $root
 if($folder.Name -eq 'bin'){$folder=$folder.Parent}
 $title=$folder.Name -replace '^(vodka|larp)[- ](?=\d)',"$label "
 if($title -notlike "$label*"){$title="$label - $title"}
 $record=Join-Path $dir 'desktop.json'
 if($Undo -and !(Test-Path -LiteralPath $record)){return}
 $shell=New-Object -ComObject WScript.Shell
 if($Undo){
  $info=Get-Content -LiteralPath $record -Raw|ConvertFrom-Json
  if($info.Name -notmatch '^.+ - Moroccan TV( \(\d+\))?\.lnk$' -or $info.Name -ne [IO.Path]::GetFileName($info.Name)){return}
  $path=Join-Path $desktop $info.Name
  if(!(Test-Path -LiteralPath $path -PathType Leaf)){return}
  if(((Get-Item -LiteralPath $path).Attributes -band [IO.FileAttributes]::ReparsePoint) -or (Get-FileHash -LiteralPath $path).Hash -ne $info.Hash -or $shell.CreateShortcut($path).TargetPath -ne $target){Write-Host 'Changed shortcut preserved.';return}
  Remove-Item -LiteralPath $path
  return
 }
 foreach($i in 1..100){
  $suffix=if($i -gt 1){" ($i)"}else{''}
  $name="$title - Moroccan TV$suffix.lnk"
  $path=Join-Path $desktop $name
  if(Test-Path -LiteralPath $path){
   if($shell.CreateShortcut($path).TargetPath -eq $target){Write-Host "Existing desktop shortcut: $path";return}
   continue
  }
  $tmp=Join-Path $dir 'launch.lnk'
  $link=$shell.CreateShortcut($tmp)
  $link.TargetPath=$target
  $link.WorkingDirectory=$root
  $link.WindowStyle=7
  $link.IconLocation=$exe.FullName+',0'
  $link.Description='Launch with Moroccan TV enabled | MSGCLOSE'
  $link.Save()
  if($shell.CreateShortcut($tmp).TargetPath -ne $target){throw 'Shortcut verification failed'}
  @{Name=$name;Hash=(Get-FileHash -LiteralPath $tmp).Hash}|ConvertTo-Json|Set-Content -LiteralPath $record -Encoding UTF8
  [IO.File]::Copy($tmp,$path,$false)
  Write-Host "Desktop shortcut: $path"
  return
 }
 throw 'No free shortcut name'
}
function Restore-Files($dir){
 $list=Get-Content -LiteralPath "$dir\files.txt"
 if($Mode -eq 'restore' -and $KeepVISE){$list=@($list|Where-Object {$_ -notin $viseFiles})}
 foreach($rel in $list){
  if($rel -notin $targets){throw "Unexpected file in backup: $rel"}
  Assert-LocalFile $rel
  Assert-LocalFile ($dir.Substring($root.Length+1)+'\old\'+$rel)
  Assert-LocalFile ($dir.Substring($root.Length+1)+'\replaced\'+$rel)
  if($rel -in 'vodka.exe','larp.exe','larp-znver5.exe'){
   $old="$dir\old\$rel"
   if(!(Test-Path -LiteralPath $old -PathType Leaf)){throw "No runner backup for $rel"}
   $oldHash=(Get-FileHash -LiteralPath $old).Hash
   $currentHash=(Get-FileHash -LiteralPath "$root\$rel").Hash
   if(!($catalog|Where-Object {$_.name -eq $rel -and $_.original -eq $oldHash -and ($currentHash -in $_.original,$_.patched -or $currentHash -in $_.previousPatches)})){throw "Runner changed after setup. Restore the matching build first: $rel"}
  }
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
 try{Set-TVShortcut $dir -Undo}catch{Write-Warning "Shortcut left in place. $_"}
 Rename-Item -LiteralPath "$dir\files.txt" -NewName 'restored.txt'
}
if($Mode -ne 'check'){
 $busy=Get-Process -Name @($exe.BaseName,'TVRoom','vodka-launcher','larp-launcher','larp-znver5') -ErrorAction SilentlyContinue
 foreach($proc in $busy){
  if(!$proc.Path -or $proc.Path.StartsWith($root+'\',[StringComparison]::OrdinalIgnoreCase) -or
     ($proc.Name -eq 'larp-launcher' -and $proc.Path -eq (Join-Path (Split-Path $root -Parent) 'larp-launcher.exe'))){
   throw 'Close the selected game, launcher and TV player first.'
  }
 }
}
Assert-LocalFile 'MoroccanTV-backups'
if($Mode -eq 'restore'){
 if($interactive -and !(Confirm-Dependency "Restore the latest Moroccan TV backup in $root ?")){return}
 $targets+=$viseFiles
 $targets+=@('vodka.exe','larp.exe','larp-znver5.exe')
 $targets+='TV-Maroc\ffmpeg.exe'
 $last=Get-ChildItem -LiteralPath $backupRoot -Directory|Where-Object {Test-Path -LiteralPath "$($_.FullName)\files.txt"}|Sort-Object Name -Descending|Select-Object -First 1
 if(!$last){throw 'No pending backup found.'}
 Restore-Files $last.FullName
 Write-Host "Previous files restored. Replaced files kept under $($last.FullName)"
 return
}
$runners=@($exe)
if($exe.Name -eq 'larp.exe' -and (Test-Path -LiteralPath "$root\larp-znver5.exe" -PathType Leaf)){
 $runners+=Get-Item -LiteralPath "$root\larp-znver5.exe"
}
$formats=@(foreach($runner in $runners){
 Assert-LocalFile $runner.Name
 $format=Get-TVBridge $runner
 if($format -eq 'none'){
  $adapter=Get-TVAdapter $runner
  $adapters+=$adapter
  $targets+=$adapter.name
  $format='hd'
 }
 $format
})
$hd=$formats -contains 'hd'
$legacy=$formats -contains 'legacy'
if($hd -and $legacy){throw 'Mixed HD and legacy CPU variants. Use a matching pair before installing.'}
$defaultLauncher=$null
if($exe.Name -eq 'vodka.exe' -and (Test-Path -LiteralPath "$root\vodka-launcher.exe")){$defaultLauncher='vodka-launcher.exe'}
if($exe.Name -like 'larp*.exe'){
 if(Test-Path -LiteralPath "$root\larp-launcher.exe" -PathType Leaf){$defaultLauncher='larp-launcher.exe'}
 elseif(Test-Path -LiteralPath "$root\..\larp-launcher.exe" -PathType Leaf){$defaultLauncher='..\larp-launcher.exe'}
 if(!$Launcher -and !$defaultLauncher -and (Split-Path $root -Leaf) -eq 'bin'){
  $starts=@(foreach($name in 'series-s.cmd','series-x.cmd'){
   $path=Join-Path (Split-Path $root -Parent) $name
   if(Test-Path -LiteralPath $path -PathType Leaf){Get-Item -LiteralPath $path}
  })
  if($starts.Count -gt 1){throw 'Both Series launchers found. Pass -Launcher with the one you use.'}
  if($starts.Count -eq 1){
   if($starts[0].Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Linked launcher refused.'}
   $Launcher=$starts[0].FullName
   Write-Host "Detected original launcher: $Launcher"
  }
 }
}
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
$hasRadio=(Test-Path -LiteralPath "$root\plugins\gta6-custom-radio\radio-ffmpeg.exe" -PathType Leaf) -or (Test-Path -LiteralPath "$root\TV-Maroc\ffmpeg.exe" -PathType Leaf)
if($Mode -eq 'update'){
 if(!(Test-Path -LiteralPath "$root\Moroccan-TV-version.txt" -PathType Leaf) -or !(Test-Path -LiteralPath "$root\TV-Maroc\TVRoom.exe" -PathType Leaf)){
  throw 'No installed Moroccan TV found here. Use setup.cmd for a fresh installation.'
 }
 if($needsVise -or $adapters.Count){throw 'Your renderer or VISE needs repair. Run setup.cmd instead.'}
 if($interactive -and !(Confirm-Dependency "Update Moroccan TV to 1.3.0 in $root ? Keep existing launcher, lists and levels. Includes full uBlock Origin in the TV browser. Use restore.cmd to undo.")){return}
 $targets=@($targets|Where-Object {$_ -notin 'Play-Moroccan-TV.cmd','TV-Maroc\Decoder.txt','TV-Maroc\Legacy.txt'})
}
if($needsVise){
 foreach($rel in ($viseFiles+@('ViceHook.dll','mods\ViceHook.dll','plugins\ViceHook.dll'))){
  Assert-LocalFile $rel
  if(Test-Path -LiteralPath "$root\$rel"){throw "Loader conflict at $rel. Install compatible VISE manually. No files replaced."}
 }
 if($Mode -eq 'check'){Write-Host 'VISE missing. Setup can install VISE 0.9.8 for offline story 1.0.2.1.'}
 }
if($interactive -and $Mode -eq 'setup'){
 $plan=@("Install Moroccan TV 1.3.0 for offline story 1.0.2.1?",$exe.FullName,'')
 if(Test-Path -LiteralPath "$root\Moroccan-TV-version.txt"){$plan+="Upgrade detected. Your channel lists and saved TV levels stay in place. Restore once to return to your previous TV."}
 if($Launcher){$plan+="The TV shortcut will use this launcher: $Launcher"}
 if($adapters.Count){$plan+="Back up and replace the matched runner with $($adapters[0].title) + TV."}
 if($adapters.Count -gt 1){$plan+='Both LARP CPU variants will use the universal build until restored.'}
 if($needsVise){$plan+='Install the third-party VISE 0.9.8 loader. Existing plugins may run on startup.'}
 if(!$hasRadio -and !$FFmpeg){$plan+='Install FFmpeg for radio.'}
 $plan+='Install Microsoft WebView2 if missing. This shared runtime remains after rollback.'
 $plan+='Enable full uBlock Origin 1.78.2 in the TV browser. It can read and filter sites in that profile.'
 $plan+='Uses a separate browser profile and the Moroccan TV shortcut.'
 $plan+='Use restore.cmd to undo the game-folder changes and remove the new shortcut.'
 if(!(Confirm-Dependency ($plan -join [Environment]::NewLine))){Write-Host 'Cancelled. No files changed. Drag the shortcut onto setup.cmd to try again.'; return}
 $InstallVISE=$true
 $InstallRenderer=$true
 $InstallWebView2=$true
 $InstallFFmpeg=$true
}
if($needsVise){
 if($Mode -eq 'setup' -and !$InstallVISE){throw 'VISE required. Setup cancelled.'}
}
if($Mode -eq 'setup' -and $adapters.Count -and !$InstallRenderer){
 if(!(Confirm-Dependency "Install the bundled TV renderer for $($adapters[0].title) in $root ? The original runner will be backed up. Use restore.cmd to undo.")){throw 'Renderer installation declined. No files changed.'}
}
$stage=$null
try{
if($Mode -eq 'setup'){
 $stage=Join-Path ([IO.Path]::GetTempPath()) ('MoroccanTV-'+[guid]::NewGuid().ToString('N'))
 New-Item -ItemType Directory -Path $stage|Out-Null
}
try{$runtime=Get-WebRuntime}catch [Microsoft.Web.WebView2.Core.WebView2RuntimeNotFoundException]{$runtime=$null}
if(!$runtime -and $Mode -eq 'check'){Write-Host 'WebView2 missing. Setup can install it.'}
elseif(!$runtime){
 if((!$InstallWebView2 -and !(Confirm-Dependency 'Install Microsoft WebView2 Evergreen now? This shared runtime stays installed after TV rollback.'))){throw 'WebView2 required. https://developer.microsoft.com/microsoft-edge/webview2/'}
 Install-WebRuntime $stage
 $runtime=Get-WebRuntime
 if(!$runtime){throw 'WebView2 unavailable after installation. Restart Windows and retry.'}
}
Write-Host "WebView2 $runtime"
$hasRadio=(Test-Path -LiteralPath "$root\plugins\gta6-custom-radio\radio-ffmpeg.exe" -PathType Leaf) -or (Test-Path -LiteralPath "$root\TV-Maroc\ffmpeg.exe" -PathType Leaf)
if($hasRadio){Write-Host 'Radio decoder already present.'}
else{Write-Host 'Optional radio decoder missing. Setup can copy a trusted standalone ffmpeg.exe.'}
if($Mode -eq 'check'){if($adapters.Count){Write-Host 'Renderer upgrade available in this package.'};Write-Host 'Preflight complete. No files changed. Run setup.cmd to install.';return}
if($Mode -ne 'update' -and $interactive -and !$Staged -and !$Launcher -and !$defaultLauncher -and !$Wizard){
 $picker=New-Object Windows.Forms.OpenFileDialog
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
if(!$hasRadio -and $Mode -ne 'update'){
 if(!$FFmpeg -and ($InstallFFmpeg -or (Confirm-Dependency 'Download FFmpeg 9.1 Essentials from GyanD for radio? Choose No to select a local copy or skip radio.'))){
  try{
   Expand-Dependency FFmpeg $stage
   $FFmpeg=Join-Path $stage 'ffmpeg.exe'
  }catch{
   if(!$interactive -or !(Confirm-Dependency 'Radio decoder unavailable. Continue without radio?')){throw}
   Write-Warning $_.Exception.Message
  }
 }
 if($interactive -and !$FFmpeg -and !$InstallFFmpeg){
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
  if($rel -in 'vodka.exe','larp.exe','larp-znver5.exe'){
   $adapter=$adapters|Where-Object name -eq $rel
   Set-TVRunner $adapter $dst
   continue
  }
  switch($rel){
   'TV-Maroc\Home.wav' { if(Test-Path -LiteralPath $dst){Remove-Item -LiteralPath $dst} }
   'TV-Maroc\Legacy.txt' {
    if(!$hd){[IO.File]::WriteAllText($dst,'640x360')}
    elseif(Test-Path -LiteralPath $dst){Remove-Item -LiteralPath $dst}
   }
   'TV-Maroc\Decoder.txt' { [IO.File]::WriteAllText($dst,'0 0 0') }
   'Moroccan-TV-version.txt' { [IO.File]::WriteAllText($dst,'MSGCLOSE Moroccan TV 1.3.0') }
   'TV-Maroc\ffmpeg.exe' { Put-File $decoder.FullName $dst }
   'TV-Maroc\TVSound.asi' { Put-File "$base\plugins\TVRoom.asi" $dst }
   'Play-Moroccan-TV.cmd' {
    $lines=@('@echo off','setlocal','cd /d "%~dp0"','set "TV_MAROC_NATIVE=1"','if not exist logs mkdir logs','set "MOROCCAN_TV_LOG=%CD%\logs\moroccan-tv.err"')
    if($Launcher){
     $lines+='cd /d "%~dp0'+$prefix+'" || exit /b 1'
     $lines+='"%~dp0'+$prefix+$batch.Name+'" %* 2>"%MOROCCAN_TV_LOG%"'
    }elseif($defaultLauncher){
     if($defaultLauncher.StartsWith('..')){$lines+='cd /d "%~dp0.." || exit /b 1'}
     $lines+='"%~dp0'+$defaultLauncher+'" %* 2>"%MOROCCAN_TV_LOG%"'
    }else{$lines+='"%~dp0'+$exe.Name+'" %* 2>"%MOROCCAN_TV_LOG%"'}
    $lines|Set-Content -LiteralPath $dst -Encoding ASCII
   }
   default {
    if($rel -in $viseFiles){Put-File "$stage\$rel" $dst}
    else{Put-File "$base\$rel" $dst}
   }
  }
 }
 if($Mode -ne 'update' -and ($interactive -or $DesktopShortcut)){
  try{Set-TVShortcut $bak}catch{Write-Warning "Desktop shortcut unavailable. Use Play-Moroccan-TV.cmd. $_"}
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
