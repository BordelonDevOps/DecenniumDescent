$ErrorActionPreference='Stop'
$root='engine/artifacts/admitted-command-surface/special-catalog/candidate01/run-20261201T072630760Z-64fbc14a'
foreach($part in 'Core','Persistence','LabModel','HeadlessTests'){Add-Type -Path (Join-Path $root "Decennium.Foundation.$part.dll")}
$t=[Decennium.Foundation.Tests.FoundationCases]
$flags=[Reflection.BindingFlags]'Static,NonPublic'
$paths=@(
 "$root/saves/catalog-claw-before.ddsave",
 'engine/artifacts/admitted-command-surface/special-catalog/candidate01/focused/cases/int05_special_catalog_genuine_sanctuary_forgo_retarget/catalog-sanctuary-before.ddsave'
)
$records=@()
foreach($path in $paths){
 $live=$t.GetMethod('NewFerryExpedition',$flags).Invoke($null,@())
 $live.Restore([IO.Path]::GetFullPath($path))
 $sim=$t.GetMethod('CastingSimulation',$flags).Invoke($null,@($live))
 $s=$sim.Capture()
 $seat=[Decennium.Foundation.Laboratory.ExpeditionSeat]::FerryOpponent
 $read=$live.DescribeCommandsV1($seat,[Decennium.Foundation.FerryWraithProfile]::Actor,$s.Revision)
 $seen=@{}
 foreach($d in $read.Operations){foreach($e in $d.Examples){if($e.Assessment.Disposition-eq'ProjectionUnavailable'){
  $grant=$live.GetType().GetMethod('SeatCommandGrant',[Reflection.BindingFlags]'Static,NonPublic,Instance').Invoke($live,@($s,$seat,$e.Command))
  $native=$sim.AssessCommandFactsV1($grant,$e.Command,$s.Revision)
  $key="$($d.VariantKey):$($native.Constraint.SourcePath):$($native.Constraint.SourceLine):$($native.Constraint.NativeCode)"
  if(!$seen.ContainsKey($key)){
   $seen[$key]=$true
   $records += [ordered]@{input=$path;revision=$s.Revision;variant=$d.VariantKey;command=$e.Command;native=$native}
   [ordered]@{variant=$d.VariantKey;origin=$native.Constraint;status=$native.Status} | ConvertTo-Json -Depth 5 -Compress
  }
 }}}
}
$records | ConvertTo-Json -Depth 12 | Set-Content 'engine/artifacts/admitted-command-surface/special-catalog/candidate01/origin-diagnostics.json'
