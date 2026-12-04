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
        // Explicitly unearned condition setup for component controls only. Never restored as a campaign.
        private static Snapshot CampHealingMechanicalCondition(Snapshot input,string target,string kind,string id,bool curable=true,bool suppressed=false)
        {
            var s=input.Copy();var at=new ConditionStamp(s.RuleClock);
            var original=s.Conditions.Single(x=>x.Target==target);
            // This copied component input explicitly opts into relationship interpretation;
            // the genuine Campfire journal and its production policy remain unchanged.
            var arranged=kind=="Frightened"&&original.PolicyId!=ConditionJournal.RelationshipPolicyId
                ?new ConditionJournal(ConditionJournal.RelationshipPolicyId,original.Target,original.Origin,original.Operations):original;
            var history=ConditionHistory.Restore(arranged);
            if(!history.Journal.Now.Equals(at))history=history.Append(ConditionOperation.Advance(id+".sync",at)).State;
            var fear=kind=="Frightened"?new FrightenedRelationshipData(CampfireSourceScenario.Enemies[5],"TEST_ONLY.campfire-mechanical-fear",FrightenedProfile.SourceRevision):null;
            history=history.Append(ConditionOperation.Apply(id+".apply",at,new ConditionApplicationData(id,
                "TEST_ONLY.mechanical-owner","TEST_ONLY.campfire-healing-control",kind,new ConditionStamp(s.RuleClock.AddSeconds(60)),"expiry",curable,fear:fear))).State;
            if(suppressed)history=history.Append(ConditionOperation.Suppress(id+".suppress",at,id,true)).State;
            s.Conditions=s.Conditions.Select(x=>x.Target==target?history.Journal:x).ToArray();return s;
        }
        private static uint CampHealingBaseCapSeed()
        {
            for(uint seed=1;seed<1000000;seed++) {
                var attack=PlaytestDice.RollD20(seed);if(attack.Natural<15||attack.Natural==20)continue;
                var damage=DiceStream.Draw(attack.NextRandomState,10);var heal=DiceStream.Draw(damage.NextState,8);
                if(damage.Value+3<=heal.Value+5)return seed;
            }
            throw new InvalidOperationException("No bounded base-healing cap seed.");
        }
        private static void AddCampfireHealingMechanicalCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_healing_mechanical_named_cures_are_explicitly_unearned_component_controls",()=>{
                string target=CampfireSourceRosterContent.Paladin;var rows=new List<object>();
                foreach(bool capped in new[]{false,true})foreach(var preference in new[]{RadianceCurePreference.Frightened,RadianceCurePreference.Poisoned}) {
                    uint seed=capped?CampHealingBaseCapSeed():CampHealingInjurySeed();
                    var simulation=CampHealingInjured(seed);var genuine=simulation.Capture();
                    var candidate=CampHealingMechanicalCondition(genuine,target,preference.ToString(),"mechanical.eligible");
                    candidate=CampHealingMechanicalCondition(candidate,target,preference.ToString(),"mechanical.suppressed",suppressed:true);
                    candidate=CampHealingMechanicalCondition(candidate,target,preference.ToString(),"mechanical.protected",curable:false);
                    candidate=CampHealingMechanicalCondition(candidate,target,preference==RadianceCurePreference.Frightened?"Poisoned":"Frightened","mechanical.other");
                    candidate=CampHealingMechanicalCondition(candidate,target,"Blinded","mechanical.independent");
                    string input=ClericRaw(candidate);var staged=candidate.Copy();
                    var command=new Command("camp.mechanical.cure",CampfireSourceRosterContent.Cleric,staged.Revision,
                        CommandKind.UseHealingRite,target,healingRite:new HealingRiteRequest(preference));
                    var policy=CampfireSourceScenario.CreateHealingPolicy(seed);
                    Require(policy.Resolve(staged,command)==null,"Mechanically arranged paid source Rite refused the disclosed cure control.");
                    var rite=staged.HealingRites.Single();var radiance=staged.SourceRadianceUses.Single();
                    var history=ConditionHistory.Restore(staged.Conditions.Single(x=>x.Target==target));
                    Require(rite.ActualGain>0&&radiance.EndedApplicationIds.OrderBy(x=>x,StringComparer.Ordinal).SequenceEqual(new[]{"mechanical.eligible","mechanical.suppressed"})
                        &&radiance.AdditionalGain==(capped?0:1)&&staged.ResonancePools.Single(x=>x.ActorId==CampfireSourceRosterContent.Cleric).Current==7
                        &&history.Ledger.Applications.Where(x=>new[]{"mechanical.protected","mechanical.other","mechanical.independent"}.Contains(x.Id)).All(x=>x.Present(history.Ledger.Now))
                        &&staged.Lives.Single(x=>x.ActorId==target).LinkedInjuries.SequenceEqual(genuine.Lives.Single(x=>x.ActorId==target).LinkedInjuries)
                        &&ClericRaw(candidate)==input,
                        "Source-qualified cure lost protected/independent effects, capped eligibility, finite cost, Wounds or input immutability.");
                    var codec=new ConditionJournalCodec();Require(history.Journal.SameAs(codec.Decode(codec.Encode(history.Journal))),"Cured component journal did not replay exactly.");
                    rows.Add(new{scope="MECHANICAL_ONLY_UNEARNED_CONDITIONS_NOT_SUPPORTED_CAMPAIGN",kind=preference.ToString(),capped,
                        positiveOriginalBaseGain=rite.ActualGain,radianceGain=radiance.AdditionalGain,ended=radiance.EndedApplicationIds,
                        genuineConditionProducer=false,fullCampaignRestoreClaimed=false});
                }
                File.WriteAllText(Path.Combine(directory,"campfire-healing-mechanical-cures.json"),System.Text.Json.JsonSerializer.Serialize(rows,
                    new System.Text.Json.JsonSerializerOptions{WriteIndented=true}));
            });
            cases.Add("campfire_healing_mechanical_corrupted_adjusts_every_recovery_and_consumes_zero_mercy",()=>{
                uint seed=CampHealingInjurySeed();var simulation=CampHealingInjured(seed);string target=CampfireSourceRosterContent.Paladin;
                var candidate=CampHealingMechanicalCondition(simulation.Capture(),target,"Corrupted","mechanical.corrupted");
                var command=new Command("camp.mechanical.corrupted",CampfireSourceRosterContent.Cleric,candidate.Revision,CommandKind.UseHealingRite,target);
                var before=ClericRaw(candidate);var staged=candidate.Copy();
                Require(CampfireSourceScenario.CreateHealingPolicy(seed).Resolve(staged,command)==null,"Mechanical Corrupted source Rite was rejected.");
                var rite=staged.HealingRites.Single();var mercy=staged.MercyHealing.Single();
                Require(rite.ActualGain>0&&rite.Potential==rite.RolledPotential/2&&staged.SourceRadianceUses.Single().AdditionalPotential==0
                    &&staged.SourceAuraHealing.Single().Potential==0&&mercy.Potential==0&&mercy.ActualGain==0&&mercy.AllowanceConsumed
                    &&staged.Lives.Single(x=>x.ActorId==target).Hp==rite.HpAfter&&ClericRaw(candidate)==before,
                    "Corrupted failed separate normal-recovery adjustment or lost consumed zero-gain Mercy.");
                File.WriteAllText(Path.Combine(directory,"campfire-healing-mechanical-corrupted.txt"),
                    "MECHANICAL ONLY: unearned Corrupted application; positive actual paid Rite; each rider adjusted independently; Mercy consumed with gain0. No genuine producer or supported campaign claimed.");
            });
            cases.Add("campfire_healing_mechanical_necrotic_uses_strongest_dr_separate_round_allowance",()=>{
                string paladin=CampfireSourceRosterContent.Paladin,cleric=CampfireSourceRosterContent.Cleric,soldier=CampfireSourceRosterContent.Soldier;
                var simulation=World(CampfireSourceScenario.CreateHealingPolicy());CampHealingBegin(simulation,beneficiaries:new[]{paladin,cleric,soldier});
                var ready=simulation.Capture();var rows=new List<object>();
                // Only the selection and stationarity are genuine. These direct typed packets are explicitly unearned consumer controls.
                foreach(var control in new[]{new{Target=paladin,Raw=1L,Petrified=false,Effective=0L,Consumed=true,Prevented=1L},
                    new{Target=soldier,Raw=1L,Petrified=false,Effective=0L,Consumed=false,Prevented=0L},
                    new{Target=soldier,Raw=2L,Petrified=false,Effective=1L,Consumed=true,Prevented=0L},
                    new{Target=cleric,Raw=1L,Petrified=true,Effective=0L,Consumed=false,Prevented=0L},
                    new{Target=cleric,Raw=2L,Petrified=true,Effective=0L,Consumed=true,Prevented=1L},
                    new{Target=soldier,Raw=4L,Petrified=true,Effective=1L,Consumed=true,Prevented=0L}}) {
                    var staged=control.Petrified?CampHealingMechanicalCondition(ready,control.Target,"Petrified","mechanical.petrified"):ready.Copy();
                    uint random=staged.RandomState;var life=staged.Lives.Single(x=>x.ActorId==control.Target);
                    var damage=SharedTypedDamage.Resolve(staged,"mechanical.necrotic.first",control.Target,"necrotic",control.Raw);
                    Require(damage.Effective==control.Effective&&staged.MercyNecrotic.Length==(control.Consumed?1:0)
                        &&staged.RandomState==random&&staged.Lives.Single(x=>x.ActorId==control.Target).SameAs(life),
                        "Mechanical pre-life necrotic defense stacked DR, consumed zero damage, or settled life/RNG twice.");
                    if(control.Consumed) {
                        var use=staged.MercyNecrotic.Single();
                        Require(use.AllowanceConsumed&&use.DamagePrevented==control.Prevented&&use.Qualification.Round==ready.Encounter.Round,
                            "Necrotic consumption was confused with extra damage prevented or used another round.");
                        var repeat=SharedTypedDamage.Resolve(staged,"mechanical.necrotic.second",control.Target,"necrotic",control.Raw);
                        Require(staged.MercyNecrotic.Length==1&&repeat.Effective==use.DamageWithoutMercy,
                            "Second mechanical packet refreshed the same source/recipient/calendar/round allowance.");
                    }
                    rows.Add(new{scope="MECHANICAL_ONLY_NO_NECROTIC_PRODUCER",control.Target,control.Raw,control.Petrified,
                        damage.Effective,control.Consumed,control.Prevented,genuineDamageProducer=false});
                }
                var healed=CampHealingInjured(CampHealingInjurySeed());CampHealingCommit(healed,CampHealingRite(healed,paladin));
                var independent=healed.Capture().Copy();Require(independent.MercyHealing.Length==1,"Independent-ledger control lacks a genuine consumed healing allowance.");
                var separate=SharedTypedDamage.Resolve(independent,"mechanical.necrotic.after-heal",paladin,"necrotic",1);
                Require(separate.Effective==0&&independent.MercyHealing.Length==1&&independent.MercyNecrotic.Length==1,
                    "Genuine healing consumption incorrectly spent the separate necrotic allowance.");
                File.WriteAllText(Path.Combine(directory,"campfire-healing-mechanical-necrotic.json"),System.Text.Json.JsonSerializer.Serialize(rows,
                    new System.Text.Json.JsonSerializerOptions{WriteIndented=true}));
            });
        }
    }
}
#endif
