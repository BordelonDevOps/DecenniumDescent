param([Parameter(Mandatory)][string]$AssemblyRoot,[Parameter(Mandatory)][string]$InputSave,[Parameter(Mandatory)][string]$ResultsRoot)
$ErrorActionPreference='Stop';[Diagnostics.Process]::GetCurrentProcess().PriorityClass='BelowNormal'
if(Test-Path $ResultsRoot){throw 'Use a fresh Press continuation directory.'}
$ResultsRoot=[IO.Path]::GetFullPath($ResultsRoot);$null=New-Item -ItemType Directory -Path $ResultsRoot
Copy-Item -LiteralPath $PSCommandPath -Destination $ResultsRoot
$empty=Join-Path $ResultsRoot 'empty.jsonl';[IO.File]::WriteAllText($empty,'')
. (Join-Path $PSScriptRoot 'Open-ConnectedExpedition.ps1') -AssemblyRoot $AssemblyRoot -InputPath $empty
. (Join-Path $PSScriptRoot 'AdmittedQualificationCommands.ps1')
$session=New-QualificationSession 'StartWithFerryWraith';$session.Restore($InputSave)
$field=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession].GetField('simulation',[Reflection.BindingFlags]'Instance,NonPublic')
$codec=[Decennium.Foundation.SnapshotCodec]::new();$trace=[Collections.Generic.List[object]]::new();$paths=[Collections.Generic.List[string]]::new()
$a='TEST_ONLY.recovery-defender';$b='TEST_ONLY.actor';$c='TEST_ONLY.companion'
function State {($field.GetValue($session)).Capture()}
function Require($ok,$why){if(!$ok){throw $why}}
function Json($v,$name){ConvertTo-Json -InputObject $v -Depth 24 -EnumsAsStrings|Set-Content -LiteralPath (Join-Path $ResultsRoot $name) -Encoding utf8}
function SameBytes($x,$y){[Linq.Enumerable]::SequenceEqual[byte]($x,$y)}
function Point($name){$p=Join-Path $ResultsRoot ($name+'.ddsave');$session.Save($p);$session.Restore($p);Require (SameBytes ([IO.File]::ReadAllBytes($p)) ($codec.Encode((State)))) 'Restore changed genuine state.';$paths.Add($p)}
function Make($kind,$actor,$target='',$x=0,$y=0,$combat=$null){[Decennium.Foundation.Command]::new(('int05.press.chain.'+(State).Revision+'.'+$kind),$actor,(State).Revision,$kind,$target,$x,$y,$null,$combat)}
function Send($cmd){
 $seat=if($cmd.Actor-eq$a){'RecoveryOpponent'}else{'Player'};$before=$codec.Encode((State));$q=$session.QueryCastingCommand($seat,$cmd)
 Require (SameBytes $before ($codec.Encode((State)))) 'Query mutated source state.'
 $result=$session.Submit($seat,$cmd);$trace.Add(@{command=$cmd;query=$q;response=$result});Json $trace 'commands.json'
 if($result.Response-ne'Committed'){Json @{command=$cmd;query=$q;response=$result} 'blocker.json';throw "Native rejection: $($cmd.Id) / $($q.Code)"}
 $bytes=$codec.Encode((State));$retry=$session.Submit($seat,$cmd);Require ($retry.Response-eq'Duplicate'-and(SameBytes $bytes ($codec.Encode((State))))) 'Exact retry changed state.'
}
function Guard($actor){$s=State;Require ($s.Encounter.CurrentActor-eq$actor) 'Unexpected acting actor.';if([Decennium.Foundation.Laboratory.TestOnlyClubAttackPolicy]::ActiveStance($s,$actor)){return};Send (Make 'SelectCombatStance' $actor '' 0 0 ([Decennium.Foundation.CombatRequest]::new($s.Encounter.CurrentTurnId,'',2)))}
function End($actor){Require ((State).Encounter.CurrentActor-eq$actor) 'Wrong End actor.';Send (Make 'EndRegularTurn' $actor (State).Encounter.CurrentTurnId)}
function DrainDeclines {
 for($n=0;$n-lt12;$n++){
  $s=State;$move=[Decennium.Foundation.Laboratory.TestOnlyClubAttackPolicy]::PendingMove($s)
  if($move){$actor=$move.Reactors[$move.ResponseIndex];Send (Make 'RespondOpportunityAttack' $actor $move.Id 0 0 ([Decennium.Foundation.CombatRequest]::new($s.Encounter.CurrentTurnId)));continue}
  $offer=[Decennium.Foundation.Laboratory.TestOnlyClubAttackPolicy]::CurrentPressOffer($s)
  if($offer){Send (Make 'RespondPress' $offer.ActorId $offer.Id 0 0 ([Decennium.Foundation.CombatRequest]::new($s.Encounter.CurrentTurnId)));continue}
  return
 };throw 'Transient response bound exceeded.'
}
function Step($actor,$x,$y){Send (Make 'TacticalStep' $actor (State).Encounter.CurrentTurnId $x $y);DrainDeclines}
function Arm($actor,$target,$club){
 Point ('before-arm-'+$actor.Replace('TEST_ONLY.',''));$s=State
 Send (Make 'AttackClub' $actor $target 0 0 ([Decennium.Foundation.CombatRequest]::new($s.Encounter.CurrentTurnId,$club)))
 Point ('after-arm-'+$actor.Replace('TEST_ONLY.',''));$after=State;$attack=$after.MeleeAttacks[-1]
 if(!$attack.Attack.Hit){Json @{kind='RequiredActualHitMissed';attack=$attack;actor=$actor;target=$target;revision=$after.Revision;noFurtherAttempt=$true} 'blocker.json';throw 'Required actual arming hit missed; bounded producer stops without choosing another seed or setup.'}
 $arm=[Decennium.Foundation.Laboratory.TestOnlyClubAttackPolicy]::ActivePress($after,$actor)
 Require ($arm.TargetId-eq$target-and$arm.ArmedRevision-eq$after.Revision) 'Actual hit failed to create required Press.'
 Require (@($after.Lives|Where-Object{$_.ActorId-in@($a,$b,$c)-and($_.Dead-or$_.Hp-le0)}).Count-eq0) 'Required living participant lost during setup.'
}
try{
 Require ((State).Revision-in@(233,243)-and(State).Encounter.Id-eq'TEST_ONLY.post-recovery-conflict') 'Expected retained genuine equipped admission or source setup continuation.'
 Json @{path=[IO.Path]::GetFullPath($InputSave);sha256=(Get-FileHash $InputSave).Hash;factory='StartWithFerryWraith';revision=(State).Revision;clock=(State).RuleClock;actors=(State).Actors;lives=(State).Lives;clubs=(State).Clubs;encounter=(State).Encounter} 'input.json'
 $routes=@{};$routes[$a]=@(@(4,4),@(5,4),@(6,4),@(7,4),@(8,3),@(9,2));$routes[$b]=@(@(3,3),@(4,3),@(5,3),@(6,3),@(7,3),@(8,3));$routes[$c]=@(@(3,4),@(4,4),@(5,4),@(6,4),@(7,4),@(8,4),@(9,4))
 $indices=@{}
 foreach($actor in @($a,$b,$c)){
  $body=@((State).Actors|Where-Object Id -eq $actor)[0];$path=$routes[$actor];$index=-1
  for($i=0;$i-lt$path.Count;$i++){if($path[$i][0]-eq$body.X-and$path[$i][1]-eq$body.Y){$index=$i;break}}
  Require ($index-ge0) 'Actual actor is not on its finite declared setup path.';$indices[$actor]=$index
 }
 for($turn=0;$turn-lt12;$turn++){
  $done=@($a,$b,$c|Where-Object{$indices[$_]-lt$routes[$_].Count-1}).Count-eq0
  if($done-and(State).Encounter.CurrentActor-eq$a){break}
  $actor=(State).Encounter.CurrentActor;Guard $actor;$path=$routes[$actor]
  while($indices[$actor]-lt$path.Count-1){
   $s=State;$speed=[Decennium.Foundation.Laboratory.TestOnlyClubAttackPolicy]::WalkingSpeed($s,$actor);$spent=@($s.WorldIntervals|Where-Object ActorId -eq $actor)[0].MovementSpent
   if($speed*$spent.Denominator-$spent.Numerator-lt5*$spent.Denominator){break}
   $point=$path[$indices[$actor]+1];Step $actor $point[0] $point[1];$indices[$actor]++
  }
  End $actor
 }
 Require (@($a,$b,$c|Where-Object{$indices[$_]-lt$routes[$_].Count-1}).Count-eq0-and(State).Encounter.CurrentActor-eq$a) 'Finite normal-turn staging bound did not complete.'
 Point 'staged-clear-cells';Json @{actors=(State).Actors;lives=(State).Lives;encounter=(State).Encounter;tactical=(State).TacticalActors;intervals=(State).WorldIntervals;random=(State).RandomState} 'staged.json'
 Guard $a;End $a
 Guard $b;Arm $b $a 'TEST_ONLY.actor-club';End $b
 Guard $c;Arm $c $b 'TEST_ONLY.companion-club';End $c
 Guard $a;Arm $a $b 'TEST_ONLY.recovery-defender-club'
 Point 'three-live-arms';$s=State;$old=[Decennium.Foundation.Laboratory.TestOnlyClubAttackPolicy]::ActivePress($s,$a)
 Send (Make 'TacticalStep' $a $s.Encounter.CurrentTurnId 10 3)
 $s=State;$move=[Decennium.Foundation.Laboratory.TestOnlyClubAttackPolicy]::PendingMove($s)
 Require ($move.ActorId-eq$a-and$move.Reactors[$move.ResponseIndex]-eq$b) 'Expected initial Hero departure reaction.'
 Send (Make 'RespondOpportunityAttack' $b $move.Id 0 0 ([Decennium.Foundation.CombatRequest]::new($s.Encounter.CurrentTurnId)))
 foreach($follower in @($b,$c)){
  $s=State;$offer=[Decennium.Foundation.Laboratory.TestOnlyClubAttackPolicy]::CurrentPressOffer($s);Require ($offer.ActorId-eq$follower) 'Nested follower ordering differs.'
  Send (Make 'RespondPress' $follower $offer.Id 0 0 ([Decennium.Foundation.CombatRequest]::new($s.Encounter.CurrentTurnId,'',0,'OrdinaryOutcome',$true)))
 }
 $s=State;$move=[Decennium.Foundation.Laboratory.TestOnlyClubAttackPolicy]::PendingMove($s)
 Require ($s.Encounter.CurrentActor-eq$a-and$move.ActorId-eq$c-and$move.Reactors[$move.ResponseIndex]-eq$a) 'Nested follow did not create own-turn OA against distinct target.'
 Point 'own-turn-distinct-target-pending';$pendingPath=Join-Path $ResultsRoot 'own-turn-distinct-target-pending.ddsave';$outputs=@()
 foreach($instruction in 'KeepExisting','ArmOrReplace'){
  $session.Restore($pendingPath);$s=State;$move=[Decennium.Foundation.Laboratory.TestOnlyClubAttackPolicy]::PendingMove($s)
  $cmd=Make 'RespondOpportunityAttack' $a $move.Id 0 0 ([Decennium.Foundation.CombatRequest]::new($s.Encounter.CurrentTurnId,'TEST_ONLY.recovery-defender-club',0,'OrdinaryOutcome',$true,$instruction))
  Send $cmd;$after=State;$hit=$after.MeleeAttacks[-1];Require ($hit.Attack.Hit) 'Required own-turn OA missed; no replacement conclusion.'
  $arm=[Decennium.Foundation.Laboratory.TestOnlyClubAttackPolicy]::ActivePress($after,$a)
  if($instruction-eq'KeepExisting'){Require ($arm.SameAs($old)) 'KeepExisting replaced original target.'}else{Require ($arm.TargetId-eq$c-and$arm.ArmedRevision-eq$after.Revision) 'ArmOrReplace did not bind distinct actual target.'}
  Point ('result-'+$instruction);$p=Join-Path $ResultsRoot ('result-'+$instruction+'.ddsave')
  $outputs+=@{id='physical-own-turn-press-'+$instruction.ToLowerInvariant();factory='StartWithFerryWraith';routeIds=@('MULTI_FUTURE','R-PRESS-REPLACEMENT');sourceCase='Genuine Recovery roster through existing Ferry factory before Ferry admission';path=$p;sha256=(Get-FileHash $p).Hash.ToLowerInvariant();checkpointPaths=$paths.ToArray()}
 }
 Json $outputs 'inputs.json';Json @{status='PASS_SOURCE_PRODUCER_NOT_FIVE_PATHS';count=2;source=$InputSave;checkpoints=$paths.ToArray()} 'results.json'
 Write-Output 'PASS_SOURCE_PRODUCER_NOT_FIVE_PATHS'
}catch{Point 'stopped-actual-state';Json @{status='STOPPED_BOUNDED_SOURCE_PRODUCER';error=$_.Exception.ToString();stack=$_.ScriptStackTrace;revision=(State).Revision;checkpoints=$paths.ToArray()} 'results.json';throw}
