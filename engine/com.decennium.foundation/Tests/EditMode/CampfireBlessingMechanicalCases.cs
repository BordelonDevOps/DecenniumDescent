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
        private static void AddCampfireBlessingMechanicalCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_blessing_mechanical_high_strain_zero_gain_armor_and_condition_controls",()=>{
                string paladin=CampfireSourceRosterContent.Paladin,cleric=CampfireSourceRosterContent.Cleric;
                Require(CastingStrainRecord.Limit(2,2)==6,"Actual Paladin PB2/CHA2 lost source Dissonance limit6.");
                foreach(int d in new[]{5,6,8,9,11,12}){
                    var arithmetic=new CastingStrainRecord(paladin,d,CampfireBlessingProfile.SpellId,2,1);
                    Require(arithmetic.RankedSurcharge(2,2)==(d>=12?3:d>=9?2:d>=6?1:0)&&arithmetic.RankedBlocked(2,2)==(d>=12),
                        "Ranked source surcharge/block threshold changed.");
                }
                var refrain=new CastingStrainRecord(paladin,1,CampfireBlessingProfile.SpellId,0,1);
                foreach(int expected in new[]{1,2,3,3}){
                    var prior=refrain;refrain=refrain.BeginAdmittedCast(CampfireBlessingProfile.SpellId,1,prior.LastCastRevision+1);
                    Require(refrain.Refrain==expected&&refrain.Dissonance-prior.Dissonance==1+expected,"Source Refrain failed bounded same-name increments.");
                }
                var decayed=refrain.ReduceAtSettledEnd(1);
                Require(decayed.Dissonance==refrain.Dissonance-1&&decayed.LastSpellId==refrain.LastSpellId&&decayed.Refrain==3,
                    "Arithmetic passive settlement reset source spell identity/Refrain.");
                uint seed=CampBlessTwoInjurySeed(18);var s=CampBlessTwoInjuries(seed,cleric);var command=CampBlessing(s,cleric);var live=Bytes(s);
                var corrupted=CampHealingMechanicalCondition(s.Capture(),cleric,"Corrupted","blessing.mechanical.corrupted");
                Require(CampfireSourceScenario.CreateBlessingPolicy(seed).Resolve(corrupted,command)==null,"Arranged Corrupted resolver control rejected the paid source spell.");
                var reduced=corrupted.SourceBlessing.Uses.Single();var mercy=corrupted.MercyHealing.Single();
                Require(reduced.Potential==reduced.RequestedHealing/2&&reduced.ActualGain==reduced.Potential&&reduced.ArmorEligible
                    &&mercy.ProducerKind==SourceHealingProducerKind.Blessing&&mercy.BaseGain==reduced.ActualGain&&mercy.Potential==0
                    &&mercy.ActualGain==0&&mercy.AllowanceConsumed&&live.SequenceEqual(Bytes(s)),
                    "Corrupted bypassed source healing prevention, copied a rider or altered genuine history.");
                CampBlessCommit(s,command);var genuine=s.Capture().SourceBlessing.Uses.Single();
                var zero=CampBlessCopyUse(genuine,potential:0,hpAfter:genuine.HpBefore);
                Require(zero.ActualGain==0&&zero.ArmorEligible&&zero.ArmorEffect.Present&&zero.ArmorEffect.TargetId==cleric
                    &&zero.ArmorEffect.ExpiresAt==genuine.ArmorEffect.ExpiresAt,
                    "Zero-gain record arithmetic incorrectly suppressed independent pre-heal-threshold AC.");
                // These copied component states are never admitted/restored as invented wire124 campaigns.
                foreach(string condition in new[]{"Silenced","Deafened"}){
                    var control=CampBlessStart();var input=CampHealingMechanicalCondition(control.Capture(),paladin,condition,"blessing.mechanical."+condition.ToLowerInvariant());
                    var frozen=Bytes(control);var rp=input.ResonancePools;var uses=input.SourceBlessing.Uses;uint random=input.RandomState;
                    string failure=CampfireSourceScenario.CreateBlessingPolicy().Resolve(input,CampBlessing(control));
                    Require(failure==(condition=="Silenced"?"SpellVerbalComponentUnavailable":null),"V component confused own audible speech with hearing.");
                    if(condition=="Silenced")Require(ReferenceEquals(rp,input.ResonancePools)&&ReferenceEquals(uses,input.SourceBlessing.Uses)&&random==input.RandomState,
                        "Rejected actual audible-component check paid or rolled first.");
                    Require(frozen.SequenceEqual(Bytes(control)),"Arranged component control mutated the genuine simulation.");
                }
                File.WriteAllLines(Path.Combine(directory,"campfire-blessing-mechanical-controls.txt"),new[]{
                    "MECHANICAL ONLY: high Dissonance/surcharge/block and Refrain2/3 arithmetic are unreachable through this fresh RP4 allocation's at most two Blessings. No refill, Grounding, rest or invented paid casting history.",
                    "Zero actual gain while strictly below half uses a structurally valid SourceBlessingUse and real nested AC effect; no native zero-healing-prevention producer is claimed.",
                    "Corrupted, Silenced and Deafened are explicitly arranged component inputs applied after genuine initialization/injury; no native124 condition producer or restored fabricated campaign is claimed.",
                    "The exposed five-by-five geometry cannot provide a genuine beyond30ft target. Existing source-bound range check remains; no out-of-range gameplay witness is fabricated."});
            });
        }
    }
}
#endif
