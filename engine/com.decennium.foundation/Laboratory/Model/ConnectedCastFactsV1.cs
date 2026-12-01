#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        // Fixed shapes depend on the submitted spell, never on a hidden consumer or effect record.
        // GPT Part 3 clarification of FIELD_POLICY_DECISIONS_05 correction 3 applies even on fallback.
        private static bool ProtectedCastFactV1(Command c,string key)
            =>key=="cast.purify.removals"||c.SpellCast?.SpellId=="guidance"
                &&(key.StartsWith("cast.effect.end.",StringComparison.Ordinal)||key=="cast.effect.recorded-present-now");
        private static bool CastLotAccessV1(Snapshot s,Authority observation,string id)
        {
            if(PhysicalItemV1(s,observation,id)==null)return false;
            var lot=s.Work.Lots.SingleOrDefault(x=>x.Id==id);
            var item=s.InventoryLots.SingleOrDefault(x=>x.LotId==id);
            return lot!=null&&item!=null&&observation.MayUseInventory(item.OwnerId)&&observation.Controls(lot.CustodianId)
                &&!InSelectedCache(lot)&&!IsSelectedTrapInventory(s,id);
        }
        private static bool CastDispelAccessV1(Snapshot s,Authority observation,string actor)
            =>OwnSettlementFactAccessV1(s,observation,actor)&&s.BishopEntry!=null&&BishopProfile.Earned(s);
        private static SpellCastRecord CastProofV1(Snapshot s,Command c,CommandReceipt receipt)
        {
            var cast=s.SpellCasts.SingleOrDefault(x=>x.CommandId==receipt.Id&&x.Revision==receipt.Revision);
            if(cast==null||c.SpellCast==null||cast.ActorId!=c.Actor||cast.TargetId!=c.Target||cast.SpellId!=c.SpellCast.SpellId
                ||cast.FocusItemId!=c.SpellCast.FocusItemId||cast.WillingTarget!=c.SpellCast.WillingTarget||cast.FocusedDcElected!=c.SpellCast.ElectFocusedDc
                ||!s.KnownSpells.Any(x=>x.ActorId==c.Actor&&x.SpellId==cast.SpellId&&x.AcquiredRevision==cast.KnownAcquiredRevision))
                throw new InvalidOperationException("Required owned cast/repertoire binding is missing.");
            var activity=MagicActivityFactV1(s,c,receipt,CastingActivityKind.Spell);MagicContextFactV1(s,activity);
            if(!activity.Turn.SameAs(cast.Turn)||activity.At!=cast.At)throw new InvalidOperationException("Cast has a different activity origin.");
            return cast;
        }
        private static BishopDispelRecord CastDispelProofV1(Snapshot s,SpellCastRecord cast)
        {
            var dispel=s.BishopEntry.Dispels.SingleOrDefault(x=>x.CommandId==cast.CommandId&&x.Revision==cast.Revision);
            if(dispel==null||dispel.ActorId!=cast.ActorId||dispel.ObservationId!=cast.TargetId||dispel.At!=cast.At
                ||cast.SpellId!=BishopProfile.Dispel||cast.Rank!=2||cast.ClassLevel!=3||cast.BaseRp!=3||cast.EffectId!="")
                throw new InvalidOperationException("Required opaque Dispel binding is missing.");
            var ended=s.SpellEffects.SingleOrDefault(x=>x.Id==dispel.EndedEffectId);
            var original=MagicEffectProofV1(s,ended);
            var detection=s.SpellEffects.SingleOrDefault(x=>x.Id==dispel.DetectionEffectId);MagicEffectProofV1(s,detection);
            if(ended.SpellId!="guidance"||ended.CasterId!=cast.ActorId||ended.EndReason!=SpellEffectEndReason.Dispelled
                ||ended.EndCauseId!=cast.CommandId||ended.EndRevision!=cast.Revision||ended.EndedAt!=cast.At
                ||original.CommandId!=dispel.OriginalCastId||original.Revision!=dispel.OriginalCastRevision
                ||original.ActorId!=cast.ActorId||original.Rank!=0||original.Revision>=cast.Revision
                ||detection.SpellId!="detect-magic"||detection.CasterId!=cast.ActorId||detection.CastRevision>=cast.Revision
                ||detection.StartedAt>cast.At||detection.ExpiresAt<=cast.At||detection.EndRevision!=0&&detection.EndRevision<=cast.Revision)
                throw new InvalidOperationException("Dispel does not bind the recorded detection and ending.");
            return dispel;
        }
        // Consequence event IDs are not command IDs. These selectors mirror the finite native
        // evidence distinction, without invoking Validate, replay, condition folding or eligibility.
        private static CommandReceipt CastEndingProofV1(Snapshot s,SpellEffectRecord effect)
        {
            if(!effect.EndedAt.HasValue||effect.EndedAt.Value<effect.StartedAt||effect.EndedAt.Value>s.RuleClock
                ||effect.EndRevision<effect.CastRevision||effect.EndRevision>s.Revision
                ||effect.EndReason==SpellEffectEndReason.Expired&&effect.EndedAt.Value!=effect.ExpiresAt)
                throw new InvalidOperationException("Spell ending has an invalid time or revision.");
            bool consequence=effect.EndReason==SpellEffectEndReason.Incapacitated||effect.EndReason==SpellEffectEndReason.Dead;
            if(consequence&&(effect.EndCauseId==SpellCastingProfile.LifeEndingCause(effect.EndRevision,effect.CasterId)
                ||s.Conditions.Any(x=>x.Target==effect.CasterId&&x.Operations.Any(o=>o.Id==effect.EndCauseId)))) {
                if(!s.Receipts.Any(x=>x.Revision==effect.EndRevision))throw new InvalidOperationException("Missing consequence receipt.");
                return null; // No public receipt identity is inferred from a synthetic event.
            }
            return MagicProofReceiptV1(s,effect.EndCauseId,effect.EndRevision);
        }
        private static IReadOnlyList<ExpeditionFactV1> ProjectCastAssessmentFactsV1(Snapshot s,Command c,
            Authority observation,Authority authority,CommandReceipt receipt,bool conflict)
        {
            var facts=new List<ExpeditionFactV1>();
            foreach(string key in CastFactKeysV1) {
                var definition=CastFactDefinitionsV1[key];
                void Absent(ExpeditionFactAvailabilityV1 a=ExpeditionFactAvailabilityV1.NotApplicable)=>facts.Add(new ExpeditionFactV1(definition,a));
                void Present(ExpeditionValueV1 value,CommandReceipt cause=null) {
                    bool current=definition.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentContinuation;
                    facts.Add(new ExpeditionFactV1(definition,current?ExpeditionFactAvailabilityV1.ObservedCurrent:ExpeditionFactAvailabilityV1.Retained,
                        value,causes:current||cause==null?null:new[]{new ExpeditionFactCauseV1(cause.Id,cause.Revision)}));
                }
                try {
                    if(ProtectedCastFactV1(c,key)||conflict||!OwnPhysicalActorV1(s,observation,c.Actor)
                        ||receipt!=null&&(authority==null||receipt.Principal!=authority.Principal||receipt.Id!=c.Id||receipt.Fingerprint!=c.Fingerprint)) {
                        Absent(ExpeditionFactAvailabilityV1.Withheld);continue;
                    }
                    if(CurrentMagicKeyV1(key)) {facts.AddRange(ProjectCurrentMagicFactV1(s,c.Actor,observation,definition));continue;}
                    if(!OwnCastingFactAccessV1(s,observation,c.Actor)||!OwnRepertoireFactAccessV1(s,observation,c.Actor)
                        ||c.SpellCast==null||!s.KnownSpells.Any(x=>x.ActorId==c.Actor&&x.SpellId==c.SpellCast.SpellId)) {
                        Absent(ExpeditionFactAvailabilityV1.Withheld);continue;
                    }
                    string spell=c.SpellCast.SpellId;
                    bool dispel=spell==BishopProfile.Dispel,purify=spell=="purify-food-and-drink",spare=spell=="spare-the-dying";
                    bool effectKey=key.StartsWith("cast.effect.",StringComparison.Ordinal),dispelKey=key.StartsWith("cast.dispel.",StringComparison.Ordinal);
                    bool persistent=spell=="arcane-ward"||spell=="guidance"||spell=="sanctuary"||spell=="detect-magic";
                    if(effectKey&&!persistent||dispelKey&&!dispel||key.StartsWith("cast.spare.",StringComparison.Ordinal)&&!spare
                        ||key=="cast.purify.batch-amount"&&!purify) {Absent();continue;}
                    if(effectKey||key=="cast.target"||key.StartsWith("cast.spare.",StringComparison.Ordinal)||key=="cast.purify.batch-amount"||dispelKey) {
                        bool allowed=dispel?CastDispelAccessV1(s,observation,c.Actor):purify?CastLotAccessV1(s,observation,c.Target):OwnPhysicalActorV1(s,observation,c.Target);
                        if(!allowed) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                    }
                    if(key=="cast.purify.batch-amount"&&!OwnedPhysicalLotUnitV1(s,observation,
                        s.InventoryLots.SingleOrDefault(x=>x.LotId==c.Target),s.Work.Lots.SingleOrDefault(x=>x.Id==c.Target))) {
                        Absent(ExpeditionFactAvailabilityV1.Withheld);continue;
                    }
                    if(key.StartsWith("cast.focus.",StringComparison.Ordinal)&&c.SpellCast.FocusItemId!=""
                        &&PhysicalItemV1(s,observation,c.SpellCast.FocusItemId)==null) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                    if(definition.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval) {Absent(ExpeditionFactAvailabilityV1.NotRetained);continue;}
                    if(receipt==null) {Absent();continue;}
                    var cast=CastProofV1(s,c,receipt);
                    if(dispel&&(dispelKey||key=="cast.target")) {
                        var record=CastDispelProofV1(s,cast);
                        Present(key=="cast.dispel.ended"?ExpeditionValueV1.OfBoolean(true):key=="cast.dispel.at"?ExpeditionValueV1.OfTime(record.At)
                            :ExpeditionValueV1.OfIdentity(record.ObservationId),receipt);continue;
                    }
                    if(effectKey) {
                        var effect=s.SpellEffects.SingleOrDefault(x=>x.Id==cast.EffectId);
                        bool causeKey=key=="cast.effect.end.cause"||key=="cast.effect.end.revision";
                        if(causeKey&&(effect==null||!effect.Present&&!s.Receipts.Any(x=>x.Id==effect.EndCauseId&&x.Revision==effect.EndRevision
                            &&authority!=null&&x.Principal==authority.Principal))) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                        var original=MagicEffectProofV1(s,effect);
                        if(original.CommandId!=cast.CommandId||original.Revision!=cast.Revision)throw new InvalidOperationException("Cast references a different effect.");
                        if(key.StartsWith("cast.effect.end.",StringComparison.Ordinal)) {
                            if(effect.Present) {Absent();continue;}
                            var proof=CastEndingProofV1(s,effect);var cause=proof==null?null:MagicDisclosedCauseV1(proof,authority);
                            if(causeKey&&cause==null) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                            Present(key=="cast.effect.end.reason"?ExpeditionValueV1.OfSpellEffectEndReason(effect.EndReason)
                                :key=="cast.effect.end.at"?ExpeditionValueV1.OfTime(effect.EndedAt.Value)
                                :key=="cast.effect.end.cause"?ExpeditionValueV1.OfIdentity(cause.Id):ExpeditionValueV1.OfInteger(cause.Revision),cause);continue;
                        }
                        if(key.StartsWith("cast.effect.expiry-origin.",StringComparison.Ordinal)) {
                            if(effect.ExpiryTurn==null)Absent();else Present(MagicOriginFactV1(effect.ExpiryTurn,key.Substring("cast.effect.expiry-origin.".Length)),receipt);
                            continue;
                        }
                        Present(key=="cast.effect.id"?ExpeditionValueV1.OfIdentity(effect.Id)
                            :key=="cast.effect.started-at"?ExpeditionValueV1.OfTime(effect.StartedAt)
                            :key=="cast.effect.expires-at"?ExpeditionValueV1.OfTime(effect.ExpiresAt)
                            :key=="cast.effect.expiry-kind"?ExpeditionValueV1.OfSpellExpiryKind(effect.ExpiryKind)
                            :key=="cast.effect.requires-concentration"?ExpeditionValueV1.OfBoolean(effect.RequiresConcentration)
                            :key=="cast.effect.recorded-present-now"?ExpeditionValueV1.OfBoolean(effect.Present)
                            :throw new InvalidOperationException("Unknown cast effect field."),receipt);continue;
                    }
                    if(key.StartsWith("cast.origin.",StringComparison.Ordinal)) {Present(MagicOriginFactV1(cast.Turn,key.Substring("cast.origin.".Length)),receipt);continue;}
                    if(key=="cast.focus.item"&&cast.FocusItemId=="") {Absent();continue;}
                    ExpeditionValueV1 value;
                    switch(key) {
                        case "cast.spell":value=ExpeditionValueV1.OfIdentity(cast.SpellId);break;
                        case "cast.target":value=ExpeditionValueV1.OfIdentity(cast.TargetId);break;
                        case "cast.known-acquired-revision":value=ExpeditionValueV1.OfInteger(cast.KnownAcquiredRevision);break;
                        case "cast.class-level":value=ExpeditionValueV1.OfInteger(cast.ClassLevel);break;
                        case "cast.rank":value=ExpeditionValueV1.OfInteger(cast.Rank);break;
                        case "cast.at":value=ExpeditionValueV1.OfTime(cast.At);break;
                        case "cast.rp.before":value=ExpeditionValueV1.OfInteger(cast.RpBefore);break;
                        case "cast.rp.base-paid":value=ExpeditionValueV1.OfInteger(cast.BaseRp);break;
                        case "cast.rp.surcharge-paid":value=ExpeditionValueV1.OfInteger(cast.Surcharge);break;
                        case "cast.rp.after":value=ExpeditionValueV1.OfInteger(cast.RpAfter);break;
                        case "cast.dissonance.before":value=ExpeditionValueV1.OfInteger(cast.DissonanceBefore);break;
                        case "cast.dissonance.after":value=ExpeditionValueV1.OfInteger(cast.DissonanceAfter);break;
                        case "cast.refrain.applied":value=ExpeditionValueV1.OfInteger(cast.AppliedRefrain);break;
                        case "cast.focused-dc-elected":value=ExpeditionValueV1.OfBoolean(cast.FocusedDcElected);break;
                        case "cast.stance-revision":value=ExpeditionValueV1.OfInteger(cast.StanceRevision);break;
                        case "cast.willing-target-elected":value=ExpeditionValueV1.OfBoolean(cast.WillingTarget);break;
                        case "cast.focus.item":value=ExpeditionValueV1.OfIdentity(cast.FocusItemId);break;
                        case "cast.focus.held":value=ExpeditionValueV1.OfBoolean(cast.FocusHeld);break;
                        default:throw new InvalidOperationException("Unknown cast field.");
                    }
                    Present(value,receipt);
                } catch(Exception ex) when(ex is ArgumentException||ex is InvalidOperationException||ex is OverflowException) {
                    Absent(ExpeditionFactAvailabilityV1.ProjectionUnavailable);
                }
            }
            return facts;
        }
    }
}
#endif
