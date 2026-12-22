#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;

namespace Decennium.Foundation.Laboratory
{
    // A distinct TEST_ONLY content tag keeps the preceding Pincer saves on
    // their original physical-touch rule, with the same wire-134 record types.
    public static class CampfireEquippedTouchProfile
    {
        internal const string Prefix=CampfireCommanderProfile.EquippedTouchPrefix;
        // Bind the owner amendment separately from the original roster's pinned
        // Paladin grant. Both sources are identified by their exact file bytes.
        internal const string Binding="equipped-touch-v1|paladin-lay-on-hands-heal-and-poisoned-cure|no-free-hand-or-handling|touch-5ft"
            +"|DescentReviewChanges/ReviewBible/data/public/class_playtests/paladin.json:sha256:9d272430a0664d58356968631d57e4b517e7fdf234d9175f45e855b334454362"
            +"|DescentReviewChanges/ReviewBible/docs/mechanics/classes/paladin.md:sha256:3f2c93d4a22242b24b9f7ff27325a60aac3f468624f1943ae46dec4a90e4bcfb";
        public static bool IsSelected(Snapshot s)=>CampfireCompletionProfile.IsSelected(s)
            &&(s.ContentFingerprint.StartsWith(Prefix,StringComparison.Ordinal)||CampfireTacticalProfile.SelectedFingerprint(s.ContentFingerprint));
    }

    public sealed partial class TestOnlySharedWorldPolicy
    {
        internal TestOnlySharedWorldPolicy EnableCampfireEquippedTouch()
        {
            if(initializationStarted||!sourceCampfireCommander||
                !ContentFingerprint.StartsWith(CampfirePincerProfile.Prefix,StringComparison.Ordinal))
                throw new InvalidOperationException("Equipped Touch requires fresh Pincer content.");
            ContentFingerprint=CampfireEquippedTouchProfile.Prefix+TestOnlyContentManifest.Hash(
                ContentFingerprint+"|"+CampfireEquippedTouchProfile.Binding);
            return this;
        }
    }
}
#endif
