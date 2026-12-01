$ErrorActionPreference='Stop'
$root='engine/artifacts/admitted-command-surface/work-catalog/candidate01/run-20261201T114841305Z-e74947ec'
foreach($part in 'Core','Persistence','LabModel','HeadlessTests'){Add-Type -Path (Join-Path $root "Decennium.Foundation.$part.dll")}
$t=[Decennium.Foundation.Tests.FoundationCases];$flags=[Reflection.BindingFlags]'Static,NonPublic'
$live=$t.GetMethod('NewWorkControlExpedition',$flags).Invoke($null,@())
$seat=[Decennium.Foundation.Laboratory.ExpeditionSeat]::Player;$records=@();$seen=@{}
$route=$t.GetMethod('QualityWalkthrough',$flags).Invoke($null,@())
function Inspect {
 $sim=$t.GetMethod('CastingSimulation',$flags).Invoke($null,@($live));$s=$sim.Capture()
 foreach($actor in @([Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Hero,[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Companion)){
  $read=$live.DescribeCommandsV1($seat,$actor,$s.Revision)
  foreach($d in @($read.Operations|Where-Object {$_.VariantKey-match'^(fill|mining|research|manufacture)\.'})){foreach($e in $d.Examples){if($e.Assessment.Disposition-eq'ProjectionUnavailable'){
   $grant=$live.GetType().GetMethod('SeatCommandGrant',[Reflection.BindingFlags]'Static,NonPublic,Instance').Invoke($live,@($s,$seat,$e.Command))
   $native=$sim.AssessCommandFactsV1($grant,$e.Command,$s.Revision)
   $key="$($d.VariantKey):$($native.Constraint.SourcePath):$($native.Constraint.SourceLine):$($native.Constraint.NativeCode)"
   if(!$seen.ContainsKey($key)){$seen[$key]=$true;$script:records += [ordered]@{revision=$s.Revision;variant=$d.VariantKey;command=$e.Command;native=$native}
    [ordered]@{kind=$d.Kind.ToString();origin=$native.Constraint}|ConvertTo-Json -Depth 5 -Compress
   }
  }}}
 }
}
Inspect
foreach($c in $route){$null=$t.GetMethod('CommitVialRoute',$flags).Invoke($null,@($live,$c));Inspect}
$records|ConvertTo-Json -Depth 12|Set-Content 'engine/artifacts/admitted-command-surface/work-catalog/candidate01/origin-diagnostics.json'
