using System;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Decennium.Foundation
{
    // Latest paid Guard. Historical uses remain in the command journal.
    public sealed class SourceGuardUse
    {
        public long Revision { get; }
        public long TurnOrdinal { get; }
        public long SpentRevision { get; }
        public long CancelledRevision { get; }

        public SourceGuardUse(long revision, long turnOrdinal, long spentRevision = 0, long cancelledRevision = 0)
        {
            if (revision <= 0 || turnOrdinal < 0 || spentRevision != 0 && spentRevision <= revision
                || cancelledRevision != 0 && (cancelledRevision <= revision || cancelledRevision < spentRevision))
                throw new ArgumentException("Invalid Guard interval.");
            Revision = revision;
            TurnOrdinal = turnOrdinal;
            SpentRevision = spentRevision;
            CancelledRevision = cancelledRevision;
        }
    }

    public static class CampfireBulwarkProfile
    {
        public const string Prefix = CampfireCompletionProfile.Prefix + "b1-";
        public const string OwnerId = CampfireProtectiveProfile.OwnerId;
        public const byte Marker = 0xE0;
        // COMBAT_ACTION_PLAYTEST and CONDITIONS_PLAYTEST, ReviewBible.
        public const string Binding = "CAMPFIRE_BULWARK_V1|bd1254122eebf24f9981fc6979901610b34058a2fd8bd4bd13ed20a5b770d61f"
            + "|6f6278430d48d0c74dc8e3b928b01dea3cc97d5e45226b128a405ab37b1e7148"
            + "|guard|paladin|action|first-attack-2|regular-start|staggered|protective-interpose-only";
        private static readonly string ReceiptPrefix = ((int)CommandKind.TakeGuard).ToString(CultureInfo.InvariantCulture) + "|";

        public static bool IsSelected(Snapshot s) => CampfireCompletionProfile.IsSelected(s)
            && (s.ContentFingerprint.StartsWith(Prefix, StringComparison.Ordinal) || CampfireSentinelProfile.IsSelected(s));

        public static bool ValidShape(Command c) => c != null && c.Kind == CommandKind.TakeGuard && c.Actor == OwnerId
            && c.Fingerprint == new Command(c.Id, OwnerId, c.ExpectedRevision, CommandKind.TakeGuard).Fingerprint;

        private static NativeCommandConstraintV1 Denied(string code, [CallerLineNumber] int line = 0)
            => new NativeCommandConstraintV1(code, "engine/com.decennium.foundation/Runtime/Core/CampfireBulwarkProfile.cs", line);

        internal static NativeCommandConstraintV1 Preflight(Snapshot s, Command c, Authority grant)
        {
            if (c.Kind != CommandKind.TakeGuard) return null;
            if (!IsSelected(s)) return Denied("GuardUnavailable");
            if (grant.Principal != "camp.player" || !grant.Controls(OwnerId)) return Denied("NotAuthorized");
            return ValidShape(c) ? null : Denied("InvalidGuardPayload");
        }

        internal static void Validate(Snapshot s, Validation.ReceiptReader reader)
        {
            var guard = s.SourceGuard;
            long latest = 0;
            foreach (var r in s.Receipts) {
                if (!r.Fingerprint.StartsWith(ReceiptPrefix, StringComparison.Ordinal)) continue;
                if (!IsSelected(s) || r.Principal != "camp.player" || !ValidShape(reader.Read(r)))
                    throw new ArgumentException("Unbound Guard receipt.");
                latest = Math.Max(latest, r.Revision);
            }
            if (guard == null && latest == 0) return;
            if (guard == null || latest != guard.Revision || guard.SpentRevision > s.Revision
                || guard.CancelledRevision > s.Revision || guard.SpentRevision != 0
                && !s.MeleeAttacks.Any(a => a.TargetId == OwnerId && a.Revision == guard.SpentRevision))
                throw new ArgumentException("Guard does not match the command or attack history.");
            // The native replay validates actual turn boundaries, cancellation and the first roll.
        }
    }
}
