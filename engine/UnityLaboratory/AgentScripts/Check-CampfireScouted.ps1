# PowerShell 7, compiled TEST_ONLY profile. No Unity player, preferences or external saves.
using namespace Decennium.Foundation
using namespace Decennium.Foundation.Laboratory
param(
    [Parameter(Mandatory)][string]$CompiledRun,
    [Parameter(Mandatory)][string]$OutputDirectory,
    [switch]$Feint,
    [switch]$Guardian,
    [switch]$Protective,
    [switch]$Commander,
    [switch]$CommanderVolley,
    [switch]$FrontLine,
    [switch]$CheckHistoryLimit
)
$ErrorActionPreference='Stop'
if($Protective -and $FrontLine){throw 'Protective Stance uses the adjacent Thief route.'}
if($CommanderVolley){$Commander=$true}
if($Commander){$Guardian=$true}
if($Protective){$Guardian=$true}
if($FrontLine -and !$Guardian){throw 'Use -FrontLine with -Guardian for the exposed Paladin formation.'}
if($Guardian -and $CheckHistoryLimit){throw 'The history limit witness belongs to the earlier scouted profile.'}
$build=(Resolve-Path -LiteralPath $CompiledRun).Path
$out=[IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($OutputDirectory)).FullName
if($CheckHistoryLimit){
    $capacitySave=Join-Path $out 'capacity.ddsave'
    if(Test-Path -LiteralPath $capacitySave){throw 'Choose a fresh output directory. The capacity save already exists.'}
}
foreach($part in 'Core','Persistence','LabModel'){Add-Type -Path (Join-Path $build "Decennium.Foundation.$part.dll")}
$party=[CampfireSourceScenario]::Party
$foes=[CampfireSourceScenario]::Enemies
$paladin,$cleric,$soldier,$thief=$party

