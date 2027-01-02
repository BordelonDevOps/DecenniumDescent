param([Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Run)
$ErrorActionPreference='Stop'
$dir=$PSScriptRoot
$editor=Join-Path $env:ProgramFiles 'Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe'
$out=Join-Path $dir $Run
$cache=(Resolve-Path "$dir/../strideWin").Path
$project=Join-Path $cache 'P'
$log=Join-Path $out 'build.log'
$runner=Join-Path $cache 'com.decennium.foundation/Editor/Builder/SimpleBuildLocal.cs'
if(Test-Path "$project/Temp/UnityLockfile"){throw 'Build project in use'}
if(Test-Path $out){throw 'Pick a new name'}
& python "$dir/freeze.py" $Run
if($LASTEXITCODE -ne 0){throw 'Source staging failure'}
$start=[datetime]::UtcNow
$arguments='-batchmode -noaudio -job-worker-count 2 -force-d3d11 -projectPath "'+$project+'" -buildTarget Win64 -executeMethod SimpleBuildLocal.Run -quit -simpleOut "'+$out+'" -logFile "'+$log+'"'
$p=Start-Process -FilePath $editor -ArgumentList $arguments -PassThru -WindowStyle Hidden
Write-Host "Unity Windows build process $($p.Id) at $($start.ToString('o'))"
while(!$p.WaitForExit(7000)){
 foreach($child in Get-CimInstance Win32_Process -Filter "ParentProcessId=$($p.Id) AND (Name='Unity.ILPP.Runner.exe' OR Name='dotnet.exe')"){
  if($child.Name -eq 'Unity.ILPP.Runner.exe' -or $child.CommandLine.Contains('VBCSCompiler.dll')){
   $job=Get-Process -Id $child.ProcessId -ErrorAction SilentlyContinue
   if($job -and $job.PriorityClass -eq 'BelowNormal'){
    try{$job.PriorityClass='Normal'}catch{if(!$job.HasExited){Write-Warning $_.Exception.Message}}
   }
  }
 }
}

[ordered]@{pid=$p.Id;started=$start.ToString('o');finished=[datetime]::UtcNow.ToString('o');durationSeconds=[int]([datetime]::UtcNow-$start).TotalSeconds;exit=$p.ExitCode;buildMethod='SimpleBuildLocal.Run';target='StandaloneWindows64';configuration='Development';driverSha256=(Get-FileHash $runner).Hash}|ConvertTo-Json|Set-Content "$out/build-launch.json"
if((Get-FileHash $runner).Hash -eq (Get-FileHash "$out/build.cs.txt").Hash){Remove-Item -LiteralPath $runner}
if($p.ExitCode -ne 0){throw "Unity exited $($p.ExitCode)"}
$record=Get-Content "$out/player/BUILD_RESULT.json" -Raw|ConvertFrom-Json
if($record.result -ne 'Succeeded' -or $record.errors -or !(Test-Path "$out/player/CampfireAmbush.exe")){throw "Build failed or no player"}
& python "$dir/verify.py" $Run
if($LASTEXITCODE -ne 0){throw 'Build verification failure'}
& pwsh -NoProfile -File "$dir/shortcut.ps1" -Run $Run
if($LASTEXITCODE -ne 0){throw 'Shortcut creation failed'}
if(Test-Path "$out/NO_PLAYBACK"){Write-Output 'Standalone compile verified, playback deferred by request';exit 0}
& pwsh -NoProfile -File "$dir/smoke.ps1" -Player "$out/player" -Name "$Run/smoke" -Seed 14
if($LASTEXITCODE -ne 0){throw 'Batch startup failed'}
& pwsh -NoProfile -File "$dir/smoke.ps1" -Player "$out/player" -Name "$Run/smoke-1" -Seed 1
if($LASTEXITCODE -ne 0){throw 'Seed 1 startup failed'}
$managed=Join-Path $out 'player/CampfireAmbush_Data/Managed'
& pwsh -NoProfile -File "$dir/hud-replay.ps1" -Managed $managed -Trial '../shade/Thief04' -Name "$Run/hud"
if($LASTEXITCODE -ne 0){throw 'HUD replay failure'}
Write-Host "Windows candidate built and smoke passed"

