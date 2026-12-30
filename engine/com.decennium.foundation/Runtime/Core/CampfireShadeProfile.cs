using System;

namespace Decennium.Foundation
{
    // Tactical guidance only. The native rules and wire shape remain those of r1.
    public static class CampfireShadeProfile
    {
        public const string Prefix = CampfireCompletionProfile.Prefix + "x1-";
        // ReviewBible/docs/mechanics/classes/thief.md
        public const string Binding = "CAMPFIRE_SHADE_V1|92c0053ba917acf741a63d75470f44c6b47636eb863084e3715b0963a53c9f41"
            + "|rake|preserve-opening|visible-flank|poison|withdraw";

        public static bool IsSelected(Snapshot s) => CampfireCompletionProfile.IsSelected(s)
            && (s.ContentFingerprint.StartsWith(Prefix, StringComparison.Ordinal) || CampfireTeamProfile.IsSelected(s));
    }
}
