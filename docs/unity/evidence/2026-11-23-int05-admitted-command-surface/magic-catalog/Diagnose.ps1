$ErrorActionPreference='Stop'
$root='engine/artifacts/admitted-command-surface/magic-catalog/candidate02/run-20261201T131431351Z-152e6518'
foreach($part in 'Core','Persistence','LabModel','HeadlessTests'){Add-Type -Path (Join-Path $root "Decennium.Foundation.$part.dll")}
$t=[Decennium.Foundation.Tests.FoundationCases];$flags=[Reflection.BindingFlags]'Static,NonPublic'
$seat=[Decennium.Foundation.Laboratory.ExpeditionSeat]::Player
$live=$t.GetMethod('NewWorkControlExpedition',$flags).Invoke($null,@())
$kinds=@('AwardCharacterMilestone','AdvanceCharacterLevel','AcquireEarnedSpell','CastKnownSpell','GroundCastingStrain','EndSpellConcentration','FocusDetectedAura','UseHealingRite','UseDivineInvocation','UseConsecrate')
$seen=@{};$rows=[Collections.Generic.List[object]]::new()
function Inspect($label){
 $sim=$t.GetMethod('CastingSimulation',$flags).Invoke($null,@($live));$s=$sim.Capture()
 $catalog=$live.DescribeCommandsV1($seat,'TEST_ONLY.companion',$s.Revision)
 foreach($d in $catalog.Operations|Where-Object{$_.Kind.ToString()-in$kinds}){foreach($e in $d.Examples){
  if($e.Assessment.Disposition.ToString()-ne'ProjectionUnavailable'){continue}
  $c=$e.Command
  $grant=$live.GetType().GetMethod('SeatCommandGrant',[Reflection.BindingFlags]'Instance,NonPublic').Invoke($live,@($s,$seat,$c))
  $grant=$live.GetType().GetMethod('SubmissionGrantAfterHostPrefixV1',$flags).Invoke($null,@($s,$seat,$c,$grant))
  $native=$sim.AssessCommandFactsV1($grant,$c,$s.Revision)
  $key="$($c.Kind):$($native.Constraint.SourcePath):$($native.Constraint.SourceLine):$($native.Constraint.NativeCode)"
  if(!$seen.ContainsKey($key)){$seen[$key]=$true;$rows.Add([ordered]@{save=$label;revision=$s.Revision;variant=$d.VariantKey;target=$c.Target;origin=$native.Constraint});Write-Output $key}
 }}
}
Inspect 'fresh'
$paths=@(Get-ChildItem -LiteralPath 'engine/artifacts/admitted-command-surface/advancement-facts/candidate01/run-20261201T041516548Z-612cbf1a/saves/primary' -Filter '*.ddsave' | Where-Object {$_.Name-notlike'forged*'})
$paths+=@(Get-ChildItem -LiteralPath 'engine/artifacts/admitted-command-surface/magic-utility-facts/candidate03/run-20261201T044327702Z-0e52eab3/saves/replay' -Filter '*.ddsave' | Where-Object {$_.Name-notlike'forged*'})
foreach($p in $paths){$live.Restore($p.FullName);Inspect $p.FullName}
$rows.ToArray()|ConvertTo-Json -Depth 8|Set-Content 'engine/artifacts/admitted-command-surface/magic-catalog/candidate02/origin-diagnostics.json'
