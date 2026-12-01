#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;
namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static bool PhysicalResultFieldV1(string key)
        {
            if(PhysicalUnretainedIntervalV1(key))return true;
            switch(key) {
                case "physical.portable.currentPlacement":
                case "physical.portable.currentOwnerId":
                case "physical.portable.currentQuantity":
                case "physical.inventory.currentOwnerId":
                case "physical.inventory.currentAvailable":
                case "physical.inventory.currentAccess":
                case "physical.intake.id":
                case "physical.intake.status":
                case "physical.intake.consumedAmount":
                case "physical.intake.releasedAmount":
                case "physical.intake.remainingClaimAmount":
                case "physical.vessel.currentOwnerId":
                case "physical.vessel.currentCustodianId":
                case "physical.container.currentOpen":
                case "physical.container.currentProtection":
                case "physical.dose.currentSpent":
                case "physical.preservation.status":
                case "physical.preservation.labor":
                case "physical.preservation.retainedProgress":
                case "physical.preservation.remainingWork":
                case "physical.preservation.supplyConsumed":
                case "physical.cache.id":
                case "physical.cache.locked":
                case "physical.cache.open":
                case "physical.cache.pickAttemptId":
                case "physical.cache.pickDueAt":
                case "physical.cache.availableRations":
                case "physical.cache.attemptStatus":
                case "physical.trap.id":
                case "physical.trap.attemptId":
                case "physical.trap.setupLabor":
                case "physical.trap.deployedAt":
                case "physical.trap.checkDueAt":
                case "physical.trap.setupStatus":
                case "physical.trap.retrievalLabor":
                case "physical.trap.retrievalStatus":
                case "physical.trap.observedLocally":
                case "physical.trap.physicalStatus":
                case "physical.trap.checkOutcome":
                case "physical.trap.capturedBodyId":
                    return true;
                default:return false;
            }
        }

        private static bool PhysicalUnretainedIntervalV1(string key)
            =>key=="physical.inventory.createdOwnerId"||key=="physical.intake.attemptConsumedDelta"
                ||key=="physical.dose.recipientHpBefore"||key=="physical.dose.recipientHpAfter"||key=="physical.dose.intervalHpChange";

        private static ExpeditionFactDefinitionV1 PhysicalAttemptDefinitionV1(ExpeditionFactDefinitionV1 source)
            =>new ExpeditionFactDefinitionV1(source.Key,source.Kind,ExpeditionTemporalMeaningV1.AttemptInterval,
                source.Cardinality,source.CodeFamily,source.IntegerWidth,source.QuantityDimension,source.NativeUnit,
                availableValueAllowed:true,ownedItemQuantity:source.OwnedItemQuantity,identityRole:source.IdentityRole);

        private static ExpeditionFactV1 ProjectPhysicalResultFactV1(Snapshot current,Command c,Authority grant,
            CommandReceipt receipt,SubmissionAttemptV1 attempt,bool explain,ExpeditionFactDefinitionV1 definition,ExpeditionFactV1 authorized)
        {
            // Family projection has already independently evaluated current disclosure,
            // exact original job bindings and units. Historical fields keep their own causes.
            if(attempt==null) {
                if(!explain&&PhysicalUnretainedIntervalV1(authorized.Key)&&authorized.Availability==ExpeditionFactAvailabilityV1.NotRetained)
                    return new ExpeditionFactV1(definition,ExpeditionFactAvailabilityV1.NotApplicable);
                return authorized;
            }
            ExpeditionFactV1 Absent(ExpeditionFactAvailabilityV1 availability)=>new ExpeditionFactV1(definition,availability);
            ExpeditionFactV1 Present(ExpeditionValueV1 value)=>new ExpeditionFactV1(definition,ExpeditionFactAvailabilityV1.Immediate,value,
                causes:new[]{new ExpeditionFactCauseV1(receipt.Id,receipt.Revision)});
            if(authorized.Availability==ExpeditionFactAvailabilityV1.Withheld||authorized.Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable
                ||authorized.Availability==ExpeditionFactAvailabilityV1.NotApplicable)return Absent(authorized.Availability);
            // The current read is fenced to this committed transaction's post snapshot.
            // Reuse the owning projection itself, not an independently widened read.
            if(authorized.Availability==ExpeditionFactAvailabilityV1.ObservedCurrent)return Present(authorized.Value);
            var before=attempt.Before;var after=attempt.After;
            string key=authorized.Key;
            if(key=="physical.cache.attemptStatus"&&c.Kind==CommandKind.Interact&&c.X==(int)SupplyCacheInteraction.Interrupt) {
                var pending=before.SupplyCacheAttempts.Single(x=>x.CacheId==c.Target&&x.ActorId==c.Actor&&x.Status==SupplyCacheAttemptStatus.Working);
                var origin=OwnFactReceiptV1(current,grant,VesselHandling.CreationRevision(pending.Id));
                if(origin==null)return Absent(ExpeditionFactAvailabilityV1.Withheld);
                var source=CommandHistory.Read(origin);
                if(source.Kind!=CommandKind.Interact||source.Actor!=c.Actor||source.Target!=c.Target||source.X!=(int)SupplyCacheInteraction.PickWithTools
                    ||pending.Id!=PhysicalIdentityV1(origin.Revision,"cache-attempt")||pending.Method!=SupplyCacheUnlockMethod.ThievesTools)
                    throw new InvalidOperationException("Interrupted pick does not bind its actual owned start.");
                var stopped=after.SupplyCacheAttempts.Single(x=>x.Id==pending.Id);
                if(stopped.ActorId!=pending.ActorId||stopped.CacheId!=pending.CacheId||stopped.Status!=SupplyCacheAttemptStatus.Interrupted)
                    throw new InvalidOperationException("Actual interrupted pick is missing.");
                return Present(ExpeditionValueV1.OfSupplyCacheAttemptStatus(stopped.Status));
            }
            if(key=="physical.inventory.createdOwnerId") {
                string id=PhysicalIdentityV1(receipt.Revision,"lot");
                if(before.InventoryLots.Any(x=>x.LotId==id))throw new InvalidOperationException("Created inventory child already existed.");
                return Present(ExpeditionValueV1.OfIdentity(after.InventoryLots.Single(x=>x.LotId==id).OwnerId));
            }
            if(key=="physical.intake.attemptConsumedDelta") {
                var oldJob=before.Intakes.Single(x=>x.Id==c.Target&&x.ActorId==c.Actor);
                var newJob=after.Intakes.Single(x=>x.Id==oldJob.Id&&x.ActorId==c.Actor);
                var oldClaim=before.Work.Reservations.Single(x=>x.Id==oldJob.ReservationId&&x.JobId==oldJob.Id&&x.LotId==oldJob.LotId);
                var newClaim=after.Work.Reservations.Single(x=>x.Id==oldClaim.Id&&x.JobId==newJob.Id&&x.LotId==oldClaim.LotId);
                if(newJob.LotId!=oldJob.LotId||newJob.ReservationId!=oldJob.ReservationId)throw new InvalidOperationException("Intake interval changed its bound stock claim.");
                var delta=newClaim.ConsumedAmount-oldClaim.ConsumedAmount;
                if(delta<default(RuleQuantity))throw new InvalidOperationException("Intake interval reversed settled consumption.");
                return Present(ExpeditionValueV1.OfQuantity(delta,after.Work.Lots.Single(x=>x.Id==newJob.LotId).UnitId));
            }
            if(key=="physical.dose.recipientHpBefore"||key=="physical.dose.recipientHpAfter"||key=="physical.dose.intervalHpChange") {
                string recipient=c.Inventory.Destination;
                long left=before.Lives.Single(x=>x.ActorId==recipient).Hp,right=after.Lives.Single(x=>x.ActorId==recipient).Hp;
                return Present(ExpeditionValueV1.OfInteger(key=="physical.dose.recipientHpBefore"?left:key=="physical.dose.recipientHpAfter"?right:right-left));
            }
            throw new InvalidOperationException("Unmapped authorized physical attempt field.");
        }
    }
}
#endif
