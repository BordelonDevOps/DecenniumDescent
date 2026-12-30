$ErrorActionPreference='Stop'
$project=Join-Path $PSScriptRoot 'P'
$log=Join-Path $PSScriptRoot 'prewarm.log'
if((Test-Path "$project/Temp/UnityLockfile") -or (Test-Path $log)){throw 'Project in use or already warmed'}
& python "$PSScriptRoot/stage.py"
if($LASTEXITCODE -ne 0){throw 'Project verification failed'}
$p=Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe' -ArgumentList ('-batchmode -noaudio -job-worker-count 2 -force-d3d11 -projectPath "'+$project+'" -buildTarget Win64 -quit -logFile "'+$log+'"') -PassThru -WindowStyle Hidden
Write-Output "Prewarm PID $($p.Id) at $(Get-Date -Format HH:mm:ss)"
if(!$p.WaitForExit(2100000)){throw 'Unity still busy'}
if($p.ExitCode -ne 0){throw "Prewarm exit $($p.ExitCode)"}
Write-Output "Warmed at $(Get-Date -Format HH:mm:ss)"
