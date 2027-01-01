$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath "$PSScriptRoot/../../artifacts/strideWin").Path
if($root -ne $PSScriptRoot -or (Test-Path "$root/P/Temp/UnityLockfile")){throw 'Invalid root or open import'}
$library=(Resolve-Path -LiteralPath "$root/P/Library").Path
if($library -ne (Join-Path $root 'P\Library') -or (Get-Item -LiteralPath $library).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Invalid Library'}
$retired=(New-Item -ItemType Directory -Path "$root/inherited").FullName
$bee=(New-Item -ItemType Directory -Path "$retired/Bee").FullName
if($retired -ne (Join-Path $root 'inherited') -or $bee -ne (Join-Path $retired 'Bee')){throw 'Invalid retirement folder'}
foreach($name in 'ilpp.pid','PackageManager','ArtifactDB-lock','SourceAssetDB-lock'){
 $src=Join-Path $library $name
 if(Test-Path -LiteralPath $src){
  $item=Get-Item -LiteralPath $src
  if($item.FullName -ne $src -or $item.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Invalid artifact'}
  Move-Item -LiteralPath $item.FullName -Destination $retired
 }
}
foreach($file in Get-ChildItem -File -LiteralPath "$library/Bee"){
 if($file.DirectoryName -ne (Join-Path $library 'Bee') -or $file.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected Bee file'}
 Move-Item -LiteralPath $file.FullName -Destination $bee
}