function Get-ScoutHash([byte[]]$bytes){[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes))}
function Get-ScoutWeapon($s){$s.RepeatingCrossbows.Where({$_.OwnerId -eq $soldier},'First')[0]}
function Test-SwordAndShield($s){
    $s.Lives.Where({$_.ActorId -eq $paladin},'First')[0].HeldItems.Contains($paladin+'.longsword.1') -and
        $s.PortableEquipment.Where({$_.Id -eq $paladin+'.shield.1' -and $_.Placement -eq 'Worn'}).Count -eq 1
}
function Save-ScoutCheckpoint($g,[string]$phase){
    $bytes=$g.session.Save()
    $hash=Get-ScoutHash $bytes
    $g.saves[$phase]=[ordered]@{revision=$g.s.Revision;sha256=$hash}
    if($g.baseline){
        if($g.baseline.saves[$phase].sha256 -cne $hash){throw "$phase save diverged"}
        $g.session=[CampfireSourceSession]::new(1,$bytes)
        if(![Linq.Enumerable]::SequenceEqual[byte]($bytes,$g.session.Save())){throw "$phase restore changed state"}
        $g.s=$g.session.Capture()
    }elseif($phase -in 'ready','interposePending'){
        # Input for the HUD probe. Never write to a player slot or replace a prior run.
        $file=Join-Path $out $(if($phase -eq 'ready'){'ready.bin'}else{'pending.bin'})
        $stream=[IO.File]::Open($file,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write)
        try{$stream.Write($bytes,0,$bytes.Length)}finally{$stream.Dispose()}
        if((Get-FileHash -LiteralPath $file).Hash -cne $hash){throw 'HUD fixture hash differs'}
    }
}
function Test-ScoutReaction($s){$s.WorldIntervals.Where({$_.ActorId -eq $paladin},'First')[0].ReactionAvailable}
function Get-ScoutHp($s,$actor){$s.Lives.Where({$_.ActorId -eq $actor},'First')[0].Hp}
function Test-ScoutProtection($g,$s,$c){
    $after=$g.s
    if($c.Kind -eq 'UseProtectiveStance'){
        if(!(Test-SwordAndShield $s) -or $c.Actor -ne $paladin -or $after.SourceProtective.Revision -ne $after.Revision -or
            [SourceProtectiveRules]::ArmorClass($s) -ne 20 -or [SourceProtectiveRules]::ArmorClass($after) -ne 21 -or
            !$s.BonusActions.Where({$_.ActorId -eq $paladin},'First')[0].Available -or
            $after.BonusActions.Where({$_.ActorId -eq $paladin},'First')[0].Available -or
            ![SourceProtectiveRules]::Active($after) -or ![SourceProtectiveRules]::Available($after)){
            throw 'Expected the separate Bonus Action payment with Reaction still available'
        }
        $g.protection=[ordered]@{activation=$after.Revision;bonusPaid=$true;reactionReady=$true;acBefore=20;acDuring=21}
        Save-ScoutCheckpoint $g 'protective'
    }
    $offer=$after.SourceProtective.Pending
    if($offer){
        if($c.Actor -ne $offer.AttackerId -or $offer.Revision -ne $after.Revision -or
            $after.MeleeAttacks.Where({$_.Id -eq $offer.AttackId -and $_.Pending}).Count -ne 1 -or
            ![CampfireSourceSession]::HasPendingResponse($after) -or [CampfireSourceSession]::HasAutomaticDecision($after) -or
            !(Test-ScoutReaction $after) -or (Get-ScoutHp $after $offer.TargetId) -ne (Get-ScoutHp $s $offer.TargetId) -or
            (Get-ScoutHp $after $paladin) -ne (Get-ScoutHp $s $paladin)){throw 'Interpose hit did not pause before damage'}
        foreach($id in @($party)+@($foes)){
            $current=$g.session.Options($id)
            if($id -eq $paladin){
                if($current.Count -ne 2 -or $current.Where({$_.Kind -ne 'RespondInterpose' -or $_.Target -ne $offer.AttackId}).Count){
                    throw 'Expected only Interpose and Decline'
                }
            }elseif($current.Count){throw 'A second actor could act during the decision'}
        }
        Save-ScoutCheckpoint $g 'interposePending'
        # Branch from the actual frozen hit. Declining settles full damage and
        # leaves the owner's Reaction available. The main fight stays untouched.
        $other=[CampfireSourceSession]::new(1,$g.session.Save())
        $decline=$other.Options($paladin).Where({$_.Kind -eq 'RespondInterpose' -and $_.X -eq 0},'First')[0]
        if(!$decline -or $other.SubmitPlayer($decline).Outcome -ne 'Committed'){throw 'Decline did not commit'}
        $branch=$other.Capture()
        if($branch.SourceProtective.Pending -or $branch.SourceProtective.Last.Accepted -or
            $branch.MeleeAttacks.Where({$_.Id -eq $offer.AttackId -and !$_.Pending -and $_.Damage.Total -eq $offer.Damage}).Count -ne 1 -or
            $branch.SourceProtective.Last.Transferred -ne 0 -or !(Test-ScoutReaction $branch) -or
            (Get-ScoutHp $branch $paladin) -ne (Get-ScoutHp $after $paladin) -or
            (Get-ScoutHp $after $offer.TargetId)-(Get-ScoutHp $branch $offer.TargetId) -ne $offer.Damage){throw 'Decline changed the hit or spent a Reaction'}
        $declined=$other.Save()
        $restored=[CampfireSourceSession]::new(1,$declined)
        if(![Linq.Enumerable]::SequenceEqual[byte]($declined,$restored.Save())){throw 'Decline save did not round trip'}
        $g.protection.declined=[ordered]@{targetHp=Get-ScoutHp $branch $offer.TargetId;reactionReady=$true;sha256=Get-ScoutHash $declined}
        if($g.baseline -and $g.protection.declined.sha256 -cne $g.baseline.protection.declined.sha256){throw 'Decline branch diverged'}
    }
    if($c.Kind -eq 'RespondInterpose'){
        $offer=$s.SourceProtective.Pending
        $answer=$after.SourceProtective.Last
        $hit=$after.MeleeAttacks.Where({$_.Id -eq $offer.AttackId},'First')[0]
        $paladinLoss=(Get-ScoutHp $s $paladin)-(Get-ScoutHp $after $paladin)
        $allyLoss=(Get-ScoutHp $s $offer.TargetId)-(Get-ScoutHp $after $offer.TargetId)
        if(!$answer.Accepted -or $answer.Transferred -ne 3 -or $answer.Transferred -ne $offer.Amount -or
            $hit.Pending -or $hit.Revision -ne $offer.Revision -or $hit.ResolvedRevision -ne $after.Revision -or $hit.Damage.Total -ne $allyLoss -or
            $answer.Revision -ne $after.Revision -or $answer.Offer.AttackId -ne $offer.AttackId -or $after.SourceProtective.Pending -or
            (Test-ScoutReaction $after) -or $paladinLoss -ne $answer.Transferred -or $allyLoss+$paladinLoss -ne $offer.Damage -or
            (Get-ScoutHp $after $offer.TargetId)-$g.protection.declined.targetHp -ne $paladinLoss){
            throw 'Interpose did not protect the actual hit and charge the Paladin'
        }
        $g.protection.accepted=[ordered]@{revision=$answer.Revision;attack=$offer.AttackId;attacker=$offer.AttackerId
            target=$offer.TargetId;critical=$offer.Critical;incoming=$offer.Damage;targetLoss=$allyLoss;paladinLoss=$paladinLoss
            reactionReady=$false;targetHp=Get-ScoutHp $after $offer.TargetId;paladinHp=Get-ScoutHp $after $paladin}
        Save-ScoutCheckpoint $g 'interposed'
    }
}
function Submit-Scout($g,$cmd,[switch]$Enemy){
    $s=$g.s
    if($s.Revision -ge 1000){throw 'Probe revision limit reached'}
    if(!$Enemy){
        if(!$cmd -or !$party.Contains($cmd.Actor) -or !$g.session.Options($cmd.Actor).Contains($cmd)){throw 'No current legal choice'}
        if($foes.Contains($cmd.Target) -and ![ObservationRules]::CanSee($s,$cmd.Actor,$cmd.Target)){throw 'Unseen enemy target'}
    }
    $result=if($Enemy){$g.session.StepEnemy()}else{$g.session.SubmitPlayer($cmd)}
    if(!$result -or $result.Outcome -ne 'Committed'){throw "No commit: $($result.Code)"}
    $after=$g.session.Capture()
    $receipt=$after.Receipts[-1]
    $c=[CommandHistory]::Read($receipt)
    if($s.Revision+1 -ne $after.Revision -or $receipt.Revision -ne $after.Revision){throw 'Not exactly one revision'}
    if($Enemy){
        if($receipt.Principal -ne 'camp.enemies' -or !$foes.Contains($c.Actor)){throw 'Wrong automatic principal'}
    }elseif($cmd.Id -cne $receipt.Id -or $cmd.Fingerprint -cne $c.Fingerprint){throw 'Submitted command differs from receipt'}

    # Evidence only. No NPC location, hidden HP, RNG or audit entry is consulted by the tactics.
    $delta=@(foreach($life in $after.Lives){
        $prior=$s.Lives.Where({$_.ActorId -eq $life.ActorId},'First')[0]
        if($prior.Hp -ne $life.Hp -or $prior.Dead -ne $life.Dead){
            "$($life.ActorId) $($prior.Hp)>$($life.Hp) dead=$($life.Dead)"
            if($c.Actor -eq $cleric -and $life.Hp -gt $prior.Hp -and $c.Kind -in 'UseHealingRite','UseDivineInvocation'){
                $g.healing.Add([ordered]@{revision=$after.Revision;kind="$($c.Kind)";target=$life.ActorId;hp=$life.Hp-$prior.Hp})
            }
        }
    })
    [Array]::Sort($delta,[StringComparer]::Ordinal)
    if($c.Kind -eq 'BeginWorldStep'){$g.walk++}
    if($Enemy -and $c.Kind -eq 'AttackCreatureFeature'){$g.incoming[$c.Target]++}
    if($c.Kind -eq 'SelectCombatStance' -and $c.Actor -eq $paladin -and $c.Combat.Stance -eq [int][CombatStance]::Guarded -and (Test-SwordAndShield $s)){$g.guarded++}
    if($c.Kind -eq 'AttackMeleeWeapon' -and $c.Actor -eq $paladin -and (Test-SwordAndShield $s)){$g.sword++}
    if($c.Kind -eq 'AttackMeleeWeapon' -and $c.Actor -eq $thief){$g.strikes++}
    if($c.Kind -eq 'SniperShot' -and $c.Actor -eq $soldier){$g.shots++}
    if($c.Kind -eq 'ReloadRepeatingCrossbow'){
        if($c.Ranged.Amount -notin (1..5)){throw 'Bad reload amount'}
        $g.reloads.Add($c.Ranged.Amount)
    }
    foreach($hit in $after.MeleeAttacks){
        if($hit.AttackerId -eq $thief -and $hit.ResolvedRevision -eq $after.Revision -and
            $hit.Damage.Provenance -and $hit.Damage.Provenance.AppliedFeatureIds.Contains('thief.engine.sneak-attack')){
            $g.sneak.Add($after.Revision)
        }
        if($Guardian -and $foes.Contains($hit.AttackerId) -and
            (($Protective -and $hit.ResolvedRevision -eq $after.Revision) -or (!$Protective -and $hit.Revision -eq $after.Revision))){
            $target=$hit.TargetId
            $prior=$s.Lives.Where({$_.ActorId -eq $target},'First')[0]
            $now=$after.Lives.Where({$_.ActorId -eq $target},'First')[0]
            $penalty=[SourceGuardianRules]::Disadvantage($s,$hit.AttackerId,$target)
            $roll=$hit.Attack
            if($penalty -and ($target -eq $paladin -or ![ObservationRules]::CanSee($s,$hit.AttackerId,$paladin) -or
                ($roll.Second -and $roll.Selected -ne [Math]::Min($roll.First,$roll.Second)))){throw 'Challenge penalty disagrees with attack'}
            $g.attacks.Add([ordered]@{revision=$hit.Revision;round=$s.Encounter.Round;attacker=$hit.AttackerId;target=$target
                opportunity=$hit.Opportunity;challengePenalty=$penalty;first=$roll.First;second=$roll.Second;selected=$roll.Selected
                modifier=$roll.Modifier;ac=$roll.ArmorClass;hit=$roll.Hit;hpLost=$prior.Hp-$now.Hp
                temporaryAbsorbed=$prior.TemporaryHp-$now.TemporaryHp})
        }
    }
    $body=$after.Actors.Where({$_.Id -eq $c.Actor},'First')[0]
    $line=@($after.Revision,$s.Encounter.Round,$c.Actor,$c.Kind,$c.Target,$body.X,$body.Y,($delta -join ', '),
        $receipt.Principal,$receipt.Id,$receipt.Fingerprint,$after.RandomState) -join "`t"
    $g.trace.WriteLine($line)
    if($g.baseline -and $g.baseline.lines[$g.lines.Count] -cne $line){throw "Replay diverged at $($after.Revision)"}
    $g.lines.Add($line)
    $g.s=$after
    if($Protective){Test-ScoutProtection $g $s $c}
    if(($Feint -or $Guardian) -and $c.Kind -eq 'UseFeint' -and $after.SourceFeints.Count -eq 1){
        if([SourceFeintRules]::Recharge($after) -ne 2){throw 'Feint recharge was not paid'}
        Save-ScoutCheckpoint $g 'firstFeint'
    }
    if($Guardian -and $c.Kind -eq 'SelectCombatStance' -and $c.Actor -eq $paladin -and !$g.saves.Contains('ready')){
        $offered=$g.session.Options($paladin)
        if($Protective -and !$offered.Where({$_.Kind -eq 'UseProtectiveStance'}).Count){throw 'Missing Protective Stance option'}
        if([CampfireSourceSession]::HasPendingResponse($after) -or
            !$offered.Where({$_.Kind -eq 'UseBolsteringPresence' -and [CampfireGuardianProfile]::Recipients($_.X).Length -eq 3}).Count -or
            !$offered.Where({$_.Kind -eq 'UseRighteousChallenge'}).Count){throw 'Expected both guardian choices, including a group of three'}
        Save-ScoutCheckpoint $g 'ready'
    }
    if($Guardian -and $c.Kind -eq 'UseBolsteringPresence'){
        $use=$after.SourceBolstering
        $members=[CampfireGuardianProfile]::Recipients($c.X)
        if(!(Test-SwordAndShield $s) -or $c.Actor -ne $paladin -or $use.Revision -ne $after.Revision -or
            $use.Amount -ne 2 -or $use.Mask -ne $c.X -or $members.Count -notin (1..3)){throw 'Invalid Presence grant'}
        foreach($id in $members){
            if($after.Lives.Where({$_.ActorId -eq $id},'First')[0].TemporaryHp -ne 2 -or
                ![SourceGuardianRules]::Bolstered($after,$id)){throw "Missing Presence benefit for $id"}
        }
        $g.presence=[ordered]@{revision=$use.Revision;members=$members;temporaryHpPerMember=$use.Amount}
        Save-ScoutCheckpoint $g 'presence'
    }
    if($Guardian -and $c.Kind -eq 'UseRighteousChallenge'){
        $use=$after.SourceChallenge
        if(!(Test-SwordAndShield $s) -or $c.Actor -ne $paladin -or $use.Revision -ne $after.Revision -or $use.TargetId -ne $c.Target -or
            $use.Dc -ne 12 -or $use.Modifier -ne 1 -or $use.Success -ne ($use.Natural+$use.Modifier -ge $use.Dc) -or
            [SourceGuardianRules]::Challenged($after,$c.Target) -eq $use.Success){throw 'Invalid Wisdom save or Challenge outcome'}
        $g.challenge=[ordered]@{revision=$use.Revision;target=$use.TargetId;natural=$use.Natural;modifier=$use.Modifier
            dc=$use.Dc;saveSucceeded=$use.Success}
        Save-ScoutCheckpoint $g 'challenge'
    }
}

