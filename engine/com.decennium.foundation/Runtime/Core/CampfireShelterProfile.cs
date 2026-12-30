using System;

namespace Decennium.Foundation
{
    // Party decisions only. Existing profiles keep their original guide.
    public static class CampfireShelterProfile
    {
        public const string Prefix = CampfireCompletionProfile.Prefix + "a2-";
        public const string Binding = "CAMPFIRE_SHELTER_V1|brace|covered-raids";

        public static bool IsSelected(Snapshot s) => CampfireCompletionProfile.IsSelected(s)
            && (s.ContentFingerprint.StartsWith(Prefix, StringComparison.Ordinal) || CampfireRampartProfile.IsSelected(s));
    }
}
