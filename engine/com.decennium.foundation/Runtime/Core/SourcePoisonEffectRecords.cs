using System;
using System.Linq;

namespace Decennium.Foundation
{
    public enum SourcePoisonAttemptStatus { Pending, Missed, TargetDead, Saved, Failed }
    public sealed class SourcePoisonAttackAttempt
    {
        public string Id=>AttackId;
        public string AttackId { get; }
        public string CommandId { get; }
        public long Revision { get; }
        public string CoatingId { get; }
        public string DoseId { get; }
        public string SourceOwnerId { get; }
        public string WielderId { get; }
        public string TargetId { get; }
        public string WeaponId { get; }
        public RuleTime At { get; }
        public int AttemptsBefore { get; }
        public bool Hit { get; }
        public bool Critical { get; }
        public SourcePoisonAttemptStatus Status { get; }
        public string ResolutionCommandId { get; }
        public long ResolvedRevision { get; }
        public string SaveId { get; }
        public SourcePoisonAttackAttempt(string attackId,string commandId,long revision,string coatingId,string doseId,
            string sourceOwnerId,string wielderId,string targetId,string weaponId,RuleTime at,int attemptsBefore,bool hit,bool critical,
            SourcePoisonAttemptStatus status=SourcePoisonAttemptStatus.Pending,string resolutionCommandId="",long resolvedRevision=0,string saveId="")
        {
            if(new[]{attackId,commandId,coatingId,doseId,sourceOwnerId,wielderId,targetId,weaponId}.Any(x=>!Validation.ValidId(x))
                ||revision<1||at<default(RuleTime)||attemptsBefore<1||attemptsBefore>2||critical&&!hit
                ||!Enum.IsDefined(typeof(SourcePoisonAttemptStatus),status)||saveId==null
                ||status==SourcePoisonAttemptStatus.Pending&&(resolutionCommandId!=""||resolvedRevision!=0||saveId!="")
                ||status!=SourcePoisonAttemptStatus.Pending&&(!Validation.ValidId(resolutionCommandId)||resolvedRevision<revision)
                ||(status==SourcePoisonAttemptStatus.Saved||status==SourcePoisonAttemptStatus.Failed)!=Validation.ValidId(saveId)
                ||status==SourcePoisonAttemptStatus.Missed&&hit||status!=SourcePoisonAttemptStatus.Pending&&status!=SourcePoisonAttemptStatus.Missed&&!hit)
                throw new ArgumentException("Invalid actual coated attack continuation.");
            AttackId=attackId;CommandId=commandId;Revision=revision;CoatingId=coatingId;DoseId=doseId;SourceOwnerId=sourceOwnerId;
            WielderId=wielderId;TargetId=targetId;WeaponId=weaponId;At=at;AttemptsBefore=attemptsBefore;Hit=hit;Critical=critical;
            Status=status;ResolutionCommandId=resolutionCommandId;ResolvedRevision=resolvedRevision;SaveId=saveId;
        }
        public SourcePoisonAttackAttempt WithResolution(SourcePoisonAttemptStatus status,string commandId,long revision,string saveId="")
            =>new SourcePoisonAttackAttempt(AttackId,CommandId,Revision,CoatingId,DoseId,SourceOwnerId,WielderId,TargetId,WeaponId,At,AttemptsBefore,Hit,Critical,status,commandId,revision,saveId);
    }
    public sealed class SourcePoisonSaveRecord
    {
        public string Id { get; }
        public string AttackId { get; }
        public string SettlementCommandId { get; }
        public long Revision { get; }
        public RuleTime At { get; }
        public string OwnerId { get; }
        public string TargetId { get; }
        public string RecipeId { get; }
        public int Dc { get; }
        public int ConstitutionModifier { get; }
        public int ProficiencyBonus { get; }
        public int Wounds { get; }
        public int StrainModifier { get; }
        public int VenombiteModifier { get; }
        public int OtherTemporaryBonus { get; }
        public bool RawAdvantage { get; }
        public bool RawDisadvantage { get; }
        public int First { get; }
        public int Second { get; }
        public int Selected { get; }
        public SourceAuraOfFaithQualification Aura { get; }
        public int Modifier=>checked(ConstitutionModifier+ProficiencyBonus-Wounds+StrainModifier+VenombiteModifier+Math.Max(OtherTemporaryBonus,Aura.Bonus));
        public long Total=>AutomaticFailure?0:(long)Selected+Modifier;
        public bool Success=>!AutomaticFailure&&Total>=Dc;
        public bool AutomaticFailure { get; }
        public uint RandomBefore { get; }
        public uint RandomAfter { get; }
        public long WordsConsumed { get; }
        public SourcePoisonSaveRecord(string id,string attackId,string settlementCommandId,long revision,RuleTime at,string ownerId,
            string targetId,string recipeId,int dc,int constitutionModifier,int proficiencyBonus,int wounds,int strainModifier,
            int venombiteModifier,int otherTemporaryBonus,bool rawAdvantage,bool rawDisadvantage,int first,int second,int selected,
            SourceAuraOfFaithQualification aura,uint randomBefore,uint randomAfter,long wordsConsumed,bool automaticFailure=false)
        {
            if(new[]{id,attackId,settlementCommandId,ownerId,targetId,recipeId}.Any(x=>!Validation.ValidId(x))||revision<1||at<default(RuleTime)
                ||!CampfirePoisonProfile.IsPreparedRecipe(recipeId)||dc<1||dc>100||constitutionModifier< -10||constitutionModifier>20
                ||proficiencyBonus<0||proficiencyBonus>20||wounds<0||wounds>4||strainModifier< -20||strainModifier>0
                ||venombiteModifier< -1||venombiteModifier>0||otherTemporaryBonus<0||otherTemporaryBonus>100||aura==null||aura.TargetId!=targetId
                ||randomBefore==0||randomAfter==0||wordsConsumed<0||automaticFailure&&(first!=0||second!=0||selected!=0||wordsConsumed!=0||randomBefore!=randomAfter))
                throw new ArgumentException("Invalid source poison CON save.");
            if(!automaticFailure) {
                uint random=randomBefore;var one=DiceStream.Draw(random,20);random=one.NextState;long words=one.WordsConsumed;
                int expectedSecond=0,expected=one.Value+1;
                if(rawAdvantage!=rawDisadvantage){var two=DiceStream.Draw(random,20);random=two.NextState;words=checked(words+two.WordsConsumed);expectedSecond=two.Value+1;expected=rawAdvantage?Math.Max(expected,expectedSecond):Math.Min(expected,expectedSecond);}
                if(first!=one.Value+1||second!=expectedSecond||selected!=expected||random!=randomAfter||words!=wordsConsumed)
                    throw new ArgumentException("Poison save full d20 selection differs from retained RNG.");
            }
            Id=id;AttackId=attackId;SettlementCommandId=settlementCommandId;Revision=revision;At=at;OwnerId=ownerId;TargetId=targetId;RecipeId=recipeId;
            Dc=dc;ConstitutionModifier=constitutionModifier;ProficiencyBonus=proficiencyBonus;Wounds=wounds;StrainModifier=strainModifier;
            VenombiteModifier=venombiteModifier;OtherTemporaryBonus=otherTemporaryBonus;RawAdvantage=rawAdvantage;RawDisadvantage=rawDisadvantage;
            First=first;Second=second;Selected=selected;Aura=aura;RandomBefore=randomBefore;RandomAfter=randomAfter;WordsConsumed=wordsConsumed;AutomaticFailure=automaticFailure;_=Modifier;
        }
    }
    public sealed class SourcePoisonApplicationRecord
    {
        public string Id { get; }
        public string SaveId { get; }
        public long Revision { get; }
        public RuleTime At { get; }
        public string OwnerId { get; }
        public string TargetId { get; }
        public string RecipeId { get; }
        public string CalendarId { get; }
        public int NextTargetTurn { get; }
        public RuleTime NormalExpiresAt { get; }
        public RuleTime? CriticalExpiresAt { get; }
        public string NormalComponentId { get; }
        public string CriticalComponentId { get; }
        public bool CapacityPrevented { get; }
        public string NormalPrevention { get; }
        public string CriticalPrevention { get; }
        public SourcePoisonApplicationRecord(string id,string saveId,long revision,RuleTime at,string ownerId,string targetId,
            string recipeId,string calendarId,int nextTargetTurn,RuleTime normalExpiresAt,RuleTime? criticalExpiresAt,
            string normalComponentId,string criticalComponentId,bool capacityPrevented,string normalPrevention="",string criticalPrevention="")
        {
            if(new[]{id,saveId,ownerId,targetId,recipeId,calendarId}.Any(x=>!Validation.ValidId(x))||revision<1||at<default(RuleTime)
                ||!CampfirePoisonProfile.IsPreparedRecipe(recipeId)||nextTargetTurn<0||normalExpiresAt<=at||criticalExpiresAt<=at
                ||new[]{normalComponentId,criticalComponentId,normalPrevention,criticalPrevention}.Any(x=>x==null||x!=""&&!Validation.ValidId(x))
                ||normalComponentId==""&&normalPrevention==""||normalComponentId!=""&&normalPrevention!=""
                ||criticalComponentId!=""&&(!criticalExpiresAt.HasValue||criticalPrevention!="")
                ||capacityPrevented&&(normalComponentId!=""||criticalComponentId!=""))
                throw new ArgumentException("Invalid source recipe component outcome.");
            Id=id;SaveId=saveId;Revision=revision;At=at;OwnerId=ownerId;TargetId=targetId;RecipeId=recipeId;CalendarId=calendarId;
            NextTargetTurn=nextTargetTurn;NormalExpiresAt=normalExpiresAt;CriticalExpiresAt=criticalExpiresAt;NormalComponentId=normalComponentId;
            CriticalComponentId=criticalComponentId;CapacityPrevented=capacityPrevented;NormalPrevention=normalPrevention;CriticalPrevention=criticalPrevention;
        }
    }
    public enum SourcePoisonComponentKind { Normal, Critical }
    public sealed class SourcePoisonConsumptionRecord
    {
        public string Id { get; }
        public string ApplicationId { get; }
        public SourcePoisonComponentKind Component { get; }
        public string CauseId { get; }
        public long Revision { get; }
        public RuleTime At { get; }
        public SourcePoisonConsumptionRecord(string id,string applicationId,SourcePoisonComponentKind component,string causeId,long revision,RuleTime at)
        {
            if(new[]{id,applicationId,causeId}.Any(x=>!Validation.ValidId(x))||!Enum.IsDefined(typeof(SourcePoisonComponentKind),component)||revision<1||at<default(RuleTime))
                throw new ArgumentException("Invalid actual one-use poison component consumption.");
            Id=id;ApplicationId=applicationId;Component=component;CauseId=causeId;Revision=revision;At=at;
        }
    }
    public sealed class SourcePoisonCriticalHealingRecord
    {
        public string Id { get; }
        public string AttackId { get; }
        public string DoseId { get; }
        public string SettlementCommandId { get; }
        public long Revision { get; }
        public RuleTime At { get; }
        public string ActorId { get; }
        public int Natural { get; }
        public long RawPotential=>Natural;
        public long HpBefore { get; }
        public long EffectiveMax { get; }
        public long Potential { get; }
        public long HpAfter { get; }
        public long ActualGain=>HpAfter-HpBefore;
        public uint RandomBefore { get; }
        public uint RandomAfter { get; }
        public long WordsConsumed { get; }
        public SourcePoisonCriticalHealingRecord(string id,string attackId,string doseId,string settlementCommandId,long revision,RuleTime at,
            string actorId,int natural,long hpBefore,long effectiveMax,long potential,long hpAfter,uint randomBefore,uint randomAfter,long wordsConsumed)
        {
            if(new[]{id,attackId,doseId,settlementCommandId,actorId}.Any(x=>!Validation.ValidId(x))||revision<1||at<default(RuleTime)
                ||natural<1||natural>4||hpBefore<0||effectiveMax<1||hpBefore>effectiveMax||hpAfter<hpBefore||hpAfter>effectiveMax
                ||potential<0||potential>natural||hpAfter-hpBefore>potential||randomBefore==0||randomAfter==0||wordsConsumed<1)
                throw new ArgumentException("Invalid nonmagical Bloodleech recovery.");
            var die=DiceStream.Draw(randomBefore,4);if(natural!=die.Value+1||randomAfter!=die.NextState||wordsConsumed!=die.WordsConsumed)
                throw new ArgumentException("Bloodleech recovery lost its actual d4.");
            Id=id;AttackId=attackId;DoseId=doseId;SettlementCommandId=settlementCommandId;Revision=revision;At=at;ActorId=actorId;Natural=natural;
            HpBefore=hpBefore;EffectiveMax=effectiveMax;Potential=potential;HpAfter=hpAfter;RandomBefore=randomBefore;RandomAfter=randomAfter;WordsConsumed=wordsConsumed;
        }
    }
    public sealed class SourcePoisonTickRecord
    {
        public string EventId { get; }
        public string RiderId { get; }
        public long Revision { get; }
        public RuleTime At { get; }
        public TypedDamageRecord Defense { get; }
        public SourcePoisonTickRecord(string eventId,string riderId,long revision,RuleTime at,TypedDamageRecord defense)
        {
            if(!Validation.ValidId(eventId)||!Validation.ValidId(riderId)||revision<1||at<default(RuleTime)||defense==null||defense.EventId!=eventId||defense.Revision!=revision||defense.At!=at)
                throw new ArgumentException("Invalid actual Bloodleech tick defense.");
            EventId=eventId;RiderId=riderId;Revision=revision;At=at;Defense=defense;
        }
    }
}
