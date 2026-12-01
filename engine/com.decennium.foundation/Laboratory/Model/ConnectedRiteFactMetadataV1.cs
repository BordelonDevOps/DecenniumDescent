#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static readonly IReadOnlyDictionary<string,ExpeditionFactDefinitionV1> RiteFactDefinitionsV1 =
            new Dictionary<string,ExpeditionFactDefinitionV1>(StringComparer.Ordinal) {
                { "rite.target",new ExpeditionFactDefinitionV1("rite.target",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "rite.at",new ExpeditionFactDefinitionV1("rite.at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "rite.rp.before",new ExpeditionFactDefinitionV1("rite.rp.before",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) },
                { "rite.rp.paid",new ExpeditionFactDefinitionV1("rite.rp.paid",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) },
                { "rite.rp.after",new ExpeditionFactDefinitionV1("rite.rp.after",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) },
                { "rite.origin.actor",new ExpeditionFactDefinitionV1("rite.origin.actor",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "rite.origin.epoch",new ExpeditionFactDefinitionV1("rite.origin.epoch",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "rite.origin.local-start",new ExpeditionFactDefinitionV1("rite.origin.local-start",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "rite.origin.global-start",new ExpeditionFactDefinitionV1("rite.origin.global-start",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "rite.origin.carried-admission-revision",new ExpeditionFactDefinitionV1("rite.origin.carried-admission-revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "rite.stage.base.recorded",new ExpeditionFactDefinitionV1("rite.stage.base.recorded",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "rite.stage.base.hp-before",new ExpeditionFactDefinitionV1("rite.stage.base.hp-before",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "rite.stage.base.potential",new ExpeditionFactDefinitionV1("rite.stage.base.potential",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "rite.stage.base.hp-after",new ExpeditionFactDefinitionV1("rite.stage.base.hp-after",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "rite.stage.base.actual-gain",new ExpeditionFactDefinitionV1("rite.stage.base.actual-gain",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "rite.stage.ground.recorded",new ExpeditionFactDefinitionV1("rite.stage.ground.recorded",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "rite.stage.ground.hp-before",new ExpeditionFactDefinitionV1("rite.stage.ground.hp-before",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "rite.stage.ground.potential",new ExpeditionFactDefinitionV1("rite.stage.ground.potential",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "rite.stage.ground.hp-after",new ExpeditionFactDefinitionV1("rite.stage.ground.hp-after",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "rite.stage.ground.actual-gain",new ExpeditionFactDefinitionV1("rite.stage.ground.actual-gain",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "rite.stage.radiance.recorded",new ExpeditionFactDefinitionV1("rite.stage.radiance.recorded",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "rite.stage.radiance.hp-before",new ExpeditionFactDefinitionV1("rite.stage.radiance.hp-before",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "rite.stage.radiance.potential",new ExpeditionFactDefinitionV1("rite.stage.radiance.potential",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "rite.stage.radiance.hp-after",new ExpeditionFactDefinitionV1("rite.stage.radiance.hp-after",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "rite.stage.radiance.actual-gain",new ExpeditionFactDefinitionV1("rite.stage.radiance.actual-gain",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "rite.stage.aura.recorded",new ExpeditionFactDefinitionV1("rite.stage.aura.recorded",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "rite.stage.aura.hp-before",new ExpeditionFactDefinitionV1("rite.stage.aura.hp-before",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "rite.stage.aura.potential",new ExpeditionFactDefinitionV1("rite.stage.aura.potential",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "rite.stage.aura.hp-after",new ExpeditionFactDefinitionV1("rite.stage.aura.hp-after",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "rite.stage.aura.actual-gain",new ExpeditionFactDefinitionV1("rite.stage.aura.actual-gain",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "rite.stage.base.rolled-potential",new ExpeditionFactDefinitionV1("rite.stage.base.rolled-potential",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "rite.stage.ground.zone-cause",new ExpeditionFactDefinitionV1("rite.stage.ground.zone-cause",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "rite.stage.radiance.cure-preference",new ExpeditionFactDefinitionV1("rite.stage.radiance.cure-preference",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.OriginalCommit,codeFamily:"RadianceCurePreference") },
                { "rite.stage.radiance.cure-applied",new ExpeditionFactDefinitionV1("rite.stage.radiance.cure-applied",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "rite.stage.aura.requested",new ExpeditionFactDefinitionV1("rite.stage.aura.requested",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "rite.stage.aura.acquired-revision",new ExpeditionFactDefinitionV1("rite.stage.aura.acquired-revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "rite.interval.hp-before",new ExpeditionFactDefinitionV1("rite.interval.hp-before",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.AttemptInterval,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "rite.interval.hp-after",new ExpeditionFactDefinitionV1("rite.interval.hp-after",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.AttemptInterval,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "rite.action-spent.before",new ExpeditionFactDefinitionV1("rite.action-spent.before",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "rite.action-spent.after",new ExpeditionFactDefinitionV1("rite.action-spent.after",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.AttemptInterval) },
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
        private static readonly string[] RiteFactKeysV1 = new[]{"rite.target","rite.at","rite.rp.before","rite.rp.paid","rite.rp.after","rite.origin.actor","rite.origin.epoch","rite.origin.local-start","rite.origin.global-start","rite.origin.carried-admission-revision","rite.stage.base.recorded","rite.stage.base.hp-before","rite.stage.base.potential","rite.stage.base.hp-after","rite.stage.base.actual-gain","rite.stage.ground.recorded","rite.stage.ground.hp-before","rite.stage.ground.potential","rite.stage.ground.hp-after","rite.stage.ground.actual-gain","rite.stage.radiance.recorded","rite.stage.radiance.hp-before","rite.stage.radiance.potential","rite.stage.radiance.hp-after","rite.stage.radiance.actual-gain","rite.stage.aura.recorded","rite.stage.aura.hp-before","rite.stage.aura.potential","rite.stage.aura.hp-after","rite.stage.aura.actual-gain","rite.stage.base.rolled-potential","rite.stage.ground.zone-cause","rite.stage.radiance.cure-preference","rite.stage.radiance.cure-applied","rite.stage.aura.requested","rite.stage.aura.acquired-revision","rite.interval.hp-before","rite.interval.hp-after","rite.action-spent.before","rite.action-spent.after","magic.current.rp","magic.current.rp-maximum","magic.current.dissonance","magic.current.dissonance-limit","magic.current.refrain","magic.current.last-spell","magic.current.concentration.effect","magic.current.concentration.spell","magic.current.concentration.expires-at"};
    }
}
#endif
