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
        private static void AddCampfireHealingIntegrityCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_healing_strict_integrity_and_genuine_mercy_range_reentry",()=>{
                uint seed=CampHealingInjurySeed();string cleric=CampfireSourceRosterContent.Cleric;
                var policy=CampfireSourceScenario.CreateHealingPolicy(seed);var codec=new SnapshotCodec();
                var simulation=CampHealingInjured(seed,true,new[]{cleric});CampHealingCommit(simulation,CampHealingRite(simulation,cleric));
                var paid=simulation.Capture();var paidBytes=Bytes(simulation);var rite=paid.HealingRites.Single();var mercy=paid.MercyHealing.Single();
                var rejected=new List<string>();
                void Reject(Snapshot bad,string label,TestOnlySharedWorldPolicy selected=null) {
                    bool denied=false;
                    try {
                        var malformed=codec.Encode(bad);
                        _=new Simulation(selected??policy,codec.Decode(malformed),ExecutionProfile.Laboratory);
                    } catch(ArgumentException) {denied=true;} catch(InvalidDataException) {denied=true;}
                    Require(denied,"Strict source restore accepted malformed "+label+".");
                    Require(paidBytes.SequenceEqual(Bytes(simulation)),"Malformed restore changed the genuine live simulation.");
                    rejected.Add(label);
                }
                // These are malformed negative inputs, never claimed as earned gameplay or supported saves.
                var bad=paid.Copy();
                bad.HealingRites=new[]{new HealingRiteRecord(rite.CommandId,rite.Revision,rite.ActorId,rite.TargetId,rite.SourceId,rite.SourceRevision,
                    rite.TurnOrdinal,rite.At,rite.RpBefore,rite.RpPaid,rite.RpAfter,8,rite.Modifier,rite.Potential,rite.HpBefore,rite.HpAfter,
                    rite.RandomBefore,rite.RandomAfter,rite.WordsConsumed)};
                Require(rite.Die!=8,"Integrity seed must permit a distinct constructible die forgery.");Reject(bad,"Rite die inconsistent with actual RNG");
                bad=paid.Copy();var pool=paid.ResonancePools.Single(x=>x.ActorId==cleric);
                bad.ResonancePools=bad.ResonancePools.Select(x=>x.ActorId==cleric?new ResonancePoolRecord(cleric,pool.Maximum,pool.Current+2,pool.InitialFunding):x).ToArray();
                Reject(bad,"refunded RP without funding");
                bad=paid.Copy();bad.MercyHealing=Array.Empty<SourceMercyHealingRecord>();Reject(bad,"deleted consumed Mercy allowance");
                var q=mercy.Qualification;var wrongRound=new SourceMercyQualification(q.OwnerId,q.TargetId,q.SourceBindingId,q.SelectionCommandId,q.CalendarId,
                    q.Round+1,q.OwnerConscious,q.Allied,q.RecipientLiving,q.Perceived,q.LineOfEffect,q.OwnerX,q.OwnerY,q.TargetX,q.TargetY);
                bad=paid.Copy();bad.MercyHealing=new[]{new SourceMercyHealingRecord(mercy.RiteCommandId,mercy.Revision,mercy.At,wrongRound,
                    mercy.BaseGain,mercy.HpBefore,mercy.Potential,mercy.HpAfter)};Reject(bad,"consumption reassigned to another round");
                var pendingPolicy=CampfireSourceScenario.CreateHealingPolicy(seed);var pending=World(pendingPolicy);
                CampHealingCommit(pending,new Command("camp.integrity.begin",CampfireSourceRosterContent.Paladin,0,CommandKind.BeginFixedEncounter));
                var pendingState=pending.Capture();var offer=pendingState.MercyPending;Require(offer!=null,"Integrity control lacks an actual pending owner start.");
                bad=pendingState.Copy();bad.MercyPending=null;Reject(bad,"deleted required pending start choice",pendingPolicy);
                bad=pendingState.Copy();bad.MercyPending=new MercyStartOfferRecord(offer.OfferId,"camp.not-an-actual-start",offer.StartRevision,
                    offer.SourceActorId,offer.CalendarId,offer.TurnOrdinal,offer.Round,offer.At);Reject(bad,"pending offer with invented start receipt",pendingPolicy);
                bad=pendingState.Copy();bad.MercyPending=new MercyStartOfferRecord(offer.OfferId,offer.StartCommandId,offer.StartRevision,
                    offer.SourceActorId,offer.CalendarId,offer.TurnOrdinal,offer.Round+1,offer.At);Reject(bad,"pending offer reassigned to another round",pendingPolicy);
                string consumption=System.Text.Json.JsonSerializer.Serialize(ClericStoredFields(mercy));
                int turn=paid.Encounter.TurnOrdinal;bool outside=false;
                // All five steps are genuine same-turn movement; the real enemy declines its actual departure OA.
                foreach(var point in new[]{new[]{0,1},new[]{0,2},new[]{0,3},new[]{0,2},new[]{0,1}}) {
                    CampHealingCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:point[0],y:point[1]));
                    var movement=TestOnlyClubAttackPolicy.PendingMove(simulation.Capture());
                    while(movement!=null) {
                        var current=simulation.Capture();
                        CampHealingCommit(simulation,new Command("camp.integrity.decline."+(current.Revision+1),movement.Reactors[movement.ResponseIndex],
                            current.Revision,CommandKind.RespondOpportunityAttack,movement.Id,combat:new CombatRequest(current.Encounter.CurrentTurnId,choice:false)));
                        movement=TestOnlyClubAttackPolicy.PendingMove(simulation.Capture());
                    }
                    var currentState=simulation.Capture();outside|=currentState.Actors.Single(x=>x.Id==cleric).Y==3;
                    Require(currentState.Encounter.TurnOrdinal==turn&&currentState.MercyHealing.Length==1
                        &&consumption==System.Text.Json.JsonSerializer.Serialize(ClericStoredFields(currentState.MercyHealing.Single())),
                        "Genuine aura exit/reentry refreshed or rewrote the same source/recipient/calendar/round allowance.");
                }
                var final=simulation.Capture();var body=final.Actors.Single(x=>x.Id==cleric);
                Require(outside&&body.X==0&&body.Y==1&&final.WorldIntervals.Single(x=>x.ActorId==cleric).ActionSpent
                    &&final.HealingRites.Length==1,"Range reentry control skipped its actual outside checkpoint or fabricated another paid Rite.");
                var bytes=Bytes(simulation);Require(bytes.SequenceEqual(Bytes(new Simulation(policy,codec.Decode(bytes),ExecutionProfile.Laboratory))),
                    "Consumed allowance after genuine range reentry failed strict restore.");
                File.WriteAllLines(Path.Combine(directory,"campfire-healing-integrity.txt"),rejected.Concat(new[]{
                    "Seven malformed negative inputs rejected; no forged history accepted or promoted.",
                    "One genuine paid self Rite, five actual movement steps with lawful OA decline, unchanged consumed Mercy through15ft exit/5ft reentry and strict restore.",
                    "No second paid Rite in the same turn is claimed: the source caster's Action remains spent."}));
            });
        }
    }
}
#endif
