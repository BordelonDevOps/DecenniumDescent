$ErrorActionPreference='Stop'
$root='engine/artifacts/admitted-command-surface/special-catalog/candidate04/run-20261201T074944104Z-62d9bf59'
foreach($part in 'Core','Persistence','LabModel','HeadlessTests'){Add-Type -Path (Join-Path $root "Decennium.Foundation.$part.dll")}
$flags=[Reflection.BindingFlags]'Static,NonPublic,Instance';$t=[Decennium.Foundation.Tests.FoundationCases]
$live=$t.GetMethod('NewFerryExpedition',$flags).Invoke($null,@())
$path='engine/artifacts/admitted-command-surface/special-catalog/candidate04/focused-other/cases/int05_special_catalog_genuine_opportunity_sanctuary_denial/catalog-opportunity-input.ddsave'
$live.Restore([IO.Path]::GetFullPath($path));$sim=$t.GetMethod('CastingSimulation',$flags).Invoke($null,@($live))
for($i=0;$i-lt4;$i++){$t.GetMethod('EndCatalogTurn',$flags).Invoke($null,@($live))}
$t.GetMethod('GuardCatalogTurn',$flags).Invoke($null,@($live));$s=$sim.Capture()
$seat=[Decennium.Foundation.Laboratory.ExpeditionSeat]::Player
$c=[Decennium.Foundation.Command]::new('catalog.ward.depart',[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Hero,$s.Revision,'TacticalStep',$s.Encounter.CurrentTurnId,7,2)
$grant=$live.GetType().GetMethod('SeatCommandGrant',$flags).Invoke($live,@($s,$seat,$c))
$native=$sim.AssessCommandFactsV1($grant,$c,$s.Revision)
$result=$live.Submit($seat,$c)
$report=[ordered]@{native=$native;result=$result;actors=$s.Actors;intervals=$s.WorldIntervals;lives=$s.Lives;conditions=$s.Conditions}
$report|ConvertTo-Json -Depth 12|Set-Content 'engine/artifacts/admitted-command-surface/special-catalog/candidate04/opportunity-diagnosis.json'
[ordered]@{origin=$native.Constraint;result=$result;actors=$s.Actors}|ConvertTo-Json -Depth 4 -Compress
