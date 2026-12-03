using System.IO;
using System.Linq;

namespace Decennium.Foundation
{
    /// <summary>The historical Ferry creature record layout, shared without changing its bytes.</summary>
    internal static class CreatureActorCodec
    {
        internal static void Write(BinaryWriter w,CreatureActorRecord[] creatures)
        {
            w.Write(creatures.Length);
            foreach(var c in creatures) {
                Text(w,c.ActorId);Text(w,c.SourceId);Text(w,c.SourceRevision);Text(w,c.SourcePath);Text(w,c.SourceSha256);
                foreach(int score in c.Abilities)w.Write(score);
                w.Write(c.ArmorClass);w.Write(c.MaximumHp);w.Write(c.WalkingSpeed);w.Write(c.ClassificationKnown);
                Names(w,c.Types);w.Write((int)c.LivingRecipient);Names(w,c.DamageResistances);Names(w,c.DamageImmunities);Names(w,c.ConditionImmunities);
            }
        }
        internal static CreatureActorRecord[] Read(BinaryReader r)
        {
            var creatures=new CreatureActorRecord[SnapshotCodec.ReadCount(r,64)];
            for(int i=0;i<creatures.Length;i++) {
                string actor=Text(r),source=Text(r),revision=Text(r),path=Text(r),hash=Text(r);
                var abilities=Enumerable.Range(0,6).Select(_=>r.ReadInt32()).ToArray();
                int ac=r.ReadInt32();long hp=r.ReadInt64();int speed=r.ReadInt32();bool known=Flag(r);
                var types=Names(r);var living=(LivingRecipientQualification)r.ReadInt32();
                creatures[i]=new CreatureActorRecord(actor,source,revision,path,hash,abilities,ac,hp,speed,known,types,living,Names(r),Names(r),Names(r));
            }
            return creatures;
        }
        private static void Text(BinaryWriter w,string text)=>SnapshotCodec.WriteText(w,text);
        private static string Text(BinaryReader r)=>SnapshotCodec.ReadText(r);
        private static void Names(BinaryWriter w,System.Collections.Generic.IReadOnlyList<string> values)
        {w.Write(values.Count);foreach(string value in values)Text(w,value);}
        private static string[] Names(BinaryReader r)=>Enumerable.Range(0,SnapshotCodec.ReadCount(r,32)).Select(_=>Text(r)).ToArray();
        private static bool Flag(BinaryReader r){byte value=r.ReadByte();if(value>1)throw new InvalidDataException("Invalid creature flag.");return value==1;}
    }
}
