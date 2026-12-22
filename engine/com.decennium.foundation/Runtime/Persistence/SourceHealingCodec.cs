using System;
using System.IO;
using System.Linq;

namespace Decennium.Foundation
{
    internal static class SourceHealingCodec
    {
        internal static void Write(BinaryWriter w,Snapshot s)
        {
            ResonanceCodec.WriteHealingRites(w,s);
            w.Write(s.SourceRadianceUses.Length);
            foreach(var x in s.SourceRadianceUses) {
                Text(w,x.RiteCommandId);w.Write(x.Revision);Text(w,x.ActorId);Text(w,x.TargetId);Text(w,x.SourceBindingId);Text(w,x.SourceRevision);
                Text(w,x.CalendarId);w.Write(x.TurnOrdinal);Time(w,x.At.Time);w.Write(x.At.Phase);w.Write(x.BaseHpAfter);w.Write(x.HpBefore);
                w.Write(x.AdditionalPotential);w.Write(x.HpAfter);w.Write((int)x.CurePreference);Text(w,x.CureOperationId);
                w.Write(x.EndedApplicationIds.Count);foreach(string id in x.EndedApplicationIds)Text(w,id);
            }
            w.Write(s.SourceAuraHealing.Length);
            foreach(var x in s.SourceAuraHealing) {
                Text(w,x.RiteCommandId);w.Write(x.Revision);Time(w,x.At);Faith(w,x.Qualification);
                w.Write(x.BaseGain);w.Write(x.HpBefore);w.Write(x.Potential);w.Write(x.HpAfter);
            }
            w.Write(s.MercyPending!=null);if(s.MercyPending!=null)Offer(w,s.MercyPending);
            w.Write(s.MercySelections.Length);
            foreach(var x in s.MercySelections) {
                Text(w,x.CommandId);w.Write(x.Revision);Time(w,x.At);Offer(w,x.Offer);
                w.Write(x.Qualifications.Count);foreach(var q in x.Qualifications)Mercy(w,q);
            }
            w.Write(s.MercyHealing.Length);
            foreach(var x in s.MercyHealing) {
                Text(w,x.ProducerCommandId);w.Write(x.Revision);Time(w,x.At);Mercy(w,x.Qualification);
                w.Write(x.BaseGain);w.Write(x.HpBefore);w.Write(x.Potential);w.Write(x.HpAfter);
                if(CampfireInvocationProfile.IsSelected(s))w.Write((int)x.ProducerKind);
            }
            w.Write(s.MercyNecrotic.Length);
            foreach(var x in s.MercyNecrotic) {
                Text(w,x.CauseId);w.Write(x.Revision);Time(w,x.At);Mercy(w,x.Qualification);
                w.Write(x.RawDamage);w.Write(x.OtherFlatReduction);w.Write(x.Resistant);w.Write(x.DamageWithoutMercy);w.Write(x.DamageWithMercy);
            }
        }
        internal static void Read(BinaryReader r,Snapshot s)
        {
            ResonanceCodec.ReadHealingRites(r,s);
            s.SourceRadianceUses=new SourceRadianceUseRecord[Count(r,CampfireHealingProfile.MaxHealing)];
            for(int i=0;i<s.SourceRadianceUses.Length;i++) {
                string rite=Text(r);long revision=r.ReadInt64();string actor=Text(r),target=Text(r),binding=Text(r),source=Text(r),calendar=Text(r);
                int turn=r.ReadInt32();var at=new ConditionStamp(Time(r),r.ReadInt32());long basis=r.ReadInt64(),before=r.ReadInt64(),potential=r.ReadInt64(),after=r.ReadInt64();
                var cure=(RadianceCurePreference)r.ReadInt32();string operation=Text(r);var ids=new string[Count(r,ConditionJournal.MaxOperations)];
                for(int j=0;j<ids.Length;j++)ids[j]=Text(r);
                s.SourceRadianceUses[i]=new SourceRadianceUseRecord(rite,revision,actor,target,binding,source,calendar,turn,at,basis,before,potential,after,cure,operation,ids);
            }
            s.SourceAuraHealing=new SourceAuraHealingRecord[Count(r,CampfireHealingProfile.MaxHealing)];
            for(int i=0;i<s.SourceAuraHealing.Length;i++)s.SourceAuraHealing[i]=new SourceAuraHealingRecord(Text(r),r.ReadInt64(),Time(r),Faith(r),r.ReadInt64(),r.ReadInt64(),r.ReadInt64(),r.ReadInt64());
            s.MercyPending=Bool(r)?Offer(r):null;
            s.MercySelections=new SourceMercySelectionRecord[SnapshotCodec.ReadHistoryCount(r,s,CampfireHealingProfile.MaxMercySelections,32)];
            for(int i=0;i<s.MercySelections.Length;i++) {
                string id=Text(r);long revision=r.ReadInt64();var at=Time(r);var offer=Offer(r);var qs=new SourceMercyQualification[Count(r,3)];
                for(int j=0;j<qs.Length;j++)qs[j]=Mercy(r);s.MercySelections[i]=new SourceMercySelectionRecord(id,revision,at,offer,qs);
            }
            s.MercyHealing=new SourceMercyHealingRecord[Count(r,CampfireHealingProfile.MaxMercyUses)];
            for(int i=0;i<s.MercyHealing.Length;i++) {
                string command=Text(r);long revision=r.ReadInt64();var at=Time(r);var qualification=Mercy(r);
                long gain=r.ReadInt64(),before=r.ReadInt64(),potential=r.ReadInt64(),after=r.ReadInt64();
                var producer=CampfireInvocationProfile.IsSelected(s)?(SourceHealingProducerKind)r.ReadInt32():SourceHealingProducerKind.HealingRite;
                s.MercyHealing[i]=new SourceMercyHealingRecord(command,revision,at,qualification,gain,before,potential,after,producer);
            }
            s.MercyNecrotic=new SourceMercyNecroticRecord[Count(r,CampfireHealingProfile.MaxMercyUses)];
            for(int i=0;i<s.MercyNecrotic.Length;i++)s.MercyNecrotic[i]=new SourceMercyNecroticRecord(Text(r),r.ReadInt64(),Time(r),Mercy(r),r.ReadInt64(),r.ReadInt64(),Bool(r),r.ReadInt64(),r.ReadInt64());
        }
        private static void Offer(BinaryWriter w,MercyStartOfferRecord x)
        {Text(w,x.OfferId);Text(w,x.StartCommandId);w.Write(x.StartRevision);Text(w,x.SourceActorId);Text(w,x.CalendarId);w.Write(x.TurnOrdinal);w.Write(x.Round);Time(w,x.At);}
        private static MercyStartOfferRecord Offer(BinaryReader r)=>new MercyStartOfferRecord(Text(r),Text(r),r.ReadInt64(),Text(r),Text(r),r.ReadInt32(),r.ReadInt64(),Time(r));
        private static void Mercy(BinaryWriter w,SourceMercyQualification q)
        {
            Text(w,q.OwnerId);Text(w,q.TargetId);Text(w,q.SourceBindingId);Text(w,q.SelectionCommandId);Text(w,q.CalendarId);w.Write(q.Round);
            w.Write(q.OwnerConscious);w.Write(q.Allied);w.Write(q.RecipientLiving);w.Write(q.Perceived);w.Write(q.LineOfEffect);
            Quantity(w,q.OwnerX);Quantity(w,q.OwnerY);Quantity(w,q.TargetX);Quantity(w,q.TargetY);
        }
        private static SourceMercyQualification Mercy(BinaryReader r)=>new SourceMercyQualification(Text(r),Text(r),Text(r),Text(r),Text(r),r.ReadInt64(),Bool(r),Bool(r),Bool(r),Bool(r),Bool(r),Quantity(r),Quantity(r),Quantity(r),Quantity(r));
        private static void Faith(BinaryWriter w,SourceAuraOfFaithQualification q)
        {
            Text(w,q.OwnerId);Text(w,q.TargetId);Text(w,q.SourceBindingId);w.Write(q.AcquiredRevision);
            w.Write(q.OwnerConscious);w.Write(q.Allied);w.Write(q.RecipientConscious);w.Write(q.Perceived);
            Quantity(w,q.OwnerX);Quantity(w,q.OwnerY);Quantity(w,q.TargetX);Quantity(w,q.TargetY);
        }
        private static SourceAuraOfFaithQualification Faith(BinaryReader r)=>new SourceAuraOfFaithQualification(Text(r),Text(r),Text(r),r.ReadInt64(),Bool(r),Bool(r),Bool(r),Bool(r),Quantity(r),Quantity(r),Quantity(r),Quantity(r));
        private static void Text(BinaryWriter w,string value)=>SnapshotCodec.WriteText(w,value);
        private static string Text(BinaryReader r)=>SnapshotCodec.ReadText(r);
        private static int Count(BinaryReader r,int max)=>SnapshotCodec.ReadCount(r,max);
        private static bool Bool(BinaryReader r){byte b=r.ReadByte();if(b>1)throw new InvalidDataException("Invalid source healing flag.");return b==1;}
        private static void Time(BinaryWriter w,RuleTime value){w.Write(value.Numerator);w.Write(value.Denominator);}
        private static RuleTime Time(BinaryReader r)=>new RuleTime(r.ReadInt64(),r.ReadInt64());
        private static void Quantity(BinaryWriter w,RuleQuantity value){w.Write(value.Numerator);w.Write(value.Denominator);}
        private static RuleQuantity Quantity(BinaryReader r)=>new RuleQuantity(r.ReadInt64(),r.ReadInt64());
    }
}
