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
        private static void AddCampfirePincerCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_pincer_ambush",()=>{
                const string thief=CampfireSourceRosterContent.Thief,soldier=CampfireSourceRosterContent.Soldier;
                var foes=CampfireSourceScenario.Enemies;
                string target=foes[2];
                TestOnlySharedWorldPolicy policy=null;
                Simulation sim=null;
                uint seed=0;
                Command Find(string actor,CommandKind kind,Func<Command,bool> match=null)
                {
                    var grant=kind==CommandKind.AdvanceClock?CampfireSourceScenario.ApproachClockAuthority():
                        foes.Contains(actor)?CampfireSourceScenario.EnemyAuthority():CampfireSourceScenario.PlayerAuthority();
                    var found=policy.DiscoverCommands(sim.Capture(),grant,actor)
                        .FirstOrDefault(c=>c.Kind==kind&&(match==null||match(c))&&sim.QueryCommand(grant,c).Admissible);
                    Require(found!=null,"Missing "+kind+" for "+actor+" at seed "+seed+" r"+sim.Capture().Revision);
                    return found;
                }
                void Play(Command c)
                {
                    var result=sim.Execute(EntryGrant(c),c);
                    Require(result.Outcome==Outcome.Committed,c.Kind+" seed "+seed+" r"+c.ExpectedRevision+" failed "+result.Code);
                }
                void Walk(string actor,string steps)
                {
                    foreach(char step in steps){
                        int dx=step=='E'?1:step=='W'?-1:0,dy=step=='N'?1:step=='S'?-1:0;
                        Play(Find(actor,CommandKind.BeginWorldStep,c=>c.Target=="walk"&&c.X==dx&&c.Y==dy));
                        while(sim.Capture().WorldTraversals.Length!=0)Play(Find(actor,CommandKind.AdvanceClock));
                    }
                }
                bool Strike(Command c)=>c.Kind==CommandKind.AttackMeleeWeapon&&c.Target==target
                    &&c.Combat.WeaponAbility==CharacterAbility.Dexterity
                    &&c.Combat.Knockout==AttackKnockoutMode.OrdinaryOutcome
                    &&c.Combat.PressInstruction==PressHitInstruction.KeepExisting;
                void Guard(string actor)=>Play(Find(actor,CommandKind.SelectCombatStance,c=>c.Combat.Stance==(int)CombatStance.Guarded));
                CampfireSourceSession Strict(string checkpoint)
                {
                    var bytes=Bytes(sim);
                    var restored=new CampfireSourceSession(seed:seed,saved:bytes,fullReplay:true,pincer:true);
                    Require(bytes.SequenceEqual(restored.Save()),"Strict restore changed "+checkpoint+" at seed "+seed);
                    EntrySave(sim,Path.Combine(directory,"pincer-"+checkpoint+"-seed"+seed+".ddsave"));
                    return restored;
                }
                void Stage(uint random,string first,bool hidden=true,bool flank=false,bool legacy=false)
                {
                    seed=random;
                    policy=legacy?CampfireSourceScenario.CreateCommanderPolicy(seed):CampfireSourceScenario.CreatePincerPolicy(seed);
                    sim=new Simulation(policy,policy.Initial(),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                    Play(Find(thief,CommandKind.BeginCampfireApproach));
                    Play(Find(thief,CommandKind.AdvanceClock));
                    Play(Find(thief,CommandKind.Hide));
                    Play(Find(thief,CommandKind.AdvanceClock));
                    Require(sim.Capture().ObservationHideResults.Single(x=>x.ObserverId==target).HiddenEstablished==hidden,
                        "Unexpected Hide result for seed "+seed);
                    Walk(thief,"NWWWNNNNNNEEEES"); // west gap to 5,8
                    if(flank)Walk(soldier,"EEEEEENNN"); // east gap to 9,5
                    var declaration=Find(thief,CommandKind.DeclareCampfireOpening,c=>Strike(c.CampfireOpening.Intent));
                    var staged=seed==14&&!legacy?Strict("before-declaration"):null;
                    Play(declaration);
                    if(staged!=null){
                        Require(staged.SubmitPlayer(declaration).Outcome==Outcome.Committed&&Bytes(sim).SequenceEqual(staged.Save()),
                            "Restored declaration changed initiative or intent.");
                        Strict("after-declaration");
                    }
                    var state=sim.Capture();
                    Require(state.Encounter?.CurrentActor==first&&state.SourceApproach.Opening.Status==SourceOpeningIntentStatus.Pending
                        &&state.MeleeAttacks.Length==0&&ObservationRules.CanSee(state,target,thief)
                        &&!ObservationRules.HiddenTo(state,target,thief),"Wrong initiative or retained invisibility at seed "+seed);
                    Guard(first);
                }
                void Pass(string actor)
                {
                    Play(Find(actor,CommandKind.EndRegularTurn));
                    Guard(thief);
                }
                void Resolve(bool advantage,bool replay=false,bool discard=false,bool? firstHit=null)
                {
                    var before=sim.Capture();
                    var attack=Find(thief,CommandKind.AttackMeleeWeapon,c=>Strike(c)&&(discard||c.Id==before.SourceApproach.Opening.Intent.Id));
                    if(replay&&advantage)RejectUnchanged(sim,CampfireSourceScenario.PlayerAuthority(),
                        new Command(attack.Id,thief,attack.ExpectedRevision,attack.Kind,foes[0],combat:attack.Combat),"OpeningTargetChanged");
                    var restored=replay?Strict(advantage?"before-attack":"legacy-before-attack"):null;
                    Play(attack);
                    var after=sim.Capture();
                    var strike=after.MeleeAttacks.Single(x=>x.Revision==after.Revision);
                    var roll=strike.Attack;
                    Require((roll.Second!=0)==advantage&&(!advantage||roll.Selected==Math.Max(roll.First,roll.Second))
                        &&after.WorldIntervals.Single(x=>x.ActorId==thief).ActionSpent
                        &&after.SourceApproach.Opening.Status==(discard?SourceOpeningIntentStatus.Invalidated:SourceOpeningIntentStatus.Executed),
                        "Wrong opening advantage, cost or intent at seed "+seed+" r"+before.Revision);
                    bool backstab=advantage&&roll.Hit;
                    var group=strike.Damage.Provenance?.Groups.SingleOrDefault(g=>g.SourceId=="thief.engine.sneak-attack");
                    Require(SourceMeleeClassRules.ResolvedBackstab(before,after)==backstab&&(group!=null)==backstab
                        &&(!backstab||group.DieSides==6&&group.BaseDiceCount==2&&group.RolledDice.Count==(roll.Critical?4:2)),
                        "Backstab feedback diverged from earned Sneak damage at seed "+seed);
                    if(firstHit.HasValue){
                        Require(before.Encounter.TurnOrdinal==0&&roll.Hit==firstHit.Value&&after.SourceApproach.Opening.ResolvedRevision==after.Revision,
                            "Expected a consumed first-overall opening at seed "+seed);
                        ApproachDuplicate(sim,attack);
                        Strict(roll.Hit?"first-hit":"first-miss");
                    }
                    if(!replay)return;
                    Require(before.Encounter.TurnOrdinal>0&&roll.Hit&&restored.SubmitPlayer(attack).Outcome==Outcome.Committed
                        &&Bytes(sim).SequenceEqual(restored.Save()),"Late strike failed to hit or diverged on strict replay.");
                    ApproachDuplicate(sim,attack);
                    EntrySave(sim,Path.Combine(directory,(advantage?"pincer-backstab":"commander-ordinary")+"-seed"+seed+".ddsave"));
                    if(advantage){
                        Strict("consumed");
                        // Surprise prevents voluntary defender movement. Isolate
                        // the displacement guard in a detached read only. Keep
                        // the defender in reach and return to the identical cell.
                        long rev=before.Revision;
                        before.TacticalMoves=new[]{
                            new TacticalMoveRecord("test.out",rev-1,rev-1,0,target,6,8,6,7,TacticalMoveKind.Ordinary,
                                TacticalMoveStatus.Completed,Array.Empty<string>(),costPaid:5),
                            new TacticalMoveRecord("test.back",rev,rev,1,target,6,7,6,8,TacticalMoveKind.Ordinary,
                                TacticalMoveStatus.Completed,Array.Empty<string>(),costPaid:5)};
                        Require(!SourceMeleeClassRules.ResolvedBackstab(before,after),
                            "A displaced defender retained the special opening after returning to its post.");
                    }
                }
                void Restore(byte[] checkpoint)
                {
                    sim=new Simulation(policy,new SnapshotCodec().Decode(checkpoint),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                    Require(checkpoint.SequenceEqual(Bytes(sim)),"Pincer checkpoint changed during restore.");
                }

                // Same Hide, stance and turn order. Restoring an older profile with
                // the new selector must still resolve a single ordinary d20.
                Stage(14,soldier,legacy:true);Pass(soldier);Resolve(false,replay:true);
                Stage(19,thief);Resolve(true,firstHit:true);
                Stage(1,thief);Resolve(true,firstHit:false);
                Stage(14,soldier);Pass(soldier);
                var ready=Bytes(sim);
                Resolve(true,replay:true);
                Restore(ready);
                Play(Find(thief,CommandKind.TacticalStep,c=>c.X==5&&c.Y==7));
                Resolve(false);
                Restore(ready);
                Play(Find(thief,CommandKind.DiscardCampfireOpening));
                Strict("cancelled");
                Resolve(false,discard:true);
                Stage(9,thief,hidden:false);Resolve(false);
                Stage(43,target);Pass(target);
                Require(sim.Capture().SourceApproach.Entry.Actors.Single(x=>x.ActorId==target).FirstEndRevision>0,
                    "Expected the intended defender's surprise to have expired.");
                Resolve(false);

                // The same ambush branches through an unrelated shot, a committed
                // miss against the chosen defender, and a saved area attack.
                Stage(816,soldier,flank:true);
                var flank=Bytes(sim);
                var shot=Find(soldier,CommandKind.AttackRepeatingCrossbow,c=>c.Target==target);
                Require(flank.SequenceEqual(Bytes(sim)),"Inspecting a shot changed the pending ambush.");
                Play(Find(soldier,CommandKind.AttackRepeatingCrossbow,c=>c.Target==foes[0]));
                Pass(soldier);Resolve(true);
                Restore(flank);
                Play(shot);
                Require(!sim.Capture().RangedAttacks.Single().Attack.Hit,"Expected a committed miss at the marked defender.");
                Pass(soldier);Resolve(false);
                Restore(flank);
                Play(Find(soldier,CommandKind.SuppressionFire,c=>c.SuppressionFire.TargetIds.SequenceEqual(new[]{target})));
                Require(sim.Capture().SuppressionFireVolleys.Single().Targets.Single().SaveSucceeded,
                    "Expected the marked defender to save against Suppression Fire.");
                Pass(soldier);Resolve(false);
            });
        }
    }
}
#endif
