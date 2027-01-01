# Stage snapshot and move the disposable, closed prior Win64 Library on the same drive.
$ErrorActionPreference='Stop'
$engine=(Resolve-Path -LiteralPath "$PSScriptRoot/../..").Path
$root=(Resolve-Path -LiteralPath "$engine/artifacts").Path
$old=Join-Path $root 'relayWin'
$new=Join-Path $root 'strideWin'
$cache=Join-Path $old 'P/Library'
$target=Join-Path $new 'P/Library'
if($new -ne $PSScriptRoot -or [IO.Path]::GetPathRoot($cache) -ne [IO.Path]::GetPathRoot($target)){throw 'Wrong staging area'}
foreach($k in @($root,$old,$new,"$old/P","$new/P",$cache)){
 $item=Get-Item -LiteralPath $k
 if(!$item.PSIsContainer -or $item.FullName -ne [IO.Path]::GetFullPath($k) -or $item.Attributes -band [IO.FileAttributes]::ReparsePoint){throw "Unexpected staging folder $k"}
}
function Confirm-StrideWinCacheClosed {
 if((Test-Path -LiteralPath $target) -or (Test-Path -LiteralPath "$old/P/Temp/UnityLockfile") -or (Test-Path -LiteralPath "$new/P/Temp/UnityLockfile")){throw 'Cache destination exists or project opened'}
 if(Get-CimInstance Win32_Process -Filter "Name='Unity.exe'"|Where-Object {$_.CommandLine -match 'relayWin|strideWin'}){throw 'Cache owner active'}
 foreach($name in 'ArtifactDB-lock','SourceAssetDB-lock'){
  if(Test-Path -LiteralPath "$cache/$name"){
   $lock=[IO.File]::Open("$cache/$name",[IO.FileMode]::Open,[IO.FileAccess]::Read,[IO.FileShare]::None)
   $lock.Close()
  }
 }
}
function Copy-StrideWinFiles([string]$Source,[string]$Destination){
 & robocopy.exe $Source $Destination /E /XJ /R:1 /W:1 /MT:2 /NFL /NDL /NJH /NJS /NP /COPY:DAT /DCOPY:DAT /XF 'SimpleBuildLocal.cs' 'SimpleBuildLocal.cs.meta'
 if($LASTEXITCODE -ge 8){throw "Robocopy failure $Source code $LASTEXITCODE"}
}
Confirm-StrideWinCacheClosed
foreach($name in 'Assets','ProjectSettings','Packages'){Copy-StrideWinFiles "$engine/UnityLaboratory/$name" "$new/P/$name"}
Copy-StrideWinFiles "$old/com.decennium.foundation" "$new/com.decennium.foundation"
& python "$PSScriptRoot/stage.py"
if($LASTEXITCODE -ne 0){throw 'Asset source verification failed'}
Confirm-StrideWinCacheClosed
if((Resolve-Path -LiteralPath $cache).Path -ne (Join-Path $root 'relayWin\P\Library') -or [IO.Path]::GetFullPath($target) -ne (Join-Path $root 'strideWin\P\Library')){throw 'Refusing unrelated cache path'}
Move-Item -LiteralPath $cache -Destination $target -ErrorAction Stop
if((Test-Path -LiteralPath $cache) -or !(Test-Path -LiteralPath "$target/PackageCache")){throw 'Cache move failed'}
Write-Output "Isolated Win64 Library present. No editor or player started."
