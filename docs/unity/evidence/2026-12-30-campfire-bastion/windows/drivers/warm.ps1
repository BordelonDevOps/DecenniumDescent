$ErrorActionPreference='Stop'
$dest=$PSScriptRoot
$engine=(Resolve-Path "$dest/../..").Path
$warmRoot=(Resolve-Path "$engine/artifacts/rampartWin").Path
if((Test-Path "$warmRoot/P/Temp/UnityLockfile") -or (Test-Path "$dest/P/Temp/UnityLockfile")){throw 'Cache is active'}
function Copy-BastionWarmFiles([string]$Source,[string]$Target){
 if(!(Test-Path -LiteralPath $Source)){throw "Missing $Source"}
 & robocopy.exe $Source $Target /E /XJ /R:1 /W:1 /MT:2 /NFL /NDL /NJH /NJS /NP /COPY:DAT /DCOPY:DAT /XF 'SimpleBuildLocal.cs' 'SimpleBuildLocal.cs.meta'
 if($LASTEXITCODE -ge 8){throw "Robocopy failure $Source code $LASTEXITCODE"}
 Write-Output "Copied $(Split-Path $Source -Leaf)"
}
foreach($name in 'Assets','ProjectSettings','Packages'){Copy-BastionWarmFiles "$engine/UnityLaboratory/$name" "$dest/P/$name"}
Copy-BastionWarmFiles "$warmRoot/com.decennium.foundation" "$dest/com.decennium.foundation"
foreach($sub in 'Artifacts','PackageCache','ShaderCache','ScriptAssemblies','BurstCache','Pipeline','Bee/CachedNodeOutput','Bee/PlayerScriptAssemblies','Bee/artifacts/1900b0aE.dag','Bee/artifacts/1900b0aPDevDbg.dag','Bee/artifacts/mvdfrm'){
 Copy-BastionWarmFiles "$warmRoot/P/Library/$sub" "$dest/P/Library/$sub"
}
foreach($name in 'ShaderCache.db','ArtifactDB','SourceAssetDB','MonoManager.asset','BuildProfileContext.asset','BuildSettings.asset','EditorUserBuildSettings.asset','ScriptMapper','SpriteAtlasDatabase.asset'){
 if(Test-Path "$warmRoot/P/Library/$name"){Copy-Item -LiteralPath "$warmRoot/P/Library/$name" -Destination "$dest/P/Library/$name"}
}
$global:LASTEXITCODE=0


