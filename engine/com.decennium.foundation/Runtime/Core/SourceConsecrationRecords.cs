using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation
{
    /// <summary>An actual paid fixed zone on the original source-owned initiative calendar.
    /// Its lifetime does not depend on the creator's later location, consciousness or life.</summary>
    public sealed class SourceConsecrationZone
    {
        public string CommandId { get; }
        public long Revision { get; }
        public string OwnerId { get; }
        public string SourceBindingId { get; }
        public string SourceRevision { get; }
        public string SourceId=>ConsecrationProfile.Consecrate;
        public int X { get; }
        public int Y { get; }
        public RuleTime At { get; }
        public string CalendarId { get; }
        public int TurnOrdinal { get; }
        public bool InInitiative=>true;
        public RuleTime ExpiresAt { get; }
        public int RpBefore { get; }
        public int RpAfter=>RpBefore-2;
        public ConsecrationEnd End { get; }
        public long EndRevision { get; }
        public RuleTime EndAt { get; }
        public SourceConsecrationZone(string commandId,long revision,string ownerId,string sourceBindingId,string sourceRevision,
            int x,int y,RuleTime at,string calendarId,int turnOrdinal,RuleTime expiresAt,int rpBefore,
            ConsecrationEnd end=ConsecrationEnd.Active,long endRevision=0,RuleTime endAt=default)
        {
            if(new[]{commandId,ownerId,sourceBindingId,calendarId}.Any(id=>!Validation.ValidId(id))
                ||!CreatureActorRecord.Hex(sourceRevision,40)||revision<1||x<0||x>=64||y<0||y>=64
                ||at<default(RuleTime)||turnOrdinal<0||expiresAt<=at||rpBefore<2||!Enum.IsDefined(typeof(ConsecrationEnd),end)
                ||end==ConsecrationEnd.Active&&(endRevision!=0||endAt!=default)
                ||end!=ConsecrationEnd.Active&&(endRevision<=revision||endAt<at)
                ||end==ConsecrationEnd.Expiry&&endAt!=expiresAt
                ||end==ConsecrationEnd.Replacement&&endAt>=expiresAt)
                throw new ArgumentException("Invalid source Consecration zone.");
            CommandId=commandId;Revision=revision;OwnerId=ownerId;SourceBindingId=sourceBindingId;SourceRevision=sourceRevision;
            X=x;Y=y;At=at;CalendarId=calendarId;TurnOrdinal=turnOrdinal;ExpiresAt=expiresAt;RpBefore=rpBefore;
            End=end;EndRevision=endRevision;EndAt=endAt;
        }
        public bool Present(RuleTime at)=>at>=At&&at<ExpiresAt&&(End==ConsecrationEnd.Active||at<EndAt);
        public bool PresentAtRevision(RuleTime at,long revision)=>revision>Revision&&at>=At&&at<ExpiresAt
            &&(End==ConsecrationEnd.Active||at<EndAt||at==EndAt&&revision<EndRevision);
        public SourceConsecrationZone Finish(ConsecrationEnd end,long revision,RuleTime at)
        {
            if(End!=ConsecrationEnd.Active||end==ConsecrationEnd.Active)throw new InvalidOperationException("Only an active source zone can end once.");
            return new SourceConsecrationZone(CommandId,Revision,OwnerId,SourceBindingId,SourceRevision,X,Y,At,CalendarId,TurnOrdinal,
                ExpiresAt,RpBefore,end,revision,at);
        }
    }
    public sealed class SourceConsecratedGroundHealing
    {
        public string RiteCommandId { get; }
        public string ZoneCommandId { get; }
        public long Revision { get; }
        public RuleTime At { get; }
        public string OwnerId { get; }
        public string TargetId { get; }
        public RuleQuantity TargetX { get; }
        public RuleQuantity TargetY { get; }
        public long HpBefore { get; }
        public long Potential { get; }
        public long HpAfter { get; }
        public long ActualGain=>HpAfter-HpBefore;
        public SourceConsecratedGroundHealing(string riteCommandId,string zoneCommandId,long revision,RuleTime at,
            string ownerId,string targetId,RuleQuantity targetX,RuleQuantity targetY,long hpBefore,long potential,long hpAfter)
        {
            if(new[]{riteCommandId,zoneCommandId,ownerId,targetId}.Any(id=>!Validation.ValidId(id))||revision<1||at<default(RuleTime)
                ||hpBefore<1||potential<0||potential>1||hpAfter<hpBefore||hpAfter-hpBefore>potential)
                throw new ArgumentException("Invalid source Consecrated Ground healing.");
            RiteCommandId=riteCommandId;ZoneCommandId=zoneCommandId;Revision=revision;At=at;OwnerId=ownerId;TargetId=targetId;
            TargetX=targetX;TargetY=targetY;HpBefore=hpBefore;Potential=potential;HpAfter=hpAfter;
        }
    }
    public sealed class SourceConsecrationRecord
    {
        public IReadOnlyList<SourceConsecrationZone> Zones { get; }
        public IReadOnlyList<SourceConsecratedGroundHealing> Healing { get; }
        public SourceConsecrationRecord(IEnumerable<SourceConsecrationZone> zones=null,IEnumerable<SourceConsecratedGroundHealing> healing=null)
        {
            var applications=(zones??Array.Empty<SourceConsecrationZone>()).ToArray();
            var gains=(healing??Array.Empty<SourceConsecratedGroundHealing>()).ToArray();
            if(applications.Length>CampfireConsecrationProfile.MaxZones||gains.Length>CampfireConsecrationProfile.MaxHealing
                ||applications.Any(x=>x==null)||gains.Any(x=>x==null)
                ||applications.Select(x=>x.CommandId).Distinct(StringComparer.Ordinal).Count()!=applications.Length
                ||gains.Select(x=>x.RiteCommandId).Distinct(StringComparer.Ordinal).Count()!=gains.Length
                ||applications.GroupBy(x=>x.OwnerId).Any(xs=>xs.Count(x=>x.End==ConsecrationEnd.Active)>1)
                ||applications.Skip(1).Where((x,i)=>x.Revision<=applications[i].Revision).Any()
                ||gains.Skip(1).Where((x,i)=>x.Revision<=gains[i].Revision).Any())
                throw new ArgumentException("Invalid source Consecration histories.");
            Zones=Array.AsReadOnly(applications);Healing=Array.AsReadOnly(gains);
        }
        public SourceConsecrationRecord WithZones(IEnumerable<SourceConsecrationZone> zones)=>new SourceConsecrationRecord(zones,Healing);
        public SourceConsecrationRecord WithHealing(IEnumerable<SourceConsecratedGroundHealing> healing)=>new SourceConsecrationRecord(Zones,healing);
    }
}
