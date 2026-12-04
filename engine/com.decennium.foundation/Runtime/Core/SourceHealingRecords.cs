using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation
{
    public sealed class SourceRadianceUseRecord
    {
        public string RiteCommandId { get; }
        public long Revision { get; }
        public string ActorId { get; }
        public string TargetId { get; }
        public string SourceBindingId { get; }
        public string SourceId=>ClericSettlementProfile.Radiance;
        public string SourceRevision { get; }
        public string CalendarId { get; }
        public int TurnOrdinal { get; }
        public ConditionStamp At { get; }
        public long BaseHpAfter { get; }
        public long HpBefore { get; }
        public long AdditionalPotential { get; }
        public long HpAfter { get; }
        public long AdditionalGain=>HpAfter-HpBefore;
        public RadianceCurePreference CurePreference { get; }
        public string CureOperationId { get; }
        public IReadOnlyList<string> EndedApplicationIds { get; }
        public SourceRadianceUseRecord(string riteCommandId,long revision,string actorId,string targetId,string sourceBindingId,
            string sourceRevision,string calendarId,int turnOrdinal,ConditionStamp at,long baseHpAfter,long hpBefore,
            long additionalPotential,long hpAfter,RadianceCurePreference curePreference,string cureOperationId,IEnumerable<string> endedApplicationIds)
        {
            var ids=CampfireGenesisProfile.Ids(endedApplicationIds,ConditionJournal.MaxOperations);
            if(new[]{riteCommandId,actorId,targetId,sourceBindingId,calendarId}.Any(x=>!Validation.ValidId(x))
                ||!CreatureActorRecord.Hex(sourceRevision,40)||revision<1||turnOrdinal<0||at.Time<default(RuleTime)
                ||baseHpAfter<1||hpBefore<baseHpAfter||hpBefore-baseHpAfter>1||additionalPotential<0||additionalPotential>1
                ||hpAfter<hpBefore||hpAfter-hpBefore>additionalPotential||!Enum.IsDefined(typeof(RadianceCurePreference),curePreference)
                ||(ids.Count==0?cureOperationId!="":!Validation.ValidId(cureOperationId))
                ||curePreference==RadianceCurePreference.None&&ids.Count!=0)
                throw new ArgumentException("Invalid source Radiance settlement.");
            RiteCommandId=riteCommandId;Revision=revision;ActorId=actorId;TargetId=targetId;SourceBindingId=sourceBindingId;
            SourceRevision=sourceRevision;CalendarId=calendarId;TurnOrdinal=turnOrdinal;At=at;BaseHpAfter=baseHpAfter;
            HpBefore=hpBefore;AdditionalPotential=additionalPotential;HpAfter=hpAfter;CurePreference=curePreference;
            CureOperationId=cureOperationId;EndedApplicationIds=ids;
        }
    }
    public sealed class SourceAuraHealingRecord
    {
        public string RiteCommandId { get; }
        public long Revision { get; }
        public RuleTime At { get; }
        public SourceAuraOfFaithQualification Qualification { get; }
        public long BaseGain { get; }
        public long HpBefore { get; }
        public long Requested=>Qualification.Bonus;
        public long Potential { get; }
        public long HpAfter { get; }
        public long ActualGain=>HpAfter-HpBefore;
        public SourceAuraHealingRecord(string riteCommandId,long revision,RuleTime at,SourceAuraOfFaithQualification qualification,
            long baseGain,long hpBefore,long potential,long hpAfter)
        {
            if(!Validation.ValidId(riteCommandId)||revision<1||at<default(RuleTime)||qualification==null||baseGain<1
                ||hpBefore<0||potential<0||potential>qualification.Bonus||hpAfter<hpBefore||hpAfter-hpBefore>potential)
                throw new ArgumentException("Invalid source Aura healing.");
            RiteCommandId=riteCommandId;Revision=revision;At=at;Qualification=qualification;BaseGain=baseGain;
            HpBefore=hpBefore;Potential=potential;HpAfter=hpAfter;
        }
    }
}
