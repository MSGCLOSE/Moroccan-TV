# Only these VISE runtime files are managed by setup. Never run the bundle installer.
$viseFiles=@('vise_core.dll','xinput1_4.dll','vise.ini','profiles\1.0.2.1.json','profiles\natives.1.0.2.1.json')
$packages=@{
 VISE=@('https://github.com/letilav0/VISE/releases/download/v0.9.8/VISE-Runner-Bundle-0.9.8-windows-x64.zip','5d1e76c053630d163497635390da769f77dca5f99097079c472ed06bf4919f35','VISE-Runner-Bundle-0.9.8-windows-x64/')
 FFmpeg=@('https://github.com/GyanD/codexffmpeg/releases/download/9.1/ffmpeg-9.1-essentials_build.zip','b9bbbb3acece000cbeec994f856649354e52c773807841e78908374b24d658fd','ffmpeg-9.1-essentials_build/bin/')
}
function Confirm-Dependency($message){
 if(!$interactive){return $false}
 return [Windows.Forms.MessageBox]::Show($message,'Moroccan TV | Dependencies','YesNo','Question') -eq 'Yes'
}
function Receive-Dependency($url,$file){
 Write-Host "Downloading $url"
 $ProgressPreference='SilentlyContinue'
 Invoke-WebRequest -Uri $url -UseBasicParsing -OutFile $file -TimeoutSec 300
}
function Expand-Dependency($name,$stage){
 $url,$digest,$prefix=$packages[$name]
 $archive=Join-Path $stage "$name.zip"
 $localZip="$PSScriptRoot\offline\$name.zip"
 if(Test-Path -LiteralPath $localZip -PathType Leaf){[IO.File]::Copy($localZip,$archive,$false)}
 else{Receive-Dependency $url $archive}
 if((Get-FileHash -LiteralPath $archive).Hash -ne $digest){throw "$name checksum mismatch. Installation stopped."}
 Add-Type -AssemblyName System.IO.Compression.FileSystem
 $zip=[IO.Compression.ZipFile]::OpenRead($archive)
 try{
  $files=if($name -eq 'VISE'){$viseFiles}else{'ffmpeg.exe'}
  foreach($file in $files){
   $entry=$zip.GetEntry($prefix+$file.Replace('\','/'))
   if(!$entry -or !$entry.Length){throw "Missing $file in $name"}
   $dest=Join-Path $stage $file
   [IO.Directory]::CreateDirectory((Split-Path $dest -Parent))|Out-Null
   [IO.Compression.ZipFileExtensions]::ExtractToFile($entry,$dest)
  }
 }finally{$zip.Dispose()}
}
function Assert-Bootstrap($path){
 $sig=Get-AuthenticodeSignature -LiteralPath $path
 if($sig.Status -ne 'Valid' -or $sig.SignerCertificate.Subject -notmatch '^CN=Microsoft Corporation,'){throw 'Invalid Microsoft bootstrapper signature.'}
}
function Install-WebRuntime($stage){
 $file=Join-Path $stage 'MicrosoftEdgeWebview2Setup.exe'
 Receive-Dependency 'https://go.microsoft.com/fwlink/p/?LinkId=2124703' $file
 Assert-Bootstrap $file
 $proc=Start-Process -FilePath $file -ArgumentList '/silent','/install' -WindowStyle Hidden -Wait -PassThru
 if($proc.ExitCode){throw "WebView2 setup failed ($($proc.ExitCode)). Install Evergreen manually and retry."}
}
function Get-WebRuntime {
 $oldPath=$env:PATH
 try{
  $env:PATH="$base\TV-Maroc;$oldPath"
  Add-Type -Path "$base\TV-Maroc\Microsoft.Web.WebView2.Core.dll"
  [Microsoft.Web.WebView2.Core.CoreWebView2Environment]::GetAvailableBrowserVersionString($null)
 }finally{$env:PATH=$oldPath}
}
