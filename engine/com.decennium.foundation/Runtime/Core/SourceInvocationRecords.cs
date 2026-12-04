using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation
{
    /// <summary>One actual source-built Invocation. The shared roll and payment are not Rites;
    /// recipient rows retain the base recovery before the independent cure and Mercy.</summary>
    public sealed class SourceDivineInvocationUse
    {
        public string CommandId { get; }
        public long Revision { get; }
        public string ActorId { get; }
        public string SourceBindingId { get; }
        public string SourceRevision { get; }
        public string SourceId=>BishopProfile.Invocation;
        public string CalendarId { get; }
        public int TurnOrdinal { get; }
        public RuleTime At { get; }
        public DivineInvocationRequest Choice { get; }
        public int ActionPaid=>1;
        public bool MagicalActivity=>true;
        public int RpBefore { get; }
        public int RpPaid=>3;
        public int RpAfter=>RpBefore-RpPaid;
        public int ConvictionBefore { get; }
        public int ConvictionPaid=>2;
        public int ConvictionAfter=>ConvictionBefore-ConvictionPaid;
        public int DissonanceBefore { get; }
        public int DissonanceAfter=>Math.Max(0,DissonanceBefore-1);
        public int ActualVent=>DissonanceBefore-DissonanceAfter;
        public int Die { get; }
        public int Modifier { get; }
        public long RequestedHealing=>(long)Die+Modifier;
        public uint RandomBefore { get; }
        public uint RandomAfter { get; }
        public long WordsConsumed { get; }
        public IReadOnlyList<InvocationHealingRecord> Recipients { get; }
        public ConditionStamp CureAt { get; }
        public string CureOperationId { get; }
        public IReadOnlyList<string> EndedApplicationIds { get; }
        public SourceDivineInvocationUse(string commandId,long revision,string actorId,string sourceBindingId,string sourceRevision,
            string calendarId,int turnOrdinal,RuleTime at,DivineInvocationRequest choice,int rpBefore,int convictionBefore,
            int dissonanceBefore,int die,int modifier,uint randomBefore,uint randomAfter,long wordsConsumed,
            IEnumerable<InvocationHealingRecord> recipients,ConditionStamp cureAt,string cureOperationId="",IEnumerable<string> endedApplicationIds=null)
        {
            var rows=recipients?.ToArray();var ended=(endedApplicationIds??Array.Empty<string>()).ToArray();
            if(new[]{commandId,actorId,sourceBindingId,calendarId}.Any(x=>!Validation.ValidId(x))||!CreatureActorRecord.Hex(sourceRevision,40)
                ||revision<1||turnOrdinal<0||at<default(RuleTime)||choice==null||rpBefore<3||rpBefore>1000
                ||convictionBefore<2||convictionBefore>5||dissonanceBefore<0||die<1||die>8||modifier<0||modifier>30
                ||randomBefore==0||randomAfter==0||wordsConsumed<1||rows==null||rows.Any(x=>x==null||x.Potential>die+(long)modifier)
                ||!rows.Select(x=>x.TargetId).SequenceEqual(choice.TargetIds)||cureAt.Time!=at||cureOperationId==null
                ||ended.Length>ConditionJournal.MaxOperations||ended.Any(x=>!Validation.ValidId(x))
                ||ended.Distinct(StringComparer.Ordinal).Count()!=ended.Length||!ended.SequenceEqual(ended.OrderBy(x=>x,StringComparer.Ordinal))
                ||(ended.Length==0?cureOperationId!="":choice.CurePreference==RadianceCurePreference.None||cureOperationId!=commandId+".invocation.cure"))
                throw new ArgumentException("Invalid source Invocation history.");
            var draw=DiceStream.Draw(randomBefore,8);
            if(draw.Value+1!=die||draw.NextState!=randomAfter||draw.WordsConsumed!=wordsConsumed)
                throw new ArgumentException("Source Invocation shared draw differs from its RNG provenance.");
            CommandId=commandId;Revision=revision;ActorId=actorId;SourceBindingId=sourceBindingId;SourceRevision=sourceRevision;
            CalendarId=calendarId;TurnOrdinal=turnOrdinal;At=at;Choice=choice;RpBefore=rpBefore;ConvictionBefore=convictionBefore;
            DissonanceBefore=dissonanceBefore;Die=die;Modifier=modifier;RandomBefore=randomBefore;RandomAfter=randomAfter;WordsConsumed=wordsConsumed;
            Recipients=Array.AsReadOnly(rows);CureAt=cureAt;CureOperationId=cureOperationId;EndedApplicationIds=Array.AsReadOnly(ended);
        }
        public SourceDivineInvocationUse WithCure(string operation,IEnumerable<string> ended)
            =>new SourceDivineInvocationUse(CommandId,Revision,ActorId,SourceBindingId,SourceRevision,CalendarId,TurnOrdinal,At,Choice,
                RpBefore,ConvictionBefore,DissonanceBefore,Die,Modifier,RandomBefore,RandomAfter,WordsConsumed,Recipients,CureAt,operation,ended);
    }

    /// <summary>Explicit source-owned zero-strain genesis and subsequent paid Invocation history.
    /// It grants no ordinary casting capability or synthetic positive Dissonance producer.</summary>
    public sealed class SourceInvocationRecord
    {
        public string OwnerId { get; }
        public string SourceBindingId { get; }
        public string SourceRevision { get; }
        public long GenesisRevision=>0;
        public int InitialDissonance=>0;
        public int Dissonance=>Uses.Count==0?InitialDissonance:Uses[Uses.Count-1].DissonanceAfter;
        public IReadOnlyList<SourceDivineInvocationUse> Uses { get; }
        public SourceInvocationRecord(string ownerId,string sourceBindingId,string sourceRevision,IEnumerable<SourceDivineInvocationUse> uses=null)
        {
            var rows=(uses??Array.Empty<SourceDivineInvocationUse>()).ToArray();
            if(!Validation.ValidId(ownerId)||!Validation.ValidId(sourceBindingId)||!CreatureActorRecord.Hex(sourceRevision,40)
                ||rows.Length>CampfireInvocationProfile.MaxUses||rows.Any(x=>x==null||x.ActorId!=ownerId||x.SourceBindingId!=sourceBindingId||x.SourceRevision!=sourceRevision)
                ||rows.Select(x=>x.CommandId).Distinct(StringComparer.Ordinal).Count()!=rows.Length
                ||rows.Skip(1).Where((x,i)=>x.Revision<=rows[i].Revision).Any())
                throw new ArgumentException("Invalid source Invocation envelope.");
            OwnerId=ownerId;SourceBindingId=sourceBindingId;SourceRevision=sourceRevision;Uses=Array.AsReadOnly(rows);
        }
        public SourceInvocationRecord WithUses(IEnumerable<SourceDivineInvocationUse> uses)
            =>new SourceInvocationRecord(OwnerId,SourceBindingId,SourceRevision,uses);
    }
}
