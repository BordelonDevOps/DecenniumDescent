using System;

namespace Decennium.Foundation
{
    // Party decisions only. Existing profiles keep their original guide.
    public static class CampfireTeamProfile
    {
        public const string Prefix = CampfireCompletionProfile.Prefix + "y1-";
        public const string Binding = "CAMPFIRE_TEAM_V1|empty-crossbow|guard-under-pressure|supported-exits";

        public static bool IsSelected(Snapshot s) => CampfireCompletionProfile.IsSelected(s)
            && (s.ContentFingerprint.StartsWith(Prefix, StringComparison.Ordinal) || CampfireFlankProfile.IsSelected(s));
    }
}
