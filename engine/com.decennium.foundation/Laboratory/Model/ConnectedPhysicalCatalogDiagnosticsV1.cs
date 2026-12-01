#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;
namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        // Exact accepted origin/operation bindings. The observation predicates below
        // authorize a reason independently; they never reconstruct native eligibility.
        private static bool TryProjectPhysicalCatalogConstraintV1(Snapshot s,Authority observation,Command c,
            NativeCommandConstraintV1 origin,out ExpeditionConstraintCodeV1 code)
        {
            code=ExpeditionConstraintCodeV1.RequestUnavailable;
            if(origin==null)return false;
            bool portable=c.Kind==CommandKind.HandlePortableEquipment||c.Kind==CommandKind.OpenPortableContainer
                ||c.Kind==CommandKind.ClosePortableContainer;
            bool equipment=c.Kind==CommandKind.EquipPortableItem||c.Kind==CommandKind.RemovePortableItem;
            bool own=OwnPhysicalActorV1(s,observation,c.Actor);
            var item=own?PhysicalItemV1(s,observation,c.Target):null;
            bool known=item!=null&&KnownTarget(s,ExpeditionSeat.Player,c);
            bool Bound(int line,string token)=>origin.SourceLine==line&&origin.NativeCode==token;
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs") {
                // Vocabulary202: public ownership does not disclose the compound access
                // guard's parent/root location. No private geometry is emitted.
                if(Bound(228,"PortableItemOutOfReach")&&(portable||equipment))return true;
                // Vocabulary202 also binds the distinct casting-club pickup origin.
                // Owned item identity/placement does not expose its ground cell, so the
                // PUBLIC_GEOMETRY gate cannot disclose this Manhattan-distance cause.
                if(Bound(164,"PortableItemOutOfReach")&&c.Kind==CommandKind.HandlePortableEquipment
                    &&s.ConnectedClericCasting&&c.Actor==ClericRpProfile.Actor&&c.Target==SpellCastingProfile.CompanionClubId
                    &&c.Inventory?.Handling==HandlingKind.Pickup)return true;
                // Vocabulary40: selection alone does not disclose the compound
                // pack-contents/tactical-access relation. Keep its exact protected fallback.
                if(Bound(217,"ConnectedVialPackHandlingUnsupported")&&portable)return true;
                // Vocabulary39: the selected vial exposes only its admitted handling
                // operations. Hidden pack/tactical-access dependencies retain fallback.
                if(Bound(211,"ConnectedVialHandlingUnsupported")&&portable) {
                    if(known&&c.Target==ConnectedVialRules.SelectedId(s)
                        &&(c.Kind!=CommandKind.HandlePortableEquipment||c.Actor!=ConnectedVialRules.CarrierId
                            ||c.Inventory?.Handling==HandlingKind.Drop||c.Inventory?.Handling==HandlingKind.Handover))
                        code=ExpeditionConstraintCodeV1.OperationNotSelected;
                    return true;
                }
                if(Bound(193,"SpellFocusStorageUnsupported")&&c.Kind==CommandKind.HandlePortableEquipment) {
                    if(known&&s.ConnectedClericCasting&&c.Target==SpellCastingProfile.FocusId
                        &&(c.Inventory?.Handling==HandlingKind.Retrieve||c.Inventory?.Handling==HandlingKind.Stow))
                        code=ExpeditionConstraintCodeV1.OperationNotSelected;
                    return true;
                }
                if(Bound(246,"RemoveWornContainerFirst")&&c.Kind==CommandKind.HandlePortableEquipment) {
                    if(known&&item.Placement=="Worn")code=ExpeditionConstraintCodeV1.InventoryAccessUnavailable;
                    return true;
                }
                if(Bound(299,"PortableContainerCannotOpen")&&c.Kind==CommandKind.OpenPortableContainer) {
                    if(known&&item.Open==true)code=ExpeditionConstraintCodeV1.InventoryAccessUnavailable;
                    return true;
                }
                if(Bound(304,"PortableContainerNotOpen")&&c.Kind==CommandKind.ClosePortableContainer) {
                    if(known&&item.Open==false)code=ExpeditionConstraintCodeV1.InventoryAccessUnavailable;
                    return true;
                }
                if(Bound(284,"CannotWearPortableItem")&&c.Kind==CommandKind.EquipPortableItem) {
                    if(known&&s.ConnectedClericCasting&&c.Target==SpellCastingProfile.FocusId&&item.Placement!="Carried")
                        code=ExpeditionConstraintCodeV1.EquipmentRequired;
                    return true;
                }
            }
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/VesselHandling.cs"&&c.Kind==CommandKind.HandleVessel) {
                // Vocabulary204/45: neither target identity nor ownership reveals
                // the Flask's current location/custody or the denied Plot relation.
                if(Bound(49,"VesselOutOfReach")||Bound(56,"UnsupportedVesselPlacement"))return true;
                if(Bound(62,"VesselStorageNotEstablished")) {
                    if(own&&s.ConnectedClericCasting&&c.Target==TestOnlyFillingPolicy.FlaskId
                        &&(c.Inventory?.Handling==HandlingKind.Retrieve||c.Inventory?.Handling==HandlingKind.Stow))
                        code=ExpeditionConstraintCodeV1.OperationNotSelected;
                    return true;
                }
            }
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedConnectedBloodSpecimen.cs"&&portable) {
                // Physical rows192/193/197 control these origins. Public identity does
                // not establish every bound parent/placement dependency in row192.
                if(Bound(173,"BloodSpecimenRemainsInBoundVessel"))return true;
                if(Bound(176,"BloodSpecimenHandlingRequiresOrdinaryOwner")) {
                    if(known&&s.BloodSpecimen!=null&&OwnSelectedTreatmentV1(s,observation,s.BloodSpecimen.VesselId)&&c.Target==s.BloodSpecimen.VesselId
                        &&(c.Actor!=ConnectedBloodSpecimen.Worker||s.InventoryCombat))code=ExpeditionConstraintCodeV1.PrerequisiteRequired;
                    return true;
                }
                if(Bound(191,"BloodSpecimenRequiresClosedVesselMovement")&&c.Kind==CommandKind.HandlePortableEquipment) {
                    if(known&&s.BloodSpecimen!=null&&OwnSelectedTreatmentV1(s,observation,s.BloodSpecimen.VesselId)&&c.Target==s.BloodSpecimen.VesselId&&item.Open.HasValue
                        &&(item.Open.Value||c.Inventory==null||c.Inventory.Handling!=HandlingKind.Pickup&&c.Inventory.Handling!=HandlingKind.Drop))
                        code=ExpeditionConstraintCodeV1.InventoryAccessUnavailable;
                    return true;
                }
            }
            // Vocabulary503: service/owned-lot identity does not publish the meal counter coordinates.
            if(c.Kind==CommandKind.HandlePortableEquipment
                &&origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedHavenMeal.cs"
                &&Bound(251,"HavenMealServingRequiresCounter"))return true;
            // Physical/tactical row36: disclose only the independently owned retained approach.
            if(c.Kind==CommandKind.BeginReinforcementApproach
                &&origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedReinforcement.cs"
                &&Bound(126,"ReinforcementAlreadyAttempted")) {
                if(own&&s.Reinforcement?.Began!=null&&ReinforcementFactsAllowedV1(s,c,observation,observation,null))
                    code=ExpeditionConstraintCodeV1.WorkStateRequired;
                return true;
            }
            // Exact missing-origin supplement agreed in Part3 on 2026-12-01.
            // This discloses only the fixed selected apparatus restriction, not batch state.
            if(portable&&origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedConnectedRecipe4Batch.cs"
                &&Bound(126,"ConnectedRecipe4ApparatusIsFixed")) {
                if(known&&s.ConnectedBatch!=null&&c.Target==s.ConnectedBatch.ApparatusId)
                    code=ExpeditionConstraintCodeV1.OperationNotSelected;
                return true;
            }
            return false;
        }
    }
}
#endif
