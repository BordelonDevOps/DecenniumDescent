param(
 [Parameter(Mandatory=$true)][string]$InputDirectory,
 [string]$Pattern='0[1-9]-*.ddsave',
 [string]$CompiledRun=(Join-Path $PSScriptRoot 'focused/run-20261212T231935290Z-768382fe'),
 [uint32]$Seed=1
)
$ErrorActionPreference='Stop'
$inputRoot=(Resolve-Path -LiteralPath $InputDirectory).Path
$build=(Resolve-Path -LiteralPath $CompiledRun).Path
$run=Join-Path $PSScriptRoot ('windows-checkpoint-review-'+[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ'))
[IO.Directory]::CreateDirectory($run)|Out-Null
function Hash([byte[]]$bytes){[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes)).ToLowerInvariant()}
function FileFact([string]$path){$b=[IO.File]::ReadAllBytes($path);@{path=$path;bytes=$b.Length;sha256=(Hash $b)}}
function Require($condition,[string]$message){if(-not$condition){throw $message}}
function Quantity($value){if($null-eq$value){return $null};@{numerator=$value.Numerator;denominator=$value.Denominator;text=$value.ToString()}}
$report=[ordered]@{status='FAIL';startedUtc=[DateTime]::UtcNow.ToString('o');scope='Read-only analysis of coordinator-retained actual Windows player saves, with strict restore and genuine native receipt replay against frozen headless assemblies. This harness did not operate or observe the Windows UI.';inputDirectory=$inputRoot;pattern=$Pattern;seed=$Seed;compiledRun=$build;compiledReport=(FileFact (Join-Path $build 'results.json'));script=(FileFact $PSCommandPath);assemblies=@();checkpoints=@();failures=@();uiAutomation='NOT_RUN';runtimeOrInputWrites='NONE';limits=@('Input provenance as Windows player saves comes from the coordinator; this tool independently checks their bytes and native histories.','No full-fight, all-class-loadout or general native source133 acceptance is inferred.','Later runs write a new report folder; prior inputs and reports are never replaced.')}
try{
 foreach($name in @('Core','Persistence','LabModel')){$dll=Join-Path $build ('Decennium.Foundation.'+$name+'.dll');$report.assemblies+=FileFact $dll;Add-Type -Path $dll}
 $files=@(Get-ChildItem -LiteralPath $inputRoot -File|Where-Object {$_.Name-like$Pattern}|Sort-Object Name)
 Require ($files.Count-gt0) 'No numbered Windows checkpoint matched the requested pattern.'
 $codec=[Decennium.Foundation.SnapshotCodec]::new()
 $prefixPath=Join-Path $PSScriptRoot 'focused/run-20261212T231935290Z-768382fe/saves/approach-opening-before-smite.ddsave'
 $prefixBytes=[IO.File]::ReadAllBytes($prefixPath);$prefixState=$codec.Decode($prefixBytes);$report.headlessPrefix=FileFact $prefixPath
 $report.provenance='01-02: coordinator-observed Windows Hide playback branch. 03-05: retained genuine headless opening prefix loaded in Windows, followed by actual Windows commands/save/load. This reviewer did not observe UI.'
 foreach($file in $files){
  $input=FileFact $file.FullName;$facts=[ordered]@{input=$input;status='FAIL';checks=@();replay=@()}
  try{
   $bytes=[IO.File]::ReadAllBytes($file.FullName);$state=$codec.Decode($bytes)
   Require ([Decennium.Foundation.CampfireApproachProfile]::IsSelected($state)) 'Checkpoint is not the selected source133 approach profile.'
   Require ((Hash $codec.Encode($state))-eq$input.sha256) 'Decode/encode changed the actual Windows bytes.'
   $policy=[Decennium.Foundation.Laboratory.CampfireSourceScenario]::CreateApproachPolicy($Seed)
   $restored=[Decennium.Foundation.Simulation]::new($policy,$state,[Decennium.Foundation.ExecutionProfile]::Laboratory)
   Require ((Hash $codec.Encode($restored.Capture()))-eq$input.sha256) 'Strict restored simulation changed the checkpoint.'
   $facts.checks+=@('selected-source133','codec-byte-equal','strict-restore-byte-equal')
   $facts.revision=$state.Revision;$facts.clock=Quantity $state.RuleClock;$facts.randomState=$state.RandomState;$facts.contentFingerprint=$state.ContentFingerprint;$facts.phase=$state.SourceApproach.Phase.ToString();$facts.receipts=$state.Receipts.Length
   $weapon=$state.RepeatingCrossbows|Where-Object Id -eq ([Decennium.Foundation.Laboratory.CampfireSourceRosterContent]::SoldierWeaponId)
   $lot=$state.AmmunitionLots|Where-Object Id -eq ([Decennium.Foundation.Laboratory.CampfireSourceRosterContent]::SoldierAmmoLotId)
   Require ($null-ne$weapon-and$null-ne$lot) 'Actual Soldier weapon/ammunition identities are missing.'
   $loaded=$weapon.LoadedBoltLots.Count;$reserve=$lot.AvailableQuantity
   $facts.soldier=@{weaponId=$weapon.Id;heldBy=$weapon.HeldBy;gripHands=$weapon.GripHands;ammoLotId=$lot.Id;original=$lot.OriginalQuantity;loaded=$loaded;reserve=$reserve;expended=$lot.OriginalQuantity-$loaded-$reserve}
   Require ($loaded+$reserve-le$lot.OriginalQuantity) 'Actual Soldier ammunition exceeds its issued quantity.';$facts.checks+='actual-ammunition-projection-without-unrelated-reload-requirement'
   $facts.activities=@($state.SourceApproach.Activities|ForEach-Object {@{commandId=$_.Command.Id;kind=$_.Command.Kind.ToString();actor=$_.Command.Actor;status=$_.Status.ToString();revision=$_.Revision;startedAt=(Quantity $_.StartedAt);dueAt=(Quantity $_.DueAt);endRevision=$_.EndRevision;endedAt=(Quantity $_.EndedAt);actionPaid=$_.ActionPaid;bonusActionPaid=$_.BonusActionPaid}})
   $facts.commandKinds=@($state.Receipts|ForEach-Object {[Decennium.Foundation.CommandHistory]::Read($_).Kind.ToString()}|Group-Object|Sort-Object Name|ForEach-Object {@{kind=$_.Name;count=$_.Count}})
   $facts.currentActor=$state.Encounter.CurrentActor
   $facts.lives=@($state.Lives|Select-Object ActorId,Hp,MaximumHp,TemporaryHp,Dead,Wounds)
   $facts.intervals=@($state.WorldIntervals|ForEach-Object {@{actor=$_.ActorId;lastStart=$_.LastStart;movementSpent=(Quantity $_.MovementSpent);actionSpent=$_.ActionSpent;reactionAvailable=$_.ReactionAvailable;interactions=$_.Interactions}})
   $facts.divineSmite=@($state.SourceDivineSmite.Uses|ForEach-Object {@{commandId=$_.CommandId;revision=$_.Revision;actor=$_.ActorId;target=$_.TargetId;hit=$_.Attack.Hit;critical=$_.Attack.Critical;convictionBefore=$_.ConvictionBefore;convictionAfter=$_.ConvictionAfter;hpBefore=$_.Before.Hp;hpAfter=$_.After.Hp;normalHpLost=$_.NormalHpLost;damageType=$_.Damage.Defense.DamageType;damage=$_.Damage.Total}})
   if($file.Name-match'^0[3-5]-'){
    Require ($state.Receipts.Length-ge$prefixState.Receipts.Length) 'Mixed-provenance checkpoint is shorter than retained headless prefix.'
    for($i=0;$i-lt$prefixState.Receipts.Length;$i++){$a=$state.Receipts[$i];$b=$prefixState.Receipts[$i];Require ($a.Id-eq$b.Id-and$a.Principal-eq$b.Principal-and$a.Fingerprint-eq$b.Fingerprint-and$a.Revision-eq$b.Revision) ('Headless prefix receipt mismatch at '+$i)}
    $facts.provenance='Genuine headless prefix plus coordinator-observed Windows suffix';$facts.prefixReceiptCount=$prefixState.Receipts.Length
    $facts.windowsSuffix=@($state.Receipts|Select-Object -Skip $prefixState.Receipts.Length|ForEach-Object {$c=[Decennium.Foundation.CommandHistory]::Read($_);@{id=$c.Id;kind=$c.Kind.ToString();actor=$c.Actor;target=$c.Target;x=$c.X;y=$c.Y;revision=$_.Revision}})
    $facts.checks+='retained-headless-prefix-exact-receipt-match'
   }else{$facts.provenance='Coordinator-observed Windows Hide playback branch; independently strict-restored and replayed here'}
   $facts.positions=@($state.Actors|ForEach-Object {$p=[Decennium.Foundation.WorldPositionResolver]::Position($state,$_.Id);@{actor=$_.Id;anchorX=$_.X;anchorY=$_.Y;exactX=(Quantity $p.X);exactY=(Quantity $p.Y)}})
   $facts.traversals=@($state.WorldTraversals|ForEach-Object {@{actor=$_.ActorId;startedRevision=$_.StartedRevision;fromX=$_.FromX;fromY=$_.FromY;toX=$_.ToX;toY=$_.ToY;distanceFeet=(Quantity $_.DistanceFeet);status=$_.Status.ToString()}})
   $facts.awareness=@($state.SourceApproach.Awareness|ForEach-Object {@{observer=$_.ObserverId;threat=$_.ThreatId;kind=$_.Kind.ToString();causeId=$_.CauseId;revision=$_.Revision;at=(Quantity $_.At)}})
   if($null-ne$state.SourceApproach.Initiative){
    Require ($state.SourceApproach.Draws.Count-eq10) 'Encounter did not retain all ten actual initiative draws.'
    $facts.checks+='ten-retained-initiative-draws'
    $facts.initiative=@($state.SourceApproach.Draws|Select-Object ActorId,First,Second,Selected,DexterityModifier,FeatureModifier,InjuryModifier,OtherModifier,Total,RawAdvantage,RawDisadvantage,RandomBefore,RandomAfter,WordsConsumed)
    $facts.surprised=@($state.SourceApproach.SurprisedActors)
    $facts.completedHideCount=@($state.SourceApproach.Activities|Where-Object {$_.Command.Kind-eq[Decennium.Foundation.CommandKind]::Hide-and$_.Status-eq[Decennium.Foundation.SourceApproachActivityStatus]::Completed}).Count
    $facts.worldStepReceiptCount=@($state.Receipts|Where-Object {[Decennium.Foundation.CommandHistory]::Read($_).Kind-eq[Decennium.Foundation.CommandKind]::BeginWorldStep}).Count
    $facts.fractionalEntryPoseCount=@($state.SourceApproach.Entry.Traversals|Where-Object {$_.DistanceFeet-gt[Decennium.Foundation.RuleQuantity]::new(0)-and$_.DistanceFeet-lt[Decennium.Foundation.RuleQuantity]::new(5)}).Count
    if($file.Name-match'detected'){
     Require ($facts.completedHideCount-gt0-and$facts.worldStepReceiptCount-gt0-and$facts.fractionalEntryPoseCount-gt0) 'Detected checkpoint lacks genuine completed Hide, paid path or partial entry.'
     Require (@($state.SourceApproach.Awareness|Where-Object Kind -eq ([Decennium.Foundation.SourceThreatEvidenceKind]::SightEntryLimit)).Count-gt0) 'Detected checkpoint lacks its exact sight-entry-limit event.'
     $facts.checks+='completed-Hide-paid-path-exact-entry-limit'
    }
   }
   if($null-ne$state.SourceApproach.Entry){
    $entry=$state.SourceApproach.Entry;$facts.entry=@{commandId=$entry.CommandId;revision=$entry.Revision;at=(Quantity $entry.At);priorEpochId=$entry.PriorEpoch.Id;encounterCalendarId=$entry.EncounterCalendarId;order=@($entry.Order);carried=@($entry.Actors|ForEach-Object {@{actor=$_.ActorId;firstTurnOrdinal=$_.FirstTurnOrdinal;surprised=$_.Surprised;firstEndRevision=$_.FirstEndRevision;priorLastStart=$_.Interval.LastStart;movementSpent=(Quantity $_.Interval.MovementSpent);actionSpent=$_.Interval.ActionSpent;dashPaid=$_.Interval.DashPaid;reactionAvailable=$_.Interval.ReactionAvailable;interactions=$_.Interval.Interactions;bonusActionAvailable=$_.BonusActionAvailable}})}
    foreach($carry in $entry.Actors){$live=$state.WorldIntervals|Where-Object ActorId -eq $carry.ActorId;if($live.LastStart-le$carry.FirstTurnOrdinal){
     Require ($live.MovementSpent-ge$carry.Interval.MovementSpent-and(-not$carry.Interval.ActionSpent-or$live.ActionSpent)-and(-not$carry.Interval.DashPaid-or$live.DashPaid)-and$live.Interactions-ge$carry.Interval.Interactions) ('First-interval carry was refunded for '+$carry.ActorId)
    }}
    $facts.checks+='first-interval-expenditure-not-refunded'
   }
   $replayPolicy=[Decennium.Foundation.Laboratory.CampfireSourceScenario]::CreateApproachPolicy($Seed)
   $replay=[Decennium.Foundation.Simulation]::new($replayPolicy,$replayPolicy.Initial(),[Decennium.Foundation.ExecutionProfile]::Laboratory)
   foreach($receipt in $state.Receipts){
    $c=[Decennium.Foundation.CommandHistory]::Read($receipt)
    $grant=if($c.Kind-eq[Decennium.Foundation.CommandKind]::AdvanceClock){[Decennium.Foundation.Laboratory.CampfireSourceScenario]::ApproachClockAuthority()}elseif([Decennium.Foundation.Laboratory.CampfireSourceScenario]::Enemies.Contains($c.Actor)){[Decennium.Foundation.Laboratory.CampfireSourceScenario]::EnemyAuthority()}else{[Decennium.Foundation.Laboratory.CampfireSourceScenario]::PlayerAuthority()}
    $result=$replay.Execute($grant,$c);$facts.replay+=@{id=$c.Id;kind=$c.Kind.ToString();actor=$c.Actor;outcome=$result.Outcome.ToString();code=$result.Code;revision=$replay.Capture().Revision}
    Require ($result.Outcome-eq[Decennium.Foundation.Outcome]::Committed) ('Actual receipt replay failed: '+$c.Id+' '+$result.Code)
   }
   $replayBytes=$codec.Encode($replay.Capture());$facts.replaySha256=Hash $replayBytes
   Require ($facts.replaySha256-eq$input.sha256) 'Complete actual Windows receipt replay differs from input bytes.'
   $facts.checks+='full-genesis-receipt-replay-byte-equal'
   Require ((FileFact $file.FullName).sha256-eq$input.sha256) 'Input checkpoint changed during analysis.'
   $facts.checks+='original-input-unchanged';$facts.status='PASS'
  }catch{$facts.error=$_.ToString()+"`n"+$_.ScriptStackTrace;$report.failures+=@{file=$file.Name;error=$facts.error}}
  $report.checkpoints+=$facts
 }
 if($report.failures.Count-eq0){$report.status='PASS'}
}catch{$report.failures+=@{error=$_.ToString()+"`n"+$_.ScriptStackTrace}}
$report.finishedUtc=[DateTime]::UtcNow.ToString('o');$report|ConvertTo-Json -Depth 20|Set-Content -LiteralPath (Join-Path $run 'results.json') -Encoding utf8
Write-Output ($report.status+' '+$run+' checkpoints='+$report.checkpoints.Count+' failures='+$report.failures.Count)
if($report.status-ne'PASS'){foreach($f in $report.failures){Write-Output ($f.file+' '+$f.error)};exit 1}
