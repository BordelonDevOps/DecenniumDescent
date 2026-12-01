#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static readonly IReadOnlyDictionary<string,ExpeditionFactDefinitionV1> CloseFactDefinitionsV1 =
            new Dictionary<string,ExpeditionFactDefinitionV1>(StringComparer.Ordinal) {
                { "close.episode_id",new ExpeditionFactDefinitionV1("close.episode_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // MW-F049
                { "close.at",new ExpeditionFactDefinitionV1("close.at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) }, // MW-F050
                { "close.bill_id",new ExpeditionFactDefinitionV1("close.bill_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // MW-F051
                { "close.bill_report_revision",new ExpeditionFactDefinitionV1("close.bill_report_revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // MW-F052
                { "close.outcome.metric",new ExpeditionFactDefinitionV1("close.outcome.metric",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.OriginalCommit,codeFamily:"ExpeditionCloseMetric") }, // MW-F053
                { "close.outcome.net.copper",new ExpeditionFactDefinitionV1("close.outcome.net.copper",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // MW-F054
                { "close.outcome.net.met",new ExpeditionFactDefinitionV1("close.outcome.net.met",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.OriginalCommit) }, // MW-F055
                { "close.outcome.gross.copper",new ExpeditionFactDefinitionV1("close.outcome.gross.copper",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // MW-F056
                { "close.outcome.gross.met",new ExpeditionFactDefinitionV1("close.outcome.gross.met",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.OriginalCommit) }, // MW-F057
                { "close.profit.knowledge",new ExpeditionFactDefinitionV1("close.profit.knowledge",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.OriginalCommit,codeFamily:"RepresentationKnowledge") }, // MW-F058
                { "close.coverage.fields",new ExpeditionFactDefinitionV1("close.coverage.fields",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.OriginalCommit,codeFamily:"ExpeditionCloseField",cardinality:ExpeditionCardinalityV1.List) }, // MW-F059
                { "close.coverage.knowledge",new ExpeditionFactDefinitionV1("close.coverage.knowledge",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.OriginalCommit,codeFamily:"ExpeditionCloseKnowledge") }, // MW-F060
                { "close.member.id",new ExpeditionFactDefinitionV1("close.member.id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // MW-F061
                { "close.member.hp",new ExpeditionFactDefinitionV1("close.member.hp",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // MW-F062
                { "close.member.maximum_hp",new ExpeditionFactDefinitionV1("close.member.maximum_hp",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // MW-F063
                { "close.member.temporary_hp",new ExpeditionFactDefinitionV1("close.member.temporary_hp",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // MW-F064
                { "close.member.dead",new ExpeditionFactDefinitionV1("close.member.dead",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.OriginalCommit) }, // MW-F065
                { "close.member.condition.kind",new ExpeditionFactDefinitionV1("close.member.condition.kind",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.OriginalCommit,codeFamily:"ConditionKind") }, // MW-F066
                { "close.member.condition.effective",new ExpeditionFactDefinitionV1("close.member.condition.effective",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.OriginalCommit) }, // MW-F067
                { "close.stock.id",new ExpeditionFactDefinitionV1("close.stock.id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // MW-F068
                { "close.stock.amount",new ExpeditionFactDefinitionV1("close.stock.amount",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.OriginalCommit,nativeUnit:true) }, // MW-F069
                { "close.mining.unit_id",new ExpeditionFactDefinitionV1("close.mining.unit_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) }, // MW-F070
                { "close.mining.status",new ExpeditionFactDefinitionV1("close.mining.status",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.OriginalCommit,codeFamily:"MiningUnitStatus") }, // MW-F071
            };
        private static readonly string[] CloseFactKeysV1 = new[]{"close.episode_id","close.at","close.bill_id","close.bill_report_revision","close.outcome.metric","close.outcome.net.copper","close.outcome.net.met","close.outcome.gross.copper","close.outcome.gross.met","close.profit.knowledge","close.coverage.fields","close.coverage.knowledge","close.member.id","close.member.hp","close.member.maximum_hp","close.member.temporary_hp","close.member.dead","close.member.condition.kind","close.member.condition.effective","close.stock.id","close.stock.amount","close.mining.unit_id","close.mining.status"};
    }
}
#endif
