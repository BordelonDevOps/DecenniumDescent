using System;
using System.IO;
using System.Linq;

namespace Decennium.Foundation
{
    internal static class SourceConsecrationCodec
    {
        internal static void Write(BinaryWriter w,Snapshot s)
        {
            w.Write(s.SourceConsecration.Zones.Count);
            foreach(var x in s.SourceConsecration.Zones) {
                Text(w,x.CommandId);w.Write(x.Revision);Text(w,x.OwnerId);Text(w,x.SourceBindingId);Text(w,x.SourceRevision);
                w.Write(x.X);w.Write(x.Y);Time(w,x.At);Text(w,x.CalendarId);w.Write(x.TurnOrdinal);Time(w,x.ExpiresAt);
                w.Write(x.RpBefore);w.Write((int)x.End);w.Write(x.EndRevision);Time(w,x.EndAt);
            }
            w.Write(s.SourceConsecration.Healing.Count);
            foreach(var x in s.SourceConsecration.Healing) {
                Text(w,x.RiteCommandId);Text(w,x.ZoneCommandId);w.Write(x.Revision);Time(w,x.At);Text(w,x.OwnerId);Text(w,x.TargetId);
                Quantity(w,x.TargetX);Quantity(w,x.TargetY);w.Write(x.HpBefore);w.Write(x.Potential);w.Write(x.HpAfter);
            }
            // Same shared named-recharge record, independently selected from legacy Frightened state.
            w.Write(s.AbilityRecharges.Length);
            foreach(var x in s.AbilityRecharges.OrderBy(x=>x.ActorId,StringComparer.Ordinal).ThenBy(x=>x.AbilityId,StringComparer.Ordinal)) {
                Text(w,x.ActorId);Text(w,x.AbilityId);Text(w,x.EpochId);w.Write(x.LastLocalStart);Time(w,x.LastStartAt);w.Write(x.Remaining);
            }
        }
        internal static void Read(BinaryReader r,Snapshot s)
        {
            var zones=new SourceConsecrationZone[SnapshotCodec.ReadCount(r,CampfireConsecrationProfile.MaxZones)];
            for(int i=0;i<zones.Length;i++)zones[i]=new SourceConsecrationZone(Text(r),r.ReadInt64(),Text(r),Text(r),Text(r),
                r.ReadInt32(),r.ReadInt32(),Time(r),Text(r),r.ReadInt32(),Time(r),r.ReadInt32(),(ConsecrationEnd)r.ReadInt32(),r.ReadInt64(),Time(r));
            var healing=new SourceConsecratedGroundHealing[SnapshotCodec.ReadCount(r,CampfireConsecrationProfile.MaxHealing)];
            for(int i=0;i<healing.Length;i++)healing[i]=new SourceConsecratedGroundHealing(Text(r),Text(r),r.ReadInt64(),Time(r),Text(r),Text(r),
                Quantity(r),Quantity(r),r.ReadInt64(),r.ReadInt64(),r.ReadInt64());
            s.SourceConsecration=new SourceConsecrationRecord(zones,healing);
            s.AbilityRecharges=new CharacterAbilityRechargeRecord[SnapshotCodec.ReadCount(r,CampfireInvocationProfile.IsSelected(s)?2:1)];
            for(int i=0;i<s.AbilityRecharges.Length;i++)s.AbilityRecharges[i]=new CharacterAbilityRechargeRecord(Text(r),Text(r),Text(r),r.ReadInt64(),Time(r),r.ReadInt32());
        }
        private static void Text(BinaryWriter w,string value)=>SnapshotCodec.WriteText(w,value);
        private static string Text(BinaryReader r)=>SnapshotCodec.ReadText(r);
        private static void Time(BinaryWriter w,RuleTime value){w.Write(value.Numerator);w.Write(value.Denominator);}
        private static RuleTime Time(BinaryReader r)=>new RuleTime(r.ReadInt64(),r.ReadInt64());
        private static void Quantity(BinaryWriter w,RuleQuantity value){w.Write(value.Numerator);w.Write(value.Denominator);}
        private static RuleQuantity Quantity(BinaryReader r)=>new RuleQuantity(r.ReadInt64(),r.ReadInt64());
    }
}
