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
        private static void AddCampfireLayOnHandsMechanicalCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_lay_on_hands_mechanical_poison_cure_corrupted_and_dead_controls",()=>{
                string cleric=CampfireSourceRosterContent.Cleric,paladin=CampfireSourceRosterContent.Paladin;var simulation=CampLayAtPaladin();var genuine=simulation.Capture();
                var candidate=CampHealingMechanicalCondition(genuine,cleric,"Poisoned","lay.mechanical.eligible");
                candidate=CampHealingMechanicalCondition(candidate,cleric,"Poisoned","lay.mechanical.suppressed",suppressed:true);
                candidate=CampHealingMechanicalCondition(candidate,cleric,"Poisoned","lay.mechanical.protected",curable:false);
                var command=CampLayCommand(simulation,cleric,5,LayOnHandsMode.CurePoisoned);string before=ClericRaw(candidate);var staged=candidate.Copy();
                Require(CampfireSourceScenario.CreateLayOnHandsPolicy().Resolve(staged,command)==null,"Allocated Poisoned Lay on Hands cure failed the actual paid resolver.");
                var use=staged.SourceLayOnHands.Uses.Single();var journal=ConditionHistory.Restore(staged.Conditions.Single(x=>x.Target==cleric));
                Require(use.Mode==LayOnHandsMode.CurePoisoned&&use.PointsPaid==5&&use.PoolBefore==20&&use.PoolAfter==15
                    &&use.RequestedHealing==0&&use.Potential==0&&use.ActualGain==0&&use.HpBefore==35&&use.HpAfter==35
                    &&use.EndedApplicationIds.SequenceEqual(new[]{"lay.mechanical.eligible","lay.mechanical.suppressed"})
                    &&journal.Ledger.Applications.Single(x=>x.Id=="lay.mechanical.protected").Present(journal.Ledger.Now)
                    &&staged.MercyHealing.Length==0&&staged.HealingRites.Length==0&&staged.SourceRadianceUses.Length==0
                    &&staged.RandomState==genuine.RandomState&&staged.ResonancePools.Single(x=>x.ActorId==paladin).Current==4&&ClericRaw(candidate)==before,
                    "Five-point alternate was treated as5HP, limited by the4-point heal cap, cured protected poison or triggered healing riders.");
                var injured=CampLayInjured(CampLayInjurySeed());
                foreach(int points in new[]{1,4}) {
                    var corrupted=CampHealingMechanicalCondition(injured.Capture(),cleric,"Corrupted","lay.mechanical.corrupted");
                    var heal=CampLayCommand(injured,cleric,points);
                    Require(CampfireSourceScenario.CreateLayOnHandsPolicy(CampLayInjurySeed()).Resolve(corrupted,heal)==null,
                        "Allocated Corrupted Lay on Hands control failed source resolution.");
                    var row=corrupted.SourceLayOnHands.Uses.Single();
                    Require(row.PointsPaid==points&&row.Potential==points/2&&row.ActualGain==points/2
                        &&corrupted.MercyHealing.Length==(points==1?0:1)
                        &&(points==1||corrupted.MercyHealing.Single().Potential==0&&corrupted.MercyHealing.Single().AllowanceConsumed),
                        "Corrupted did not adjust ordinary finite healing and separate Mercy independently, or zero original gain consumed Mercy.");
                }
                var dead=genuine.Copy();dead.Lives=dead.Lives.Select(x=>x.ActorId==cleric?new ActorLifeRecord(x.ActorId,x.MaximumHp,0,x.TemporaryHp,x.LinkedInjuries,
                    false,true,x.UsesDeathSaves,0,3,null,x.LastDeathTurn,true,x.HeldItems):x).ToArray();
                string deadBefore=ClericRaw(dead);Require(CampfireSourceScenario.CreateLayOnHandsPolicy().Resolve(dead,CampLayCommand(simulation,cleric))!=null&&ClericRaw(dead)==deadBefore,
                    "Arranged Dead recipient was resurrected or debited finite healing resources.");
                File.WriteAllLines(Path.Combine(directory,"campfire-lay-on-hands-mechanical-controls.txt"),new[]{
                    "MECHANICAL ONLY: unearned eligible/suppressed/protected Poisoned, Corrupted and Dead state. These are not supported source campaign histories or actual current poison/death producers.",
                    "Separate five-point cure spends points without HP/Mercy; ordinary1/4-point healing adjusts independently; no disease/DC/save was invented. Genuine Thief poison followed by actual Cleric cure remains required."});
            });
        }
    }
}
#endif
