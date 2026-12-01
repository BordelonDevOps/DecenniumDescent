#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        // Scope definitions by accepted registry ID: event keys intentionally differ by operation temporal meaning.
        private static readonly IReadOnlyDictionary<string,ExpeditionFactDefinitionV1> CharterFactDefinitionsV1 =
            new Dictionary<string,ExpeditionFactDefinitionV1>(StringComparer.Ordinal) {
                { "MW-F072",new ExpeditionFactDefinitionV1("plan.id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "MW-F073",new ExpeditionFactDefinitionV1("plan.started_at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "MW-F074",new ExpeditionFactDefinitionV1("plan.status.current",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentObservation,codeFamily:"NextCharterPlanStatus") },
                { "MW-F075",new ExpeditionFactDefinitionV1("plan.status.after_attempt",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.AttemptInterval,codeFamily:"NextCharterPlanStatus") },
                { "MW-F076",new ExpeditionFactDefinitionV1("plan.remaining.current",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "MW-F077",new ExpeditionFactDefinitionV1("plan.remaining.after_attempt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "MW-F078",new ExpeditionFactDefinitionV1("plan.report.at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.ResolvingCommit) },
                { "MW-F079",new ExpeditionFactDefinitionV1("plan.report.revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.ResolvingCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "MW-F080",new ExpeditionFactDefinitionV1("plan.report.walkable",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.ResolvingCommit) },
                { "MW-F081",new ExpeditionFactDefinitionV1("plan.report.scout_capable",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.ResolvingCommit) },
                { "MW-F082",new ExpeditionFactDefinitionV1("plan.report.scout_at_stage",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.ResolvingCommit) },
                { "MW-F083",new ExpeditionFactDefinitionV1("plan.report.hazard_safety_established",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.ResolvingCommit) },
                { "MW-F084",new ExpeditionFactDefinitionV1("plan.report.departure_permitted",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.ResolvingCommit) },
                { "MW-F085",new ExpeditionFactDefinitionV1("plan.report.pressure.knowledge",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.ResolvingCommit,codeFamily:"RepresentationKnowledge") },
                { "MW-F086",new ExpeditionFactDefinitionV1("plan.report.strain.knowledge",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.ResolvingCommit,codeFamily:"RepresentationKnowledge") },
                { "MW-F087",new ExpeditionFactDefinitionV1("plan.report.rest_debt.knowledge",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.ResolvingCommit,codeFamily:"RepresentationKnowledge") },
                { "MW-F088",new ExpeditionFactDefinitionV1("plan.report.supply.root_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.ResolvingCommit) },
                { "MW-F089",new ExpeditionFactDefinitionV1("plan.report.supply.ready_available",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.ResolvingCommit,nativeUnit:true) },
                { "MW-F090",new ExpeditionFactDefinitionV1("plan.report.occupied",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.ResolvingCommit) },
                { "MW-F091",new ExpeditionFactDefinitionV1("plan.report.path_reserved",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.ResolvingCommit) },
                { "MW-F092",new ExpeditionFactDefinitionV1("plan.report.tactical_transition",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.ResolvingCommit) },
                { "MW-F093",new ExpeditionFactDefinitionV1("plan.report.approach_access.state",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.ResolvingCommit,codeFamily:"NullableBooleanState") },
                { "MW-F094",new ExpeditionFactDefinitionV1("plan.report.can_carry.state",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.ResolvingCommit,codeFamily:"NullableBooleanState") },
                { "MW-F095",new ExpeditionFactDefinitionV1("plan.report.burdened.state",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.ResolvingCommit,codeFamily:"NullableBooleanState") },
                { "MW-F096",new ExpeditionFactDefinitionV1("plan.report.actual_pounds",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.ResolvingCommit,quantityDimension:ExpeditionQuantityDimensionV1.MassPounds) },
                { "MW-F097",new ExpeditionFactDefinitionV1("plan.report.actual_pounds.knowledge",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.ResolvingCommit,codeFamily:"RepresentationKnowledge") },
                { "MW-F098",new ExpeditionFactDefinitionV1("plan.report.actual_load",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.ResolvingCommit,quantityDimension:ExpeditionQuantityDimensionV1.PrintedLoad) },
                { "MW-F099",new ExpeditionFactDefinitionV1("plan.report.actual_load.knowledge",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.ResolvingCommit,codeFamily:"RepresentationKnowledge") },
                { "MW-F100",new ExpeditionFactDefinitionV1("agreement.charter_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "MW-F101",new ExpeditionFactDefinitionV1("agreement.accepted_at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "MW-F102",new ExpeditionFactDefinitionV1("agreement.plan_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "MW-F103",new ExpeditionFactDefinitionV1("agreement.plan_report_revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "MW-F104",new ExpeditionFactDefinitionV1("agreement.prior_close_revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "MW-F105",new ExpeditionFactDefinitionV1("agreement.observed_at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "MW-F106",new ExpeditionFactDefinitionV1("agreement.observed_scout_ready",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "MW-F107",new ExpeditionFactDefinitionV1("agreement.status.current",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentObservation,codeFamily:"NextCharterAgreementStatus") },
                { "MW-F108",new ExpeditionFactDefinitionV1("agreement.departure.executed",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "MW-F109",new ExpeditionFactDefinitionV1("charter.id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "MW-F110",new ExpeditionFactDefinitionV1("charter.charter_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "MW-F111",new ExpeditionFactDefinitionV1("charter.agreement_revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "MW-F112",new ExpeditionFactDefinitionV1("charter.outcome.current",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentObservation,codeFamily:"CharterAttemptOutcome") },
                { "MW-F113",new ExpeditionFactDefinitionV1("charter.event.kind",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.OriginalCommit,codeFamily:"CharterAttemptEventKind") },
                { "MW-F114",new ExpeditionFactDefinitionV1("charter.event.command_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "MW-F115",new ExpeditionFactDefinitionV1("charter.event.revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "MW-F116",new ExpeditionFactDefinitionV1("charter.event.at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "MW-F117",new ExpeditionFactDefinitionV1("charter.admission.strain",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) },
                { "MW-F118",new ExpeditionFactDefinitionV1("charter.admission.rest_debt",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "MW-F119",new ExpeditionFactDefinitionV1("charter.event.kind",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.ResolvingCommit,codeFamily:"CharterAttemptEventKind") },
                { "MW-F120",new ExpeditionFactDefinitionV1("charter.event.command_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.ResolvingCommit) },
                { "MW-F121",new ExpeditionFactDefinitionV1("charter.event.revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.ResolvingCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "MW-F122",new ExpeditionFactDefinitionV1("charter.event.at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.ResolvingCommit) },
                { "MW-F123",new ExpeditionFactDefinitionV1("charter.observation.method",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.ResolvingCommit,codeFamily:"CharterApproachMethod") },
                { "MW-F124",new ExpeditionFactDefinitionV1("charter.observation.x",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.ResolvingCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) },
                { "MW-F125",new ExpeditionFactDefinitionV1("charter.observation.y",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.ResolvingCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) },
                { "MW-F126",new ExpeditionFactDefinitionV1("charter.observation.stage_walkable",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.ResolvingCommit) },
                { "MW-F127",new ExpeditionFactDefinitionV1("charter.observation.approach_walkable",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.ResolvingCommit) },
                { "MW-F128",new ExpeditionFactDefinitionV1("charter.observation.permission_version",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.ResolvingCommit) },
                { "MW-F129",new ExpeditionFactDefinitionV1("charter.observation.hidden_established",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.ResolvingCommit) },
                { "MW-F130",new ExpeditionFactDefinitionV1("charter.observation.future_passage_established",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.ResolvingCommit) },
            };
        private static readonly IReadOnlyDictionary<CommandKind,string[]> CharterFactIdsV1 = new Dictionary<CommandKind,string[]> {
            { CommandKind.StartNextCharterPlan,new[]{"MW-F072","MW-F073","MW-F074","MW-F075","MW-F076","MW-F077","MW-F078","MW-F079","MW-F080","MW-F081","MW-F082","MW-F083","MW-F084","MW-F085","MW-F086","MW-F087","MW-F088","MW-F089","MW-F090","MW-F091","MW-F092","MW-F093","MW-F094","MW-F095","MW-F096","MW-F097","MW-F098","MW-F099"} },
            { CommandKind.AcceptNextCharter,new[]{"MW-F100","MW-F101","MW-F102","MW-F103","MW-F104","MW-F105","MW-F106","MW-F107","MW-F108"} },
            { CommandKind.StartCharterAttempt,new[]{"MW-F109","MW-F110","MW-F111","MW-F112","MW-F113","MW-F114","MW-F115","MW-F116","MW-F117","MW-F118"} },
            { CommandKind.ObserveCharterApproach,new[]{"MW-F109","MW-F110","MW-F111","MW-F112","MW-F119","MW-F120","MW-F121","MW-F122","MW-F123","MW-F124","MW-F125","MW-F126","MW-F127","MW-F128","MW-F129","MW-F130"} },
        };
        private static bool CharterFactsKindV1(CommandKind kind)=>CharterFactIdsV1.ContainsKey(kind);
        private static string[] CharterFactKeysV1(CommandKind kind)
            =>CharterFactIdsV1[kind].Select(id=>CharterFactDefinitionsV1[id].Key).ToArray();
        private static ExpeditionFactDefinitionV1 CharterFactDefinitionV1(CommandKind kind,string key)
            =>CharterFactIdsV1[kind].Select(id=>CharterFactDefinitionsV1[id]).Single(x=>x.Key==key);
        private static ExpeditionFactDefinitionV1 AssessmentKindFactDefinitionV1(CommandKind kind,string key)
            =>FinalMagicFactsKindV1(kind)?FinalMagicFactDefinitionsV1[key]:kind==CommandKind.UseHealingRite?RiteFactDefinitionsV1[key]:kind==CommandKind.CastKnownSpell?CastFactDefinitionsV1[key]:MagicUtilityFactsKindV1(kind)?MagicUtilityFactDefinitionsV1[key]:AdvancementFactsKindV1(kind)?AdvancementFactDefinitionsV1[key]:kind==CommandKind.CloseExpeditionEpisode?CloseFactDefinitionsV1[key]:KnowledgeWorkFactsKindV1(kind)?KnowledgeWorkFactDefinitionV1(kind,key):MiningFactsKindV1(kind)?MiningFactDefinitionV1(kind,key):WaterFillFactsKindV1(kind)?WaterFillFactDefinitionV1(key):CharterFactsKindV1(kind)?CharterFactDefinitionV1(kind,key):AssessmentFactDefinitionV1(key);
    }
}
#endif
