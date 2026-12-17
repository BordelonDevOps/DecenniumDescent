# Run in PowerShell 7 against the compiled TEST_ONLY source profile. No player or save slot is opened.
using namespace Decennium.Foundation
using namespace Decennium.Foundation.Laboratory
param(
    [Parameter(Mandatory)][string]$CompiledRun,
    [Parameter(Mandatory)][string]$OutputDirectory,
    [switch]$AdaptiveThief
)
$ErrorActionPreference='Stop'
$build=(Resolve-Path -LiteralPath $CompiledRun).Path
$out=[IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($OutputDirectory)).FullName
foreach($part in 'Core','Persistence','LabModel'){
    Add-Type -Path (Join-Path $build "Decennium.Foundation.$part.dll")
}
$paladin,$cleric,$soldier,$thief=[CampfireSourceScenario]::Party
$foes=[CampfireSourceScenario]::Enemies
function Get-PincerDigest([byte[]]$Bytes){
    [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($Bytes))
}

# Only current legal offers can become inputs. Plan the approach against the authored wall,
# not against enemy locations. Declare an untargeted shot and bind it only after initiative.
$steps=@(
    @($thief,0,1),@($thief,-1,0),@($thief,-1,0),@($thief,-1,0),
    @($soldier,1,0),@($soldier,1,0),@($soldier,1,0),@($soldier,1,0),
    @($cleric,0,1),@($cleric,1,0),@($cleric,1,0),
    @($paladin,0,1),@($paladin,1,0),@($paladin,1,0)
)
function Get-PincerAction($s,$actor,$offers){
    if($actor -eq $soldier -and ![CampfireSourceSession]::HasPendingResponse($s)){
        $stance=$offers.Where({$_.Kind -eq 'SelectCombatStance' -and $_.Combat.Stance -eq [int][CombatStance]::Focused},'First')[0]
        if($stance){return $stance}
        $shots=$offers.Where({$_.Kind -eq 'SniperShot' -and [ObservationRules]::CanSee($s,$soldier,$_.Target)})
        $shot=$shots | Sort-Object { $id=$_.Target; $s.Lives.Where({$_.ActorId -eq $id},'First')[0].Hp } | Select-Object -First 1
        if($shot){return $shot}
        if($s.SourceApproach.Opening.Status -eq 'Pending'){
            return $offers.Where({$_.Kind -eq 'TacticalStep' -and $_.X -eq 8 -and $_.Y -eq 2},'First')[0]
        }
    }
    if($actor -eq $thief){
        $guard=$offers.Where({$_.Kind -eq 'SelectCombatStance' -and $_.Combat.Stance -eq [int][CombatStance]::Guarded},'First')[0]
        # On the alternate run, let the regular role guide choose stance after the two-turn hold.
        if($guard -and (!$AdaptiveThief -or $s.Encounter.Round -le 2)){return $guard}
        if($s.Encounter.Round -le 2 -and !$offers.Where({$_.Kind -eq 'AttackMeleeWeapon'},'First').Count){
            $body=$s.Actors.Where({$_.Id -eq $thief},'First')[0]
            if($body.X -eq 1 -and $body.Y -eq 4){return $offers.Where({$_.Kind -eq 'EndRegularTurn'},'First')[0]}
        }
    }
    return [CampfirePartyGuide]::CombatAction($s,$actor,$offers)
}

