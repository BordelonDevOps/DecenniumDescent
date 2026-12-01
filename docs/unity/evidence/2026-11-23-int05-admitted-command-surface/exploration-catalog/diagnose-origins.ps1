$ErrorActionPreference='Stop'
$root='engine/artifacts/admitted-command-surface/exploration-catalog/candidate02/run-20261201T083743975Z-edc01c93'
foreach($part in 'Core','Persistence','LabModel','HeadlessTests'){Add-Type -Path (Join-Path $root "Decennium.Foundation.$part.dll")}
$t=[Decennium.Foundation.Tests.FoundationCases];$flags=[Reflection.BindingFlags]'Static,NonPublic'
$live=$t.GetMethod('NewWorkControlExpedition',$flags).Invoke($null,@())
$sim=$t.GetMethod('CastingSimulation',$flags).Invoke($null,@($live));$s=$sim.Capture();$seat=[Decennium.Foundation.Laboratory.ExpeditionSeat]::Player
$records=@();$seen=@{}
foreach($actor in @([Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Hero,[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Companion)){
 $read=$live.DescribeCommandsV1($seat,$actor,$s.Revision)
 foreach($d in $read.Operations){foreach($e in $d.Examples){if($e.Assessment.Disposition-eq'ProjectionUnavailable'){
  $grant=$live.GetType().GetMethod('SeatCommandGrant',[Reflection.BindingFlags]'Static,NonPublic,Instance').Invoke($live,@($s,$seat,$e.Command))
  $native=$sim.AssessCommandFactsV1($grant,$e.Command,$s.Revision)
  $key="$($d.VariantKey):$($native.Constraint.SourcePath):$($native.Constraint.SourceLine):$($native.Constraint.NativeCode)"
  if(!$seen.ContainsKey($key)){$seen[$key]=$true;$records += [ordered]@{revision=$s.Revision;variant=$d.VariantKey;command=$e.Command;native=$native}
   [ordered]@{variant=$d.VariantKey;origin=$native.Constraint;status=$native.Status}|ConvertTo-Json -Depth 5 -Compress
  }
 }}}
}
$records|ConvertTo-Json -Depth 12|Set-Content 'engine/artifacts/admitted-command-surface/exploration-catalog/candidate02/origin-diagnostics.json'
