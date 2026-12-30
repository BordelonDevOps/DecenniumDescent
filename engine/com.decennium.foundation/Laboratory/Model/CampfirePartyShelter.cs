#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        internal TestOnlySharedWorldPolicy EnableCampfireShelter()
        {
            if (initializationStarted || !ContentFingerprint.StartsWith(CampfireFlankProfile.Prefix, StringComparison.Ordinal))
                throw new InvalidOperationException("Defensive positioning requires the complete Flank fixture.");
            ContentFingerprint = CampfireShelterProfile.Prefix
                + TestOnlyContentManifest.Hash(ContentFingerprint + "|" + CampfireShelterProfile.Binding);
            return this;
        }
    }
}
#endif
