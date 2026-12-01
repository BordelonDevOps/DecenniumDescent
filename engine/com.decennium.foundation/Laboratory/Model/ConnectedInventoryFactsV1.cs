#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static string PhysicalIdentityV1(long revision,string suffix)
            =>"inventory."+revision.ToString(CultureInfo.InvariantCulture)+"."+suffix;
        private static void PhysicalAbsentV1(List<ExpeditionFactV1> facts,ExpeditionFactDefinitionV1 definition,
            ExpeditionFactAvailabilityV1 availability=ExpeditionFactAvailabilityV1.NotApplicable)
            =>facts.Add(new ExpeditionFactV1(definition,availability));
        private static void PhysicalPresentV1(List<ExpeditionFactV1> facts,ExpeditionFactDefinitionV1 definition,
            ExpeditionValueV1 value,CommandReceipt cause=null)
        {
            if(value==null) {PhysicalAbsentV1(facts,definition);return;}
            bool current=definition.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentObservation
                ||definition.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentContinuation;
            facts.Add(new ExpeditionFactV1(definition,current?ExpeditionFactAvailabilityV1.ObservedCurrent:ExpeditionFactAvailabilityV1.Retained,
                value,causes:current||cause==null?null:new[]{new ExpeditionFactCauseV1(cause.Id,cause.Revision)}));
        }
        private static bool PhysicalLotRightsV1(Snapshot s,Authority observation,string id)
        {
            var provenance=s.InventoryLots.SingleOrDefault(x=>x.LotId==id);
            var lot=s.Work.Lots.SingleOrDefault(x=>x.Id==id);
            return provenance!=null&&lot!=null&&observation.MayUseInventory(provenance.OwnerId)&&observation.Controls(lot.CustodianId);
        }
        private static bool PhysicalCacheStockV1(Snapshot s,Authority observation,string id)
        {
            if(!OwnPhysicalActorV1(s,observation,Hero)||!observation.MayUseInventory(Hero))return false;
            var cache=ReachableCache(s);
            return cache?.RationLotId==id&&cache.Open&&AvailableCacheRations(s,cache)>default(RuleQuantity);
        }
        private static bool PhysicalSourceVisibleV1(Snapshot s,Authority observation,string id)
            =>PhysicalItemV1(s,observation,id)!=null||PhysicalCacheStockV1(s,observation,id);

        private static bool ProjectInventoryFactV1(List<ExpeditionFactV1> facts,ExpeditionFactDefinitionV1 definition,
            Snapshot s,Command c,Authority observation,Authority authority,CommandReceipt receipt,bool conflict)
        {
            void Absent(ExpeditionFactAvailabilityV1 a=ExpeditionFactAvailabilityV1.NotApplicable)=>PhysicalAbsentV1(facts,definition,a);
            void Present(ExpeditionValueV1 v)=>PhysicalPresentV1(facts,definition,v,receipt);
            if(!OwnPhysicalActorV1(s,observation,c.Actor)) {
                Absent(ExpeditionFactAvailabilityV1.Withheld);return true;
            }
            if(receipt==null) {
                // No guessed next revision/child identity, including when an unrelated item exists.
                Absent(conflict||!PhysicalLotRightsV1(s,observation,c.Target)||!PhysicalSourceVisibleV1(s,observation,c.Target)
                    ?ExpeditionFactAvailabilityV1.Withheld:ExpeditionFactAvailabilityV1.NotApplicable);return true;
            }
            string id=PhysicalIdentityV1(receipt.Revision,"lot");
            if(PhysicalItemV1(s,observation,id)==null||!PhysicalLotRightsV1(s,observation,id)) {
                Absent(ExpeditionFactAvailabilityV1.Withheld);return true;
            }
            var child=s.InventoryLots.Single(x=>x.LotId==id);var lot=s.Work.Lots.Single(x=>x.Id==id);
            string key=definition.Key;
            if(key=="physical.inventory.currentOwnerId") {Present(ExpeditionValueV1.OfIdentity(child.OwnerId));return true;}
            if(key=="physical.inventory.currentAvailable") {Present(ExpeditionValueV1.OfQuantity(s.Work.AvailableAmount(id),lot.UnitId));return true;}
            if(key=="physical.inventory.currentAccess") {Present(ExpeditionValueV1.OfInventoryAccess(child.Access));return true;}
            if(!PhysicalLotRightsV1(s,observation,c.Target)) {Absent(ExpeditionFactAvailabilityV1.Withheld);return true;}
            if(child.ParentId!=c.Target||child.CreatedAmount!=c.Inventory.Amount
                ||lot.UnitId!=s.Work.Lots.Single(x=>x.Id==c.Target).UnitId)
                throw new InvalidOperationException("Inventory child differs from exact committed source/amount/unit.");
            if(key=="physical.inventory.parentId") {
                if(!PhysicalSourceVisibleV1(s,observation,child.ParentId))Absent(ExpeditionFactAvailabilityV1.Withheld);
                else Present(ExpeditionValueV1.OfIdentity(child.ParentId));return true;
            }
            switch(key) {
                case "physical.inventory.childId":Present(ExpeditionValueV1.OfIdentity(child.LotId));return true;
                case "physical.inventory.createdAmount":Present(ExpeditionValueV1.OfQuantity(child.CreatedAmount,lot.UnitId));return true;
                case "physical.inventory.createdAt":Present(ExpeditionValueV1.OfTime(child.CreatedAt));return true;
                // Native title is replaceable; this read has no captured original owner.
                case "physical.inventory.createdOwnerId":Absent(ExpeditionFactAvailabilityV1.NotRetained);return true;
                case "physical.inventory.freshUntil":Present(child.FreshUntil.HasValue?ExpeditionValueV1.OfTime(child.FreshUntil.Value):null);return true;
            }
            var handling=s.Handling.SingleOrDefault(x=>x.Id==PhysicalIdentityV1(receipt.Revision,"handling")
                &&x.ActorId==c.Actor&&x.SourceId==c.Target&&x.ChildId==id&&x.Kind==c.Inventory.Handling);
            if(handling==null)throw new InvalidOperationException("Committed handling lacks exact native source/child/event binding.");
            switch(key) {
                case "physical.inventory.handlingId":Present(ExpeditionValueV1.OfIdentity(handling.Id));break;
                case "physical.inventory.handlingKind":Present(ExpeditionValueV1.OfHandlingKind(handling.Kind));break;
                case "physical.inventory.handlingStartedAt":Present(ExpeditionValueV1.OfTime(handling.StartedAt));break;
                case "physical.inventory.handlingEndedAt":Present(ExpeditionValueV1.OfTime(handling.EndedAt));break;
                case "physical.inventory.handlingTactical":Present(ExpeditionValueV1.OfBoolean(handling.Tactical));break;
                default:throw new InvalidOperationException("Unbound inventory fact.");
            }
            return true;
        }
        private static bool ProjectVesselFactV1(List<ExpeditionFactV1> facts,ExpeditionFactDefinitionV1 definition,
            Snapshot s,Command c,Authority observation,CommandReceipt receipt,bool conflict)
        {
            void Absent(ExpeditionFactAvailabilityV1 a=ExpeditionFactAvailabilityV1.NotApplicable)=>PhysicalAbsentV1(facts,definition,a);
            void Present(ExpeditionValueV1 value)=>PhysicalPresentV1(facts,definition,value,receipt);
            if(!OwnPhysicalActorV1(s,observation,c.Actor)) {Absent(ExpeditionFactAvailabilityV1.Withheld);return true;}
            var vessel=s.Vessels.SingleOrDefault(x=>x.Id==c.Target);
            if(vessel==null||!observation.MayUseInventory(vessel.OwnerId)||!observation.Controls(vessel.CustodianId)
                ||!KnownTarget(s,ExpeditionSeat.Player,c)) {Absent(ExpeditionFactAvailabilityV1.Withheld);return true;}
            string key=definition.Key;
            if(key=="physical.vessel.currentOwnerId") {Present(ExpeditionValueV1.OfIdentity(vessel.OwnerId));return true;}
            if(key=="physical.vessel.currentCustodianId") {Present(ExpeditionValueV1.OfIdentity(vessel.CustodianId));return true;}
            if(receipt==null) {Absent(conflict?ExpeditionFactAvailabilityV1.Withheld:ExpeditionFactAvailabilityV1.NotApplicable);return true;}
            var move=s.VesselMoves.SingleOrDefault(x=>x.Sequence==receipt.Revision&&x.Id==PhysicalIdentityV1(receipt.Revision,"vessel-move")
                &&x.ActorId==c.Actor&&x.VesselId==c.Target&&x.Kind==c.Inventory.Handling);
            if(move==null||move.Kind==HandlingKind.Handover&&(move.ToLocation!=c.Inventory.Destination||move.ToCustodian!=c.Inventory.Destination)
                ||move.Kind==HandlingKind.Pickup&&(move.ToLocation!=c.Actor||move.ToCustodian!=c.Actor)
                ||move.Kind==HandlingKind.Drop&&move.ToLocation!=TestOnlyCropPolicy.PlotId)
                throw new InvalidOperationException("Vessel history differs from exact committed event/destination.");
            if(key=="physical.vessel.locationBeforeId"||key=="physical.vessel.locationAfterId"
                ||key=="physical.vessel.custodianBeforeId"||key=="physical.vessel.custodianAfterId") {
                string id=key=="physical.vessel.locationBeforeId"?move.FromLocation:key=="physical.vessel.locationAfterId"?move.ToLocation
                    :key=="physical.vessel.custodianBeforeId"?move.FromCustodian:move.ToCustodian;
                // Fixed-contract GPT interpretation: native Plot eligibility is not a public location grant.
                // The admitted flask's nonactor Plot endpoint is independently Withheld, never absent.
                if(!OwnPhysicalActorV1(s,observation,id))Absent(ExpeditionFactAvailabilityV1.Withheld);
                else Present(ExpeditionValueV1.OfIdentity(id));return true;
            }
            switch(key) {
                case "physical.vessel.eventId":Present(ExpeditionValueV1.OfIdentity(move.Id));break;
                case "physical.vessel.id":Present(ExpeditionValueV1.OfIdentity(move.VesselId));break;
                case "physical.vessel.handlingKind":Present(ExpeditionValueV1.OfHandlingKind(move.Kind));break;
                case "physical.vessel.startedAt":Present(ExpeditionValueV1.OfTime(move.StartedAt));break;
                case "physical.vessel.endedAt":Present(ExpeditionValueV1.OfTime(move.EndedAt));break;
                case "physical.vessel.tactical":Present(ExpeditionValueV1.OfBoolean(move.Tactical));break;
                default:throw new InvalidOperationException("Unbound vessel fact.");
            }
            return true;
        }
        private static bool ProjectIntakeFactV1(List<ExpeditionFactV1> facts,ExpeditionFactDefinitionV1 definition,
            Snapshot s,Command c,Authority observation,Authority authority,CommandReceipt receipt,bool conflict)
        {
            void Absent(ExpeditionFactAvailabilityV1 a=ExpeditionFactAvailabilityV1.NotApplicable)=>PhysicalAbsentV1(facts,definition,a);
            if(!OwnPhysicalActorV1(s,observation,c.Actor)) {Absent(ExpeditionFactAvailabilityV1.Withheld);return true;}
            bool start=c.Kind==CommandKind.StartIntake;
            bool status=definition.Key=="physical.intake.id"||definition.Key=="physical.intake.status";
            // A start request names its actual stock even before any intake exists.
            if(start&&!status&&(PhysicalItemV1(s,observation,c.Target)==null||!PhysicalLotRightsV1(s,observation,c.Target))) {
                Absent(ExpeditionFactAvailabilityV1.Withheld);return true;
            }
            var job=start?(receipt==null?null:s.Intakes.SingleOrDefault(x=>x.Id==PhysicalIdentityV1(receipt.Revision,"intake")))
                :s.Intakes.SingleOrDefault(x=>x.Id==c.Target&&x.ActorId==c.Actor);
            if(job==null) {
                if(receipt!=null&&(start||status))throw new InvalidOperationException("Committed intake lacks its required native job.");
                if(!start&&!status) {
                    // Missing interrupt details have no current stock grant merely from actor control.
                    // An exact committed interrupt can recover only its own validated original stock binding.
                    var origin=receipt==null?null:OwnFactReceiptV1(s,authority,VesselHandling.CreationRevision(c.Target));
                    var originCommand=origin==null?null:CommandHistory.Read(origin);
                    if(originCommand!=null&&originCommand.Kind==CommandKind.StartIntake&&originCommand.Actor==c.Actor
                        &&PhysicalIdentityV1(origin.Revision,"intake")==c.Target
                        &&PhysicalItemV1(s,observation,originCommand.Target)!=null&&PhysicalLotRightsV1(s,observation,originCommand.Target))
                        throw new InvalidOperationException("Authorized committed interrupt lacks its required native job.");
                    Absent(ExpeditionFactAvailabilityV1.Withheld);return true;
                }
                Absent(conflict?ExpeditionFactAvailabilityV1.Withheld:ExpeditionFactAvailabilityV1.NotApplicable);return true;
            }
            if(job.ActorId!=c.Actor||start&&job.LotId!=c.Target)throw new InvalidOperationException("Intake actor/stock differs from exact requested job.");
            if(status) {
                PhysicalPresentV1(facts,definition,definition.Key=="physical.intake.id"?ExpeditionValueV1.OfIdentity(job.Id):ExpeditionValueV1.OfIntakeStatus(job.Status));return true;
            }
            if(PhysicalItemV1(s,observation,job.LotId)==null||!PhysicalLotRightsV1(s,observation,job.LotId)) {
                Absent(ExpeditionFactAvailabilityV1.Withheld);return true;
            }
            var claim=s.Work.Reservations.SingleOrDefault(x=>x.Id==job.ReservationId&&x.Id==job.Id+".stock"
                &&x.JobId==job.Id&&x.LotId==job.LotId);
            if(claim==null)throw new InvalidOperationException("Intake lacks its exact native stock claim.");
            var original=OwnFactReceiptV1(s,authority,VesselHandling.CreationRevision(job.Id));
            if(original==null) {Absent(ExpeditionFactAvailabilityV1.Withheld);return true;}
            var originalCommand=CommandHistory.Read(original);
            if(originalCommand.Kind!=CommandKind.StartIntake||originalCommand.Actor!=job.ActorId||originalCommand.Target!=job.LotId
                ||originalCommand.Inventory.Amount!=claim.Amount)throw new InvalidOperationException("Intake origin does not match native start/claim.");
            string unit=s.Work.Lots.Single(x=>x.Id==job.LotId).UnitId;
            void Present(ExpeditionValueV1 v,CommandReceipt cause=null)=>PhysicalPresentV1(facts,definition,v,cause??original);
            switch(definition.Key) {
                case "physical.intake.lotId":Present(ExpeditionValueV1.OfIdentity(job.LotId));break;
                case "physical.intake.reservationId":Present(ExpeditionValueV1.OfIdentity(job.ReservationId));break;
                case "physical.intake.reservedAmount":Present(ExpeditionValueV1.OfQuantity(claim.Amount,unit));break;
                case "physical.intake.startedAt":Present(ExpeditionValueV1.OfTime(job.StartedAt));break;
                case "physical.intake.endedAt":
                    // Endpoint retained; no invented clock/automatic-interruption cause.
                    PhysicalPresentV1(facts,definition,job.EndedAt.HasValue?ExpeditionValueV1.OfTime(job.EndedAt.Value):null,
                        !start&&receipt!=null&&job.Status==IntakeStatus.Interrupted?receipt:null);break;
                case "physical.intake.consumedAmount":Present(ExpeditionValueV1.OfQuantity(claim.ConsumedAmount,unit));break;
                case "physical.intake.releasedAmount":Present(ExpeditionValueV1.OfQuantity(claim.ReleasedAmount,unit));break;
                case "physical.intake.remainingClaimAmount":Present(ExpeditionValueV1.OfQuantity(claim.RemainingAmount,unit));break;
                case "physical.intake.attemptConsumedDelta":Absent(start||receipt==null?ExpeditionFactAvailabilityV1.NotApplicable:ExpeditionFactAvailabilityV1.NotRetained);break;
                default:throw new InvalidOperationException("Unbound intake fact.");
            }
            return true;
        }
    }
}
#endif