function Complete-ScoutMove($g,$actor){
    while($g.s.SourceApproach.PendingActivity -or $g.s.WorldTraversals.Length){
        Submit-Scout $g ($g.session.Options($actor).Where({$_.Kind -eq 'AdvanceClock'},'First')[0])
    }
}
function Move-Scout($g,$actor,[string]$route){
    foreach($step in $route.ToCharArray()){
        $dx,$dy=switch($step){'N'{0;1} 'S'{0;-1} 'W'{-1;0} 'E'{1;0}}
        $command=$g.session.Options($actor).Where({$_.Kind -eq 'BeginWorldStep' -and $_.Target -eq 'walk' -and $_.X -eq $dx -and $_.Y -eq $dy},'First')[0]
        if(!$command){throw "No walk $step for $actor"}
        Submit-Scout $g $command
        Complete-ScoutMove $g $actor
        if($g.s.SourceApproach.Initiative -or ![CampfireScoutedProfile]::Staging($g.s)){throw 'Premature initiative'}
    }
}
function Enter-ScoutCamp($g){
    $s=$g.s
    $bow=Get-ScoutWeapon $s
    if($s.Revision -ne 0 -or $bow.GripHands -ne 2 -or $bow.LoadedBoltLots.Count -ne 10 -or !(Test-SwordAndShield $s)){
        throw 'Expected fresh Soldier and Paladin loadouts'
    }
    Submit-Scout $g ($g.session.Options($thief).Where({$_.Kind -eq 'BeginPoisonPreparation'},'First')[0])
    Submit-Scout $g ($g.session.Options($thief).Where({$_.Kind -eq 'AdvanceClock'},'First')[0])
    Submit-Scout $g ($g.session.Options($thief).Where({$_.Kind -eq 'BeginCampfireApproach'},'First')[0])
    for($attempt=0;$attempt -lt 3;$attempt++){
        $opts=$g.session.Options($thief)
        $hide=$opts.Where({$_.Kind -eq 'Hide'},'First')[0]
        if($hide){Submit-Scout $g $hide; Complete-ScoutMove $g $thief;break}
        Submit-Scout $g ($opts.Where({$_.Kind -eq 'AdvanceClock'},'First')[0])
    }
    if(!$hide){throw 'No post-entry Hide'}
    # Walk around the opaque wall by its two ends. No crossing the fire, tunnelling or teleports.
    if($Protective){Move-Scout $g $thief 'NWWWNNEEEENNN'}
    else{Move-Scout $g $thief 'NWWWNNEEEENNNN'}
    Move-Scout $g $soldier 'EEEEEEEEE'
    Move-Scout $g $paladin 'NWWNNNEEEEENN'
    if($FrontLine){Move-Scout $g $paladin 'E'}
    if($CheckHistoryLimit){Move-Scout $g $cleric 'NEEEEENNNWWW'}
    else{Move-Scout $g $cleric 'NEEEEENNNW'}
    for($i=0;$i -lt 3;$i++){
        $opts=$g.session.Options($thief)
        $coat=$opts.Where({$_.Kind -eq 'ApplyPreparedPoison' -and $_.Target -eq $thief+'.shortsword.1' -and $_.PoisonApply.DoseId -like '*bloodleech*'},'First')[0]
        if($coat){Submit-Scout $g $coat;Complete-ScoutMove $g $thief;break}
        Submit-Scout $g ($opts.Where({$_.Kind -eq 'AdvanceClock'},'First')[0])
    }
    if(!$coat){throw 'No dose available'}
    $mace=$g.session.Options($cleric).Where({$_.Kind -eq 'HandleMeleeWeapon' -and $_.Inventory.Handling -eq 'Retrieve'},'First')[0]
    Submit-Scout $g $mace
    Complete-ScoutMove $g $cleric
    Save-ScoutCheckpoint $g 'staged'
}

