using System;
using System.IO;

namespace Decennium.Foundation
{
    internal static class SourceCampfireHazardCodec
    {
        internal static void Write(BinaryWriter w,Snapshot s)
        {
            w.Write(s.SourceHazard.Occurrences.Count);
            foreach(var x in s.SourceHazard.Occurrences) {
                SnapshotCodec.WriteText(w,x.Id);w.Write(x.Revision);w.Write(x.At.Numerator);w.Write(x.At.Denominator);
                SnapshotCodec.WriteText(w,x.ActorId);SnapshotCodec.WriteText(w,x.CalendarId);w.Write(x.TurnOrdinal);w.Write((int)x.Trigger);
                SnapshotCodec.WriteText(w,x.CauseId);w.Write(x.RandomBefore);SourceSmiteCodec.Typed(w,x.Defense);
                var d=x.Damage;w.Write(d.Dice[0]);w.Write(d.Total);w.Write(d.DiceWords);w.Write(d.EffectsSeed);w.Write(d.FinalRandom);
                w.Write(d.EffectsWords);w.Write(d.WoundNatural);w.Write(d.InjuryD6);w.Write(d.StableD4);
                ActorLifeCodec.WriteLife(w,x.Before);ActorLifeCodec.WriteLife(w,x.After);
            }
        }
        internal static void Read(BinaryReader r,Snapshot s)
        {
            var a=new SourceCampfireHazardOccurrence[SnapshotCodec.ReadHistoryCount(r,s,CampfireHazardProfile.MaxOccurrences,64)];
            for(int i=0;i<a.Length;i++) {
                string id=SnapshotCodec.ReadText(r);long revision=r.ReadInt64();var at=new RuleTime(r.ReadInt64(),r.ReadInt64());
                string actor=SnapshotCodec.ReadText(r),calendar=SnapshotCodec.ReadText(r);int turn=r.ReadInt32();var trigger=(SourceCampfireHazardTrigger)r.ReadInt32();
                string cause=SnapshotCodec.ReadText(r);uint before=r.ReadUInt32();var defense=SourceSmiteCodec.Typed(r,s);
                var damage=new CombatDamageRoll(new[]{r.ReadInt32()},r.ReadInt64(),r.ReadInt64(),r.ReadUInt32(),r.ReadUInt32(),r.ReadInt64(),r.ReadInt32(),r.ReadInt32(),r.ReadInt32());
                a[i]=new SourceCampfireHazardOccurrence(id,revision,at,actor,calendar,turn,trigger,cause,before,defense,damage,ActorLifeCodec.ReadLife(r),ActorLifeCodec.ReadLife(r));
            }
            s.SourceHazard=new SourceCampfireHazardRecord(s,a);
        }
    }
}
