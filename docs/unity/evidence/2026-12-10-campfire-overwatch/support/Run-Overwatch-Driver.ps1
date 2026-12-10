param([Parameter(Mandatory=$true)][string]$BuildDirectory)
$ErrorActionPreference='Stop'
# Runs the real connected ten-actor source126 command driver already compiled in the
# HeadlessTests assembly. The shared runner checks every raw source hash and DLL hash.
# This is a headless native scenario, not Unity import, Play Mode, or a player build.
& (Join-Path $PSScriptRoot 'Run-Focused.ps1') -BuildDirectory $BuildDirectory `
    -CasePattern '^campfire_overwatch_actual_two_targets_and_five_paths$' -OutputName 'driver'
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
