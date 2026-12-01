$ErrorActionPreference='Stop'
$assemblyRoot='engine/artifacts/admitted-command-surface/defender-catalog/candidate02/run-20261201T135947720Z-5aabc0a1'
foreach($part in 'Core','Persistence','LabModel','HeadlessTests'){Add-Type -Path (Join-Path $assemblyRoot "Decennium.Foundation.$part.dll")}
$t=[Decennium.Foundation.Tests.FoundationCases];$flags=[Reflection.BindingFlags]'Static,NonPublic'
$s=$t.GetMethod('CastingFirstOwnTurn',$flags).Invoke($null,@($true,$false,$null))
$t.GetMethod('ClericEnd',$flags).Invoke($null,@($s,[Decennium.Foundation.ClericRpProfile]::Actor))
$t.GetMethod('ClericGuard',$flags).Invoke($null,@($s,[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Hero))
$t.GetMethod('ClericEnd',$flags).Invoke($null,@($s,[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Hero))
$sim=$t.GetMethod('CastingSimulation',$flags).Invoke($null,@($s));$grant=[Decennium.Foundation.Laboratory.LaterDefenderController]::DefenderAuthority()
$rows=@();$step=0
while($s.View([Decennium.Foundation.Laboratory.ExpeditionSeat]::Player).NextSeat.ToString()-eq'AutomaticDefender'-and$step-lt12){
 foreach($d in $s.DescribeDefenderCommandsV1($grant,$sim.Capture().Revision).Operations){foreach($e in $d.Examples){if($e.Assessment.Disposition.ToString()-eq'ProjectionUnavailable'){$o=$sim.AssessCommandFactsV1($grant,$e.Command,$sim.Capture().Revision).Constraint;$rows+=[pscustomobject]@{variant=$d.VariantKey;code=$o.NativeCode;path=$o.SourcePath;line=$o.SourceLine;step=$step}}}}
 $result=$s.AdvanceAutomaticDefender();if($result.Response.ToString()-ne'Committed'){throw 'Automatic step failed'};$step++
}
$rows|Sort-Object variant,code,line -Unique|ConvertTo-Json|Tee-Object -FilePath engine/artifacts/admitted-command-surface/defender-catalog/candidate02-auto-origins.json