function Start-ScoutAmbush($g,$actor){
    $s=$g.s
    if(![CampfireScoutedProfile]::Staging($s) -or $s.Encounter -or $s.WorldTraversals.Length){throw 'Not staged'}
    $places=@(foreach($id in $party){
        $body=$s.Actors.Where({$_.Id -eq $id},'First')[0]
        $visible=$foes.Where({[ObservationRules]::CanSee($s,$id,$_)})
        if($visible.Count -ne 6){throw "$id lacks sight of the camp"}
        [ordered]@{actor=$id;x=$body.X;y=$body.Y;directSight=$visible.Count}
    })
    # The chosen target is the visible opponent next to the Thief. The Soldier
    # branch can pick that same opponent only through its own actual line of sight.
    $target='camp.deep-dwarf.03'
    $declaration=$g.session.Options($actor).Where({
        $intent=$_.CampfireOpening.Intent
        $_.Kind -eq 'DeclareCampfireOpening' -and $_.Target -eq $target -and $intent.Target -eq $target -and
        (($actor -eq $soldier -and $intent.Kind -eq 'SniperShot') -or
        ($actor -eq $thief -and $intent.Kind -eq 'AttackMeleeWeapon' -and $intent.Combat.WeaponAbility -eq 'Dexterity' -and
            $intent.Combat.Knockout -eq 'OrdinaryOutcome'))
    },'First')[0]
    if(!$declaration){throw "No targeted declaration offered to $actor"}
    Submit-Scout $g $declaration
    $event=$g.s.SourceApproach.Initiative
    $opening=$g.s.SourceApproach.Opening
    if($event.Revision -ne $g.s.Revision -or $event.SurprisedActors.Count -ne 6 -or
        $opening.Status -ne 'Pending' -or $opening.Intent.Target -ne $target -or
        (Get-ScoutWeapon $g.s).LoadedBoltLots.Count -ne 10 -or $g.s.MeleeAttacks.Length -or $g.s.RangedAttacks.Length){
        throw 'Expected a pending attack with target retained and no free shots or strikes'
    }
    $hide=$s.ObservationActions.Where({$_.ActorId -eq $thief -and $_.Kind -eq 'Hide' -and $_.Revision -gt $s.SourceApproach.BeginRevision},'Last')[0]
    $observers=@($s.ObservationHideResults | Where-Object {$_.AttemptId -eq $hide.Id} | Sort-Object ObserverId | Select-Object ObserverId,HiddenEstablished)
    if(!$hide -or $observers.Count -ne 6 -or $observers.Where({!$_.HiddenEstablished}).Count -or
        $foes.Where({$_ -notin $observers.ObserverId}).Count){throw 'Expected a post-entry Hide against each defender'}
    $g.setup=[ordered]@{places=$places;observers=$observers;hideRevision=$hide.Revision;attempts=$s.ObservationHideResults.Length
        hidden=$s.ObservationHideResults.Where({$_.HiddenEstablished}).Count
        walkSteps=$g.walk;dwarfAwarenessBefore=$s.SourceApproach.Awareness.Where({$foes.Contains($_.ObserverId)}).Count
        declaration=$g.s.Revision;target=$target;actor=$actor;kind="$($opening.Intent.Kind)";surprised=@($event.SurprisedActors)}
    Save-ScoutCheckpoint $g 'pending'
}

