# Run in a fresh PowerShell 7 process against already compiled TEST_ONLY assemblies.
using namespace Decennium.Foundation
using namespace Decennium.Foundation.Laboratory
param(
    [Parameter(Mandatory)][string]$CompiledRun,
    [Parameter(Mandatory)][string]$OutputDirectory,
    [string]$BaselineDirectory,
    [switch]$Replay
)
$ErrorActionPreference='Stop'
$build=(Resolve-Path -LiteralPath $CompiledRun).Path
$out=[IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($OutputDirectory)).FullName
foreach($part in 'Core','Persistence','LabModel'){
    Add-Type -Path (Join-Path $build "Decennium.Foundation.$part.dll")
}
$party=[CampfireSourceScenario]::Party
$paladin=[CampfireSourceRosterContent]::Paladin
$thief=[CampfireSourceRosterContent]::Thief
$walk=@($thief,[CampfireSourceRosterContent]::Cleric,[CampfireSourceRosterContent]::Soldier,$paladin)
function Get-PartyDigest([byte[]]$Bytes){
    return [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($Bytes))
}
function Get-SelectorTimings([double[]]$Samples){
    if(!$Samples.Count){throw 'No combat selections'}
    $values=@($Samples | Sort-Object)
    $middle=[int][math]::Floor($values.Count/2)
    $median=if($values.Count%2){$values[$middle]}else{($values[$middle-1]+$values[$middle])/2}
    [ordered]@{
        samples=$values.Count
        medianMs=[math]::Round($median,4)
        p95Ms=$values[[int][math]::Ceiling($values.Count*0.95)-1]
        maxMs=$values[-1]
    }
}

# Counterfactuals stay outside the session. Preserve the choosing actor's known
# locations, direct sight and public target facts, and reuse the same offers.
$refs=@((Get-ChildItem "$PSHOME/ref/*.dll").FullName)
foreach($part in 'Core','Persistence','LabModel'){$refs+=Join-Path $build "Decennium.Foundation.$part.dll"}
Add-Type -ReferencedAssemblies $refs -CompilerOptions '/langversion:9.0','/warnaserror','/nowarn:1701' -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Linq;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
public sealed class PartyIsolationProbe {
    public int PositionPairs, IdentityPairs, RandomPairs;

    static bool Visible(Snapshot s,string actor,string id) =>
        CampfireApproachProfile.IsLocal(s,id) && ObservationRules.CanSee(s,actor,id);

