$ErrorActionPreference='Stop'
$root='engine/artifacts/admitted-command-surface/exploration-catalog/candidate03/run-20261201T084253009Z-b267d44d'
foreach($part in 'Core','Persistence','LabModel','HeadlessTests'){Add-Type -Path (Join-Path $root "Decennium.Foundation.$part.dll")}
$t=[Decennium.Foundation.Tests.FoundationCases];$flags=[Reflection.BindingFlags]'Static,NonPublic'
$live=$t.GetMethod('NewWorkControlExpedition',$flags).Invoke($null,@());$sim=$t.GetMethod('CastingSimulation',$flags).Invoke($null,@($live))
$hero=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Hero;$ally=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Companion;$seat=[Decennium.Foundation.Laboratory.ExpeditionSeat]::Player
$advance=[Decennium.Foundation.CommandKind]::AdvanceClock
function Clock([int]$n,[int]$d){$c=[Decennium.Foundation.Command]::new('probe.clock.'+$sim.Capture().Revision,$hero,$sim.Capture().Revision,$advance,'',$n,$d);$r=$live.SubmitSessionCommand($c);if($r.Response-ne'Committed'){throw ('Clock '+($r|ConvertTo-Json -Compress))}}
Clock 23 4
$c=[Decennium.Foundation.Command]::new('probe.run',$ally,$sim.Capture().Revision,[Decennium.Foundation.CommandKind]::BeginWorldStep,'run',1,0)
$live.Submit($seat,$c)|ConvertTo-Json -Depth 3
Clock 1 4
$s=$sim.Capture();[ordered]@{clock=$s.RuleClock;edge=$s.WorldTraversals;activity=$s.WorldActivityIntervals|Where-Object ActorId -eq $ally}|ConvertTo-Json -Depth 5
$catalog=$live.DescribeCommandsV1($seat,$ally,$s.Revision);$desc=$catalog.Operations|Where-Object VariantKey -eq 'world.resume-waiting-running-activity'
[ordered]@{variant=$desc.VariantKey;count=$desc.Examples.Count;costs=$desc.KnownCosts;assessment=$desc.Examples[0].Assessment.Disposition;diagnostic=$desc.Examples[0].Assessment.Diagnostic}|ConvertTo-Json -Depth 5
if($desc.Examples.Count-ne1-or!$desc.Examples[0].Assessment.Admissible){throw 'Genuine waiting resume not admitted.'}
$live.Submit($seat,$desc.Examples[0].Command)|ConvertTo-Json -Depth 3
