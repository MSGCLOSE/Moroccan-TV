function Resolve-TVRunner([string]$inputPath) {
 $item=Get-Item -LiteralPath $inputPath
 if($item.Extension -eq '.lnk'){
  $shortcut=(New-Object -ComObject WScript.Shell).CreateShortcut($item.FullName)
  if(!$shortcut.TargetPath -or $shortcut.TargetPath.StartsWith('\\')){throw 'Select a local game folder instead.'}
  $item=Get-Item -LiteralPath $shortcut.TargetPath
 }
 if($item.Name -eq 'game_scarlett_master.exe'){throw 'This is the base game. Drop the port folder or launcher shortcut on setup.cmd instead.'}
 if($item.Name -in 'vodka-launcher.exe','larp-launcher.exe'){$item=Get-Item -LiteralPath $item.DirectoryName}
 if($item.PSIsContainer){
  $candidates=@(foreach($rel in 'vodka.exe','larp.exe','bin\larp.exe','bin\vodka.exe'){
   $f=Join-Path $item.FullName $rel
   if(Test-Path -LiteralPath $f -PathType Leaf){Get-Item -LiteralPath $f}
  })
  if($candidates.Count -ne 1){throw 'Select the specific vodka.exe or larp.exe in your port folder.'}
  $item=$candidates[0]
 }
 if($item.Extension -ne '.exe' -or $item.FullName.StartsWith('\\') -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Choose a local runner executable.'}
 return $item
}
function Get-TVAdapter($file){
 $hash=(Get-FileHash -LiteralPath $file.FullName).Hash
 $entry=$catalog|Where-Object {$_.original -eq $hash -and $_.name -eq $file.Name}
 if(!$entry){throw "No compatible TV renderer found for $($file.Name) ($hash). Use a supported original build. No files changed."}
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
