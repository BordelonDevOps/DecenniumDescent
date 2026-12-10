#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        private bool sourceCampfireTechniques;

        internal TestOnlySharedWorldPolicy EnableSourceCampfireTechniques()
        {
            if(initializationStarted||!sourceCampfireOverwatch||sourceCampfireTechniques)
                throw new InvalidOperationException("Source techniques require a fresh source Overwatch policy.");
            sourceCampfireTechniques=true;
            // Reuse the accepted source/operational references only. The historical
            // fixture's roster, initialization and fingerprint factory are not selected.
            ContentFingerprint=CampfireTechniquesProfile.Prefix+TestOnlyContentManifest.Hash(ContentFingerprint
                +"|source-techniques-v1|"+SoldierTacticalTechniqueFixture.SourceReferences
                +"|actual-level4-commander-selected-covering-warning|existing-finite-standard-stock"
                +"|action-projectile-independent-recharge2|covering-d10-dex|warning-d10-no-dex-no-aggressive"
                +"|physical-ammunition-once|shared-attack-consumers-and-start-end-expiry"
                +"|preserve-live-overwatch-ally-attack-guard|wire127");
            return this;
        }
    }
}
#endif
