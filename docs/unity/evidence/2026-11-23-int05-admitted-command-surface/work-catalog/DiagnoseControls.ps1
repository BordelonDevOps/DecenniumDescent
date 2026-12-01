$ErrorActionPreference='Stop'
$root='engine/artifacts/admitted-command-surface/work-catalog/candidate02/run-20261201T115759288Z-0dada0ae'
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

$actor=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Companion
$hero=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Hero
function Clock([int]$n,[int]$d=1){$null=$t.GetMethod('ClericCommit',$flags).Invoke($null,@($live,$hero,[Decennium.Foundation.CommandKind]::AdvanceClock,'',$n,$d,$null));Inspect}
function Execute([string]$variant){
 $s=$t.GetMethod('CastingSimulation',$flags).Invoke($null,@($live)).Capture()
 $desc=$live.DescribeCommandsV1($seat,$actor,$s.Revision).Operations|Where-Object VariantKey -eq $variant
 $e=$desc.Examples|Where-Object {$_.Assessment.Admissible}|Select-Object -First 1
 if(!$e){throw "No admissible generated request for $variant"}
 $r=$live.Submit($seat,$e.Command);if($r.Response-ne'Committed'){throw "Failed $variant"};Inspect
}
Inspect
Execute 'fill.start';Clock 1 2;Execute 'fill.pause';Clock 6;Execute 'fill.resume';Clock 119 2
Execute 'fill.start';Execute 'fill.cancel'
foreach($research in @($true,$false)){
 $live=$t.GetMethod('NewWorkControlExpedition',$flags).Invoke($null,@())
 $count=if($research){94}else{104}
 $index=0;foreach($c in $route){if($index++-ge$count){break};$null=$t.GetMethod('CommitVialRoute',$flags).Invoke($null,@($live,$c))}
 Inspect;Clock 1 2
 $family=if($research){'research'}else{'manufacture'}
 Execute "$family.pause.working";Execute "$family.resume.paused";Execute "$family.cancel.working"
}
$records|ConvertTo-Json -Depth 12|Set-Content 'engine/artifacts/admitted-command-surface/work-catalog/candidate02/control-origin-diagnostics-retry.json'
