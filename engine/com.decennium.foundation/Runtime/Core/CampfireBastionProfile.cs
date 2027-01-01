using System;

namespace Decennium.Foundation
{
    // Party decisions only. Existing profiles keep their original guide.
    public static class CampfireBastionProfile
    {
        public const string Prefix = CampfireCompletionProfile.Prefix + "c2-";
        public const string Binding = "CAMPFIRE_BASTION_V1|mercy-triage|hold-approach|support-step";

        public static bool IsSelected(Snapshot s) => CampfireCompletionProfile.IsSelected(s)
            && (s.ContentFingerprint.StartsWith(Prefix, StringComparison.Ordinal) || CampfireInfiltrationProfile.IsSelected(s));
    }
}
