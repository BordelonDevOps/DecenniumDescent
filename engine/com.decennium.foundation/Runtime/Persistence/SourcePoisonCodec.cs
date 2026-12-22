using System;
using System.IO;

namespace Decennium.Foundation
{
    internal static class SourcePoisonCodec
    {
        internal static void Write(BinaryWriter w,Snapshot s)
        {
            var p=s.SourcePoison;Text(w,p.OwnerId);Text(w,p.SourceBindingId);Text(w,p.SourceRevision);
            Text(w,p.EntryCommandId);w.Write(p.EntryRevision);OptionalTime(w,p.EntryAt);
            w.Write(p.Attempts.Count);
            foreach(var x in p.Attempts) {
                Text(w,x.Id);w.Write(x.Revision);Text(w,x.ActorId);Text(w,x.SiteId);Text(w,x.KitId);w.Write(x.VialIds.Count);foreach(var id in x.VialIds)Text(w,id);
                Text(w,x.WorkerIntervalId);Text(w,x.SuppliesFactId);Text(w,x.FoodLotId);Quantity(w,x.FoodAvailable);Text(w,x.WaterLotId);Quantity(w,x.WaterAvailable);
                w.Write((int)x.Status);Text(w,x.EndCommandId);w.Write(x.EndRevision);OptionalTime(w,x.EndedAt);Text(w,x.EndReason);
            }
            w.Write(p.Doses.Count);
            foreach(var x in p.Doses){Text(w,x.Id);Text(w,x.ActorId);Text(w,x.RecipeId);Text(w,x.VialId);Text(w,x.KitId);Text(w,x.AttemptId);Text(w,x.SuppliesFactId);Text(w,x.CreatedCommandId);w.Write(x.Revision);Time(w,x.At);}
            w.Write(p.Coatings.Count);
            foreach(var x in p.Coatings){Text(w,x.CommandId);w.Write(x.Revision);Text(w,x.ActorId);Text(w,x.DoseId);Text(w,x.WeaponId);Text(w,x.CalendarId);w.Write(x.TurnOrdinal);Time(w,x.At);w.Write(x.AvailableHands);Text(w,x.EndCauseId);w.Write(x.EndRevision);OptionalTime(w,x.EndedAt);w.Write((int)x.EndReason);}
            w.Write(p.AttackAttempts.Count);
            foreach(var x in p.AttackAttempts){Text(w,x.AttackId);Text(w,x.CommandId);w.Write(x.Revision);Text(w,x.CoatingId);Text(w,x.DoseId);Text(w,x.SourceOwnerId);Text(w,x.WielderId);Text(w,x.TargetId);Text(w,x.WeaponId);Time(w,x.At);w.Write(x.AttemptsBefore);w.Write(x.Hit);w.Write(x.Critical);w.Write((int)x.Status);Text(w,x.ResolutionCommandId);w.Write(x.ResolvedRevision);Text(w,x.SaveId);}
            w.Write(p.Saves.Count);
            foreach(var x in p.Saves) {
                Text(w,x.Id);Text(w,x.AttackId);Text(w,x.SettlementCommandId);w.Write(x.Revision);Time(w,x.At);Text(w,x.OwnerId);Text(w,x.TargetId);Text(w,x.RecipeId);
                w.Write(x.Dc);w.Write(x.ConstitutionModifier);w.Write(x.ProficiencyBonus);w.Write(x.Wounds);w.Write(x.StrainModifier);w.Write(x.VenombiteModifier);w.Write(x.OtherTemporaryBonus);
                w.Write(x.RawAdvantage);w.Write(x.RawDisadvantage);w.Write(x.First);w.Write(x.Second);w.Write(x.Selected);Aura(w,x.Aura);
                w.Write(x.RandomBefore);w.Write(x.RandomAfter);w.Write(x.WordsConsumed);w.Write(x.AutomaticFailure);
            }
            w.Write(p.Applications.Count);
            foreach(var x in p.Applications){Text(w,x.Id);Text(w,x.SaveId);w.Write(x.Revision);Time(w,x.At);Text(w,x.OwnerId);Text(w,x.TargetId);Text(w,x.RecipeId);Text(w,x.CalendarId);w.Write(x.NextTargetTurn);Time(w,x.NormalExpiresAt);OptionalTime(w,x.CriticalExpiresAt);Text(w,x.NormalComponentId);Text(w,x.CriticalComponentId);w.Write(x.CapacityPrevented);Text(w,x.NormalPrevention);Text(w,x.CriticalPrevention);}
            w.Write(p.Consumptions.Count);
            foreach(var x in p.Consumptions){Text(w,x.Id);Text(w,x.ApplicationId);w.Write((int)x.Component);Text(w,x.CauseId);w.Write(x.Revision);Time(w,x.At);}
            w.Write(p.CriticalHealing.Count);
            foreach(var x in p.CriticalHealing){Text(w,x.Id);Text(w,x.AttackId);Text(w,x.DoseId);Text(w,x.SettlementCommandId);w.Write(x.Revision);Time(w,x.At);Text(w,x.ActorId);w.Write(x.Natural);w.Write(x.HpBefore);w.Write(x.EffectiveMax);w.Write(x.Potential);w.Write(x.HpAfter);w.Write(x.RandomBefore);w.Write(x.RandomAfter);w.Write(x.WordsConsumed);}
            w.Write(p.Ticks.Count);
            foreach(var x in p.Ticks){Text(w,x.EventId);Text(w,x.RiderId);w.Write(x.Revision);Time(w,x.At);Typed(w,x.Defense);}
        }
        internal static void Read(BinaryReader r,Snapshot s)
        {
            string owner=Text(r),binding=Text(r),source=Text(r),entry=Text(r);long entryRevision=r.ReadInt64();var entryAt=OptionalTime(r);
            var attempts=new SourcePoisonRestAttempt[Count(r,CampfirePoisonProfile.MaxRestAttempts)];
            for(int i=0;i<attempts.Length;i++) {
                string id=Text(r);long revision=r.ReadInt64();string actor=Text(r),site=Text(r),kit=Text(r);var vials=new string[Count(r,3)];for(int j=0;j<vials.Length;j++)vials[j]=Text(r);
                string worker=Text(r),supplies=Text(r),food=Text(r);var foodAmount=Quantity(r);string water=Text(r);var waterAmount=Quantity(r);
                attempts[i]=new SourcePoisonRestAttempt(id,revision,actor,site,kit,vials,worker,supplies,food,foodAmount,water,waterAmount,(RestIntervalStatus)r.ReadInt32(),Text(r),r.ReadInt64(),OptionalTime(r),Text(r));
            }
            var doses=new SourcePreparedPoisonDose[Count(r,3)];
            for(int i=0;i<doses.Length;i++)doses[i]=new SourcePreparedPoisonDose(Text(r),Text(r),Text(r),Text(r),Text(r),Text(r),Text(r),Text(r),r.ReadInt64(),Time(r));
            var coatings=new SourcePoisonCoatingRecord[Count(r,CampfirePoisonProfile.MaxCoatings)];
            for(int i=0;i<coatings.Length;i++)coatings[i]=new SourcePoisonCoatingRecord(Text(r),r.ReadInt64(),Text(r),Text(r),Text(r),Text(r),r.ReadInt32(),Time(r),r.ReadInt32(),Text(r),r.ReadInt64(),OptionalTime(r),(SourcePoisonCoatingEndReason)r.ReadInt32());
            var attacks=new SourcePoisonAttackAttempt[Count(r,CampfirePoisonProfile.MaxAttackAttempts)];
            for(int i=0;i<attacks.Length;i++)attacks[i]=new SourcePoisonAttackAttempt(Text(r),Text(r),r.ReadInt64(),Text(r),Text(r),Text(r),Text(r),Text(r),Text(r),Time(r),r.ReadInt32(),Bool(r),Bool(r),(SourcePoisonAttemptStatus)r.ReadInt32(),Text(r),r.ReadInt64(),Text(r));
            var saves=new SourcePoisonSaveRecord[Count(r,CampfirePoisonProfile.MaxSaves)];
            for(int i=0;i<saves.Length;i++)saves[i]=new SourcePoisonSaveRecord(Text(r),Text(r),Text(r),r.ReadInt64(),Time(r),Text(r),Text(r),Text(r),r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),Bool(r),Bool(r),r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),Aura(r),r.ReadUInt32(),r.ReadUInt32(),r.ReadInt64(),Bool(r));
            var applications=new SourcePoisonApplicationRecord[Count(r,CampfirePoisonProfile.MaxApplications)];
            for(int i=0;i<applications.Length;i++)applications[i]=new SourcePoisonApplicationRecord(Text(r),Text(r),r.ReadInt64(),Time(r),Text(r),Text(r),Text(r),Text(r),r.ReadInt32(),Time(r),OptionalTime(r),Text(r),Text(r),Bool(r),Text(r),Text(r));
            var consumptions=new SourcePoisonConsumptionRecord[Count(r,CampfirePoisonProfile.MaxConsumptions)];
            for(int i=0;i<consumptions.Length;i++)consumptions[i]=new SourcePoisonConsumptionRecord(Text(r),Text(r),(SourcePoisonComponentKind)r.ReadInt32(),Text(r),r.ReadInt64(),Time(r));
            var healing=new SourcePoisonCriticalHealingRecord[Count(r,CampfirePoisonProfile.MaxCriticalHealing)];
            for(int i=0;i<healing.Length;i++)healing[i]=new SourcePoisonCriticalHealingRecord(Text(r),Text(r),Text(r),Text(r),r.ReadInt64(),Time(r),Text(r),r.ReadInt32(),r.ReadInt64(),r.ReadInt64(),r.ReadInt64(),r.ReadInt64(),r.ReadUInt32(),r.ReadUInt32(),r.ReadInt64());
            var ticks=new SourcePoisonTickRecord[Count(r,CampfirePoisonProfile.MaxTicks)];
            for(int i=0;i<ticks.Length;i++)ticks[i]=new SourcePoisonTickRecord(Text(r),Text(r),r.ReadInt64(),Time(r),Typed(r,s));
            s.SourcePoison=new SourcePoisonRecord(owner,binding,source,attempts,doses,coatings,entry,entryRevision,entryAt,attacks,saves,applications,consumptions,healing,ticks);
        }
        private static void Aura(BinaryWriter w,SourceAuraOfFaithQualification x)
        {Text(w,x.OwnerId);Text(w,x.TargetId);Text(w,x.SourceBindingId);w.Write(x.AcquiredRevision);w.Write(x.OwnerConscious);w.Write(x.Allied);w.Write(x.RecipientConscious);w.Write(x.Perceived);Quantity(w,x.OwnerX);Quantity(w,x.OwnerY);Quantity(w,x.TargetX);Quantity(w,x.TargetY);}
        private static SourceAuraOfFaithQualification Aura(BinaryReader r)=>new SourceAuraOfFaithQualification(Text(r),Text(r),Text(r),r.ReadInt64(),Bool(r),Bool(r),Bool(r),Bool(r),Quantity(r),Quantity(r),Quantity(r),Quantity(r));
        private static void Typed(BinaryWriter w,TypedDamageRecord x)
        {
            Text(w,x.EventId);w.Write(x.Revision);Time(w,x.At);Text(w,x.TargetId);Text(w,x.DamageType);w.Write(x.Raw);w.Write(x.AfterFlatReduction);
            w.Write(x.SuccessfulSaveHalf);Text(w,x.InnateResistanceSource);Text(w,x.ImmunitySource);w.Write(x.Petrified);w.Write(x.ConditionOperationCount);
            w.Write(x.PetrifiedApplicationIds.Count);foreach(string id in x.PetrifiedApplicationIds)Text(w,id);
            Text(w,x.ConditionPolicyId);Stamp(w,x.ConditionOrigin);Stamp(w,x.ConditionEvaluation);
        }
        private static TypedDamageRecord Typed(BinaryReader r,Snapshot s)
        {
            string id=Text(r);long revision=r.ReadInt64();var at=Time(r);string target=Text(r),type=Text(r);long raw=r.ReadInt64(),flat=r.ReadInt64();
            bool half=Bool(r);string resistance=Text(r),immunity=Text(r);bool petrified=Bool(r);int count=r.ReadInt32();
            var apps=new string[Count(r,ConditionJournal.MaxOperations)];for(int i=0;i<apps.Length;i++)apps[i]=Text(r);
            string policy=Text(r);var origin=Stamp(r);var evaluation=Stamp(r);
            return new TypedDamageRecord(s,id,revision,at,target,type,raw,flat,half,resistance,immunity,petrified,count,apps,policy,origin,evaluation);
        }
        private static void Stamp(BinaryWriter w,ConditionStamp x){Time(w,x.Time);w.Write(x.Phase);}
        private static ConditionStamp Stamp(BinaryReader r)=>new ConditionStamp(Time(r),r.ReadInt32());
        private static void Quantity(BinaryWriter w,RuleQuantity x){w.Write(x.Numerator);w.Write(x.Denominator);}
        private static RuleQuantity Quantity(BinaryReader r)=>new RuleQuantity(r.ReadInt64(),r.ReadInt64());
        private static void Time(BinaryWriter w,RuleTime x){w.Write(x.Numerator);w.Write(x.Denominator);}
        private static RuleTime Time(BinaryReader r)=>new RuleTime(r.ReadInt64(),r.ReadInt64());
        private static void OptionalTime(BinaryWriter w,RuleTime? x){w.Write(x.HasValue);if(x.HasValue)Time(w,x.Value);}
        private static RuleTime? OptionalTime(BinaryReader r)=>Bool(r)?Time(r):(RuleTime?)null;
        private static void Text(BinaryWriter w,string x)=>SnapshotCodec.WriteText(w,x);
        private static string Text(BinaryReader r)=>SnapshotCodec.ReadText(r);
        private static int Count(BinaryReader r,int max)=>SnapshotCodec.ReadCount(r,max);
        private static bool Bool(BinaryReader r)=>SnapshotCodec.ReadBool(r);
    }
}
