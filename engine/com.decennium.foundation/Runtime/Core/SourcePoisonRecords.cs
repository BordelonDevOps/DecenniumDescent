using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation
{
    public sealed class SourcePoisonApplyRequest
    {
        public string DoseId { get; }
        public SourcePoisonApplyRequest(string doseId)
        {if(!Validation.ValidId(doseId))throw new ArgumentException("Invalid prepared poison selection.");DoseId=doseId;}
        internal string Fingerprint=>DoseId;
    }
    /// <summary>Actual initial Rest Watch and exclusive physical claims; never a fabricated material lot.</summary>
    public sealed class SourcePoisonRestAttempt
    {
        public string Id { get; }
        public string StartCommandId=>Id;
        public long Revision { get; }
        public string ActorId { get; }
        public string SiteId { get; }
        public string KitId { get; }
        public IReadOnlyList<string> VialIds { get; }
        public string WorkerIntervalId { get; }
        public string SuppliesFactId { get; }
        public string FoodLotId { get; }
        public RuleQuantity FoodAvailable { get; }
        public string WaterLotId { get; }
        public RuleQuantity WaterAvailable { get; }
        public RuleTime StartedAt=>default;
        public RuleTime ScheduledEnd=>new RuleTime(CampfirePoisonProfile.WatchSeconds);
        public RestIntervalStatus Status { get; }
        public string EndCommandId { get; }
        public long EndRevision { get; }
        public RuleTime? EndedAt { get; }
        public string EndReason { get; }
        public bool SuppliesConsumed=>Status==RestIntervalStatus.Completed;
        public SourcePoisonRestAttempt(string id,long revision,string actorId,string siteId,string kitId,
            IEnumerable<string> vialIds,string workerIntervalId,string suppliesFactId,string foodLotId,RuleQuantity foodAvailable,
            string waterLotId,RuleQuantity waterAvailable,RestIntervalStatus status=RestIntervalStatus.Active,
            string endCommandId="",long endRevision=0,RuleTime? endedAt=null,string endReason="")
        {
            var vials=vialIds?.ToArray();
            if(new[]{id,actorId,siteId,kitId,workerIntervalId,suppliesFactId,foodLotId,waterLotId}.Any(x=>!Validation.ValidId(x))
                ||revision<1||vials==null||vials.Length!=3||vials.Any(x=>!Validation.ValidId(x))||vials.Distinct(StringComparer.Ordinal).Count()!=3
                ||foodAvailable<=default(RuleQuantity)||waterAvailable<=default(RuleQuantity)
                ||status!=RestIntervalStatus.Active&&status!=RestIntervalStatus.Completed&&status!=RestIntervalStatus.Interrupted
                ||status==RestIntervalStatus.Active&&(endCommandId!=""||endRevision!=0||endedAt.HasValue||endReason!="")
                ||status!=RestIntervalStatus.Active&&(!Validation.ValidId(endCommandId)||endRevision<=revision||!endedAt.HasValue
                    ||endedAt.Value<default(RuleTime)||endedAt.Value>new RuleTime(CampfirePoisonProfile.WatchSeconds)||!Validation.ValidId(endReason))
                ||status==RestIntervalStatus.Completed&&endedAt!=new RuleTime(CampfirePoisonProfile.WatchSeconds))
                throw new ArgumentException("Invalid actual poison preparation Rest Watch.");
            Id=id;Revision=revision;ActorId=actorId;SiteId=siteId;KitId=kitId;VialIds=Array.AsReadOnly(vials);
            WorkerIntervalId=workerIntervalId;SuppliesFactId=suppliesFactId;FoodLotId=foodLotId;FoodAvailable=foodAvailable;
            WaterLotId=waterLotId;WaterAvailable=waterAvailable;Status=status;EndCommandId=endCommandId;EndRevision=endRevision;
            EndedAt=endedAt;EndReason=endReason;
        }
        public SourcePoisonRestAttempt WithEnd(RestIntervalStatus status,string commandId,long revision,RuleTime at,string reason)
            =>new SourcePoisonRestAttempt(Id,Revision,ActorId,SiteId,KitId,VialIds,WorkerIntervalId,SuppliesFactId,
                FoodLotId,FoodAvailable,WaterLotId,WaterAvailable,status,commandId,revision,at,reason);
    }
    public sealed class SourcePreparedPoisonDose
    {
        public string Id { get; }
        public string ActorId { get; }
        public string RecipeId { get; }
        public string VialId { get; }
        public string KitId { get; }
        public string AttemptId { get; }
        public string SuppliesFactId { get; }
        public string CreatedCommandId { get; }
        public long Revision { get; }
        public RuleTime At { get; }
        public RuleQuantity MassPounds=>new RuleQuantity(1,50);
        public bool IsIssued=>Revision==0;
        public SourcePreparedPoisonDose(string id,string actorId,string recipeId,string vialId,string kitId,string attemptId,
            string suppliesFactId,string createdCommandId,long revision,RuleTime at)
        {
            if(revision==0) {
                if(at!=default(RuleTime)||kitId!=""||attemptId!=""||suppliesFactId!=""||createdCommandId!=""
                    ||!CampfireInfiltrationProfile.MatchesIssue(id,actorId,recipeId,vialId))
                    throw new ArgumentException("Invalid issued starting poison provenance.");
            } else if(new[]{id,actorId,recipeId,vialId,kitId,attemptId,suppliesFactId,createdCommandId}.Any(x=>!Validation.ValidId(x))
                ||!CampfirePoisonProfile.IsPreparedRecipe(recipeId)||revision<1||at!=new RuleTime(CampfirePoisonProfile.WatchSeconds))
                throw new ArgumentException("Invalid physical prepared poison provenance.");
            Id=id;ActorId=actorId;RecipeId=recipeId;VialId=vialId;KitId=kitId;AttemptId=attemptId;
            SuppliesFactId=suppliesFactId;CreatedCommandId=createdCommandId;Revision=revision;At=at;
        }
    }
    public enum SourcePoisonCoatingEndReason { None, Expired, AttemptsSpent }
    public sealed class SourcePoisonCoatingRecord
    {
        public string Id=>CommandId;
        public string CommandId { get; }
        public long Revision { get; }
        public string ActorId { get; }
        public string DoseId { get; }
        public string WeaponId { get; }
        public string CalendarId { get; }
        public int TurnOrdinal { get; }
        public RuleTime At { get; }
        public RuleTime ExpiresAt=>At.AddSeconds(60);
        public int AvailableHands { get; }
        public int BonusActionPaid=>1;
        public string EndCauseId { get; }
        public long EndRevision { get; }
        public RuleTime? EndedAt { get; }
        public SourcePoisonCoatingEndReason EndReason { get; }
        public bool Present=>EndReason==SourcePoisonCoatingEndReason.None;
        public SourcePoisonCoatingRecord(string commandId,long revision,string actorId,string doseId,string weaponId,
            string calendarId,int turnOrdinal,RuleTime at,int availableHands,string endCauseId="",long endRevision=0,
            RuleTime? endedAt=null,SourcePoisonCoatingEndReason endReason=SourcePoisonCoatingEndReason.None)
        {
            if(new[]{commandId,actorId,doseId,weaponId,calendarId}.Any(x=>!Validation.ValidId(x))||revision<1||turnOrdinal<0
                ||at<default(RuleTime)||availableHands<1||availableHands>2||!Enum.IsDefined(typeof(SourcePoisonCoatingEndReason),endReason)
                ||endReason==SourcePoisonCoatingEndReason.None&&(endCauseId!=""||endRevision!=0||endedAt.HasValue)
                ||endReason!=SourcePoisonCoatingEndReason.None&&(!Validation.ValidId(endCauseId)||endRevision<=revision||!endedAt.HasValue||endedAt.Value<at)
                ||endReason==SourcePoisonCoatingEndReason.Expired&&endedAt!=at.AddSeconds(60)
                ||endReason==SourcePoisonCoatingEndReason.AttemptsSpent&&endedAt>=at.AddSeconds(60))
                throw new ArgumentException("Invalid finite melee poison coating.");
            CommandId=commandId;Revision=revision;ActorId=actorId;DoseId=doseId;WeaponId=weaponId;CalendarId=calendarId;
            TurnOrdinal=turnOrdinal;At=at;AvailableHands=availableHands;EndCauseId=endCauseId;EndRevision=endRevision;EndedAt=endedAt;EndReason=endReason;
        }
        public SourcePoisonCoatingRecord WithEnd(string causeId,long revision,RuleTime at,SourcePoisonCoatingEndReason reason)
            =>new SourcePoisonCoatingRecord(CommandId,Revision,ActorId,DoseId,WeaponId,CalendarId,TurnOrdinal,At,AvailableHands,causeId,revision,at,reason);
    }
    /// <summary>New source envelope, with finite authored initial opportunity and actual command histories.</summary>
    public sealed class SourcePoisonRecord
    {
        public string OwnerId { get; }
        public string SourceBindingId { get; }
        public string SourceRevision { get; }
        public IReadOnlyList<SourcePoisonRestAttempt> Attempts { get; }
        public IReadOnlyList<SourcePreparedPoisonDose> Doses { get; }
        public IReadOnlyList<SourcePoisonCoatingRecord> Coatings { get; }
        public IReadOnlyList<SourcePoisonAttackAttempt> AttackAttempts { get; }
        public IReadOnlyList<SourcePoisonSaveRecord> Saves { get; }
        public IReadOnlyList<SourcePoisonApplicationRecord> Applications { get; }
        public IReadOnlyList<SourcePoisonConsumptionRecord> Consumptions { get; }
        public IReadOnlyList<SourcePoisonCriticalHealingRecord> CriticalHealing { get; }
        public IReadOnlyList<SourcePoisonTickRecord> Ticks { get; }
        public string EntryCommandId { get; }
        public long EntryRevision { get; }
        public RuleTime? EntryAt { get; }
        public SourcePoisonRestAttempt Active=>Attempts.SingleOrDefault(x=>x.Status==RestIntervalStatus.Active);
        public RuleTime? BeneficialCompletedAt=>Attempts.SingleOrDefault(x=>x.Status==RestIntervalStatus.Completed)?.EndedAt;
        public bool SuppliesConsumed=>BeneficialCompletedAt.HasValue;
        public bool PreparationOpen=>EntryCommandId==""&&!Doses.Any(d=>d.IsIssued)&&!SuppliesConsumed&&!Attempts.Any(x=>x.Status==RestIntervalStatus.Interrupted&&x.EndedAt>default(RuleTime));
        public bool EnemiesLocal=>EntryCommandId!="";
        public SourcePoisonRecord(string ownerId,string sourceBindingId,string sourceRevision,
            IEnumerable<SourcePoisonRestAttempt> attempts=null,IEnumerable<SourcePreparedPoisonDose> doses=null,
            IEnumerable<SourcePoisonCoatingRecord> coatings=null,string entryCommandId="",long entryRevision=0,RuleTime? entryAt=null,
            IEnumerable<SourcePoisonAttackAttempt> attackAttempts=null,
            IEnumerable<SourcePoisonSaveRecord> saves=null,
            IEnumerable<SourcePoisonApplicationRecord> applications=null,
            IEnumerable<SourcePoisonConsumptionRecord> consumptions=null,
            IEnumerable<SourcePoisonCriticalHealingRecord> criticalHealing=null,
            IEnumerable<SourcePoisonTickRecord> ticks=null)
        {
            var a=(attempts??Array.Empty<SourcePoisonRestAttempt>()).ToArray();var d=(doses??Array.Empty<SourcePreparedPoisonDose>()).ToArray();
            var c=(coatings??Array.Empty<SourcePoisonCoatingRecord>()).ToArray();
            if(!Validation.ValidId(ownerId)||!Validation.ValidId(sourceBindingId)||!CreatureActorRecord.Hex(sourceRevision,40)
                ||a.Length>CampfirePoisonProfile.MaxRestAttempts||d.Length>3||c.Length>3||a.Any(x=>x==null||x.ActorId!=ownerId)
                ||d.Any(x=>x==null||x.ActorId!=ownerId)||c.Any(x=>x==null||x.ActorId!=ownerId)
                ||a.Select(x=>x.Id).Distinct(StringComparer.Ordinal).Count()!=a.Length||d.Select(x=>x.Id).Distinct(StringComparer.Ordinal).Count()!=d.Length
                ||c.Select(x=>x.Id).Distinct(StringComparer.Ordinal).Count()!=c.Length||c.Select(x=>x.DoseId).Distinct(StringComparer.Ordinal).Count()!=c.Length
                ||a.Count(x=>x.Status==RestIntervalStatus.Active)>1||a.Count(x=>x.Status==RestIntervalStatus.Completed)>1
                ||entryCommandId==null||entryCommandId==""&&(entryRevision!=0||entryAt.HasValue)
                ||entryCommandId!=""&&(!Validation.ValidId(entryCommandId)||entryRevision<1||!entryAt.HasValue||entryAt.Value<default(RuleTime)))
                throw new ArgumentException("Invalid source poison envelope.");
            OwnerId=ownerId;SourceBindingId=sourceBindingId;SourceRevision=sourceRevision;Attempts=Array.AsReadOnly(a);Doses=Array.AsReadOnly(d);Coatings=Array.AsReadOnly(c);
            EntryCommandId=entryCommandId;EntryRevision=entryRevision;EntryAt=entryAt;
            AttackAttempts=Rows(attackAttempts,CampfirePoisonProfile.MaxAttackAttempts);
            Saves=Rows(saves,CampfirePoisonProfile.MaxSaves);
            Applications=Rows(applications,CampfirePoisonProfile.MaxApplications);
            Consumptions=Rows(consumptions,CampfirePoisonProfile.MaxConsumptions);
            CriticalHealing=Rows(criticalHealing,CampfirePoisonProfile.MaxCriticalHealing);
            Ticks=Rows(ticks,CampfirePoisonProfile.MaxTicks);
        }
        public SourcePoisonRecord WithAttempts(IEnumerable<SourcePoisonRestAttempt> rows)=>new SourcePoisonRecord(OwnerId,SourceBindingId,SourceRevision,rows,Doses,Coatings,EntryCommandId,EntryRevision,EntryAt,AttackAttempts,Saves,Applications,Consumptions,CriticalHealing,Ticks);
        public SourcePoisonRecord WithDoses(IEnumerable<SourcePreparedPoisonDose> rows)=>new SourcePoisonRecord(OwnerId,SourceBindingId,SourceRevision,Attempts,rows,Coatings,EntryCommandId,EntryRevision,EntryAt,AttackAttempts,Saves,Applications,Consumptions,CriticalHealing,Ticks);
        public SourcePoisonRecord WithCoatings(IEnumerable<SourcePoisonCoatingRecord> rows)=>new SourcePoisonRecord(OwnerId,SourceBindingId,SourceRevision,Attempts,Doses,rows,EntryCommandId,EntryRevision,EntryAt,AttackAttempts,Saves,Applications,Consumptions,CriticalHealing,Ticks);
        public SourcePoisonRecord WithEntry(string commandId,long revision,RuleTime at)=>new SourcePoisonRecord(OwnerId,SourceBindingId,SourceRevision,Attempts,Doses,Coatings,commandId,revision,at,AttackAttempts,Saves,Applications,Consumptions,CriticalHealing,Ticks);
        public SourcePoisonRecord WithAttackAttempts(IEnumerable<SourcePoisonAttackAttempt> rows)=>new SourcePoisonRecord(OwnerId,SourceBindingId,SourceRevision,Attempts,Doses,Coatings,EntryCommandId,EntryRevision,EntryAt,rows,Saves,Applications,Consumptions,CriticalHealing,Ticks);
        public SourcePoisonRecord WithSaves(IEnumerable<SourcePoisonSaveRecord> rows)=>new SourcePoisonRecord(OwnerId,SourceBindingId,SourceRevision,Attempts,Doses,Coatings,EntryCommandId,EntryRevision,EntryAt,AttackAttempts,rows,Applications,Consumptions,CriticalHealing,Ticks);
        public SourcePoisonRecord WithApplications(IEnumerable<SourcePoisonApplicationRecord> rows)=>new SourcePoisonRecord(OwnerId,SourceBindingId,SourceRevision,Attempts,Doses,Coatings,EntryCommandId,EntryRevision,EntryAt,AttackAttempts,Saves,rows,Consumptions,CriticalHealing,Ticks);
        public SourcePoisonRecord WithConsumptions(IEnumerable<SourcePoisonConsumptionRecord> rows)=>new SourcePoisonRecord(OwnerId,SourceBindingId,SourceRevision,Attempts,Doses,Coatings,EntryCommandId,EntryRevision,EntryAt,AttackAttempts,Saves,Applications,rows,CriticalHealing,Ticks);
        public SourcePoisonRecord WithCriticalHealing(IEnumerable<SourcePoisonCriticalHealingRecord> rows)=>new SourcePoisonRecord(OwnerId,SourceBindingId,SourceRevision,Attempts,Doses,Coatings,EntryCommandId,EntryRevision,EntryAt,AttackAttempts,Saves,Applications,Consumptions,rows,Ticks);
        public SourcePoisonRecord WithTicks(IEnumerable<SourcePoisonTickRecord> rows)=>new SourcePoisonRecord(OwnerId,SourceBindingId,SourceRevision,Attempts,Doses,Coatings,EntryCommandId,EntryRevision,EntryAt,AttackAttempts,Saves,Applications,Consumptions,CriticalHealing,rows);
        private static IReadOnlyList<T> Rows<T>(IEnumerable<T> values,int maximum) where T:class
        {var rows=(values??Array.Empty<T>()).ToArray();if(rows.Length>maximum||rows.Any(x=>x==null))throw new ArgumentException("Invalid bounded poison history.");return Array.AsReadOnly(rows);}
    }
}
