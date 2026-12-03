#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;
namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static bool PublicOrdinaryWorkerBookingV1(Snapshot s,Authority observation,string actor)
        {
            if(!OwnPhysicalActorV1(s,observation,actor))return false;
            var jobs=ProjectWork(s,observation).Where(j=>j.ActorId==actor).Select(j=>j.Id).ToArray();
            return s.Work.WorkerIntervals.Any(b=>b.WorkerId==actor&&jobs.Contains(b.JobId)
                &&b.Start<=s.RuleClock&&b.End>s.RuleClock)
                ||WorldActivityProjection.CurrentWork(s).Any(j=>j.ActorId==actor&&jobs.Contains(j.Id));
        }
        private static bool PublicHandsUnavailableV1(Snapshot s,Authority observation,string actor)
        {
            if(!OwnPhysicalActorV1(s,observation,actor))return false;
            // Admitted clubs and the selected root Carried vial each use one hand.
            // Their public witnesses suffice without inspecting private contributors.
            int held=s.Clubs.Count(c=>c.HeldBy==actor&&PhysicalItemV1(s,observation,c.Id)?.Placement=="Held");
            string vial=ConnectedVialRules.SelectedId(s);
            if(s.ConnectedCarriedVial&&actor==ConnectedVialRules.CarrierId
                &&PhysicalItemV1(s,observation,vial)?.Placement=="Carried"
                &&s.AlchemyDoses.Any(d=>d.Id==vial&&observation.MayUseInventory(d.OwnerId)&&observation.Controls(d.CustodianId)))held++;
            return held>=2;
        }
        private static bool PublicPortableClaimV1(Snapshot s,Authority observation,string actor,string item)
        {
            if(!OwnPhysicalActorV1(s,observation,actor)||PhysicalItemV1(s,observation,item)==null)return false;
            var jobs=ProjectWork(s,observation).Where(j=>j.ActorId==actor).Select(j=>j.Id).ToArray();
            return s.Intakes.Any(j=>j.ActorId==actor&&jobs.Contains(j.Id)&&j.LotId==item&&j.Status==IntakeStatus.Working
                    &&PhysicalLotRightsV1(s,observation,j.LotId))
                ||s.WaterFills.Any(j=>j.WorkerId==actor&&jobs.Contains(j.Id)&&j.Pending
                    &&(j.DestinationId==item||WaterFilling.SourceVessel(s,j.SourceLotId)==item)
                    &&PhysicalItemV1(s,observation,j.SourceLotId)!=null&&PhysicalItemV1(s,observation,j.DestinationId)!=null);
        }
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
            // A public job joined to its active worker booking independently proves
            // the ordinary busy cause. A traversal alone does not prove this guard.
            bool ordinaryBusy=origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs"
                    &&c.Kind==CommandKind.StartIntake&&Bound(130,"WorkerBusy")
                ||origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/VesselHandling.cs"
                    &&c.Kind==CommandKind.HandleVessel&&Bound(47,"WorkerBusy")
                ||origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedWorldCommandQueries.cs"
                    &&c.Kind==CommandKind.BeginWorldStep&&Bound(50,"WorkerBusy")
                ||origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs"
                    &&((portable||equipment)&&Bound(229,"WorkerBusy")
                        ||Bound(165,"WorkerBusy")&&c.Kind==CommandKind.HandlePortableEquipment
                            &&s.ConnectedClericCasting&&c.Actor==ClericRpProfile.Actor&&c.Target==SpellCastingProfile.CompanionClubId
                            &&c.Inventory?.Handling==HandlingKind.Pickup);
            if(ordinaryBusy) {
                if(PublicOrdinaryWorkerBookingV1(s,observation,c.Actor))code=ExpeditionConstraintCodeV1.ActorBusy;
                return true;
            }
            // Owning an actor does not independently disclose its activity ledger.
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs"
                &&Bound(990,"OffCalendarActionAlreadySpent")
                &&(portable||equipment||c.Kind==CommandKind.StartIntake||c.Kind==CommandKind.HandleVessel))return true;
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs") {
                bool club=c.Kind==CommandKind.HandlePortableEquipment&&s.ConnectedClericCasting
                    &&c.Actor==ClericRpProfile.Actor&&c.Target==SpellCastingProfile.CompanionClubId
                    &&c.Inventory?.Handling==HandlingKind.Pickup;
                if(Bound(160,"CastingClubMustBeGrounded")&&club) {
                    if(known&&item.Placement=="Held")code=ExpeditionConstraintCodeV1.InventoryAccessUnavailable;
                    return true;
                }
                if(Bound(161,"CastingClubPickupRequiresExploration")&&club) {
                    if(own&&s.InventoryCombat)code=ExpeditionConstraintCodeV1.ContextRequired;
                    return true;
                }
                if(Bound(166,"WorkerCannotPerformTask")&&club||Bound(230,"WorkerCannotPerformTask")&&(portable||equipment)) {
                    if(own)code=ExpeditionConstraintCodeV1.ActorUnavailable;
                    return true;
                }
                if(Bound(234,"TraversalRequiresStationaryInteraction")&&(portable||equipment)) {
                    if(own&&s.WorldTraversals.Any(t=>t.ActorId==c.Actor))code=ExpeditionConstraintCodeV1.ContextRequired;
                    return true;
                }
                if(Bound(233,"HandlingHandRequired")&&portable) {
                    if(PublicHandsUnavailableV1(s,observation,c.Actor))code=ExpeditionConstraintCodeV1.HandsUnavailable;
                    return true;
                }
                if(Bound(312,"PortableItemHasPendingWork")&&(c.Kind==CommandKind.HandlePortableEquipment||c.Kind==CommandKind.ClosePortableContainer)) {
                    if(PublicPortableClaimV1(s,observation,c.Actor,c.Target))code=ExpeditionConstraintCodeV1.ActorBusy;
                    return true;
                }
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
                if(Bound(44,"PortableEquipmentRequired")) {
                    if(own&&s.ConnectedClericCasting&&c.Target==TestOnlyFillingPolicy.FlaskId&&s.InventoryCombat
                        &&s.Vessels.Any(v=>v.Id==c.Target&&observation.MayUseInventory(v.OwnerId)&&observation.Controls(v.CustodianId))
                        &&s.VesselContents.Where(v=>v.VesselId==c.Target).All(v=>s.Work.Lots.Single(l=>l.Id==v.LotId).Amount==default
                            ||observation.MayUseInventory(s.InventoryLots.Single(i=>i.LotId==v.LotId).OwnerId)))
                        code=ExpeditionConstraintCodeV1.OperationNotSelected;
                    return true;
                }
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
                if(Bound(186,"CleanPreservationToolUnavailable")&&c.Kind==CommandKind.OpenPortableContainer) {
                    if(known&&s.BloodSpecimen!=null&&OwnSelectedTreatmentV1(s,observation,s.BloodSpecimen.VesselId)
                        &&c.Target==s.BloodSpecimen.VesselId&&item.Placement!="Ground")
                        code=ExpeditionConstraintCodeV1.EquipmentRequired;
                    return true;
                }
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
            // GPT98adf5dd: no independently authorized return-vessel/charged-batch
            // relationship. Preserve both native target and destination matches.
            if(portable&&origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedConnectedRecipe4Batch.cs"
                &&Bound(129,"ConnectedRecipe4ReturnVesselClaimed"))return true;
            return false;
        }
    }
}
#endif
