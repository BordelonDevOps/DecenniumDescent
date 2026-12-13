param()
$ErrorActionPreference='Stop'
$repo=(Get-Location).Path
$build=Join-Path $PSScriptRoot 'focused/run-20261212T231935290Z-768382fe'
foreach($name in @('Core','Persistence','LabModel','HeadlessTests')){Add-Type -Path (Join-Path $build ('Decennium.Foundation.'+$name+'.dll'))}
$run=Join-Path $PSScriptRoot ('poison-diagnostic-'+[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ'))
[IO.Directory]::CreateDirectory($run)|Out-Null
$checkpoint=Join-Path $build 'additional-20261212T232113600Z/campfire_approach_real_watch_and_ordinary_poison/approach-watch-pending.ddsave'
$codec=[Decennium.Foundation.SnapshotCodec]::new()
$policy=[Decennium.Foundation.Laboratory.CampfireSourceScenario]::CreateApproachPolicy([uint32]1)
$actor='camp.party.thief'
$player=[Decennium.Foundation.Laboratory.CampfireSourceScenario]::PlayerAuthority()
$clockGrant=[Decennium.Foundation.Laboratory.CampfireSourceScenario]::ApproachClockAuthority()
$sim=[Decennium.Foundation.Simulation]::new($policy,$codec.Decode([IO.File]::ReadAllBytes($checkpoint)),[Decennium.Foundation.ExecutionProfile]::Laboratory)
$rows=[Collections.Generic.List[object]]::new()
$commands=[Collections.Generic.List[object]]::new()
function Options($simulation,$clock=$false){
 $grant=if($clock){$clockGrant}else{$player}
 @($policy.DiscoverCommands($simulation.Capture(),$grant,$actor))
}
function Commit($simulation,$command,$clock=$false){
 if($null-eq$command){throw 'Diagnostic expected a genuine command.'}
 $grant=if($clock){$clockGrant}else{$player};$before=$simulation.Capture();$query=$simulation.QueryCommand($grant,$command)
 $result=$simulation.Execute($grant,$command)
 $commands.Add(@{id=$command.Id;kind=$command.Kind.ToString();target=$command.Target;beforeRevision=$before.Revision;beforeClock=$before.RuleClock.ToString();query=$query.Code;admissible=$query.Admissible;outcome=$result.Outcome.ToString();code=$result.Code;afterRevision=$simulation.Capture().Revision;afterClock=$simulation.Capture().RuleClock.ToString()})
 if($result.Outcome-ne[Decennium.Foundation.Outcome]::Committed){throw ('Actual diagnostic command refused: '+$result.Code)}
}
function Inspect($simulation,$stage){
 $s=$simulation.Capture();$all=Options $simulation
 $relevant=@($all|Where-Object {$_.Kind.ToString()-in@('HandleMeleeWeapon','ApplyPreparedPoison')}|ForEach-Object {
  $q=$simulation.QueryCommand($player,$_);@{kind=$_.Kind.ToString();target=$_.Target;handling=[string]$_.Inventory.Handling;dose=$_.PoisonApply.DoseId;admissible=$q.Admissible;code=$q.Code}
 })
 $rows.Add(@{stage=$stage;revision=$s.Revision;clock=$s.RuleClock.ToString();randomState=$s.RandomState;doses=$s.SourcePoison.Doses.Count;coatings=$s.SourcePoison.Coatings.Count;heldItems=@(($s.Lives|Where-Object ActorId -eq $actor).HeldItems);weapons=@($s.MeleeWeaponReadiness|Where-Object ItemId -like 'camp.party.thief.*'|Select-Object ItemId,Kind,GripHands);pending=$s.SourceApproach.PendingActivity;options=$relevant})
}
try{
 $advance=Options $sim $true|Where-Object {$_.Kind-eq[Decennium.Foundation.CommandKind]::AdvanceClock-and$sim.QueryCommand($clockGrant,$_).Admissible}|Select-Object -First 1
 Commit $sim $advance $true
 $afterWatch=$codec.Encode($sim.Capture());[IO.File]::WriteAllBytes((Join-Path $run 'genuine-watch-completed.ddsave'),$afterWatch)
 Inspect $sim 'completed-watch-before-drop'
 $drop=Options $sim|Where-Object {$_.Kind-eq[Decennium.Foundation.CommandKind]::HandleMeleeWeapon-and$_.Inventory.Handling-eq[Decennium.Foundation.HandlingKind]::Drop-and$sim.QueryCommand($player,$_).Admissible}|Select-Object -First 1
 Commit $sim $drop
 $advance=Options $sim $true|Where-Object {$_.Kind-eq[Decennium.Foundation.CommandKind]::AdvanceClock-and$sim.QueryCommand($clockGrant,$_).Admissible}|Select-Object -First 1
 Commit $sim $advance $true
 $s=$sim.Capture();$index=[Array]::IndexOf([string[]]@($s.WorldSchedule.Order),$actor);$slot=$s.WorldSchedule.SlotAt($s.RuleClock)
 $ordinal=if($index-gt$slot){$index}else{$index+([long][Math]::Floor(($slot-$index)/$s.WorldSchedule.Order.Count)+1)*$s.WorldSchedule.Order.Count}
 $helper=[Decennium.Foundation.Tests.FoundationCases].GetMethod('EntryClockTo',[Reflection.BindingFlags]'Static,NonPublic')
 $helper.Invoke($null,@($policy,$sim,$actor,$s.WorldSchedule.Start($ordinal)))|Out-Null
 Inspect $sim 'original-test-after-drop-next-own-start'
 [IO.File]::WriteAllBytes((Join-Path $run 'genuine-original-no-held-weapon.ddsave'),$codec.Encode($sim.Capture()))
 $alternative=[Decennium.Foundation.Simulation]::new($policy,$codec.Decode($afterWatch),[Decennium.Foundation.ExecutionProfile]::Laboratory)
 $s=$alternative.Capture();$index=[Array]::IndexOf([string[]]@($s.WorldSchedule.Order),$actor);$slot=$s.WorldSchedule.SlotAt($s.RuleClock)
 $ordinal=if($index-gt$slot){$index}else{$index+([long][Math]::Floor(($slot-$index)/$s.WorldSchedule.Order.Count)+1)*$s.WorldSchedule.Order.Count}
 $helper.Invoke($null,@($policy,$alternative,$actor,$s.WorldSchedule.Start($ordinal)))|Out-Null
 Inspect $alternative 'genuine-no-drop-alternative-own-start'
 $coat=Options $alternative|Where-Object {$_.Kind-eq[Decennium.Foundation.CommandKind]::ApplyPreparedPoison-and$alternative.QueryCommand($player,$_).Admissible}|Select-Object -First 1
 Commit $alternative $coat
 $advance=Options $alternative $true|Where-Object {$_.Kind-eq[Decennium.Foundation.CommandKind]::AdvanceClock-and$alternative.QueryCommand($clockGrant,$_).Admissible}|Select-Object -First 1
 Commit $alternative $advance $true
 Inspect $alternative 'genuine-no-drop-alternative-completed-coating'
 [IO.File]::WriteAllBytes((Join-Path $run 'genuine-no-drop-completed-coating.ddsave'),$codec.Encode($alternative.Capture()))
 $status='DIAGNOSED_TEST_SETUP_ERROR'
}catch{$status='DIAGNOSTIC_FAILED';$errorText=$_.ToString()+"`n"+$_.ScriptStackTrace}
$report=[ordered]@{status=$status;error=$errorText;scope='Frozen DLL diagnostic with genuine retained pending Watch and real admitted commands; no source/native mutation';build=$build;checkpoint=@{path=$checkpoint;sha256=(Get-FileHash -LiteralPath $checkpoint -Algorithm SHA256).Hash.ToLowerInvariant()};scriptSha256=(Get-FileHash -LiteralPath $PSCommandPath -Algorithm SHA256).Hash.ToLowerInvariant();assemblies=@(Get-ChildItem -LiteralPath $build -Filter '*.dll'|ForEach-Object {@{name=$_.Name;sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()}});commands=@($commands);observations=@($rows)}
$report|ConvertTo-Json -Depth 14|Set-Content -LiteralPath (Join-Path $run 'results.json') -Encoding utf8
Write-Output ($status+' '+$run)
if($status-eq'DIAGNOSTIC_FAILED'){Write-Output $errorText;exit 1}
