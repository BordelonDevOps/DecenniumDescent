$ErrorActionPreference='Stop'
$assemblyRoot='engine/artifacts/admitted-command-surface/discovery-choices/candidate01/run-20261201T143139164Z-c649dbe4'
foreach($part in 'Core','Persistence','LabModel','HeadlessTests'){Add-Type -Path (Join-Path $assemblyRoot "Decennium.Foundation.$part.dll")}
$t=[Decennium.Foundation.Tests.FoundationCases];$flags=[Reflection.BindingFlags]'Static,NonPublic'
$live=$t.GetMethod('CastingFirstOwnTurn',$flags).Invoke($null,@($true,$false,$null))
$sim=$t.GetMethod('CastingSimulation',$flags).Invoke($null,@($live));$state=$sim.Capture()
$actor=[Decennium.Foundation.ClericRpProfile]::Actor;$seat=[Decennium.Foundation.Laboratory.ExpeditionSeat]::Player
$read=$live.DiscoverCommandsV1($seat,$actor,$state.Revision)
$steps=@($read.Candidates|Where-Object{$_.Command.Kind.ToString()-eq'TacticalStep'})
$record=[ordered]@{beforeRevision=$state.Revision;actors=@($state.Actors|Select-Object Id,X,Y);steps=@($steps|ForEach-Object{@{x=$_.Command.X;y=$_.Command.Y;admissible=$_.Assessment.Admissible;code=[string]$_.Assessment.Diagnostic.Code}})}
$departure=@($steps|Where-Object{$_.Command.X-eq0-and$_.Command.Y-eq4})
if($departure.Count-eq1){
 $result=$live.Submit($seat,$departure[0].Command);$after=$sim.Capture()
 $record.response=$result.Response.ToString();$record.afterRevision=$after.Revision
 $record.choices=@($live.DescribeDefenderChoicesV1([Decennium.Foundation.Laboratory.LaterDefenderController]::DefenderAuthority(),$after.Revision).Choices)
 $record.moves=@($after.TacticalMoves|Select-Object Id,ActorId,Reactors,ResponseIndex,Completed)
 $record.tactical=@($after.TacticalActors)
}
$record|ConvertTo-Json -Depth 8|Set-Content -LiteralPath engine/artifacts/admitted-command-surface/discovery-choices/candidate01-defender-opportunity-diagnostic.json -Encoding utf8
$record.actors|ConvertTo-Json -Compress
$record.steps|ConvertTo-Json -Compress
Write-Output ('response='+$record.response+';choices='+$record.choices.Count)
