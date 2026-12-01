$ErrorActionPreference='Stop'
$root='engine/artifacts/admitted-command-surface/exploration-catalog/candidate04/run-20261201T084653611Z-8b00a06c'
foreach($part in 'Core','Persistence','LabModel','HeadlessTests'){Add-Type -Path (Join-Path $root "Decennium.Foundation.$part.dll")}
$t=[Decennium.Foundation.Tests.FoundationCases];$flags=[Reflection.BindingFlags]'Static,NonPublic';$live=$t.GetMethod('NewWorkControlExpedition',$flags).Invoke($null,@())
$live.Restore([IO.Path]::GetFullPath("$root/saves/exploration-catalog-partial.ddsave"));$sim=$t.GetMethod('CastingSimulation',$flags).Invoke($null,@($live));$hero=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession]::Hero;$seat=[Decennium.Foundation.Laboratory.ExpeditionSeat]::Player
$c=[Decennium.Foundation.Command]::new('probe.resume',$hero,$sim.Capture().Revision,[Decennium.Foundation.CommandKind]::ResumeWorldStep)
$null=$live.Submit($seat,$c);$t.GetMethod('CatalogClock',$flags).Invoke($null,@($live,3,1))
$records=@()
foreach($phase in 'before-run','after-run'){
 $s=$sim.Capture();$read=$live.DescribeCommandsV1($seat,$hero,$s.Revision);$d=$read.Operations|Where-Object VariantKey -eq 'world.run-declared'
 foreach($e in $d.Examples){if($e.Assessment.Disposition-eq'ProjectionUnavailable'){
 $grant=$live.GetType().GetMethod('SeatCommandGrant',[Reflection.BindingFlags]'Static,NonPublic,Instance').Invoke($live,@($s,$seat,$e.Command));$native=$sim.AssessCommandFactsV1($grant,$e.Command,$s.Revision)
 $records+=@{phase=$phase;command=$e.Command;native=$native};@{phase=$phase;origin=$native.Constraint}|ConvertTo-Json -Depth 3 -Compress
 }}
 if($phase-eq'before-run'){$e=$d.Examples|Where-Object {$_.Command.X-eq-1-and$_.Command.Y-eq0};$live.Submit($seat,$e.Command)|ConvertTo-Json -Compress}
}
$records|ConvertTo-Json -Depth 12|Set-Content 'engine/artifacts/admitted-command-surface/exploration-catalog/candidate04/run-origin-diagnostics.json'
