$ErrorActionPreference='Stop'
$root='engine/artifacts/admitted-command-surface/quantity-catalog/candidate03/run-20261201T100310693Z-cf85269a'
foreach($part in 'Core','Persistence','LabModel','HeadlessTests'){Add-Type -Path (Join-Path $root "Decennium.Foundation.$part.dll")}
$t=[Decennium.Foundation.Tests.FoundationCases];$flags=[Reflection.BindingFlags]'Static,NonPublic'
$cases=@(@{name='default';session=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Start()});foreach($factory in @('NewCastingExpedition','NewWorkControlExpedition','CastingFirstOwnTurn')){
 $m=$t.GetMethod($factory,$flags);if($m.GetParameters().Count-eq0){$cases+=,@{name=$factory;session=$m.Invoke($null,@())}}
}
$live=$t.GetMethod('NewCastingExpedition',$flags).Invoke($null,@());$live.Restore((Resolve-Path 'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/inventory-assessment/purified-water-consumed.ddsave').Path)
$cases+=,@{name='consumed-flask';session=$live}
$combat=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Start()
foreach($c in @($t.GetMethod('QualityWalkthrough',$flags).Invoke($null,@()) | Select-Object -First 5)){
 if($c.Kind-eq'AdvanceClock'){$res=$combat.SubmitSessionCommand($c)}else{$res=$combat.Submit([Decennium.Foundation.Laboratory.ExpeditionSeat]::Player,$c)}
 if($res.Response-ne'Committed'){throw 'Actual combat producer failed'}
}
$cases+=,@{name='actual-entry';session=$combat}
$seat=[Decennium.Foundation.Laboratory.ExpeditionSeat]::Player;$records=@();$seen=@{}
foreach($item in $cases){$live=$item.session;$sim=$t.GetMethod('CastingSimulation',$flags).Invoke($null,@($live));$s=$sim.Capture()
foreach($actor in @([Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Hero,[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Companion)){
 $read=$live.DescribeCommandsV1($seat,$actor,$s.Revision)
 foreach($d in $read.Operations){foreach($e in $d.Examples){if($e.Assessment.Disposition-eq'ProjectionUnavailable'){
  $grant=$live.GetType().GetMethod('SeatCommandGrant',[Reflection.BindingFlags]'Static,NonPublic,Instance').Invoke($live,@($s,$seat,$e.Command))
  $native=$sim.AssessCommandFactsV1($grant,$e.Command,$s.Revision)
  $key="$($d.Kind):$($native.Constraint.SourcePath):$($native.Constraint.SourceLine):$($native.Constraint.NativeCode)"
  if(!$seen.ContainsKey($key)){$seen[$key]=$true;$records += [ordered]@{producer=$item.name;revision=$s.Revision;variant=$d.VariantKey;command=$e.Command;native=$native}
   [ordered]@{kind=$d.Kind.ToString();origin=$native.Constraint}|ConvertTo-Json -Depth 5 -Compress
  }
 }}}
}}
$records|ConvertTo-Json -Depth 12|Set-Content 'engine/artifacts/admitted-command-surface/quantity-catalog/candidate03/origin-diagnostics.json'
