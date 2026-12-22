using System.IO;

namespace Decennium.Foundation
{
    internal static class SourceProtectiveCodec
    {
        private static void Offer(BinaryWriter w, SourceInterposeOffer o)
        {
            w.Write(o.Revision); SnapshotCodec.WriteText(w, o.AttackId); SnapshotCodec.WriteText(w, o.AttackerId);
            SnapshotCodec.WriteText(w, o.TargetId); w.Write(o.Damage); w.Write(o.Amount); w.Write(o.Critical); w.Write(o.Opportunity);
        }

        private static SourceInterposeOffer Offer(BinaryReader r) =>
            new SourceInterposeOffer(r.ReadInt64(), SnapshotCodec.ReadText(r), SnapshotCodec.ReadText(r),
                SnapshotCodec.ReadText(r), r.ReadInt64(), r.ReadInt32(), SnapshotCodec.ReadBool(r), SnapshotCodec.ReadBool(r));

        internal static void Write(BinaryWriter w, Snapshot s)
        {
            w.Write(CampfireProtectiveProfile.Marker);
            var use = s.SourceProtective;
            w.Write(use != null);
            if (use == null) return;
            w.Write(use.Revision); w.Write(use.TurnOrdinal); w.Write(use.EndedRevision);
            w.Write(use.Pending != null);
            if (use.Pending != null) Offer(w, use.Pending);
            w.Write(use.Answers.Count);
            foreach (var answer in use.Answers) {
                w.Write(answer.Revision); Offer(w, answer.Offer); w.Write(answer.Accepted);
            }
        }

        internal static void Read(BinaryReader r, Snapshot s)
        {
            if (r.ReadByte() != CampfireProtectiveProfile.Marker) throw new InvalidDataException("Invalid p1 marker.");
            if (!SnapshotCodec.ReadBool(r)) return;
            long revision = r.ReadInt64(); int turn = r.ReadInt32(); long ended = r.ReadInt64();
            var pending = SnapshotCodec.ReadBool(r) ? Offer(r) : null;
            var answers = new SourceInterposeResult[SnapshotCodec.ReadHistoryCount(r, s, CombatHistoryCapacity.For(s).MeleeAttacks, 43)];
            for (int i = 0; i < answers.Length; i++)
                answers[i] = new SourceInterposeResult(r.ReadInt64(), Offer(r), SnapshotCodec.ReadBool(r));
            s.SourceProtective = new SourceProtectiveUse(revision, turn, ended, pending, answers);
        }
    }
}
