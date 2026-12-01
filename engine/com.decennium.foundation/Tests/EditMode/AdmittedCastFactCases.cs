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
        private static ExpeditionAssessmentV1 ReadCastFactsV1(ConnectedExpeditionSession session,Command c)
        {
            var before=Bytes(CastingSimulation(session));var read=session.AssessCommandV1(ExpeditionSeat.Player,c,ShortRestCapture(session).Revision);
            Require(read.KnownFacts.Select(x=>x.Key).Distinct().Count()==67
                &&read.KnownFacts.All(x=>x.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable&&x.Availability!=ExpeditionFactAvailabilityV1.Immediate),
                "Cast fact failed: "+c.Id+"/"+string.Join(",",read.KnownFacts.Where(x=>x.Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable).Select(x=>x.Key)));
            Require(before.SequenceEqual(Bytes(CastingSimulation(session))),"Cast explanation changed canonical state.");
            Require(read.KnownFacts.Where(x=>x.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval).All(x=>
                x.Availability==ExpeditionFactAvailabilityV1.NotRetained||x.Availability==ExpeditionFactAvailabilityV1.Withheld||x.Availability==ExpeditionFactAvailabilityV1.NotApplicable),
                "Cast assessment invented an actual transaction carrier.");
            Require(OperatorFact(read,"cast.purify.removals").Availability==ExpeditionFactAvailabilityV1.Withheld,"Cast disclosed contamination existence.");
            return read;
        }
        private static IReadOnlyList<ExpeditionFactV1> ProbeCastFactsV1(Command c,Snapshot state,Authority observation)
        {
            var type=typeof(ConnectedExpeditionSession);var owner=(Authority)type.GetField("PlayerGrant",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
            return (IReadOnlyList<ExpeditionFactV1>)type.GetMethod("ProjectCastAssessmentFactsV1",BindingFlags.Static|BindingFlags.NonPublic)
                .Invoke(null,new object[]{state,c,observation,owner,state.Receipts.SingleOrDefault(x=>x.Id==c.Id&&x.Principal==owner.Principal),false});
        }
        private static void AssertGuidanceCastProtectedV1(IEnumerable<ExpeditionFactV1> facts)
        {
            var fields=facts.Where(x=>x.Key.StartsWith("cast.effect.end.")||x.Key=="cast.effect.recorded-present-now").ToArray();
            Require(fields.Length==5&&fields.All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld&&x.Value==null&&x.Values==null&&x.Causes.Count==0),
                "Guidance cast-history shape disclosed hidden consumption or ending.");
        }
        private static void AssertInstantCastFactsV1(ConnectedExpeditionSession session,Command c)
        {
            var read=ReadCastFactsV1(session,c);
            Require(read.Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted&&OperatorFact(read,"cast.spell").Value.Identity==c.SpellCast.SpellId,
                "Committed instant spell lost its receipt.");
            if(c.SpellCast.SpellId=="spare-the-dying") {
                Require(OperatorFact(read,"cast.focus.item").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                    &&OperatorFact(read,"cast.focus.held").Value.Boolean==false
                    &&OperatorFact(read,"cast.spare.stable-after").Availability==ExpeditionFactAvailabilityV1.NotRetained
                    &&OperatorFact(read,"cast.spare.hp-after").Availability==ExpeditionFactAvailabilityV1.NotRetained
                    &&OperatorFact(read,"cast.rp.base-paid").Value.Integer==0,"Spare leaked current life as original stabilization or lost free/no-focus facts.");
            } else if(c.SpellCast.SpellId=="purify-food-and-drink") {
                Require(OperatorFact(read,"cast.purify.batch-amount").Availability==ExpeditionFactAvailabilityV1.NotRetained
                    &&OperatorFact(read,"cast.rp.base-paid").Value.Integer==2,"Purify invented historical amount or changed actual payment.");
            } else {
                Require(OperatorFact(read,"cast.dispel.observation").Value.Identity==c.Target
                    &&OperatorFact(read,"cast.target").Value.Identity==c.Target&&OperatorFact(read,"cast.dispel.ended").Value.Boolean==true
                    &&OperatorFact(read,"cast.rp.base-paid").Value.Integer==3,"Dispel lost safe opaque historical outcome when its target ended.");
                var native=ShortRestCapture(session).BishopEntry.Dispels.Single(x=>x.CommandId==c.Id);
                Require(read.KnownFacts.Where(x=>x.Value?.Kind==ExpeditionValueKindV1.Identity).All(x=>x.Value.Identity!=native.EndedEffectId
                    &&x.Value.Identity!=native.OriginalCastId),"Opaque Dispel exposed private original source/effect identity.");
            }
        }
        private static void AddAdmittedCastFactCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_cast_facts_genuine_earned_restore_replay_and_privacy",()=> {
                string first=Path.Combine(directory,"cast-first"),second=Path.Combine(directory,"cast-replay");Directory.CreateDirectory(first);Directory.CreateDirectory(second);
                var a=RunMagicUtilityPathV1(first);var b=RunMagicUtilityPathV1(second);
                Require(Bytes(CastingSimulation(a)).SequenceEqual(Bytes(CastingSimulation(b))),"Casting route replay changed state.");
                var state=ShortRestCapture(a);var owner=(Authority)typeof(ConnectedExpeditionSession).GetField("PlayerGrant",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
                foreach(var cast in state.SpellCasts) {
                    var c=CommandHistory.Read(state.Receipts.Single(x=>x.Id==cast.CommandId));var read=ReadCastFactsV1(a,c);
                    Require(OperatorFactSignature(read)==OperatorFactSignature(ReadCastFactsV1(b,c)),"Replayed cast facts differ.");
                    var before=Bytes(CastingSimulation(a));Require(a.Submit(ExpeditionSeat.Player,c).Response==ExpeditionResponse.Duplicate
                        &&before.SequenceEqual(Bytes(CastingSimulation(a))),"Cast exact retry paid or rolled twice.");
                    if(c.SpellCast.SpellId=="guidance") {
                        AssertGuidanceCastProtectedV1(read.KnownFacts);
                        Require(OperatorFact(read,"cast.known-acquired-revision").Value.Integer==0
                            &&OperatorFact(read,"cast.focus.item").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                            &&OperatorFact(read,"cast.focus.held").Value.Boolean==false
                            &&OperatorFact(read,"cast.effect.expires-at").Value.Time==cast.At.AddSeconds(60),"Guidance lost genesis/no-focus/source-duration facts.");
                        // Detached paired controls, not genuine hidden-consumption producers or supported saves.
                        var effect=state.SpellEffects.Single(x=>x.CastId==c.Id);
                        foreach(var reason in new[]{SpellEffectEndReason.GuidanceConsumed,SpellEffectEndReason.Expired}) {
                            var changed=state.Copy();changed.SpellEffects=state.SpellEffects.Select(x=>x.Id==effect.Id
                                ?effect.End("cast.protected-ending",state.Revision,reason==SpellEffectEndReason.Expired?effect.ExpiresAt:state.RuleClock,reason):x).ToArray();
                            AssertGuidanceCastProtectedV1(ProbeCastFactsV1(c,changed,owner));
                        }
                        var missing=state.Copy();missing.SpellEffects=state.SpellEffects.Where(x=>x.Id!=effect.Id).ToArray();
                        AssertGuidanceCastProtectedV1(ProbeCastFactsV1(c,missing,owner));missing.SpellCasts=Array.Empty<SpellCastRecord>();
                        AssertGuidanceCastProtectedV1(ProbeCastFactsV1(c,missing,owner));
                        var fallback=(IReadOnlyList<ExpeditionFactV1>)typeof(ConnectedExpeditionSession).GetMethod("UnavailableRequestedFactsV1",BindingFlags.Static|BindingFlags.NonPublic)
                            .Invoke(null,new object[]{c,ExpeditionFactAvailabilityV1.ProjectionUnavailable,true,true});AssertGuidanceCastProtectedV1(fallback);
                    } else {
                        Require(OperatorFact(read,"cast.effect.end.reason").Value.Code=="Voluntary"
                            &&OperatorFact(read,"cast.effect.recorded-present-now").Value.Boolean==false
                            &&OperatorFact(read,"cast.effect.end.cause").Value.Identity=="utility.facts.end"
                            &&OperatorFact(read,"cast.effect.expires-at").Value.Time==cast.At.AddSeconds(600),"Detect history lost actual voluntary ending or source deadline.");
                        var effect=state.SpellEffects.Single(x=>x.CastId==c.Id);
                        var foreign=state.Copy();foreign.Receipts=state.Receipts.Select(x=>x.Copy()).ToArray();foreign.Receipts.Single(x=>x.Id==effect.EndCauseId).Principal="foreign-ending";
                        var rows=ProbeCastFactsV1(c,foreign,owner);
                        Require(rows.Single(x=>x.Key=="cast.effect.end.reason").Value.Code=="Voluntary"
                            &&rows.Single(x=>x.Key=="cast.effect.end.cause").Availability==ExpeditionFactAvailabilityV1.Withheld
                            &&rows.Single(x=>x.Key=="cast.effect.end.revision").Availability==ExpeditionFactAvailabilityV1.Withheld,
                            "Foreign ending cause leaked or suppressed safe scalar.");
                        var missing=state.Copy();missing.Receipts=state.Receipts.Where(x=>x.Id!=effect.EndCauseId).ToArray();rows=ProbeCastFactsV1(c,missing,owner);
                        Require(rows.Single(x=>x.Key=="cast.effect.end.cause").Availability==ExpeditionFactAvailabilityV1.Withheld
                            &&rows.Single(x=>x.Key=="cast.effect.end.reason").Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable,
                            "Missing protected cause disclosed integrity or fabricated ending proof.");
                    }
                }
                var restored=NewWorkControlExpedition();restored.Restore(Path.Combine(first,"magic-utility-focused.ddsave"));
                var active=ShortRestCapture(restored);var detect=CommandHistory.Read(active.Receipts.Single(x=>x.Id=="utility.facts.detect"));var activeRead=ReadCastFactsV1(restored,detect);
                Require(activeRead.KnownFacts.Where(x=>x.Key.StartsWith("cast.effect.end.")).All(x=>x.Availability==ExpeditionFactAvailabilityV1.NotApplicable)
                    &&OperatorFact(activeRead,"cast.effect.recorded-present-now").Value.Boolean==true,"Active Detect invented/withheld a nonexistent ending.");
                // Detached consequence proof: a native life-event ID is deliberately not a receipt ID.
                var activeEffect=active.SpellEffects.Single(x=>x.CastId==detect.Id);var lifeEnding=active.Copy();
                lifeEnding.SpellEffects=active.SpellEffects.Select(x=>x.Id==activeEffect.Id?activeEffect.End(
                    SpellCastingProfile.LifeEndingCause(active.Revision,activeEffect.CasterId),active.Revision,active.RuleClock,SpellEffectEndReason.Incapacitated):x).ToArray();
                var lifeFacts=ProbeCastFactsV1(detect,lifeEnding,owner);
                Require(lifeFacts.Single(x=>x.Key=="cast.effect.end.reason").Value.Code=="Incapacitated"
                    &&lifeFacts.Single(x=>x.Key=="cast.effect.end.at").Value.Time==active.RuleClock
                    &&lifeFacts.Where(x=>x.Key=="cast.effect.end.cause"||x.Key=="cast.effect.end.revision").All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld)
                    &&lifeFacts.Where(x=>x.Key.StartsWith("cast.effect.end.")).All(x=>x.Causes.Count==0),
                    "Native life-event ending was rejected or relabeled as a public command receipt.");
                var noTarget=new Authority(owner.Principal,new[]{ClericRpProfile.Actor},inventoryOwners:new[]{ClericRpProfile.Actor});
                var guidance=CommandHistory.Read(state.Receipts.Single(x=>x.Id=="utility.facts.guidance"));var denied=ProbeCastFactsV1(guidance,state,noTarget);
                Require(denied.Single(x=>x.Key=="cast.target").Availability==ExpeditionFactAvailabilityV1.Withheld
                    &&denied.Single(x=>x.Key=="cast.effect.id").Availability==ExpeditionFactAvailabilityV1.Withheld
                    &&denied.Single(x=>x.Key=="cast.spell").Value.Identity=="guidance","Recipient denial leaked effect identity or erased own casting metadata.");
                a.SetSeatEnabled(ExpeditionSeat.Player,false);Require(a.AssessCommandV1(ExpeditionSeat.Player,guidance,state.Revision).KnownFacts.Count==0,
                    "Revoked cast retained observation authority.");
            });
            cases.Add("int05_cast_facts_tactical_ward_expiry_origin",()=> {
                var session=CastingFirstOwnTurn();const string actor=ClericRpProfile.Actor,hero=ConnectedExpeditionSession.Hero;
                var command=new Command("cast.facts.ward",actor,ShortRestCapture(session).Revision,CommandKind.CastKnownSpell,actor,
                    spellCast:new SpellCastRequest("arcane-ward",SpellCastingProfile.FocusId,true));
                CommitVialRoute(session,command);var read=ReadCastFactsV1(session,command);
                Require(OperatorFact(read,"cast.effect.expiry-kind").Value.Code=="NextCasterStart"
                    &&OperatorFact(read,"cast.effect.expiry-origin.actor").Value.Identity==actor
                    &&OperatorFact(read,"cast.effect.expiry-origin.local-start").Value.Integer>OperatorFact(read,"cast.origin.local-start").Value.Integer
                    &&read.KnownFacts.Where(x=>x.Key.StartsWith("cast.effect.end.")).All(x=>x.Availability==ExpeditionFactAvailabilityV1.NotApplicable),
                    "Ward next-own-start origin or active ending shape was lost.");
                string save=Path.Combine(directory,"cast-ward-active.ddsave");session.Save(save);var restored=NewCastingExpedition();restored.Restore(save);
                Require(OperatorFactSignature(read)==OperatorFactSignature(ReadCastFactsV1(restored,command)),"Ward restored origin differs.");
                ClericEnd(session,actor);ClericGuard(session,hero);ClericEnd(session,hero);ClericDefender(session);
                read=ReadCastFactsV1(session,command);
                Require(OperatorFact(read,"cast.effect.end.reason").Value.Code=="Expired"
                    &&OperatorFact(read,"cast.effect.end.at").Value.Time==OperatorFact(read,"cast.effect.expires-at").Value.Time
                    &&OperatorFact(read,"cast.effect.recorded-present-now").Value.Boolean==false,"Ward did not expose its actual native expiry.");
            });
        }
    }
}
#endif
