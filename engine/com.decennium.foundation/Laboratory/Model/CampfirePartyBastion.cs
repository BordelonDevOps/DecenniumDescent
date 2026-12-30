#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        internal TestOnlySharedWorldPolicy EnableCampfireBastion()
        {
            if (initializationStarted || !ContentFingerprint.StartsWith(CampfireRampartProfile.Prefix, StringComparison.Ordinal))
                throw new InvalidOperationException("Frontline tactics require the complete Rampart fixture.");
            ContentFingerprint = CampfireBastionProfile.Prefix
                + TestOnlyContentManifest.Hash(ContentFingerprint + "|" + CampfireBastionProfile.Binding);
            return this;
        }
    }
}
#endif
