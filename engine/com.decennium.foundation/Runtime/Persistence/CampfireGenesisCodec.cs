using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Decennium.Foundation
{
    internal static class CampfireGenesisCodec
    {
        internal static void Write(BinaryWriter w,Snapshot s)
        {
            var genesis=s.CampfireGenesis;
            w.Write(genesis.Sources.Count);
            foreach(var source in genesis.Sources){Text(w,source.Id);Text(w,source.Revision);Text(w,source.Path);Text(w,source.Sha256);}
            w.Write(genesis.Characters.Count);
            foreach(var build in genesis.Characters) {
                Text(w,build.ActorId);Text(w,build.ProfileId);Text(w,build.AncestryId);Text(w,build.BackgroundId);Text(w,build.SubclassId);
                Text(w,build.Size);w.Write(build.WalkingSpeed);Scores(w,build.StartingAbilities);w.Write(build.Levels.Count);
                foreach(var level in build.Levels) {
                    w.Write(level.Ordinal);Text(w,level.ClassName);w.Write(level.ClassLevel);w.Write(level.BaseHp);
                    Scores(w,level.AbilitiesBefore);Scores(w,level.AbilitiesAfter);Names(w,level.SelectedGrantIds);Names(w,level.AutomaticGrantIds);
                }
                Names(w,build.SourceBindingIds);Names(w,build.TrainingIds);
            }
            CreatureActorCodec.Write(w,genesis.Creatures.ToArray());
            w.Write(genesis.Allocations.Count);
            foreach(var allocation in genesis.Allocations) {
                Text(w,allocation.Id);Text(w,allocation.ActorId);Text(w,allocation.Kind);Text(w,allocation.ProfileId);
                w.Write(allocation.Quantity.Numerator);w.Write(allocation.Quantity.Denominator);Text(w,allocation.Unit);
                Text(w,allocation.SourceBindingId);Text(w,allocation.ParentId);Text(w,allocation.Placement);
            }
            // Creature source origins are immutable and identical to the genesis declaration.
            w.Write(s.ResonancePools.Length);
            foreach(var pool in s.ResonancePools.OrderBy(x=>x.ActorId,System.StringComparer.Ordinal)) {
                Text(w,pool.ActorId);w.Write(pool.Maximum);w.Write(pool.Current);
                var funding=pool.InitialFunding;
                Text(w,funding.Id);Text(w,funding.ActorId);Text(w,funding.PolicyId);w.Write(funding.Amount);w.Write(funding.Revision);
            }
            w.Write(s.CampfireResources.Length);
            foreach(var pool in s.CampfireResources.OrderBy(x=>x.ActorId,System.StringComparer.Ordinal).ThenBy(x=>x.ResourceId,System.StringComparer.Ordinal)) {
                Text(w,pool.ActorId);Text(w,pool.ResourceId);w.Write(pool.Maximum);w.Write(pool.Current);Text(w,pool.FundingId);w.Write(pool.InitialAmount);
            }
        }
        internal static void Read(BinaryReader r,Snapshot s)
        {
            var sources=new CampfireSourceBinding[SnapshotCodec.ReadCount(r,128)];
            for(int i=0;i<sources.Length;i++)sources[i]=new CampfireSourceBinding(Text(r),Text(r),Text(r),Text(r));
            var builds=new CampfireCharacterGenesis[SnapshotCodec.ReadCount(r,4)];
            for(int i=0;i<builds.Length;i++) {
                string actor=Text(r),profile=Text(r),ancestry=Text(r),background=Text(r),subclass=Text(r),size=Text(r);
                int speed=r.ReadInt32();var scores=Scores(r);var levels=new CampfireBuildLevel[SnapshotCodec.ReadCount(r,4)];
                for(int j=0;j<levels.Length;j++)levels[j]=new CampfireBuildLevel(r.ReadInt32(),Text(r),r.ReadInt32(),r.ReadInt32(),
                    Scores(r),Scores(r),Names(r,64),Names(r,64));
                builds[i]=new CampfireCharacterGenesis(actor,profile,ancestry,background,subclass,size,speed,scores,levels,Names(r,64),Names(r,128));
            }
            var creatures=CreatureActorCodec.Read(r);
            var allocations=new CampfireInitialAllocation[SnapshotCodec.ReadCount(r,512)];
            for(int i=0;i<allocations.Length;i++)allocations[i]=new CampfireInitialAllocation(Text(r),Text(r),Text(r),Text(r),
                new RuleQuantity(r.ReadInt64(),r.ReadInt64()),Text(r),Text(r),Text(r),Text(r));
            s.CampfireGenesis=new CampfireGenesisRecord(sources,builds,creatures,allocations);s.Creatures=creatures;
            var pools=new ResonancePoolRecord[SnapshotCodec.ReadCount(r,4)];
            for(int i=0;i<pools.Length;i++) {
                string actor=Text(r);int maximum=r.ReadInt32(),current=r.ReadInt32();
                pools[i]=new ResonancePoolRecord(actor,maximum,current,new ResonanceFundingRecord(Text(r),Text(r),Text(r),r.ReadInt32(),r.ReadInt64()));
            }
            s.ResonancePools=pools;
            s.CampfireResources=new CampfireResourcePoolRecord[SnapshotCodec.ReadCount(r,16)];
            for(int i=0;i<s.CampfireResources.Length;i++)s.CampfireResources[i]=new CampfireResourcePoolRecord(Text(r),Text(r),r.ReadInt32(),r.ReadInt32(),Text(r),r.ReadInt32());
        }
        private static void Text(BinaryWriter w,string value)=>SnapshotCodec.WriteText(w,value);
        private static string Text(BinaryReader r)=>SnapshotCodec.ReadText(r);
        private static void Scores(BinaryWriter w,IReadOnlyList<int> values){foreach(int value in values)w.Write(value);}
        private static int[] Scores(BinaryReader r)=>Enumerable.Range(0,6).Select(_=>r.ReadInt32()).ToArray();
        private static void Names(BinaryWriter w,IReadOnlyList<string> values){w.Write(values.Count);foreach(string value in values)Text(w,value);}
        private static string[] Names(BinaryReader r,int maximum)=>Enumerable.Range(0,SnapshotCodec.ReadCount(r,maximum)).Select(_=>Text(r)).ToArray();
    }
}