    public int Check(Snapshot state,string actor,IReadOnlyList<Command> offers,Command chosen) {
        var foes=CampfireSourceScenario.Enemies;
        var known=ObservationRules.KnownLocations(state,actor);
        var seen=foes.Where(id=>Visible(state,actor,id)).ToArray();
        bool SameView(Snapshot copy) {
            if(!seen.SequenceEqual(foes.Where(id=>Visible(copy,actor,id)))) return false;
            var other=ObservationRules.KnownLocations(copy,actor);
            if(known.Count!=other.Count) return false;
            for(int i=0;i<known.Count;i++) {
                var a=known[i];var b=other[i];
                if(a.ActorId!=b.ActorId||a.X!=b.X||a.Y!=b.Y||a.Evidence!=b.Evidence||a.EvidenceAt!=b.EvidenceAt)return false;
            }
            foreach(string id in seen) {
                var a=state.Actors.Single(x=>x.Id==id);var b=copy.Actors.Single(x=>x.Id==id);
                if(a.X!=b.X||a.Y!=b.Y||!state.Lives.Single(x=>x.ActorId==id).SameAs(copy.Lives.Single(x=>x.ActorId==id)))return false;
            }
            return true;
        }
        void Compare(Snapshot copy,string field) {
            if(!SameView(copy))throw new Exception(field+" changed observation at "+state.Revision);
            if(!object.ReferenceEquals(chosen,CampfirePartyGuide.CombatAction(copy,actor,offers)))
                throw new Exception(field+" changed "+actor+" choice at "+state.Revision);
        }

        var random=state.Copy();
        random.RandomState=state.RandomState==uint.MaxValue?1u:state.RandomState+1u;
        Compare(random,"RNG");RandomPairs++;

        var unseen=state.Lives.Where(l=>foes.Contains(l.ActorId)&&!seen.Contains(l.ActorId)&&!l.Dead&&l.Hp>0).ToArray();
        if(unseen.Length==0)return 0;
        var hp=state.Copy();
        if(object.ReferenceEquals(hp.Lives,state.Lives))throw new Exception("Aliased life array");
        int changes=0;
        foreach(var l in unseen) {
            long alternate=l.Hp>1?1:l.MaximumHp;
            if(l.Hp==alternate)continue;
            hp.Lives[Array.IndexOf(state.Lives,l)]=new ActorLifeRecord(l.ActorId,l.MaximumHp,alternate,l.TemporaryHp,
                l.LinkedInjuries,l.Stable,l.Dead,l.UsesDeathSaves,l.DeathSuccesses,l.DeathFailures,l.StableUntil,l.LastDeathTurn,l.Prone,l.HeldItems);
            changes++;
        }
        if(changes>0)Compare(hp,"Unseen HP");

        // Exclude seen, known and traversing opponents from the spatial variants.
        var hidden=unseen.Select(l=>l.ActorId).Where(id=>!known.Any(k=>k.ActorId==id)
            &&CampfireApproachProfile.IsLocal(state,id)&&!state.WorldTraversals.Any(t=>t.ActorId==id)).ToArray();
        if(hidden.Length==0)return changes;
        ActorState Detached(Snapshot copy,string id) {
            var body=copy.Actors.Single(x=>x.Id==id);
            if(object.ReferenceEquals(body,state.Actors.Single(x=>x.Id==id)))throw new Exception("Aliased actor");
            return body;
        }
        bool MoveOne(){
            var move=state.Copy();
            foreach(var id in hidden) {
                var body=Detached(move,id);int oldX=body.X,oldY=body.Y;
                for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++) {
                    int x=oldX+dx,y=oldY+dy;
                    if(dx==0&&dy==0||!CampfireApproachProfile.SupportsAnchor(x,y)
                        ||CampfireHazardProfile.IsCell(state,x,y)||state.Actors.Any(a=>a.X==x&&a.Y==y))continue;
                    body.X=x;body.Y=y;
                    if(SameView(move)){Compare(move,"Unseen position");return true;}
                    body.X=oldX;body.Y=oldY;
                }
            }
            return false;
        }
        if(MoveOne())PositionPairs++;
        // Permute the two occupants' IDs at fixed hidden locations. Each ID keeps
        // its own life and feature records. Never alter a roster or command.
        for(int i=0;i<hidden.Length;i++)for(int j=i+1;j<hidden.Length;j++){
            var swap=state.Copy();
            var a=Detached(swap,hidden[i]);var b=Detached(swap,hidden[j]);
            if(a.X==b.X&&a.Y==b.Y)continue;
            a.Id=hidden[j];b.Id=hidden[i];
            if(!SameView(swap))continue;
            Compare(swap,"Unseen identity assignment");IdentityPairs++;
            return changes;
        }
        return changes;
    }
}
'@

