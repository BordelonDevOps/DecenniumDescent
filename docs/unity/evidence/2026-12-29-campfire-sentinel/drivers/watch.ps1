param([Parameter(Mandatory)][string]$Name,[switch]$Build)
$ErrorActionPreference='Stop'
$dir=$PSScriptRoot
if(Test-Path 'UnityLaboratory/Temp/UnityLockfile'){throw 'A Unity Editor is already running'}
$log=Join-Path $dir "$Name.log"
$out=Join-Path $dir $Name
if((Test-Path $log) -or (Test-Path $out)){throw 'Please use a new run name'}
$runner=if($Build){'com.decennium.foundation/Editor/Builder/SimpleBuildLocal.cs'}else{'com.decennium.foundation/Laboratory/Unity/WatchRestoreProbe.cs'}
$entry=if($Build){'SimpleBuildLocal.Run -quit'}else{'WatchRestoreProbe.Run -quit'}
$code=if($Build){'build.cs.txt'}else{'watch.cs.txt'}
if((Test-Path $runner) -or (Test-Path "$runner.meta")){throw 'Collision on local runner'}
New-Item -ItemType Directory -Path $out|Out-Null
Copy-Item -LiteralPath "$dir/$code" -Destination $runner
try{
 $pr=Join-Path $PWD 'UnityLaboratory'
 $p=Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe' -WindowStyle Hidden -PassThru -ArgumentList ('-batchmode -force-d3d11 -projectPath "'+$pr+'" -executeMethod '+$entry+' -simpleOut "'+$out+'" -logFile "'+$log+'"')
 if(!$p.WaitForExit(2400000)){throw "Unity still running as $($p.Id)"}
 Select-String -LiteralPath $log -Pattern 'error CS|Exception:|Build completed|Aborting batchmode|FAIL:|BUILD_RESULT|Exiting batchmode'|Select-Object -Last 12|ForEach-Object Line
 if($p.ExitCode -ne 0){throw "Unity exit $($p.ExitCode)"}
}finally{
 if((Get-FileHash "$dir/$code").Hash -eq (Get-FileHash $runner).Hash){
  Remove-Item -LiteralPath $runner
  if(Test-Path "$runner.meta"){Remove-Item -LiteralPath "$runner.meta"}
 }
}
