#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static bool OwnCastingFactAccessV1(Snapshot s,Authority observation,string actor)
            =>OwnPhysicalActorV1(s,observation,actor)&&s.ConnectedClericCasting&&actor==ClericRpProfile.Actor;
        // Internal proof does not authorize publishing the referenced receipt identity.
        private static CommandReceipt MagicProofReceiptV1(Snapshot s,string id,long revision)
        {
            var result=s.Receipts.SingleOrDefault(x=>x.Id==id&&x.Revision==revision);
            if(result==null)throw new InvalidOperationException("Required magic receipt binding is missing.");
            return result;
        }
        private static CommandReceipt MagicDisclosedCauseV1(CommandReceipt proof,Authority authority)
            =>authority!=null&&proof.Principal==authority.Principal?proof:null;
        private static CastingActivityRecord MagicActivityFactV1(Snapshot s,Command c,CommandReceipt receipt,CastingActivityKind kind)
        {
            var activity=s.CastingActivities.SingleOrDefault(x=>x.CommandId==receipt.Id&&x.Revision==receipt.Revision);
            if(activity==null||activity.Kind!=kind||activity.Turn.ActorId!=c.Actor)
                throw new InvalidOperationException("Required magic activity binding is missing.");
            return activity;
        }
        private static MagicalActivityContextRecord MagicContextFactV1(Snapshot s,CastingActivityRecord activity)
        {
            if(s.OrdinaryMagic==null)return null;
            var context=s.OrdinaryMagic.Activities.SingleOrDefault(x=>x.CommandId==activity.CommandId&&x.Revision==activity.Revision);
            if(context==null||context.Kind!=activity.Kind||!context.Origin.SameAs(activity.Turn)||context.At!=activity.At)
                throw new InvalidOperationException("Required ordinary magic activity context is missing.");
            return context;
        }
        private static SpellCastRecord MagicEffectProofV1(Snapshot s,SpellEffectRecord effect)
        {
            if(effect==null)throw new InvalidOperationException("Required spell effect is missing.");
            var cast=s.SpellCasts.SingleOrDefault(x=>x.CommandId==effect.CastId&&x.Revision==effect.CastRevision);
            if(cast==null||cast.EffectId!=effect.Id||cast.ActorId!=effect.CasterId||cast.TargetId!=effect.TargetId
                ||cast.SpellId!=effect.SpellId||cast.At!=effect.StartedAt)
                throw new InvalidOperationException("Spell effect does not bind its original cast.");
            var command=CommandHistory.Read(MagicProofReceiptV1(s,cast.CommandId,cast.Revision));
            if(command.Kind!=CommandKind.CastKnownSpell||command.Actor!=cast.ActorId||command.Target!=cast.TargetId
                ||command.SpellCast==null||command.SpellCast.SpellId!=cast.SpellId)
                throw new InvalidOperationException("Spell effect has the wrong original command.");
            return cast;
        }
        private static ExpeditionValueV1 MagicOriginFactV1(SpellTurnIdentity turn,string suffix)
        {
            switch(suffix) {
                case "actor":return ExpeditionValueV1.OfIdentity(turn.ActorId);
                case "epoch":return ExpeditionValueV1.OfIdentity(turn.EpochId);
                case "local-start":return ExpeditionValueV1.OfInteger(turn.LocalStart);
                case "global-start":return ExpeditionValueV1.OfInteger(turn.GlobalStart);
                case "carried-admission-revision":return ExpeditionValueV1.OfInteger(turn.CarriedAdmissionRevision);
                default:throw new InvalidOperationException("Unknown magic origin field.");
            }
        }
        private static IReadOnlyList<ExpeditionFactV1> ProjectMagicUtilityAssessmentFactsV1(Snapshot s,Command c,
            Authority observation,Authority authority,CommandReceipt receipt,bool conflict)
        {
            var facts=new List<ExpeditionFactV1>();
            foreach(string key in MagicUtilityFactKeysV1(c.Kind)) {
                var definition=MagicUtilityFactDefinitionsV1[key];
                void Absent(ExpeditionFactAvailabilityV1 a=ExpeditionFactAvailabilityV1.NotApplicable)=>facts.Add(new ExpeditionFactV1(definition,a));
                void Present(ExpeditionValueV1 value,CommandReceipt cause=null) {
                    bool current=definition.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentObservation||definition.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentContinuation;
                    facts.Add(new ExpeditionFactV1(definition,current?ExpeditionFactAvailabilityV1.ObservedCurrent:ExpeditionFactAvailabilityV1.Retained,
                        value,causes:current||cause==null?null:new[]{new ExpeditionFactCauseV1(cause.Id,cause.Revision)}));
                }
                try {
                    if(conflict||!OwnPhysicalActorV1(s,observation,c.Actor)
                        ||receipt!=null&&(authority==null||receipt.Principal!=authority.Principal||receipt.Id!=c.Id||receipt.Fingerprint!=c.Fingerprint)) {
                        Absent(ExpeditionFactAvailabilityV1.Withheld);continue;
                    }
                    if(CurrentMagicKeyV1(key)) {facts.AddRange(ProjectCurrentMagicFactV1(s,c.Actor,observation,definition));continue;}
                    if(!OwnCastingFactAccessV1(s,observation,c.Actor)) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                    if(c.Kind==CommandKind.FocusDetectedAura) {
                        // Only the existing opaque current aura projection crosses this boundary.
                        bool needsAura=key.StartsWith("aura.current.",StringComparison.Ordinal)||key=="aura.focus.school"||key=="aura.focus.cell-at-attempt";
                        var aura=needsAura?TestOnlySharedWorldPolicy.ObserveCasting(s,c.Actor).Auras.SingleOrDefault(x=>x.ObservationId==c.Target):null;
                        if(needsAura&&aura==null) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                        if(key.StartsWith("aura.current.",StringComparison.Ordinal)) {
                            if(key=="aura.current.school") {
                                if(aura.SchoolCategory=="Unavailable")Absent(ExpeditionFactAvailabilityV1.Withheld);
                                else if(aura.SchoolCategory=="")Absent();else Present(ExpeditionValueV1.OfPublicSchoolV1(aura.SchoolCategory));
                            } else Present(key=="aura.current.observation"?ExpeditionValueV1.OfIdentity(aura.ObservationId)
                                :key=="aura.current.cell"?ExpeditionValueV1.OfGridCell(new CombatCell(aura.X,aura.Y))
                                :key=="aura.current.focused"?ExpeditionValueV1.OfBoolean(aura.Focused):throw new InvalidOperationException("Unknown aura fact."));
                            continue;
                        }
                        if(definition.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval) {Absent(ExpeditionFactAvailabilityV1.NotRetained);continue;}
                        if(receipt==null) {Absent();continue;}
                        var focus=s.DetectMagicFocuses.SingleOrDefault(x=>x.CommandId==receipt.Id&&x.Revision==receipt.Revision);
                        if(focus==null||focus.ActorId!=c.Actor||focus.ObservationId!=c.Target)throw new InvalidOperationException("Required paid focus is missing.");
                        var activity=MagicActivityFactV1(s,c,receipt,CastingActivityKind.DetectFocus);MagicContextFactV1(s,activity);
                        if(!focus.Turn.SameAs(activity.Turn)||focus.At!=activity.At)throw new InvalidOperationException("Focus has a different activity origin.");
                        var detection=s.SpellEffects.SingleOrDefault(x=>x.Id==focus.DetectionEffectId);
                        var observed=s.SpellEffects.SingleOrDefault(x=>x.Id==focus.ObservedEffectId);
                        MagicEffectProofV1(s,detection);MagicEffectProofV1(s,observed);
                        if(detection.CasterId!=c.Actor||detection.SpellId!="detect-magic"||detection.StartedAt>focus.At||detection.ExpiresAt<=focus.At
                            ||observed.StartedAt>focus.At||observed.ExpiresAt<=focus.At)throw new InvalidOperationException("Focus effect proof has invalid time or detector.");
                        if(key=="aura.focus.school"&&(focus.SchoolWithheld||aura.SchoolCategory=="Unavailable"||aura.SchoolCategory=="")) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                        Present(key=="aura.focus.observation"?ExpeditionValueV1.OfIdentity(focus.ObservationId)
                            :key=="aura.focus.at"?ExpeditionValueV1.OfTime(focus.At)
                            :key=="aura.focus.school"?ExpeditionValueV1.OfPublicSchoolV1(focus.BroadSchool)
                            :MagicOriginFactV1(focus.Turn,key.Substring("aura.focus.origin.".Length)),receipt);continue;
                    }
                    if(c.Kind==CommandKind.EndSpellConcentration) {
                        if(!OwnRepertoireFactAccessV1(s,observation,c.Actor)) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                        var effect=s.SpellEffects.SingleOrDefault(x=>x.Id==c.Target&&x.CasterId==c.Actor);
                        if(effect==null) {
                            // No independently authorized recipient can be established from a missing effect.
                            Absent(ExpeditionFactAvailabilityV1.Withheld);continue;
                        }
                        if(!OwnPhysicalActorV1(s,observation,effect.TargetId)) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                        if(definition.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval) {Absent(ExpeditionFactAvailabilityV1.NotRetained);continue;}
                        if(receipt==null) {Absent();continue;}
                        if(key.StartsWith("concentration.end.original-cast",StringComparison.Ordinal)
                            &&!s.Receipts.Any(x=>x.Id==effect.CastId&&x.Revision==effect.CastRevision&&authority!=null&&x.Principal==authority.Principal)) {
                            Absent(ExpeditionFactAvailabilityV1.Withheld);continue;
                        }
                        if(effect.EndCauseId!=receipt.Id||effect.EndRevision!=receipt.Revision||effect.EndReason!=SpellEffectEndReason.Voluntary
                            ||!effect.EndedAt.HasValue||!effect.RequiresConcentration)throw new InvalidOperationException("Concentration does not bind this actual voluntary end.");
                        var cast=MagicEffectProofV1(s,effect);
                        if(!s.KnownSpells.Any(x=>x.ActorId==c.Actor&&x.SpellId==cast.SpellId&&x.AcquiredRevision==cast.KnownAcquiredRevision))
                            throw new InvalidOperationException("Concentration cast has no matching owned repertoire.");
                        var original=MagicDisclosedCauseV1(MagicProofReceiptV1(s,effect.CastId,effect.CastRevision),authority);
                        if(key.StartsWith("concentration.end.original-cast",StringComparison.Ordinal)&&original==null) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                        Present(key=="concentration.end.effect"?ExpeditionValueV1.OfIdentity(effect.Id)
                            :key=="concentration.end.spell"?ExpeditionValueV1.OfIdentity(effect.SpellId)
                            :key=="concentration.end.at"?ExpeditionValueV1.OfTime(effect.EndedAt.Value)
                            :key=="concentration.end.reason"?ExpeditionValueV1.OfSpellEffectEndReason(effect.EndReason)
                            :key=="concentration.end.original-cast"?ExpeditionValueV1.OfIdentity(effect.CastId)
                            :key=="concentration.end.original-cast-revision"?ExpeditionValueV1.OfInteger(effect.CastRevision)
                            :throw new InvalidOperationException("Unknown concentration fact."),receipt);continue;
                    }
                    if(definition.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval) {Absent(ExpeditionFactAvailabilityV1.NotRetained);continue;}
                    if(receipt==null) {Absent();continue;}
                    var ground=MagicActivityFactV1(s,c,receipt,CastingActivityKind.Grounding);
                    var context=MagicContextFactV1(s,ground);
                    if(key.StartsWith("ground.settlement.",StringComparison.Ordinal)) {
                        var tactical=context==null?s.CastingTurnEnds.SingleOrDefault(x=>x.Turn.SameAs(ground.Turn)):null;
                        var ordinary=context==null?null:s.OrdinaryMagic.Settlements.SingleOrDefault(x=>x.Origin.SameAs(context.Origin));
                        bool settled=tactical!=null||ordinary!=null;
                        if(!settled) {
                            if(key=="ground.settlement.status-now")Present(ExpeditionValueV1.OfGroundSettlementStatus(false));else Absent();
                            continue;
                        }
                        string id=tactical?.CauseId??ordinary.CauseId;long revision=tactical?.Revision??ordinary.Revision;
                        RuleTime at=tactical?.At??ordinary.At;
                        if((key=="ground.settlement.cause"||key=="ground.settlement.revision")
                            &&!s.Receipts.Any(x=>x.Id==id&&x.Revision==revision&&authority!=null&&x.Principal==authority.Principal)) {
                            Absent(ExpeditionFactAvailabilityV1.Withheld);continue;
                        }
                        if(revision<ground.Revision||at<ground.At)throw new InvalidOperationException("Ground settlement precedes its activity.");
                        var proof=MagicProofReceiptV1(s,id,revision);var cause=MagicDisclosedCauseV1(proof,authority);
                        if(key=="ground.settlement.status-now") {Present(ExpeditionValueV1.OfGroundSettlementStatus(true));continue;}
                        if(ordinary==null&&key.StartsWith("ground.settlement.oma.",StringComparison.Ordinal)) {Absent();continue;}
                        if((key=="ground.settlement.cause"||key=="ground.settlement.revision")&&cause==null) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                        ExpeditionValueV1 value;
                        switch(key) {
                            case "ground.settlement.cause":value=ExpeditionValueV1.OfIdentity(id);break;
                            case "ground.settlement.revision":value=ExpeditionValueV1.OfInteger(revision);break;
                            case "ground.settlement.at":value=ExpeditionValueV1.OfTime(at);break;
                            case "ground.settlement.dissonance.before":value=ExpeditionValueV1.OfInteger(tactical?.Before??ordinary.Before);break;
                            case "ground.settlement.dissonance.after":value=ExpeditionValueV1.OfInteger(tactical?.After??ordinary.After);break;
                            case "ground.settlement.magical-activity":value=ExpeditionValueV1.OfBoolean(tactical?.MagicalActivity??ordinary.MagicalActivity);break;
                            case "ground.settlement.grounding":value=ExpeditionValueV1.OfBoolean(tactical?.Grounding??ordinary.Grounding);break;
                            case "ground.settlement.proficiency":value=ExpeditionValueV1.OfInteger(tactical?.Proficiency??ordinary.Proficiency);break;
                            case "ground.settlement.oma.reason":value=ExpeditionValueV1.OfMagicalSettlementReason(ordinary.Reason);break;
                            case "ground.settlement.oma.idle-eligible":value=ExpeditionValueV1.OfBoolean(ordinary.IdleEligible);break;
                            case "ground.settlement.oma.segment-ordinal":value=ExpeditionValueV1.OfInteger(ordinary.SegmentOrdinal);break;
                            case "ground.settlement.oma.context-epoch":value=ExpeditionValueV1.OfIdentity(ordinary.ContextEpoch);break;
                            default:throw new InvalidOperationException("Unknown Ground settlement fact.");
                        }
                        Present(value,cause);continue;
                    }
                    if(key.StartsWith("ground.context.",StringComparison.Ordinal)) {
                        if(context==null) {Absent();continue;}
                        Present(key=="ground.context.epoch"?ExpeditionValueV1.OfIdentity(context.ContextEpoch)
                            :key=="ground.context.segment-ordinal"?ExpeditionValueV1.OfInteger(context.SegmentOrdinal)
                            :key=="ground.context.in-initiative"?ExpeditionValueV1.OfBoolean(context.InInitiative)
                            :key=="ground.context.consumed-at-use"?ExpeditionValueV1.OfBoolean(context.ConsumedAtUse)
                            :throw new InvalidOperationException("Unknown Ground context fact."),receipt);continue;
                    }
                    Present(key=="ground.at"?ExpeditionValueV1.OfTime(ground.At)
                        :key=="ground.activity-kind"?ExpeditionValueV1.OfCastingActivityKind(ground.Kind)
                        :MagicOriginFactV1(ground.Turn,key.Substring("ground.origin.".Length)),receipt);
                } catch(Exception ex) when(ex is ArgumentException||ex is InvalidOperationException||ex is OverflowException) {
                    Absent(ExpeditionFactAvailabilityV1.ProjectionUnavailable);
                }
            }
            return facts;
        }
    }
}
#endif
