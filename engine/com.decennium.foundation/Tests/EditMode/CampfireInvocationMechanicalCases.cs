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
        private static SourceDivineInvocationUse CampInvocationCopyUse(SourceDivineInvocationUse x,int? modifier=null,int? dissonance=null,
            IEnumerable<InvocationHealingRecord> recipients=null)
            =>new SourceDivineInvocationUse(x.CommandId,x.Revision,x.ActorId,x.SourceBindingId,x.SourceRevision,x.CalendarId,x.TurnOrdinal,x.At,x.Choice,
                x.RpBefore,x.ConvictionBefore,dissonance??x.DissonanceBefore,x.Die,modifier??x.Modifier,x.RandomBefore,x.RandomAfter,x.WordsConsumed,
                recipients??x.Recipients,x.CureAt,x.CureOperationId,x.EndedApplicationIds);
        private static void AddCampfireInvocationMechanicalCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_invocation_mechanical_full_hp_cures_and_independent_recovery",()=>{
                string target=CampfireSourceRosterContent.Paladin,cleric=CampfireSourceRosterContent.Cleric;var rows=new List<object>();
                foreach(var preference in new[]{RadianceCurePreference.Frightened,RadianceCurePreference.Poisoned}) {
                    var simulation=CampInvocationAtCleric(1);var original=simulation.Capture();var candidate=original.Copy();
                    candidate=CampHealingMechanicalCondition(candidate,target,preference.ToString(),"invocation.mechanical.eligible");
                    candidate=CampHealingMechanicalCondition(candidate,target,preference.ToString(),"invocation.mechanical.suppressed",suppressed:true);
                    candidate=CampHealingMechanicalCondition(candidate,target,preference.ToString(),"invocation.mechanical.protected",curable:false);
                    var command=CampInvocation(simulation,new[]{target,cleric},target,preference);string before=ClericRaw(candidate);var staged=candidate.Copy();
                    Require(CampfireSourceScenario.CreateInvocationPolicy(1).Resolve(staged,command)==null,
                        "Allocated full-HP Invocation cure failed the paid resolver.");
                    var use=staged.SourceInvocation.Uses.Single();var journal=ConditionHistory.Restore(staged.Conditions.Single(x=>x.Target==target));
                    Require(use.Recipients.All(x=>x.ActualGain==0)&&use.EndedApplicationIds.SequenceEqual(new[]{"invocation.mechanical.eligible","invocation.mechanical.suppressed"})
                        &&use.CureOperationId==command.Id+".invocation.cure"&&use.Choice.CureTargetId==target
                        &&journal.Ledger.Applications.Single(x=>x.Id=="invocation.mechanical.protected").Present(journal.Ledger.Now)
                        &&staged.HealingRites.Length==0&&staged.SourceRadianceUses.Length==0&&staged.SourceAuraHealing.Length==0&&staged.MercyHealing.Length==0
                        &&staged.ResonancePools.Single(x=>x.ActorId==cleric).Current==6&&ClericRaw(candidate)==before,
                        "Invocation borrowed Rite's positive-base gate, cured protected components, fabricated riders or mutated the arranged input.");
                    rows.Add(new{scope="MECHANICAL_ONLY_UNEARNED_CONDITIONS",preference=preference.ToString(),zeroBaseGain=true,ended=use.EndedApplicationIds,genuineProducer=false});
                }
                uint seed=CampInvocationInjurySeed();var injured=CampInvocationInjured(seed);var corrupted=CampHealingMechanicalCondition(injured.Capture(),target,"Corrupted","invocation.mechanical.corrupted");
                var useCommand=CampInvocation(injured);var policy=CampfireSourceScenario.CreateInvocationPolicy(seed);
                Require(policy.Resolve(corrupted,useCommand)==null,"Allocated Corrupted Invocation control failed paid source resolution.");
                var invocation=corrupted.SourceInvocation.Uses.Single();var recipient=invocation.Recipients.Single(x=>x.TargetId==target);
                var mercy=corrupted.MercyHealing.Single(x=>x.Qualification.TargetId==target);
                Require(recipient.Potential==invocation.RequestedHealing/2&&recipient.ActualGain>0&&mercy.BaseGain==recipient.ActualGain
                    &&mercy.Potential==0&&mercy.ActualGain==0&&mercy.AllowanceConsumed
                    &&corrupted.HealingRites.Length==0&&corrupted.SourceRadianceUses.Length==0&&corrupted.SourceAuraHealing.Length==0,
                    "Invocation recovery and separate Mercy recovery were not independently adjusted.");
                File.WriteAllText(Path.Combine(directory,"campfire-invocation-mechanical-cure-controls.json"),System.Text.Json.JsonSerializer.Serialize(rows,
                    new System.Text.Json.JsonSerializerOptions{WriteIndented=true}));
            });
            cases.Add("campfire_invocation_mechanical_cross_producer_allowance_and_positive_vent",()=>{
                uint seed=CampInvocationInjurySeed();string target=CampfireSourceRosterContent.Paladin,cleric=CampfireSourceRosterContent.Cleric;
                var simulation=CampInvocationInjured(seed);CampInvocationCommit(simulation,CampInvocation(simulation));var genuine=simulation.Capture();
                var use=genuine.SourceInvocation.Uses.Single();var vent=CampInvocationCopyUse(use,dissonance:3);
                Require(vent.DissonanceBefore==3&&vent.DissonanceAfter==2&&vent.ActualVent==1&&vent.ConvictionPaid==2&&use.ActualVent==0,
                    "Mechanical positive vent arithmetic or genuine zero-floor vent changed.");
                var staged=genuine.Copy();int consumed=staged.MercyHealing.Length;
                // Explicitly unearned second Action exposes a same-turn cross-producer edge; this is never adopted as a campaign.
                staged.WorldIntervals=staged.WorldIntervals.Select(x=>x.ActorId==cleric
                    ?new WorldIntervalRecord(x.ActorId,x.LastStart,x.MovementSpent,false,false,x.ReactionAvailable,x.Interactions):x).ToArray();
                var command=new Command("invocation.mechanical.following-rite",cleric,staged.Revision,CommandKind.UseHealingRite,target);
                Require(CampfireSourceScenario.CreateInvocationPolicy(seed).Resolve(staged,command)==null
                    &&staged.HealingRites.Single().ActualGain>0&&staged.MercyHealing.Length==consumed
                    &&staged.MercyHealing.Single(x=>x.Qualification.TargetId==target).ProducerCommandId==use.CommandId,
                    "Switching from Invocation to Rite reset an already consumed Mercy source/recipient/calendar-round allowance.");
                Require(genuine.HealingRites.Length==0&&genuine.WorldIntervals.Single(x=>x.ActorId==cleric).ActionSpent,
                    "Mechanical second-Action control modified the genuine paid history.");
                File.WriteAllLines(Path.Combine(directory,"campfire-invocation-mechanical-allowance-vent.txt"),new[]{
                    "MECHANICAL ONLY: unearned second Action after actual Invocation exercises shared Mercy allowance with paid Rite. No real second-Action producer or supported continuation is claimed.",
                    "Positive Dissonance3->2 is a source-use record arithmetic control, not an actual121 paid event. Genuine121 initial/current Dissonance remains0; strict forgery control separately rejects invented positive history."});
            });
        }
    }
}
#endif
