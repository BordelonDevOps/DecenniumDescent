#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        private bool soldierOverwatchCompositionV1;

        /// <summary>Connect the existing paid Overwatch procedure to the existing genuine
        /// Soldier build. Call before EnableSoldierSniperShotV1, which seals the new content
        /// identity. This supplies bounded lane/zone facts, not a selected card or a rider.</summary>
        public TestOnlySharedWorldPolicy EnableSoldierOverwatchV1(OverwatchDesignationFixture designation,
            OverwatchExecutionFixture execution)
        {
            if(designation==null)throw new ArgumentNullException(nameof(designation));
            if(execution==null)throw new ArgumentNullException(nameof(execution));
            if(initializationStarted||soldierSniperShotEnabled||soldierOverwatchCompositionV1
                ||soldierCharacterBuild==null||soldierInitialLoadout==null||characterAdvancement==null
                ||overwatchFoundation==null||rangedCombat==null||rangedCombat.ShooterId!=TestOnlyPolicy.ActorId
                ||overwatchRuntime!=null||overwatchExecution!=null||periodicRider!=null
                ||!SoldierOverwatchBuildSchemaV1(SelectedSchema))
                throw new InvalidOperationException("Overwatch composition requires a fresh supported Soldier build before Sniper content is sealed.");
            var periodic=PeriodicRiderFixture.ForSourceProducedOverwatch();
            string fingerprint=periodic.BindFingerprint(ContentFingerprint);
            fingerprint=designation.BindFingerprint(fingerprint);
            fingerprint=execution.BindFingerprint(fingerprint);
            fingerprint="TEST_ONLY.soldier-overwatch-v1-"+TestOnlyContentManifest.Hash(fingerprint
                +"|source-built-soldier|automatic-overwatch-existing-grant|no-manual-periodic-events|no-initial-riders");
            // Bind everything before mutation; failed configuration leaves the policy intact.
            periodicRider=periodic;overwatchRuntime=designation;overwatchExecution=execution;
            soldierOverwatchCompositionV1=true;ContentFingerprint=fingerprint;
            return this;
        }

        private static bool SoldierOverwatchBuildSchemaV1(int schema)
            =>schema==Snapshot.SoldierInitialBuildSchema||schema==Snapshot.SoldierTacticalTechniquesSchema
                ||schema==Snapshot.CharacterAdvancementHistorySchema||schema==Snapshot.TacticalAssessmentSchema
                ||schema==Snapshot.CommandStepSchema||schema==Snapshot.SuppressionFireSchema
                ||schema==Snapshot.DefensiveFormationSchema||schema==Snapshot.SharedCharacterAdvancementSchema;

        // This is the sole additional schema admission. The existing constructors and
        // their fingerprints do not opt in, and a composition not sealed by the new
        // Soldier content version cannot initialize or validate a runtime.
        private bool SoldierOverwatchRuntimeSchema(Snapshot s)
            =>soldierOverwatchCompositionV1&&soldierSniperShotEnabled&&SoldierSniperContent.IsEnabled(s)
                &&soldierCharacterBuild!=null&&soldierInitialLoadout!=null&&characterAdvancement!=null
                &&overwatchFoundation!=null&&overwatchRuntime!=null&&overwatchExecution!=null
                &&periodicRider!=null&&periodicRider.SourceProducedOnly
                &&s.SchemaVersion==SelectedSchema&&SoldierOverwatchBuildSchemaV1(s.SchemaVersion);
    }
}
#endif
