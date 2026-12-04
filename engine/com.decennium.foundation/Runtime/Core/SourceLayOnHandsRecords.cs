using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation
{
    public enum LayOnHandsMode { Heal, CurePoisoned, DiseaseSave }
    /// <summary>Actual elected use and points, never a healing outcome or authority claim.
    /// DiseaseSave is expressible but unavailable until a real disease/save producer is admitted.</summary>
    public sealed class LayOnHandsRequest
    {
        public LayOnHandsMode Mode { get; }
        public int Points { get; }
        public LayOnHandsRequest(LayOnHandsMode mode,int points)
        {
            if(!Enum.IsDefined(typeof(LayOnHandsMode),mode)||(mode==LayOnHandsMode.Heal?points<1||points>4:points!=5))
                throw new ArgumentException("Lay on Hands requires one to four healing points or exactly five alternate-use points.");
            Mode=mode;Points=points;
        }
        internal string Fingerprint=>((int)Mode).ToString(CultureInfo.InvariantCulture)+"|"+Points.ToString(CultureInfo.InvariantCulture);
    }
    public sealed class SourceLayOnHandsUse
    {
        public string CommandId { get; }
        public long Revision { get; }
        public string ActorId { get; }
        public string SourceBindingId { get; }
        public string SourceRevision { get; }
        public string SourceId=>CampfireLayOnHandsProfile.FeatureId;
        public string CalendarId { get; }
        public int TurnOrdinal { get; }
        public RuleTime At { get; }
        public string TargetId { get; }
        public LayOnHandsRequest Choice { get; }
        public LayOnHandsMode Mode=>Choice.Mode;
        public int PointsPaid=>Choice.Points;
        public int ActionPaid=>1;
        public int PoolBefore { get; }
        public int PoolAfter=>PoolBefore-PointsPaid;
        public long HpBefore { get; }
        public long RequestedHealing=>Mode==LayOnHandsMode.Heal?PointsPaid:0;
        public long Potential { get; }
        public long HpAfter { get; }
        public long ActualGain=>HpAfter-HpBefore;
        public uint RandomState { get; }
        public uint RandomBefore=>RandomState;
        public uint RandomAfter=>RandomState;
        public long WordsConsumed=>0;
        public ConditionStamp CureAt { get; }
        public string CureOperationId { get; }
        public IReadOnlyList<string> EndedApplicationIds { get; }
        public SourceLayOnHandsUse(string commandId,long revision,string actorId,string sourceBindingId,string sourceRevision,
            string calendarId,int turnOrdinal,RuleTime at,string targetId,LayOnHandsRequest choice,int poolBefore,
            long hpBefore,long potential,long hpAfter,uint randomState,ConditionStamp cureAt,string cureOperationId="",IEnumerable<string> endedApplicationIds=null)
        {
            var ended=(endedApplicationIds??Array.Empty<string>()).ToArray();
            if(new[]{commandId,actorId,sourceBindingId,calendarId,targetId}.Any(x=>!Validation.ValidId(x))||!CreatureActorRecord.Hex(sourceRevision,40)
                ||revision<1||turnOrdinal<0||at<default(RuleTime)||choice==null||choice.Mode==LayOnHandsMode.DiseaseSave
                ||poolBefore<choice.Points||poolBefore>20||hpBefore<0||potential<0||hpAfter<hpBefore||hpAfter-hpBefore>potential||randomState==0
                ||(choice.Mode==LayOnHandsMode.Heal?potential>choice.Points:potential!=0||hpAfter!=hpBefore)
                ||cureAt.Time!=at||cureOperationId==null||ended.Length>ConditionJournal.MaxOperations
                ||ended.Any(x=>!Validation.ValidId(x))||ended.Distinct(StringComparer.Ordinal).Count()!=ended.Length
                ||!ended.SequenceEqual(ended.OrderBy(x=>x,StringComparer.Ordinal))
                ||choice.Mode==LayOnHandsMode.Heal&&(cureOperationId!=""||ended.Length!=0)
                ||(ended.Length==0?cureOperationId!="":cureOperationId!=commandId+".hands.cure"))
                throw new ArgumentException("Invalid source Lay on Hands payment or settlement.");
            CommandId=commandId;Revision=revision;ActorId=actorId;SourceBindingId=sourceBindingId;SourceRevision=sourceRevision;
            CalendarId=calendarId;TurnOrdinal=turnOrdinal;At=at;TargetId=targetId;Choice=choice;PoolBefore=poolBefore;
            HpBefore=hpBefore;Potential=potential;HpAfter=hpAfter;RandomState=randomState;CureAt=cureAt;CureOperationId=cureOperationId;
            EndedApplicationIds=Array.AsReadOnly(ended);
        }
        public SourceLayOnHandsUse WithCure(string operation,IEnumerable<string> ended)
            =>new SourceLayOnHandsUse(CommandId,Revision,ActorId,SourceBindingId,SourceRevision,CalendarId,TurnOrdinal,At,TargetId,Choice,
                PoolBefore,HpBefore,Potential,HpAfter,RandomState,CureAt,operation,ended);
    }
    public sealed class SourceLayOnHandsRecord
    {
        public string OwnerId { get; }
        public string SourceBindingId { get; }
        public string SourceRevision { get; }
        public IReadOnlyList<SourceLayOnHandsUse> Uses { get; }
        public SourceLayOnHandsRecord(string ownerId,string sourceBindingId,string sourceRevision,IEnumerable<SourceLayOnHandsUse> uses=null)
        {
            var rows=(uses??Array.Empty<SourceLayOnHandsUse>()).ToArray();
            if(!Validation.ValidId(ownerId)||!Validation.ValidId(sourceBindingId)||!CreatureActorRecord.Hex(sourceRevision,40)
                ||rows.Length>CampfireLayOnHandsProfile.MaxUses||rows.Any(x=>x==null||x.ActorId!=ownerId||x.SourceBindingId!=sourceBindingId||x.SourceRevision!=sourceRevision)
                ||rows.Select(x=>x.CommandId).Distinct(StringComparer.Ordinal).Count()!=rows.Length
                ||rows.Skip(1).Where((x,i)=>x.Revision<=rows[i].Revision).Any())throw new ArgumentException("Invalid source Lay on Hands envelope.");
            OwnerId=ownerId;SourceBindingId=sourceBindingId;SourceRevision=sourceRevision;Uses=Array.AsReadOnly(rows);
        }
        public SourceLayOnHandsRecord WithUses(IEnumerable<SourceLayOnHandsUse> uses)=>new SourceLayOnHandsRecord(OwnerId,SourceBindingId,SourceRevision,uses);
    }
}
