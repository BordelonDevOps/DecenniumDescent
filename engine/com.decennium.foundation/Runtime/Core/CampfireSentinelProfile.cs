using System;

namespace Decennium.Foundation
{
    // Only automatic choices and their presentation change. This fixture uses
    // the complete b1 wire shape and native rules with a new content identity.
    public static class CampfireSentinelProfile
    {
        public const string Prefix = CampfireCompletionProfile.Prefix + "r1-";
        // ReviewBible/docs/mechanics/classes/soldier.md
        public const string Binding = "CAMPFIRE_SENTINEL_V1|feb22a59b24df0fd324c5699c17ccb6515963376e5a091fd038c7235b7b55194"
            + "|commander|forward-screen|ally-threats|controlled-fire|watched-approach";

        public static bool IsSelected(Snapshot s) => CampfireCompletionProfile.IsSelected(s)
            && (s.ContentFingerprint.StartsWith(Prefix, StringComparison.Ordinal) || CampfireShadeProfile.IsSelected(s));
    }
}
