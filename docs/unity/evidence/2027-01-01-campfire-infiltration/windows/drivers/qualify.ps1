param([Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Run,
[Parameter(Mandatory)][ValidatePattern('^[A-Fa-f0-9]{64}$')][string]$Sha,
[Parameter(Mandatory)][string]$SourceFile)
$ErrorActionPreference='Stop'
$dir=$PSScriptRoot
$manifest=(Resolve-Path -LiteralPath $SourceFile).Path
$local=Join-Path $dir 'stride-source.json'
if((Get-FileHash -LiteralPath $manifest).Hash -ne $Sha){throw 'Incorrect source manifest'}
Copy-Item -LiteralPath $manifest -Destination $local
if((Get-FileHash -LiteralPath $local).Hash -ne $Sha){throw 'Copied manifest mismatch'}
& pwsh -NoProfile -File "$dir/build.ps1" -Run $Run
if($LASTEXITCODE -ne 0){throw 'Build or startup failed'}
if(Test-Path "$dir/$Run/NO_PLAYBACK"){Write-Output 'Qualification deferred';exit 0}
& pwsh -NoProfile -File "$dir/replay.ps1" -Player "$dir/$Run/player" -Scope Final -Name "$Run-Recent"
if($LASTEXITCODE -ne 0){throw 'Bastion replay failed'}
& pwsh -NoProfile -File "$dir/infiltration.ps1" -Managed "$dir/$Run/player/CampfireAmbush_Data/Managed" -Name "$Run/infiltration"
if($LASTEXITCODE -ne 0){throw 'Infiltration checks failed'}
& python "$dir/pack.py" $Run $Sha
if($LASTEXITCODE -ne 0){throw 'Evidence packing failed'}
