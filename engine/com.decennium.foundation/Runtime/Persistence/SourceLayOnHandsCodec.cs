using System;
using System.IO;

namespace Decennium.Foundation
{
    internal static class SourceLayOnHandsCodec
    {
        internal static void Write(BinaryWriter w,Snapshot s)
        {
            var record=s.SourceLayOnHands;Text(w,record.OwnerId);Text(w,record.SourceBindingId);Text(w,record.SourceRevision);
            w.Write(record.Uses.Count);
            foreach(var x in record.Uses) {
                Text(w,x.CommandId);w.Write(x.Revision);Text(w,x.ActorId);Text(w,x.SourceBindingId);Text(w,x.SourceRevision);
                Text(w,x.CalendarId);w.Write(x.TurnOrdinal);Time(w,x.At);Text(w,x.TargetId);w.Write((int)x.Mode);w.Write(x.PointsPaid);
                w.Write(x.PoolBefore);w.Write(x.HpBefore);w.Write(x.Potential);w.Write(x.HpAfter);w.Write(x.RandomState);
                Time(w,x.CureAt.Time);w.Write(x.CureAt.Phase);Text(w,x.CureOperationId);
                w.Write(x.EndedApplicationIds.Count);foreach(string id in x.EndedApplicationIds)Text(w,id);
            }
        }
        internal static void Read(BinaryReader r,Snapshot s)
        {
            string owner=Text(r),binding=Text(r),source=Text(r);
            var uses=new SourceLayOnHandsUse[SnapshotCodec.ReadCount(r,CampfireLayOnHandsProfile.MaxUses)];
            for(int i=0;i<uses.Length;i++) {
                string command=Text(r);long revision=r.ReadInt64();string actor=Text(r),useBinding=Text(r),useSource=Text(r),calendar=Text(r);
                int turn=r.ReadInt32();var at=Time(r);string target=Text(r);var choice=new LayOnHandsRequest((LayOnHandsMode)r.ReadInt32(),r.ReadInt32());
                int pool=r.ReadInt32();long before=r.ReadInt64(),potential=r.ReadInt64(),after=r.ReadInt64();uint random=r.ReadUInt32();
                var cureAt=new ConditionStamp(Time(r),r.ReadInt32());string operation=Text(r);var ended=new string[SnapshotCodec.ReadCount(r,ConditionJournal.MaxOperations)];
                for(int j=0;j<ended.Length;j++)ended[j]=Text(r);
                uses[i]=new SourceLayOnHandsUse(command,revision,actor,useBinding,useSource,calendar,turn,at,target,choice,pool,before,potential,after,random,cureAt,operation,ended);
            }
            s.SourceLayOnHands=new SourceLayOnHandsRecord(owner,binding,source,uses);
        }
        private static void Text(BinaryWriter w,string value)=>SnapshotCodec.WriteText(w,value);
        private static string Text(BinaryReader r)=>SnapshotCodec.ReadText(r);
        private static void Time(BinaryWriter w,RuleTime value){w.Write(value.Numerator);w.Write(value.Denominator);}
        private static RuleTime Time(BinaryReader r)=>new RuleTime(r.ReadInt64(),r.ReadInt64());
    }
}
