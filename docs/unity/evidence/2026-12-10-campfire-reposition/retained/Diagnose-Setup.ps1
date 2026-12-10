param([string]$BuildDirectory='engine/artifacts/campfire-reposition/run-20261210T161948043Z-9531ba23')
$ErrorActionPreference='Stop'
$build=(Resolve-Path -LiteralPath $BuildDirectory).Path
$binary=@()
foreach($name in @('Core','Persistence','LabModel','HeadlessTests')){
 $p=Join-Path $build ('Decennium.Foundation.'+$name+'.dll');$assembly=[Reflection.Assembly]::LoadFrom($p)
 if($name -eq 'LabModel'){$lab=$assembly}
 $binary+=@{path=$p;bytes=(Get-Item -LiteralPath $p).Length;sha256=(Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash.ToLowerInvariant()}
}
$type=[Decennium.Foundation.Tests.FoundationCases]
$flags=[Reflection.BindingFlags]'NonPublic,Static'
function Invoke-Helper([string]$Name,[hashtable]$Arguments){
 $method=$type.GetMethod($Name,$flags);$parameters=$method.GetParameters();$values=[object[]]::new($parameters.Length)
 for($i=0;$i -lt $parameters.Length;$i++){
  $p=$parameters[$i]
  if($Arguments.ContainsKey($p.Name)){$values[$i]=$Arguments[$p.Name]}
  elseif($p.IsOptional){$values[$i]=$p.DefaultValue}
  else{throw ('Missing '+$Name+'.'+$p.Name)}
 }
 $method.Invoke($null,$values)
}
$seed=Invoke-Helper 'SeedForNatural' @{natural=18}
$policy=[Decennium.Foundation.Laboratory.CampfireSourceScenario]::CreateRepositionPolicy([uint32]$seed)
$s=Invoke-Helper 'World' @{p=$policy}
$soldier=[Decennium.Foundation.Laboratory.CampfireSourceRosterContent]::Soldier
$burdenMethod=$lab.GetType('Decennium.Foundation.Laboratory.PortableEquipmentRules').GetMethod('CarriedBurden',[Reflection.BindingFlags]'Public,NonPublic,Static')
function Read-Point([string]$Label){
 $v=$s.Capture();$burden=$burdenMethod.Invoke($null,[object[]]@($v,$soldier));$body=$v.Actors|Where-Object Id -eq $soldier
 $stance=$v.Stances|Where-Object {$_.ActorId -eq $soldier -and $_.TurnOrdinal -eq $v.Encounter.TurnOrdinal}
 [ordered]@{label=$Label;revision=$v.Revision;wire=$v.WireSchemaVersion;schema=$v.SchemaVersion;clock=$v.RuleClock.ToString();processedSlot=$v.WorldSchedule.ProcessedSlot;
 baseWalkingSpeed=($v.ActorMovement|Where-Object ActorId -eq $soldier).BaseWalkingSpeed;actualWalkingSpeed=[Decennium.Foundation.Laboratory.TestOnlyClubAttackPolicy]::WalkingSpeed($v,$soldier);
 burden=$burden;body=@{x=$body.X;y=$body.Y};stance=@($stance|Select-Object ActorId,Kind,TurnOrdinal);loaded=$v.RepeatingCrossbows[0].LoadedBoltLots.Count;
 reserve=$v.AmmunitionLots[0].AvailableQuantity;originalStock=$v.AmmunitionLots[0].OriginalQuantity;random=$v.RandomState;runtime=@($v.CharacterFeatureRuntime|Where-Object ActorId -eq $soldier)}
}
$points=@(Read-Point 'genesis')
function Commit($c){Invoke-Helper 'CampRepoCommit' @{s=$s;c=$c}}
Commit (Invoke-Helper 'CampPoisonBegin' @{simulation=$s})
Commit (Invoke-Helper 'CampPoisonClock' @{simulation=$s;seconds=1000})
Commit (Invoke-Helper 'CampPoisonClock' @{simulation=$s;seconds=27800})
$points+=Read-Point 'actual-watch-completed'
Invoke-Helper 'CampHealingBegin' @{simulation=$s;beneficiaries=[string[]]@()}
Invoke-Helper 'CampTechAdvance' @{s=$s;actor=[Decennium.Foundation.Laboratory.CampfireSourceRosterContent]::Cleric}
Commit (Invoke-Helper 'Tac' @{s=$s;kind=[Decennium.Foundation.CommandKind]::TacticalStep;x=1;y=1})
Invoke-Helper 'CampTechAdvance' @{s=$s;actor=$soldier}
$points+=Read-Point 'exact-CampRepoReady-before-failed-assertion'
$codec=[Decennium.Foundation.SnapshotCodec]::new();$bytes=$codec.Encode($s.Capture())
$save=Join-Path $build 'reposition-setup-diagnostic.ddsave';[IO.File]::WriteAllBytes($save,$bytes)
$result=[ordered]@{scope='Narrow diagnostic on exact candidate2 assemblies; genuine setup commands only; no source mutation, compilation or qualification pass';build=$build;binaryHashes=$binary;seed=$seed;points=$points;snapshot=@{path=$save;bytes=$bytes.Length;sha256=(Get-FileHash -LiteralPath $save -Algorithm SHA256).Hash.ToLowerInvariant()}}
$result|ConvertTo-Json -Depth 12|Set-Content -LiteralPath (Join-Path $build 'reposition-setup-diagnostic.json') -Encoding utf8
$result|ConvertTo-Json -Depth 12
