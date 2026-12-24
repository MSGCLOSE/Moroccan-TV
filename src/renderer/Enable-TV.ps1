param([Parameter(Mandatory=$true)][string]$SourceRoot,[switch]$Apply)
$ErrorActionPreference='Stop'
$dir=Join-Path $SourceRoot 'crates\larp-gpu\src'
$path=Join-Path $dir 'texevents.rs'
$paint=Join-Path $dir 'maroc_video.rs'
$original=[IO.File]::ReadAllText((Resolve-Path -LiteralPath $path).Path)
if($original.Contains('maroc_video::paint') -or (Test-Path -LiteralPath $paint)){throw 'TV code already present. Inspect it before proceeding.'}
$nl=if($original.Contains([Environment]::NewLine)){[Environment]::NewLine}else{[string][char]10}
$code=$original
$edits=[ordered]@{
 'Video { plane: u32, set: u32 }'='Video { plane: u32, set: u32, player: usize }'
 'video_plane(address, at, plane, set);'='video_plane(address, at, plane, set, player);'
 'fn video_plane(address: u64, at: usize, plane: u32, set: u32)'='fn video_plane(address: u64, at: usize, plane: u32, set: u32, player: usize)'
 'found, Fill::Video { plane, set },'='found, Fill::Video { plane, set, player },'
 'Fill::Video { plane, set } =>'='Fill::Video { plane, set, .. } =>'
}
foreach($old in $edits.Keys){
 if([regex]::Matches($code,[regex]::Escape($old)).Count -ne 1){throw "Unsupported source layout at $old"}
 $code=$code.Replace($old,$edits[$old])
}
if(!$code.Contains('player: usize, set: u32, planes:') -or $code.Contains('Fill::Video { plane, set }')){throw 'Unsupported video path'}
$start=$code.IndexOf('let Some((buffer, offset, data)) = ')
if($start -lt 0){throw 'No staging buffer'}
$point=$code.IndexOf('            let copies = f',$start)
if($point -lt 0 -or $point-$start -gt 1600 -or !$code.Substring($start,$point-$start).Contains('host.fed()')){throw 'Unsupported upload loop'}
$insert='            if let Fill::Video { plane, player, .. } = fill { if let [part] = f.parts.as_slice() { maroc_video::paint(player,plane,part,data,f.total as usize); } }'
$code=$code.Insert($point,$insert+$nl)+$nl+'#[path = "maroc_video.rs"] mod maroc_video;'+$nl
if(!$Apply){Write-Host 'Matching source layout. No changes. Run with -Apply on a clean source copy.';return}
[IO.File]::Copy($path,"$path.before-moroccan-tv",$false)
[IO.File]::Copy("$PSScriptRoot\maroc_video.rs",$paint,$false)
try{[IO.File]::WriteAllText($path,$code,(New-Object Text.UTF8Encoding($false)))}
catch{[IO.File]::Copy("$path.before-moroccan-tv",$path,$true);throw}
Write-Host 'TV adapter added. Review the diff, build and test your fork before deployment.'
