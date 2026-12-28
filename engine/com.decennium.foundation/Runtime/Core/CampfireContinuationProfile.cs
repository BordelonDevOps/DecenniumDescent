using System;

namespace Decennium.Foundation
{
    /// <summary>The continuation is a new TEST_ONLY descendant of coordinated Campfire.
    /// The original wire 134 profiles and their capacities remain immutable.</summary>
    public static class CampfireContinuationProfile
    {
        public const string Prefix=CampfireCompletionProfile.Prefix+"j1-";
        public const string Binding="DDJ1|coordinated-history|65536-byte-segments|full-replay-v1";

        internal static bool SelectedFingerprint(string value)=>value!=null
            &&(value.StartsWith(Prefix,StringComparison.Ordinal)||CampfireChantProfile.SelectedFingerprint(value));

        // During decoding CampfireGenesis follows the shared ledgers. The
        // transport and header are checked before reading any variable counts.
        public static bool IsHeader(Snapshot s)=>s!=null&&s.TestOnly
            &&s.SchemaVersion==Snapshot.SharedCharacterAdvancementSchema
            &&SelectedFingerprint(s.ContentFingerprint);
        public static bool IsSelected(Snapshot s)=>IsHeader(s)&&CampfireCompletionProfile.IsSelected(s);

        // This is the representation limit of an existing CLR array. No
        // caller may allocate using it as a declared or trusted input length.
        public static int Limit(Snapshot s,int legacy)=>IsSelected(s)?int.MaxValue:legacy;
    }
}
