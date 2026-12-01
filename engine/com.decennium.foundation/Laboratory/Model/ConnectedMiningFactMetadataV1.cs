#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static readonly IReadOnlyDictionary<string,ExpeditionFactDefinitionV1> MiningFactDefinitionsV1 =
            new Dictionary<string,ExpeditionFactDefinitionV1>(StringComparer.Ordinal) {
                { "MW-F163",new ExpeditionFactDefinitionV1("work.id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "MW-F164",new ExpeditionFactDefinitionV1("work.started_at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "MW-F165",new ExpeditionFactDefinitionV1("work.status.current",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentObservation,codeFamily:"MiningAttemptStatus") },
                { "MW-F166",new ExpeditionFactDefinitionV1("work.status.before_attempt",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.AttemptInterval,codeFamily:"MiningAttemptStatus") },
                { "MW-F167",new ExpeditionFactDefinitionV1("work.status.after_attempt",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.AttemptInterval,codeFamily:"MiningAttemptStatus") },
                { "MW-F168",new ExpeditionFactDefinitionV1("work.labor.current",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "MW-F169",new ExpeditionFactDefinitionV1("work.labor.before_attempt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "MW-F170",new ExpeditionFactDefinitionV1("work.labor.after_attempt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "MW-F171",new ExpeditionFactDefinitionV1("work.retained.current",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "MW-F172",new ExpeditionFactDefinitionV1("work.retained.before_attempt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "MW-F173",new ExpeditionFactDefinitionV1("work.retained.after_attempt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "MW-F174",new ExpeditionFactDefinitionV1("work.remaining.current",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "MW-F175",new ExpeditionFactDefinitionV1("work.remaining.before_attempt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "MW-F176",new ExpeditionFactDefinitionV1("work.remaining.after_attempt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "MW-F177",new ExpeditionFactDefinitionV1("work.claim.ids",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentObservation,cardinality:ExpeditionCardinalityV1.List) },
                { "MW-F178",new ExpeditionFactDefinitionV1("work.claim.amount",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.CurrentObservation,nativeUnit:true) },
                { "MW-F179",new ExpeditionFactDefinitionV1("work.claim.consumed",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.CurrentObservation,nativeUnit:true) },
                { "MW-F180",new ExpeditionFactDefinitionV1("work.claim.released",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.CurrentObservation,nativeUnit:true) },
                { "MW-F181",new ExpeditionFactDefinitionV1("work.claim.remaining",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.CurrentObservation,nativeUnit:true) },
                { "MW-F182",new ExpeditionFactDefinitionV1("work.claim.status",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentObservation,codeFamily:"ReservationStatus") },
                { "MW-F183",new ExpeditionFactDefinitionV1("work.booking.ids",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentObservation,cardinality:ExpeditionCardinalityV1.List) },
                { "MW-F184",new ExpeditionFactDefinitionV1("work.booking.start",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "MW-F185",new ExpeditionFactDefinitionV1("work.booking.end",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "MW-F186",new ExpeditionFactDefinitionV1("work.booking.includes_future",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "MW-F187",new ExpeditionFactDefinitionV1("mining.stage.current",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentObservation,codeFamily:"MiningWorkStage") },
                { "MW-F188",new ExpeditionFactDefinitionV1("mining.committed_at.current",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "MW-F189",new ExpeditionFactDefinitionV1("mining.visible_unit.ids",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentObservation,cardinality:ExpeditionCardinalityV1.List) },
                { "MW-F190",new ExpeditionFactDefinitionV1("mining.visible_unit.category.current",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "MW-F191",new ExpeditionFactDefinitionV1("mining.visible_unit.status.current",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentObservation,codeFamily:"MiningUnitStatus") },
                { "MW-F192",new ExpeditionFactDefinitionV1("mining.visible_unit.received_lot.current",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "MW-F193",new ExpeditionFactDefinitionV1("mining.check.degree.current",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentObservation,codeFamily:"MiningCheckDegree") },
                { "MW-F194",new ExpeditionFactDefinitionV1("mining.check.first_die.current",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.CurrentObservation,integerWidth:ExpeditionIntegerWidthV1.Int32) },
                { "MW-F195",new ExpeditionFactDefinitionV1("mining.check.second_die.current",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.CurrentObservation,integerWidth:ExpeditionIntegerWidthV1.Int32) },
                { "MW-F196",new ExpeditionFactDefinitionV1("mining.check.natural.current",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.CurrentObservation,integerWidth:ExpeditionIntegerWidthV1.Int32) },
                { "MW-F197",new ExpeditionFactDefinitionV1("mining.check.modifier.current",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.CurrentObservation,integerWidth:ExpeditionIntegerWidthV1.Int32) },
                { "MW-F198",new ExpeditionFactDefinitionV1("mining.check.resolved_at.current",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "MW-F199",new ExpeditionFactDefinitionV1("mining.accident.packet_damage.current",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.CurrentObservation,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "MW-F200",new ExpeditionFactDefinitionV1("actor.hp.before_attempt",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.AttemptInterval,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "MW-F201",new ExpeditionFactDefinitionV1("actor.hp.after_attempt",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.AttemptInterval,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "MW-F202",new ExpeditionFactDefinitionV1("mining.resolution.cause_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "MW-F203",new ExpeditionFactDefinitionV1("work.id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "MW-F204",new ExpeditionFactDefinitionV1("work.started_at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "MW-F205",new ExpeditionFactDefinitionV1("work.status.current",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentObservation,codeFamily:"MiningAttemptStatus") },
                { "MW-F206",new ExpeditionFactDefinitionV1("work.status.before_attempt",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.AttemptInterval,codeFamily:"MiningAttemptStatus") },
                { "MW-F207",new ExpeditionFactDefinitionV1("work.status.after_attempt",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.AttemptInterval,codeFamily:"MiningAttemptStatus") },
                { "MW-F208",new ExpeditionFactDefinitionV1("work.labor.current",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "MW-F209",new ExpeditionFactDefinitionV1("work.labor.before_attempt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "MW-F210",new ExpeditionFactDefinitionV1("work.labor.after_attempt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "MW-F211",new ExpeditionFactDefinitionV1("work.retained.current",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "MW-F212",new ExpeditionFactDefinitionV1("work.retained.before_attempt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "MW-F213",new ExpeditionFactDefinitionV1("work.retained.after_attempt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "MW-F214",new ExpeditionFactDefinitionV1("work.remaining.current",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "MW-F215",new ExpeditionFactDefinitionV1("work.remaining.before_attempt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "MW-F216",new ExpeditionFactDefinitionV1("work.remaining.after_attempt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "MW-F217",new ExpeditionFactDefinitionV1("work.claim.ids",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentObservation,cardinality:ExpeditionCardinalityV1.List) },
                { "MW-F218",new ExpeditionFactDefinitionV1("work.claim.amount",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.CurrentObservation,nativeUnit:true) },
                { "MW-F219",new ExpeditionFactDefinitionV1("work.claim.consumed",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.CurrentObservation,nativeUnit:true) },
                { "MW-F220",new ExpeditionFactDefinitionV1("work.claim.released",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.CurrentObservation,nativeUnit:true) },
                { "MW-F221",new ExpeditionFactDefinitionV1("work.claim.remaining",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.CurrentObservation,nativeUnit:true) },
                { "MW-F222",new ExpeditionFactDefinitionV1("work.claim.status",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentObservation,codeFamily:"ReservationStatus") },
                { "MW-F223",new ExpeditionFactDefinitionV1("work.booking.ids",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentObservation,cardinality:ExpeditionCardinalityV1.List) },
                { "MW-F224",new ExpeditionFactDefinitionV1("work.booking.start",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "MW-F225",new ExpeditionFactDefinitionV1("work.booking.end",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "MW-F226",new ExpeditionFactDefinitionV1("work.booking.includes_future",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "MW-F227",new ExpeditionFactDefinitionV1("mining.stage.current",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentObservation,codeFamily:"MiningWorkStage") },
                { "MW-F228",new ExpeditionFactDefinitionV1("mining.committed_at.current",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentObservation) },
            };
        private static readonly IReadOnlyDictionary<CommandKind,string[]> MiningFactIdsV1 = new Dictionary<CommandKind,string[]> {
            { CommandKind.StartMining,new[]{"MW-F163","MW-F164","MW-F165","MW-F166","MW-F167","MW-F168","MW-F169","MW-F170","MW-F171","MW-F172","MW-F173","MW-F174","MW-F175","MW-F176","MW-F177","MW-F178","MW-F179","MW-F180","MW-F181","MW-F182","MW-F183","MW-F184","MW-F185","MW-F186","MW-F187","MW-F188","MW-F189","MW-F190","MW-F191","MW-F192","MW-F193","MW-F194","MW-F195","MW-F196","MW-F197","MW-F198","MW-F199","MW-F200","MW-F201","MW-F202"} },
            { CommandKind.PauseMining,new[]{"MW-F203","MW-F204","MW-F205","MW-F206","MW-F207","MW-F208","MW-F209","MW-F210","MW-F211","MW-F212","MW-F213","MW-F214","MW-F215","MW-F216","MW-F217","MW-F218","MW-F219","MW-F220","MW-F221","MW-F222","MW-F223","MW-F224","MW-F225","MW-F226","MW-F227","MW-F228","MW-F189","MW-F190","MW-F191","MW-F192","MW-F193","MW-F194","MW-F195","MW-F196","MW-F197","MW-F198","MW-F199","MW-F200","MW-F201","MW-F202"} },
            { CommandKind.ResumeMining,new[]{"MW-F203","MW-F204","MW-F205","MW-F206","MW-F207","MW-F208","MW-F209","MW-F210","MW-F211","MW-F212","MW-F213","MW-F214","MW-F215","MW-F216","MW-F217","MW-F218","MW-F219","MW-F220","MW-F221","MW-F222","MW-F223","MW-F224","MW-F225","MW-F226","MW-F227","MW-F228","MW-F189","MW-F190","MW-F191","MW-F192","MW-F193","MW-F194","MW-F195","MW-F196","MW-F197","MW-F198","MW-F199","MW-F200","MW-F201","MW-F202"} },
        };
        private static bool MiningFactsKindV1(CommandKind kind)=>MiningFactIdsV1.ContainsKey(kind);
        private static string[] MiningFactKeysV1(CommandKind kind)=>MiningFactIdsV1[kind].Select(id=>MiningFactDefinitionsV1[id].Key).ToArray();
        private static ExpeditionFactDefinitionV1 MiningFactDefinitionV1(CommandKind kind,string key)
            =>MiningFactIdsV1[kind].Select(id=>MiningFactDefinitionsV1[id]).Single(x=>x.Key==key);
    }
}
#endif
