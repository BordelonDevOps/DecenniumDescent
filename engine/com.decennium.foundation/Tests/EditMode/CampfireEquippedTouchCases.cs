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
        private static void AddCampfireEquippedTouchCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_equipped_touch",()=>{
                const string paladin=CampfireSourceRosterContent.Paladin,cleric=CampfireSourceRosterContent.Cleric;
                const uint seed=210;
                var player=CampfireSourceScenario.PlayerAuthority();
                TestOnlySharedWorldPolicy policy=null;
                Simulation sim=null;
                Command Find(CommandKind kind,Func<Command,bool> match=null)
                {
                    var authority=kind==CommandKind.AdvanceClock?CampfireSourceScenario.ApproachClockAuthority():player;
                    var command=policy.DiscoverCommands(sim.Capture(),authority,paladin)
                        .FirstOrDefault(c=>c.Kind==kind&&(match==null||match(c))&&sim.QueryCommand(authority,c).Admissible);
                    Require(command!=null,"Missing "+kind+" at revision "+sim.Capture().Revision);
                    return command;
                }
                void Play(Command c)
                {
                    var result=sim.Execute(EntryGrant(c),c);
                    Require(result.Outcome==Outcome.Committed,c.Kind+" failed at "+c.ExpectedRevision+" with "+result.Code);
                }
                void Equipped(Snapshot s)
                {
                    Require(s.MeleeWeaponReadiness.Any(x=>x.ItemId==paladin+".longsword.1"&&x.Kind==WeaponReadinessKind.Held&&x.GripHands==1)
                        &&s.PortableEquipment.Any(x=>x.Id==paladin+".shield.1"&&x.CustodianId==paladin&&x.Placement==PortablePlacement.Worn)
                        &&s.Lives.Single(x=>x.ActorId==paladin).HeldItems.Contains(paladin+".longsword.1"),
                        "Expected the Paladin to keep the issued sword and worn shield.");
                }
                void Start(bool legacy,bool approachFire)
                {
                    policy=legacy?CampfireSourceScenario.CreatePincerPolicy(seed):CampfireSourceScenario.CreateEquippedTouchPolicy(seed);
                    sim=new Simulation(policy,policy.Initial(),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                    var fresh=sim.Capture();
                    Require(CampfirePincerProfile.IsSelected(fresh)&&CampfireEquippedTouchProfile.IsSelected(fresh)==!legacy
                        &&fresh.WireSchemaVersion==134&&Bytes(sim).SequenceEqual(new CampfireSourceSession(seed:seed,
                            pincer:legacy,equippedTouch:!legacy).Save()),"Unexpected policy or wire version at fresh entry.");
                    Play(Find(CommandKind.BeginCampfireApproach));
                    if(approachFire){
                        // Stage at (7,8). Only an actual tactical step can enter the fire.
                        foreach(char step in "WWNNNNEEEEEENNN"){
                            int dx=step=='W'?-1:step=='E'?1:0,dy=step=='N'?1:0;
                            Play(Find(CommandKind.BeginWorldStep,c=>c.Target=="walk"&&c.X==dx&&c.Y==dy));
                            while(sim.Capture().WorldTraversals.Length!=0)Play(Find(CommandKind.AdvanceClock));
                        }
                        Play(Find(CommandKind.AdvanceClock));
                    }
                    Play(Find(CommandKind.DeclareCampfireOpening,c=>c.CampfireOpening.Intent.Kind==CommandKind.AttackMeleeWeapon
                        &&c.CampfireOpening.Intent.Target==""));
                    Require(sim.Capture().Encounter?.CurrentActor==paladin,"Expected the Paladin to win initiative.");
                    Play(Find(CommandKind.SelectMercyBeneficiaries,c=>c.MercySelection.BeneficiaryIds.SequenceEqual(new[]{paladin})));
                    Play(Find(CommandKind.DiscardCampfireOpening));
                    Play(Find(CommandKind.SelectCombatStance,c=>c.Combat.Stance==(int)CombatStance.Guarded));
                    if(approachFire)Play(Find(CommandKind.TacticalStep,c=>c.X==8&&c.Y==8));
                    Equipped(sim.Capture());
                }
                CampfireSourceSession Strict(string name)
                {
                    var bytes=Bytes(sim);
                    var restored=new CampfireSourceSession(seed:seed,saved:bytes,fullReplay:true,equippedTouch:true);
                    Require(bytes.SequenceEqual(restored.Save()),"Strict restore changed "+name);
                    EntrySave(sim,Path.Combine(directory,name+".ddsave"));
                    return restored;
                }
                void Commit(Command command,string name)
                {
                    var before=sim.Capture();
                    var restored=Strict(name+"-before");
                    CampLayCommit(sim,command,authority:player);
                    var after=sim.Capture();
                    Equipped(after);
                    var interval=after.WorldIntervals.Single(x=>x.ActorId==paladin);
                    var use=after.SourceLayOnHands.Uses.Single();
                    Require(interval.ActionSpent&&interval.Interactions==before.WorldIntervals.Single(x=>x.ActorId==paladin).Interactions
                        &&after.InventoryInteractions==before.InventoryInteractions&&after.Revision==before.Revision+1
                        &&after.RuleClock==before.RuleClock&&after.RandomState==before.RandomState
                        &&after.ResonancePools.Single(x=>x.ActorId==paladin).Current==before.ResonancePools.Single(x=>x.ActorId==paladin).Current
                        &&use.PointsPaid==command.LayOnHands.Points&&use.PoolBefore==20&&use.PoolAfter==20-use.PointsPaid
                        &&after.CampfireResources.Single(x=>x.ResourceId==CampfireLayOnHandsProfile.PoolId).Current==use.PoolAfter,
                        "Touch changed equipment handling, RP, time, RNG or pool payment.");
                    Require(restored.SubmitPlayer(command).Outcome==Outcome.Committed&&Bytes(sim).SequenceEqual(restored.Save()),
                        "Equipped touch diverged after restoring before payment.");
                    ApproachDuplicate(sim,command);
                    RejectUnchanged(sim,player,CampLayCommand(sim,paladin,1),"ActionAlreadySpent");
                    Strict(name+"-after");
                }

                // Pin the accepted Pincer manifest independently of the new default.
                Require(CampfireSourceScenario.CreatePincerPolicy(14).Initial().ContentFingerprint==
                    "TEST_ONLY.campfire-finish-v1-w1-e4f2852c62c2a1f352ee222b0c8eb5e1d13c39fb193d198465fe11adb14e8f28",
                    "The accepted Pincer manifest changed.");
                Start(true,false);
                var original=Strict("pincer-equipped-legacy");
                Require(!CampfireEquippedTouchProfile.IsSelected(original.Capture())
                    &&!original.Options(paladin).Any(x=>x.Kind==CommandKind.UseLayOnHands),
                    "Restore silently upgraded a sword-and-shield Pincer save.");
                RejectUnchanged(sim,player,CampLayCommand(sim,paladin),"LayOnHandsFreeHandRequired");
                RejectUnchanged(sim,player,CampLayCommand(sim,cleric,5,LayOnHandsMode.CurePoisoned),"LayOnHandsFreeHandRequired");

                Start(false,false);
                var menu=Strict("equipped-touch-adjacent").Options(paladin);
                foreach(string target in new[]{paladin,cleric}){
                    var offers=menu.Where(c=>c.Kind==CommandKind.UseLayOnHands&&c.Target==target).ToArray();
                    Require(offers.Where(c=>c.LayOnHands.Mode==LayOnHandsMode.Heal).Select(c=>c.LayOnHands.Points)
                        .OrderBy(x=>x).SequenceEqual(new[]{1,2,3,4})
                        &&offers.Any(c=>c.LayOnHands.Mode==LayOnHandsMode.CurePoisoned&&c.LayOnHands.Points==5),
                        "Missing equipped heal or cure for "+target);
                }
                var cure=menu.Single(c=>c.Kind==CommandKind.UseLayOnHands&&c.Target==cleric&&c.LayOnHands.Mode==LayOnHandsMode.CurePoisoned);
                // Component-only poison source. It never enters the saved or replayed encounter.
                var poisoned=CampHealingMechanicalCondition(sim.Capture(),cleric,"Poisoned","equipped.touch.poison");
                Require(CampfireSourceScenario.CreateEquippedTouchPolicy(seed).Resolve(poisoned,cure)==null
                    &&poisoned.SourceLayOnHands.Uses.Single().EndedApplicationIds.SequenceEqual(new[]{"equipped.touch.poison"}),
                    "Equipped healing did not remove an eligible Poisoned source.");
                Equipped(poisoned);
                Commit(cure,"equipped-touch-cure");
                Require(sim.Capture().MercyHealing.Length==0&&sim.Capture().SourceLayOnHands.Uses.Single().ActualGain==0,
                    "The five-point cure produced healing or Mercy.");

                Start(false,true);
                var wounded=sim.Capture();
                Require(wounded.SourceHazard.Occurrences.Single().ActorId==paladin&&wounded.Lives.Single(x=>x.ActorId==paladin).Hp==36,
                    "The Paladin did not take the expected four points of actual fire damage.");
                RejectUnchanged(sim,player,CampLayCommand(sim,cleric),"LayOnHandsTouchUnavailable");
                RejectUnchanged(sim,player,CampLayCommand(sim,paladin,5,LayOnHandsMode.DiseaseSave),"LayOnHandsDiseaseSaveSourceUnavailable");
                Commit(Find(CommandKind.UseLayOnHands,c=>c.Target==paladin&&c.LayOnHands.Mode==LayOnHandsMode.Heal
                    &&c.LayOnHands.Points==3),"equipped-touch-wounded");
                var healed=sim.Capture();
                var mercy=healed.MercyHealing.Single();
                Require(healed.SourceLayOnHands.Uses.Single().ActualGain==3&&mercy.ActualGain==1
                    &&mercy.ProducerCommandId==healed.SourceLayOnHands.Uses.Single().CommandId
                    &&healed.Lives.Single(x=>x.ActorId==paladin).Hp==40,"Self-healing or independent Mercy payment diverged.");
            });
        }
    }
}
#endif
