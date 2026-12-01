#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static string PreservationIdentityV1(long revision)=>"harvest.preservation."+revision.ToString(CultureInfo.InvariantCulture);

        private static bool OwnPreservationRequestV1(Snapshot s,Command c,Authority observation)
            =>c.Actor==Companion&&s.BloodSpecimen!=null&&c.Target==s.BloodSpecimen.LotId
                &&OwnSelectedTreatmentV1(s,observation,s.BloodSpecimen.VesselId)&&KnownTarget(s,ExpeditionSeat.Player,c);

        private static ExpeditionConditionalObligationV1[] PhysicalObligationsV1(Snapshot s,Command c,Authority observation,CommandReceipt receipt)
        {
            if(c.Kind!=CommandKind.StartHarvestPreservationTreatment||receipt==null||!OwnPreservationRequestV1(s,c,observation))
                return Array.Empty<ExpeditionConditionalObligationV1>();
            var job=s.HarvestPreservationTreatmentAttempts.SingleOrDefault(x=>x.Id==PreservationIdentityV1(receipt.Revision)
                &&x.WorkerId==c.Actor&&x.InventoryLotId==c.Target&&x.TreatedAmount==c.Inventory.Amount
                &&x.ContainerId==s.BloodSpecimen.VesselId&&x.ToolId==s.BloodSpecimen.ToolId&&x.SupplyLotId==s.BloodSpecimen.SupplyLotId);
            return job?.Status==HarvestPreservationTreatmentStatus.Working
                ?new[]{new ExpeditionConditionalObligationV1("physical.treatment_completion",ExpeditionDiagnosticStageV1.NativeContinuation,
                    ExpeditionObligationConditionV1.NativeHarvestPreservationInterval,ExpeditionObligationConsequenceV1.RequiresNativeTreatmentCheckAndSettlement)}
                :Array.Empty<ExpeditionConditionalObligationV1>();
        }

        private static bool ProjectDoseFactV1(List<ExpeditionFactV1> facts,ExpeditionFactDefinitionV1 definition,
            Snapshot s,Command c,Authority observation,CommandReceipt receipt,bool conflict)
        {
            void Absent(ExpeditionFactAvailabilityV1 a=ExpeditionFactAvailabilityV1.NotApplicable)=>PhysicalAbsentV1(facts,definition,a);
            void Present(ExpeditionValueV1 v)=>PhysicalPresentV1(facts,definition,v,receipt);
            if(!OwnPhysicalActorV1(s,observation,c.Actor)||!KnownTarget(s,ExpeditionSeat.Player,c)) {
                Absent(ExpeditionFactAvailabilityV1.Withheld);return true;
            }
            var dose=s.AlchemyDoses.SingleOrDefault(x=>x.Id==c.Target);
            if(dose==null||!observation.MayUseInventory(dose.OwnerId)||!observation.Controls(dose.CustodianId)) {
                Absent(ExpeditionFactAvailabilityV1.Withheld);return true;
            }
            string key=definition.Key;
            if(key=="physical.dose.currentSpent") {
                if(PhysicalItemV1(s,observation,c.Target)==null)Absent(ExpeditionFactAvailabilityV1.Withheld);
                else Present(ExpeditionValueV1.OfBoolean(dose.Spent));return true;
            }
            // FIELD_POLICY05: a spent loose dose can leave ProjectItems without losing its authorized use history.
            bool healing=key!="physical.dose.id"&&key!="physical.dose.usedAt"&&key!="physical.dose.userId";
            string recipient=c.Inventory?.Destination;
            if(healing&&!OwnPhysicalActorV1(s,observation,recipient)) {Absent(ExpeditionFactAvailabilityV1.Withheld);return true;}
            if(receipt==null) {Absent(conflict?ExpeditionFactAvailabilityV1.Withheld:ExpeditionFactAvailabilityV1.NotApplicable);return true;}
            if(!dose.Spent||dose.UserId!=c.Actor||dose.RecipientId!=recipient
                ||s.Receipts.Count(x=>{var used=CommandHistory.Read(x);return used.Kind==CommandKind.UseAlchemyDose&&used.Target==dose.Id;})!=1)
                throw new InvalidOperationException("Dose use lacks its exact once-only native user/recipient receipt.");
            switch(key) {
                case "physical.dose.id":Present(ExpeditionValueV1.OfIdentity(dose.Id));break;
                case "physical.dose.usedAt":Present(ExpeditionValueV1.OfTime(dose.UsedAt.Value));break;
                case "physical.dose.userId":Present(ExpeditionValueV1.OfIdentity(dose.UserId));break;
                case "physical.dose.recipientId":Present(ExpeditionValueV1.OfIdentity(dose.RecipientId));break;
                case "physical.dose.potentialHealing":Present(ExpeditionValueV1.OfInteger(dose.PotentialHealing));break;
                case "physical.dose.actualHealing":Present(ExpeditionValueV1.OfInteger(dose.ActualHealing));break;
                case "physical.dose.recipientHpBefore":case "physical.dose.recipientHpAfter":case "physical.dose.intervalHpChange":
                    Absent(ExpeditionFactAvailabilityV1.NotRetained);break;
                default:throw new InvalidOperationException("Unbound dose assessment fact.");
            }
            return true;
        }

        private static bool ProjectPreservationFactV1(List<ExpeditionFactV1> facts,ExpeditionFactDefinitionV1 definition,
            Snapshot s,Command c,Authority observation,CommandReceipt receipt,bool conflict)
        {
            void Absent(ExpeditionFactAvailabilityV1 a=ExpeditionFactAvailabilityV1.NotApplicable)=>PhysicalAbsentV1(facts,definition,a);
            if(!OwnPreservationRequestV1(s,c,observation)) {Absent(ExpeditionFactAvailabilityV1.Withheld);return true;}
            string key=definition.Key;var specimen=s.BloodSpecimen;
            var item=s.InventoryLots.Single(x=>x.LotId==specimen.LotId);var lot=s.Work.Lots.Single(x=>x.Id==specimen.LotId);
            bool supplyField=key=="physical.preservation.supplyClaimAmount"||key=="physical.preservation.supplyConsumed";
            if(key=="physical.preservation.toolId") {
                var tool=s.Structures.SingleOrDefault(x=>x.Id==specimen.ToolId);
                if(tool==null||!observation.MayUseInventory(tool.OwnerId)||!observation.Controls(tool.CustodianId)) {
                    Absent(ExpeditionFactAvailabilityV1.Withheld);return true;
                }
            }
            InventoryLotRecord supply=null;ResourceLot supplyLot=null;
            if(supplyField) {
                supply=s.InventoryLots.SingleOrDefault(x=>x.LotId==specimen.SupplyLotId);
                supplyLot=s.Work.Lots.SingleOrDefault(x=>x.Id==specimen.SupplyLotId);
                if(!OwnedPhysicalLotUnitV1(s,observation,supply,supplyLot)
                    ||!TestOnlyInventoryPolicy.Accessible(s,c.Actor,supply,supplyLot)) {
                    Absent(ExpeditionFactAvailabilityV1.Withheld);return true;
                }
            }
            if((key=="physical.preservation.treatedAmount"||key=="physical.preservation.targetClaimAmount")
                &&!OwnedPhysicalLotUnitV1(s,observation,item,lot)) {Absent(ExpeditionFactAvailabilityV1.Withheld);return true;}
            if(receipt==null) {Absent(conflict?ExpeditionFactAvailabilityV1.Withheld:ExpeditionFactAvailabilityV1.NotApplicable);return true;}
            string id=PreservationIdentityV1(receipt.Revision);
            var job=s.HarvestPreservationTreatmentAttempts.SingleOrDefault(x=>x.Id==id&&x.WorkerId==c.Actor&&x.InventoryLotId==c.Target
                &&x.TreatedAmount==c.Inventory.Amount&&x.ContainerId==specimen.VesselId&&x.ToolId==specimen.ToolId&&x.SupplyLotId==specimen.SupplyLotId);
            if(job==null)throw new InvalidOperationException("Preservation start lacks its exact native selected treatment.");
            // No terminal command revision is retained on the job; never attribute its check to a nearby clock receipt.
            void Present(ExpeditionValueV1 v)=>PhysicalPresentV1(facts,definition,v,
                definition.TemporalMeaning==ExpeditionTemporalMeaningV1.ResolvingCommit?null:receipt);
            if(key=="physical.preservation.targetClaimAmount"||supplyField) {
                string claimId=supplyField?job.SupplyReservationId:job.TargetReservationId;
                string stock=supplyField?job.SupplyLotId:job.InventoryLotId;
                var claim=s.Work.Reservations.SingleOrDefault(x=>x.Id==claimId&&x.Id==id+(supplyField?".supply":".target")
                    &&x.JobId==id&&x.LotId==stock);
                if(claim==null)throw new InvalidOperationException("Preservation lacks its exact role-bound native claim.");
                Present(ExpeditionValueV1.OfQuantity(key=="physical.preservation.supplyConsumed"?claim.ConsumedAmount:claim.Amount,
                    supplyField?supplyLot.UnitId:lot.UnitId));return true;
            }
            switch(key) {
                case "physical.preservation.attemptId":Present(ExpeditionValueV1.OfIdentity(job.Id));break;
                case "physical.preservation.workerId":Present(ExpeditionValueV1.OfIdentity(job.WorkerId));break;
                case "physical.preservation.skillId":Present(ExpeditionValueV1.OfIdentity(job.SkillId));break;
                case "physical.preservation.lotId":Present(ExpeditionValueV1.OfIdentity(job.InventoryLotId));break;
                case "physical.preservation.treatedAmount":Present(ExpeditionValueV1.OfQuantity(job.TreatedAmount,lot.UnitId));break;
                case "physical.preservation.containerId":Present(ExpeditionValueV1.OfIdentity(job.ContainerId));break;
                case "physical.preservation.toolId":Present(ExpeditionValueV1.OfIdentity(job.ToolId));break;
                case "physical.preservation.startedAt":Present(ExpeditionValueV1.OfTime(job.StartedAt));break;
                case "physical.preservation.status":Present(ExpeditionValueV1.OfHarvestPreservationTreatmentStatus(job.Status));break;
                case "physical.preservation.labor":Present(ExpeditionValueV1.OfTime(job.Work.Labor));break;
                case "physical.preservation.retainedProgress":Present(ExpeditionValueV1.OfTime(job.Work.Retained));break;
                case "physical.preservation.remainingWork":Present(ExpeditionValueV1.OfTime(job.Work.Remaining));break;
                case "physical.preservation.completedAt":Present(job.CompletedAt.HasValue?ExpeditionValueV1.OfTime(job.CompletedAt.Value):null);break;
                case "physical.preservation.sealedAt":Present(job.SealedAt.HasValue?ExpeditionValueV1.OfTime(job.SealedAt.Value):null);break;
                case "physical.preservation.degree":Present(job.Degree==HarvestPreservationTreatmentDegree.None?null:ExpeditionValueV1.OfHarvestPreservationTreatmentDegree(job.Degree));break;
                default:throw new InvalidOperationException("Unbound preservation assessment fact.");
            }
            return true;
        }
    }
}
#endif
