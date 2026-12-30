using System;

namespace Decennium.Foundation
{
    // Party decisions only. Existing profiles keep their original guide.
    public static class CampfireRampartProfile
    {
        public const string Prefix = CampfireCompletionProfile.Prefix + "b2-";
        public const string Binding = "CAMPFIRE_RAMPART_V1|shield-line|pincer-return";

        public static bool IsSelected(Snapshot s) => CampfireCompletionProfile.IsSelected(s)
            && (s.ContentFingerprint.StartsWith(Prefix, StringComparison.Ordinal) || CampfireBastionProfile.IsSelected(s));
    }
}
