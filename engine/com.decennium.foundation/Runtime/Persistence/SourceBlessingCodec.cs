using System;
using System.IO;

namespace Decennium.Foundation
{
    internal static class SourceBlessingCodec
    {
        internal static void Write(BinaryWriter w,Snapshot s)
        {
            var record=s.SourceBlessing;Text(w,record.OwnerId);Text(w,record.SourceBindingId);Text(w,record.SourceRevision);
            w.Write(record.Uses.Count);
            foreach(var x in record.Uses) {
                Text(w,x.CommandId);w.Write(x.Revision);Text(w,x.ActorId);Text(w,x.SourceBindingId);Text(w,x.SourceRevision);Text(w,x.TargetId);
                Turn(w,x.Turn);Time(w,x.At);w.Write(x.RpBefore);w.Write(x.Surcharge);w.Write(x.DissonanceBefore);w.Write(x.DissonanceAfter);
                w.Write(x.AppliedRefrain);Text(w,x.PrimingAttackId);OptionalTime(w,x.PrimingExpiresAt);Text(w,x.FocusItemId);
                w.Write(x.FocusHeld);w.Write(x.FocusWorn);w.Write(x.AvailableHands);w.Write(x.Dice.Count);foreach(int die in x.Dice)w.Write(die);
                w.Write(x.CastingModifier);w.Write(x.HpBefore);w.Write(x.EffectiveMax);w.Write(x.Potential);w.Write(x.HpAfter);
                w.Write(x.RandomBefore);w.Write(x.RandomAfter);w.Write(x.WordsConsumed);Effect(w,x.ArmorEffect);
            }
            w.Write(record.Activities.Count);
            foreach(var x in record.Activities){Text(w,x.CommandId);w.Write(x.Revision);Turn(w,x.Turn);Time(w,x.At);w.Write((int)x.Kind);}
            w.Write(record.TurnEnds.Count);
            foreach(var x in record.TurnEnds){Turn(w,x.Turn);Text(w,x.CauseId);w.Write(x.Revision);Time(w,x.At);w.Write(x.Before);w.Write(x.After);w.Write(x.MagicalActivity);w.Write(x.Grounding);w.Write(x.Proficiency);}
        }
        internal static void Read(BinaryReader r,Snapshot s)
        {
            string owner=Text(r),binding=Text(r),source=Text(r);
            var uses=new SourceBlessingUse[Count(r,CampfireBlessingProfile.MaxUses)];
            for(int i=0;i<uses.Length;i++) {
                string command=Text(r);long revision=r.ReadInt64();string actor=Text(r),useBinding=Text(r),useSource=Text(r),target=Text(r);
                var turn=Turn(r);var at=Time(r);int rp=r.ReadInt32(),surcharge=r.ReadInt32(),beforeStrain=r.ReadInt32(),afterStrain=r.ReadInt32(),refrain=r.ReadInt32();
                string priming=Text(r);var expiry=OptionalTime(r);string focus=Text(r);bool held=Bool(r),worn=Bool(r);int hands=r.ReadInt32();
                var dice=new int[Count(r,2)];for(int j=0;j<dice.Length;j++)dice[j]=r.ReadInt32();
                int modifier=r.ReadInt32();long hpBefore=r.ReadInt64(),maximum=r.ReadInt64(),potential=r.ReadInt64(),hpAfter=r.ReadInt64();
                uint randomBefore=r.ReadUInt32(),randomAfter=r.ReadUInt32();long words=r.ReadInt64();var effect=Effect(r);
                uses[i]=new SourceBlessingUse(command,revision,actor,useBinding,useSource,target,turn,at,rp,surcharge,beforeStrain,afterStrain,refrain,
                    priming,expiry,focus,held,worn,hands,dice,modifier,hpBefore,maximum,potential,hpAfter,randomBefore,randomAfter,words,effect);
            }
            var activities=new CastingActivityRecord[Count(r,CampfireBlessingProfile.MaxActivities)];
            for(int i=0;i<activities.Length;i++)activities[i]=new CastingActivityRecord(Text(r),r.ReadInt64(),Turn(r),Time(r),(CastingActivityKind)r.ReadInt32());
            var ends=new CastingTurnEndRecord[Count(r,CampfireBlessingProfile.MaxTurnEnds)];
            for(int i=0;i<ends.Length;i++)ends[i]=new CastingTurnEndRecord(Turn(r),Text(r),r.ReadInt64(),Time(r),r.ReadInt32(),r.ReadInt32(),Bool(r),Bool(r),r.ReadInt32());
            s.SourceBlessing=new SourceBlessingRecord(owner,binding,source,uses,activities,ends);
        }
        private static void Effect(BinaryWriter w,SpellEffectRecord x)
        {
            w.Write(x!=null);if(x==null)return;
            Text(w,x.Id);Text(w,x.CastId);w.Write(x.CastRevision);Text(w,x.SpellId);Text(w,x.CasterId);Text(w,x.TargetId);
            Time(w,x.StartedAt);Time(w,x.ExpiresAt);w.Write((int)x.ExpiryKind);w.Write(x.ExpiryTurn!=null);if(x.ExpiryTurn!=null)Turn(w,x.ExpiryTurn);
            w.Write(x.RequiresConcentration);Text(w,x.EndCauseId);w.Write(x.EndRevision);OptionalTime(w,x.EndedAt);w.Write((int)x.EndReason);
        }
        private static SpellEffectRecord Effect(BinaryReader r)
        {
            if(!Bool(r))return null;
            string id=Text(r),cast=Text(r);long revision=r.ReadInt64();string spell=Text(r),caster=Text(r),target=Text(r);
            var start=Time(r);var expiry=Time(r);var kind=(SpellExpiryKind)r.ReadInt32();var turn=Bool(r)?Turn(r):null;
            bool concentration=Bool(r);string cause=Text(r);long endedRevision=r.ReadInt64();var ended=OptionalTime(r);var reason=(SpellEffectEndReason)r.ReadInt32();
            return new SpellEffectRecord(id,cast,revision,spell,caster,target,start,expiry,kind,turn,concentration,cause,endedRevision,ended,reason);
        }
        private static int Count(BinaryReader r,int max)=>SnapshotCodec.ReadCount(r,max);
        private static void Text(BinaryWriter w,string x)=>SnapshotCodec.WriteText(w,x);
        private static string Text(BinaryReader r)=>SnapshotCodec.ReadText(r);
        private static bool Bool(BinaryReader r)=>SnapshotCodec.ReadBool(r);
        private static void Time(BinaryWriter w,RuleTime x){w.Write(x.Numerator);w.Write(x.Denominator);}
        private static RuleTime Time(BinaryReader r)=>new RuleTime(r.ReadInt64(),r.ReadInt64());
        private static void OptionalTime(BinaryWriter w,RuleTime? x){w.Write(x.HasValue);if(x.HasValue)Time(w,x.Value);}
        private static RuleTime? OptionalTime(BinaryReader r)=>Bool(r)?Time(r):(RuleTime?)null;
        private static void Turn(BinaryWriter w,SpellTurnIdentity x){Text(w,x.ActorId);Text(w,x.EpochId);w.Write(x.LocalStart);w.Write(x.GlobalStart);w.Write(x.CarriedAdmissionRevision);}
        private static SpellTurnIdentity Turn(BinaryReader r)=>new SpellTurnIdentity(Text(r),Text(r),r.ReadInt64(),r.ReadInt64(),r.ReadInt64());
    }
}
