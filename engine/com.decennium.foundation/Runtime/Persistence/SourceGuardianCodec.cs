using System.IO;

namespace Decennium.Foundation
{
    internal static class SourceGuardianCodec
    {
        internal static void Write(BinaryWriter w, Snapshot s)
        {
            w.Write(CampfireGuardianProfile.Marker);
            var c = s.SourceChallenge;
            w.Write(c != null);
            if (c != null) {
                w.Write(c.Revision); w.Write(c.TurnOrdinal); SnapshotCodec.WriteText(w, c.TargetId);
                w.Write(c.Natural); w.Write(c.Modifier); w.Write(c.Dc); w.Write(c.RandomBefore); w.Write(c.RandomAfter);
            }
            var b = s.SourceBolstering;
            w.Write(b != null);
            if (b != null) {
                w.Write(b.Revision); w.Write(b.TurnOrdinal); w.Write(b.Amount); w.Write(b.Mask);
                w.Write(b.OwnedMask); w.Write(b.SaveMask);
            }
        }

        internal static void Read(BinaryReader r, Snapshot s)
        {
            if (r.ReadByte() != CampfireGuardianProfile.Marker) throw new InvalidDataException("Invalid Guardian marker.");
            if (SnapshotCodec.ReadBool(r))
                s.SourceChallenge = new SourceChallengeUse(r.ReadInt64(), r.ReadInt32(), SnapshotCodec.ReadText(r),
                    r.ReadInt32(), r.ReadInt32(), r.ReadInt32(), r.ReadUInt32(), r.ReadUInt32());
            if (SnapshotCodec.ReadBool(r))
                s.SourceBolstering = new SourceBolsteringUse(r.ReadInt64(), r.ReadInt32(), r.ReadInt32(),
                    r.ReadInt32(), r.ReadInt32(), r.ReadInt32());
        }
    }
}
