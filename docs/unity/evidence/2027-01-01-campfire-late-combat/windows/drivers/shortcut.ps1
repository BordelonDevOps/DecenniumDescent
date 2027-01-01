param([Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Run)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot $Run)).Path
$player=(Resolve-Path -LiteralPath "$root/player").Path
$exe=(Resolve-Path -LiteralPath "$player/CampfireAmbush.exe").Path
$meta=Get-Content "$root/windows.json" -Raw|ConvertFrom-Json
$command='-campfireSeed 1 -force-d3d11 -screen-fullscreen 0 -screen-width 1280 -screen-height 720'
$name='Campfire Ambush - Fresh Seed 1.lnk'
$destination=Join-Path $root $name
if(Test-Path -LiteralPath $destination){throw 'Shortcut already exists'}
if($meta.exeSha256 -ne (Get-FileHash -LiteralPath $exe).Hash){throw 'Unexpected launcher'}
$wsh=New-Object -ComObject WScript.Shell
$link=$wsh.CreateShortcut($destination)
$link.TargetPath=$exe
$link.WorkingDirectory=$player
$link.Arguments=$command
$link.Description='Campfire Ambush | Fresh seed 1 | '+$Run
$link.Save()
$verified=$wsh.CreateShortcut($destination)
if($verified.Arguments -cne $command -or $verified.TargetPath -ne $exe -or $verified.WorkingDirectory -ne $player){throw 'Shortcut readback does not match'}
[ordered]@{status='PASS';file=$name;target=$meta.result.executable;args=$verified.Arguments;workingDirectory='player';sha256=(Get-FileHash -LiteralPath $destination).Hash;scope='Shortcut properties re-read with Windows Script Host. No timing flag or save argument. Fresh startup tested separately in batch.'}|ConvertTo-Json|Set-Content -LiteralPath "$root/shortcut.json"
Write-Output "Shortcut verified: $name"
