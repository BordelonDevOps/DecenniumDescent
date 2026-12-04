using System;
using System.IO;

namespace Decennium.Foundation
{
    internal static class SourceInvocationCodec
    {
        internal static void Write(BinaryWriter w,Snapshot s)
        {
            var record=s.SourceInvocation;
            Text(w,record.OwnerId);Text(w,record.SourceBindingId);Text(w,record.SourceRevision);w.Write(record.InitialDissonance);
            w.Write(record.Uses.Count);
            foreach(var x in record.Uses) {
                Text(w,x.CommandId);w.Write(x.Revision);Text(w,x.ActorId);Text(w,x.SourceBindingId);Text(w,x.SourceRevision);
                Text(w,x.CalendarId);w.Write(x.TurnOrdinal);Time(w,x.At);
                w.Write(x.Choice.TargetIds.Count);foreach(string id in x.Choice.TargetIds)Text(w,id);
                Text(w,x.Choice.CureTargetId);w.Write((int)x.Choice.CurePreference);
                w.Write(x.RpBefore);w.Write(x.ConvictionBefore);w.Write(x.DissonanceBefore);w.Write(x.Die);w.Write(x.Modifier);
                w.Write(x.RandomBefore);w.Write(x.RandomAfter);w.Write(x.WordsConsumed);
                w.Write(x.Recipients.Count);foreach(var r in x.Recipients) {Text(w,r.TargetId);w.Write(r.HpBefore);w.Write(r.Potential);w.Write(r.HpAfter);}
                Time(w,x.CureAt.Time);w.Write(x.CureAt.Phase);Text(w,x.CureOperationId);
                w.Write(x.EndedApplicationIds.Count);foreach(string id in x.EndedApplicationIds)Text(w,id);
            }
        }
        internal static void Read(BinaryReader r,Snapshot s)
        {
            string owner=Text(r),binding=Text(r),source=Text(r);
            if(r.ReadInt32()!=0)throw new InvalidDataException("Source Invocation requires explicit zero-strain genesis.");
            var uses=new SourceDivineInvocationUse[SnapshotCodec.ReadCount(r,CampfireInvocationProfile.MaxUses)];
            for(int i=0;i<uses.Length;i++) {
                string command=Text(r);long revision=r.ReadInt64();string actor=Text(r),useBinding=Text(r),useSource=Text(r),calendar=Text(r);
                int turn=r.ReadInt32();var at=Time(r);var targets=new string[SnapshotCodec.ReadCount(r,3)];
                for(int j=0;j<targets.Length;j++)targets[j]=Text(r);
                var choice=new DivineInvocationRequest(targets,Text(r),(RadianceCurePreference)r.ReadInt32());
                int rp=r.ReadInt32(),conviction=r.ReadInt32(),dissonance=r.ReadInt32(),die=r.ReadInt32(),modifier=r.ReadInt32();
                uint before=r.ReadUInt32(),after=r.ReadUInt32();long words=r.ReadInt64();
                var recipients=new InvocationHealingRecord[SnapshotCodec.ReadCount(r,3)];
                for(int j=0;j<recipients.Length;j++)recipients[j]=new InvocationHealingRecord(Text(r),r.ReadInt64(),r.ReadInt64(),r.ReadInt64());
                var cureAt=new ConditionStamp(Time(r),r.ReadInt32());string operation=Text(r);var ended=new string[SnapshotCodec.ReadCount(r,ConditionJournal.MaxOperations)];
                for(int j=0;j<ended.Length;j++)ended[j]=Text(r);
                uses[i]=new SourceDivineInvocationUse(command,revision,actor,useBinding,useSource,calendar,turn,at,choice,rp,conviction,dissonance,
                    die,modifier,before,after,words,recipients,cureAt,operation,ended);
            }
            s.SourceInvocation=new SourceInvocationRecord(owner,binding,source,uses);
        }
        private static void Text(BinaryWriter w,string value)=>SnapshotCodec.WriteText(w,value);
        private static string Text(BinaryReader r)=>SnapshotCodec.ReadText(r);
        private static void Time(BinaryWriter w,RuleTime value){w.Write(value.Numerator);w.Write(value.Denominator);}
        private static RuleTime Time(BinaryReader r)=>new RuleTime(r.ReadInt64(),r.ReadInt64());
    }
}
