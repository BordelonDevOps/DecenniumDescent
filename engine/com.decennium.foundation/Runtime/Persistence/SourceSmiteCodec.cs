using System;
using System.IO;

namespace Decennium.Foundation
{
    internal static class SourceSmiteCodec
    {
        internal static void Write(BinaryWriter w,Snapshot s)
        {
            var record=s.SourceSmite;Text(w,record.OwnerId);Text(w,record.SourceBindingId);Text(w,record.SourceRevision);
            w.Write(record.Offers.Count);
            foreach(var x in record.Offers) {
                Text(w,x.AttackId);Text(w,x.CommandId);w.Write(x.Revision);Text(w,x.ActorId);Text(w,x.TargetId);Text(w,x.CalendarId);
                w.Write(x.TurnOrdinal);w.Write(x.Round);Time(w,x.At);Request(w,x.Request);Attack(w,x.Attack);Source(w,x.WeaponSource);
                w.Write(x.WeaponDieSides);Text(w,x.WeaponOwnerId);Text(w,x.WeaponCustodianId);ActorLifeCodec.WriteLife(w,x.TargetBefore);
            }
            w.Write(record.Elections.Count);
            foreach(var x in record.Elections){Text(w,x.CommandId);w.Write(x.Revision);Text(w,x.AttackId);w.Write(x.RpBefore);w.Write(x.RpPaid);}
            w.Write(record.Healing.Count);
            foreach(var x in record.Healing) {
                Text(w,x.CommandId);w.Write(x.Revision);Text(w,x.AttackId);Time(w,x.At);w.Write(x.NoLegalRecipients);
                w.Write(x.Choice.Allocations.Count);foreach(var a in x.Choice.Allocations){Text(w,a.TargetId);w.Write(a.Points);}
                w.Write(x.Recipients.Count);foreach(var r in x.Recipients){Text(w,r.TargetId);w.Write(r.HpBefore);w.Write(r.Potential);w.Write(r.HpAfter);}
            }
        }
        internal static void Read(BinaryReader r,Snapshot s)
        {
            string owner=Text(r),binding=Text(r),revision=Text(r);
            var offers=new SourceSmiteOfferRecord[SnapshotCodec.ReadHistoryCount(r,s,CampfireSmiteProfile.MaxOffers,24)];
            for(int i=0;i<offers.Length;i++) {
                string id=Text(r),command=Text(r);long rev=r.ReadInt64();string actor=Text(r),target=Text(r),calendar=Text(r);
                int turn=r.ReadInt32();long round=r.ReadInt64();var at=Time(r);var request=Request(r);var attack=Attack(r);var source=Source(r);
                int sides=r.ReadInt32();string itemOwner=Text(r),custodian=Text(r);var before=ActorLifeCodec.ReadLife(r);
                offers[i]=new SourceSmiteOfferRecord(id,command,rev,actor,target,calendar,turn,round,at,request,attack,source,sides,itemOwner,custodian,before);
            }
            var elections=new SourceSmiteElectionRecord[SnapshotCodec.ReadHistoryCount(r,s,CampfireSmiteProfile.MaxOffers,24)];
            for(int i=0;i<elections.Length;i++)elections[i]=new SourceSmiteElectionRecord(Text(r),r.ReadInt64(),Text(r),r.ReadInt32(),r.ReadInt32());
            var healing=new SourceSmiteHealingRecord[SnapshotCodec.ReadHistoryCount(r,s,CampfireSmiteProfile.MaxOffers,24)];
            for(int i=0;i<healing.Length;i++) {
                string command=Text(r);long rev=r.ReadInt64();string attack=Text(r);var at=Time(r);bool none=Bool(r);
                var allocations=new SmiteHealingAllocation[Count(r,3)];for(int j=0;j<allocations.Length;j++)allocations[j]=new SmiteHealingAllocation(Text(r),r.ReadInt32());
                var recipients=new InvocationHealingRecord[Count(r,3)];for(int j=0;j<recipients.Length;j++)recipients[j]=new InvocationHealingRecord(Text(r),r.ReadInt64(),r.ReadInt64(),r.ReadInt64());
                healing[i]=new SourceSmiteHealingRecord(command,rev,attack,at,new SmiteHealingRequest(allocations),recipients,none);
            }
            s.SourceSmite=new SourceSmiteRecord(s,owner,binding,revision,offers,elections,healing);
        }
        internal static void WriteDamage(BinaryWriter w,SourceSmiteDamageRecord x)
        {
            w.Write(x!=null);if(x==null)return;
            w.Write(x.RpPaid);w.Write(x.Critical);w.Write(x.Dice.Count);foreach(int die in x.Dice)w.Write(die);
            w.Write(x.RandomBefore);w.Write(x.RandomAfter);w.Write(x.WordsConsumed);Typed(w,x.WeaponDefense);Typed(w,x.RadiantDefense);
            w.Write(x.GenericFlatReduction);w.Write(x.WeaponTypeFlatReduction);w.Write(x.RadiantTypeFlatReduction);
            w.Write(x.HpBefore);w.Write(x.TemporaryHpBefore);w.Write(x.TemporaryAbsorbed);w.Write(x.NormalHpLost);
        }
        internal static SourceSmiteDamageRecord ReadDamage(BinaryReader r,Snapshot s)
        {
            if(!Bool(r))return null;
            int paid=r.ReadInt32();bool critical=Bool(r);var dice=new int[Count(r,4)];for(int i=0;i<dice.Length;i++)dice[i]=r.ReadInt32();
            uint before=r.ReadUInt32(),after=r.ReadUInt32();long words=r.ReadInt64();var weapon=Typed(r,s);var radiant=Typed(r,s);
            return new SourceSmiteDamageRecord(paid,critical,dice,before,after,words,weapon,radiant,
                r.ReadInt64(),r.ReadInt64(),r.ReadInt64(),r.ReadInt64(),r.ReadInt64(),r.ReadInt64(),r.ReadInt64());
        }
        internal static void Typed(BinaryWriter w,TypedDamageRecord x)
        {
            Text(w,x.EventId);w.Write(x.Revision);Time(w,x.At);Text(w,x.TargetId);Text(w,x.DamageType);w.Write(x.Raw);w.Write(x.AfterFlatReduction);
            w.Write(x.SuccessfulSaveHalf);Text(w,x.InnateResistanceSource);Text(w,x.ImmunitySource);w.Write(x.Petrified);w.Write(x.ConditionOperationCount);
            w.Write(x.PetrifiedApplicationIds.Count);foreach(string id in x.PetrifiedApplicationIds)Text(w,id);
            Text(w,x.ConditionPolicyId);Stamp(w,x.ConditionOrigin);Stamp(w,x.ConditionEvaluation);
        }
        internal static TypedDamageRecord Typed(BinaryReader r,Snapshot s)
        {
            string id=Text(r);long revision=r.ReadInt64();var at=Time(r);string target=Text(r),type=Text(r);
            long raw=r.ReadInt64(),flat=r.ReadInt64();bool half=Bool(r);string resistance=Text(r),immunity=Text(r);bool petrified=Bool(r);int count=r.ReadInt32();
            var apps=new string[Count(r,ConditionJournal.MaxOperations)];for(int i=0;i<apps.Length;i++)apps[i]=Text(r);
            string policy=Text(r);var origin=Stamp(r);var evaluation=Stamp(r);
            return new TypedDamageRecord(s,id,revision,at,target,type,raw,flat,half,resistance,immunity,petrified,count,apps,policy,origin,evaluation);
        }
        private static void Request(BinaryWriter w,CombatRequest x)
        {
            Text(w,x.TurnId);Text(w,x.WeaponId);w.Write(x.Stance);w.Write((int)x.Knockout);w.Write(x.Choice);w.Write((int)x.PressInstruction);
            Text(w,x.FeatureId);w.Write(x.WeaponAbility.HasValue);if(x.WeaponAbility.HasValue)w.Write((int)x.WeaponAbility.Value);w.Write(x.WeaponGripHands);
        }
        private static CombatRequest Request(BinaryReader r)
        {
            string turn=Text(r),weapon=Text(r);int stance=r.ReadInt32();var knockout=(AttackKnockoutMode)r.ReadInt32();bool choice=Bool(r);
            var press=(PressHitInstruction)r.ReadInt32();string feature=Text(r);CharacterAbility? ability=Bool(r)?(CharacterAbility?)r.ReadInt32():null;
            return new CombatRequest(turn,weapon,stance,knockout,choice,press,feature,ability,r.ReadInt32());
        }
        private static void Attack(BinaryWriter w,CombatAttackRoll x)
        {w.Write(x.First);w.Write(x.Second);w.Write(x.Selected);w.Write(x.Modifier);w.Write(x.ArmorClass);w.Write(x.Hit);w.Write(x.Critical);w.Write(x.RandomBefore);w.Write(x.RandomAfter);w.Write(x.Words);}
        private static CombatAttackRoll Attack(BinaryReader r)=>new CombatAttackRoll(r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),Bool(r),Bool(r),r.ReadUInt32(),r.ReadUInt32(),r.ReadInt64());
        private static void Source(BinaryWriter w,MeleeSourceRecord x)
        {
            Text(w,x.PhysicalWeaponId);Text(w,x.WeaponProfileId);Text(w,x.FeatureId);Text(w,x.SourceBindingId);
            w.Write(x.AttackAbility.HasValue);if(x.AttackAbility.HasValue)w.Write((int)x.AttackAbility.Value);
            w.Write(x.BaseAttackModifier);w.Write(x.ProficiencyModifier);w.Write(x.OtherAttackModifier);w.Write(x.BaseDamageModifier);w.Write(x.OtherDamageModifier);
            Text(w,x.DamageType);w.Write(x.ReachFeet);w.Write(x.GripHands);
        }
        private static MeleeSourceRecord Source(BinaryReader r)
        {
            string item=Text(r),profile=Text(r),feature=Text(r),binding=Text(r);CharacterAbility? ability=Bool(r)?(CharacterAbility?)r.ReadInt32():null;
            return new MeleeSourceRecord(item,profile,feature,binding,ability,r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),Text(r),r.ReadInt32(),r.ReadInt32());
        }
        private static void Stamp(BinaryWriter w,ConditionStamp value){Time(w,value.Time);w.Write(value.Phase);}
        private static ConditionStamp Stamp(BinaryReader r)=>new ConditionStamp(Time(r),r.ReadInt32());
        private static void Text(BinaryWriter w,string value)=>SnapshotCodec.WriteText(w,value);
        private static string Text(BinaryReader r)=>SnapshotCodec.ReadText(r);
        private static void Time(BinaryWriter w,RuleTime value){w.Write(value.Numerator);w.Write(value.Denominator);}
        private static RuleTime Time(BinaryReader r)=>new RuleTime(r.ReadInt64(),r.ReadInt64());
        private static int Count(BinaryReader r,int max)=>SnapshotCodec.ReadCount(r,max);
        private static bool Bool(BinaryReader r){byte b=r.ReadByte();if(b>1)throw new InvalidDataException("Invalid source Smite flag.");return b==1;}
    }
}
