#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static bool OwnPhysicalActorV1(Snapshot s,Authority observation,string actor)
            =>observation!=null&&observation.Principal==PlayerGrant.Principal&&observation.Controls(actor)
                &&s.Actors.Any(x=>x.Id==actor);

        private static ExpeditionOwnedItem PhysicalItemV1(Snapshot s,Authority observation,string id)
            =>observation==null||observation.Principal!=PlayerGrant.Principal?null:ProjectItems(s,observation).SingleOrDefault(x=>x.Id==id);

        // The finite approved source/lineage table is distinct from ownership of a magnitude.
        // Roots are native identities, never prefixes or a match on UnitId alone.
        private static bool OwnedPhysicalLotUnitV1(Snapshot s,Authority observation,InventoryLotRecord item,ResourceLot lot)
        {
            if(item==null||lot==null||item.LotId!=lot.Id||!observation.MayUseInventory(item.OwnerId)
                ||!observation.Controls(lot.CustodianId)||InSelectedCache(lot)||IsSelectedTrapInventory(s,lot.Id))return false;
            var root=item;var seen=new HashSet<string>(StringComparer.Ordinal);
            while(root.ParentId!="") {
                if(!seen.Add(root.LotId))throw new InvalidOperationException("Cyclic native inventory lineage.");
                var parent=s.InventoryLots.SingleOrDefault(x=>x.LotId==root.ParentId);
                var parentLot=s.Work.Lots.SingleOrDefault(x=>x.Id==root.ParentId);
                if(parent==null||parentLot==null||parentLot.UnitId!=lot.UnitId)
                    throw new InvalidOperationException("Missing or inconsistent native inventory lineage.");
                root=parent;
            }
            switch(lot.UnitId) {
                case "TEST_ONLY.ration-pound":return root.LotId==PortableKitFixture.Rations
                    ||root.LotId==TestOnlyInventoryPolicy.FoodId&&item.LotId!=root.LotId
                    ||root.LotId==TestOnlyHavenMealProfile.MealLotId;
                case "prototype.potable-water.pint":return root.LotId==TestOnlyInventoryPolicy.WaterId
                    ||root.LotId==TestOnlyFillingPolicy.SupplyId||root.LotId==PortableKitFixture.Water
                    ||s.ConnectedClericCasting&&root.LotId==SpellCastingProfile.ContaminatedWaterId;
                case "mass-pound":return root.LotId==SharedMiningFixture.UnitA||root.LotId==SharedMiningFixture.UnitB
                    ||s.BloodSpecimen!=null&&root.LotId==s.BloodSpecimen.SupplyLotId;
                case "TEST_ONLY.genuine-copper-piece":return root.LotId==TestOnlyHavenSaleProfile.TenderLotId;
                case "drop-black_blood_sample":return s.BloodSpecimen!=null&&root.LotId==s.BloodSpecimen.LotId&&item.LotId==root.LotId;
                default:return false;
            }
        }

        private static bool ProjectPhysicalFactV1(List<ExpeditionFactV1> facts,ExpeditionFactDefinitionV1 definition,
            Snapshot s,Command c,Authority observation,Authority authority,CommandReceipt receipt,bool conflict)
        {
            if(!PhysicalFactsKindV1(c.Kind))return false;
            if(c.Kind==CommandKind.Interact)
                return ProjectInteractionFactV1(facts,definition,s,c,observation,authority,receipt,conflict);
            if(c.Kind==CommandKind.UseAlchemyDose)
                return ProjectDoseFactV1(facts,definition,s,c,observation,receipt,conflict);
            if(c.Kind==CommandKind.StartHarvestPreservationTreatment)
                return ProjectPreservationFactV1(facts,definition,s,c,observation,receipt,conflict);
            if(c.Kind==CommandKind.HandleInventory||c.Kind==CommandKind.PortionInventory)
                return ProjectInventoryFactV1(facts,definition,s,c,observation,authority,receipt,conflict);
            if(c.Kind==CommandKind.StartIntake||c.Kind==CommandKind.InterruptIntake)
                return ProjectIntakeFactV1(facts,definition,s,c,observation,authority,receipt,conflict);
            if(c.Kind==CommandKind.HandleVessel)return ProjectVesselFactV1(facts,definition,s,c,observation,receipt,conflict);
            if(definition.Key.StartsWith("physical.container.",StringComparison.Ordinal))
                return ProjectContainerFactV1(facts,definition,s,c,observation,receipt,conflict);
            string key=definition.Key;
            void Absent(ExpeditionFactAvailabilityV1 availability=ExpeditionFactAvailabilityV1.NotApplicable)
                =>facts.Add(new ExpeditionFactV1(definition,availability));
            void Present(ExpeditionValueV1 value,bool current=false)
                =>facts.Add(new ExpeditionFactV1(definition,current?ExpeditionFactAvailabilityV1.ObservedCurrent:ExpeditionFactAvailabilityV1.Retained,
                    value,causes:current?null:new[]{new ExpeditionFactCauseV1(receipt.Id,receipt.Revision)}));
            // Current subject authorization precedes existence/applicability of any handling history.
            if(!OwnPhysicalActorV1(s,observation,c.Actor)||!KnownTarget(s,ExpeditionSeat.Player,c)) {
                Absent(ExpeditionFactAvailabilityV1.Withheld);return true;
            }
            var item=PhysicalItemV1(s,observation,c.Target);
            if(item==null) {Absent(ExpeditionFactAvailabilityV1.Withheld);return true;}
            if(key=="physical.portable.currentPlacement") {Present(ExpeditionValueV1.OfPortablePublicPlacement(item.Placement),true);return true;}
            if(key=="physical.portable.currentOwnerId") {Present(ExpeditionValueV1.OfIdentity(item.OwnerId),true);return true;}
            if(key=="physical.portable.currentQuantity") {
                var portable=s.PortableEquipment.SingleOrDefault(x=>x.Id==c.Target);
                if(portable?.LinkKind==PortableLinkKind.AlchemyDose) {
                    var dose=s.AlchemyDoses.SingleOrDefault(x=>x.Id==portable.LinkedId);
                    if(dose==null)throw new InvalidOperationException("Missing linked native dose.");
                    if(!observation.MayUseInventory(dose.OwnerId)||!observation.Controls(dose.CustodianId)) {
                        Absent(ExpeditionFactAvailabilityV1.Withheld);return true;
                    }
                    Present(ExpeditionValueV1.OfQuantity(dose.Spent?default:new RuleQuantity(1),ExpeditionQuantityDimensionV1.ItemCount),true);return true;
                }
                // An owned non-lot item genuinely has no quantity. A denied linked lot does not.
                if(portable?.LinkKind!=PortableLinkKind.InventoryLot) {
                    if(!item.Available.HasValue)Absent();
                    else Absent(ExpeditionFactAvailabilityV1.Withheld);
                    return true;
                }
                var provenance=s.InventoryLots.SingleOrDefault(x=>x.LotId==portable.LinkedId);
                var lot=s.Work.Lots.SingleOrDefault(x=>x.Id==portable.LinkedId);
                if(!OwnedPhysicalLotUnitV1(s,observation,provenance,lot)) {Absent(ExpeditionFactAvailabilityV1.Withheld);return true;}
                Present(ExpeditionValueV1.OfQuantity(s.Work.AvailableAmount(lot.Id),lot.UnitId),true);return true;
            }
            if(receipt==null) {Absent(conflict?ExpeditionFactAvailabilityV1.Withheld:ExpeditionFactAvailabilityV1.NotApplicable);return true;}
            PortableOperation operation;
            if(c.Kind==CommandKind.OpenPortableContainer)operation=PortableOperation.Open;
            else if(c.Kind==CommandKind.ClosePortableContainer)operation=PortableOperation.Close;
            else if(c.Kind==CommandKind.EquipPortableItem)operation=PortableOperation.Wear;
            else if(c.Kind==CommandKind.RemovePortableItem)operation=PortableOperation.Remove;
            else switch(c.Inventory.Handling) {
                case HandlingKind.Pickup:operation=PortableOperation.Pickup;break;
                case HandlingKind.Drop:operation=PortableOperation.Drop;break;
                case HandlingKind.Retrieve:operation=PortableOperation.Retrieve;break;
                case HandlingKind.Stow:operation=PortableOperation.Stow;break;
                case HandlingKind.Handover:operation=PortableOperation.Handover;break;
                default:throw new InvalidOperationException("Unknown native portable operation.");
            }
            var history=s.PortableHandling.SingleOrDefault(x=>x.Revision==receipt.Revision
                &&x.Id=="inventory."+receipt.Revision.ToString(CultureInfo.InvariantCulture)+".portable"
                &&x.ActorId==c.Actor&&x.ItemId==c.Target&&x.Operation==operation);
            if(history==null)throw new InvalidOperationException("Committed portable operation lacks its exact native event.");
            if(key=="physical.portable.parentBeforeId"||key=="physical.portable.parentAfterId"||key=="physical.portable.recipientId") {
                bool recipient=key=="physical.portable.recipientId";
                string id=recipient?history.RecipientId:key=="physical.portable.parentBeforeId"?history.FromParentId:history.ToParentId;
                if(id=="")Absent();
                else if(recipient?!OwnPhysicalActorV1(s,observation,id):PhysicalItemV1(s,observation,id)==null)Absent(ExpeditionFactAvailabilityV1.Withheld);
                else Present(ExpeditionValueV1.OfIdentity(id));
                return true;
            }
            switch(key) {
                case "physical.portable.eventId":Present(ExpeditionValueV1.OfIdentity(history.Id));break;
                case "physical.portable.itemId":Present(ExpeditionValueV1.OfIdentity(history.ItemId));break;
                case "physical.portable.operation":Present(ExpeditionValueV1.OfPortableOperation(history.Operation));break;
                case "physical.portable.placementBefore":Present(ExpeditionValueV1.OfPortablePlacement(history.Before));break;
                case "physical.portable.placementAfter":Present(ExpeditionValueV1.OfPortablePlacement(history.After));break;
                case "physical.portable.startedAt":Present(ExpeditionValueV1.OfTime(history.StartedAt));break;
                case "physical.portable.endedAt":Present(ExpeditionValueV1.OfTime(history.EndedAt));break;
                case "physical.portable.tactical":Present(ExpeditionValueV1.OfBoolean(history.Tactical));break;
                default:throw new InvalidOperationException("Unbound portable assessment fact.");
            }
            return true;
        }
    }
}
#endif
