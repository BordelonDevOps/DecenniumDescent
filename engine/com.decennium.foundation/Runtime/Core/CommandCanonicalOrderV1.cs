using System;
namespace Decennium.Foundation
{
    /// <summary>Compares existing canonical payloads without exposing their text or
    /// consulting simulation state. IDs are excluded by the native fingerprint.</summary>
    public static class CommandCanonicalOrderV1
    {
        public static int Compare(Command left, Command right)
        {
            if(left==null)throw new ArgumentNullException(nameof(left));
            if(right==null)throw new ArgumentNullException(nameof(right));
            return StringComparer.Ordinal.Compare(left.Fingerprint,right.Fingerprint);
        }
    }
}
