#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static bool OwnRestActorV1(Snapshot s,Command c,Authority observation,string actor)
            =>observation!=null&&observation.Principal==PlayerGrant.Principal&&c.Actor==actor
                &&observation.Controls(actor)&&s.Actors.Any(x=>x.Id==actor);
        private static CommandReceipt OwnRestCauseV1(Snapshot s,Authority authority,string id,long revision)
            =>s.Receipts.SingleOrDefault(x=>x.Principal==authority.Principal&&x.Id==id&&x.Revision==revision);

        private static ExpeditionConditionalObligationV1[] RestObligationsV1(Snapshot s,Command c,Authority observation,bool admissible)
        {
            if(c.Kind!=CommandKind.ResolveExpeditionStrainRecovery||!admissible
                ||!OwnRestActorV1(s,c,observation,ClericRpProfile.Actor)||!s.ConnectedClericLongRest
                ||s.ManufacturingAdvance==null)return Array.Empty<ExpeditionConditionalObligationV1>();
            bool pending=s.ExpeditionStrainRecoveryOffers.Any(x=>x.ActorId==c.Actor&&x.Pending&&x.PointIds.Contains(c.Target));
            return pending?new[]{new ExpeditionConditionalObligationV1("rest.pending_continuation",ExpeditionDiagnosticStageV1.NativeContinuation,
                ExpeditionObligationConditionV1.NativeStrainRecoveryChoice,ExpeditionObligationConsequenceV1.MayStopOrSuspendBeforeRequestedTarget)}
                :Array.Empty<ExpeditionConditionalObligationV1>();
        }

        private static bool ProjectRestFactV1(List<ExpeditionFactV1> facts,ExpeditionFactDefinitionV1 definition,
            Snapshot s,Command c,Authority observation,Authority authority,CommandReceipt receipt,bool conflict)
        {
            if(!RestFactsKindV1(c.Kind))return false;
            string key=definition.Key;
            bool shortRest=c.Kind==CommandKind.BeginShortRest||c.Kind==CommandKind.BeginMutationShortRest||c.Kind==CommandKind.InterruptShortRest;
            bool mutation=key.StartsWith("rest.mutation.",StringComparison.Ordinal);
            bool recovery=c.Kind==CommandKind.ResolveExpeditionStrainRecovery;
            ExpeditionFactV1 Absent(ExpeditionFactAvailabilityV1 availability=ExpeditionFactAvailabilityV1.NotApplicable)
                =>new ExpeditionFactV1(definition,availability);
            void Present(ExpeditionValueV1 value,CommandReceipt original,CommandReceipt resolving)
            {
                if(value==null) {facts.Add(Absent());return;}
                bool current=definition.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentContinuation
                    ||definition.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentObservation;
                var cause=current?null:definition.TemporalMeaning==ExpeditionTemporalMeaningV1.OriginalCommit?original:resolving;
                facts.Add(new ExpeditionFactV1(definition,current?ExpeditionFactAvailabilityV1.ObservedCurrent:ExpeditionFactAvailabilityV1.Retained,
                    value,causes:cause==null?null:new[]{new ExpeditionFactCauseV1(cause.Id,cause.Revision)}));
            }
            bool allowed=shortRest?OwnRestActorV1(s,c,observation,ShortRestBerth.Actor)&&s.ConnectedShortRest&&(!mutation||s.ConnectedFleshWarden)
                :OwnRestActorV1(s,c,observation,ClericRpProfile.Actor)&&s.ConnectedClericLongRest;
            if(!allowed) {facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
            if(receipt==null) {facts.Add(Absent(conflict?ExpeditionFactAvailabilityV1.Withheld:ExpeditionFactAvailabilityV1.NotApplicable));return true;}
            if(shortRest) {
                bool interrupt=c.Kind==CommandKind.InterruptShortRest;
                var rest=s.ShortRests.SingleOrDefault(x=>interrupt?x.Id==c.Target&&x.EndCommandId==receipt.Id&&x.EndRevision==receipt.Revision
                    :x.StartCommandId==receipt.Id&&x.StartRevision==receipt.Revision);
                if(rest==null||rest.ActorId!=c.Actor||interrupt&&rest.Outcome!=ShortRestOutcome.Interrupted
                    ||!interrupt&&c.Kind==CommandKind.BeginShortRest&&c.Target!=rest.SiteId)
                    throw new InvalidOperationException("Missing exact Short Rest interval binding.");
                var original=OwnRestCauseV1(s,authority,rest.StartCommandId,rest.StartRevision);
                var resolving=rest.Outcome==ShortRestOutcome.Active?null:OwnRestCauseV1(s,authority,rest.EndCommandId,rest.EndRevision);
                if(mutation) {
                    var choice=s.FleshWarden.Choices.SingleOrDefault(x=>x.RestId==rest.Id);
                    if(choice==null) {
                        if(c.Kind==CommandKind.BeginMutationShortRest)throw new InvalidOperationException("Committed mutation rest lacks its choice.");
                        facts.Add(Absent());return true;
                    }
                    if(c.Kind==CommandKind.BeginMutationShortRest&&choice.MutationId!=c.Target)
                        throw new InvalidOperationException("Mutation choice differs from original request.");
                    if(key=="rest.mutation.selected") {Present(ExpeditionValueV1.OfIdentity(choice.MutationId),original,resolving);return true;}
                    if(rest.Outcome!=ShortRestOutcome.Completed) {facts.Add(Absent());return true;}
                    if(choice.Change==null)throw new InvalidOperationException("Completed mutation rest lacks its capacity change.");
                    Present(MutationChangeValueV1(key,choice.Change),original,resolving);return true;
                }
                if((key=="rest.short.endedAt"||key=="rest.short.healing")&&rest.Outcome==ShortRestOutcome.Active
                    ||key=="rest.short.interruption"&&rest.Outcome!=ShortRestOutcome.Interrupted) {
                    facts.Add(Absent());return true;
                }
                Present(ShortRestValueV1(key,rest),original,resolving);return true;
            }
            if(!recovery) {
                bool interrupt=c.Kind==CommandKind.InterruptLongRest;
                var rest=s.ClericLongRests.SingleOrDefault(x=>interrupt?x.Id==c.Target&&x.EndCommandId==receipt.Id&&x.EndRevision==receipt.Revision
                    :x.StartCommandId==receipt.Id&&x.StartRevision==receipt.Revision);
                if(rest==null||rest.ActorId!=c.Actor||interrupt&&rest.Outcome!=ClericLongRestOutcome.Interrupted
                    ||!interrupt&&c.Target!=rest.SiteId)throw new InvalidOperationException("Missing exact Long Rest interval binding.");
                var original=OwnRestCauseV1(s,authority,rest.StartCommandId,rest.StartRevision);
                var resolving=rest.Outcome==ClericLongRestOutcome.Active?null:OwnRestCauseV1(s,authority,rest.EndCommandId,rest.EndRevision);
                if(key.StartsWith("rest.long.settlement.",StringComparison.Ordinal)) {
                    if(rest.Outcome!=ClericLongRestOutcome.Completed) {facts.Add(Absent());return true;}
                    var settlement=s.ClericLongRestSettlements.SingleOrDefault(x=>x.RestId==rest.Id&&x.CommandId==rest.EndCommandId&&x.Revision==rest.EndRevision);
                    if(settlement==null||settlement.At!=rest.EndedAt||settlement.Benefit!=rest.Benefit)
                        throw new InvalidOperationException("Completed Long Rest lacks its exact settlement.");
                    if(key=="rest.long.settlement.lastCastRevision"||key=="rest.long.settlement.lastSpell") {
                        if(settlement.LastSpellId==""&&settlement.LastCastRevision==0) {facts.Add(Absent());return true;}
                        if(settlement.LastSpellId==""||settlement.LastCastRevision<=0)
                            throw new InvalidOperationException("Inconsistent retained last-cast identity/revision.");
                    }
                    Present(LongSettlementValueV1(key,settlement),original,resolving);return true;
                }
                if(key=="rest.long.endedAt"&&rest.Outcome==ClericLongRestOutcome.Active
                    ||key=="rest.long.interruption"&&rest.Outcome!=ClericLongRestOutcome.Interrupted) {
                    facts.Add(Absent());return true;
                }
                Present(LongRestValueV1(key,rest),original,resolving);return true;
            }
            var offer=s.ExpeditionStrainRecoveryOffers.SingleOrDefault(x=>x.ActorId==c.Actor&&x.ChosenPointId==c.Target&&x.ResolvedRevision==receipt.Revision);
            if(offer==null||offer.Pending||!offer.PointIds.Contains(c.Target))throw new InvalidOperationException("Recovery response lacks its exact resolved offer.");
            var initiating=OwnRestCauseV1(s,authority,offer.InitiatingCommandId,offer.Revision);
            if(key=="rest.recovery.removal"||key=="rest.recovery.removedPoint"||key=="rest.recovery.recordedAt"||key=="rest.recovery.removalKind") {
                var removal=s.ExpeditionStrainRemovals.SingleOrDefault(x=>x.ActorId==c.Actor&&x.PointId==c.Target&&x.Revision==receipt.Revision);
                if(removal==null||removal.RecoveryKind!=offer.RecoveryKind||removal.At!=offer.CompletedAt)
                    throw new InvalidOperationException("Recovery response lacks its exact removal.");
                bool bound=offer.RecoveryKind==ExpeditionRecoveryKind.SecureLongRest
                    ?s.ExpeditionBeneficialRests.Any(x=>x.Id==removal.BeneficialRestId&&x.ActorId==c.Actor&&x.RecoveryOfferId==offer.Id
                        &&x.RestIntervalId==offer.ActivityIntervalId&&x.CompletedAt==offer.CompletedAt
                        &&(offer.RecoveryCompletionId==""||x.Id==offer.RecoveryCompletionId))
                    :offer.RecoveryCompletionId!=""&&removal.RecoveryCompletionId==offer.RecoveryCompletionId;
                if(!bound)throw new InvalidOperationException("Recovery removal lacks its native benefit/offer chain.");
                Present(RecoveryRemovalValueV1(key,removal),initiating,receipt);return true;
            }
            Present(RecoveryOfferValueV1(key,offer),initiating,receipt);return true;
        }
        private static ExpeditionValueV1 ShortRestValueV1(string key,ShortRestRecord value)
        {
            switch(key) {
                case "rest.short.id":return value.Id==""?null:ExpeditionValueV1.OfIdentity(value.Id);
                case "rest.short.actor":return value.ActorId==""?null:ExpeditionValueV1.OfIdentity(value.ActorId);
                case "rest.short.site":return value.SiteId==""?null:ExpeditionValueV1.OfIdentity(value.SiteId);
                case "rest.short.startedAt":return ExpeditionValueV1.OfTime(value.StartedAt);
                case "rest.short.dueAt":return ExpeditionValueV1.OfTime(value.DueAt);
                case "rest.short.outcome":return ExpeditionValueV1.OfShortRestOutcome(value.Outcome);
                case "rest.short.benefit":return ExpeditionValueV1.OfShortRestBenefit(value.Benefit);
                case "rest.short.interruption":return ExpeditionValueV1.OfShortRestInterruption(value.Interruption);
                case "rest.short.endedAt":return value.EndedAt.HasValue?ExpeditionValueV1.OfTime(value.EndedAt.Value):null;
                case "rest.short.hitDiceSpent":return ExpeditionValueV1.OfInteger(value.HitDiceSpent);
                case "rest.short.healing":return ExpeditionValueV1.OfInteger(value.Healing);
                default:throw new InvalidOperationException("Unbound ShortRest fact.");
            }
        }
        private static ExpeditionValueV1 MutationChangeValueV1(string key,MutationCapacityChangeRecord value)
        {
            switch(key) {
                case "rest.mutation.previous":return value.PreviousMutationId==""?null:ExpeditionValueV1.OfIdentity(value.PreviousMutationId);
                case "rest.mutation.baseMaximum":return ExpeditionValueV1.OfInteger(value.BaseMaximum);
                case "rest.mutation.maximumBefore":return ExpeditionValueV1.OfInteger(value.MaximumBefore);
                case "rest.mutation.maximumAfter":return ExpeditionValueV1.OfInteger(value.MaximumAfter);
                case "rest.mutation.effectiveBefore":return ExpeditionValueV1.OfInteger(value.EffectiveBefore);
                case "rest.mutation.effectiveAfter":return ExpeditionValueV1.OfInteger(value.EffectiveAfter);
                case "rest.mutation.hpBefore":return ExpeditionValueV1.OfInteger(value.HpBefore);
                case "rest.mutation.hpAfter":return ExpeditionValueV1.OfInteger(value.HpAfter);
                case "rest.mutation.capacityClamp":return ExpeditionValueV1.OfInteger(value.CapacityClamp);
                default:throw new InvalidOperationException("Unbound MutationChange fact.");
            }
        }
        private static ExpeditionValueV1 LongRestValueV1(string key,ClericLongRestRecord value)
        {
            switch(key) {
                case "rest.long.id":return value.Id==""?null:ExpeditionValueV1.OfIdentity(value.Id);
                case "rest.long.startedAt":return ExpeditionValueV1.OfTime(value.StartedAt);
                case "rest.long.dueAt":return ExpeditionValueV1.OfTime(value.DueAt);
                case "rest.long.outcome":return ExpeditionValueV1.OfClericLongRestOutcome(value.Outcome);
                case "rest.long.benefit":return ExpeditionValueV1.OfClericLongRestBenefit(value.Benefit);
                case "rest.long.interruption":return ExpeditionValueV1.OfClericLongRestInterruption(value.Interruption);
                case "rest.long.endedAt":return value.EndedAt.HasValue?ExpeditionValueV1.OfTime(value.EndedAt.Value):null;
                default:throw new InvalidOperationException("Unbound LongRest fact.");
            }
        }
        private static ExpeditionValueV1 LongSettlementValueV1(string key,ClericLongRestSettlementRecord value)
        {
            switch(key) {
                case "rest.long.settlement.at":return ExpeditionValueV1.OfTime(value.At);
                case "rest.long.settlement.benefit":return ExpeditionValueV1.OfClericLongRestBenefit(value.Benefit);
                case "rest.long.settlement.hpBefore":return ExpeditionValueV1.OfInteger(value.HpBefore);
                case "rest.long.settlement.effectiveMaximum":return ExpeditionValueV1.OfInteger(value.EffectiveMaximumHp);
                case "rest.long.settlement.healingRequested":return ExpeditionValueV1.OfInteger(value.HealingRequested);
                case "rest.long.settlement.healingPotential":return ExpeditionValueV1.OfInteger(value.HealingPotential);
                case "rest.long.settlement.hpAfter":return ExpeditionValueV1.OfInteger(value.HpAfter);
                case "rest.long.settlement.actualHealing":return ExpeditionValueV1.OfInteger(value.ActualHealing);
                case "rest.long.settlement.temporaryHpBefore":return ExpeditionValueV1.OfInteger(value.TemporaryHpBefore);
                case "rest.long.settlement.temporaryHpAfter":return ExpeditionValueV1.OfInteger(value.TemporaryHpAfter);
                case "rest.long.settlement.wounds":return ExpeditionValueV1.OfInteger(value.Wounds);
                case "rest.long.settlement.expendedHitDice":return ExpeditionValueV1.OfInteger(value.ExpendedHitDice);
                case "rest.long.settlement.hitDiceAllowance":return ExpeditionValueV1.OfInteger(value.HitDiceAllowance);
                case "rest.long.settlement.hitDiceRecovered":return ExpeditionValueV1.OfInteger(value.HitDiceRecovered);
                case "rest.long.settlement.rpBefore":return ExpeditionValueV1.OfInteger(value.RpBefore);
                case "rest.long.settlement.rpMaximum":return ExpeditionValueV1.OfInteger(value.RpMaximum);
                case "rest.long.settlement.rpAfter":return ExpeditionValueV1.OfInteger(value.RpAfter);
                case "rest.long.settlement.convictionBefore":return value.ConvictionBefore.HasValue?ExpeditionValueV1.OfInteger(value.ConvictionBefore.Value):null;
                case "rest.long.settlement.convictionAfter":return value.ConvictionAfter.HasValue?ExpeditionValueV1.OfInteger(value.ConvictionAfter.Value):null;
                case "rest.long.settlement.dissonanceBefore":return ExpeditionValueV1.OfInteger(value.DissonanceBefore);
                case "rest.long.settlement.dissonanceAfter":return ExpeditionValueV1.OfInteger(value.DissonanceAfter);
                case "rest.long.settlement.lastSpell":return value.LastSpellId==""?null:ExpeditionValueV1.OfIdentity(value.LastSpellId);
                case "rest.long.settlement.refrain":return ExpeditionValueV1.OfInteger(value.Refrain);
                case "rest.long.settlement.lastCastRevision":return ExpeditionValueV1.OfInteger(value.LastCastRevision);
                case "rest.long.settlement.resetsShortRestAllowance":return ExpeditionValueV1.OfBoolean(value.ResetsShortRestAllowance);
                case "rest.long.settlement.shortRestAllowance":return ExpeditionValueV1.OfInteger(value.ShortRestBenefitAllowance);
                default:throw new InvalidOperationException("Unbound LongSettlement fact.");
            }
        }
        private static ExpeditionValueV1 RecoveryOfferValueV1(string key,ExpeditionStrainRecoveryOfferRecord value)
        {
            switch(key) {
                case "rest.recovery.offer":return value.Id==""?null:ExpeditionValueV1.OfIdentity(value.Id);
                case "rest.recovery.rest":return value.RestIntervalId==""?null:ExpeditionValueV1.OfIdentity(value.RestIntervalId);
                case "rest.recovery.kind":return ExpeditionValueV1.OfExpeditionRecoveryKind(value.RecoveryKind);
                case "rest.recovery.completedAt":return ExpeditionValueV1.OfTime(value.CompletedAt);
                case "rest.recovery.pending":return ExpeditionValueV1.OfBoolean(value.Pending);
                case "rest.recovery.chosenPoint":return value.ChosenPointId==""?null:ExpeditionValueV1.OfIdentity(value.ChosenPointId);
                default:throw new InvalidOperationException("Unbound RecoveryOffer fact.");
            }
        }
        private static ExpeditionValueV1 RecoveryRemovalValueV1(string key,ExpeditionStrainRemovalRecord value)
        {
            switch(key) {
                case "rest.recovery.removal":return value.Id==""?null:ExpeditionValueV1.OfIdentity(value.Id);
                case "rest.recovery.removedPoint":return value.PointId==""?null:ExpeditionValueV1.OfIdentity(value.PointId);
                case "rest.recovery.recordedAt":return ExpeditionValueV1.OfTime(value.At);
                case "rest.recovery.removalKind":return ExpeditionValueV1.OfExpeditionRecoveryKind(value.RecoveryKind);
                default:throw new InvalidOperationException("Unbound RecoveryRemoval fact.");
            }
        }
    }
}
#endif
