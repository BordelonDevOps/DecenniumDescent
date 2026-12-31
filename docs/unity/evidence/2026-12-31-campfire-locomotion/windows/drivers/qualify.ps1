param([Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Run,
[Parameter(Mandatory)][ValidatePattern('^[A-Fa-f0-9]{64}$')][string]$Sha)
$ErrorActionPreference='Stop'
$dir=$PSScriptRoot
$manifest=Join-Path $dir '../stride/source.json'
$local=Join-Path $dir 'stride-source.json'
if((Get-FileHash -LiteralPath $manifest).Hash -ne $Sha){throw 'Incorrect source manifest'}
Copy-Item -LiteralPath $manifest -Destination $local
if((Get-FileHash -LiteralPath $local).Hash -ne $Sha){throw 'Copied manifest mismatch'}
& pwsh -NoProfile -File "$dir/build.ps1" -Run $Run
if($LASTEXITCODE -ne 0){throw 'Build or startup failed'}
if(Test-Path "$dir/$Run/NO_PLAYBACK"){Write-Output 'Qualification deferred';exit 0}
& pwsh -NoProfile -File "$dir/replay.ps1" -Player "$dir/$Run/player" -Scope Final -Name "$Run-Recent"
if($LASTEXITCODE -ne 0){throw 'Current-profile replay failed'}
& python "$dir/pack.py" $Run $Sha
if($LASTEXITCODE -ne 0){throw 'Evidence packing failed'}
