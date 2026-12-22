using System.IO;

namespace Decennium.Foundation
{
    internal static class SourceFeintCodec
    {
        internal static void Write(BinaryWriter writer, Snapshot s)
        {
            writer.Write(CampfireFeintProfile.Marker);
            writer.Write(s.SourceFeints.Length);
            foreach (var use in s.SourceFeints) {
                writer.Write(use.Revision);
                writer.Write(use.TurnOrdinal);
                SnapshotCodec.WriteText(writer, use.TargetId);
                writer.Write((int)use.Ability);
                writer.Write(use.Modifier);
                writer.Write(use.Dc);
                writer.Write(use.First);
                writer.Write(use.Second);
                writer.Write(use.Natural);
                writer.Write(use.RandomBefore);
                writer.Write(use.RandomAfter);
                writer.Write(use.Success);
            }
        }

        internal static void Read(BinaryReader reader, Snapshot s)
        {
            if (reader.ReadByte() != CampfireFeintProfile.Marker) throw new InvalidDataException("Invalid Campfire Feint marker.");
            var uses = new SourceFeintUse[SnapshotCodec.ReadHistoryCount(reader, s, CombatHistoryCapacity.For(s).Turns, 53)];
            for (int i = 0; i < uses.Length; i++)
                uses[i] = new SourceFeintUse(reader.ReadInt64(), reader.ReadInt64(), SnapshotCodec.ReadText(reader),
                    (CharacterAbility)reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(),
                    reader.ReadInt32(), reader.ReadInt32(), reader.ReadUInt32(), reader.ReadUInt32(), SnapshotCodec.ReadBool(reader));
            s.SourceFeints = uses;
        }
    }
}