function Invoke-PartyRun([string]$Name,$Baseline){
    $session=[CampfireSourceSession]::new(1,$null,$false,$false,$true,$true)
    $trace=[IO.StreamWriter]::new((Join-Path $out "$Name.tsv"),$false)
    $trace.AutoFlush=$true
    $sequence=[Collections.Generic.List[string]]::new()
    $probe=[PartyIsolationProbe]::new()
    $timings=[Collections.Generic.List[double]]::new()
    $sneak=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $sneakRevisions=[Collections.Generic.List[long]]::new()
    $timer=[Diagnostics.Stopwatch]::new()
    $hudActions=0
    $quiet=0
    $peakActions=0
    $peakQuiet=0
    $pairs=0
    $hpVariations=0
    $walkIndex=0
    $idle=0
    $hide=$false
    $entry=$false
    $s=$session.Capture()
    try {
        $trace.WriteLine((@('revision','phase','round','owner','actor','kind','target','x','y','options','effect','rng','commandId','fingerprint','changedUnseenHp','hudActions','quietTurns') -join "`t"))
        while(![CampfireSourceSession]::IsBattleFinished($s)){
            if($s.Revision -ge 1150){throw 'Probe exceeded 1150 commands'}
            $actor=$null
            $cmd=$null
            $options=$null
            $enemy=$false
            $changed=0
            $reason='combat'
            if($s.SourceApproach.Phase.ToString() -eq 'InitiativeChoice'){
                $reason='initiative tie'
                $actor=$paladin
                $options=$session.Options($actor)
                $cmd=$options.Where({$_.Kind -eq 'ResolveCampfireInitiativeTie'},'First')[0]
            }elseif($null -eq $s.Encounter){
                $pending=$s.SourceApproach.PendingActivity
                if($pending -or $s.WorldTraversals.Length){
                    $reason='advance'
                    $actor=if($pending){$pending.Command.Actor}else{$s.WorldTraversals[0].ActorId}
                    $options=$session.Options($actor)
                    $cmd=$options.Where({$_.Kind -eq 'AdvanceClock'},'First')[0]
                }else{
                    $actor=[CampfirePartyGuide]::PreparationActor($s,$true)
                    if($actor){
                        $reason='opted-in preparation'
                        $options=$session.Options($actor)
                        $cmd=[CampfirePartyGuide]::PreparationAction($s,$actor,[Command[]]$options,$true)
                        if($cmd.Kind -eq 'Hide' -and $actor -eq $thief -and $entry){$hide=$true}
                    }elseif(!$entry -and $s.SourceApproach.Phase.ToString() -eq 'SecuredPreparation'){
                        $reason='owner enters campsite'
                        $actor=$paladin
                        $options=$session.Options($actor)
                        $cmd=$options.Where({$_.Kind -eq 'BeginCampfireApproach'},'First')[0]
                        $entry=$true
                    }elseif($entry -and $hide -and $s.SourceApproach.Phase.ToString() -eq 'Approach'){
                        $reason='ordered east walk'
                        $actor=$walk[$walkIndex++ % $walk.Length]
                        $options=$session.Options($actor)
                        $cmd=$options.Where({$_.Kind -eq 'BeginWorldStep' -and $_.X -eq 1 -and $_.Y -eq 0},'First')[0]
                    }else{throw "Unexpected noncombat phase $($s.SourceApproach.Phase)"}
                }
            }elseif([CampfireSourceSession]::HasAutomaticDecision($s)){
                $enemy=$true
                $reason='automatic StepEnemy'
                $actor=$s.Encounter.CurrentActor
            }else{
                if([CampfireSourceSession]::HasPendingResponse($s)){
                    $reason='party response'
                    foreach($member in $party){
                        $available=$session.Options($member)
                        if($available.Where({[CampfirePartyGuide]::Response($_)},'First').Count){
                            $actor=$member
                            $options=$available
                            break
                        }
                    }
                    if(!$actor){throw 'No party response offered'}
                }else{
                    $actor=$s.Encounter.CurrentActor
                    $options=$session.Options($actor)
                }
                $timer.Restart()
                $cmd=[CampfirePartyGuide]::CombatAction($s,$actor,$options)
                $timer.Stop()
                $timings.Add($timer.Elapsed.TotalMilliseconds)
                $changed=$probe.Check($s,$actor,$options,$cmd)
                if($changed){$pairs++;$hpVariations+=$changed}
            }
            if(!$enemy -and (!$cmd -or $cmd.Actor -cne $actor -or $cmd.ExpectedRevision -ne $s.Revision -or !$options.Contains($cmd))){
                throw "No exact option for $actor during $reason. Offered $($options.Kind -join ',')"
            }
            # Mirror CampfireAutoParty.TickParty counters for guide dispatches only.
            # Owner input, timed playback and enemy turns do not increment these.
            if($reason -in 'combat','party response','opted-in preparation'){
                if($cmd.Kind -eq 'EndRegularTurn'){
                    $quiet++
                    $hudActions=0
                }else{
                    if($cmd.Kind -ne 'SelectCombatStance'){$quiet=0}
                    $hudActions++
                }
                $peakActions=[math]::Max($peakActions,$hudActions)
                $peakQuiet=[math]::Max($peakQuiet,$quiet)
                if($quiet -gt 4 -or $hudActions -gt 24){throw "HUD guard at $hudActions actions, $quiet quiet turns"}
            }
            $result=if($enemy){$session.StepEnemy()}else{$session.SubmitPlayer($cmd)}
            if(!$result){throw "No progress during $reason on $actor turn"}
            if($result.Outcome -ne 'Committed'){throw "$reason $actor $($cmd.Kind) failed $($result.Code)"}
            $after=$session.Capture()
            if($after.Revision -ne $s.Revision+1){throw 'Expected one committed revision'}
            $receipt=$after.Receipts.Where({$_.Revision -eq $after.Revision},'First')[0]
            if(!$receipt){throw 'Missing committed receipt'}
            $actual=[CommandHistory]::Read($receipt)
            if(!$enemy -and $actual.Id -cne $cmd.Id){throw 'Offered command and receipt disagree'}
            $signature=@($receipt.Revision,$receipt.Principal,$receipt.Id,$receipt.Fingerprint,$after.RandomState) -join "`t"
            if($null -ne $Baseline -and ![string]::Equals($Baseline.Sequence[$sequence.Count],$signature,[StringComparison]::Ordinal)){throw "Replay divergence at $($after.Revision)"}
            $sequence.Add($signature)
            $effects=@(foreach($life in $after.Lives){
                $old=$s.Lives.Where({$_.ActorId -eq $life.ActorId},'First')[0]
                if($life.Hp -ne $old.Hp -or $life.Dead -ne $old.Dead){"$($life.ActorId) $($old.Hp)>$($life.Hp) dead=$($life.Dead)"}
            })
            foreach($pool in $after.ResonancePools){
                $old=$s.ResonancePools.Where({$_.ActorId -eq $pool.ActorId},'First')[0]
                if($old.Current -ne $pool.Current){$effects+="$($pool.ActorId) RP $($old.Current)>$($pool.Current)"}
            }
            foreach($pool in $after.CampfireResources){
                $old=$s.CampfireResources.Where({$_.ActorId -eq $pool.ActorId -and $_.ResourceId -eq $pool.ResourceId},'First')[0]
                if($old.Current -ne $pool.Current){$effects+="$($pool.ResourceId) $($old.Current)>$($pool.Current)"}
            }
            foreach($hit in $after.MeleeAttacks){
                if($hit.AttackerId -eq $thief -and $hit.Damage.Provenance -and
                    $hit.Damage.Provenance.AppliedFeatureIds.Contains('thief.engine.sneak-attack') -and $sneak.Add($hit.Id)){
                    $effects+='thief.engine.sneak-attack'
                    $sneakRevisions.Add($after.Revision)
                }
            }
            if($actual.Kind -eq 'EndRegularTurn'){$idle++}elseif($actual.Kind -ne 'SelectCombatStance' -and $actual.Kind -ne 'SelectMercyBeneficiaries'){$idle=0}
            $trace.WriteLine((@($after.Revision,$after.SourceApproach.Phase,$s.Encounter.Round,$receipt.Principal,$actual.Actor,$actual.Kind,$actual.Target,$actual.X,$actual.Y,$options.Count,($effects -join ', '),$after.RandomState,$receipt.Id,$receipt.Fingerprint,$changed,$hudActions,$quiet) -join "`t"))
            $s=$after
            if($idle -ge 20){throw 'Twenty turns without any action beyond stance or Mercy'}
        }
        if(!$entry -or !$hide -or !$walkIndex){throw 'Missing camp entry, Hide or approach'}
        $bytes=$session.Save()
        if($null -ne $Baseline -and ($Baseline.Sequence.Count -ne $sequence.Count -or ![Linq.Enumerable]::SequenceEqual[byte]($Baseline.Bytes,$bytes))){throw 'Final receipt count or canonical bytes differ'}
        if(!$pairs -or !$probe.PositionPairs -or !$probe.IdentityPairs -or $probe.RandomPairs -ne $timings.Count){
            throw "Incomplete isolation checks. HP $pairs, position $($probe.PositionPairs), identity $($probe.IdentityPairs), RNG $($probe.RandomPairs)"
        }
        $metrics=[ordered]@{
            observedSneakAttacks=$sneak.Count;sneakRevisions=$sneakRevisions.ToArray()
            copiedChoiceComparisons=$pairs;unseenHpChanges=$hpVariations
            positionPairs=$probe.PositionPairs;identityPairs=$probe.IdentityPairs;rngPairs=$probe.RandomPairs
            maxPartyActions=$peakActions;maxQuietTurns=$peakQuiet
            combatAction=Get-SelectorTimings $timings.ToArray()
        }
        return [pscustomobject]@{Sequence=$sequence;Bytes=$bytes;Outcome=$session.BattleOutcome;Digest=(Get-PartyDigest $bytes);Metrics=$metrics}
    }catch{
        $message="$Name stopped at revision $($s.Revision) on line $($_.InvocationInfo.ScriptLineNumber). $($_.Exception.Message)"
        $cap=[CombatHistoryCapacity]::For($s)
        $diag=[ordered]@{
            seed=1;outcome='STOPPED';run=$Name;revision=$s.Revision;message=$message
            maxPartyActions=$peakActions;maxQuietTurns=$peakQuiet;copiedChoiceComparisons=$pairs
            activeActor=$s.Encounter.CurrentActor;phase="$($s.SourceApproach.Phase)"
            turn=$s.Encounter.TurnOrdinal;starts=$s.Encounter.StartRevisions.Count
            turnsBeforeExit=$cap.TurnsBeforeExit;receiptsBeforeExit=$cap.ReceiptsBeforeExit
            lives=@($s.Lives | Select-Object ActorId,Hp,Dead)
        }
        $diag | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $out 'summary.json')
        throw $message
    }finally{$trace.Dispose()}
}
$first=Invoke-PartyRun 'fresh' $null
if($Replay){$second=Invoke-PartyRun 'replay' $first}
$report=[ordered]@{
    seed=1;outcome=$first.Outcome;revisions=$first.Sequence.Count;terminalSha256=$first.Digest
    repeatedAndCompared=$Replay.IsPresent;fresh=$first.Metrics
    timingScope='Headless CombatAction calls only including PowerShell dispatch. Options, differentials, submission and rendering excluded.'
    boundaryScope='Same offered command objects and acting character sight, known locations and visible opponent facts. Separate detached copies vary unseen HP, unseen position, identities at two unseen locations, or RNG only.'
}
if($Replay){$report.replay=$second.Metrics}
if($BaselineDirectory){
    $previous=Get-Content -LiteralPath (Join-Path $BaselineDirectory 'summary.json') -Raw | ConvertFrom-Json
    $prior=(Get-FileHash -LiteralPath (Join-Path $BaselineDirectory 'fresh.tsv')).Hash
    if($previous.terminalSha256 -cne $first.Digest -or $prior -cne (Get-FileHash -LiteralPath (Join-Path $out 'fresh.tsv')).Hash){
        throw 'Retained canonical digest or trace mismatch'
    }
    $report.matchedBaselineTraceSha256=$prior
}
$report | ConvertTo-Json -Depth 5 | Tee-Object -FilePath (Join-Path $out 'summary.json')
