function Resolve-TVRunner([string]$inputPath) {
 $item=Get-Item -LiteralPath $inputPath
 if($item.Extension -eq '.lnk'){
  $shortcut=(New-Object -ComObject WScript.Shell).CreateShortcut($item.FullName)
  if(!$shortcut.TargetPath -or $shortcut.TargetPath.StartsWith('\\')){throw 'Select a local game folder instead.'}
  $item=Get-Item -LiteralPath $shortcut.TargetPath
 }
 if($item.Name -eq 'game_scarlett_master.exe'){throw 'This is the base game. Drop the port folder or launcher shortcut on setup.cmd instead.'}
 if($item.Name -in 'vodka-launcher.exe','larp-launcher.exe','series-s.cmd','series-x.cmd'){$item=Get-Item -LiteralPath $item.DirectoryName}
 if($item.Name -eq 'larp-znver5.exe' -and (Test-Path -LiteralPath "$($item.DirectoryName)\larp.exe" -PathType Leaf)){
  $item=Get-Item -LiteralPath "$($item.DirectoryName)\larp.exe"
 }
 if($item.PSIsContainer){
  $candidates=@(foreach($rel in 'vodka.exe','larp.exe','bin\larp.exe','bin\vodka.exe'){
   $f=Join-Path $item.FullName $rel
   if(Test-Path -LiteralPath $f -PathType Leaf){Get-Item -LiteralPath $f}
  })
  if(!$candidates.Count){
   $candidates=@(foreach($dir in $item.FullName,"$($item.FullName)\bin"){
    if(!(Test-Path -LiteralPath $dir -PathType Container)){continue}
    foreach($f in Get-ChildItem -LiteralPath $dir -File -Filter '*.exe'){
     if($f.Name -eq 'game_scarlett_master.exe' -or ($f.Attributes -band [IO.FileAttributes]::ReparsePoint) -or $f.Length -gt 256MB){continue}
     if((Get-TVBridge $f) -ne 'none'){$f}
    }
   })
  }
  if($candidates.Count -ne 1){throw 'Select the exact story runner EXE. For a custom fork choose the executable built with the Moroccan TV bridge.'}
  $item=$candidates[0]
 }
 if($item.Extension -ne '.exe' -or $item.FullName.StartsWith('\\') -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Choose a local runner executable.'}
 return $item
}
function Get-TVBridge($file){
 $bytes=[Text.Encoding]::ASCII.GetString([IO.File]::ReadAllBytes($file.FullName))
 if($bytes.Contains('TVMarocHD-')){return 'hd'}
 if($bytes.Contains('TVMarocRC4-')){return 'legacy'}
 return 'none'
}
function Get-TVAdapter($file){
 $hash=(Get-FileHash -LiteralPath $file.FullName).Hash
 $entry=$catalog|Where-Object {$_.original -eq $hash -and $_.name -eq $file.Name}
 if(!$entry){throw "No matching TV renderer for $($file.Name) ($hash). Check the exact release in README.md. For a fork use src\renderer\Enable-TV.ps1 on matching source and rebuild. No files changed."}
 if($entry.pack -notmatch '^[a-z0-9-]+$'){throw 'Invalid renderer package'}
 $path="$PSScriptRoot\renderers\$($entry.pack).bin"
 if(!(Test-Path -LiteralPath $path -PathType Leaf) -or (Get-FileHash -LiteralPath $path).Hash -ne $entry.patched){throw "Missing or damaged renderer for $($entry.title). Extract the whole installer ZIP."}
 if(![Text.Encoding]::ASCII.GetString([IO.File]::ReadAllBytes($path)).Contains('TVMarocHD-')){throw 'Renderer bridge missing.'}
 Write-Host "Ready to install HD renderer for $($entry.title) on $($file.FullName)"
 return $entry
}
function Set-TVRunner($adapter,$destination){
 if((Get-FileHash -LiteralPath $destination).Hash -ne $adapter.original){throw 'Runner changed during installation.'}
 $candidate="$bak\candidate.tmp"
 Put-File "$PSScriptRoot\renderers\$($adapter.pack).bin" $candidate
 if((Get-FileHash -LiteralPath $candidate).Hash -ne $adapter.patched){throw 'Renderer checksum mismatch.'}
 [IO.File]::Replace($candidate,$destination,"$bak\swap-$($adapter.name)")
}
