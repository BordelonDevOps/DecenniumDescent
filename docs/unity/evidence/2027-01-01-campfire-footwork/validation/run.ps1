# Copy controls.list and focus.ps1 to a fresh artifacts/footwork directory before invoking this script from engine.
$ErrorActionPreference='Stop'
$folder="artifacts/footwork"
pwsh -NoProfile -File tools/Validate-Package.ps1 -ResultsRoot "$folder/static"
if($LASTEXITCODE -ne 0){throw "Package"}
pwsh -NoProfile -File tools/Test-Foundation.ps1 -CaseName duplicate_is_idempotent -ResultsRoot "$folder/tests"
if($LASTEXITCODE -ne 0){throw "Compilation or test failed"}
$build=(Get-ChildItem -LiteralPath "$folder/tests" -Directory | Sort-Object LastWriteTime -Descending | Select-Object -First 1).FullName
pwsh -NoProfile -File "$folder/focus.ps1" -CompiledRun $build -Name controls
if($LASTEXITCODE -ne 0){throw "See cases"}
