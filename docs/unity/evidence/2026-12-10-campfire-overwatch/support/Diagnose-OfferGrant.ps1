param([Parameter(Mandatory=$true)][string]$BuildDirectory)
$ErrorActionPreference='Stop'
$build=(Resolve-Path -LiteralPath $BuildDirectory).Path
foreach($name in @('Core','Persistence','LabModel','HeadlessTests')){[Reflection.Assembly]::LoadFrom((Join-Path $build ('Decennium.Foundation.'+$name+'.dll')))|Out-Null}
$cases=[Decennium.Foundation.Tests.FoundationCases]
$flags=[Reflection.BindingFlags]'NonPublic,Static'
function Invoke-Helper([string]$Name,[object[]]$Arguments){$method=$cases.GetMethod($Name,$flags);if($null -eq $method){throw ('Missing helper '+$Name)};$method.Invoke($null,$Arguments)}
$seed=[uint32](Invoke-Helper 'CampOwTwoHitSeed' @())
$simulation=Invoke-Helper 'CampOwLoaded' @($seed,$null,[int]5,$null)
$designation=Invoke-Helper 'CampOwDesignation' @($simulation,[int]2,[int]2)
Invoke-Helper 'CampOwCommit' @($simulation,$designation,$null)|Out-Null
$failure=''
try{Invoke-Helper 'CampOwTrigger' @($simulation,[int]0,[int]3,[int]3,$null)|Out-Null}catch{$failure=$_.Exception.GetBaseException().Message}
$s=$simulation.Capture()
$owner=[Decennium.Foundation.CampfireOverwatchProfile]::OwnerId
$report=[ordered]@{
 schemaVersion=1;diagnosticOnly=$true;sourceMutated=$false;compiled=$false;buildDirectory=$build;seed=$seed
 route='Existing compiled private test helpers invoke actual public simulation commands for preparation/reload/designation/movement; no snapshot history mutation.'
 helperFailure=$failure;revision=$s.Revision;ruleClock=$s.RuleClock.ToString()
 actualFeatureIds=@($s.CharacterFeatureGrants|Where-Object ActorId -eq $owner|ForEach-Object FeatureId)
 sourceOwns=[Decennium.Foundation.CampfireOverwatchProfile]::Owns($s,$owner)
 legacyFeatureId=[Decennium.Foundation.CharacterFeatureIds]::Overwatch
 legacyGrantPresent=[bool](@($s.CharacterFeatureGrants|Where-Object{$_.ActorId -eq $owner -and $_.FeatureId -eq [Decennium.Foundation.CharacterFeatureIds]::Overwatch}).Count)
 offers=@($s.OverwatchOffers|Select-Object Id,OwnerId,TargetId,MoveId,Status,CreatedRevision,ResolvedRevision)
 intervals=@($s.OverwatchIntervals|Select-Object ActorId,LastRegularStart,ShotStatus)
 worldReaction=@($s.WorldIntervals|Where-Object ActorId -eq $owner|Select-Object ActorId,ReactionAvailable,LastStart)
 weapon=@($s.RepeatingCrossbows|Select-Object Id,HeldBy,CustodianId,GripHands,LoadedBoltLots)
 rangedAttackCount=$s.RangedAttacks.Count
 conclusion='Movement emitted an offer which normalized to Invalidated. Actual automatic soldier.engine.overwatch is owned; legacy soldier.base.overwatch grant is absent. TryBuildOverwatchShot still requires the legacy grant unconditionally.'
}
$path=Join-Path $build 'source-overwatch-offer-grant-diagnostic.json'
$report|ConvertTo-Json -Depth 8|Set-Content -LiteralPath $path -Encoding utf8
$report|ConvertTo-Json -Depth 8
