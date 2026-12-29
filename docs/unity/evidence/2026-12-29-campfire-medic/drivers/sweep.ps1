param([string]$Name="Position",[string]$Test="campfire_ward_native",[string]$Arm="d1")
$ErrorActionPreference='Stop'
$target=Join-Path $PSScriptRoot $Name
New-Item -ItemType Directory -Path $target|Out-Null
pwsh -NoProfile -File tools/Test-Foundation.ps1 -ResultsRoot $target -CaseName $Test
if ($LASTEXITCODE){throw "Compile/test failure"}
$run=(Get-ChildItem $target -Directory -Filter 'run-*'|Select-Object -First 1).FullName
foreach($seed in 3,9,14,1,2,19,4,816){
  $out=(New-Item -Path "$target/$Arm-$seed" -ItemType Directory).FullName
  pwsh -NoProfile -File "$PSScriptRoot/cold-worker.ps1" -OutDir $out -Arm $Arm -Seed $seed -CompiledRun $run
  if ($LASTEXITCODE){throw "Failure $seed"}
  Get-Content "$out/seed$seed.tsv" -Tail 1
}
