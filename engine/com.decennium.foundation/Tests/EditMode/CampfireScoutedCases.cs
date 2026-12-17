#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void AddCampfireScoutedCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_scouted_staging",()=>{
                var policy=CampfireSourceScenario.CreateScoutedPolicy();
                var sim=new Simulation(policy,policy.Initial(),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                var player=CampfireSourceScenario.PlayerAuthority();
                var clock=CampfireSourceScenario.ApproachClockAuthority();
                var foes=CampfireSourceScenario.Enemies;
                const string thief=CampfireSourceRosterContent.Thief,paladin=CampfireSourceRosterContent.Paladin;
                const string cleric=CampfireSourceRosterContent.Cleric,soldier=ApproachSoldier;
                void Quiet(Snapshot state) {
                    Require(CampfireScoutedProfile.Staging(state)&&state.Encounter==null&&state.SourceApproach.Initiative==null
                        &&!state.SourceApproach.Awareness.Any(x=>foes.Contains(x.ObserverId))
                        &&!state.ObserverKnowledge.Any(x=>foes.Contains(x.ObserverId)&&CampfireSourceScenario.Party.Contains(x.TargetId)
                            &&(x.HasLastKnownLocation||x.CurrentLocationKnown||x.Evidence!=ObservationEvidenceKind.None)),
                        "An approach command disclosed a hero or rolled initiative at revision "+state.Revision);
                }
                Command Find(string actor,CommandKind kind,Func<Command,bool> choose=null) {
                    var grant=kind==CommandKind.AdvanceClock?clock:foes.Contains(actor)?CampfireSourceScenario.EnemyAuthority():player;
                    return policy.DiscoverCommands(sim.Capture(),grant,actor)
                        .FirstOrDefault(c=>c.Kind==kind&&(choose==null||choose(c))&&sim.QueryCommand(grant,c).Admissible);
                }
                void Play(Command c,bool staging=true) {
                    Require(c!=null,"Missing admitted command at revision "+sim.Capture().Revision);
                    var result=sim.Execute(EntryGrant(c),c);
                    Require(result.Outcome==Outcome.Committed,c.Kind+" at "+c.ExpectedRevision+": "+result.Code);
                    if(staging)Quiet(sim.Capture());
                }
                void Tick(string actor)=>Play(Find(actor,CommandKind.AdvanceClock));
                void Walk(string actor,int x,int y) {
                    for(int guard=0;guard<30;guard++) {
                        var state=sim.Capture();var body=state.Actors.Single(a=>a.Id==actor);
                        if(state.WorldTraversals.Length!=0){Tick(actor);continue;}
                        if(body.X==x&&body.Y==y)return;
                        Require(body.X==x||body.Y==y,"Expected a straight approach segment.");
                        int dx=Math.Sign(x-body.X),dy=Math.Sign(y-body.Y);
                        var step=Find(actor,CommandKind.BeginWorldStep,c=>c.X==dx&&c.Y==dy);
                        Require(step!=null,"Missing approach step from "+actor+" at "+body.X+","+body.Y);
                        Play(step);
                    }
                    throw new Exception("Scouted traversal failed to reach "+actor+" at "+x+","+y);
                }
                void Checkpoint(string name) {
                    var bytes=Bytes(sim);EntrySave(sim,Path.Combine(directory,name+".ddsave"));
                    var reload=new CampfireSourceSession(saved:bytes,fullReplay:true);
                    Require(bytes.SequenceEqual(reload.Save()),"Strict restore changed "+name);
                }
                var start=sim.Capture();Quiet(start);
                Require(start.Revision==0&&start.SourceApproach.Phase==CampfireApproachPhase.SecuredPreparation
                    &&foes.All(id=>CampfireScoutedProfile.Scouted(start,id))&&!CampfireScoutedProfile.Scouted(start,soldier)
                    &&!start.ObserverKnowledge.Any(x=>foes.Contains(x.ObserverId)||foes.Contains(x.TargetId))
                    &&Bytes(sim).SequenceEqual(new CampfireSourceSession(scouted:true).Save())
                    &&ApproachCrossbow(start).LoadedBoltLots.Count==10&&ApproachReserve(start)==20,
                    "Fresh scouting changed the inherited ten-shot loadout.");
                var prior=new CampfireSourceSession(tenShot:true);var old=prior.Save();
                Require(!CampfireScoutedProfile.Staging(prior.Capture())
                    &&old.SequenceEqual(new CampfireSourceSession(saved:old,scouted:true).Save()),
                    "The earlier ten-shot encounter was implicitly upgraded.");
                Play(Find(thief,CommandKind.BeginCampfireApproach));
                var behindWall=sim.Capture();
                Require(!ObservationRules.CanSee(behindWall,soldier,foes[1])
                    &&Find(soldier,CommandKind.DeclareCampfireOpening,c=>c.CampfireOpening.Intent.Kind==CommandKind.SniperShot
                        &&c.CampfireOpening.Intent.Target==foes[1])==null,
                    "Scouting bypassed the south wall for a direct Sniper Shot.");
                var blocked=new Command("scout.test.blocked.shot",soldier,behindWall.Revision,CommandKind.SniperShot,foes[1],
                    ranged:new RangedRequest("camp.test.turn",CampfireSourceRosterContent.SoldierWeaponId));
                RejectUnchanged(sim,player,new Command("scout.test.blocked",soldier,behindWall.Revision,CommandKind.DeclareCampfireOpening,
                    foes[1],campfireOpening:new CampfireOpeningRequest(blocked)),"OpeningTargetUnavailable");

                // Earn an actual Hide at the Thief's Start. The other three stage
                // without Hide, independently demonstrating the encounter rule.
                void Hide(bool expected) {
                    Tick(thief);Play(Find(thief,CommandKind.Hide));
                    var pending=sim.Capture().SourceApproach.PendingActivity;
                    Require(pending?.ActionPaid==true&&pending.DueAt==pending.StartedAt.AddSeconds(6),
                        "Hide did not pay the ordinary Action and duration.");
                    Tick(thief);var state=sim.Capture();
                    Require(state.RuleClock==pending.DueAt&&state.ObservationActions.Any(x=>x.ActorId==thief
                        &&x.Outcome==ObservationActionOutcome.HideAttempted)&&state.ObservationHideResults.Length==6
                        &&state.ObservationHideResults.All(x=>x.HiddenEstablished==expected)
                        &&foes.All(id=>ObservationRules.HiddenTo(state,id,thief)==expected),
                        "The actual Hide attempt did not produce the expected six observer results.");
                }
                Hide(true);

                // West approach through x=1. The eastern pair use openings at x=9 and x=10.
                void StageThief() {Walk(thief,4,3);Walk(thief,1,3);Walk(thief,1,9);Walk(thief,5,9);Walk(thief,5,8);}
                StageThief();
                Walk(paladin,1,1);Walk(paladin,1,10);Walk(paladin,6,10);Walk(paladin,6,9);
                Walk(cleric,10,1);Walk(cleric,10,6);
                Walk(soldier,9,2);Walk(soldier,9,3);
                var staged=sim.Capture();
                Require(ObservationRules.CanSee(staged,soldier,foes[1])&&!ObservationRules.CanSee(staged,foes[1],soldier)
                    &&!ObservationRules.LocationKnown(staged,foes[1],soldier)&&ObservationRules.HiddenTo(staged,foes[2],thief)
                    &&staged.SourceApproach.Draws.Count==0&&staged.RangedAttacks.Length==0&&staged.MeleeAttacks.Length==0,
                    "Flanking revealed a companion, attacked, or rolled initiative without an opener.");
                var adjacent=Find(thief,CommandKind.DeclareCampfireOpening,c=>c.CampfireOpening.Intent.Kind==CommandKind.AttackMeleeWeapon
                    &&c.CampfireOpening.Intent.Target==foes[2]);
                Require(adjacent!=null,"Staged Thief has no targeted opening against the adjacent dwarf.");
                var distant=Find(thief,CommandKind.DeclareCampfireOpening,c=>c.CampfireOpening.Intent.Kind==CommandKind.AttackMeleeWeapon
                    &&c.CampfireOpening.Intent.Target=="").CampfireOpening;
                var outOfReach=distant.Rebind(staged.Revision,distant.Intent.Combat.TurnId,foes[3]);
                Require(ObservationRules.CanSee(staged,thief,foes[3]),"Expected a visible enemy beyond melee reach.");
                RejectUnchanged(sim,player,new Command("scout.test.distant",thief,staged.Revision,CommandKind.DeclareCampfireOpening,
                    foes[3],campfireOpening:new CampfireOpeningRequest(outOfReach)),"OpeningTargetUnavailable");
                Tick(soldier);RejectUnchanged(sim,player,adjacent,"StaleRevision");
                var opening=Find(soldier,CommandKind.DeclareCampfireOpening,c=>c.CampfireOpening.Intent.Kind==CommandKind.SniperShot
                    &&c.CampfireOpening.Intent.Target==foes[1]);
                Require(opening!=null,"No targeted opening against the visible eastern dwarf.");
                RejectUnchanged(sim,CampfireSourceScenario.EnemyAuthority(),opening,"InventoryNotAuthorized");
                RejectUnchanged(sim,player,new Command("scout.test.mismatch",soldier,opening.ExpectedRevision,
                    CommandKind.DeclareCampfireOpening,foes[0],campfireOpening:opening.CampfireOpening),"OpeningIdentityMismatch");
                Checkpoint("scouted-both-flanks");
                var continuation=new CampfireSourceSession(saved:Bytes(sim));
                Play(opening,false);var rolled=sim.Capture();
                Require(continuation.SubmitPlayer(opening).Outcome==Outcome.Committed&&Bytes(sim).SequenceEqual(continuation.Save()),
                    "Restored opening did not roll the same initiative.");
                Require(!CampfireScoutedProfile.Staging(rolled)&&!foes.Any(id=>CampfireScoutedProfile.Scouted(rolled,id))
                    &&rolled.SourceApproach.Initiative?.CommandId==opening.Id
                    &&rolled.SourceApproach.Draws.Count==10&&rolled.SourceApproach.SurprisedActors.Count==6
                    &&foes.All(x=>rolled.SourceApproach.SurprisedActors.Contains(x))
                    &&rolled.SourceApproach.Opening?.Status==SourceOpeningIntentStatus.Pending
                    &&rolled.RangedAttacks.Length==0&&ApproachCrossbow(rolled).LoadedBoltLots.Count==10
                    &&ObservationRules.CanSee(rolled,foes[1],soldier)&&ObservationRules.LocationKnown(rolled,foes[1],soldier),
                    "Opening did not resume sight, retain surprise or defer the actual attack to its legal turn.");
                ApproachDuplicate(sim,opening);
                if(rolled.SourceApproach.Phase==CampfireApproachPhase.InitiativeChoice)
                    Play(Find(soldier,CommandKind.ResolveCampfireInitiativeTie),false);
                for(int n=0;n<10;n++) {
                    var state=sim.Capture();string actor=state.Encounter.CurrentActor;
                    if(state.MercyPending!=null)Play(Find(paladin,CommandKind.SelectMercyBeneficiaries,
                        c=>c.MercySelection.BeneficiaryIds.Count==0),false);
                    var stance=Find(actor,CommandKind.SelectCombatStance,c=>c.Combat.Stance==(int)CombatStance.Guarded);
                    if(stance!=null)Play(stance,false);
                    if(actor==soldier)break;
                    if(foes.Contains(actor))Require(Find(actor,CommandKind.TacticalStep)==null&&Find(actor,CommandKind.AttackCreatureFeature)==null,
                        "A surprised dwarf could move or attack before its first End.");
                    Play(Find(actor,CommandKind.EndRegularTurn),false);
                }
                var shot=Find(soldier,CommandKind.SniperShot,c=>c.Id==opening.CampfireOpening.Intent.Id&&c.Target==foes[1]);
                Require(shot!=null,"The declared Soldier shot was not offered on the actual turn.");
                RejectUnchanged(sim,player,new Command(shot.Id,soldier,shot.ExpectedRevision,shot.Kind,foes[0],
                    ranged:shot.Ranged),"OpeningTargetChanged");
                Play(shot,false);var after=sim.Capture();
                Require(after.SourceApproach.Opening.Status==SourceOpeningIntentStatus.Executed&&ApproachInterval(after).ActionSpent
                    &&after.RangedAttacks.Single().TargetId==foes[1]&&ApproachCrossbow(after).LoadedBoltLots.Count==9,
                    "The bound Sniper Shot did not execute exactly once on the Soldier's actual turn.");
                Checkpoint("scouted-opening-executed");
                var independent=CampfireSourceScenario.CreateScoutedPolicy();
                var replay=new Simulation(independent,independent.Initial(),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                foreach(var receipt in after.Receipts) {
                    var c=CommandHistory.Read(receipt);
                    Require(replay.Execute(EntryGrant(c),c).Outcome==Outcome.Committed,"Failed replay of "+c.Id);
                }
                Require(Bytes(sim).SequenceEqual(Bytes(replay)),"Independent receipt replay changed the canonical scouted encounter.");

                // Seed 53 naturally fails Hide and ties party initiative. A failed
                // roll grants no Hidden but does not prematurely start this scene.
                policy=CampfireSourceScenario.CreateScoutedPolicy(53);
                sim=new Simulation(policy,policy.Initial(),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                Play(Find(thief,CommandKind.BeginCampfireApproach));Hide(false);StageThief();
                Require(!ObservationRules.HiddenTo(sim.Capture(),foes[2],thief)
                    &&!ObservationRules.CanSee(sim.Capture(),foes[2],thief),"Staging manufactured Hidden after a failed roll.");
                var strike=Find(thief,CommandKind.DeclareCampfireOpening,c=>c.CampfireOpening.Intent.Kind==CommandKind.AttackMeleeWeapon
                    &&c.CampfireOpening.Intent.Target==foes[2]);
                Play(strike,false);var tie=sim.Capture();
                Require(tie.SourceApproach.Phase==CampfireApproachPhase.InitiativeChoice&&tie.SourceApproach.SurprisedActors.Count==6
                    &&!CampfireScoutedProfile.Staging(tie)&&ObservationRules.CanSee(tie,foes[2],thief)&&tie.Encounter==null
                    &&tie.MeleeAttacks.Length==0,"Failed Hide or a player tie changed surprise, sight or attack timing.");
                EntrySave(sim,Path.Combine(directory,"scouted-failed-hide-tie-seed53.ddsave"));
                var restoredTie=new CampfireSourceSession(seed:53,saved:Bytes(sim),fullReplay:true);
                var choice=Find(thief,CommandKind.ResolveCampfireInitiativeTie);
                Require(Bytes(sim).SequenceEqual(restoredTie.Save()),"Restoring a tie changed the pending choice.");
                Play(choice,false);ApproachDuplicate(sim,choice);
                Require(restoredTie.SubmitPlayer(choice).Outcome==Outcome.Committed&&Bytes(sim).SequenceEqual(restoredTie.Save())
                    &&sim.Capture().RandomState==tie.RandomState&&sim.Capture().SourceApproach.Opening.Status==SourceOpeningIntentStatus.Pending,
                    "Resolving a restored tie changed the opening or rerolled initiative.");
                Require(sim.Capture().Encounter.CurrentActor==paladin&&sim.Capture().MercyPending?.StartCommandId==choice.Id,
                    "The first Paladin turn lost its actual tie-bound Mercy start.");
                Play(Find(paladin,CommandKind.SelectMercyBeneficiaries,c=>c.MercySelection.BeneficiaryIds.Count==0),false);
                Require(Bytes(sim).SequenceEqual(new CampfireSourceSession(seed:53,saved:Bytes(sim),fullReplay:true).Save()),
                    "The first Paladin's Mercy choice did not survive strict restore.");

                // Use only the Thief on the west flank so a nearby ally, an
                // affliction or a flank partner cannot independently grant Sneak.
                bool DexterityStrike(Command c)=>c.Kind==CommandKind.AttackMeleeWeapon&&c.Target==foes[2]
                    &&c.Combat.WeaponAbility==CharacterAbility.Dexterity
                    &&c.Combat.Knockout==AttackKnockoutMode.OrdinaryOutcome&&c.Combat.PressInstruction==PressHitInstruction.KeepExisting;
                void ProveStrike(uint seed,bool hiddenSuccess,bool first,bool move=false,bool discard=false,bool? hit=null) {
                    policy=CampfireSourceScenario.CreateScoutedPolicy(seed);
                    sim=new Simulation(policy,policy.Initial(),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                    Play(Find(thief,CommandKind.BeginCampfireApproach));Hide(hiddenSuccess);StageThief();
                    var declare=Find(thief,CommandKind.DeclareCampfireOpening,c=>DexterityStrike(c.CampfireOpening.Intent));
                    Play(declare,false);
                    var contact=sim.Capture();
                    Require(contact.Encounter!=null&&(contact.Encounter.CurrentActor==thief)==first
                        &&ObservationRules.CanSee(contact,foes[2],thief)&&!ObservationRules.HiddenTo(contact,foes[2],thief)
                        &&contact.MeleeAttacks.Length==0,"Unexpected declaration initiative, attack or visibility for seed "+seed);
                    for(int n=0;n<10;n++){
                        var state=sim.Capture();string actor=state.Encounter.CurrentActor;
                        if(state.MercyPending!=null)Play(Find(paladin,CommandKind.SelectMercyBeneficiaries,
                            c=>c.MercySelection.BeneficiaryIds.Count==0),false);
                        var stance=Find(actor,CommandKind.SelectCombatStance,c=>c.Combat.Stance==(int)CombatStance.Guarded);
                        if(stance!=null)Play(stance,false);
                        if(actor==thief)break;
                        Play(Find(actor,CommandKind.EndRegularTurn),false);
                    }
                    if(move)Play(Find(thief,CommandKind.TacticalStep,c=>c.X==5&&c.Y==7),false);
                    if(discard)Play(Find(thief,CommandKind.DiscardCampfireOpening),false);
                    var before=sim.Capture();
                    var attack=Find(thief,CommandKind.AttackMeleeWeapon,c=>DexterityStrike(c)
                        &&(discard||c.Id==declare.CampfireOpening.Intent.Id));
                    var saved=new CampfireSourceSession(seed:seed,saved:Bytes(sim),fullReplay:true);
                    Play(attack,false);var result=sim.Capture();
                    var actual=result.MeleeAttacks.Single();var roll=actual.Attack;
                    bool qualified=hiddenSuccess&&first&&!move&&!discard;
                    Require((roll.Second!=0)==qualified&&(!qualified||roll.Selected==Math.Max(roll.First,roll.Second))
                        &&(!hit.HasValue||roll.Hit==hit.Value),"Wrong ambush advantage or hit result at seed "+seed);
                    var provenance=actual.Damage.Provenance;
                    var sneak=provenance?.Groups.SingleOrDefault(g=>g.SourceId=="thief.engine.sneak-attack");
                    bool backstab=qualified&&roll.Hit;
                    Require((sneak!=null)==backstab&&SourceMeleeClassRules.ResolvedBackstab(before,result)==backstab
                        &&(!backstab||sneak.DieSides==6&&sneak.BaseDiceCount==2&&sneak.RolledDice.Count==(roll.Critical?4:2)
                            &&provenance.IgnoredFlatReduction==1&&provenance.AppliedFeatureIds.Contains("thief.base.sneak-attack")),
                        "Backstab feedback or actual Sneak damage provenance diverged at seed "+seed);
                    Require(result.WorldIntervals.Single(x=>x.ActorId==thief).ActionSpent
                        &&result.SourceApproach.Opening.Status==(discard?SourceOpeningIntentStatus.Invalidated:SourceOpeningIntentStatus.Executed)
                        &&saved.SubmitPlayer(attack).Outcome==Outcome.Committed&&Bytes(sim).SequenceEqual(saved.Save()),
                        "The strike did not pay, settle the intent or continue exactly after restore.");
                    ApproachDuplicate(sim,attack);
                    if(qualified)EntrySave(sim,Path.Combine(directory,"scouted-backstab-"+(roll.Hit?"hit":"miss")+"-seed"+seed+".ddsave"));
                }
                ProveStrike(19,true,true,hit:true);
                ProveStrike(1,true,true,hit:false);
                ProveStrike(9,false,true);
                ProveStrike(14,true,false);
                ProveStrike(19,true,true,move:true);
                ProveStrike(19,true,true,discard:true);
            });
        }
    }
}
#endif
