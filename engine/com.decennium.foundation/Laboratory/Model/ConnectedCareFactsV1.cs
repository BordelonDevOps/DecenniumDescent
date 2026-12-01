#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static bool OwnCareActorsV1(Snapshot s,Command c,Authority observation,bool medical)
            =>observation!=null&&observation.Principal==PlayerGrant.Principal&&c.Actor==Hero
                &&observation.Controls(Hero)&&s.Actors.Any(x=>x.Id==Hero)
                &&(!medical||c.Target==Companion&&observation.Controls(Companion)&&s.Actors.Any(x=>x.Id==Companion));

        private static ExpeditionConditionalObligationV1[] CareObligationsV1(Snapshot s,Command c,Authority observation,CommandReceipt receipt)
        {
            if(c.Kind!=CommandKind.StartWoundTreatment||!s.ConnectedWoundTreatment||receipt==null
                ||!OwnCareActorsV1(s,c,observation,true))return Array.Empty<ExpeditionConditionalObligationV1>();
            bool active=s.WoundTreatments.Any(x=>x.StartCommandId==receipt.Id&&x.StartRevision==receipt.Revision&&x.Outcome==WoundTreatmentOutcome.Active);
            return active?new[]{new ExpeditionConditionalObligationV1("care.treatment_completion",ExpeditionDiagnosticStageV1.NativeContinuation,
                ExpeditionObligationConditionV1.NativeWoundTreatmentInterval,ExpeditionObligationConsequenceV1.MayReachDueCheckOrEndBeforeIt)}
                :Array.Empty<ExpeditionConditionalObligationV1>();
        }

        private static bool ProjectCareFactV1(List<ExpeditionFactV1> facts,ExpeditionFactDefinitionV1 definition,
            Snapshot s,Command c,Authority observation,Authority authority,CommandReceipt receipt,bool conflict)
        {
            if(!CareFactsKindV1(c.Kind))return false;
            string key=definition.Key;
            bool medical=c.Kind==CommandKind.StabilizeCompanion,decay=c.Kind==CommandKind.ConsumeDecay;
            ExpeditionFactV1 Absent(ExpeditionFactAvailabilityV1 availability=ExpeditionFactAvailabilityV1.NotApplicable)
                =>new ExpeditionFactV1(definition,availability);
            void Present(ExpeditionValueV1 value,CommandReceipt original,CommandReceipt resolving)
            {
                if(value==null) {facts.Add(Absent());return;}
                bool current=definition.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentObservation
                    ||definition.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentContinuation;
                var cause=current?null:definition.TemporalMeaning==ExpeditionTemporalMeaningV1.OriginalCommit?original:resolving;
                facts.Add(new ExpeditionFactV1(definition,current?ExpeditionFactAvailabilityV1.ObservedCurrent:ExpeditionFactAvailabilityV1.Retained,
                    value,causes:cause==null?null:new[]{new ExpeditionFactCauseV1(cause.Id,cause.Revision)}));
            }
            bool allowed=OwnCareActorsV1(s,c,observation,!decay)
                &&(medical?s.ConnectedCompanionStabilization||s.ConnectedClericCasting
                    :decay?s.ConnectedConsumeDecay&&c.Target==ConsumeDecaySite.Id:s.ConnectedWoundTreatment);
            if(!allowed) {facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
            // Every selected station role has the fixed Hero owner/custodian. This necessary
            // admission gate applies even before an owned receipt or interval can be found.
            if(key.StartsWith("care.wound.stock.",StringComparison.Ordinal)&&!observation.MayUseInventory(WoundTreatmentStation.Healer)) {
                facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;
            }
            if(receipt==null) {facts.Add(Absent(conflict?ExpeditionFactAvailabilityV1.Withheld:ExpeditionFactAvailabilityV1.NotApplicable));return true;}
            if(medical) {
                var attempt=s.CompanionStabilizations.SingleOrDefault(x=>x.CommandId==receipt.Id&&x.Revision==receipt.Revision
                    &&x.ActorId==c.Actor&&x.PatientId==c.Target);
                if(attempt==null)throw new InvalidOperationException("Committed stabilization lacks its exact native attempt.");
                if(key=="care.stabilization.guidanceD4") {
                    if(c.Guidance==null) {facts.Add(Absent());return true;}
                    var use=s.GuidanceUses.SingleOrDefault(x=>x.CommandId==receipt.Id&&x.Revision==receipt.Revision&&x.ActorId==c.Actor
                        &&x.CheckId==c.Id+".medicine"&&x.CheckKind==GuidanceCheckKind.MedicineStabilization&&x.EffectId==c.Guidance.EffectId);
                    if(use==null||!s.ConnectedClericCasting||!s.SpellEffects.Any(x=>x.Id==use.EffectId&&x.SpellId=="guidance"&&x.TargetId==c.Actor))
                        throw new InvalidOperationException("Guided Medicine lacks its exact consumed benefit use.");
                    Present(ExpeditionValueV1.OfInteger(use.D4),receipt,null);return true;
                }
                if(key=="care.stabilization.second"&&attempt.Second==0
                    ||(key=="care.stabilization.recoveryDie"||key=="care.stabilization.recoveryAt")&&!attempt.Succeeded) {
                    facts.Add(Absent());return true;
                }
                Present(StabilizationValueV1(key,attempt),receipt,null);return true;
            }
            if(decay) {
                var grant=s.ConsumeDecay;
                if(grant==null||grant.CommandId!=receipt.Id||grant.Revision!=receipt.Revision)
                    throw new InvalidOperationException("Consume Decay lacks its exact original grant.");
                CommandReceipt ending=null;
                if(key=="care.decay.endedAt") {
                    if(grant.End==TemporaryHpEnd.None) {facts.Add(Absent());return true;}
                    var nativeEnd=s.Receipts.SingleOrDefault(x=>x.Revision==grant.EndRevision);
                    if(nativeEnd==null)throw new InvalidOperationException("Ended temporary HP lacks its resolving receipt.");
                    if(nativeEnd.Principal==authority.Principal)ending=nativeEnd;
                }
                Present(DecayValueV1(key,grant),receipt,ending);return true;
            }
            bool interrupt=c.Kind==CommandKind.InterruptWoundTreatment;
            var job=s.WoundTreatments.SingleOrDefault(x=>interrupt?x.EndCommandId==receipt.Id&&x.EndRevision==receipt.Revision
                :x.StartCommandId==receipt.Id&&x.StartRevision==receipt.Revision);
            if(job==null||interrupt&&job.Outcome!=WoundTreatmentOutcome.Interrupted)
                throw new InvalidOperationException("Wound treatment lacks its exact interval binding.");
            var original=OwnRestCauseV1(s,authority,job.StartCommandId,job.StartRevision);
            var resolving=job.Outcome==WoundTreatmentOutcome.Active?null:OwnRestCauseV1(s,authority,job.EndCommandId,job.EndRevision);
            if(key.StartsWith("care.wound.stock.",StringComparison.Ordinal)) {
                int role=key=="care.wound.stock.rationsConsumed"?1:key=="care.wound.stock.waterAConsumed"?2
                    :key=="care.wound.stock.waterBConsumed"?3:key=="care.wound.stock.lampOilConsumed"?4:key=="care.wound.stock.sundriesConsumed"?5:0;
                var expected=role==0?WoundTreatmentStation.Kit:WoundTreatmentStation.Stock(job.Basket).ElementAt(role-1);
                var lot=s.Work.Lots.SingleOrDefault(x=>x.Id==expected.Id);
                var provenance=s.InventoryLots.SingleOrDefault(x=>x.LotId==expected.Id);
                // Existing inventory owner AND custodian rights precede claim existence and applicability.
                if(lot==null||provenance==null||!observation.MayUseInventory(provenance.OwnerId)||!observation.Controls(lot.CustodianId)) {
                    facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;
                }
                if(lot.UnitId!=expected.UnitId||lot.LocationId!=expected.LocationId||lot.CustodianId!=expected.CustodianId
                    ||provenance.OwnerId!=WoundTreatmentStation.Healer||provenance.ParentId!=""||provenance.CreatedAmount!=expected.Amount)
                    throw new InvalidOperationException("Treatment stock role provenance differs from selected station.");
                var claim=s.Work.Reservations.SingleOrDefault(x=>x.Id==WoundTreatmentStation.ClaimId(job.Id,role)
                    &&x.JobId==job.Id&&x.LotId==expected.Id&&x.Amount==expected.Amount);
                var status=role>0?ReservationStatus.Consumed:job.Outcome==WoundTreatmentOutcome.Active?ReservationStatus.Reserved:ReservationStatus.Released;
                if(claim==null||claim.Status!=status)throw new InvalidOperationException("Treatment stock lacks its exact retained claim.");
                if(key=="care.wound.stock.kitReleased"&&job.Outcome==WoundTreatmentOutcome.Active) {facts.Add(Absent());return true;}
                var amount=key=="care.wound.stock.kitReserved"?claim.Amount:key=="care.wound.stock.kitReleased"?claim.ReleasedAmount
                    :key=="care.wound.stock.kitReservationRemaining"?claim.RemainingAmount:claim.ConsumedAmount;
                Present(ExpeditionValueV1.OfQuantity(amount,lot.UnitId),original,resolving);return true;
            }
            if(key=="care.wound.patientStrainAdded") {
                if(job.Outcome!=WoundTreatmentOutcome.CriticalFailure) {facts.Add(Absent());return true;}
                var gain=s.ExpeditionStrainGains.SingleOrDefault(x=>x.CauseKind==ExpeditionStrainCauseKind.WoundTreatmentCriticalFailure
                    &&x.CauseId==job.Id&&x.ActorId==c.Target&&x.Revision==job.EndRevision&&x.At==job.EndedAt
                    &&x.Id==job.Id+".gain"&&x.PointId==job.Id+".gain.point"&&x.SourceId==WoundTreatmentStation.Prefix+"medicine");
                if(gain==null||!s.Receipts.Any(x=>x.Id==job.EndCommandId&&x.Revision==job.EndRevision))
                    throw new InvalidOperationException("Critical wound failure lacks its exact clinical gain.");
                Present(ExpeditionValueV1.OfInteger(gain.AddedAmount),original,resolving);return true;
            }
            bool checkedMedicine=job.Outcome>=WoundTreatmentOutcome.CriticalFailure;
            if(key=="care.wound.endedAt"&&job.Outcome==WoundTreatmentOutcome.Active
                ||(key=="care.wound.first"||key=="care.wound.second"||key=="care.wound.natural"||key=="care.wound.modifier")&&!checkedMedicine
                ||key=="care.wound.second"&&job.Second==0) {facts.Add(Absent());return true;}
            Present(WoundValueV1(key,job),original,resolving);return true;
        }
        private static ExpeditionValueV1 StabilizationValueV1(string key,CompanionStabilizationAttempt value)
        {
            switch(key) {
                case "care.stabilization.at":return ExpeditionValueV1.OfTime(value.At);
                case "care.stabilization.actionSpent":return ExpeditionValueV1.OfBoolean(value.ActionSpent);
                case "care.stabilization.first":return ExpeditionValueV1.OfInteger(value.First);
                case "care.stabilization.second":return ExpeditionValueV1.OfInteger(value.Second);
                case "care.stabilization.natural":return ExpeditionValueV1.OfInteger(value.Natural);
                case "care.stabilization.modifier":return ExpeditionValueV1.OfInteger(value.Modifier);
                case "care.stabilization.total":return ExpeditionValueV1.OfInteger(value.Total);
                case "care.stabilization.succeeded":return ExpeditionValueV1.OfBoolean(value.Succeeded);
                case "care.stabilization.recoveryDie":return ExpeditionValueV1.OfInteger(value.RecoveryDie);
                case "care.stabilization.recoveryAt":return value.RecoveryAt.HasValue?ExpeditionValueV1.OfTime(value.RecoveryAt.Value):null;
                default:throw new InvalidOperationException("Unbound Stabilization fact.");
            }
        }
        private static ExpeditionValueV1 WoundValueV1(string key,WoundTreatmentRecord value)
        {
            switch(key) {
                case "care.wound.id":return ExpeditionValueV1.OfIdentity(value.Id);
                case "care.wound.startedAt":return ExpeditionValueV1.OfTime(value.StartedAt);
                case "care.wound.dueAt":return ExpeditionValueV1.OfTime(value.DueAt);
                case "care.wound.linkedInjury":return ExpeditionValueV1.OfInteger(value.LinkedInjury);
                case "care.wound.outcome":return ExpeditionValueV1.OfWoundTreatmentOutcome(value.Outcome);
                case "care.wound.endedAt":return value.EndedAt.HasValue?ExpeditionValueV1.OfTime(value.EndedAt.Value):null;
                case "care.wound.first":return ExpeditionValueV1.OfInteger(value.First);
                case "care.wound.second":return ExpeditionValueV1.OfInteger(value.Second);
                case "care.wound.natural":return ExpeditionValueV1.OfInteger(value.Natural);
                case "care.wound.modifier":return ExpeditionValueV1.OfInteger(value.Modifier);
                default:throw new InvalidOperationException("Unbound Wound fact.");
            }
        }
        private static ExpeditionValueV1 DecayValueV1(string key,ConsumeDecayRecord value)
        {
            switch(key) {
                case "care.decay.startedAt":return ExpeditionValueV1.OfTime(value.StartedAt);
                case "care.decay.deadline":return ExpeditionValueV1.OfTime(value.Deadline);
                case "care.decay.offer":return ExpeditionValueV1.OfInteger(value.Offer);
                case "care.decay.accepted":return ExpeditionValueV1.OfBoolean(value.Accepted);
                case "care.decay.end":return ExpeditionValueV1.OfTemporaryHpEnd(value.End);
                case "care.decay.endedAt":return value.EndedAt.HasValue?ExpeditionValueV1.OfTime(value.EndedAt.Value):null;
                case "care.decay.active":return ExpeditionValueV1.OfBoolean(value.Active);
                default:throw new InvalidOperationException("Unbound Decay fact.");
            }
        }
    }
}
#endif