function Get-ScoutChoice($s,$actor,$offers){
    # Manual Soldier choice on the first turn after the Thief's opening.
    # Use the same legal option list as the HUD. Leave the party guide intact.
    if($CommanderVolley -and $actor -eq $soldier -and $s.Encounter.Round -eq 1 -and
        $s.SourceApproach.Opening.Status -eq 'Executed' -and $s.SourceApproach.Opening.Intent.Actor -eq $thief){
        $mark=$offers.Where({$_.Kind -eq 'TacticalAssessment' -and $_.Target -eq $foes[2] -and $_.Combat.WeaponId -eq $paladin},'First')[0]
        if($mark){return $mark}
        $volley=$offers.Where({$_.Kind -eq 'SuppressionFire' -and $_.SuppressionFire.TargetIds.Count -eq 3},'First')[0]
        if($volley){return $volley}
    }
    $automatic=[CampfirePartyGuide]::CombatAction($s,$actor,$offers)
    if($automatic){return $automatic}
    $opening=$s.SourceApproach.Opening
    if($opening.Status -eq 'Pending' -and $opening.Intent.Actor -eq $actor){
        return $offers.Where({$_.Id -eq $opening.Intent.Id -and $_.Target -eq $opening.Intent.Target},'First')[0]
    }
}

