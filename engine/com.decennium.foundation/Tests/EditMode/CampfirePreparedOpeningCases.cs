#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void AddCampfirePreparedOpeningCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_prepared_opening",()=>{
                const string thief=CampfireSourceRosterContent.Thief,soldier=CampfireSourceRosterContent.Soldier,
                    paladin=CampfireSourceRosterContent.Paladin;
                string target=CampfireSourceScenario.Enemies[2];
                var predicate=typeof(CampfireSourceSession).Assembly
                    .GetType("Decennium.Foundation.Laboratory.CampfirePreparedOpening",true)
                    .GetMethod("Qualifies",BindingFlags.Static|BindingFlags.NonPublic);
                bool Eligible(Snapshot state,Command attack)=>(bool)predicate.Invoke(null,new object[]{state,attack});
                TestOnlySharedWorldPolicy policy=null;
                Simulation sim=null;
                void Start(uint seed,string actor,bool legacy=false)
                {
                    policy=legacy?CampfireSourceScenario.CreateEquippedTouchPolicy(seed):CampfireSourceScenario.CreateTacticalPolicy(seed);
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
                void Declare(string actor,CommandKind kind,string foe)
                {
                    var action=Find(actor,CommandKind.DeclareCampfireOpening,c=>c.Target==foe
                        &&c.CampfireOpening.Intent.Kind==kind&&(kind!=CommandKind.AttackMeleeWeapon
                            ||c.CampfireOpening.Intent.Combat.WeaponAbility==(actor==thief?CharacterAbility.Dexterity:CharacterAbility.Strength)
                            &&c.CampfireOpening.Intent.Combat.Knockout==AttackKnockoutMode.OrdinaryOutcome
                            &&c.CampfireOpening.Intent.Combat.PressInstruction==PressHitInstruction.KeepExisting));
                    Require(!Eligible(sim.Capture(),action),"Declaration itself earned an attack.");
                    Play(action);
                }
                Command Inspect(bool expected)
                {
                    var s=sim.Capture();var intent=s.SourceApproach.Opening.Intent;
                    var command=Find(intent.Actor,intent.Kind,c=>c.Id==intent.Id&&c.Target==target);
                    var before=Bytes(sim);
                    Require(Eligible(s,command)==expected&&before.SequenceEqual(new SnapshotCodec().Encode(s)),
                        "Opening result or read purity mismatch for "+intent.Actor+" at r"+s.Revision);
                    return command;
                }

                Stage(14,legacy:true);Declare(thief,CommandKind.AttackMeleeWeapon,target);Guard(soldier);PassToThief(soldier);Inspect(false);
                Stage(14);Declare(thief,CommandKind.AttackMeleeWeapon,target);Guard(soldier);PassToThief(soldier);
                var ready=Bytes(sim);var first=Inspect(true);
                Require(sim.Capture().Encounter.TurnOrdinal>0,"Expected a later first turn.");
                var altered=new Command(first.Id,first.Actor,first.ExpectedRevision,first.Kind,first.Target,
                    combat:new CombatRequest(first.Combat.TurnId,first.Combat.WeaponId,weaponAbility:CharacterAbility.Strength,weaponGripHands:1));
                Require(!Eligible(sim.Capture(),altered)&&!Eligible(sim.Capture(),new Command(first.Id,first.Actor,first.ExpectedRevision,
                    first.Kind,CampfireSourceScenario.Enemies[0],combat:first.Combat)),"Altered weapon choices or target earned the opening.");
                EntrySave(sim,Path.Combine(directory,"prepared-before-strike.ddsave"));
                var strict=new CampfireSourceSession(seed:14,saved:ready,fullReplay:true);
                Play(first);
                Require(!Eligible(sim.Capture(),first)&&strict.SubmitPlayer(first).Outcome==Outcome.Committed
                    &&strict.Save().SequenceEqual(Bytes(sim)),"Repeated or restored opening disagreed.");
                EntrySave(sim,Path.Combine(directory,"prepared-after-strike.ddsave"));
                Restore(ready);Play(Find(thief,CommandKind.TacticalStep,c=>c.X==5&&c.Y==7));Inspect(false);
                Restore(ready);Play(Find(thief,CommandKind.DiscardCampfireOpening));
                Require(!Eligible(sim.Capture(),Find(thief,CommandKind.AttackMeleeWeapon,c=>c.Target==target)),"Discarded intent qualified.");

                // Detached controls isolate otherwise unreachable histories on a
                // surprised stationary defender. No edited state enters simulation.
                Restore(ready);
                var moved=sim.Capture();long rev=moved.Revision;
                moved.TacticalMoves=new[]{
                    new TacticalMoveRecord("test.out",rev-1,rev-1,0,target,6,8,6,7,TacticalMoveKind.Ordinary,
                        TacticalMoveStatus.Completed,Array.Empty<string>(),costPaid:5),
                    new TacticalMoveRecord("test.back",rev,rev,1,target,6,7,6,8,TacticalMoveKind.Ordinary,
                        TacticalMoveStatus.Completed,Array.Empty<string>(),costPaid:5)};
                Require(!Eligible(moved,first),"Target moved away and back.");
                var forced=sim.Capture();
                forced.OverwatchRiderChoices=new[]{new OverwatchRiderChoiceRecord("test.rider","test.offer","test.shot",soldier,target,rev-1)
                    .Resolve(OverwatchRider.Push,rev,fromX:6,fromY:7,toX:6,toY:8,movedFeet:5)};
                Require(!Eligible(forced,first),"Forced displacement retained the opening.");
                var tick=sim.Capture();
                tick.PeriodicRiderEvents=new[]{new PeriodicRiderEventRecord("test.tick",PeriodicRiderEventKind.Tick,
                    PeriodicRiderOutcome.Damage,rev,tick.RuleClock,0,soldier,target,"test.rider","test.source",true,
                    0,0,0,2,2,0,1,2,1)};
                Require(!Eligible(tick,first),"A hostile damage tick did not disturb the defender.");

                Stage(43);Declare(thief,CommandKind.AttackMeleeWeapon,target);Guard(target);PassToThief(target);Inspect(false);
                Stage(9);Declare(thief,CommandKind.AttackMeleeWeapon,target);Guard(thief);
                Require(!sim.Capture().ObservationHideResults.Single(x=>x.ObserverId==target).HiddenEstablished,
                    "Expected a failed Hide control.");
                Play(Inspect(true));
                var failedHide=sim.Capture().MeleeAttacks.Single();
                Require(failedHide.Attack.Second==0&&!failedHide.Damage.Provenance.AppliedFeatureIds.Contains("thief.engine.sneak-attack"),
                    "Preparation fabricated stealth advantage or Sneak Attack.");

                Stage(816,flank:true);var staging=Bytes(sim);
                foreach(var kind in new[]{CommandKind.AttackRepeatingCrossbow,CommandKind.SniperShot}){
                    Restore(staging);Declare(soldier,kind,target);Guard(soldier);Inspect(true);
                }
                Restore(staging);Declare(soldier,CommandKind.AttackRepeatingCrossbow,"");Guard(soldier);Inspect(false);
                Restore(staging);Declare(thief,CommandKind.AttackMeleeWeapon,target);Guard(soldier);
                var earlier=Bytes(sim);
                Play(Find(soldier,CommandKind.AttackRepeatingCrossbow,c=>c.Target==CampfireSourceScenario.Enemies[0]));
                PassToThief(soldier);Inspect(true);
                Restore(earlier);Play(Find(soldier,CommandKind.AttackRepeatingCrossbow,c=>c.Target==target));
                PassToThief(soldier);Inspect(false);
                Restore(earlier);Play(Find(soldier,CommandKind.SuppressionFire,c=>c.SuppressionFire.TargetIds.SequenceEqual(new[]{target})));
                PassToThief(soldier);Inspect(false);

                Start(210,paladin);Walk(paladin,"WWNNNNEEEEEENNN");Play(Find(paladin,CommandKind.AdvanceClock));
                Declare(paladin,CommandKind.AttackMeleeWeapon,target);
                Play(Find(paladin,CommandKind.SelectMercyBeneficiaries,c=>c.MercySelection.BeneficiaryIds.SequenceEqual(new[]{paladin})));
                Guard(paladin);Inspect(true);
                Play(Find(paladin,CommandKind.UseProtectiveStance));Inspect(false);
            });
        }
    }
}
#endif