function Invoke-Pincer([string]$Name,$Baseline){
    $session=[CampfireSourceSession]::new(1,$null,$false,$false,$true,$true,$false,$true)
    $s=$session.Capture()
    $trace=[IO.StreamWriter]::new((Join-Path $out "$Name.tsv"),$false)
    $trace.AutoFlush=$true
    $sequence=[Collections.Generic.List[string]]::new()
    $walk=0
    $bow=$s.RepeatingCrossbows.Where({$_.OwnerId -eq $soldier},'First')[0]
    $reserve=($s.AmmunitionLots.Where({$_.OwnerId -eq $soldier}) | Measure-Object AvailableQuantity -Sum).Sum
    if(![CampfireTenShotProfile]::IsSelected($s) -or $s.Revision -ne 0 -or $bow.GripHands -ne 2 -or
        $bow.LoadedBoltLots.Count -ne 10 -or $reserve -ne 20 -or $s.PortableEquipment.Where({
            $_.OwnerId -eq $soldier -and $_.ProfileId -eq 'armor-and-shields.shield'}).Count){
        throw 'Expected a fresh two-handed ten-shot Soldier with 20 reserve bolts and no shield'
    }
    $entry=$null
    $staged=$null
    $opening=$null
    $round=0
    $reloads=[Collections.Generic.List[int]]::new()
    $saves=[Collections.Generic.List[object]]::new()
    $snipes=0
    $melee=0
    $idle=0
    $sneak=[Collections.Generic.List[long]]::new()
    try{
        $trace.WriteLine("revision`tactor`tkind`ttarget`tx`ty`tround`thp`tprincipal`tcommandId`tfingerprint`trng")
        while(![CampfireSourceSession]::IsBattleFinished($s)){
            if($s.Revision -ge 990){throw 'No finish within command budget'}
            $cmd=$null
            $npc=$false
            if($s.SourceApproach.Phase -eq 'InitiativeChoice'){
                $cmd=$session.Options($paladin).Where({$_.Kind -eq 'ResolveCampfireInitiativeTie'},'First')[0]
            }elseif(!$s.Encounter){
                $pending=$s.SourceApproach.PendingActivity
                if($pending -or $s.WorldTraversals.Length){
                    $actor=if($pending){$pending.Command.Actor}else{$s.WorldTraversals[0].ActorId}
                    $cmd=$session.Options($actor).Where({$_.Kind -eq 'AdvanceClock'},'First')[0]
                }else{
                    $actor=[CampfirePartyGuide]::PreparationActor($s,$true)
                    if($actor){
                        $cmd=[CampfirePartyGuide]::PreparationAction($s,$actor,[Command[]]$session.Options($actor),$true)
                    }elseif($s.SourceApproach.Phase -eq 'SecuredPreparation'){
                        $cmd=$session.Options($thief).Where({$_.Kind -eq 'BeginCampfireApproach'},'First')[0]
                    }elseif($walk -lt $steps.Count){
                        $actor,$dx,$dy=$steps[$walk++]
                        $cmd=$session.Options($actor).Where({$_.Kind -eq 'BeginWorldStep' -and $_.X -eq $dx -and $_.Y -eq $dy -and $_.Target -eq 'walk'},'First')[0]
                    }else{
                        $cmd=$session.Options($soldier).Where({$_.Kind -eq 'DeclareCampfireOpening' -and $_.CampfireOpening.Intent.Kind -eq 'SniperShot' -and !$_.Target},'First')[0]
                    }
                }
            }elseif([CampfireSourceSession]::HasAutomaticDecision($s)){
                $npc=$true
            }else{
                $actor=$s.Encounter.CurrentActor
                if([CampfireSourceSession]::HasPendingResponse($s)){
                    foreach($member in [CampfireSourceScenario]::Party){
                        if($session.Options($member).Where({[CampfirePartyGuide]::Response($_)},'First').Count){$actor=$member;break}
                    }
                }
                $offers=$session.Options($actor)
                $cmd=Get-PincerAction $s $actor $offers
                if(!$cmd){throw "No action for $actor from $($offers.Kind | Sort-Object -Unique)"}
            }
            if(!$npc){
                if(!$cmd -or !$session.Options($cmd.Actor).Contains($cmd)){throw 'No current offered command'}
                if($foes.Contains($cmd.Target) -and ![ObservationRules]::CanSee($s,$cmd.Actor,$cmd.Target)){throw 'Target not visible to acting character'}
            }
            $result=if($npc){$session.StepEnemy()}else{$session.SubmitPlayer($cmd)}
            if(!$result -or $result.Outcome -ne 'Committed'){throw "Submit failed $($result.Code)"}
            $after=$session.Capture()
            $receipt=$after.Receipts[-1]
            if($after.Revision -ne $s.Revision+1 -or $receipt.Revision -ne $after.Revision){throw 'Expected exactly one receipt'}
            $actual=[CommandHistory]::Read($receipt)
            if(!$npc -and $actual.Id -cne $cmd.Id){throw 'Command did not match receipt'}
            if($npc -and ($receipt.Principal -ne 'camp.enemies' -or !$foes.Contains($actual.Actor))){throw 'Wrong enemy owner'}
            if(!$npc -and $actual.Fingerprint -cne $cmd.Fingerprint){throw 'Published command differs from offer'}
            # Post-commit evidence. No enemy awareness, HP deltas or RNG enter the input selection above.
            if($s.Encounter){$round=$s.Encounter.Round}
            if($actual.Kind -eq 'BeginCampfireApproach'){$entry=$after.Revision}
            if($actual.Kind -eq 'DeclareCampfireOpening'){
                $staged=[ordered]@{
                    entered=$entry;hideAttempts=@($s.SourceApproach.Activities | Where-Object {
                        $_.Command.Actor -eq $thief -and $_.Command.Kind -eq 'Hide' -and $_.Revision -gt $entry
                    } | Select-Object Revision,@{n='status';e={"$($_.Status)"}})
                    hideResults=$s.ObservationHideResults.Length;hiddenEstablished=$s.ObservationHideResults.Where({$_.HiddenEstablished}).Count
                    positions=@($s.Actors | Where-Object {$_.Id -in [CampfireSourceScenario]::Party} | Select-Object Id,X,Y)
                    walkSteps=$walk;enemyAwarenessBefore=$s.SourceApproach.Awareness.Where({$foes.Contains($_.ObserverId)}).Count
                    declaration=$after.Revision;target=$actual.Target;initiative=$after.SourceApproach.Initiative.Revision
                    surprised=@($after.SourceApproach.SurprisedActors);intent="$($actual.CampfireOpening.Intent.Kind)"
                }
                if(!$entry -or !$staged.hideAttempts.Count -or $walk -ne $steps.Count -or $staged.enemyAwarenessBefore -or
                    $staged.initiative -ne $after.Revision -or $staged.target -or $staged.surprised.Count -ne 6){
                    throw 'Expected two staged flanks and one untargeted declaration before detection'
                }
            }
            if($actual.Kind -eq 'ReloadRepeatingCrossbow' -and $actual.Actor -eq $soldier){
                if($actual.Ranged.Amount -notin (1..5)){throw 'Reload beyond the five-bolt limit'}
                $reloads.Add($actual.Ranged.Amount)
            }
            foreach($hit in $after.MeleeAttacks){
                if($hit.AttackerId -eq $thief -and $hit.ResolvedRevision -eq $after.Revision -and
                    $hit.Damage.Provenance -and $hit.Damage.Provenance.AppliedFeatureIds.Contains('thief.engine.sneak-attack')){
                    $sneak.Add($after.Revision)
                }
            }
            $effect=@(foreach($l in $after.Lives){
                $prior=$s.Lives.Where({$_.ActorId -eq $l.ActorId},'First')[0]
                if($l.Hp -ne $prior.Hp -or $l.Dead -ne $prior.Dead){"$($l.ActorId) $($prior.Hp)>$($l.Hp) dead=$($l.Dead)"}
            })
            # Snapshot restore can canonicalize actor order. Render simultaneous effects in stable ID order.
            [Array]::Sort($effect, [StringComparer]::Ordinal)
            $body=$after.Actors.Where({$_.Id -eq $actual.Actor},'First')[0]
            $line=@($after.Revision,$actual.Actor,$actual.Kind,$actual.Target,$body.X,$body.Y,$s.Encounter.Round,($effect -join ', '),$receipt.Principal,$receipt.Id,$receipt.Fingerprint,$after.RandomState) -join "`t"
            $trace.WriteLine($line)
            if($null -ne $Baseline -and $Baseline.Sequence[$sequence.Count] -cne $line){throw 'Replay diverged'}
            $sequence.Add($line)
            if($actual.Kind -eq 'EndRegularTurn'){$idle++}elseif($actual.Kind -notin 'SelectCombatStance','SelectMercyBeneficiaries'){$idle=0}
            if($idle -ge 20){throw 'Twenty idle turns'}
            if($actual.Actor -eq $soldier -and $actual.Kind -eq 'SniperShot'){$snipes++}
            if($actual.Actor -eq $thief -and $actual.Kind -eq 'AttackMeleeWeapon'){$melee++}
            if($actual.Kind -eq 'SniperShot' -and $snipes -eq 1){
                $opening=[ordered]@{revision=$after.Revision;round=$round;target=$actual.Target;visible=[ObservationRules]::CanSee($s,$soldier,$actual.Target)
                    x=$body.X;y=$body.Y;status="$($after.SourceApproach.Opening.Status)"}
                if(!$opening.visible -or $opening.status -ne 'Executed'){throw 'Opening did not execute on a visible target'}
            }
            $s=$after
            # The baseline plays without interruption. The second fresh run compares its
            # checkpoint bytes, reconstructs the session and continues with new options.
            if($actual.Kind -eq 'DeclareCampfireOpening' -or ($actual.Kind -eq 'SniperShot' -and $snipes -eq 1)){
                $save=$session.Save()
                $hash=Get-PincerDigest $save
                if($null -ne $Baseline){
                    if($Baseline.saves[$saves.Count].sha256 -cne $hash){throw 'Save checkpoint divergence'}
                    $session=[CampfireSourceSession]::new(1,$save)
                    if(![Linq.Enumerable]::SequenceEqual[byte]($save,$session.Save())){throw 'Restore changed canonical bytes'}
                    $s=$session.Capture()
                }
                $saves.Add([ordered]@{revision=$s.Revision;sha256=$hash;restored=($null -ne $Baseline)})
            }
        }
        if(!$opening -or !$staged -or !$snipes -or !$melee -or $saves.Count -ne 2){throw 'Incomplete pincer evidence'}
        $bytes=$session.Save()
        if($null -ne $Baseline -and ($Baseline.sequence.Count -ne $sequence.Count -or
            ![Linq.Enumerable]::SequenceEqual[byte]($Baseline.bytes,$bytes))){throw 'Terminal save or receipt count differs'}
        return [pscustomobject]@{
            sequence=$sequence;bytes=$bytes;saves=$saves
            evidence=[ordered]@{outcome=$session.BattleOutcome;seed=1;adaptiveThief=$AdaptiveThief.IsPresent;content=$s.ContentFingerprint;rounds=$round;revisions=$s.Revision
                staged=$staged;opening=$opening;sniperShots=$snipes;reloadAmounts=$reloads;thiefStrikes=$melee;sneakAttackRevisions=$sneak
                party=@($s.Lives | Where-Object {$_.ActorId -in [CampfireSourceScenario]::Party}|Select-Object ActorId,Hp,Dead)
                terminalSha256=Get-PincerDigest $bytes}
        }
    }catch{
        throw "$Name r$($s.Revision), line $($_.InvocationInfo.ScriptLineNumber) $($_.Exception.Message)"
    }finally{$trace.Dispose()}
}
$first=Invoke-Pincer 'fresh' $null
$first.evidence | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $out 'fresh.json')
if($first.evidence.outcome -ne 'Victory'){throw "Actual result: $($first.evidence.outcome)"}
$second=Invoke-Pincer 'replay' $first
$first.evidence.restored=$second.saves
$first.evidence.matchedReceiptsAndTerminalBytes=$true
$first.evidence.traceSha256=(Get-FileHash -LiteralPath (Join-Path $out 'fresh.tsv')).Hash
$first.evidence | ConvertTo-Json -Depth 8 | Tee-Object -FilePath (Join-Path $out 'summary.json')
