#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static readonly IReadOnlyDictionary<string,ExpeditionFactDefinitionV1> MagicUtilityFactDefinitionsV1 =
            new Dictionary<string,ExpeditionFactDefinitionV1>(StringComparer.Ordinal) {
                { "ground.at",new ExpeditionFactDefinitionV1("ground.at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "ground.activity-kind",new ExpeditionFactDefinitionV1("ground.activity-kind",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.OriginalCommit,codeFamily:"CastingActivityKind") },
                { "ground.origin.actor",new ExpeditionFactDefinitionV1("ground.origin.actor",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "ground.origin.epoch",new ExpeditionFactDefinitionV1("ground.origin.epoch",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "ground.origin.local-start",new ExpeditionFactDefinitionV1("ground.origin.local-start",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "ground.origin.global-start",new ExpeditionFactDefinitionV1("ground.origin.global-start",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "ground.origin.carried-admission-revision",new ExpeditionFactDefinitionV1("ground.origin.carried-admission-revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "ground.context.epoch",new ExpeditionFactDefinitionV1("ground.context.epoch",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "ground.context.segment-ordinal",new ExpeditionFactDefinitionV1("ground.context.segment-ordinal",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "ground.context.in-initiative",new ExpeditionFactDefinitionV1("ground.context.in-initiative",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "ground.context.consumed-at-use",new ExpeditionFactDefinitionV1("ground.context.consumed-at-use",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "ground.settlement.status-now",new ExpeditionFactDefinitionV1("ground.settlement.status-now",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentContinuation,codeFamily:"GroundSettlementStatus") },
                { "ground.settlement.cause",new ExpeditionFactDefinitionV1("ground.settlement.cause",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.ResolvingCommit) },
                { "ground.settlement.revision",new ExpeditionFactDefinitionV1("ground.settlement.revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.ResolvingCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "ground.settlement.at",new ExpeditionFactDefinitionV1("ground.settlement.at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.ResolvingCommit) },
                { "ground.settlement.dissonance.before",new ExpeditionFactDefinitionV1("ground.settlement.dissonance.before",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.ResolvingCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) },
                { "ground.settlement.dissonance.after",new ExpeditionFactDefinitionV1("ground.settlement.dissonance.after",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.ResolvingCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) },
                { "ground.settlement.magical-activity",new ExpeditionFactDefinitionV1("ground.settlement.magical-activity",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.ResolvingCommit) },
                { "ground.settlement.grounding",new ExpeditionFactDefinitionV1("ground.settlement.grounding",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.ResolvingCommit) },
                { "ground.settlement.proficiency",new ExpeditionFactDefinitionV1("ground.settlement.proficiency",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.ResolvingCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) },
                { "ground.settlement.oma.reason",new ExpeditionFactDefinitionV1("ground.settlement.oma.reason",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.ResolvingCommit,codeFamily:"MagicalSettlementReason") },
                { "ground.settlement.oma.idle-eligible",new ExpeditionFactDefinitionV1("ground.settlement.oma.idle-eligible",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.ResolvingCommit) },
                { "ground.settlement.oma.segment-ordinal",new ExpeditionFactDefinitionV1("ground.settlement.oma.segment-ordinal",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.ResolvingCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "ground.settlement.oma.context-epoch",new ExpeditionFactDefinitionV1("ground.settlement.oma.context-epoch",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.ResolvingCommit) },
                { "ground.action-spent.before",new ExpeditionFactDefinitionV1("ground.action-spent.before",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "ground.action-spent.after",new ExpeditionFactDefinitionV1("ground.action-spent.after",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "concentration.end.effect",new ExpeditionFactDefinitionV1("concentration.end.effect",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "concentration.end.spell",new ExpeditionFactDefinitionV1("concentration.end.spell",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "concentration.end.at",new ExpeditionFactDefinitionV1("concentration.end.at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "concentration.end.reason",new ExpeditionFactDefinitionV1("concentration.end.reason",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.OriginalCommit,codeFamily:"SpellEffectEndReason") },
                { "concentration.end.original-cast",new ExpeditionFactDefinitionV1("concentration.end.original-cast",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "concentration.end.original-cast-revision",new ExpeditionFactDefinitionV1("concentration.end.original-cast-revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "concentration.end.action-spent.before",new ExpeditionFactDefinitionV1("concentration.end.action-spent.before",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "concentration.end.action-spent.after",new ExpeditionFactDefinitionV1("concentration.end.action-spent.after",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "aura.focus.observation",new ExpeditionFactDefinitionV1("aura.focus.observation",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "aura.focus.at",new ExpeditionFactDefinitionV1("aura.focus.at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "aura.focus.origin.actor",new ExpeditionFactDefinitionV1("aura.focus.origin.actor",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "aura.focus.origin.epoch",new ExpeditionFactDefinitionV1("aura.focus.origin.epoch",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "aura.focus.origin.local-start",new ExpeditionFactDefinitionV1("aura.focus.origin.local-start",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "aura.focus.origin.global-start",new ExpeditionFactDefinitionV1("aura.focus.origin.global-start",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "aura.focus.origin.carried-admission-revision",new ExpeditionFactDefinitionV1("aura.focus.origin.carried-admission-revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "aura.focus.school",new ExpeditionFactDefinitionV1("aura.focus.school",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.OriginalCommit,codeFamily:"public-school") },
                { "aura.focus.cell-at-attempt",new ExpeditionFactDefinitionV1("aura.focus.cell-at-attempt",ExpeditionValueKindV1.GridCell,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "aura.current.observation",new ExpeditionFactDefinitionV1("aura.current.observation",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "aura.current.cell",new ExpeditionFactDefinitionV1("aura.current.cell",ExpeditionValueKindV1.GridCell,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "aura.current.focused",new ExpeditionFactDefinitionV1("aura.current.focused",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "aura.current.school",new ExpeditionFactDefinitionV1("aura.current.school",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentObservation,codeFamily:"public-school") },
                { "aura.focus.action-spent.before",new ExpeditionFactDefinitionV1("aura.focus.action-spent.before",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "aura.focus.action-spent.after",new ExpeditionFactDefinitionV1("aura.focus.action-spent.after",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "magic.current.rp",new ExpeditionFactDefinitionV1("magic.current.rp",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.CurrentObservation,integerWidth:ExpeditionIntegerWidthV1.Int32) },
                { "magic.current.rp-maximum",new ExpeditionFactDefinitionV1("magic.current.rp-maximum",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.CurrentObservation,integerWidth:ExpeditionIntegerWidthV1.Int32) },
                { "magic.current.dissonance",new ExpeditionFactDefinitionV1("magic.current.dissonance",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.CurrentObservation,integerWidth:ExpeditionIntegerWidthV1.Int32) },
                { "magic.current.dissonance-limit",new ExpeditionFactDefinitionV1("magic.current.dissonance-limit",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.CurrentObservation,integerWidth:ExpeditionIntegerWidthV1.Int32) },
                { "magic.current.refrain",new ExpeditionFactDefinitionV1("magic.current.refrain",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.CurrentObservation,integerWidth:ExpeditionIntegerWidthV1.Int32) },
                { "magic.current.last-spell",new ExpeditionFactDefinitionV1("magic.current.last-spell",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "magic.current.concentration.effect",new ExpeditionFactDefinitionV1("magic.current.concentration.effect",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentContinuation) },
                { "magic.current.concentration.spell",new ExpeditionFactDefinitionV1("magic.current.concentration.spell",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentContinuation) },
                { "magic.current.concentration.expires-at",new ExpeditionFactDefinitionV1("magic.current.concentration.expires-at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentContinuation) },
            };
        private static bool MagicUtilityFactsKindV1(CommandKind kind)=>kind==CommandKind.GroundCastingStrain||kind==CommandKind.EndSpellConcentration||kind==CommandKind.FocusDetectedAura;
        private static string[] MagicUtilityFactKeysV1(CommandKind kind) {
            switch(kind) {
                case CommandKind.GroundCastingStrain:return new[]{"ground.at","ground.activity-kind","ground.origin.actor","ground.origin.epoch","ground.origin.local-start","ground.origin.global-start","ground.origin.carried-admission-revision","ground.context.epoch","ground.context.segment-ordinal","ground.context.in-initiative","ground.context.consumed-at-use","ground.settlement.status-now","ground.settlement.cause","ground.settlement.revision","ground.settlement.at","ground.settlement.dissonance.before","ground.settlement.dissonance.after","ground.settlement.magical-activity","ground.settlement.grounding","ground.settlement.proficiency","ground.settlement.oma.reason","ground.settlement.oma.idle-eligible","ground.settlement.oma.segment-ordinal","ground.settlement.oma.context-epoch","ground.action-spent.before","ground.action-spent.after","magic.current.rp","magic.current.rp-maximum","magic.current.dissonance","magic.current.dissonance-limit","magic.current.refrain","magic.current.last-spell","magic.current.concentration.effect","magic.current.concentration.spell","magic.current.concentration.expires-at"};
                case CommandKind.EndSpellConcentration:return new[]{"concentration.end.effect","concentration.end.spell","concentration.end.at","concentration.end.reason","concentration.end.original-cast","concentration.end.original-cast-revision","concentration.end.action-spent.before","concentration.end.action-spent.after","magic.current.rp","magic.current.rp-maximum","magic.current.dissonance","magic.current.dissonance-limit","magic.current.refrain","magic.current.last-spell","magic.current.concentration.effect","magic.current.concentration.spell","magic.current.concentration.expires-at"};
                case CommandKind.FocusDetectedAura:return new[]{"aura.focus.observation","aura.focus.at","aura.focus.origin.actor","aura.focus.origin.epoch","aura.focus.origin.local-start","aura.focus.origin.global-start","aura.focus.origin.carried-admission-revision","aura.focus.school","aura.focus.cell-at-attempt","aura.current.observation","aura.current.cell","aura.current.focused","aura.current.school","aura.focus.action-spent.before","aura.focus.action-spent.after","magic.current.rp","magic.current.rp-maximum","magic.current.dissonance","magic.current.dissonance-limit","magic.current.refrain","magic.current.last-spell","magic.current.concentration.effect","magic.current.concentration.spell","magic.current.concentration.expires-at"};
                default:throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }
    }
}
#endif
