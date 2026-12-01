$ErrorActionPreference='Stop'
$root='engine/artifacts/admitted-command-surface/care-catalog/candidate01/run-20261201T103741832Z-296026e4'
foreach($part in 'Core','Persistence','LabModel','HeadlessTests'){Add-Type -Path (Join-Path $root "Decennium.Foundation.$part.dll")}
$t=[Decennium.Foundation.Tests.FoundationCases];$flags=[Reflection.BindingFlags]'Static,NonPublic'
$cases=@()
$base='docs/unity/evidence/2026-11-23-int05-admitted-command-surface'
foreach($entry in @(
 @('short','StartWithShortRest','rest-facts/rest-facts-arrival-False.ddsave'),
 @('mutation','StartWithFleshWarden','rest-facts/rest-facts-arrival-True.ddsave'),
 @('dose','Start','dose-preservation-facts/saves/loose-dose-before-use.ddsave'),
 @('companion-dose','StartWithCompanionDose','dose-preservation-facts/saves/companion-dose-ready.ddsave'),
 @('wound','StartWithWoundTreatment','care-facts/wound-treatment-active.ddsave'))){
 $live=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession].GetMethod($entry[1]).Invoke($null,@())
 $live.Restore((Resolve-Path (Join-Path $base $entry[2])).Path)
 $cases+=,@{name=$entry[0];session=$live}
}
$seat=[Decennium.Foundation.Laboratory.ExpeditionSeat]::Player;$records=@();$seen=@{}
foreach($item in $cases){$live=$item.session;$sim=$t.GetMethod('CastingSimulation',$flags).Invoke($null,@($live));$s=$sim.Capture()
foreach($actor in @([Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Hero,[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Companion)){
 $read=$live.DescribeCommandsV1($seat,$actor,$s.Revision)
 foreach($d in @($read.Operations|Where-Object {$_.VariantKey-match'^(care|rest|dose|blood)\.'})){foreach($e in $d.Examples){if($e.Assessment.Disposition-eq'ProjectionUnavailable'){
  $grant=$live.GetType().GetMethod('SeatCommandGrant',[Reflection.BindingFlags]'Static,NonPublic,Instance').Invoke($live,@($s,$seat,$e.Command))
  $native=$sim.AssessCommandFactsV1($grant,$e.Command,$s.Revision)
  $key="$($d.Kind):$($native.Constraint.SourcePath):$($native.Constraint.SourceLine):$($native.Constraint.NativeCode)"
  if(!$seen.ContainsKey($key)){$seen[$key]=$true;$records += [ordered]@{producer=$item.name;revision=$s.Revision;variant=$d.VariantKey;command=$e.Command;native=$native}
   [ordered]@{kind=$d.Kind.ToString();origin=$native.Constraint}|ConvertTo-Json -Depth 5 -Compress
  }
 }}}
}}
$records|ConvertTo-Json -Depth 12|Set-Content 'engine/artifacts/admitted-command-surface/care-catalog/candidate01/saved-origin-diagnostics.json'
