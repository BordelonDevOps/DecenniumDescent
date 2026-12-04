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
        private static void AddCampfireSmiteMechanicalCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_smite_mechanical_single_defense_actual_damage_and_corrupted_controls",()=>{
                uint seed=1,next=0;int[] dice=null;long words=0;
                for(;seed<100000;seed++){
                    var a=DiceStream.Draw(seed,8);var b=DiceStream.Draw(a.NextState,8);
                    if(a.Value+b.Value+2!=8)continue;dice=new[]{a.Value+1,b.Value+1};next=b.NextState;words=a.WordsConsumed+b.WordsConsumed;break;
                }
                Require(dice!=null,"Mechanical component control lacks bounded shared RNG dice.");
                TypedDamageRecord Typed(string type,long raw,long after,string resistance="",string immunity="")=>
                    new TypedDamageRecord("smite.mechanical.event",1,new RuleTime(0),"smite.mechanical.target",type,raw,after,false,resistance,immunity,false);
                // Stronger weapon-specific7 includes generic5 once: weapon8->1; radiant8->6, resistant->3.
                var weapon=Typed("slashing",8,1);var radiant=Typed("radiant",8,6,"mechanical.radiant-resistance");
                var pending=new SourceSmiteDamageRecord(2,false,dice,seed,next,words,weapon,radiant,5,7,2,2,1);
                Require(!pending.Settled&&pending.HealingBudget==0,"Unsettled component math advertised an actual healing budget.");
                var settled=pending.WithSettlement(1,2);
                Require(settled.CombinedEffective==4&&settled.GenericRemainingAfterWeapon==0&&settled.GenericRemainingAfterRadiant==0
                    &&settled.WeaponTemporaryHpAbsorbed==1&&settled.RadiantTemporaryHpAbsorbed==0&&settled.WeaponHpLost==0&&settled.RadiantHpLost==2
                    &&settled.ActualRadiantDamage==2&&settled.HealingBudget==1,"Generic/type defense, resistance, TempHP or overkill attribution was applied twice.");
                Throws<ArgumentException>(()=>new SourceSmiteDamageRecord(2,false,dice,seed,next,words,weapon,Typed("radiant",8,1),5,7,2,2,1));
                // Generic10 crosses components once: weapon4->0, radiant8->2, resistance->1 absorbed by real declared TempHP.
                var shared=new SourceSmiteDamageRecord(2,false,dice,seed,next,words,Typed("slashing",4,0),Typed("radiant",8,2,"mechanical.radiant-resistance"),10,0,0,2,1).WithSettlement(1,0);
                Require(shared.CombinedEffective==1&&shared.RadiantTemporaryHpAbsorbed==1&&shared.ActualRadiantDamage==1&&shared.HealingBudget==0,
                    "Generic DR refreshed between components or TempHP prevented actual radiant attribution.");
                var immune=new SourceSmiteDamageRecord(2,false,dice,seed,next,words,Typed("slashing",4,4),Typed("radiant",8,8,immunity:"mechanical.radiant-immunity"),0,0,0,2,0).WithSettlement(0,2);
                Require(immune.ActualRadiantDamage==0&&immune.HealingBudget==0,"Immune radiant damage generated a pool.");
                var overkill=new SourceSmiteDamageRecord(2,false,dice,seed,next,words,Typed("slashing",8,8),Typed("radiant",8,8),0,0,0,2,0).WithSettlement(0,2);
                Require(overkill.ActualRadiantDamage==0&&overkill.HealingBudget==0&&overkill.WithSettlement(0,0).HealingBudget==0,
                    "Raw radiant overkill or an event with no actual damage generated healing.");
                uint actualSeed=CampSmiteInjurySeed();var s=CampSmiteInjured(actualSeed);string paladin=CampfireSourceRosterContent.Paladin;
                CampSmiteCommit(s,CampMeleeAttack(s,paladin,CampfireSourceScenario.Enemies[5],paladin+".longsword.1"));CampSmiteCommit(s,CampSmiteElection(s,2));
                var malformed=CampHealingMechanicalCondition(s.Capture(),paladin,"Corrupted","smite.mechanical.corrupted");
                var allocation=CampSmiteAllocation(s,new[]{new SmiteHealingAllocation(paladin,3)});var before=Bytes(s);
                Require(CampfireSourceScenario.CreateSmitePolicy(actualSeed).Resolve(malformed,allocation)==null,"Mechanical Corrupted allocation failed the source resolver.");
                var primary=malformed.SourceSmite.Healing.Single();var mercy=malformed.MercyHealing.Single();
                Require(primary.Choice.TotalAllocated==3&&primary.Recipients.Single().Potential==1&&primary.Recipients.Single().ActualGain==1
                    &&mercy.ProducerKind==SourceHealingProducerKind.MercifulSmite&&mercy.Potential==0&&mercy.ActualGain==0&&mercy.AllowanceConsumed
                    &&before.SequenceEqual(Bytes(s)),"Corrupted copied unadjusted healing, failed to consume positive-base Mercy or mutated genuine history.");
                File.WriteAllLines(Path.Combine(directory,"campfire-smite-mechanical-controls.txt"),new[]{
                    "MECHANICAL ONLY: selected component-defense/TempHP/overkill/prevention counters are DTO arithmetic controls, not native123 creature histories or newly implemented damage-prevention producers.",
                    "Corrupted is explicitly arranged after actual paid damage; no123 poison/condition producer is claimed. Actual source Deep Dwarves have no radiant resistance or generic DR.",
                    "The genuine tests earn normal/critical damage, allocation, caps, zero budget and shared Mercy through actual commands. Genuine Thief poison -> Cleric cure remains required."});
            });
        }
    }
}
#endif
