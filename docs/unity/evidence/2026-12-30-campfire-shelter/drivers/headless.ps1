#requires -Version 7
param([Parameter(Mandatory)][string]$CompiledRun,[string]$Name='Headless',[string]$Held='HeadlessHold',[string]$Seeds='1,14,3,19,2,9,4,816',[switch]$SkipHold,[switch]$HoldOnly,[switch]$SkipStall,[switch]$StallOnly)
$ErrorActionPreference='Stop'
$run=(Resolve-Path -LiteralPath $CompiledRun).Path
$driver=Join-Path $PSScriptRoot 'full.ps1'
$sha=(Get-FileHash -LiteralPath "$PSScriptRoot/verified.json").Hash
function Invoke-FreshCombat {
 param([int]$Seed,[string]$Set,[switch]$OpeningHold,[switch]$ExactStall)
 if(Test-Path "$PSScriptRoot/FreshCombat/pause.flag"){throw 'Stop requested at run boundary'}
 $out=(New-Item -Path "$PSScriptRoot/FreshCombat/$Set/a2-$Seed" -ItemType Directory).FullName
 $temp=(New-Item -Path "$out/scope" -ItemType Directory).FullName
 $envs=@{}
 foreach ($key in 'TMP','TEMP','APPDATA','LOCALAPPDATA','USERPROFILE','HOME','XDG_CACHE_HOME','DOTNET_CLI_HOME'){
   $envs[$key]=(New-Item -Path "$temp/$key" -ItemType Directory).FullName
 }
 $envs['PSModuleAnalysisCachePath']="$temp/PowerShellCache"
 $argList='-NoProfile -File "'+$driver+'" -OutDir "'+$out+'" -Arm a2 -Seed '+$Seed+' -CompiledRun "'+$run+'"'
 if($ExactStall){$argList+=' -StallPrefix'}
 if($OpeningHold){$argList+=' -HoldOpening'}
 $start=[datetime]::UtcNow
 $proc=Start-Process -FilePath "$PSHOME/pwsh.exe" -ArgumentList $argList -PassThru -WindowStyle Hidden -Environment $envs -RedirectStandardOutput "$out/out.txt" -RedirectStandardError "$out/error.txt"
 [ordered]@{pid=$proc.Id;seed=$Seed;arm='a2';hold=$OpeningHold.IsPresent;stall=$ExactStall.IsPresent;startedUtc=$start.ToString('o');command=$argList;verifiedSha256=$sha}|ConvertTo-Json|Set-Content "$out/launch.json"
 if(!$proc.WaitForExit(1200000)){throw "Timed out at seed $Seed, still active $($proc.Id)"}
 if($proc.ExitCode -ne 0){Get-Content "$out/error.txt" -Tail 15;throw "Headless failure for $Set $Seed"}
 $g=Get-Content "$out/genesis.json" -Raw|ConvertFrom-Json
 $f=Get-Content "$out/finished.json" -Raw|ConvertFrom-Json
 if($g.processId -ne $proc.Id -or $f.pid -ne $proc.Id -or $g.revision -or $g.receipts -or !$g.canonicalEqual -or [bool]$g.hold -ne $OpeningHold.IsPresent){throw "Invalid run $out"}
 Write-Output "$Set $Seed $($f.outcome) r$($f.revision) $($f.round) rounds in $([int]([datetime]::UtcNow-$start).TotalSeconds) seconds"
}
if(!$StallOnly -and !$HoldOnly -and $Seeds.Split(',') -contains '1'){Invoke-FreshCombat -Seed 1 -Set $Name}
if(!$SkipStall -and !$HoldOnly){Invoke-FreshCombat -Seed 14 -Set 'HeadlessStall' -ExactStall}
if($StallOnly){return}
if(!$SkipHold){ Invoke-FreshCombat -Seed 14 -Set $Held -OpeningHold }
if(!$HoldOnly){
 foreach($seed in $Seeds.Split(',')){
  if($seed -eq '1'){continue}
  Invoke-FreshCombat -Seed $seed -Set $Name
 }
}
