#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        // N_TREATMENT is the selected connected specimen envelope, not a general contents grant.
        private static bool OwnSelectedTreatmentV1(Snapshot s,Authority observation,string vesselId)
        {
            var specimen=s.BloodSpecimen;
            if(specimen==null||specimen.LotId!=ConnectedBloodSpecimen.SpecimenId||specimen.VesselId!=vesselId
                ||!OwnPhysicalActorV1(s,observation,Companion)||PhysicalItemV1(s,observation,vesselId)==null
                ||PhysicalItemV1(s,observation,specimen.LotId)==null)return false;
            var item=s.InventoryLots.SingleOrDefault(x=>x.LotId==specimen.LotId);
            var lot=s.Work.Lots.SingleOrDefault(x=>x.Id==specimen.LotId);
            return item!=null&&lot!=null&&observation.MayUseInventory(item.OwnerId)&&observation.Controls(lot.CustodianId)
                &&KnownTarget(s,ExpeditionSeat.Player,new Command("assessment.treatment",Companion,s.Revision,
                    CommandKind.StartHarvestPreservationTreatment,specimen.LotId));
        }

        private static bool ProjectContainerFactV1(List<ExpeditionFactV1> facts,ExpeditionFactDefinitionV1 definition,
            Snapshot s,Command c,Authority observation,CommandReceipt receipt,bool conflict)
        {
            string key=definition.Key;
            void Absent(ExpeditionFactAvailabilityV1 availability=ExpeditionFactAvailabilityV1.NotApplicable)
                =>facts.Add(new ExpeditionFactV1(definition,availability));
            void Present(ExpeditionValueV1 value,bool current=false)
                =>facts.Add(new ExpeditionFactV1(definition,current?ExpeditionFactAvailabilityV1.ObservedCurrent:ExpeditionFactAvailabilityV1.Retained,
                    value,causes:current?null:new[]{new ExpeditionFactCauseV1(receipt.Id,receipt.Revision)}));
            if(!OwnPhysicalActorV1(s,observation,c.Actor)||!KnownTarget(s,ExpeditionSeat.Player,c)
                ||PhysicalItemV1(s,observation,c.Target)==null) {
                Absent(ExpeditionFactAvailabilityV1.Withheld);return true;
            }
            if(key=="physical.container.currentOpen") {
                var item=s.PortableEquipment.SingleOrDefault(x=>x.Id==c.Target);
                // A flask/non-container's default bool is not a modeled closure state.
                if(item?.CapacityPounds==null)Absent();
                else Present(ExpeditionValueV1.OfBoolean(item.Open),true);
                return true;
            }
            // Permission precedes treatment/evidence existence, including an ordinary pack.
            if(!OwnSelectedTreatmentV1(s,observation,c.Target)) {
                Absent(ExpeditionFactAvailabilityV1.Withheld);return true;
            }
            var specimen=s.BloodSpecimen;
            var treatment=s.HarvestPreservationTreatmentAttempts.SingleOrDefault(x=>x.InventoryLotId==specimen.LotId
                &&x.ContainerId==specimen.VesselId&&x.WorkerId==Companion&&x.ToolId==specimen.ToolId
                &&x.SupplyLotId==specimen.SupplyLotId);
            if(key=="physical.container.currentProtection") {
                if(treatment==null)Absent();
                else Present(ExpeditionValueV1.OfBoolean(HarvestPreservationRules.IsProtectedAt(s,treatment.InventoryLotId,s.RuleClock)),true);
                return true;
            }
            if(receipt==null) {Absent(conflict?ExpeditionFactAvailabilityV1.Withheld:ExpeditionFactAvailabilityV1.NotApplicable);return true;}
            // Close is not an opening and never acquires a previous Open's proof.
            if(c.Kind!=CommandKind.OpenPortableContainer||treatment==null) {Absent();return true;}
            var opening=s.HarvestPreservationEvidence.SingleOrDefault(x=>x.CommandId==c.Id&&x.AppliedRevision==receipt.Revision
                &&x.Kind==HarvestPreservationEvidenceKind.ControlledOpening&&x.VesselId==c.Target&&x.TreatmentAttemptId==treatment.Id);
            if(opening==null) {Absent();return true;}
            var handling=s.PortableHandling.SingleOrDefault(x=>x.Id==opening.PortableHandlingId
                &&x.Id=="inventory."+receipt.Revision.ToString(CultureInfo.InvariantCulture)+".portable"
                &&x.Revision==receipt.Revision&&x.ActorId==c.Actor&&x.ItemId==c.Target&&x.Operation==PortableOperation.Open&&x.EndedAt==opening.At);
            if(handling==null)throw new InvalidOperationException("Controlled opening lacks its exact native portable event.");
            switch(key) {
                case "physical.container.controlledOpeningAt":Present(ExpeditionValueV1.OfTime(opening.At));break;
                case "physical.container.openingEvidenceId":Present(ExpeditionValueV1.OfIdentity(opening.Id));break;
                case "physical.container.openingKind":Present(ExpeditionValueV1.OfHarvestPreservationEvidenceKind(opening.Kind));break;
                default:throw new InvalidOperationException("Unbound container assessment fact.");
            }
            return true;
        }
    }
}
#endif