function Invoke-ScoutFight($g,[switch]$StopAfterOpening){
    while(![CampfireSourceSession]::IsBattleFinished($g.s)){
        $s=$g.s
        if($CheckHistoryLimit -and $s.Revision -eq 697){return}
        if($s.SourceApproach.Phase -eq 'InitiativeChoice'){
            Submit-Scout $g ($g.session.Options($paladin).Where({$_.Kind -eq 'ResolveCampfireInitiativeTie'},'First')[0])
        }elseif([CampfireSourceSession]::HasAutomaticDecision($s)){
            Submit-Scout $g $null -Enemy
        }else{
            $actor=$s.Encounter.CurrentActor
            if([CampfireSourceSession]::HasPendingResponse($s)){
                foreach($member in $party){
                    if($g.session.Options($member).Where({[CampfirePartyGuide]::Response($_)},'First').Count){$actor=$member;break}
                }
            }
            $opts=$g.session.Options($actor)
            $action=Get-ScoutChoice $s $actor $opts
            if(!$action){throw "No action for $actor in $($opts.Kind|Sort-Object -Unique)"}
            Submit-Scout $g $action
        }
        if($s.SourceApproach.Opening.Status -eq 'Pending' -and $g.s.SourceApproach.Opening.Status -eq 'Executed'){
            $actual=[CommandHistory]::Read($g.s.Receipts[-1])
            if($actual.Id -cne $s.SourceApproach.Opening.Intent.Id -or $s.Encounter.CurrentActor -ne $actual.Actor -or
                $actual.Target -ne $g.setup.target){throw 'Opening was not resolved on its real turn'}
            $g.setup.backstab=[SourceMeleeClassRules]::ResolvedBackstab($s,$g.s)
            if($actual.Kind -eq 'AttackMeleeWeapon'){
                $attack=$g.s.MeleeAttacks.Where({$_.Revision -eq $g.s.Revision},'First')[0].Attack
                $g.setup.roll=$attack | Select-Object First,Second,Selected,Modifier,ArmorClass,Hit
            }
            $g.setup.execution=$g.s.Revision
            $g.setup.order=@($s.Encounter.Order)
            $g.setup.remainingBolts=(Get-ScoutWeapon $g.s).LoadedBoltLots.Count
            Save-ScoutCheckpoint $g 'executed'
            if($StopAfterOpening){return}
        }
    }
}
function Assert-ScoutHistoryLimit($session,[byte[]]$bytes){
    $s=$session.Capture()
    $actor=$s.Encounter.CurrentActor
    if($s.Revision -ne 697 -or $s.Encounter.Round -ne 26 -or $s.Encounter.TurnOrdinal -ne 253 -or
        $s.Encounter.StartRevisions.Count -ne [CombatHistoryCapacity]::For($s).TurnsBeforeExit -or
        $actor -ne 'camp.deep-dwarf.05' -or !$session.HistoryLimitReached){throw 'Expected the observed encounter history limit'}
    if([CampfireSourceSession]::IsBattleFinished($s) -or $session.BattleOutcome -match 'Victory|Defeat' -or
        $s.Lives.Where({$party.Contains($_.ActorId) -and $_.Hp -gt 0}).Count -or
        $s.Lives.Where({$party.Contains($_.ActorId) -and !$_.Dead}).Count -ne 3 -or
        $s.Lives.Where({$foes.Contains($_.ActorId) -and !$_.Dead}).Count -ne 2){throw 'Expected both sides alive and the party downed'}
    if($session.Options($actor).Count -ne 0 -or $null -ne $session.StepEnemy() -or
        !$session.HistoryLimitReached -or ![Linq.Enumerable]::SequenceEqual[byte]($bytes,$session.Save())){
        throw 'The blocked turn offered an action or changed state'
    }
}
function Invoke-Scouted([string]$name,$baseline,[byte[]]$stage){
    $session=if($stage){[CampfireSourceSession]::new(1,$stage)}
        elseif($Commander){[CampfireSourceSession]::new(1,$null,$false,$false,$true,$true,$false,$true,$true,$true,$true,$true,$true)}
        elseif($Protective){[CampfireSourceSession]::new(1,$null,$false,$false,$true,$true,$false,$true,$true,$true,$true,$true)}
        elseif($Guardian){[CampfireSourceSession]::new(1,$null,$false,$false,$true,$true,$false,$true,$true,$true,$true)}
        else{[CampfireSourceSession]::new(1,$null,$false,$false,$true,$true,$false,$true,$true,$Feint.IsPresent)}
    $g=@{session=$session;s=$session.Capture();baseline=$baseline;saves=[ordered]@{}
        lines=[Collections.Generic.List[string]]::new();incoming=[ordered]@{}
        attacks=[Collections.Generic.List[object]]::new()
        sneak=[Collections.Generic.List[long]]::new();healing=[Collections.Generic.List[object]]::new()
        reloads=[Collections.Generic.List[int]]::new();guarded=0;sword=0;strikes=0;shots=0;walk=0}
    foreach($hero in $party){$g.incoming[$hero]=0}
    $g.trace=[IO.StreamWriter]::new((Join-Path $out "$name.tsv"),$false)
    $g.trace.AutoFlush=$true
    try{
        $g.trace.WriteLine("revision`tround`tactor`tkind`ttarget`tx`ty`thp`tprincipal`tcommandId`tfingerprint`trng")
        if($stage){
            if(![Linq.Enumerable]::SequenceEqual[byte]($stage,$session.Save())){throw 'Changed staging bytes'}
            $g.walk=$g.s.Receipts.Where({[CommandHistory]::Read($_).Kind -eq 'BeginWorldStep'}).Count
            Start-ScoutAmbush $g $soldier
            Invoke-ScoutFight $g -StopAfterOpening
            if($g.shots -ne 1 -or $g.setup.remainingBolts -ne 9){throw 'Expected exactly one opening shot'}
        }else{
            Enter-ScoutCamp $g
            $g.stage=$g.session.Save()
            Start-ScoutAmbush $g $thief
            Invoke-ScoutFight $g
        }
        $g.bytes=$g.session.Save()
        if($baseline -and ($baseline.lines.Count -ne $g.lines.Count -or ![Linq.Enumerable]::SequenceEqual[byte]($baseline.bytes,$g.bytes))){
            throw 'Canonical terminal bytes or receipt count diverged'
        }
        $g.report=[ordered]@{
            seed=1;content=$g.s.ContentFingerprint;setup=$g.setup;checkpoints=$g.saves
            outcome=$g.session.BattleOutcome;revisions=$g.s.Revision;round=$g.s.Encounter.Round
            guardedSwordAndShieldTurns=$g.guarded;swordAndShieldAttacks=$g.sword;enemyAttacks=$g.incoming
            clericHealing=$g.healing;thiefStrikes=$g.strikes;sneakRevisions=$g.sneak;sniperShots=$g.shots;reloads=$g.reloads
            party=@($g.s.Lives|Where-Object {$_.ActorId -in $party}|Select-Object ActorId,Hp,Dead)
            stateSha256=Get-ScoutHash $g.bytes}
        if($Feint -or $Guardian){
            if(![CampfireFeintProfile]::IsSelected($g.s)){throw 'Unexpected encounter profile'}
            $g.report.feints=@($g.s.SourceFeints|Select-Object Revision,TurnOrdinal,TargetId,Ability,Modifier,Dc,Natural,Success)
            if(!$stage -and !$g.report.feints.Count){throw 'No actual Feint'}
        }
        if($Guardian){
            if($Commander -and ![CampfireCommanderProfile]::IsSelected($g.s)){throw 'Unexpected Commander profile'}
            if(![CampfireGuardianProfile]::IsSelected($g.s)){throw 'Unexpected Guardian profile'}
            $g.report.frontLine=$FrontLine.IsPresent
            $g.report.presence=$g.presence
            $g.report.challenge=$g.challenge
            $g.report.incomingMelee=$g.attacks
            if($Protective){
                if(![CampfireProtectiveProfile]::IsSelected($g.s)){throw 'Unexpected Protective profile'}
                $g.report.protection=$g.protection
            }
        }
        if($CheckHistoryLimit){
            Assert-ScoutHistoryLimit $g.session $g.bytes
            $restored=[CampfireSourceSession]::new(1,$g.bytes)
            $roundtrip=$restored.Save()
            $hash=Get-ScoutHash $roundtrip
            if(![Linq.Enumerable]::SequenceEqual[byte]($g.bytes,$roundtrip) -or $hash -cne $g.report.stateSha256 -or
                $restored.BattleOutcome -cne $g.report.outcome){throw 'History limit restore diverged'}
            Assert-ScoutHistoryLimit $restored $g.bytes
            $stream=[IO.File]::Open($capacitySave,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write)
            try{$stream.Write($g.bytes,0,$g.bytes.Length)}finally{$stream.Dispose()}
            if((Get-FileHash -LiteralPath $capacitySave).Hash -cne $hash){throw 'Capacity artifact hash differs'}
            $g.report.historyLimit=[ordered]@{reached=$g.session.HistoryLimitReached;actor=$g.s.Encounter.CurrentActor
                turnOrdinal=$g.s.Encounter.TurnOrdinal;starts=$g.s.Encounter.StartRevisions.Count
                finished=[CampfireSourceSession]::IsBattleFinished($g.s);options=0;stepChangedState=$false
                restoredRevision=$restored.Capture().Revision;restoredLimitReached=$restored.HistoryLimitReached
                restoredSha256=$hash;save='capacity.ddsave'}
        }
        $g.report|ConvertTo-Json -Depth 8|Set-Content -LiteralPath (Join-Path $out "$name.json")
        return $g
    }catch{throw "$name at r$($g.s.Revision), line $($_.InvocationInfo.ScriptLineNumber): $($_.Exception.Message)"}
    finally{$g.trace.Dispose()}
}
if($CheckHistoryLimit){
    $capacity=Invoke-Scouted 'capacity' $null $null
    $capacity.report|ConvertTo-Json -Depth 8
    return
}
$primary=Invoke-Scouted 'fresh' $null $null
if($CommanderVolley){
    if($primary.s.TacticalAssessments.Count -ne 1 -or $primary.s.SuppressionFireVolleys.Count -ne 1){throw 'Missing manual Soldier choices'}
    $replay=Invoke-Scouted 'replay' $primary $null
    $primary.report.assessment=$primary.s.TacticalAssessments[0].Status.ToString()
    $primary.report.volley=$primary.s.SuppressionFireVolleys[0]
    $primary.report.replayMatchesReceiptsAndState=$true
    $primary.report.traceSha256=(Get-FileHash -LiteralPath (Join-Path $out 'fresh.tsv')).Hash
    $primary.report|ConvertTo-Json -Depth 8|Tee-Object -FilePath (Join-Path $out 'summary.json')
    return
}
# Retain the exposed Guardian and adjacent Protective defeats independently
# from the earlier baseline victory. No selection or retry based on RNG.
$expected=if($FrontLine -or $Protective){'Defeat'}else{'Victory'}
if($primary.report.outcome -ne $expected){throw "Expected $expected, actual result $($primary.report.outcome)"}
if(!$primary.report.guardedSwordAndShieldTurns -or !$primary.report.swordAndShieldAttacks -or !$primary.report.enemyAttacks[$paladin] -or
    !$primary.report.clericHealing.Where({$_.target -eq $paladin -or (($Feint -or $Guardian) -and $_.target -eq $thief)}).Count -or
    !$primary.report.sneakRevisions.Count -or
    !$primary.report.sniperShots){throw 'Missing class role evidence'}
