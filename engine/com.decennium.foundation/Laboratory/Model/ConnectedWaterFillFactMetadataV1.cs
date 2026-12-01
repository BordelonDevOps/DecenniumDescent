#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static readonly IReadOnlyDictionary<string,ExpeditionFactDefinitionV1> WaterFillFactDefinitionsV1 =
            new Dictionary<string,ExpeditionFactDefinitionV1>(StringComparer.Ordinal) {
                { "MW-F131",new ExpeditionFactDefinitionV1("work.id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "MW-F132",new ExpeditionFactDefinitionV1("work.started_at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "MW-F133",new ExpeditionFactDefinitionV1("work.status.current",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentObservation ,codeFamily:"WaterFillStatus") },
                { "MW-F134",new ExpeditionFactDefinitionV1("work.status.before_attempt",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.AttemptInterval ,codeFamily:"WaterFillStatus") },
                { "MW-F135",new ExpeditionFactDefinitionV1("work.status.after_attempt",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.AttemptInterval ,codeFamily:"WaterFillStatus") },
                { "MW-F136",new ExpeditionFactDefinitionV1("work.labor.current",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "MW-F137",new ExpeditionFactDefinitionV1("work.labor.before_attempt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "MW-F138",new ExpeditionFactDefinitionV1("work.labor.after_attempt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "MW-F139",new ExpeditionFactDefinitionV1("work.retained.current",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "MW-F140",new ExpeditionFactDefinitionV1("work.retained.before_attempt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "MW-F141",new ExpeditionFactDefinitionV1("work.retained.after_attempt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "MW-F142",new ExpeditionFactDefinitionV1("work.remaining.current",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "MW-F143",new ExpeditionFactDefinitionV1("work.remaining.before_attempt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "MW-F144",new ExpeditionFactDefinitionV1("work.remaining.after_attempt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "MW-F145",new ExpeditionFactDefinitionV1("work.claim.ids",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentObservation ,cardinality:ExpeditionCardinalityV1.List) },
                { "MW-F146",new ExpeditionFactDefinitionV1("work.claim.amount",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.CurrentObservation ,nativeUnit:true) },
                { "MW-F147",new ExpeditionFactDefinitionV1("work.claim.consumed",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.CurrentObservation ,nativeUnit:true) },
                { "MW-F148",new ExpeditionFactDefinitionV1("work.claim.released",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.CurrentObservation ,nativeUnit:true) },
                { "MW-F149",new ExpeditionFactDefinitionV1("work.claim.remaining",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.CurrentObservation ,nativeUnit:true) },
                { "MW-F150",new ExpeditionFactDefinitionV1("work.claim.status",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentObservation ,codeFamily:"ReservationStatus") },
                { "MW-F151",new ExpeditionFactDefinitionV1("work.booking.ids",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentObservation ,cardinality:ExpeditionCardinalityV1.List) },
                { "MW-F152",new ExpeditionFactDefinitionV1("work.booking.start",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "MW-F153",new ExpeditionFactDefinitionV1("work.booking.end",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "MW-F154",new ExpeditionFactDefinitionV1("work.booking.includes_future",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "MW-F155",new ExpeditionFactDefinitionV1("fill.destination_id.current",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "MW-F156",new ExpeditionFactDefinitionV1("fill.reserved_capacity.current",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.CurrentObservation ,nativeUnit:true) },
                { "MW-F157",new ExpeditionFactDefinitionV1("fill.opening_in_use.current",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "MW-F158",new ExpeditionFactDefinitionV1("fill.ended_at.current",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "MW-F159",new ExpeditionFactDefinitionV1("fill.output_lot.current",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "MW-F160",new ExpeditionFactDefinitionV1("fill.transferred.pints.current",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.CurrentObservation ,nativeUnit:true) },
                { "MW-F161",new ExpeditionFactDefinitionV1("fill.resolution.cause_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "MW-F162",new ExpeditionFactDefinitionV1("fill.source_id.current",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentObservation) },
            };
        private static bool WaterFillFactsKindV1(CommandKind kind)
            =>kind==CommandKind.StartWaterFill||kind==CommandKind.PauseWaterFill||kind==CommandKind.ResumeWaterFill||kind==CommandKind.CancelWaterFill;
        private static readonly string[] WaterFillFactIdsV1 = new[]{"MW-F131","MW-F132","MW-F133","MW-F134","MW-F135","MW-F136","MW-F137","MW-F138","MW-F139","MW-F140","MW-F141","MW-F142","MW-F143","MW-F144","MW-F145","MW-F146","MW-F147","MW-F148","MW-F149","MW-F150","MW-F151","MW-F152","MW-F153","MW-F154","MW-F155","MW-F156","MW-F157","MW-F158","MW-F159","MW-F160","MW-F161","MW-F162"};
        private static string[] WaterFillFactKeysV1()=>WaterFillFactIdsV1.Select(id=>WaterFillFactDefinitionsV1[id].Key).ToArray();
        private static ExpeditionFactDefinitionV1 WaterFillFactDefinitionV1(string key)
            =>WaterFillFactIdsV1.Select(id=>WaterFillFactDefinitionsV1[id]).Single(x=>x.Key==key);
    }
}
#endif
