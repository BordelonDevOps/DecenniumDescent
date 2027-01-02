param([Parameter(Mandatory)][string]$Player,[string]$Name='player-smoke',[ValidateSet(1,14)][int]$Seed=14)
$ErrorActionPreference='Stop'
$exe=(Get-Item -LiteralPath (Join-Path $Player 'CampfireAmbush.exe')).FullName
$log=Join-Path $PSScriptRoot "$Name.log"
if(Test-Path $log){throw 'Select a new run name'}
# Coordinate launch with isolated Editor input/latency sampling.
$folder=Split-Path -Parent $log
$gateFile=Join-Path $folder 'WAIT_QUIET'
if(Test-Path -LiteralPath $gateFile){
 $until=[DateTimeOffset]::Parse((Get-Content -LiteralPath $gateFile -Raw).Trim())
 Write-Output "Holding hidden startup for paired input sampling through $until or explicit early release."
 while(!(Test-Path -LiteralPath (Join-Path $folder 'QUIET_READY')) -and [DateTimeOffset]::UtcNow -lt $until){Start-Sleep -Seconds 3}
}
# Defer startup if both Play Mode lanes are active and RAM has not recovered.
$gate=Get-Date
do{
 $freeMB=[int]((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory / 1024)
 $editors=@(Get-Process -Name Unity -ErrorAction SilentlyContinue).Count
 if($freeMB -ge 1750 -or ($editors -lt 2 -and $freeMB -ge 1100)){break}
 if((Get-Date) -gt $gate.AddMinutes(12)){throw 'Insufficient memory to launch the smoke. Retry after the Unity jobs exit.'}
 Start-Sleep -Seconds 10
}while($true)
Write-Output "Starting smoke with $freeMB MiB free and $editors Unity editors"
$arguments='-batchmode -noaudio -force-d3d11 -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -campfireTiming -campfireSeed '+$Seed+' -logFile "'+$log+'"'
$job=Start-Process -FilePath $exe -ArgumentList $arguments -WindowStyle Hidden -PassThru
$deadline=(Get-Date).AddSeconds(180)
try {
 while((Get-Date) -lt $deadline -and !$job.HasExited){
  if((Test-Path -LiteralPath $log) -and (Select-String -Path $log -Pattern '^CampfireFrames first=' -Quiet)){break}
  Start-Sleep -Milliseconds 400
 }
 Start-Sleep -Seconds 3
 # Capture at least six consecutive frame batches to check continuing fresh startup.
 while((Get-Date) -lt $deadline -and !$job.HasExited){
  if(@(Select-String -Path $log -Pattern '^CampfireFrames first=').Count -ge 6){break}
  Start-Sleep -Milliseconds 400
 }
 $lines=Get-Content $log
 if(@($lines -match '^CampfireFrames first=').Count -lt 6){throw 'Insufficient timing frames'}
 $selected=@($lines|Where-Object {$_ -match 'CampfireInfiltration |CampfireLoad |CampfireGraphics |Campfire 3D presentation initialized|Exception:|Failed to load|Error initializing'})
 $selected
 $expected='CampfireInfiltration seed='+$Seed+' revision=1 time=0 doses=3 actor=camp.party.thief phase=Approach'
 $starts=@($lines | Where-Object {$_ -cmatch '^CampfireInfiltration '})
 if($starts.Count -ne 1 -or $starts[0] -cne $expected){throw "Expected one exact fresh Infiltration marker: $expected"}
 if(!($lines -match 'Version:\s+Direct3D 11') -or $job.HasExited -or ($selected -match 'CampfireLoad ') -or !($lines -match '^CampfireFrames first=') -or !($selected -match 'Campfire 3D presentation initialized') -or ($selected -match 'Exception:|Error initializing|Failed to load')){throw 'Check startup log'}
 [ordered]@{status='PASS';scope='Windows development player fresh batch startup, D3D11, dedicated timing slot';utc=[datetime]::UtcNow.ToString('o');seed=$Seed;graphicsApi='Direct3D 11';freeMiBAtLaunch=$freeMB;editorsAtLaunch=$editors;frameBatches=@($lines -match '^CampfireFrames first=').Count;restoreMarkers=@($lines -match 'CampfireLoad ').Count;pid=$job.Id;exeSha256=(Get-FileHash -LiteralPath $exe).Hash;markers=$selected}|ConvertTo-Json -Depth 4|Set-Content (Join-Path $PSScriptRoot "$Name.json")
}finally{
 if(!$job.HasExited -and $job.Path -eq $exe){Stop-Process -InputObject $job; if(!$job.WaitForExit(120000)){throw 'Expected smoke process to exit'}}
}
