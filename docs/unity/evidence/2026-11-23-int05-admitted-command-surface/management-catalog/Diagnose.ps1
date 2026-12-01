$ErrorActionPreference='Stop'
$root='engine/artifacts/admitted-command-surface/management-catalog/candidate02/run-20261201T122627998Z-090da6f6'
foreach($part in 'Core','Persistence','LabModel','HeadlessTests'){Add-Type -Path (Join-Path $root "Decennium.Foundation.$part.dll")}
$t=[Decennium.Foundation.Tests.FoundationCases];$flags=[Reflection.BindingFlags]'Static,NonPublic'
$live=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Start()
$seat=[Decennium.Foundation.Laboratory.ExpeditionSeat]::Player;$records=@();$seen=@{}
$route=$t.GetMethod('QualityWalkthrough',$flags).Invoke($null,@())
$requests=@($t.GetMethod('QualityWalkthrough',$flags).Invoke($null,@())|Where-Object{$_.Kind.ToString()-in@('StartHavenAppraisal','StartHavenSale','PurchaseHavenMeal','StartExpeditionBill','CloseExpeditionEpisode','StartNextCharterPlan','AcceptNextCharter','StartCharterAttempt','ObserveCharterApproach')})
$cmdType=[Decennium.Foundation.Command];$ctor=$cmdType.GetConstructors()[0]
function Inspect {
 $sim=$t.GetMethod('CastingSimulation',$flags).Invoke($null,@($live));$s=$sim.Capture()
 foreach($original in $requests){
  if($original.Kind.ToString()-eq'ObserveCharterApproach'-and!$s.CharterAttempt){continue}
  $args=[object[]]@($ctor.GetParameters()|ForEach-Object{if($_.HasDefaultValue){$_.DefaultValue}else{$null}})
  $args[0]='management.diagnostic.'+$s.Revision+'.'+[int]$original.Kind;$args[1]=$original.Actor;$args[2]=[long]$s.Revision;$args[3]=$original.Kind;$args[4]=$original.Target
  if($original.Kind.ToString()-eq'ObserveCharterApproach'){$args[4]=$s.CharterAttempt.Id}
  $command=$ctor.Invoke($args)
  $public=$live.AssessCommandV1($seat,$command,$s.Revision)
  if($public.Disposition.ToString()-ne'ProjectionUnavailable'){continue}
  $grant=$live.GetType().GetMethod('SeatCommandGrant',[Reflection.BindingFlags]'Instance,NonPublic').Invoke($live,@($s,$seat,$command))
  $grant=$live.GetType().GetMethod('SubmissionGrantAfterHostPrefixV1',$flags).Invoke($null,@($s,$seat,$command,$grant))
  $native=$sim.AssessCommandFactsV1($grant,$command,$s.Revision)
  $key="$($command.Kind):$($native.Constraint.SourcePath):$($native.Constraint.SourceLine):$($native.Constraint.NativeCode)"
  if(!$seen.ContainsKey($key)){$seen[$key]=$true;$script:records += [ordered]@{revision=$s.Revision;kind=$command.Kind.ToString();origin=$native.Constraint};Write-Output $key}
 }
}
Inspect
$count=0
foreach($c in $route){if($count-ge90){break};$null=$t.GetMethod('CommitVialRoute',$flags).Invoke($null,@($live,$c));$count++;Inspect}
$records|ConvertTo-Json -Depth 8|Set-Content 'engine/artifacts/admitted-command-surface/management-catalog/candidate02/corrected-origin-diagnostics.json'
