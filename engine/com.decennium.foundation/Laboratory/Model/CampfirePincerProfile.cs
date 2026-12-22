#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;

namespace Decennium.Foundation.Laboratory
{
    // The distinct profile tag retains all Commander grants and wire records. The new
    // behavior is opt-in, including during receipt verification and restore.
    public static class CampfirePincerProfile
    {
        internal const string Prefix = CampfireCommanderProfile.PincerPrefix;
        internal const string Binding = "pincer-v1|wardens-posts-observed-control-guard-stores-and-breached-passage|declared-finesse-first-own-surprised-undisturbed";
        public static bool IsSelected(Snapshot s) => CampfireCommanderProfile.IsSelected(s)
            && (s.ContentFingerprint.StartsWith(Prefix, StringComparison.Ordinal)
                || CampfireEquippedTouchProfile.IsSelected(s));
    }

    public sealed partial class TestOnlySharedWorldPolicy
    {
        internal TestOnlySharedWorldPolicy EnableCampfirePincer()
        {
            if (initializationStarted || !sourceCampfireCommander ||
                !ContentFingerprint.StartsWith(CampfireCommanderProfile.Prefix, StringComparison.Ordinal))
                throw new InvalidOperationException("Pincer requires fresh Commander content.");
            ContentFingerprint = CampfirePincerProfile.Prefix + TestOnlyContentManifest.Hash(
                ContentFingerprint + "|" + CampfirePincerProfile.Binding);
            return this;
        }
    }
}
#endif
