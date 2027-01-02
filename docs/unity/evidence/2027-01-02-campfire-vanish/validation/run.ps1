param([ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Run='Build14',
      [ValidateSet('All','Freeze','Validate','Windows','EditMode','Pack')][string]$Mode='All')
$ErrorActionPreference='Stop'
$env:PYTHONDONTWRITEBYTECODE='1'
$dir=$PSScriptRoot
$engine=(Resolve-Path "$dir/../..").Path
Set-Location -LiteralPath $engine
$seal="$dir/$Run-Source"
if($Mode -ne 'Pack'){
 & python -B "$dir/manifest.py" $Run
 if($LASTEXITCODE -ne 0){throw 'Candidate source freeze failed'}
}
if($Mode -eq 'Freeze'){return}
$manifest="$seal/source.json"
$sha=(Get-FileHash -LiteralPath $manifest).Hash
if($Mode -eq 'Validate'){
 $root=(New-Item -ItemType Directory -Path "$dir/$Run-Validation").FullName
 Copy-Item -LiteralPath "$dir/focus.ps1","$seal/controls.list" -Destination $root
 & pwsh -NoProfile -File tools/Validate-Package.ps1 -ResultsRoot "$root/static"
 if($LASTEXITCODE -ne 0){throw 'Package validation failed'}
 & pwsh -NoProfile -File tools/Test-Foundation.ps1 -CaseName duplicate_is_idempotent -ResultsRoot "$root/tests"
 if($LASTEXITCODE -ne 0){throw 'Compilation or initial regression failed'}
 $build=(Get-ChildItem -LiteralPath "$root/tests" -Directory | Select-Object -First 1).FullName
 & pwsh -NoProfile -File "$root/focus.ps1" -CompiledRun $build -Name controls
 if($LASTEXITCODE -ne 0){throw 'Focused regressions failed'}
 & python -B "$dir/results.py" $Run
 if($LASTEXITCODE -ne 0){throw 'Source binding of tests failed'}
 return
}
if($Mode -eq 'Pack'){
 & python -B "$dir/pack.py" $Run $sha
 if($LASTEXITCODE -ne 0){throw 'Portable packaging failed'}
 return
}
$native=$null
if($Mode -eq 'All'){
 foreach($relative in $Run,"$Run-Validation","$Run-EditMode","$Run-Recent"){
  if(Test-Path -LiteralPath "$dir/$relative"){throw "Choose a fresh -Run. Existing $relative"}
 }
 $options='-NoProfile -File "'+$PSCommandPath+'" -Mode Validate -Run '+$Run
 $native=Start-Process -FilePath "$PSHOME/pwsh.exe" -ArgumentList $options -PassThru -WindowStyle Hidden -RedirectStandardOutput "$seal/validation.log" -RedirectStandardError "$seal/validation-errors.log"
 Write-Output "Started parallel package + focused validation $($native.Id). Read $seal/validation.log"
}
try{
 if($Mode -in 'All','Windows'){
  & pwsh -NoProfile -File "$dir/qualify.ps1" -Run $Run -Sha $sha -SourceFile $manifest
  if($LASTEXITCODE -ne 0){throw 'Windows qualification failed'}
 }
 if($Mode -in 'All','EditMode'){
  & pwsh -NoProfile -File "$dir/edit.ps1" -Run $Run
  if($LASTEXITCODE -ne 0){throw 'Editor tests failed'}
 }
}finally{
 if($native){
  $native.WaitForExit()
  Get-Content "$seal/validation.log" -Tail 6
  if($native.ExitCode -ne 0){Get-Content "$seal/validation-errors.log" -Tail 15;throw 'See focused validation errors'}
 }
}
& python -B "$dir/manifest.py" $Run
if($LASTEXITCODE -ne 0){throw 'Candidate changed during checks'}
Write-Output "PASS $Run $Mode. Frozen source SHA256 $sha"

