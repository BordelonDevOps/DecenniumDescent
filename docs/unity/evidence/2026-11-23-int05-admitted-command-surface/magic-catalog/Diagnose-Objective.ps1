$ErrorActionPreference='Stop'
$root='engine/artifacts/admitted-command-surface/magic-catalog/candidate03/run-20261201T132216294Z-e4491c41'
foreach($part in 'Core','Persistence','LabModel','HeadlessTests'){Add-Type -Path (Join-Path $root "Decennium.Foundation.$part.dll")}
$t=[Decennium.Foundation.Tests.FoundationCases];$flags=[Reflection.BindingFlags]'Static,NonPublic'
$live=$t.GetMethod('NewWorkControlExpedition',$flags).Invoke($null,@())
$m=$t.GetMethod('EarnClericObjective',$flags);$a=[object[]]@($m.GetParameters()|ForEach-Object{if($_.HasDefaultValue){$_.DefaultValue}else{$null}})
for($i=0;$i-lt$a.Length;$i++){switch($m.GetParameters()[$i].Name){'saveRestore'{$a[$i]=$false};'controls'{$a[$i]=$false};'selected'{$a[$i]=$live}}};$a[0]=$false
$live=$m.Invoke($null,$a)
$sim=$t.GetMethod('CastingSimulation',$flags).Invoke($null,@($live));$s=$sim.Capture();$seat=[Decennium.Foundation.Laboratory.ExpeditionSeat]::Player
$catalog=$live.DescribeCommandsV1($seat,'TEST_ONLY.companion',$s.Revision)
$rows=@()
foreach($d in $catalog.Operations){foreach($e in $d.Examples){if($e.Assessment.Disposition.ToString()-eq'ProjectionUnavailable'){
$c=$e.Command;$grant=$live.GetType().GetMethod('SeatCommandGrant',[Reflection.BindingFlags]'Instance,NonPublic').Invoke($live,@($s,$seat,$c))
$grant=$live.GetType().GetMethod('SubmissionGrantAfterHostPrefixV1',$flags).Invoke($null,@($s,$seat,$c,$grant))
$n=$sim.AssessCommandFactsV1($grant,$c,$s.Revision);$row=[ordered]@{revision=$s.Revision;variant=$d.VariantKey;origin=$n.Constraint};$rows+=,$row;$row|ConvertTo-Json -Compress
}}}
$live.Save('engine/artifacts/admitted-command-surface/magic-catalog/candidate03/post-objective.ddsave')
$rows|ConvertTo-Json -Depth 6|Set-Content 'engine/artifacts/admitted-command-surface/magic-catalog/candidate03/post-objective-diagnostics.json'
