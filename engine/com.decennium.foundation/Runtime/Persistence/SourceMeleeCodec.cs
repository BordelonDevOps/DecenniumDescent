using System;
using System.IO;
using System.Linq;

namespace Decennium.Foundation
{
    internal static class SourceMeleeCodec
    {
        internal static void WriteProvenance(BinaryWriter w,MeleeDamageProvenance p)
        {
            if(p==null)throw new InvalidDataException("Source melee provenance is required.");
            var s=p.Source;Text(w,s.PhysicalWeaponId);Text(w,s.WeaponProfileId);Text(w,s.FeatureId);Text(w,s.SourceBindingId);
            w.Write(s.AttackAbility.HasValue);if(s.AttackAbility.HasValue)w.Write((int)s.AttackAbility.Value);
            w.Write(s.BaseAttackModifier);w.Write(s.ProficiencyModifier);w.Write(s.OtherAttackModifier);
            w.Write(s.BaseDamageModifier);w.Write(s.OtherDamageModifier);Text(w,s.DamageType);w.Write(s.ReachFeet);w.Write(s.GripHands);
            w.Write(p.Groups.Count);
            foreach(var g in p.Groups){Text(w,g.SourceId);w.Write(g.DieSides);w.Write(g.BaseDiceCount);w.Write(g.CriticalEligible);w.Write(g.RolledDice.Count);foreach(int die in g.RolledDice)w.Write(die);}
            w.Write(p.RawDamage);w.Write(p.IgnoredFlatReduction);w.Write(p.AppliedFeatureIds.Count);foreach(string id in p.AppliedFeatureIds)Text(w,id);
        }
        internal static MeleeDamageProvenance ReadProvenance(BinaryReader r)
        {
            string item=Text(r),profile=Text(r),feature=Text(r),binding=Text(r);
            CharacterAbility? ability=Bool(r)?(CharacterAbility?)r.ReadInt32():null;
            var source=new MeleeSourceRecord(item,profile,feature,binding,ability,r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),Text(r),r.ReadInt32(),r.ReadInt32());
            var groups=new MeleeDamageDiceGroup[Count(r,8)];
            for(int i=0;i<groups.Length;i++) {
                string id=Text(r);int sides=r.ReadInt32(),basis=r.ReadInt32();bool critical=Bool(r);var dice=new int[Count(r,32)];
                for(int j=0;j<dice.Length;j++)dice[j]=r.ReadInt32();groups[i]=new MeleeDamageDiceGroup(id,sides,basis,dice,critical);
            }
            long raw=r.ReadInt64();int ignored=r.ReadInt32();var features=new string[Count(r,16)];for(int i=0;i<features.Length;i++)features[i]=Text(r);
            return new MeleeDamageProvenance(source,groups,raw,ignored,features);
        }
        internal static void Write(BinaryWriter w,Snapshot s)
        {
            w.Write(s.MeleeWeaponReadiness.Length);
            foreach(var item in s.MeleeWeaponReadiness.OrderBy(x=>x.ItemId,StringComparer.Ordinal)){Text(w,item.ItemId);w.Write((int)item.Kind);w.Write(item.GripHands);}
            w.Write(s.SourceAuraSaves.Length);
            foreach(var save in s.SourceAuraSaves.OrderBy(x=>x.Revision).ThenBy(x=>x.Id,StringComparer.Ordinal)) {
                Text(w,save.Id);Text(w,save.CauseId);w.Write(save.Revision);Time(w,save.At);w.Write((int)save.Consumer);
                var q=save.Qualification;Text(w,q.OwnerId);Text(w,q.TargetId);Text(w,q.SourceBindingId);w.Write(q.AcquiredRevision);
                w.Write(q.OwnerConscious);w.Write(q.Allied);w.Write(q.RecipientConscious);w.Write(q.Perceived);
                Quantity(w,q.OwnerX);Quantity(w,q.OwnerY);Quantity(w,q.TargetX);Quantity(w,q.TargetY);
                w.Write(save.BaseModifier);w.Write(save.OtherTemporaryBonus);w.Write(save.Dc);w.Write(save.Natural);w.Write(save.AutomaticFailure);w.Write(save.Success);
                w.Write(save.RandomBefore);w.Write(save.RandomAfter);w.Write(save.WordsConsumed);
            }
        }
        internal static void Read(BinaryReader r,Snapshot s)
        {
            s.MeleeWeaponReadiness=new SourceWeaponReadinessRecord[Count(r,128)];
            for(int i=0;i<s.MeleeWeaponReadiness.Length;i++)s.MeleeWeaponReadiness[i]=new SourceWeaponReadinessRecord(Text(r),(WeaponReadinessKind)r.ReadInt32(),r.ReadInt32());
            s.SourceAuraSaves=new SourceAuraOfFaithSaveRecord[SnapshotCodec.ReadHistoryCount(r,s,CampfireMeleeProfile.MaxAuraSaves,48)];
            for(int i=0;i<s.SourceAuraSaves.Length;i++) {
                string id=Text(r),cause=Text(r);long revision=r.ReadInt64();var at=Time(r);var consumer=(AuraSaveConsumer)r.ReadInt32();
                var q=new SourceAuraOfFaithQualification(Text(r),Text(r),Text(r),r.ReadInt64(),Bool(r),Bool(r),Bool(r),Bool(r),Quantity(r),Quantity(r),Quantity(r),Quantity(r));
                s.SourceAuraSaves[i]=new SourceAuraOfFaithSaveRecord(id,cause,revision,at,consumer,q,r.ReadInt32(),r.ReadInt32(),r.ReadInt64(),r.ReadInt32(),Bool(r),Bool(r),r.ReadUInt32(),r.ReadUInt32(),r.ReadInt64());
            }
        }
        private static void Text(BinaryWriter w,string value)=>SnapshotCodec.WriteText(w,value);
        private static string Text(BinaryReader r)=>SnapshotCodec.ReadText(r);
        private static int Count(BinaryReader r,int max)=>SnapshotCodec.ReadCount(r,max);
        private static bool Bool(BinaryReader r){byte b=r.ReadByte();if(b>1)throw new InvalidDataException("Invalid source melee flag.");return b==1;}
        private static void Time(BinaryWriter w,RuleTime value){w.Write(value.Numerator);w.Write(value.Denominator);}
        private static RuleTime Time(BinaryReader r)=>new RuleTime(r.ReadInt64(),r.ReadInt64());
        private static void Quantity(BinaryWriter w,RuleQuantity value){w.Write(value.Numerator);w.Write(value.Denominator);}
        private static RuleQuantity Quantity(BinaryReader r)=>new RuleQuantity(r.ReadInt64(),r.ReadInt64());
    }
}
