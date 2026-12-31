# PowerShell 7. Run in engine/artifacts/relayWin once relay-source.json is frozen.
# Prior baseline-smoke.ps1 seed 1 then 14 against ../bastionWin/Build01/player, names baseline-1 and baseline-14.
param([Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Run)
$ErrorActionPreference='Stop'
$dir=$PSScriptRoot
$out=Join-Path $dir $Run
$player=Join-Path $out 'player'
& pwsh -NoProfile -File "$dir/build.ps1" -Run $Run
if($LASTEXITCODE -ne 0){throw 'Check build and startup'}
& python "$dir/timing.py" $Run
if($LASTEXITCODE -ne 0){throw 'Check frame batches'}
$old=Get-Content "$dir/Build02/windows.json" -Raw | ConvertFrom-Json -AsHashtable
$new=Get-Content "$out/windows.json" -Raw | ConvertFrom-Json -AsHashtable
$reuse=$true
foreach($asm in 'Core','LabModel','Persistence'){
 $key="Decennium.Foundation.$asm.dll"
 if(!$old.allGameAssemblies[$key] -or $old.allGameAssemblies[$key] -ne $new.allGameAssemblies[$key]){$reuse=$false}
}
if(!$reuse){
$job=Start-Process -FilePath 'pwsh' -ArgumentList ('-NoProfile -File "'+$dir+'/replay.ps1" -Player "'+$player+'" -Scope All -Name Final03') -RedirectStandardOutput "$dir/Final03.log" -RedirectStandardError "$dir/Final03.err" -PassThru -WindowStyle Hidden
}
& pwsh -NoProfile -File "$dir/replay.ps1" -Player $player -Scope Final -Name Recent03
if($LASTEXITCODE -ne 0){throw 'Replay checks failed'}
if(!$reuse){
& pwsh -NoProfile -File "$dir/driver-full-per-command.ps1" -Player $player -Scope Stall -Name Stall03
if($LASTEXITCODE -ne 0){throw 'Alternate continuation failed'}
if(!$job.WaitForExit(2700000)){throw 'Full strict replay is still in progress'}
if($job.ExitCode -ne 0){throw 'Full replay failed'}
Copy-Item -LiteralPath "$dir/driver-full-per-command.ps1" -Destination "$dir/Stall03/driver-full-per-command.ps1"
}
$strict=if($reuse){'Final01'}else{'Final03'}
& python "$dir/pack03.py" $Run $strict
if($LASTEXITCODE -ne 0){throw 'Packaging evidence failed'}
