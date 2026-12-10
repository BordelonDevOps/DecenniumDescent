#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        private bool sourceCampfireReposition;

        internal TestOnlySharedWorldPolicy EnableSourceCampfireReposition()
        {
            if(initializationStarted||!sourceCampfireTechniques||sourceCampfireReposition)
                throw new InvalidOperationException("Source Reposition requires a fresh source techniques policy.");
            sourceCampfireReposition=true;
            // Bind the accepted movement procedure, not the historical advancement
            // fixture's acquisition, roster or milestones. Existing state owns the budget.
            ContentFingerprint=CampfireRepositionProfile.Prefix+TestOnlyContentManifest.Hash(ContentFingerprint
                +"|source-reposition-v1|"+CharacterAdvancementFixture.SourceReferences
                +"|actual-soldier-level2-selected-grant|own-regular-turn|bonus-action1-independent-recharge2"
                +"|rounded-half-current-walking-speed|separate-route-budget|ordinary-movement-unchanged"
                +"|no-opportunity-attack|press-and-post-step-preserved|per-step-revalidation"
                +"|actual-equipped-carried-state|owner-end-clears-unused-budget|wire128");
            return this;
        }
    }
}
#endif
