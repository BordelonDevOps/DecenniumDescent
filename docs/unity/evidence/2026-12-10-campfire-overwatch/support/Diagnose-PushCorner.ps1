param([Parameter(Mandatory=$true)][string]$BuildDirectory)
$ErrorActionPreference='Stop'
$build=(Resolve-Path -LiteralPath $BuildDirectory).Path
foreach($name in @('Core','Persistence','LabModel','HeadlessTests')){Add-Type -Path (Join-Path $build ('Decennium.Foundation.'+$name+'.dll'))}
$cases=[Decennium.Foundation.Tests.FoundationCases];$flags=[Reflection.BindingFlags]'NonPublic,Static'
function Invoke-Helper([string]$Name,[object[]]$Arguments){$cases.GetMethod($Name,$flags).Invoke($null,$Arguments)}
$seed=[uint32](Invoke-Helper 'CampOwPushSeed' @($false))
$simulation=Invoke-Helper 'CampOwLoaded' @($seed,$null,[int]5,$null)
Invoke-Helper 'CampOwCommit' @($simulation,(Invoke-Helper 'CampOwDesignation' @($simulation,[int]2,[int]2)),$null)|Out-Null
Invoke-Helper 'CampOwTrigger' @($simulation,[int]0,[int]3,[int]3,$null)|Out-Null
Invoke-Helper 'CampOwCommit' @($simulation,(Invoke-Helper 'OverwatchResponse' @($simulation,$true)),$null)|Out-Null
$before=$simulation.Capture()
$choice=Invoke-Helper 'OverwatchRiderCommand' @($simulation,[Decennium.Foundation.OverwatchRider]::Push)
Invoke-Helper 'CampOwCommit' @($simulation,$choice,$null)|Out-Null
$after=$simulation.Capture()
$report=[ordered]@{schemaVersion=1;diagnosticOnly=$true;buildDirectory=$build;compiled=$false;route='Genuine compiled prepare/reload/designate/movement/Overwatch hit/Push commands; no state mutation or forged histories.';seed=$seed;beforeActors=@($before.Actors|Select-Object Id,X,Y);push=@($after.OverwatchRiderChoices|Select-Object Choice,FromX,FromY,ToX,ToY,MovedFeet,SaveNatural,SaveModifier,SaveDc,SaveSucceeded);cornerFormulaBothBlocked=[Decennium.Foundation.Laboratory.PlanarCombatGeometry]::NeighborPassesCornerRule([Decennium.Foundation.Laboratory.CombatCell]::new(3,3),[Decennium.Foundation.Laboratory.CombatCell]::new(4,4),$true,$true);sourceObservation='The two side anchors (4,3) and (3,4) are occupied by actual Deep Dwarves but are supported terrain. Existing WorldSpatialQueries.Step uses only !walkable for corner-side blockers and checks occupancy only at destination.'}
$report|ConvertTo-Json -Depth 7|Set-Content -LiteralPath (Join-Path $build 'push-corner-diagnostic.json') -Encoding utf8
$codec=[Decennium.Foundation.SnapshotCodec]::new();[IO.File]::WriteAllBytes((Join-Path $build 'push-corner-before.ddsave'),$codec.Encode($before));[IO.File]::WriteAllBytes((Join-Path $build 'push-corner-after.ddsave'),$codec.Encode($after))
$report|ConvertTo-Json -Depth 7
