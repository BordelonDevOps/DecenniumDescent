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
        private sealed class CampfireKnockoutPlan
        {
            internal uint Seed;
            internal int[] Damage;
        }
        // Select only random inputs. The test below must earn every HP change by native attacks.
        // Ordinary d10+2 hits stay below half the real 40-HP maximum, so only the final hit rolls a Wound save.
        private static CampfireKnockoutPlan CampfirePlanKnockout(int shieldReduction)
        {
            for(uint seed=1;seed<1000000;seed++) {
                uint state=seed;int hp=40;var damage=new List<int>();
                for(int turn=0;turn<9;turn++) {
                    var attack=PlaytestDice.RollD20(state);
                    if(attack.Natural<15||attack.Natural==20)break;
                    var die=DiceStream.Draw(attack.NextRandomState,10);
                    int applied=die.Value+3-shieldReduction;damage.Add(applied);hp-=applied;state=die.NextState;
                    if(hp>0)continue;
                    // A successful ordinary Wound save keeps the continuation focused on the choice,
                    // without requiring unrelated injury or dying-turn producers during the setup.
                    if(PlaytestDice.RollD20(state).Natural>=10)return new CampfireKnockoutPlan{Seed=seed,Damage=damage.ToArray()};
                    break;
                }
            }
            throw new InvalidOperationException("No bounded genuine Campfire knockout sequence.");
        }
        private static Command CampfireKnockoutChoice(Simulation simulation,string attacker,string attackId,bool choice,string id)
        {
            var s=simulation.Capture();
            return new Command(id,attacker,s.Revision,CommandKind.ResolveKnockout,attackId,
                combat:new CombatRequest(s.Encounter.CurrentTurnId,choice:choice));
        }
        private static void AddCampfireMeleeContinuationCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_melee_actual_pending_knockout_restores_choices_and_drops_only_held_equipment",()=> {
                foreach(bool crossbow in new[]{false,true}) {
                    string target=crossbow?CampfireSourceRosterContent.Soldier:CampfireSourceRosterContent.Paladin;
                    string attacker=CampfireSourceScenario.Enemies[crossbow?1:5];
                    var plan=CampfirePlanKnockout(crossbow?1:0);
                    var policy=CampfireSourceScenario.CreateMeleePolicy(plan.Seed);var live=World(policy);
                    var codec=new SnapshotCodec();var genesis=live.Capture();
                    Require(genesis.Lives.Single(x=>x.ActorId==target).Hp==40,"Continuation setup lost actual authored full HP.");
                    string heldWeapon=crossbow?CampfireSourceRosterContent.SoldierWeaponId:target+".longsword.1";
                    string shield=genesis.PortableEquipment.Single(x=>x.OwnerId==target&&x.ProfileId=="armor-and-shields.shield").Id;
                    CampSourceBegin(live);SourceClassAdvance(live,attacker);
                    CampSourceCommit(live,Tac(live,CommandKind.TacticalStep,x:crossbow?3:1,y:1));
                    Command finalAttack=null;
                    for(int i=0;i<plan.Damage.Length;i++) {
                        if(i>0)SourceClassAdvance(live,attacker,true);
                        finalAttack=CampMeleeAttack(live,attacker,target,
                            knockout:i==plan.Damage.Length-1?AttackKnockoutMode.AskIfEligible:AttackKnockoutMode.OrdinaryOutcome);
                        CampSourceCommit(live,finalAttack);
                        var actual=live.Capture().MeleeAttacks.Last();
                        Require(actual.Attack.Hit&&!actual.Attack.Critical&&actual.Damage.Total==plan.Damage[i],
                            "Native Heavy Blow diverged from its independently selected d20/d10 input sequence.");
                        if(i<plan.Damage.Length-1)Require(!actual.Pending&&live.Capture().SourceAuraSaves.Length==0,
                            "An earlier setup hit fabricated pending life or an unexpected Wound save.");
                    }
                    var pendingState=live.Capture();var pending=pendingState.MeleeAttacks.Single(x=>x.Pending);
                    var wound=pendingState.SourceAuraSaves.Single(x=>x.CauseId==pending.Id);
                    Require(pending.TargetId==target&&pending.Damage.Provenance.Source.PhysicalWeaponId==attacker+".warhammer"
                        &&pending.Damage.Provenance.Source.FeatureId=="deep-dwarf.heavy-blow"
                        &&pendingState.Lives.Single(x=>x.ActorId==target).Hp>0
                        &&pendingState.Lives.Single(x=>x.ActorId==target).HeldItems.Contains(heldWeapon)
                        &&wound.Qualification.OwnerId==CampfireSourceRosterContent.Cleric&&wound.Success,
                        "Paid pending Heavy Blow applied provisional life or lost its actual source/Aura evidence.");
                    var pendingBytes=Bytes(live);
                    string savePath=Path.Combine(directory,"campfire-melee-pending-"+(crossbow?"crossbow":"longsword")+".ddsave");
                    var store=new FileSaveStore();store.Save(savePath,pendingState);
                    var restored=new Simulation(policy,store.Load(savePath),ExecutionProfile.Laboratory);
                    Require(pendingBytes.SequenceEqual(Bytes(restored)),"Actual pending file save failed strict round-trip.");
                    Require(restored.Execute(CampfireSourceScenario.EnemyAuthority(),finalAttack).Outcome==Outcome.Duplicate
                        &&pendingBytes.SequenceEqual(Bytes(restored)),"Pending attack retry repeated payment or RNG.");
                    var wrong=CampfireKnockoutChoice(restored,CampfireSourceScenario.Enemies[0],pending.Id,true,"camp.pending.wrong");
                    Require(restored.Execute(CampfireSourceScenario.EnemyAuthority(),wrong).Outcome==Outcome.Rejected
                        &&pendingBytes.SequenceEqual(Bytes(restored)),"A different controlled enemy chose the attacker's knockout result.");
                    var right=CampfireKnockoutChoice(restored,attacker,pending.Id,true,"camp.pending.scope");
                    var rescoped=new Authority("camp.enemies",Array.Empty<string>());
                    Require(restored.Execute(rescoped,right).Outcome==Outcome.Rejected&&pendingBytes.SequenceEqual(Bytes(restored)),
                        "Rescoped actor authority completed a retained pending choice.");
                    Require(restored.Execute(CampfireSourceScenario.EnemyAuthority(),Tac(restored,CommandKind.EndRegularTurn)).Outcome==Outcome.Rejected
                        &&pendingBytes.SequenceEqual(Bytes(restored)),"A pending knockout allowed the actual turn to advance.");
                    foreach(bool choose in new[]{false,true}) {
                        var branch=new Simulation(policy,codec.Decode(pendingBytes),ExecutionProfile.Laboratory);
                        var response=CampfireKnockoutChoice(branch,attacker,pending.Id,choose,"camp.pending.answer");
                        CampSourceCommit(branch,response);var after=branch.Capture();var result=after.MeleeAttacks.Single(x=>x.Id==pending.Id);
                        var victim=after.Lives.Single(x=>x.ActorId==target);var body=after.Actors.Single(x=>x.Id==target);
                        var recovery=DiceStream.Draw(pendingState.RandomState,4);
                        Require(victim.Hp==0&&!victim.Dead&&victim.Stable==choose&&victim.HeldItems.SequenceEqual(new[]{shield})
                            &&result.ResolvedRevision==after.Revision&&result.Attack.SameAs(pending.Attack)
                            &&result.Damage.Provenance.SameAs(pending.Damage.Provenance)
                            &&result.Damage.WoundNatural==pending.Damage.WoundNatural&&result.Damage.InjuryD6==pending.Damage.InjuryD6
                            &&result.Damage.DiceWords==pending.Damage.DiceWords&&result.Damage.EffectsSeed==pending.Damage.EffectsSeed
                            &&result.Damage.StableD4==(choose?recovery.Value+1:0)
                            &&result.Damage.EffectsWords==pending.Damage.EffectsWords+(choose?recovery.WordsConsumed:0)
                            &&after.RandomState==(choose?recovery.NextState:pendingState.RandomState),
                            "Knockout completion rerolled prior facts, changed source arithmetic, or consumed the wrong recovery draw.");
                        var retained=after.SourceAuraSaves.Single(x=>x.Id==wound.Id);
                        Require(after.SourceAuraSaves.Length==pendingState.SourceAuraSaves.Length&&retained.CauseId==wound.CauseId
                            &&retained.RandomBefore==wound.RandomBefore&&retained.RandomAfter==wound.RandomAfter
                            &&retained.WordsConsumed==wound.WordsConsumed&&retained.Natural==wound.Natural
                            &&retained.Modifier==wound.Modifier&&retained.Qualification.Bonus==wound.Qualification.Bonus,
                            "Pending completion requalified or duplicated the event-time source Aura save.");
                        if(crossbow) {
                            var item=after.RepeatingCrossbows.Single(x=>x.Id==heldWeapon);
                            Require(item.HeldBy==""&&item.GripHands==0&&item.CellX==body.X&&item.CellY==body.Y
                                &&item.OwnerId==target&&item.CustodianId==target,"Newly unconscious Soldier failed to ground the actual crossbow while preserving title.");
                        } else {
                            var item=after.PortableEquipment.Single(x=>x.Id==heldWeapon);
                            Require(item.Placement==PortablePlacement.Ground&&item.GroundX==body.X&&item.GroundY==body.Y
                                &&item.OwnerId==target&&item.CustodianId==target
                                &&after.MeleeWeaponReadiness.Single(x=>x.ItemId==heldWeapon).Kind==WeaponReadinessKind.Ground,
                                "Newly unconscious Paladin failed to ground its real held longsword and readiness.");
                        }
                        Require(after.PortableEquipment.Single(x=>x.Id==shield).Placement==PortablePlacement.Worn
                            &&after.PortableEquipment.Single(x=>x.Id==shield).CustodianId==target,
                            "Unconsciousness dropped or transferred the worn shield.");
                        var final=Bytes(branch);
                        Require(branch.Execute(CampfireSourceScenario.EnemyAuthority(),response).Outcome==Outcome.Duplicate
                            &&final.SequenceEqual(Bytes(branch)),"Exact knockout response retry consumed another die or repeated life settlement.");
                        Require(branch.Execute(rescoped,response).Outcome==Outcome.Rejected&&final.SequenceEqual(Bytes(branch)),
                            "A matching knockout receipt bypassed current actor authority.");
                        var conflict=new Command(response.Id,response.Actor,response.ExpectedRevision,response.Kind,response.Target,
                            combat:new CombatRequest(response.Combat.TurnId,choice:!choose));
                        Require(branch.Execute(CampfireSourceScenario.EnemyAuthority(),conflict).Outcome==Outcome.Rejected
                            &&final.SequenceEqual(Bytes(branch)),"Conflicting knockout choice altered a settled result.");
                        Require(final.SequenceEqual(Bytes(new Simulation(policy,codec.Decode(final),ExecutionProfile.Laboratory))),
                            "Settled source knockout or forced equipment drop failed strict restore.");
                    }
                }
            });
        }
    }
}
#endif
