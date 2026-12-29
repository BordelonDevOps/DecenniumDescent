param([Parameter(Mandatory)][string]$Run,[Parameter(Mandatory)][string]$Name,[string]$Mode='full',[string]$Seeds='3,9,1,2,4,14,19,816')
$ErrorActionPreference='Stop'
$folder=Join-Path $PSScriptRoot $Name
$runDir=(Get-ChildItem (Join-Path $PSScriptRoot $Run) -Directory -Filter 'run-*'|Select-Object -First 1).FullName
$arm=if($Mode -eq 'baseline'){'b1'}else{'r1'}
foreach($seed in $Seeds.Split(',')){
 $out=(New-Item -Path "$folder/$arm-$seed" -ItemType Directory).FullName
 pwsh -NoProfile -File "$PSScriptRoot/$Mode.ps1" -OutDir $out -Arm $arm -Seed $seed -CompiledRun $runDir
 if ($LASTEXITCODE){throw "Failure $seed"}
 Get-Content "$out/seed$seed.tsv" -Tail 1
 (Get-Content "$out/defense.tsv" | Select-String 'PAID|GUARD').Count
}
