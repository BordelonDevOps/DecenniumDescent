using System;
using System.IO;
using System.Linq;
using System.Text;

namespace Decennium.Foundation
{
    internal static class FixedEncounterCodec
    {
        private static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
        public static void Write(BinaryWriter w,Snapshot s)
        {
            w.Write(s.Encounter!=null);
            if(s.Encounter!=null)WriteRecord(w,s.Encounter,s.SchemaVersion>=Snapshot.CalendarCombatSchema);
            w.Write(s.EncounterDashes.Length);foreach(var dash in s.EncounterDashes.OrderBy(x=>x.Revision)){w.Write(dash.Revision);w.Write(dash.TurnOrdinal);Text(w,dash.ActorId);}
        }
        public static void Read(BinaryReader r,Snapshot s,CombatHistoryCapacity capacity)
        {
            byte present=r.ReadByte();if(present>1)throw new InvalidDataException("Invalid encounter presence.");
            if(present==1)s.Encounter=ReadRecord(r,s.SchemaVersion>=Snapshot.CalendarCombatSchema,capacity);
            s.EncounterDashes=new EncounterDashRecord[SnapshotCodec.ReadHistoryCount(r,s,capacity.Turns,16)];for(int i=0;i<s.EncounterDashes.Length;i++)s.EncounterDashes[i]=new EncounterDashRecord(r.ReadInt64(),r.ReadInt32(),Text(r));
        }
        internal static void WriteRecord(BinaryWriter w,FixedEncounterRecord e,bool calendar=false)
        {
            Text(w,e.Id);w.Write(e.Origin.Numerator);w.Write(e.Origin.Denominator);
            w.Write(e.InitialOrder.Count);foreach(string id in e.InitialOrder)Text(w,id);
            w.Write(e.StartRevisions.Count);foreach(long revision in e.StartRevisions)w.Write(revision);
            if(calendar)foreach(int ordinal in e.ObservedOrdinals)w.Write(ordinal);
        }
        internal static FixedEncounterRecord ReadRecord(BinaryReader r,bool calendar=false,CombatHistoryCapacity capacity=default)
        {
            string id=Text(r);var origin=new RuleTime(r.ReadInt64(),r.ReadInt64());var order=new string[Count(r,64)];for(int i=0;i<order.Length;i++)order[i]=Text(r);
            // Active and closed encounters share this reader. Each start needs a
            // revision plus the matching ordinal when the calendar is present.
            int count=Count(r,capacity.Turns);
            if(capacity.Turns==int.MaxValue&&count>(r.BaseStream.Length-r.BaseStream.Position)/(calendar?12:8))
                throw new InvalidDataException("Truncated encounter history.");
            var starts=new long[count];for(int i=0;i<starts.Length;i++)starts[i]=r.ReadInt64();
            if(!calendar)return new FixedEncounterRecord(id,origin,order,starts);
            var ordinals=new int[starts.Length];for(int i=0;i<ordinals.Length;i++)ordinals[i]=r.ReadInt32();return new FixedEncounterRecord(id,origin,order,starts,ordinals,null,null,capacity);
        }
        private static int Count(BinaryReader r,int max){int n=r.ReadInt32();if(n<0||n>max)throw new InvalidDataException("Invalid encounter count.");return n;}
        private static void Text(BinaryWriter w,string t){byte[] b=Utf8.GetBytes(t);w.Write(b.Length);w.Write(b);}
        private static string Text(BinaryReader r){int n=Count(r,96);byte[] b=r.ReadBytes(n);if(b.Length!=n)throw new EndOfStreamException();return Utf8.GetString(b);}
    }
}
