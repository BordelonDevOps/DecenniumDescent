#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static readonly IReadOnlyDictionary<string,ExpeditionFactDefinitionV1> CareFactDefinitionsV1 =
            new Dictionary<string,ExpeditionFactDefinitionV1>(StringComparer.Ordinal) {
                { "care.stabilization.at",new ExpeditionFactDefinitionV1("care.stabilization.at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "care.stabilization.actionSpent",new ExpeditionFactDefinitionV1("care.stabilization.actionSpent",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "care.stabilization.first",new ExpeditionFactDefinitionV1("care.stabilization.first",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) },
                { "care.stabilization.second",new ExpeditionFactDefinitionV1("care.stabilization.second",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) },
                { "care.stabilization.natural",new ExpeditionFactDefinitionV1("care.stabilization.natural",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) },
                { "care.stabilization.modifier",new ExpeditionFactDefinitionV1("care.stabilization.modifier",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) },
                { "care.stabilization.total",new ExpeditionFactDefinitionV1("care.stabilization.total",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "care.stabilization.succeeded",new ExpeditionFactDefinitionV1("care.stabilization.succeeded",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "care.stabilization.recoveryDie",new ExpeditionFactDefinitionV1("care.stabilization.recoveryDie",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) },
                { "care.stabilization.recoveryAt",new ExpeditionFactDefinitionV1("care.stabilization.recoveryAt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "care.stabilization.guidanceD4",new ExpeditionFactDefinitionV1("care.stabilization.guidanceD4",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) },
                { "care.wound.id",new ExpeditionFactDefinitionV1("care.wound.id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "care.wound.startedAt",new ExpeditionFactDefinitionV1("care.wound.startedAt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "care.wound.dueAt",new ExpeditionFactDefinitionV1("care.wound.dueAt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "care.wound.linkedInjury",new ExpeditionFactDefinitionV1("care.wound.linkedInjury",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) },
                { "care.wound.outcome",new ExpeditionFactDefinitionV1("care.wound.outcome",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentContinuation,codeFamily:"WoundTreatmentOutcome") },
                { "care.wound.endedAt",new ExpeditionFactDefinitionV1("care.wound.endedAt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.ResolvingCommit) },
                { "care.wound.first",new ExpeditionFactDefinitionV1("care.wound.first",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.ResolvingCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) },
                { "care.wound.second",new ExpeditionFactDefinitionV1("care.wound.second",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.ResolvingCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) },
                { "care.wound.natural",new ExpeditionFactDefinitionV1("care.wound.natural",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.ResolvingCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) },
                { "care.wound.modifier",new ExpeditionFactDefinitionV1("care.wound.modifier",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.ResolvingCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) },
                { "care.wound.stock.kitReserved",new ExpeditionFactDefinitionV1("care.wound.stock.kitReserved",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.OriginalCommit,nativeUnit:true) },
                { "care.wound.stock.rationsConsumed",new ExpeditionFactDefinitionV1("care.wound.stock.rationsConsumed",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.OriginalCommit,nativeUnit:true) },
                { "care.wound.stock.waterAConsumed",new ExpeditionFactDefinitionV1("care.wound.stock.waterAConsumed",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.OriginalCommit,nativeUnit:true) },
                { "care.wound.stock.waterBConsumed",new ExpeditionFactDefinitionV1("care.wound.stock.waterBConsumed",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.OriginalCommit,nativeUnit:true) },
                { "care.wound.stock.lampOilConsumed",new ExpeditionFactDefinitionV1("care.wound.stock.lampOilConsumed",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.OriginalCommit,nativeUnit:true) },
                { "care.wound.stock.sundriesConsumed",new ExpeditionFactDefinitionV1("care.wound.stock.sundriesConsumed",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.OriginalCommit,nativeUnit:true) },
                { "care.wound.stock.kitReleased",new ExpeditionFactDefinitionV1("care.wound.stock.kitReleased",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.ResolvingCommit,nativeUnit:true) },
                { "care.wound.stock.kitReservationRemaining",new ExpeditionFactDefinitionV1("care.wound.stock.kitReservationRemaining",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.CurrentObservation,nativeUnit:true) },
                { "care.wound.patientStrainAdded",new ExpeditionFactDefinitionV1("care.wound.patientStrainAdded",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.ResolvingCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) },
                { "care.decay.startedAt",new ExpeditionFactDefinitionV1("care.decay.startedAt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "care.decay.deadline",new ExpeditionFactDefinitionV1("care.decay.deadline",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "care.decay.offer",new ExpeditionFactDefinitionV1("care.decay.offer",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) },
                { "care.decay.accepted",new ExpeditionFactDefinitionV1("care.decay.accepted",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "care.decay.end",new ExpeditionFactDefinitionV1("care.decay.end",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentContinuation,codeFamily:"TemporaryHpEnd") },
                { "care.decay.endedAt",new ExpeditionFactDefinitionV1("care.decay.endedAt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.ResolvingCommit) },
                { "care.decay.active",new ExpeditionFactDefinitionV1("care.decay.active",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.CurrentContinuation) },
            };
        private static readonly string[] StabilizeCompanionFactKeysV1 = {
            "care.stabilization.at",
            "care.stabilization.actionSpent",
            "care.stabilization.first",
            "care.stabilization.second",
            "care.stabilization.natural",
            "care.stabilization.modifier",
            "care.stabilization.total",
            "care.stabilization.succeeded",
            "care.stabilization.recoveryDie",
            "care.stabilization.recoveryAt",
            "care.stabilization.guidanceD4",
        };
        private static readonly string[] StartWoundTreatmentFactKeysV1 = {
            "care.wound.id",
            "care.wound.startedAt",
            "care.wound.dueAt",
            "care.wound.linkedInjury",
            "care.wound.outcome",
            "care.wound.endedAt",
            "care.wound.first",
            "care.wound.second",
            "care.wound.natural",
            "care.wound.modifier",
            "care.wound.stock.kitReserved",
            "care.wound.stock.rationsConsumed",
            "care.wound.stock.waterAConsumed",
            "care.wound.stock.waterBConsumed",
            "care.wound.stock.lampOilConsumed",
            "care.wound.stock.sundriesConsumed",
            "care.wound.stock.kitReleased",
            "care.wound.stock.kitReservationRemaining",
            "care.wound.patientStrainAdded",
        };
        private static readonly string[] InterruptWoundTreatmentFactKeysV1 = {
            "care.wound.id",
            "care.wound.startedAt",
            "care.wound.dueAt",
            "care.wound.linkedInjury",
            "care.wound.outcome",
            "care.wound.endedAt",
            "care.wound.first",
            "care.wound.second",
            "care.wound.natural",
            "care.wound.modifier",
            "care.wound.stock.kitReserved",
            "care.wound.stock.rationsConsumed",
            "care.wound.stock.waterAConsumed",
            "care.wound.stock.waterBConsumed",
            "care.wound.stock.lampOilConsumed",
            "care.wound.stock.sundriesConsumed",
            "care.wound.stock.kitReleased",
            "care.wound.stock.kitReservationRemaining",
            "care.wound.patientStrainAdded",
        };
        private static readonly string[] ConsumeDecayFactKeysV1 = {
            "care.decay.startedAt",
            "care.decay.deadline",
            "care.decay.offer",
            "care.decay.accepted",
            "care.decay.end",
            "care.decay.endedAt",
            "care.decay.active",
        };
        private static bool CareFactsKindV1(CommandKind kind)
            =>kind==CommandKind.StabilizeCompanion||kind==CommandKind.StartWoundTreatment||kind==CommandKind.InterruptWoundTreatment||kind==CommandKind.ConsumeDecay;
        private static string[] CareFactKeysV1(CommandKind kind)
            =>kind==CommandKind.StabilizeCompanion?StabilizeCompanionFactKeysV1
                :kind==CommandKind.StartWoundTreatment?StartWoundTreatmentFactKeysV1
                :kind==CommandKind.InterruptWoundTreatment?InterruptWoundTreatmentFactKeysV1
                :kind==CommandKind.ConsumeDecay?ConsumeDecayFactKeysV1:Array.Empty<string>();
    }
}
#endif
