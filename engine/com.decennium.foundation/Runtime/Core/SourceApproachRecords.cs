using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Decennium.Foundation
{
    public enum CampfireApproachPhase { SecuredPreparation, Approach, InitiativeChoice, Combat }
    public enum SourceThreatEvidenceKind { DirectSight, KnownThreat, ExplicitWarning, SightEntryLimit }
    public enum SourceOpeningIntentStatus { Pending, Executed, Invalidated }
    public enum SourcePreparedGroundConsumer { Initiative, Search, Attack }
    public enum SourceApproachActivityStatus { Pending, Completed, Cancelled }

    /// <summary>Exact required distance for one continuation from an entry edge. It is
    /// charged only when the owning TacticalMoveRecord actually completes.</summary>
    public sealed class SourceApproachMoveContext
    {
        public RuleQuantity FromX { get; } public RuleQuantity FromY { get; } public RuleQuantity CostFeet { get; }
        public SourceApproachMoveContext(RuleQuantity fromX,RuleQuantity fromY,RuleQuantity costFeet)
        {
            if(fromX>=new RuleQuantity(CampfireApproachProfile.Width)||fromY>=new RuleQuantity(CampfireApproachProfile.Height)
                ||costFeet==default(RuleQuantity)||costFeet>new RuleQuantity(20))throw new ArgumentException("Invalid exact entry-edge continuation.");
            FromX=fromX;FromY=fromY;CostFeet=costFeet;
        }
        public bool SameAs(SourceApproachMoveContext other)=>other!=null&&FromX==other.FromX&&FromY==other.FromY&&CostFeet==other.CostFeet;
    }

    public sealed class CampfireOpeningRequest
    {
        public Command Intent { get; }
        public CampfireOpeningRequest(Command intent)
        {
            if(intent==null||!CampfireApproachProfile.IsOpeningAttack(intent.Kind)||!Validation.ValidId(intent.Id)
                ||!Validation.ValidId(intent.Actor)||intent.Target==null||intent.Target!=""&&!Validation.ValidId(intent.Target)||intent.ExpectedRevision<0
                ||intent.ExpectedRevision==long.MaxValue||intent.CampfireOpening!=null||intent.CampfireInitiativeTie!=null
                ||intent.Fingerprint.Length>300)throw new ArgumentException("Invalid retained opening attack.");
            Intent=intent;
        }
        internal string Fingerprint=>Convert.ToBase64String(Encoding.UTF8.GetBytes(Intent.Id+"\n"+Intent.ExpectedRevision.ToString(CultureInfo.InvariantCulture)+"\n"+Intent.Fingerprint));
        internal static CampfireOpeningRequest Parse(string value)
        {
            if(value==null||value.Length>600)throw new ArgumentException("Opening payload too large.");
            var p=Encoding.UTF8.GetString(Convert.FromBase64String(value)).Split('\n');
            if(p.Length!=3||!long.TryParse(p[1],NumberStyles.None,CultureInfo.InvariantCulture,out long revision)||revision==long.MaxValue)
                throw new ArgumentException("Invalid opening receipt.");
            var result=new CampfireOpeningRequest(CommandHistory.Read(new CommandReceipt{Id=p[0],Principal="camp.player",Revision=revision+1,Fingerprint=p[2]}));
            if(result.Fingerprint!=value)throw new ArgumentException("Noncanonical opening payload.");
            return result;
        }
        public Command Rebind(long revision,string currentTurnId,string targetId=null)
        {
            if(revision<0||revision==long.MaxValue||!Validation.ValidId(currentTurnId))throw new ArgumentException("Invalid opening submission identity.");
            var c=Intent;var combat=c.Combat;var ranged=c.Ranged;
            if(targetId!=null&&(!Validation.ValidId(targetId)||c.Target!=""&&targetId!=c.Target))throw new ArgumentException("Opening target may be selected only when originally pending.");
            string target=c.Target==""?(targetId??""):c.Target;
            if(combat!=null)combat=new CombatRequest(currentTurnId,combat.WeaponId,combat.Stance,combat.Knockout,combat.Choice,combat.PressInstruction,combat.FeatureId,combat.WeaponAbility,combat.WeaponGripHands);
            if(ranged!=null)ranged=new RangedRequest(currentTurnId,ranged.WeaponId,ranged.AmmoLotId,ranged.Amount);
            return new Command(c.Id,c.Actor,revision,c.Kind,target,c.X,c.Y,c.Inventory,combat,c.Advancement,ranged,c.OverwatchRider,c.SuppressionFire,c.DefensiveFormation,c.ExpeditionAssignment,c.HarvestSelection,c.MiningSelection,c.ProspectingExposure,c.RouteMappingWork,c.IntimidatingPresence,c.HealingRite,c.SpellCast,c.Guidance,c.SanctuaryResponse,c.DivineInvocation,c.GetConsecrateRequest(),c.MercySelection,c.LayOnHands,c.MercifulSmite,c.SmiteHealing,c.PoisonApply);
        }
    }
    public sealed class CampfireInitiativeTieRequest
    {
        public IReadOnlyList<string> ActorOrder { get; }
        public CampfireInitiativeTieRequest(IEnumerable<string> actorOrder)
        {
            var a=(actorOrder??throw new ArgumentNullException(nameof(actorOrder))).ToArray();
            if(a.Length!=4||!a.OrderBy(x=>x,StringComparer.Ordinal).SequenceEqual(CampfireApproachProfile.Party.OrderBy(x=>x,StringComparer.Ordinal)))
                throw new ArgumentException("Explicit tie priority requires the four actual PCs once each.");
            ActorOrder=Array.AsReadOnly(a);
        }
    }
    public sealed class SourceThreatAwarenessRecord
    {
        public string ObserverId { get; } public string ThreatId { get; } public string CauseId { get; }
        public long Revision { get; } public RuleTime At { get; } public SourceThreatEvidenceKind Kind { get; }
        public SourceThreatAwarenessRecord(string observerId,string threatId,string causeId,long revision,RuleTime at,SourceThreatEvidenceKind kind)
        {
            if(!CampfireApproachProfile.Actors.Contains(observerId)||!CampfireApproachProfile.Actors.Contains(threatId)
                ||observerId==threatId||!Validation.ValidId(causeId)||revision<1||at<default(RuleTime)||!Enum.IsDefined(typeof(SourceThreatEvidenceKind),kind))
                throw new ArgumentException("Invalid actual threat-awareness evidence.");
            ObserverId=observerId;ThreatId=threatId;CauseId=causeId;Revision=revision;At=at;Kind=kind;
        }
    }
    public sealed class SourceInitiativeDrawRecord
    {
        public string ActorId { get; } public int DexterityModifier { get; } public int FeatureModifier { get; }
        public int InjuryModifier { get; } public int OtherModifier { get; } public bool RawAdvantage { get; } public bool RawDisadvantage { get; }
        public int First { get; } public int Second { get; } public int Selected { get; }
        public uint RandomBefore { get; } public uint RandomAfter { get; } public long WordsConsumed { get; }
        public long Total=>checked((long)Selected+DexterityModifier+FeatureModifier+InjuryModifier+OtherModifier);
        public SourceInitiativeDrawRecord(string actorId,int dexterityModifier,int featureModifier,int injuryModifier,int otherModifier,
            bool rawAdvantage,bool rawDisadvantage,int first,int second,int selected,uint randomBefore,uint randomAfter,long wordsConsumed)
        {
            if(!CampfireApproachProfile.Actors.Contains(actorId)||new[]{dexterityModifier,featureModifier,injuryModifier,otherModifier}.Any(x=>x< -100||x>100)
                ||randomBefore==0||randomAfter==0||wordsConsumed<1)throw new ArgumentException("Invalid initiative facts.");
            var one=DiceStream.Draw(randomBefore,20);uint state=one.NextState;long words=one.WordsConsumed;int two=0;
            if(rawAdvantage!=rawDisadvantage){var d=DiceStream.Draw(state,20);two=d.Value+1;state=d.NextState;words=checked(words+d.WordsConsumed);}
            int chosen=two==0?one.Value+1:rawAdvantage?Math.Max(one.Value+1,two):Math.Min(one.Value+1,two);
            if(first!=one.Value+1||second!=two||selected!=chosen||randomAfter!=state||wordsConsumed!=words)
                throw new ArgumentException("Initiative draw differs from retained deterministic RNG.");
            ActorId=actorId;DexterityModifier=dexterityModifier;FeatureModifier=featureModifier;InjuryModifier=injuryModifier;OtherModifier=otherModifier;
            RawAdvantage=rawAdvantage;RawDisadvantage=rawDisadvantage;First=first;Second=second;Selected=selected;RandomBefore=randomBefore;RandomAfter=randomAfter;WordsConsumed=wordsConsumed;
        }
    }
    public sealed class SourceApproachInitiativeEvent
    {
        public string CommandId { get; } public long Revision { get; } public RuleTime At { get; }
        public IReadOnlyList<SourceInitiativeDrawRecord> Draws { get; } public IReadOnlyList<string> SurprisedActors { get; }
        public SourceApproachInitiativeEvent(string commandId,long revision,RuleTime at,IEnumerable<SourceInitiativeDrawRecord> draws,IEnumerable<string> surprisedActors)
        {
            var d=(draws??throw new ArgumentNullException(nameof(draws))).ToArray();var a=(surprisedActors??Array.Empty<string>()).ToArray();
            if(!Validation.ValidId(commandId)||revision<1||at<default(RuleTime)||d.Length!=10||d.Any(x=>x==null)
                ||!d.Select(x=>x.ActorId).SequenceEqual(CampfireApproachProfile.Actors)||a.Length>10||a.Distinct(StringComparer.Ordinal).Count()!=a.Length
                ||a.Any(x=>!CampfireApproachProfile.Actors.Contains(x))||d.Skip(1).Where((x,i)=>x.RandomBefore!=d[i].RandomAfter).Any())
                throw new ArgumentException("Invalid ten-actor initiative event.");
            CommandId=commandId;Revision=revision;At=at;Draws=Array.AsReadOnly(d);SurprisedActors=Array.AsReadOnly(a);
        }
    }
    public sealed class SourceApproachActorCarry
    {
        public WorldIntervalRecord Interval { get; } public string ActorId=>Interval.ActorId;
        public bool BonusActionAvailable { get; } public int FirstTurnOrdinal { get; } public bool Surprised { get; }
        public string FirstEndCommandId { get; } public long FirstEndRevision { get; }
        public SourceApproachActorCarry(WorldIntervalRecord interval,bool bonusActionAvailable,int firstTurnOrdinal,bool surprised,string firstEndCommandId="",long firstEndRevision=0)
        {
            if(interval==null||!CampfireApproachProfile.Actors.Contains(interval.ActorId)||firstTurnOrdinal<0||firstTurnOrdinal>9
                ||firstEndRevision<0||(firstEndRevision==0?firstEndCommandId!="":!Validation.ValidId(firstEndCommandId)))
                throw new ArgumentException("Invalid actual entry expenditure carry.");
            Interval=interval;BonusActionAvailable=bonusActionAvailable;FirstTurnOrdinal=firstTurnOrdinal;Surprised=surprised;FirstEndCommandId=firstEndCommandId;FirstEndRevision=firstEndRevision;
        }
        public SourceApproachActorCarry WithFirstEnd(string commandId,long revision)=>new SourceApproachActorCarry(Interval,BonusActionAvailable,FirstTurnOrdinal,Surprised,commandId,revision);
    }
    public sealed class SourceApproachEntryRecord
    {
        public string CommandId { get; } public long Revision { get; } public RuleTime At { get; }
        public WorldScheduleRecord PriorEpoch { get; } public string EncounterCalendarId { get; }
        public IReadOnlyList<string> Order { get; } public IReadOnlyList<SourceApproachActorCarry> Actors { get; }
        public IReadOnlyList<WorldTraversalRecord> Traversals { get; }
        public SourceApproachEntryRecord(string commandId,long revision,RuleTime at,WorldScheduleRecord priorEpoch,string encounterCalendarId,IEnumerable<string> order,IEnumerable<SourceApproachActorCarry> actors,IEnumerable<WorldTraversalRecord> traversals=null)
        {
            var o=(order??throw new ArgumentNullException(nameof(order))).ToArray();var a=(actors??throw new ArgumentNullException(nameof(actors))).ToArray();
            if(!Validation.ValidId(commandId)||revision<1||at<default(RuleTime)||priorEpoch==null||priorEpoch.Origin>at
                ||!Validation.ValidId(encounterCalendarId)||encounterCalendarId==priorEpoch.Id||o.Length!=10||a.Length!=10||a.Any(x=>x==null)
                ||!o.OrderBy(x=>x,StringComparer.Ordinal).SequenceEqual(CampfireApproachProfile.Actors.OrderBy(x=>x,StringComparer.Ordinal))
                ||!a.Select(x=>x.ActorId).OrderBy(x=>x,StringComparer.Ordinal).SequenceEqual(o.OrderBy(x=>x,StringComparer.Ordinal))
                ||a.Any(x=>o[x.FirstTurnOrdinal]!=x.ActorId))throw new ArgumentException("Invalid source entry epoch.");
            var edges=(traversals??Array.Empty<WorldTraversalRecord>()).ToArray();
            if(edges.Length>10||edges.Any(x=>x==null||!CampfireApproachProfile.Actors.Contains(x.ActorId))||edges.Select(x=>x.ActorId).Distinct(StringComparer.Ordinal).Count()!=edges.Length)
                throw new ArgumentException("Invalid retained entry positions.");
            Traversals=Array.AsReadOnly(edges);
            CommandId=commandId;Revision=revision;At=at;PriorEpoch=priorEpoch;EncounterCalendarId=encounterCalendarId;Order=Array.AsReadOnly(o);Actors=Array.AsReadOnly(a);
        }
        public SourceApproachEntryRecord WithActors(IEnumerable<SourceApproachActorCarry> actors)=>new SourceApproachEntryRecord(CommandId,Revision,At,PriorEpoch,EncounterCalendarId,Order,actors,Traversals);
    }
    public sealed class SourceOpeningIntentRecord
    {
        public string CommandId { get; } public long Revision { get; } public RuleTime At { get; } public Command Intent { get; }
        public SourceOpeningIntentStatus Status { get; } public string ResolutionCommandId { get; } public long ResolvedRevision { get; }
        public string IntentFingerprint=>Intent.Fingerprint;
        public SourceOpeningIntentRecord(string commandId,long revision,RuleTime at,Command intent,SourceOpeningIntentStatus status=SourceOpeningIntentStatus.Pending,string resolutionCommandId="",long resolvedRevision=0)
        {
            new CampfireOpeningRequest(intent);
            if(!Validation.ValidId(commandId)||revision<1||at<default(RuleTime)||!Enum.IsDefined(typeof(SourceOpeningIntentStatus),status)
                ||(status==SourceOpeningIntentStatus.Pending?resolutionCommandId!=""||resolvedRevision!=0:!Validation.ValidId(resolutionCommandId)||resolvedRevision<revision))
                throw new ArgumentException("Invalid opening-intent history.");
            CommandId=commandId;Revision=revision;At=at;Intent=intent;Status=status;ResolutionCommandId=resolutionCommandId;ResolvedRevision=resolvedRevision;
        }
        public SourceOpeningIntentRecord WithResolution(SourceOpeningIntentStatus status,string commandId,long revision)=>new SourceOpeningIntentRecord(CommandId,Revision,At,Intent,status,commandId,revision);
    }
    public sealed class SourcePreparedGroundUseRecord
    {
        public string ActorId { get; } public string CauseId { get; } public long Revision { get; } public RuleTime At { get; }
        public SourcePreparedGroundConsumer Consumer { get; } public int X { get; } public int Y { get; }
        public SourcePreparedGroundUseRecord(string actorId,string causeId,long revision,RuleTime at,SourcePreparedGroundConsumer consumer,int x,int y)
        {
            if(!CampfireApproachProfile.PreparedGroundQualified(actorId,x,y)||!Validation.ValidId(causeId)||revision<1||at<default(RuleTime)
                ||!Enum.IsDefined(typeof(SourcePreparedGroundConsumer),consumer))throw new ArgumentException("Unqualified Prepared Ground consumption.");
            ActorId=actorId;CauseId=causeId;Revision=revision;At=at;Consumer=consumer;X=x;Y=y;
        }
    }
    public sealed class SourceApproachActivityRecord
    {
        public Command Command { get; } public string CommandFingerprint=>Command.Fingerprint; public long Revision { get; } public RuleTime StartedAt { get; } public RuleTime DueAt { get; }
        public string CalendarId { get; } public long IntervalStart { get; } public bool ActionPaid { get; } public bool BonusActionPaid { get; }
        public SourceApproachActivityStatus Status { get; } public string EndCommandId { get; } public long EndRevision { get; } public RuleTime? EndedAt { get; }
        public SourceApproachActivityRecord(Command command,long revision,RuleTime startedAt,RuleTime dueAt,string calendarId,long intervalStart,bool actionPaid,bool bonusActionPaid,
            SourceApproachActivityStatus status=SourceApproachActivityStatus.Pending,string endCommandId="",long endRevision=0,RuleTime? endedAt=null)
        {
            if(command==null||!Validation.ValidId(command.Id)||revision<1||command.ExpectedRevision!=revision-1||!Validation.ValidId(calendarId)
                ||startedAt<default(RuleTime)||dueAt<=startedAt||dueAt>startedAt.AddSeconds(6)||intervalStart< -1
                ||!Enum.IsDefined(typeof(SourceApproachActivityStatus),status)
                ||(status==SourceApproachActivityStatus.Pending?endCommandId!=""||endRevision!=0||endedAt.HasValue:!Validation.ValidId(endCommandId)||endRevision<revision||!endedAt.HasValue||endedAt<startedAt)
                ||status==SourceApproachActivityStatus.Completed&&endedAt!=dueAt||status==SourceApproachActivityStatus.Cancelled&&endedAt>dueAt)
                throw new ArgumentException("Invalid paid ordinary-world activity.");
            Command=command;Revision=revision;StartedAt=startedAt;DueAt=dueAt;CalendarId=calendarId;IntervalStart=intervalStart;ActionPaid=actionPaid;BonusActionPaid=bonusActionPaid;
            Status=status;EndCommandId=endCommandId;EndRevision=endRevision;EndedAt=endedAt;
        }
        public SourceApproachActivityRecord WithEnd(SourceApproachActivityStatus status,string commandId,long revision,RuleTime at)=>new SourceApproachActivityRecord(Command,Revision,StartedAt,DueAt,CalendarId,IntervalStart,ActionPaid,BonusActionPaid,status,commandId,revision,at);
    }
    /// <summary>Current exact ground position for a real item dropped from the retained
    /// interrupted entry pose. The causal native receipt is identified by Revision;
    /// legacy integer ground coordinates remain an anchor carrier, not this position.</summary>
    public sealed class SourceApproachGroundPose
    {
        public string ItemId { get; } public string SourceActorId { get; }
        public long Revision { get; } public RuleTime At { get; }
        public RuleQuantity X { get; } public RuleQuantity Y { get; }
        public SourceApproachGroundPose(string itemId,string sourceActorId,long revision,RuleTime at,RuleQuantity x,RuleQuantity y)
        {
            if(!Validation.ValidId(itemId)||!CampfireApproachProfile.Actors.Contains(sourceActorId)||revision<1||at<default(RuleTime)
                ||x<default(RuleQuantity)||x>=new RuleQuantity(CampfireApproachProfile.Width)
                ||y<default(RuleQuantity)||y>=new RuleQuantity(CampfireApproachProfile.Height))
                throw new ArgumentException("Invalid exact source approach ground pose.");
            ItemId=itemId;SourceActorId=sourceActorId;Revision=revision;At=at;X=x;Y=y;
        }
    }
    public sealed class SourceApproachRecord
    {
        public string SceneId { get; } public string MapBinding=>CampfireApproachProfile.MapBinding; public CampfireApproachPhase Phase { get; }
        public string BeginCommandId { get; } public long BeginRevision { get; } public RuleTime? BeganAt { get; }
        public IReadOnlyList<SourceThreatAwarenessRecord> Awareness { get; } public SourceApproachInitiativeEvent Initiative { get; }
        public IReadOnlyList<SourceInitiativeDrawRecord> Draws=>Initiative?.Draws??Array.Empty<SourceInitiativeDrawRecord>();
        public IReadOnlyList<string> SurprisedActors=>Initiative?.SurprisedActors??Array.Empty<string>();
        public SourceApproachEntryRecord Entry { get; } public SourceOpeningIntentRecord Opening { get; }
        public IReadOnlyList<SourcePreparedGroundUseRecord> PreparedGroundUses { get; } public IReadOnlyList<SourceApproachActivityRecord> Activities { get; }
        public IReadOnlyList<SourceApproachGroundPose> GroundPoses { get; }
        public SourceApproachActivityRecord PendingActivity=>Activities.SingleOrDefault(x=>x.Status==SourceApproachActivityStatus.Pending);
        public SourceApproachRecord(string sceneId=CampfireApproachProfile.SceneId,CampfireApproachPhase phase=CampfireApproachPhase.SecuredPreparation,string beginCommandId="",long beginRevision=0,RuleTime? beganAt=null,
            IEnumerable<SourceThreatAwarenessRecord> awareness=null,SourceApproachInitiativeEvent initiative=null,SourceApproachEntryRecord entry=null,SourceOpeningIntentRecord opening=null,
            IEnumerable<SourcePreparedGroundUseRecord> preparedGroundUses=null,IEnumerable<SourceApproachActivityRecord> activities=null,
            IEnumerable<SourceApproachGroundPose> groundPoses=null)
        {
            if(sceneId!=CampfireApproachProfile.SceneId||!Enum.IsDefined(typeof(CampfireApproachPhase),phase)||beginRevision<0
                ||(beginRevision==0?beginCommandId!=""||beganAt.HasValue:!Validation.ValidId(beginCommandId)||!beganAt.HasValue||beganAt<default(RuleTime)))
                throw new ArgumentException("Invalid source approach envelope.");
            SceneId=sceneId;Phase=phase;BeginCommandId=beginCommandId;BeginRevision=beginRevision;BeganAt=beganAt;Awareness=Rows(awareness,100);Initiative=initiative;Entry=entry;Opening=opening;
            PreparedGroundUses=Rows(preparedGroundUses,6);Activities=Rows(activities,64);
            GroundPoses=Rows(groundPoses,256);
            if(GroundPoses.Select(x=>x.ItemId).Distinct(StringComparer.Ordinal).Count()!=GroundPoses.Count)
                throw new ArgumentException("Duplicate current exact item ground pose.");
            if(PreparedGroundUses.Select(x=>x.ActorId).Distinct(StringComparer.Ordinal).Count()!=PreparedGroundUses.Count||Activities.Count(x=>x.Status==SourceApproachActivityStatus.Pending)>1
                ||Activities.Select(x=>x.Command.Id).Distinct(StringComparer.Ordinal).Count()!=Activities.Count
                ||Activities.Select(x=>x.Revision).Distinct().Count()!=Activities.Count)
                throw new ArgumentException("Duplicate finite approach allowance.");
        }
        public SourceApproachRecord WithBegin(string id,long revision,RuleTime at)=>new SourceApproachRecord(SceneId,CampfireApproachPhase.Approach,id,revision,at,Awareness,Initiative,Entry,Opening,PreparedGroundUses,Activities,GroundPoses);
        public SourceApproachRecord WithAwareness(IEnumerable<SourceThreatAwarenessRecord> rows)=>new SourceApproachRecord(SceneId,Phase,BeginCommandId,BeginRevision,BeganAt,rows,Initiative,Entry,Opening,PreparedGroundUses,Activities,GroundPoses);
        public SourceApproachRecord WithInitiative(SourceApproachInitiativeEvent value)=>new SourceApproachRecord(SceneId,CampfireApproachPhase.InitiativeChoice,BeginCommandId,BeginRevision,BeganAt,Awareness,value,Entry,Opening,PreparedGroundUses,Activities,GroundPoses);
        public SourceApproachRecord WithEntry(SourceApproachEntryRecord value)=>new SourceApproachRecord(SceneId,CampfireApproachPhase.Combat,BeginCommandId,BeginRevision,BeganAt,Awareness,Initiative,value,Opening,PreparedGroundUses,Activities,GroundPoses);
        public SourceApproachRecord WithOpening(SourceOpeningIntentRecord value)=>new SourceApproachRecord(SceneId,Phase,BeginCommandId,BeginRevision,BeganAt,Awareness,Initiative,Entry,value,PreparedGroundUses,Activities,GroundPoses);
        public SourceApproachRecord WithPreparedGroundUses(IEnumerable<SourcePreparedGroundUseRecord> rows)=>new SourceApproachRecord(SceneId,Phase,BeginCommandId,BeginRevision,BeganAt,Awareness,Initiative,Entry,Opening,rows,Activities,GroundPoses);
        public SourceApproachRecord WithActivities(IEnumerable<SourceApproachActivityRecord> rows)=>new SourceApproachRecord(SceneId,Phase,BeginCommandId,BeginRevision,BeganAt,Awareness,Initiative,Entry,Opening,PreparedGroundUses,rows,GroundPoses);
        public SourceApproachRecord WithGroundPoses(IEnumerable<SourceApproachGroundPose> rows)=>new SourceApproachRecord(SceneId,Phase,BeginCommandId,BeginRevision,BeganAt,Awareness,Initiative,Entry,Opening,PreparedGroundUses,Activities,rows);
        private static IReadOnlyList<T> Rows<T>(IEnumerable<T> values,int maximum) where T:class
        {var a=(values??Array.Empty<T>()).ToArray();if(a.Length>maximum||a.Any(x=>x==null))throw new ArgumentException("Invalid bounded approach history.");return Array.AsReadOnly(a);}
    }
}
