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
function Make($kind,$actor,$target='',$x=0,$y=0,$combat=$null){[Decennium.Foundation.Command]::new(('int05.press.rounds.'+(State).Revision+'.'+$kind),$actor,(State).Revision,$kind,$target,$x,$y,$null,$combat)}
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
function Arm($actor,$target,$club,$round){
 $life=@((State).Lives|Where-Object ActorId -eq $target)[0]
 Require ($life.Hp-gt8-and!$life.Dead) 'Necessary Club attack would risk destroying a required participant (maximum critical damage8).'
 Point ('round'+$round+'-before-arm-'+$actor.Replace('TEST_ONLY.',''));$s=State
 Send (Make 'AttackClub' $actor $target 0 0 ([Decennium.Foundation.CombatRequest]::new($s.Encounter.CurrentTurnId,$club)))
 Point ('round'+$round+'-after-arm-'+$actor.Replace('TEST_ONLY.',''));$after=State;$attack=$after.MeleeAttacks[-1]
 $outcomes.Add(@{round=$round;actor=$actor;target=$target;revision=$after.Revision;attack=$attack;targetLife=@($after.Lives|Where-Object ActorId -eq $target)[0]});Json $outcomes 'arming-outcomes.json'
 Require (@($after.Lives|Where-Object{$_.ActorId-in@($a,$b,$c)-and($_.Dead-or$_.Hp-le0)}).Count-eq0) 'Required living participant lost during setup.'
 if($attack.Attack.Hit){$arm=[Decennium.Foundation.Laboratory.TestOnlyClubAttackPolicy]::ActivePress($after,$actor);Require ($arm.TargetId-eq$target-and$arm.ArmedRevision-eq$after.Revision) 'Actual hit failed to create required Press.';return $true}
 return $false
}
$outcomes=[Collections.Generic.List[object]]::new()
try{
 Require ((State).Revision-eq267-and(State).Encounter.Id-eq'TEST_ONLY.post-recovery-conflict'-and(State).Encounter.CurrentActor-eq$b) 'Expected exact retained r267 genuine miss continuation.'
 Require ((Get-FileHash $InputSave).Hash.ToLowerInvariant()-eq'b9a9eda83118480a0c698874586f10f6f457f099eb8ca21ed7351b5bff9f02dd') 'Unexpected source bytes.'
 Json @{path=[IO.Path]::GetFullPath($InputSave);sha256=(Get-FileHash $InputSave).Hash;factory='StartWithFerryWraith';revision=(State).Revision;clock=(State).RuleClock;actors=(State).Actors;lives=(State).Lives;clubs=(State).Clubs;encounter=(State).Encounter;maximumFurtherArmingRounds=3;stance='Guarded';stanceReason='Known existing defensive allowance; no attack bonus or RNG manipulation';previousMissPreserved='attack.267';twoReactorDeclinePreserved='move.235 receipts236/237'} 'input.json'
 Point 'original-r267'
 End $b;Guard $c;End $c;Guard $a;End $a
 $armed=$false
 for($round=1;$round-le3;$round++){
  Guard $b;$bHit=Arm $b $a 'TEST_ONLY.actor-club' $round;End $b
  Guard $c
  if(!$bHit){End $c;Guard $a;End $a;continue}
  $cHit=Arm $c $b 'TEST_ONLY.companion-club' $round;End $c
  Guard $a
  if(!$cHit){End $a;continue}
  $aHit=Arm $a $b 'TEST_ONLY.recovery-defender-club' $round
  if(!$aHit){End $a;continue}
  $armed=$true;break
 }
 if(!$armed){Point 'three-round-bound-actual-endpoint';Json @{status='BOUNDED_THREE_ROUNDS_NO_COMPLETE_ARMS';rounds=3;allMissesRetained=$true;noResetOrSeedChange=$true;revision=(State).Revision;checkpoints=$paths.ToArray()} 'results.json';Write-Output 'BOUNDED_THREE_ROUNDS_NO_COMPLETE_ARMS';exit 0}
 Point 'three-live-arms';$s=State;$old=[Decennium.Foundation.Laboratory.TestOnlyClubAttackPolicy]::ActivePress($s,$a)
 foreach($pair in @(@($a,$b),@($b,$a),@($c,$b))){$arm=[Decennium.Foundation.Laboratory.TestOnlyClubAttackPolicy]::ActivePress($s,$pair[0]);Require ($arm.TargetId-eq$pair[1]) 'Three real active arms not simultaneous.'}
 Json @{revision=$s.Revision;encounter=$s.Encounter;actors=$s.Actors;lives=$s.Lives;press=$s.Press;tactical=$s.TacticalActors;random=$s.RandomState} 'three-live-arms.json'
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
 Point 'own-turn-distinct-target-pending';$pendingPath=Join-Path $ResultsRoot 'own-turn-distinct-target-pending.ddsave';$outputs=@();$branchResults=@()
 foreach($instruction in 'KeepExisting','ArmOrReplace'){
  $session.Restore($pendingPath);$s=State;$move=[Decennium.Foundation.Laboratory.TestOnlyClubAttackPolicy]::PendingMove($s)
  Require (@($s.Lives|Where-Object ActorId -eq $c)[0].Hp-gt8) 'Necessary own-turn OA would risk participant.'
  $beforeReaction=@($s.TacticalActors|Where-Object ActorId -eq $a)[0].ReactionAvailable;Require $beforeReaction 'Required actual Reaction unavailable.'
  $cmd=Make 'RespondOpportunityAttack' $a $move.Id 0 0 ([Decennium.Foundation.CombatRequest]::new($s.Encounter.CurrentTurnId,'TEST_ONLY.recovery-defender-club',0,'OrdinaryOutcome',$true,$instruction))
  Send $cmd;$after=State;$hit=$after.MeleeAttacks[-1];Require ($hit.Attack.Hit) 'Actual own-turn OA missed; no replacement distinction established.'
  Require ($hit.Opportunity-and$hit.AttackerId-eq$a-and$hit.TargetId-eq$c-and$after.Encounter.CurrentActor-eq$a) 'Actual OA causal role differs.'
  Require (!@($after.TacticalActors|Where-Object ActorId -eq $a)[0].ReactionAvailable) 'Accepted OA did not consume Reaction.'
  $arm=[Decennium.Foundation.Laboratory.TestOnlyClubAttackPolicy]::ActivePress($after,$a)
  if($instruction-eq'KeepExisting'){Require ($arm.SameAs($old)) 'KeepExisting replaced original target.'}else{Require ($arm.TargetId-eq$c-and$arm.ArmedRevision-eq$after.Revision) 'ArmOrReplace did not bind distinct actual target.'}
  Point ('result-'+$instruction);$p=Join-Path $ResultsRoot ('result-'+$instruction+'.ddsave')
  $branchResults+=@{instruction=$instruction;originalArm=$old;actualArm=$arm;attack=$hit;revision=$after.Revision;lives=$after.Lives;reactionAvailable=@($after.TacticalActors|Where-Object ActorId -eq $a)[0].ReactionAvailable}
  $outputs+=@{id='physical-own-turn-press-'+$instruction.ToLowerInvariant();factory='StartWithFerryWraith';routeIds=@('MULTI_FUTURE','R-PRESS-REPLACEMENT');sourceCase='Genuine Recovery roster through existing Ferry factory before Ferry admission, ordinary continued arming rounds';path=$p;sha256=(Get-FileHash $p).Hash.ToLowerInvariant();checkpointPaths=@($paths.ToArray()|Where-Object{$_-notmatch'result-'})}
 }
 Json $branchResults 'replacement-outcomes.json';Json $outputs 'inputs.json';Json @{status='PASS_SOURCE_PRODUCER_NOT_FIVE_PATHS';count=2;successfulArmingRound=$round;source=$InputSave;previousMissPreserved=$true;ordinaryMissesRetained=$true;twoReactorDeclinesRetained=$true;checkpoints=$paths.ToArray()} 'results.json'
 Write-Output 'PASS_SOURCE_PRODUCER_NOT_FIVE_PATHS'
}catch{Point 'stopped-actual-state';Json @{status='STOPPED_BOUNDED_SOURCE_PRODUCER';error=$_.Exception.ToString();stack=$_.ScriptStackTrace;revision=(State).Revision;checkpoints=$paths.ToArray()} 'results.json';throw}
