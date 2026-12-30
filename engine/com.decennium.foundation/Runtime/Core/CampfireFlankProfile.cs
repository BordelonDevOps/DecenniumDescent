using System;

namespace Decennium.Foundation
{
    // Party decisions only. Existing profiles keep their original guide.
    public static class CampfireFlankProfile
    {
        public const string Prefix = CampfireCompletionProfile.Prefix + "z1-";
        public const string Binding = "CAMPFIRE_FLANK_V1|shield-line|independent-raids";

        public static bool IsSelected(Snapshot s) => CampfireCompletionProfile.IsSelected(s)
            && (s.ContentFingerprint.StartsWith(Prefix, StringComparison.Ordinal) || CampfireShelterProfile.IsSelected(s));
    }
}
