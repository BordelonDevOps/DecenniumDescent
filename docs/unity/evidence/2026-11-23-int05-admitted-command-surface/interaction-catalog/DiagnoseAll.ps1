$ErrorActionPreference='Stop'
$root='engine/artifacts/admitted-command-surface/interaction-catalog/candidate04/run-20261201T111726506Z-705b534c'
foreach($part in 'Core','Persistence','LabModel','HeadlessTests'){Add-Type -Path (Join-Path $root "Decennium.Foundation.$part.dll")}
$t=[Decennium.Foundation.Tests.FoundationCases];$flags=[Reflection.BindingFlags]'Static,NonPublic'
$cases=@(@{name='genesis';session=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::StartWithFishingTrap()})
foreach($file in Get-ChildItem -Path 'engine/artifacts/admitted-command-surface/interaction-catalog/candidate03' -Recurse -Filter '*.ddsave'){
 if($file.Name -match '^interaction-([0-9]+-|cache-open|trap-complete|retrieval-pending)'){$live=if($file.Name -match 'trap\.|retrieval|trap-complete'){[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::StartWithFishingTrap()}else{[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Start()};$live.Restore($file.FullName);$cases+=,@{name=$file.Name;session=$live}}
}
$seat=[Decennium.Foundation.Laboratory.ExpeditionSeat]::Player;$records=@();$seen=@{}
foreach($item in $cases){$live=$item.session;$sim=$t.GetMethod('CastingSimulation',$flags).Invoke($null,@($live));$s=$sim.Capture()
foreach($actor in @([Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Hero,[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Companion)){
 $read=$live.DescribeCommandsV1($seat,$actor,$s.Revision)
 foreach($d in @($read.Operations|Where-Object {$_.VariantKey-match'^(cache|trap)\.'})){foreach($e in $d.Examples){if($e.Assessment.Disposition-eq'ProjectionUnavailable'){
  $grant=$live.GetType().GetMethod('SeatCommandGrant',[Reflection.BindingFlags]'Static,NonPublic,Instance').Invoke($live,@($s,$seat,$e.Command))
  $native=$sim.AssessCommandFactsV1($grant,$e.Command,$s.Revision)
  $key="$($d.VariantKey):$($native.Constraint.SourcePath):$($native.Constraint.SourceLine):$($native.Constraint.NativeCode)"
  if(!$seen.ContainsKey($key)){$seen[$key]=$true;$records += [ordered]@{producer=$item.name;revision=$s.Revision;variant=$d.VariantKey;command=$e.Command;native=$native}
   [ordered]@{kind=$d.Kind.ToString();origin=$native.Constraint}|ConvertTo-Json -Depth 5 -Compress
  }
 }}}
}}
$records|ConvertTo-Json -Depth 12|Set-Content 'engine/artifacts/admitted-command-surface/interaction-catalog/candidate04/origin-diagnostics.json'
