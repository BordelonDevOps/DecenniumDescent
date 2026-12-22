using System;
using System.IO;

namespace Decennium.Foundation
{
    internal static class SourceDivineSmiteCodec
    {
        private static void Text(BinaryWriter w,string value)=>SnapshotCodec.WriteText(w,value);
        private static string Text(BinaryReader r)=>SnapshotCodec.ReadText(r);
        internal static void Write(BinaryWriter w,Snapshot s)
        {
            var record=s.SourceDivineSmite;Text(w,record.OwnerId);Text(w,record.SourceBindingId);Text(w,record.SourceRevision);w.Write(record.Uses.Count);
            foreach(var x in record.Uses) {
                Text(w,x.CommandId);Text(w,x.AttackId);w.Write(x.Revision);Text(w,x.ActorId);Text(w,x.TargetId);Text(w,x.SourceBindingId);Text(w,x.SourceRevision);
                Text(w,x.CalendarId);w.Write(x.TurnOrdinal);w.Write(x.At.Numerator);w.Write(x.At.Denominator);w.Write(x.ConvictionBefore);w.Write(x.ProficiencyBonus);w.Write(x.WisdomModifier);w.Write(x.Scale);
                var a=x.Attack;w.Write(a.First);w.Write(a.Second);w.Write(a.Selected);w.Write(a.Modifier);w.Write(a.ArmorClass);w.Write(a.Hit);w.Write(a.Critical);w.Write(a.RandomBefore);w.Write(a.RandomAfter);w.Write(a.Words);
                w.Write(x.Damage!=null);if(x.Damage!=null){var d=x.Damage;w.Write(d.Dice.Count);foreach(int die in d.Dice)w.Write(die);w.Write(d.Modifier);SourceSmiteCodec.Typed(w,d.Defense);
                    w.Write(d.DiceWords);w.Write(d.EffectsSeed);w.Write(d.FinalRandom);w.Write(d.EffectsWords);w.Write(d.WoundNatural);w.Write(d.InjuryD6);w.Write(d.StableD4);w.Write(d.TemporaryAbsorbed);w.Write(d.NormalHpLost);}
                ActorLifeCodec.WriteLife(w,x.Before);ActorLifeCodec.WriteLife(w,x.After);
                var activity=x.Activity;Text(w,activity.CommandId);w.Write(activity.Revision);Text(w,activity.Turn.ActorId);Text(w,activity.Turn.EpochId);
                w.Write(activity.Turn.LocalStart);w.Write(activity.Turn.GlobalStart);w.Write(activity.Turn.CarriedAdmissionRevision);w.Write(activity.At.Numerator);w.Write(activity.At.Denominator);w.Write((int)activity.Kind);
            }
        }
        internal static void Read(BinaryReader r,Snapshot s)
        {
            string owner=Text(r),binding=Text(r),source=Text(r);var uses=new SourceDivineSmiteUse[SnapshotCodec.ReadCount(r,CampfireDivineSmiteProfile.MaxUses)];
            for(int i=0;i<uses.Length;i++) {
                string command=Text(r),attackId=Text(r);long revision=r.ReadInt64();string actor=Text(r),target=Text(r),useBinding=Text(r),useSource=Text(r),calendar=Text(r);
                int turn=r.ReadInt32();var at=new RuleTime(r.ReadInt64(),r.ReadInt64());int conviction=r.ReadInt32(),pb=r.ReadInt32(),wisdom=r.ReadInt32(),scale=r.ReadInt32();
                var a=new CombatAttackRoll(r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),SnapshotCodec.ReadBool(r),SnapshotCodec.ReadBool(r),r.ReadUInt32(),r.ReadUInt32(),r.ReadInt64());
                SourceDivineSmiteDamageRecord damage=null;
                if(SnapshotCodec.ReadBool(r)){var dice=new int[SnapshotCodec.ReadCount(r,8)];for(int d=0;d<dice.Length;d++)dice[d]=r.ReadInt32();int modifier=r.ReadInt32();var defense=SourceSmiteCodec.Typed(r,s);
                    damage=new SourceDivineSmiteDamageRecord(dice,modifier,defense,r.ReadInt64(),r.ReadUInt32(),r.ReadUInt32(),r.ReadInt64(),r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),r.ReadInt64(),r.ReadInt64());}
                var before=ActorLifeCodec.ReadLife(r);var after=ActorLifeCodec.ReadLife(r);
                var activity=new CastingActivityRecord(Text(r),r.ReadInt64(),new SpellTurnIdentity(Text(r),Text(r),r.ReadInt64(),r.ReadInt64(),r.ReadInt64()),new RuleTime(r.ReadInt64(),r.ReadInt64()),(CastingActivityKind)r.ReadInt32());
                uses[i]=new SourceDivineSmiteUse(command,attackId,revision,actor,target,useBinding,useSource,calendar,turn,at,conviction,pb,wisdom,scale,a,damage,before,after,activity);
            }
            s.SourceDivineSmite=new SourceDivineSmiteRecord(owner,binding,source,uses);
        }
    }
}
