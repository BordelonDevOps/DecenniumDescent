param([string]$BuildDirectory=(Join-Path $PSScriptRoot 'focused/run-20261212T231935290Z-768382fe'),
 [string]$InputSave=(Join-Path $PSScriptRoot 'focused/run-20261212T231935290Z-768382fe/saves/approach-opening-full-round.ddsave'))
$ErrorActionPreference='Stop'
$build=(Resolve-Path -LiteralPath $BuildDirectory).Path
$destination=Join-Path $PSScriptRoot ('hearth-continuation-'+[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ'))
New-Item -ItemType Directory -Path $destination|Out-Null
$inputPath=(Resolve-Path -LiteralPath $InputSave).Path
$rows=[Collections.Generic.List[object]]::new();$checks=[Collections.Generic.List[object]]::new();$files=[Collections.Generic.List[object]]::new()
function Hash-File($path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
$report=@{status='RUNNING';classification='GENUINE_HEADLESS_SOURCE133_CONTINUATION';build=$build;script=@{path=$PSCommandPath;sha256=Hash-File $PSCommandPath};input=@{path=$inputPath;sha256=Hash-File $inputPath};strategy='Use only discovered admitted native commands: Guarded stance, empty Mercy election, EndRegularTurn until enemy01, one ordinary step8,7->8,8, explicitly decline any offered opportunity/Press/Overwatch response, then lawful Ends until its next own Start. No attacks or state mutation.';limits='Headless genuine continuation only, not Windows input or a full fight. Existing source131/132 qualification is not rerun.'}
function Check([bool]$passed,[string]$message){$checks.Add(@{passed=$passed;message=$message});if(-not$passed){throw $message}}
try {
 foreach($name in @('Core','Persistence','LabModel','HeadlessTests')){Add-Type -Path (Join-Path $build ('Decennium.Foundation.'+$name+'.dll'))}
 $report.binaryHashes=@(foreach($name in @('Core','Persistence','LabModel','HeadlessTests')){$path=Join-Path $build ('Decennium.Foundation.'+$name+'.dll');@{path=$path;sha256=Hash-File $path}})
 $codec=[Decennium.Foundation.SnapshotCodec]::new();$policy=[Decennium.Foundation.Laboratory.CampfireSourceScenario]::CreateApproachPolicy([uint32]1)
 $inputBytes=[IO.File]::ReadAllBytes($inputPath)
 $sim=[Decennium.Foundation.Simulation]::new($policy,$codec.Decode($inputBytes),[Decennium.Foundation.ExecutionProfile]::Laboratory)
 function Bytes($s){return ,$codec.Encode($s.Capture())}
 function Equal-Bytes([byte[]]$a,[byte[]]$b){return [Convert]::ToBase64String($a)-eq[Convert]::ToBase64String($b)}
 function Grant($command){if([Decennium.Foundation.CampfireApproachProfile]::Enemies.Contains($command.Actor)){return [Decennium.Foundation.Laboratory.CampfireSourceScenario]::EnemyAuthority()};return [Decennium.Foundation.Laboratory.CampfireSourceScenario]::PlayerAuthority()}
 function Options($s,[string]$actor){
  $grant=if([Decennium.Foundation.CampfireApproachProfile]::Enemies.Contains($actor)){[Decennium.Foundation.Laboratory.CampfireSourceScenario]::EnemyAuthority()}else{[Decennium.Foundation.Laboratory.CampfireSourceScenario]::PlayerAuthority()}
  return @($policy.DiscoverCommands($s.Capture(),$grant,$actor)|Where-Object {$s.QueryCommand($grant,$_).Admissible})
 }
 function Commit($command){
  Check ($null-ne$command) 'A required discovered native command exists.'
  $before=$sim.Capture();$bytes=Bytes $sim;$grant=Grant $command;$query=$sim.QueryCommand($grant,$command)
  Check ($query.Supported-and$query.Admissible-and(Equal-Bytes $bytes (Bytes $sim))) ('Pure native query admits '+$command.Kind+': '+$query.Code)
  $result=$sim.Execute($grant,$command)
  $after=$sim.Capture();$rows.Add(@{id=$command.Id;kind=$command.Kind.ToString();actor=$command.Actor;target=$command.Target;x=$command.X;y=$command.Y;beforeRevision=$before.Revision;afterRevision=$after.Revision;clock=$after.RuleClock.ToString();outcome=$result.Outcome.ToString();code=$result.Code;randomBefore=$before.RandomState;randomAfter=$after.RandomState;fireBefore=$before.SourceHazard.Occurrences.Count;fireAfter=$after.SourceHazard.Occurrences.Count})
  Check ($result.Outcome-eq[Decennium.Foundation.Outcome]::Committed) ('Native command commits '+$command.Kind+': '+$result.Code)
  $terminal=Bytes $sim;$retry=$sim.Execute($grant,$command)
  Check ($retry.Outcome-eq[Decennium.Foundation.Outcome]::Duplicate-and(Equal-Bytes $terminal (Bytes $sim))) ('Matching retry does not repeat '+$command.Kind)
 }
 function Ready {
  foreach($actor in [Decennium.Foundation.CampfireApproachProfile]::Party){
   $mercy=Options $sim $actor|Where-Object {$_.Kind-eq[Decennium.Foundation.CommandKind]::SelectMercyBeneficiaries-and$_.MercySelection.BeneficiaryIds.Count-eq0}|Select-Object -First 1
   if($null-ne$mercy){Commit $mercy}
  }
  $actor=$sim.Capture().Encounter.CurrentActor
  $stance=Options $sim $actor|Where-Object {$_.Kind-eq[Decennium.Foundation.CommandKind]::SelectCombatStance-and$_.Combat.Stance-eq[int][Decennium.Foundation.CombatStance]::Guarded}|Select-Object -First 1
  if($null-ne$stance){Commit $stance}
 }
 function End-Turn {Ready;$actor=$sim.Capture().Encounter.CurrentActor;$end=Options $sim $actor|Where-Object Kind -eq ([Decennium.Foundation.CommandKind]::EndRegularTurn)|Select-Object -First 1;Commit $end}
 function Save-Checkpoint([string]$name){$path=Join-Path $destination ($name+'.ddsave');[IO.File]::WriteAllBytes($path,(Bytes $sim));$files.Add(@{path=$path;sha256=Hash-File $path;bytes=(Get-Item -LiteralPath $path).Length});return $path}
 $initial=$sim.Capture();$target='camp.deep-dwarf.01'
 Check ($initial.WireSchemaVersion-eq133-and$initial.SourceApproach.Phase-eq[Decennium.Foundation.CampfireApproachPhase]::Combat) 'Input is accepted native source133 combat continuation.'
 Check ($initial.SourceHazard.Occurrences.Count-eq0) 'No fire occurrence was invented before this continuation.'
 Check ([Decennium.Foundation.CampfireHazardProfile]::IsCell($initial,8,8)-and-not[Decennium.Foundation.CampfireHazardProfile]::IsCell($initial,3,3)) 'This selected profile binds fire to8,8, not the predecessor cell.'
 $report.initial=@{revision=$initial.Revision;clock=$initial.RuleClock.ToString();turn=$initial.Encounter.TurnOrdinal;actor=$initial.Encounter.CurrentActor;random=$initial.RandomState;targetHp=($initial.Lives|Where-Object ActorId -eq $target).Hp}
 for($guard=0;$sim.Capture().Encounter.CurrentActor-ne$target;$guard++){Check ($guard-lt10) 'Reach enemy01 through at most one actual roster cycle.';End-Turn}
 Ready;$before=$sim.Capture();$body=$before.Actors|Where-Object Id -eq $target
 Check ($body.X-eq8-and$body.Y-eq7) 'Actual enemy01 remains at its authored adjacent hearth cell8,7.'
 $beforePath=Save-Checkpoint 'before-entry'
 $step=Options $sim $target|Where-Object {$_.Kind-eq[Decennium.Foundation.CommandKind]::TacticalStep-and$_.X-eq8-and$_.Y-eq8}|Select-Object -First 1
 Commit $step
 for($guard=0;($sim.Capture().Actors|Where-Object Id -eq $target).Y-ne8;$guard++){
  Check ($guard-lt10) 'Pending arrival resolves without an unbounded response loop.'
  $choice=@(foreach($actor in [Decennium.Foundation.CampfireApproachProfile]::Actors){Options $sim $actor})|Where-Object {$_.Kind.ToString()-in@('RespondOpportunityAttack','RespondPress','RespondOverwatch')-and$null-ne$_.Combat-and-not$_.Combat.Choice}|Select-Object -First 1
  Commit $choice
 }
 $arrival=$sim.Capture();$fire=$arrival.SourceHazard.Occurrences|Select-Object -Last 1;$draw=[Decennium.Foundation.DiceStream]::Draw($before.RandomState,4)
 Check ($arrival.SourceHazard.Occurrences.Count-eq1-and$fire.ActorId-eq$target-and$fire.Trigger-eq[Decennium.Foundation.SourceCampfireHazardTrigger]::Movement) 'Actual arrival creates exactly one movement fire occurrence for its mover.'
 Check ($fire.RandomBefore-eq$before.RandomState-and$fire.Damage.Dice.Count-eq1-and$fire.Damage.Dice[0]-eq$draw.Value+1-and$fire.Damage.DiceWords-eq$draw.WordsConsumed-and$fire.Damage.FinalRandom-eq$draw.NextState-and$arrival.RandomState-eq$draw.NextState) 'Actual arrival consumes exactly the retained d4 RNG, with no repeated draw.'
 Check ($fire.Defense.DamageType-eq'fire'-and$fire.Defense.Raw-eq$draw.Value+1-and$fire.Defense.Effective-eq$fire.Defense.Raw-and-not$fire.Defense.SuccessfulSaveHalf) 'Actual typed fire defenses settle the no-save packet.'
 Check ($fire.Before.Hp-$fire.After.Hp-eq$fire.Defense.Effective-and$fire.After.Hp-eq($arrival.Lives|Where-Object ActorId -eq $target).Hp-and$fire.Damage.EffectsWords-eq0) 'Actual positive-HP native life loss equals the resolved fire packet without a Wound draw.'
 Check (@($arrival.TacticalMoves|Where-Object {$_.Id-eq$fire.CauseId-and$_.ActorId-eq$target-and$_.Status-eq[Decennium.Foundation.TacticalMoveStatus]::Completed-and$_.ToX-eq8-and$_.ToY-eq8-and$_.ResolvedRevision-eq$fire.Revision}).Count-eq1) 'Fire cause is the exact completed paid movement to8,8.'
 $afterPath=Save-Checkpoint 'after-entry'
 $arrivalTurn=$arrival.Encounter.TurnOrdinal
 do {End-Turn}while($sim.Capture().Encounter.CurrentActor-ne$target-and$sim.Capture().Encounter.TurnOrdinal-lt$arrivalTurn+11)
 $final=$sim.Capture();$startFire=$final.SourceHazard.Occurrences|Select-Object -Last 1;$startDraw=[Decennium.Foundation.DiceStream]::Draw($arrival.RandomState,4)
 Check ($final.Encounter.CurrentActor-eq$target-and$final.Encounter.TurnOrdinal-eq$arrivalTurn+10-and$final.SourceHazard.Occurrences.Count-eq2) 'One actual roster cycle produces exactly one additional own-Start fire occurrence.'
 Check ($startFire.Trigger-eq[Decennium.Foundation.SourceCampfireHazardTrigger]::RegularStart-and$startFire.CauseId-eq$final.Encounter.CurrentTurnId-and$startFire.RandomBefore-eq$arrival.RandomState-and$startFire.Damage.Dice[0]-eq$startDraw.Value+1-and$final.RandomState-eq$startDraw.NextState) 'Own-Start fire binds its actual turn and next native d4 without extra RNG.'
 Check ($startFire.Before.Hp-eq$fire.After.Hp-and$startFire.After.Hp-eq$fire.After.Hp-($startDraw.Value+1)) 'The second fire packet continues the genuinely retained HP balance.'
 $finalPath=Save-Checkpoint 'after-own-start'
 # Restore actual checkpoints and execute retained receipts, never reconstruct state by mutation.
 foreach($checkpointPath in @($inputPath,$beforePath,$afterPath)){
  $copy=[Decennium.Foundation.Simulation]::new([Decennium.Foundation.Laboratory.CampfireSourceScenario]::CreateApproachPolicy([uint32]1),$codec.Decode([IO.File]::ReadAllBytes($checkpointPath)),[Decennium.Foundation.ExecutionProfile]::Laboratory)
  $revision=$copy.Capture().Revision;$count=0
  foreach($receipt in $final.Receipts|Where-Object Revision -gt $revision|Sort-Object Revision){
   $command=[Decennium.Foundation.CommandHistory]::Read($receipt);$result=$copy.Execute((Grant $command),$command)
   Check ($result.Outcome-eq[Decennium.Foundation.Outcome]::Committed) ('Restored receipt continuation commits '+$command.Id)
   $count++
  }
  Check (Equal-Bytes (Bytes $sim) (Bytes $copy)) ('Restored '+(Split-Path $checkpointPath -Leaf)+' continues to byte-identical final state.')
  $path=Join-Path $destination ('continued-from-'+(Split-Path $checkpointPath -Leaf));[IO.File]::WriteAllBytes($path,(Bytes $copy));$files.Add(@{path=$path;sha256=Hash-File $path;bytes=(Get-Item -LiteralPath $path).Length;continuationReceipts=$count})
 }
 $roundtrip=[Decennium.Foundation.Simulation]::new([Decennium.Foundation.Laboratory.CampfireSourceScenario]::CreateApproachPolicy([uint32]1),$codec.Decode([IO.File]::ReadAllBytes($finalPath)),[Decennium.Foundation.ExecutionProfile]::Laboratory)
 Check (Equal-Bytes (Bytes $sim) (Bytes $roundtrip)) 'Final owning Simulation restoration passes full canonical history replay and preserves bytes.'
 Check ((Hash-File $inputPath)-eq$report.input.sha256) 'Original retained input save remains byte-identical.'
 $report.status='PASS';$report.final=@{revision=$final.Revision;clock=$final.RuleClock.ToString();turn=$final.Encounter.TurnOrdinal;random=$final.RandomState;targetHp=($final.Lives|Where-Object ActorId -eq $target).Hp;fireOccurrences=$final.SourceHazard.Occurrences.Count;byteLength=(Bytes $sim).Length}
 $report.occurrences=@($final.SourceHazard.Occurrences|ForEach-Object {@{id=$_.Id;revision=$_.Revision;at=$_.At.ToString();actor=$_.ActorId;trigger=$_.Trigger.ToString();cause=$_.CauseId;turn=$_.TurnOrdinal;randomBefore=$_.RandomBefore;randomAfter=$_.Damage.FinalRandom;die=$_.Damage.Dice[0];type=$_.Defense.DamageType;raw=$_.Defense.Raw;effective=$_.Defense.Effective;hpBefore=$_.Before.Hp;hpAfter=$_.After.Hp;diceWords=$_.Damage.DiceWords;lifeWords=$_.Damage.EffectsWords}})
} catch {$report.status='FAIL';$report.error=$_.Exception.ToString();$report.scriptStack=$_.ScriptStackTrace}
$report.commands=@($rows);$report.commandCount=$rows.Count;$report.checks=@($checks);$report.checkCount=$checks.Count;$report.artifacts=@($files)
$reportPath=Join-Path $destination 'results.json';$report|ConvertTo-Json -Depth 13|Set-Content -LiteralPath $reportPath -Encoding utf8
Write-Output $reportPath;$report|Select-Object status,commandCount,checkCount,initial,final,error|ConvertTo-Json -Depth 4
if($report.status-ne'PASS'){exit 1}
