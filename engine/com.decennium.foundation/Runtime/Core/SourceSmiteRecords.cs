using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation
{
    public sealed class MercifulSmiteRequest
    {
        public int RpPaid { get; }
        public bool Declined=>RpPaid==0;
        public MercifulSmiteRequest(int rpPaid)
        {if(rpPaid<0||rpPaid>2)throw new ArgumentException("Smite elects decline, one RP or two RP.");RpPaid=rpPaid;}
        internal string Fingerprint=>RpPaid.ToString(CultureInfo.InvariantCulture);
    }
    public sealed class SmiteHealingAllocation
    {
        public string TargetId { get; }
        public int Points { get; }
        public SmiteHealingAllocation(string targetId,int points)
        {if(!Validation.ValidId(targetId)||points<1||points>3)throw new ArgumentException("Invalid Smite healing allocation.");TargetId=targetId;Points=points;}
    }
    public sealed class SmiteHealingRequest
    {
        public IReadOnlyList<SmiteHealingAllocation> Allocations { get; }
        public int TotalAllocated=>Allocations.Sum(x=>x.Points);
        public SmiteHealingRequest(IEnumerable<SmiteHealingAllocation> allocations)
        {
            var rows=allocations?.Take(4).ToArray();
            if(rows==null||rows.Length>3||rows.Any(x=>x==null)||rows.Select(x=>x.TargetId).Distinct(StringComparer.Ordinal).Count()!=rows.Length
                ||rows.Sum(x=>x.Points)>3)throw new ArgumentException("Smite healing requires at most three distinct allocations from one bounded pool.");
            Allocations=Array.AsReadOnly(rows.OrderBy(x=>x.TargetId,StringComparer.Ordinal).ToArray());
        }
        internal string Fingerprint=>string.Join(",",Allocations.Select(x=>x.TargetId+":"+x.Points.ToString(CultureInfo.InvariantCulture)));
    }
    /// <summary>A real hit checkpoint before damage, not a knockout continuation or client authority.</summary>
    public sealed class SourceSmiteOfferRecord
    {
        public string AttackId { get; }
        public string CommandId { get; }
        public string OriginalCommandId=>CommandId;
        public long Revision { get; }
        public long OriginalRevision=>Revision;
        public string ActorId { get; }
        public string TargetId { get; }
        public string CalendarId { get; }
        public int TurnOrdinal { get; }
        public long Round { get; }
        public RuleTime At { get; }
        public CombatRequest Request { get; }
        public CombatAttackRoll Attack { get; }
        public MeleeSourceRecord WeaponSource { get; }
        public int WeaponDieSides { get; }
        public string WeaponOwnerId { get; }
        public string WeaponCustodianId { get; }
        public ActorLifeRecord TargetBefore { get; }
        public uint RandomState=>Attack.RandomAfter;
        public SourceSmiteOfferRecord(string attackId,string commandId,long revision,string actorId,string targetId,string calendarId,
            int turnOrdinal,long round,RuleTime at,CombatRequest request,CombatAttackRoll attack,MeleeSourceRecord weaponSource,
            int weaponDieSides,string weaponOwnerId,string weaponCustodianId,ActorLifeRecord targetBefore)
        {
            if(new[]{attackId,commandId,actorId,targetId,calendarId,weaponOwnerId,weaponCustodianId}.Any(x=>!Validation.ValidId(x))
                ||revision<1||turnOrdinal<0||round<1||at<default(RuleTime)||request==null||attack==null||!attack.Hit
                ||weaponSource==null||weaponSource.FeatureId!=""||!weaponSource.AttackAbility.HasValue
                ||request.WeaponId!=weaponSource.PhysicalWeaponId||request.WeaponAbility!=weaponSource.AttackAbility
                ||request.WeaponGripHands!=weaponSource.GripHands||request.FeatureId!=""||request.Stance!=0||request.Choice
                ||!new[]{4,6,8,10,12}.Contains(weaponDieSides)||targetBefore==null||targetBefore.ActorId!=targetId||targetBefore.Dead)
                throw new ArgumentException("Invalid source Smite hit checkpoint.");
            AttackId=attackId;CommandId=commandId;Revision=revision;ActorId=actorId;TargetId=targetId;CalendarId=calendarId;
            TurnOrdinal=turnOrdinal;Round=round;At=at;Request=request;Attack=attack;WeaponSource=weaponSource;WeaponDieSides=weaponDieSides;
            WeaponOwnerId=weaponOwnerId;WeaponCustodianId=weaponCustodianId;TargetBefore=targetBefore;
        }
    }
    public sealed class SourceSmiteElectionRecord
    {
        public string CommandId { get; }
        public long Revision { get; }
        public string AttackId { get; }
        public int RpBefore { get; }
        public int RpPaid { get; }
        public int RpAfter=>RpBefore-RpPaid;
        public bool Declined=>RpPaid==0;
        public SourceSmiteElectionRecord(string commandId,long revision,string attackId,int rpBefore,int rpPaid)
        {
            if(!Validation.ValidId(commandId)||!Validation.ValidId(attackId)||revision<2||rpBefore<0||rpBefore>4||rpPaid<0||rpPaid>2||rpPaid>rpBefore)
                throw new ArgumentException("Invalid source Smite election/payment.");
            CommandId=commandId;Revision=revision;AttackId=attackId;RpBefore=rpBefore;RpPaid=rpPaid;
        }
    }
    /// <summary>Two components of ONE hit. The bounded binding spends generic DR once,
    /// weapon first, then applies each type's defense; actual life counters supply the copy basis.</summary>
    public sealed class SourceSmiteDamageRecord
    {
        public int RpPaid { get; }
        public bool Critical { get; }
        public IReadOnlyList<int> Dice { get; }
        public int DieSides=>RpPaid==1?6:8;
        public int BaseDiceCount=>RpPaid==1?1:2;
        public uint RandomBefore { get; }
        public uint RandomAfter { get; }
        public long WordsConsumed { get; }
        public TypedDamageRecord WeaponDefense { get; }
        public TypedDamageRecord RadiantDefense { get; }
        public long GenericFlatReduction { get; }
        public long WeaponTypeFlatReduction { get; }
        public long RadiantTypeFlatReduction { get; }
        public long WeaponFlatReduction=>WeaponDefense.Raw-WeaponDefense.AfterFlatReduction;
        public long RadiantFlatReduction=>RadiantDefense.Raw-RadiantDefense.AfterFlatReduction;
        public long GenericRemainingAfterWeapon=>GenericFlatReduction-Math.Min(GenericFlatReduction,WeaponFlatReduction);
        public long GenericRemainingAfterRadiant=>GenericRemainingAfterWeapon-Math.Min(GenericRemainingAfterWeapon,RadiantFlatReduction);
        public long CombinedEffective=>checked(WeaponDefense.Effective+RadiantDefense.Effective);
        public long HpBefore { get; }
        public long TemporaryHpBefore { get; }
        public long TemporaryAbsorbed { get; }
        public long NormalHpLost { get; }
        public bool Settled=>TemporaryAbsorbed>=0;
        public long ActualDamage=>Settled?checked(TemporaryAbsorbed+NormalHpLost):0;
        public long WeaponTemporaryHpAbsorbed=>Settled?Math.Min(WeaponDefense.Effective,TemporaryAbsorbed):0;
        public long RadiantTemporaryHpAbsorbed=>Settled?Math.Min(RadiantDefense.Effective,TemporaryAbsorbed-WeaponTemporaryHpAbsorbed):0;
        public long WeaponHpLost=>Settled?Math.Min(WeaponDefense.Effective-WeaponTemporaryHpAbsorbed,NormalHpLost):0;
        public long RadiantHpLost=>Settled?Math.Min(RadiantDefense.Effective-RadiantTemporaryHpAbsorbed,NormalHpLost-WeaponHpLost):0;
        public long ActualRadiantDamage=>Settled?Math.Min(RadiantDefense.Effective,ActualDamage-Math.Min(WeaponDefense.Effective,ActualDamage)):0;
        public int HealingBudget=>Settled?(int)Math.Min(3,ActualRadiantDamage/2):0;
        public SourceSmiteDamageRecord(int rpPaid,bool critical,IEnumerable<int> dice,uint randomBefore,uint randomAfter,long words,
            TypedDamageRecord weaponDefense,TypedDamageRecord radiantDefense,long genericFlatReduction,long weaponTypeFlatReduction,
            long radiantTypeFlatReduction,long hpBefore,long temporaryHpBefore,long temporaryAbsorbed=-1,long normalHpLost=-1)
        {
            var rows=dice?.ToArray();
            if(rpPaid<1||rpPaid>2||rows==null||rows.Length!=(rpPaid==1?1:2)*(critical?2:1)
                ||rows.Any(x=>x<1||x>(rpPaid==1?6:8))||randomBefore==0||randomAfter==0||words<1
                ||weaponDefense==null||radiantDefense==null||weaponDefense.DamageType=="radiant"||radiantDefense.DamageType!="radiant"
                ||weaponDefense.EventId!=radiantDefense.EventId||weaponDefense.TargetId!=radiantDefense.TargetId
                ||weaponDefense.Revision!=radiantDefense.Revision||weaponDefense.At!=radiantDefense.At
                ||weaponDefense.SuccessfulSaveHalf||radiantDefense.SuccessfulSaveHalf||radiantDefense.Raw!=rows.Sum(x=>(long)x)
                ||genericFlatReduction<0||weaponTypeFlatReduction<0||radiantTypeFlatReduction<0||hpBefore<0||temporaryHpBefore<0
                ||temporaryAbsorbed< -1||normalHpLost< -1||(temporaryAbsorbed<0)!=(normalHpLost<0)
                ||temporaryAbsorbed>temporaryHpBefore||normalHpLost>hpBefore
                ||weaponDefense.Effective>long.MaxValue-radiantDefense.Effective
                ||temporaryAbsorbed>=0&&(temporaryAbsorbed>long.MaxValue-normalHpLost||temporaryAbsorbed+normalHpLost>weaponDefense.Effective+radiantDefense.Effective))
                throw new ArgumentException("Invalid compound source Smite damage.");
            long weaponReduction=Math.Min(weaponDefense.Raw,Math.Max(genericFlatReduction,weaponTypeFlatReduction));
            long remaining=genericFlatReduction-Math.Min(genericFlatReduction,weaponReduction);
            long radiantReduction=Math.Min(radiantDefense.Raw,Math.Max(remaining,radiantTypeFlatReduction));
            if(weaponDefense.AfterFlatReduction!=weaponDefense.Raw-weaponReduction||radiantDefense.AfterFlatReduction!=radiantDefense.Raw-radiantReduction)
                throw new ArgumentException("Smite component flat reduction differs from its single-use allocation.");
            uint random=randomBefore;long consumed=0;
            foreach(int natural in rows){var draw=DiceStream.Draw(random,rpPaid==1?6:8);if(draw.Value+1!=natural)throw new ArgumentException("Smite dice differ from their retained stream.");random=draw.NextState;consumed=checked(consumed+draw.WordsConsumed);}
            if(random!=randomAfter||consumed!=words)throw new ArgumentException("Smite RNG boundary mismatch.");
            RpPaid=rpPaid;Critical=critical;Dice=Array.AsReadOnly(rows);RandomBefore=randomBefore;RandomAfter=randomAfter;WordsConsumed=words;
            WeaponDefense=weaponDefense;RadiantDefense=radiantDefense;GenericFlatReduction=genericFlatReduction;
            WeaponTypeFlatReduction=weaponTypeFlatReduction;RadiantTypeFlatReduction=radiantTypeFlatReduction;
            HpBefore=hpBefore;TemporaryHpBefore=temporaryHpBefore;TemporaryAbsorbed=temporaryAbsorbed;NormalHpLost=normalHpLost;
        }
        public SourceSmiteDamageRecord WithSettlement(long temporaryAbsorbed,long normalHpLost)
            =>new SourceSmiteDamageRecord(RpPaid,Critical,Dice,RandomBefore,RandomAfter,WordsConsumed,WeaponDefense,RadiantDefense,
                GenericFlatReduction,WeaponTypeFlatReduction,RadiantTypeFlatReduction,HpBefore,TemporaryHpBefore,temporaryAbsorbed,normalHpLost);
        private static bool Same(TypedDamageRecord a,TypedDamageRecord b)=>a.EventId==b.EventId&&a.Revision==b.Revision&&a.At==b.At&&a.TargetId==b.TargetId
            &&a.DamageType==b.DamageType&&a.Raw==b.Raw&&a.AfterFlatReduction==b.AfterFlatReduction&&a.SuccessfulSaveHalf==b.SuccessfulSaveHalf
            &&a.InnateResistanceSource==b.InnateResistanceSource&&a.ImmunitySource==b.ImmunitySource&&a.Petrified==b.Petrified
            &&a.ConditionOperationCount==b.ConditionOperationCount&&a.PetrifiedApplicationIds.SequenceEqual(b.PetrifiedApplicationIds)
            &&a.ConditionPolicyId==b.ConditionPolicyId&&a.ConditionOrigin.Equals(b.ConditionOrigin)&&a.ConditionEvaluation.Equals(b.ConditionEvaluation);
        public bool SameAs(SourceSmiteDamageRecord x)=>x!=null&&RpPaid==x.RpPaid&&Critical==x.Critical&&Dice.SequenceEqual(x.Dice)
            &&RandomBefore==x.RandomBefore&&RandomAfter==x.RandomAfter&&WordsConsumed==x.WordsConsumed
            &&Same(WeaponDefense,x.WeaponDefense)&&Same(RadiantDefense,x.RadiantDefense)&&GenericFlatReduction==x.GenericFlatReduction
            &&WeaponTypeFlatReduction==x.WeaponTypeFlatReduction&&RadiantTypeFlatReduction==x.RadiantTypeFlatReduction
            &&HpBefore==x.HpBefore&&TemporaryHpBefore==x.TemporaryHpBefore&&TemporaryAbsorbed==x.TemporaryAbsorbed&&NormalHpLost==x.NormalHpLost;
    }
    public sealed class SourceSmiteHealingRecord
    {
        public string CommandId { get; }
        public long Revision { get; }
        public string AttackId { get; }
        public RuleTime At { get; }
        public SmiteHealingRequest Choice { get; }
        public IReadOnlyList<InvocationHealingRecord> Recipients { get; }
        public bool NoLegalRecipients { get; }
        public SourceSmiteHealingRecord(string commandId,long revision,string attackId,RuleTime at,SmiteHealingRequest choice,
            IEnumerable<InvocationHealingRecord> recipients,bool noLegalRecipients=false)
        {
            var rows=recipients?.ToArray();
            if(!Validation.ValidId(commandId)||!Validation.ValidId(attackId)||revision<2||at<default(RuleTime)||choice==null||rows==null
                ||rows.Any(x=>x==null)||!rows.Select(x=>x.TargetId).SequenceEqual(choice.Allocations.Select(x=>x.TargetId))
                ||rows.Where((x,i)=>x.Potential>choice.Allocations[i].Points).Any()
                ||(noLegalRecipients?choice.Allocations.Count!=0:choice.Allocations.Count==0))
                throw new ArgumentException("Invalid source Smite healing completion.");
            CommandId=commandId;Revision=revision;AttackId=attackId;At=at;Choice=choice;Recipients=Array.AsReadOnly(rows);NoLegalRecipients=noLegalRecipients;
        }
    }
    public sealed class SourceSmiteRecord
    {
        public string OwnerId { get; }
        public string SourceBindingId { get; }
        public string SourceRevision { get; }
        public IReadOnlyList<SourceSmiteOfferRecord> Offers { get; }
        public IReadOnlyList<SourceSmiteElectionRecord> Elections { get; }
        public IReadOnlyList<SourceSmiteHealingRecord> Healing { get; }
        public SourceSmiteOfferRecord PendingHit=>Offers.SingleOrDefault(x=>!Elections.Any(y=>y.AttackId==x.AttackId));
        public SourceSmiteRecord(string ownerId,string sourceBindingId,string sourceRevision,IEnumerable<SourceSmiteOfferRecord> offers=null,
            IEnumerable<SourceSmiteElectionRecord> elections=null,IEnumerable<SourceSmiteHealingRecord> healing=null)
            : this(null,ownerId,sourceBindingId,sourceRevision,offers,elections,healing) { }
        public SourceSmiteRecord(Snapshot scope,string ownerId,string sourceBindingId,string sourceRevision,IEnumerable<SourceSmiteOfferRecord> offers=null,
            IEnumerable<SourceSmiteElectionRecord> elections=null,IEnumerable<SourceSmiteHealingRecord> healing=null)
        {
            var a=(offers??Array.Empty<SourceSmiteOfferRecord>()).ToArray();var b=(elections??Array.Empty<SourceSmiteElectionRecord>()).ToArray();
            var c=(healing??Array.Empty<SourceSmiteHealingRecord>()).ToArray();
            if(!Validation.ValidId(ownerId)||!Validation.ValidId(sourceBindingId)||!CreatureActorRecord.Hex(sourceRevision,40)
                ||a.Length>CampfireSmiteProfile.MaxOffers&&!CampfireContinuationProfile.IsHeader(scope)||a.Any(x=>x==null||x.ActorId!=ownerId)||b.Length>a.Length||b.Any(x=>x==null)
                ||c.Length>b.Length||c.Any(x=>x==null)||a.Select(x=>x.AttackId).Distinct(StringComparer.Ordinal).Count()!=a.Length
                ||a.Select(x=>x.CommandId).Distinct(StringComparer.Ordinal).Count()!=a.Length||b.Select(x=>x.AttackId).Distinct(StringComparer.Ordinal).Count()!=b.Length
                ||b.Select(x=>x.CommandId).Distinct(StringComparer.Ordinal).Count()!=b.Length||c.Select(x=>x.AttackId).Distinct(StringComparer.Ordinal).Count()!=c.Length
                ||a.Skip(1).Where((x,i)=>x.Revision<=a[i].Revision).Any()||b.Skip(1).Where((x,i)=>x.Revision<=b[i].Revision).Any()
                ||c.Skip(1).Where((x,i)=>x.Revision<=c[i].Revision).Any()||b.Any(x=>!a.Any(y=>y.AttackId==x.AttackId&&y.Revision<x.Revision))
                ||c.Any(x=>!b.Any(y=>y.AttackId==x.AttackId&&!y.Declined&&y.Revision<=x.Revision))
                ||a.Count(x=>!b.Any(y=>y.AttackId==x.AttackId))>1)throw new ArgumentException("Invalid source Smite envelope.");
            OwnerId=ownerId;SourceBindingId=sourceBindingId;SourceRevision=sourceRevision;Offers=Array.AsReadOnly(a);Elections=Array.AsReadOnly(b);Healing=Array.AsReadOnly(c);
        }
        public SourceSmiteRecord WithOffers(IEnumerable<SourceSmiteOfferRecord> values,Snapshot scope=null)=>new SourceSmiteRecord(scope,OwnerId,SourceBindingId,SourceRevision,values,Elections,Healing);
        public SourceSmiteRecord WithElections(IEnumerable<SourceSmiteElectionRecord> values,Snapshot scope=null)=>new SourceSmiteRecord(scope,OwnerId,SourceBindingId,SourceRevision,Offers,values,Healing);
        public SourceSmiteRecord WithHealing(IEnumerable<SourceSmiteHealingRecord> values,Snapshot scope=null)=>new SourceSmiteRecord(scope,OwnerId,SourceBindingId,SourceRevision,Offers,Elections,values);
    }
}
