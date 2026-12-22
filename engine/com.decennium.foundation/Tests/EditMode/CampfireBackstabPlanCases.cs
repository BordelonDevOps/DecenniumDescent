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
        private static void AddCampfireBackstabPlanCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_independent_backstab",()=>{
                const string thief=CampfireSourceRosterContent.Thief,soldier=CampfireSourceRosterContent.Soldier;
                string target=CampfireSourceScenario.Enemies[2];
                TestOnlySharedWorldPolicy policy=null;
                Simulation sim=null;
                void Start(uint seed,string actor,bool legacy=false)
                {
                    policy=legacy?CampfireSourceScenario.CreateEquippedTouchPolicy(seed):CampfireSourceScenario.CreateCoordinatedPolicy(seed);
                    sim=new Simulation(policy,policy.Initial(),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                    Play(Find(actor,CommandKind.BeginCampfireApproach));
                }
                Command Find(string actor,CommandKind kind,Func<Command,bool> matches=null)
                {
                    var grant=kind==CommandKind.AdvanceClock?CampfireSourceScenario.ApproachClockAuthority()
                        :CampfireSourceScenario.Enemies.Contains(actor)?CampfireSourceScenario.EnemyAuthority():CampfireSourceScenario.PlayerAuthority();
                    var c=policy.DiscoverCommands(sim.Capture(),grant,actor)
                        .FirstOrDefault(x=>x.Kind==kind&&(matches==null||matches(x))&&sim.QueryCommand(grant,x).Admissible);
                    Require(c!=null,"Missing "+kind+" for "+actor+" at r"+sim.Capture().Revision);
                    return c;
                }
                void Play(Command c)
                {
                    var result=sim.Execute(EntryGrant(c),c);
                    Require(result.Outcome==Outcome.Committed,c.Kind+" at r"+c.ExpectedRevision+" failed "+result.Code);
                }
                void Walk(string actor,string steps)
                {
                    foreach(var d in steps){
                        int dx=d=='W'?-1:d=='E'?1:0,dy=d=='N'?1:d=='S'?-1:0;
                        Play(Find(actor,CommandKind.BeginWorldStep,c=>c.Target=="walk"&&c.X==dx&&c.Y==dy));
                        while(sim.Capture().WorldTraversals.Length!=0)Play(Find(actor,CommandKind.AdvanceClock));
                    }
                }
                void Restore(byte[] checkpoint)=>sim=new Simulation(policy,new SnapshotCodec().Decode(checkpoint),
                    ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                void Guard(string actor)=>Play(Find(actor,CommandKind.SelectCombatStance,c=>c.Combat.Stance==(int)CombatStance.Guarded));
                void PassToThief(string actor){Play(Find(actor,CommandKind.EndRegularTurn));Guard(thief);}
                void Stage(uint seed,bool flank=false,bool legacy=false)
                {
                    Start(seed,thief,legacy);
                    Play(Find(thief,CommandKind.AdvanceClock));Play(Find(thief,CommandKind.Hide));
                    Play(Find(thief,CommandKind.AdvanceClock));
                    Walk(thief,"NWWWNNNNNNEEEES");
                    if(flank)Walk(soldier,"EEEEEENNN");
                }

                Command Prepare()
                {
                    var c=Find(thief,CommandKind.PrepareBackstab,x=>x.Target==target
                        &&x.CampfireOpening.Intent.Combat.WeaponAbility==CharacterAbility.Dexterity
                        &&x.CampfireOpening.Intent.Combat.Knockout==AttackKnockoutMode.OrdinaryOutcome
                        &&x.CampfireOpening.Intent.Combat.PressInstruction==PressHitInstruction.KeepExisting);
                    Play(c);
                    var bytes=Bytes(sim);
                    Require(sim.Execute(EntryGrant(c),c).Outcome==Outcome.Duplicate&&bytes.SequenceEqual(Bytes(sim)),"Duplicate plan mutated state.");
                    return c;
                }
                void Engage(string foe)
                {
                    Play(Find(soldier,CommandKind.DeclareCampfireOpening,c=>c.Target==foe
                        &&c.CampfireOpening.Intent.Kind==CommandKind.AttackRepeatingCrossbow));
                }
                void Strike(uint seed,bool earned)
                {
                    var source=Bytes(sim);
                    var session=new CampfireSourceSession(seed:seed,saved:source,fullReplay:true);
                    var before=session.Capture();
                    var choice=session.Options(thief).First(c=>CampfireCoordination.IsPlannedStrike(before,c));
                    Require(session.PreviewAttack(choice)?.Exact==false&&source.SequenceEqual(session.Save()),"Private opening forecast leaked.");
                    Require(session.SubmitPlayer(choice).Outcome==Outcome.Committed,"Independent opening rejected.");
                    var after=session.Capture();
                    var attack=after.MeleeAttacks.Single(x=>x.AttackerId==thief);
                    Require((attack.Attack.Second!=0)==earned,"Hide did not govern earned advantage.");
                    // Pair the same admitted attack with a discarded plan. This
                    // retains legitimate +2 geometry on either branch.
                    var control=new CampfireSourceSession(seed:seed,saved:source,fullReplay:true);
                    var discard=control.Options(thief).Single(c=>c.Kind==CommandKind.CancelPreparedBackstab);
                    Require(control.SubmitPlayer(discard).Outcome==Outcome.Committed,"Unable to discard.");
                    var plain=control.Options(thief).First(c=>c.Kind==choice.Kind&&c.Target==choice.Target
                        &&c.Combat.WeaponId==choice.Combat.WeaponId&&c.Combat.WeaponAbility==choice.Combat.WeaponAbility
                        &&c.Combat.PressInstruction==choice.Combat.PressInstruction&&c.Combat.Knockout==choice.Combat.Knockout);
                    Require(control.SubmitPlayer(plain).Outcome==Outcome.Committed&&control.Capture().MeleeAttacks
                        .Single(x=>x.AttackerId==thief).Attack.Modifier==attack.Attack.Modifier,
                        "Independent strike changed the positional bonus.");
                    Require(CampfireCoordination.BackstabPlan(after)==null,"Reused independent plan.");
                    Require(SourceMeleeClassRules.ResolvedBackstab(before,after)==(earned&&attack.Attack.Hit),"Incorrect earned attack record.");
                    Restore(session.Save());
                    Require(Bytes(sim).SequenceEqual(session.Save()),"Restored strike mismatch.");
                }

                Stage(14,true);Prepare();
                var plan=Bytes(sim);Restore(plan);
                Play(Find(thief,CommandKind.CancelPreparedBackstab));Require(CampfireCoordination.BackstabPlan(sim.Capture())==null,"Discard ignored.");
                Restore(plan);Walk(thief,"S");Require(CampfireCoordination.BackstabPlan(sim.Capture())==null,"Retained plan after leaving.");
                Restore(plan);Engage(CampfireSourceScenario.Enemies[0]);Guard(soldier);
                Play(Find(soldier,CommandKind.AttackRepeatingCrossbow));PassToThief(soldier);
                Require(sim.Capture().Encounter.TurnOrdinal>0,"Thief must follow the opening actor.");
                EntrySave(sim,Path.Combine(directory,"independent-before.ddsave"));
                var ready=Bytes(sim);Play(Find(thief,CommandKind.CancelPreparedBackstab));
                Require(CampfireCoordination.BackstabPlan(sim.Capture())==null,"Combat discard ignored.");
                Restore(ready);Strike(14,true);
                EntrySave(sim,Path.Combine(directory,"independent-after.ddsave"));
                Restore(plan);Engage(target);Guard(soldier);
                Play(Find(soldier,CommandKind.AttackRepeatingCrossbow));PassToThief(soldier);
                Require(CampfireCoordination.BackstabPlan(sim.Capture())==null,"Intervening attack left plan active.");
                Stage(9,true);Prepare();Engage(CampfireSourceScenario.Enemies[0]);Guard(thief);Strike(9,false);
            });
        }
    }
}
#endif