if($Protective){
    if(!$primary.protection.accepted -or !$primary.protection.declined -or
        !$primary.protection.accepted.critical -or $primary.protection.accepted.incoming -ne 24 -or
        $primary.protection.accepted.target -ne $thief -or !$primary.presence -or !$primary.challenge -or
        !$primary.attacks.Where({$_.target -eq $paladin -and $_.ac -eq 21}).Count -or
        !$primary.healing.Where({$_.target -eq $paladin -and $_.kind -eq 'UseDivineInvocation' -and $_.hp -eq 3}).Count -or
        !$primary.healing.Where({$_.target -eq $paladin -and $_.kind -eq 'UseHealingRite'}).Count){
        throw 'Missing AC, critical Interpose or Cleric support evidence'
    }
}elseif($Guardian){
    if(!$primary.presence -or !$primary.challenge -or $primary.challenge.saveSucceeded -or
        !$primary.attacks.Where({$_.target -eq $thief -and $_.temporaryAbsorbed -eq 2}).Count -or
        !$primary.attacks.Where({$_.target -eq $thief -and $_.challengePenalty -and $_.second -gt 0 -and !$_.hit}).Count){
        throw 'Missing protection from Presence or a failed Challenge save'
    }
    if($FrontLine){
        if(!$primary.attacks.Where({$_.target -eq $paladin -and $_.hpLost -gt 0 -and $_.ac -eq 20}).Count -or
            !$primary.attacks.Where({$_.target -eq $thief -and $_.challengePenalty -and !$_.hit -and
                $_.first+$_.modifier -ge $_.ac -and $_.second+$_.modifier -lt $_.ac}).Count -or
            !$primary.healing.Where({$_.target -eq $paladin -and $_.kind -eq 'UseDivineInvocation'}).Count -or
            !$primary.healing.Where({$_.target -eq $paladin -and $_.kind -eq 'UseHealingRite'}).Count){
            throw 'Expected actual Paladin damage, an ally protected by disadvantage, and both Cleric heals'
        }
    }elseif($primary.report.party.Where({$_.Hp -le 0}).Count){throw 'Expected all four standing in the baseline victory'}
}
$branch=Invoke-Scouted 'soldier' $null $primary.stage
$replay=Invoke-Scouted 'replay' $primary $null
$primary.report.soldierBranch=$branch.report.setup
$primary.report.replayMatchesReceiptsAndState=$true
$primary.report.traceSha256=(Get-FileHash -LiteralPath (Join-Path $out 'fresh.tsv')).Hash
$primary.report|ConvertTo-Json -Depth 8|Tee-Object -FilePath (Join-Path $out 'summary.json')
