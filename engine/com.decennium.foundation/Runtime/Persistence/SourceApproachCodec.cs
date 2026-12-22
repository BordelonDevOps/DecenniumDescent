using System;
using System.IO;
using System.Linq;

namespace Decennium.Foundation
{
    internal static class SourceApproachCodec
    {
        private static void Text(BinaryWriter w,string s)=>SnapshotCodec.WriteText(w,s);
        private static string Text(BinaryReader r)=>SnapshotCodec.ReadText(r);
        private static bool Bool(BinaryReader r)=>SnapshotCodec.ReadBool(r);
        private static void Time(BinaryWriter w,RuleTime at){w.Write(at.Numerator);w.Write(at.Denominator);}
        private static RuleTime Time(BinaryReader r)=>new RuleTime(r.ReadInt64(),r.ReadInt64());
        private static void Quantity(BinaryWriter w,RuleQuantity q){w.Write(q.Numerator);w.Write(q.Denominator);}
        private static RuleQuantity Quantity(BinaryReader r)=>new RuleQuantity(r.ReadInt64(),r.ReadInt64());
        private static void Command(BinaryWriter w,Command c,string fingerprint){Text(w,c.Id);Text(w,fingerprint);w.Write(c.ExpectedRevision);}
        private static Command Command(BinaryReader r){string id=Text(r),fingerprint=Text(r);long expected=r.ReadInt64();
            if(expected<0||expected==long.MaxValue)throw new InvalidDataException("Invalid retained command revision.");
            return CommandHistory.Read(new CommandReceipt{Id=id,Principal="camp.player",Revision=expected+1,Fingerprint=fingerprint});}
        private static void Epoch(BinaryWriter w,WorldScheduleRecord e){Text(w,e.Id);Time(w,e.Origin);w.Write(e.Order.Count);foreach(var id in e.Order)Text(w,id);w.Write(e.ProcessedSlot);}
        private static WorldScheduleRecord Epoch(BinaryReader r){string id=Text(r);var at=Time(r);var order=new string[SnapshotCodec.ReadCount(r,10)];for(int i=0;i<order.Length;i++)order[i]=Text(r);return new WorldScheduleRecord(id,at,order,r.ReadInt64());}
        private static void Interval(BinaryWriter w,WorldIntervalRecord x){Text(w,x.ActorId);w.Write(x.LastStart);Quantity(w,x.MovementSpent);w.Write(x.ActionSpent);w.Write(x.DashPaid);w.Write(x.ReactionAvailable);w.Write(x.Interactions);}
        private static WorldIntervalRecord Interval(BinaryReader r)=>new WorldIntervalRecord(Text(r),r.ReadInt64(),Quantity(r),Bool(r),Bool(r),Bool(r),r.ReadInt32());
        internal static void Write(BinaryWriter w,Snapshot s)
        {
            var a=s.SourceApproach;Text(w,a.SceneId);Text(w,a.MapBinding);w.Write((int)a.Phase);Text(w,a.BeginCommandId);w.Write(a.BeginRevision);
            w.Write(a.BeganAt.HasValue);if(a.BeganAt.HasValue)Time(w,a.BeganAt.Value);
            w.Write(a.Awareness.Count);foreach(var x in a.Awareness){Text(w,x.ObserverId);Text(w,x.ThreatId);Text(w,x.CauseId);w.Write(x.Revision);Time(w,x.At);w.Write((int)x.Kind);}
            w.Write(a.Initiative!=null);if(a.Initiative!=null){var i=a.Initiative;Text(w,i.CommandId);w.Write(i.Revision);Time(w,i.At);w.Write(i.Draws.Count);
                foreach(var d in i.Draws){Text(w,d.ActorId);w.Write(d.DexterityModifier);w.Write(d.FeatureModifier);w.Write(d.InjuryModifier);w.Write(d.OtherModifier);
                    w.Write(d.RawAdvantage);w.Write(d.RawDisadvantage);w.Write(d.First);w.Write(d.Second);w.Write(d.Selected);w.Write(d.RandomBefore);w.Write(d.RandomAfter);w.Write(d.WordsConsumed);}
                w.Write(i.SurprisedActors.Count);foreach(var id in i.SurprisedActors)Text(w,id);}
            w.Write(a.Entry!=null);if(a.Entry!=null){var e=a.Entry;Text(w,e.CommandId);w.Write(e.Revision);Time(w,e.At);Epoch(w,e.PriorEpoch);Text(w,e.EncounterCalendarId);
                w.Write(e.Order.Count);foreach(var id in e.Order)Text(w,id);w.Write(e.Actors.Count);
                foreach(var x in e.Actors){Interval(w,x.Interval);w.Write(x.BonusActionAvailable);w.Write(x.FirstTurnOrdinal);w.Write(x.Surprised);Text(w,x.FirstEndCommandId);w.Write(x.FirstEndRevision);}
                w.Write(e.Traversals.Count);foreach(var x in e.Traversals){Text(w,x.ActorId);w.Write(x.StartedRevision);w.Write(x.FromX);w.Write(x.FromY);w.Write(x.ToX);w.Write(x.ToY);Quantity(w,x.DistanceFeet);w.Write(x.Running);w.Write((int)x.Status);}}
            w.Write(a.Opening!=null);if(a.Opening!=null){var o=a.Opening;Text(w,o.CommandId);w.Write(o.Revision);Time(w,o.At);Command(w,o.Intent,o.IntentFingerprint);w.Write((int)o.Status);Text(w,o.ResolutionCommandId);w.Write(o.ResolvedRevision);}
            w.Write(a.PreparedGroundUses.Count);foreach(var x in a.PreparedGroundUses){Text(w,x.ActorId);Text(w,x.CauseId);w.Write(x.Revision);Time(w,x.At);w.Write((int)x.Consumer);w.Write(x.X);w.Write(x.Y);}
            w.Write(a.Activities.Count);foreach(var x in a.Activities){Command(w,x.Command,x.CommandFingerprint);w.Write(x.Revision);Time(w,x.StartedAt);Time(w,x.DueAt);Text(w,x.CalendarId);w.Write(x.IntervalStart);
                w.Write(x.ActionPaid);w.Write(x.BonusActionPaid);w.Write((int)x.Status);Text(w,x.EndCommandId);w.Write(x.EndRevision);w.Write(x.EndedAt.HasValue);if(x.EndedAt.HasValue)Time(w,x.EndedAt.Value);}
            var moves=s.TacticalMoves.Where(x=>x.SourceApproachContext!=null).OrderBy(x=>x.Revision).ToArray();
            w.Write(moves.Length);foreach(var m in moves){Text(w,m.Id);Quantity(w,m.SourceApproachContext.FromX);Quantity(w,m.SourceApproachContext.FromY);Quantity(w,m.SourceApproachContext.CostFeet);}
            w.Write(a.GroundPoses.Count);foreach(var x in a.GroundPoses){Text(w,x.ItemId);Text(w,x.SourceActorId);w.Write(x.Revision);Time(w,x.At);Quantity(w,x.X);Quantity(w,x.Y);}
        }
        internal static void Read(BinaryReader r,Snapshot s)
        {
            string scene=Text(r);if(Text(r)!=CampfireApproachProfile.MapBinding)throw new InvalidDataException("Unknown approach map binding.");
            var phase=(CampfireApproachPhase)r.ReadInt32();string begin=Text(r);long beginRevision=r.ReadInt64();RuleTime? began=Bool(r)?Time(r):(RuleTime?)null;
            var awareness=new SourceThreatAwarenessRecord[SnapshotCodec.ReadCount(r,100)];
            for(int n=0;n<awareness.Length;n++)awareness[n]=new SourceThreatAwarenessRecord(Text(r),Text(r),Text(r),r.ReadInt64(),Time(r),(SourceThreatEvidenceKind)r.ReadInt32());
            SourceApproachInitiativeEvent initiative=null;
            if(Bool(r)){string id=Text(r);long revision=r.ReadInt64();var at=Time(r);var draws=new SourceInitiativeDrawRecord[SnapshotCodec.ReadCount(r,10)];
                for(int n=0;n<draws.Length;n++)draws[n]=new SourceInitiativeDrawRecord(Text(r),r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),Bool(r),Bool(r),r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),r.ReadUInt32(),r.ReadUInt32(),r.ReadInt64());
                var surprised=new string[SnapshotCodec.ReadCount(r,10)];for(int n=0;n<surprised.Length;n++)surprised[n]=Text(r);
                initiative=new SourceApproachInitiativeEvent(id,revision,at,draws,surprised);}
            SourceApproachEntryRecord entry=null;
            if(Bool(r)){string id=Text(r);long revision=r.ReadInt64();var at=Time(r);var prior=Epoch(r);string calendar=Text(r);
                var order=new string[SnapshotCodec.ReadCount(r,10)];for(int n=0;n<order.Length;n++)order[n]=Text(r);
                var actors=new SourceApproachActorCarry[SnapshotCodec.ReadCount(r,10)];for(int n=0;n<actors.Length;n++)actors[n]=new SourceApproachActorCarry(Interval(r),Bool(r),r.ReadInt32(),Bool(r),Text(r),r.ReadInt64());
                var edges=new WorldTraversalRecord[SnapshotCodec.ReadCount(r,10)];for(int n=0;n<edges.Length;n++)edges[n]=new WorldTraversalRecord(Text(r),r.ReadInt64(),r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),Quantity(r),Bool(r),(WorldTraversalStatus)r.ReadInt32());
                entry=new SourceApproachEntryRecord(id,revision,at,prior,calendar,order,actors,edges);}
            SourceOpeningIntentRecord opening=null;
            if(Bool(r))opening=new SourceOpeningIntentRecord(Text(r),r.ReadInt64(),Time(r),Command(r),(SourceOpeningIntentStatus)r.ReadInt32(),Text(r),r.ReadInt64());
            var uses=new SourcePreparedGroundUseRecord[SnapshotCodec.ReadCount(r,6)];for(int n=0;n<uses.Length;n++)uses[n]=new SourcePreparedGroundUseRecord(Text(r),Text(r),r.ReadInt64(),Time(r),(SourcePreparedGroundConsumer)r.ReadInt32(),r.ReadInt32(),r.ReadInt32());
            var activities=new SourceApproachActivityRecord[SnapshotCodec.ReadCount(r,64)];
            for(int n=0;n<activities.Length;n++){var command=Command(r);long revision=r.ReadInt64();var started=Time(r);var due=Time(r);string calendar=Text(r);long interval=r.ReadInt64();bool action=Bool(r),bonus=Bool(r);
                var status=(SourceApproachActivityStatus)r.ReadInt32();string end=Text(r);long endedRevision=r.ReadInt64();RuleTime? ended=Bool(r)?Time(r):(RuleTime?)null;
                activities[n]=new SourceApproachActivityRecord(command,revision,started,due,calendar,interval,action,bonus,status,end,endedRevision,ended);}
            int contextCount=SnapshotCodec.ReadHistoryCount(r,s,CombatHistoryCapacity.For(s).Moves,52);
            if(contextCount>s.TacticalMoves.Length)throw new InvalidDataException("Too many movement contexts.");
            var moves=new System.Collections.Generic.Dictionary<string,int>(StringComparer.Ordinal);
            for(int n=0;n<s.TacticalMoves.Length;n++)moves.Add(s.TacticalMoves[n].Id,n);
            for(int n=0;n<contextCount;n++){
                string id=Text(r);var context=new SourceApproachMoveContext(Quantity(r),Quantity(r),Quantity(r));
                if(!moves.TryGetValue(id,out int index))throw new InvalidDataException("Unknown or duplicate exact movement context.");
                moves.Remove(id);
                s.TacticalMoves[index]=s.TacticalMoves[index].WithSourceApproachContext(context);
            }
            var groundPoses=new SourceApproachGroundPose[SnapshotCodec.ReadCount(r,256)];
            for(int n=0;n<groundPoses.Length;n++)groundPoses[n]=new SourceApproachGroundPose(Text(r),Text(r),r.ReadInt64(),Time(r),Quantity(r),Quantity(r));
            s.SourceApproach=new SourceApproachRecord(scene,phase,begin,beginRevision,began,awareness,initiative,entry,opening,uses,activities,groundPoses);
        }
    }
}
