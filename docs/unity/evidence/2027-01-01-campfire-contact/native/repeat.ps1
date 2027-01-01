param(
 [Parameter(Mandatory)][string]$Control,
 [Parameter(Mandatory)][string]$Candidate,
 [Parameter(Mandatory)][string]$Terminal,
 [Parameter(Mandatory)][string]$Prior,
 [Parameter(Mandatory)][string]$Out,
 [ValidateSet('sight','late')][string]$Probe='late'
)
$ErrorActionPreference='Stop'
[Diagnostics.Process]::GetCurrentProcess().PriorityClass='BelowNormal'
$env:DOTNET_PROCESSOR_COUNT='1'
$root=(New-Item -ItemType Directory -Path $Out).FullName
$manifest=Get-Content "$Prior/assemblies.json" -Raw|ConvertFrom-Json
if($manifest.terminal -ne (Get-FileHash -LiteralPath $Terminal).Hash){throw 'Wrong terminal.'}
foreach($arm in 'A','B'){
    $dll=if($arm -eq 'A'){$Control}else{$Candidate}
    foreach($part in 'Core','Persistence','LabModel'){
        if($manifest.$arm.$part -ne (Get-FileHash -LiteralPath "$dll/Decennium.Foundation.$part.dll").Hash){throw "Wrong $part"}
    }
}
$pass=0
$schedule=if($Probe -eq 'late'){'ABBA'}else{'BA'}
$timeline=@()
foreach($ch in $schedule.ToCharArray()){
    $arm=[string]$ch
    $pass++
    $started=[DateTimeOffset]::UtcNow.ToString('o')
    Write-Output $started
    $dll=if($arm -eq 'A'){$Control}else{$Candidate}
    if($Probe -eq 'late'){
        pwsh -NoProfile -File "$PSScriptRoot/window.ps1" -Build $dll -Out "$root/$pass-$arm" -Terminal $Terminal -Initial "$Prior/A-late/start.ddsave"
        if($LASTEXITCODE){throw "Late $pass $arm"}
        $file="$root/$pass-$arm/details.jsonl"
        if($pass -eq 1){$first=(Get-FileHash -LiteralPath $file).Hash}
        if($first -ne (Get-FileHash -LiteralPath $file).Hash){throw 'Late trace mismatch.'}
    }else{
        pwsh -NoProfile -File "$PSScriptRoot/sight.ps1" -Build $dll -Output "$root/sight-$arm.json" -Save $Terminal
        if($LASTEXITCODE){throw "Sight $arm"}
        if((Get-FileHash -LiteralPath "$root/sight-$arm.json.trace").Hash -ne (Get-FileHash -LiteralPath "$Prior/sight-$arm.json.trace").Hash){throw 'Sight trace mismatch.'}
        $probeResult=Get-Content "$root/sight-$arm.json" -Raw|ConvertFrom-Json
        $t=$probeResult.times|Where-Object {$_.r -gt 0}
        $u=($t|Sort-Object us)[12].us
        $m=($t|Measure-Object -Property us -Average).Average
        Write-Output "$arm median $u us, mean $m us"
    }
    $timeline+=[ordered]@{pass=$pass;arm=$arm;start=$started;end=[DateTimeOffset]::UtcNow.ToString('o')}
}
if($Probe -eq 'late'){$timeline|ConvertTo-Json|Set-Content -LiteralPath "$root/launches.json"}
Get-Date -Format o

