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
        private static void AddCampfireLayOnHandsContinuationCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_lay_on_hands_genuine_dying_stable_recovery_and_five_paths",()=>{
                var inputs=CampGroundClericKnockoutInputs();string paladin=CampfireSourceRosterContent.Paladin,cleric=CampfireSourceRosterContent.Cleric;
                string enemy=CampfireSourceScenario.Enemies[5],weapon=cleric+".mace.1";var codec=new SnapshotCodec();var summaries=new List<string>();
                foreach(bool stable in new[]{false,true}) {
                    var policy=CampfireSourceScenario.CreateLayOnHandsPolicy(inputs.Seed);var simulation=World(policy);var initial=Bytes(simulation);var commands=new List<Command>();
                    CampLayBegin(simulation,commands);CampHealingAdvance(simulation,cleric,commands:commands,beneficiarySelection:CampLayBeneficiaries());
                    CampHealingCommit(simulation,CampMeleeHandle(simulation,cleric,weapon,HandlingKind.Retrieve),commands);
                    CampHealingAdvance(simulation,enemy,commands:commands,beneficiarySelection:CampLayBeneficiaries());
                    CampHealingCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:1,y:1),commands);
                    for(int i=0;i<2;i++) {
                        if(i>0)CampHealingAdvance(simulation,enemy,true,commands,CampLayBeneficiaries());
                        CampHealingCommit(simulation,CampMeleeAttack(simulation,enemy,cleric,
                            knockout:i==1?AttackKnockoutMode.AskIfEligible:AttackKnockoutMode.OrdinaryOutcome),commands);
                        Require(simulation.Capture().MeleeAttacks.Last().Attack.Critical&&simulation.Capture().MeleeAttacks.Last().Damage.Total==inputs.Damage[i],
                            "Actual source Heavy Blow injury differed from its bounded RNG inputs.");
                    }
                    var pending=simulation.Capture().MeleeAttacks.Single(x=>x.Pending);var checkpoint=Bytes(simulation);int checkpointCount=commands.Count;
                    CampHealingCommit(simulation,CampfireKnockoutChoice(simulation,enemy,pending.Id,stable,"camp.lay.knockout.answer"),commands);
                    var knocked=simulation.Capture();var target=knocked.Lives.Single(x=>x.ActorId==cleric);
                    Require(target.Hp==0&&!target.Dead&&target.Stable==stable&&target.Prone&&!target.HeldItems.Contains(weapon)
                        &&knocked.PortableEquipment.Single(x=>x.Id==weapon).Placement==PortablePlacement.Ground,
                        "Actual Cleric knockout did not retain zero HP, chosen stability, Prone and dropped held mace.");
                    CampHealingAdvance(simulation,paladin,commands:commands,beneficiarySelection:CampLayBeneficiaries());
                    if(!stable)CampHealingAdvance(simulation,paladin,true,commands,CampLayBeneficiaries());
                    var before=simulation.Capture();var zero=before.Lives.Single(x=>x.ActorId==cleric);
                    Require(zero.Hp==0&&!zero.Dead&&zero.Stable==stable&&before.MercyPending==null,"Recovery route skipped its genuine start/selection state.");
                    if(!stable)Require(before.LifeEvents.Any(x=>x.ActorId==cleric&&x.Kind==LifeEventKind.DeathSave)&&zero.DeathFailures>0,
                        "Dying Lay on Hands route skipped the actual intervening Cleric death save.");
                    CampLayCommit(simulation,CampLayCommand(simulation,cleric),commands);var healed=simulation.Capture();var use=healed.SourceLayOnHands.Uses.Single();
                    var life=healed.Lives.Single(x=>x.ActorId==cleric);
                    Require(use.HpBefore==0&&use.ActualGain==4&&use.PoolBefore==20&&use.PoolAfter==16&&life.Hp==5
                        &&!life.Dead&&!life.Stable&&life.DeathFailures==0&&life.DeathSuccesses==0&&life.StableUntil==null
                        &&life.Prone&&life.LinkedInjuries.SequenceEqual(zero.LinkedInjuries)&&!life.HeldItems.Contains(weapon)
                        &&healed.PortableEquipment.Single(x=>x.Id==weapon).Placement==PortablePlacement.Ground
                        &&healed.MercyHealing.Single().ActualGain==1&&healed.MercyHealing.Single().ProducerKind==SourceHealingProducerKind.LayOnHands
                        &&healed.RandomState==before.RandomState,"Finite touch recovery lost source pool, actual Mercy, life reset or remaining physical obligations.");
                    CampHealingAdvance(simulation,cleric,commands:commands,beneficiarySelection:CampLayBeneficiaries());
                    CampHealingCommit(simulation,Tac(simulation,CommandKind.StandFromProne),commands);
                    CampHealingCommit(simulation,CampMeleeHandle(simulation,cleric,weapon,HandlingKind.Pickup),commands);
                    CampHealingCommit(simulation,CampMeleeAttack(simulation,cleric,enemy,weapon),commands);
                    var final=simulation.Capture();var expected=Bytes(simulation);
                    Require(!final.Lives.Single(x=>x.ActorId==cleric).Prone&&final.Lives.Single(x=>x.ActorId==cleric).HeldItems.Contains(weapon)
                        &&final.MeleeAttacks.Last().AttackerId==cleric&&final.ResonancePools.Single(x=>x.ActorId==paladin).Current==4
                        &&final.ResonancePools.Single(x=>x.ActorId==cleric).Current==9&&final.HealingRites.Length==0&&final.SourceInvocation.Uses.Count==0,
                        "Recovery omitted actual standing/pickup/continuation or imported paid Cleric healing.");
                    for(int mode=0;mode<5;mode++) {
                        var path=mode==0?World(CampfireSourceScenario.CreateLayOnHandsPolicy(inputs.Seed))
                            :new Simulation(CampfireSourceScenario.CreateLayOnHandsPolicy(inputs.Seed),codec.Decode(mode==2?checkpoint:initial),ExecutionProfile.Laboratory);
                        foreach(var c in commands.Skip(mode==2?checkpointCount:0)) {
                            CampSourceCommit(path,c);
                            if(mode==3){var bytes=Bytes(path);Require(path.Execute(CampSourceAuthority(c.Actor),c).Outcome==Outcome.Duplicate&&bytes.SequenceEqual(Bytes(path)),
                                "Lay on Hands retry repeated actual knockout, pool payment, recovery or handling.");}
                            if(mode==4)path=new Simulation(CampfireSourceScenario.CreateLayOnHandsPolicy(inputs.Seed),codec.Decode(Bytes(path)),ExecutionProfile.Laboratory);
                        }
                        Require(expected.SequenceEqual(Bytes(path)),"Complete Lay on Hands "+(stable?"Stable":"Dying")+" mode "+mode+" diverged.");
                        new FileSaveStore().Save(Path.Combine(directory,"campfire-lay-on-hands-"+(stable?"stable":"dying")+"-path-"+mode+".ddsave"),path.Capture());
                    }
                    summaries.Add((stable?"Stable":"Dying")+": Commands="+commands.Count+"; bytes="+expected.Length+"; five equal final saves.");
                }
                File.WriteAllLines(Path.Combine(directory,"campfire-lay-on-hands-five-paths.txt"),summaries.Concat(new[]{
                    "Fresh, restored genesis, restored genuine pending knockout, exact retries, restore each command.",
                    "Actual Heavy Blow, selected Dying/Stable, real Dying death save, finite touch healing, typed Mercy, standing, real mace pickup and continued attack. No fabricated life or resource history."}));
            });
        }
    }
}
#endif
