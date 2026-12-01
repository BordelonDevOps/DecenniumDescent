#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static readonly IReadOnlyDictionary<string,ExpeditionFactDefinitionV1> PhysicalFactDefinitionsV1 =
            new Dictionary<string,ExpeditionFactDefinitionV1>(StringComparer.Ordinal) {
                { "physical.portable.eventId",new ExpeditionFactDefinitionV1("physical.portable.eventId",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "physical.portable.itemId",new ExpeditionFactDefinitionV1("physical.portable.itemId",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "physical.portable.operation",new ExpeditionFactDefinitionV1("physical.portable.operation",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.OriginalCommit,codeFamily:"PortableOperation") },
                { "physical.portable.placementBefore",new ExpeditionFactDefinitionV1("physical.portable.placementBefore",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.OriginalCommit,codeFamily:"PortablePlacement") },
                { "physical.portable.placementAfter",new ExpeditionFactDefinitionV1("physical.portable.placementAfter",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.OriginalCommit,codeFamily:"PortablePlacement") },
                { "physical.portable.parentBeforeId",new ExpeditionFactDefinitionV1("physical.portable.parentBeforeId",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "physical.portable.parentAfterId",new ExpeditionFactDefinitionV1("physical.portable.parentAfterId",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "physical.portable.recipientId",new ExpeditionFactDefinitionV1("physical.portable.recipientId",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "physical.portable.startedAt",new ExpeditionFactDefinitionV1("physical.portable.startedAt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "physical.portable.endedAt",new ExpeditionFactDefinitionV1("physical.portable.endedAt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "physical.portable.tactical",new ExpeditionFactDefinitionV1("physical.portable.tactical",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "physical.portable.currentPlacement",new ExpeditionFactDefinitionV1("physical.portable.currentPlacement",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentObservation,codeFamily:"PortablePublicPlacement") },
                { "physical.portable.currentOwnerId",new ExpeditionFactDefinitionV1("physical.portable.currentOwnerId",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "physical.portable.currentQuantity",new ExpeditionFactDefinitionV1("physical.portable.currentQuantity",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.CurrentObservation,nativeUnit:true,ownedItemQuantity:true) },
                { "physical.inventory.childId",new ExpeditionFactDefinitionV1("physical.inventory.childId",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "physical.inventory.parentId",new ExpeditionFactDefinitionV1("physical.inventory.parentId",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "physical.inventory.createdAmount",new ExpeditionFactDefinitionV1("physical.inventory.createdAmount",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.OriginalCommit,nativeUnit:true) },
                { "physical.inventory.createdAt",new ExpeditionFactDefinitionV1("physical.inventory.createdAt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "physical.inventory.createdOwnerId",new ExpeditionFactDefinitionV1("physical.inventory.createdOwnerId",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "physical.inventory.currentOwnerId",new ExpeditionFactDefinitionV1("physical.inventory.currentOwnerId",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "physical.inventory.currentAvailable",new ExpeditionFactDefinitionV1("physical.inventory.currentAvailable",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.CurrentObservation,nativeUnit:true) },
                { "physical.inventory.currentAccess",new ExpeditionFactDefinitionV1("physical.inventory.currentAccess",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentObservation,codeFamily:"InventoryAccess") },
                { "physical.inventory.freshUntil",new ExpeditionFactDefinitionV1("physical.inventory.freshUntil",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "physical.inventory.handlingId",new ExpeditionFactDefinitionV1("physical.inventory.handlingId",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "physical.inventory.handlingKind",new ExpeditionFactDefinitionV1("physical.inventory.handlingKind",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.OriginalCommit,codeFamily:"HandlingKind") },
                { "physical.inventory.handlingStartedAt",new ExpeditionFactDefinitionV1("physical.inventory.handlingStartedAt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "physical.inventory.handlingEndedAt",new ExpeditionFactDefinitionV1("physical.inventory.handlingEndedAt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "physical.inventory.handlingTactical",new ExpeditionFactDefinitionV1("physical.inventory.handlingTactical",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "physical.intake.id",new ExpeditionFactDefinitionV1("physical.intake.id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "physical.intake.status",new ExpeditionFactDefinitionV1("physical.intake.status",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentObservation,codeFamily:"IntakeStatus") },
                { "physical.intake.lotId",new ExpeditionFactDefinitionV1("physical.intake.lotId",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "physical.intake.reservationId",new ExpeditionFactDefinitionV1("physical.intake.reservationId",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "physical.intake.reservedAmount",new ExpeditionFactDefinitionV1("physical.intake.reservedAmount",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.OriginalCommit,nativeUnit:true) },
                { "physical.intake.startedAt",new ExpeditionFactDefinitionV1("physical.intake.startedAt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "physical.intake.endedAt",new ExpeditionFactDefinitionV1("physical.intake.endedAt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.ResolvingCommit) },
                { "physical.intake.consumedAmount",new ExpeditionFactDefinitionV1("physical.intake.consumedAmount",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.CurrentObservation,nativeUnit:true) },
                { "physical.intake.releasedAmount",new ExpeditionFactDefinitionV1("physical.intake.releasedAmount",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.CurrentObservation,nativeUnit:true) },
                { "physical.intake.remainingClaimAmount",new ExpeditionFactDefinitionV1("physical.intake.remainingClaimAmount",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.CurrentObservation,nativeUnit:true) },
                { "physical.intake.attemptConsumedDelta",new ExpeditionFactDefinitionV1("physical.intake.attemptConsumedDelta",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.OriginalCommit,nativeUnit:true) },
                { "physical.vessel.eventId",new ExpeditionFactDefinitionV1("physical.vessel.eventId",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "physical.vessel.id",new ExpeditionFactDefinitionV1("physical.vessel.id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "physical.vessel.handlingKind",new ExpeditionFactDefinitionV1("physical.vessel.handlingKind",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.OriginalCommit,codeFamily:"HandlingKind") },
                { "physical.vessel.locationBeforeId",new ExpeditionFactDefinitionV1("physical.vessel.locationBeforeId",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "physical.vessel.locationAfterId",new ExpeditionFactDefinitionV1("physical.vessel.locationAfterId",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "physical.vessel.custodianBeforeId",new ExpeditionFactDefinitionV1("physical.vessel.custodianBeforeId",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "physical.vessel.custodianAfterId",new ExpeditionFactDefinitionV1("physical.vessel.custodianAfterId",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "physical.vessel.startedAt",new ExpeditionFactDefinitionV1("physical.vessel.startedAt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "physical.vessel.endedAt",new ExpeditionFactDefinitionV1("physical.vessel.endedAt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "physical.vessel.tactical",new ExpeditionFactDefinitionV1("physical.vessel.tactical",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "physical.vessel.currentOwnerId",new ExpeditionFactDefinitionV1("physical.vessel.currentOwnerId",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "physical.vessel.currentCustodianId",new ExpeditionFactDefinitionV1("physical.vessel.currentCustodianId",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "physical.container.currentOpen",new ExpeditionFactDefinitionV1("physical.container.currentOpen",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "physical.container.controlledOpeningAt",new ExpeditionFactDefinitionV1("physical.container.controlledOpeningAt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "physical.container.openingEvidenceId",new ExpeditionFactDefinitionV1("physical.container.openingEvidenceId",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "physical.container.openingKind",new ExpeditionFactDefinitionV1("physical.container.openingKind",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.OriginalCommit,codeFamily:"HarvestPreservationEvidenceKind") },
                { "physical.container.currentProtection",new ExpeditionFactDefinitionV1("physical.container.currentProtection",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.CurrentObservation) },
            };
        private static readonly string[] HandlePortableEquipmentPhysicalKeysV1 = {
            "physical.portable.eventId",
            "physical.portable.itemId",
            "physical.portable.operation",
            "physical.portable.placementBefore",
            "physical.portable.placementAfter",
            "physical.portable.parentBeforeId",
            "physical.portable.parentAfterId",
            "physical.portable.recipientId",
            "physical.portable.startedAt",
            "physical.portable.endedAt",
            "physical.portable.tactical",
            "physical.portable.currentPlacement",
            "physical.portable.currentOwnerId",
            "physical.portable.currentQuantity",
        };
        private static readonly string[] EquipPortableItemPhysicalKeysV1 = {
            "physical.portable.eventId",
            "physical.portable.itemId",
            "physical.portable.operation",
            "physical.portable.placementBefore",
            "physical.portable.placementAfter",
            "physical.portable.parentBeforeId",
            "physical.portable.parentAfterId",
            "physical.portable.recipientId",
            "physical.portable.startedAt",
            "physical.portable.endedAt",
            "physical.portable.tactical",
            "physical.portable.currentPlacement",
            "physical.portable.currentOwnerId",
            "physical.portable.currentQuantity",
        };
        private static readonly string[] RemovePortableItemPhysicalKeysV1 = {
            "physical.portable.eventId",
            "physical.portable.itemId",
            "physical.portable.operation",
            "physical.portable.placementBefore",
            "physical.portable.placementAfter",
            "physical.portable.parentBeforeId",
            "physical.portable.parentAfterId",
            "physical.portable.recipientId",
            "physical.portable.startedAt",
            "physical.portable.endedAt",
            "physical.portable.tactical",
            "physical.portable.currentPlacement",
            "physical.portable.currentOwnerId",
            "physical.portable.currentQuantity",
        };
        private static readonly string[] HandleInventoryPhysicalKeysV1 = {
            "physical.inventory.childId",
            "physical.inventory.parentId",
            "physical.inventory.createdAmount",
            "physical.inventory.createdAt",
            "physical.inventory.createdOwnerId",
            "physical.inventory.currentOwnerId",
            "physical.inventory.currentAvailable",
            "physical.inventory.currentAccess",
            "physical.inventory.freshUntil",
            "physical.inventory.handlingId",
            "physical.inventory.handlingKind",
            "physical.inventory.handlingStartedAt",
            "physical.inventory.handlingEndedAt",
            "physical.inventory.handlingTactical",
        };
        private static readonly string[] PortionInventoryPhysicalKeysV1 = {
            "physical.inventory.childId",
            "physical.inventory.parentId",
            "physical.inventory.createdAmount",
            "physical.inventory.createdAt",
            "physical.inventory.createdOwnerId",
            "physical.inventory.currentOwnerId",
            "physical.inventory.currentAvailable",
            "physical.inventory.currentAccess",
            "physical.inventory.freshUntil",
        };
        private static readonly string[] StartIntakePhysicalKeysV1 = {
            "physical.intake.id",
            "physical.intake.status",
            "physical.intake.lotId",
            "physical.intake.reservationId",
            "physical.intake.reservedAmount",
            "physical.intake.startedAt",
            "physical.intake.endedAt",
            "physical.intake.consumedAmount",
            "physical.intake.releasedAmount",
            "physical.intake.remainingClaimAmount",
            "physical.intake.attemptConsumedDelta",
        };
        private static readonly string[] InterruptIntakePhysicalKeysV1 = {
            "physical.intake.id",
            "physical.intake.status",
            "physical.intake.lotId",
            "physical.intake.reservationId",
            "physical.intake.reservedAmount",
            "physical.intake.startedAt",
            "physical.intake.endedAt",
            "physical.intake.consumedAmount",
            "physical.intake.releasedAmount",
            "physical.intake.remainingClaimAmount",
            "physical.intake.attemptConsumedDelta",
        };
        private static readonly string[] HandleVesselPhysicalKeysV1 = {
            "physical.vessel.eventId",
            "physical.vessel.id",
            "physical.vessel.handlingKind",
            "physical.vessel.locationBeforeId",
            "physical.vessel.locationAfterId",
            "physical.vessel.custodianBeforeId",
            "physical.vessel.custodianAfterId",
            "physical.vessel.startedAt",
            "physical.vessel.endedAt",
            "physical.vessel.tactical",
            "physical.vessel.currentOwnerId",
            "physical.vessel.currentCustodianId",
        };
        private static readonly string[] ContainerPhysicalKeysV1 = {
            "physical.portable.eventId",
            "physical.portable.itemId",
            "physical.portable.operation",
            "physical.portable.placementBefore",
            "physical.portable.placementAfter",
            "physical.portable.parentBeforeId",
            "physical.portable.parentAfterId",
            "physical.portable.recipientId",
            "physical.portable.startedAt",
            "physical.portable.endedAt",
            "physical.portable.tactical",
            "physical.portable.currentPlacement",
            "physical.portable.currentOwnerId",
            "physical.portable.currentQuantity",
            "physical.container.currentOpen",
            "physical.container.controlledOpeningAt",
            "physical.container.openingEvidenceId",
            "physical.container.openingKind",
            "physical.container.currentProtection",
        };
        private static bool PhysicalFactsKindV1(CommandKind kind)
            =>kind==CommandKind.HandlePortableEquipment||kind==CommandKind.EquipPortableItem||kind==CommandKind.RemovePortableItem||kind==CommandKind.HandleInventory||kind==CommandKind.PortionInventory||kind==CommandKind.StartIntake||kind==CommandKind.InterruptIntake||kind==CommandKind.HandleVessel||kind==CommandKind.OpenPortableContainer||kind==CommandKind.ClosePortableContainer;
        private static string[] PhysicalFactKeysV1(CommandKind kind)
            =>kind==CommandKind.OpenPortableContainer||kind==CommandKind.ClosePortableContainer?ContainerPhysicalKeysV1
                :kind==CommandKind.HandleVessel?HandleVesselPhysicalKeysV1
                :kind==CommandKind.HandlePortableEquipment?HandlePortableEquipmentPhysicalKeysV1
                :kind==CommandKind.EquipPortableItem?EquipPortableItemPhysicalKeysV1
                :kind==CommandKind.RemovePortableItem?RemovePortableItemPhysicalKeysV1
                :kind==CommandKind.HandleInventory?HandleInventoryPhysicalKeysV1
                :kind==CommandKind.PortionInventory?PortionInventoryPhysicalKeysV1
                :kind==CommandKind.StartIntake?StartIntakePhysicalKeysV1
                :InterruptIntakePhysicalKeysV1;
    }
}
#endif
