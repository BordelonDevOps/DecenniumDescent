$ErrorActionPreference='Stop'
$root='engine/artifacts/admitted-command-surface/player-catalog/candidate01/run-20261201T064619821Z-ad5e83ca'
foreach($part in 'Core','Persistence','LabModel','HeadlessTests'){Add-Type -Path (Join-Path $root "Decennium.Foundation.$part.dll")}
$t=[Decennium.Foundation.Tests.FoundationCases]
$flags=[Reflection.BindingFlags]'Static,NonPublic'
$route=$t.GetMethod('QualityWalkthrough',$flags).Invoke($null,@())
$seen=@{}
$live=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Start()
$sim=$t.GetMethod('CastingSimulation',$flags).Invoke($null,@($live))
foreach($expected in ($route | Select-Object -First 15)){
 $s=$sim.Capture()
 $seat=if($expected.Actor-eq[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::FirstOpponent){[Decennium.Foundation.Laboratory.ExpeditionSeat]::FirstOpponent}else{[Decennium.Foundation.Laboratory.ExpeditionSeat]::Player}
 $read=$live.DescribeCommandsV1($seat,$expected.Actor,$s.Revision)
 foreach($d in $read.Operations){foreach($e in $d.Examples){if($e.Assessment.Disposition-eq'ProjectionUnavailable'){
  $grant=$live.GetType().GetMethod('SeatCommandGrant',[Reflection.BindingFlags]'Static,NonPublic,Instance').Invoke($live,@($s,$seat,$e.Command))
  $native=$sim.AssessCommandFactsV1($grant,$e.Command,$s.Revision)
   $key="$($native.Constraint.SourcePath):$($native.Constraint.SourceLine):$($native.Constraint.NativeCode)"
  if(!$seen.ContainsKey($key)){$seen[$key]=$true;[ordered]@{step=$expected.Id;revision=$s.Revision;variant=$d.VariantKey;native=$native} | ConvertTo-Json -Depth 5 -Compress}
 }}}
 $result=if($expected.Kind-eq'AdvanceClock'-or$expected.Kind-eq'EndFixedEncounter'){$live.SubmitSessionCommand($expected)}else{$live.Submit($seat,$expected)}
 if($result.Response-ne'Committed'){throw "Route failed at $($expected.Id)"}
}
