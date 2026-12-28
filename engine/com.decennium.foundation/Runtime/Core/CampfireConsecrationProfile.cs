using System;
using System.Linq;

namespace Decennium.Foundation
{
    public static class CampfireConsecrationProfile
    {
        public const string Prefix="TEST_ONLY.campfire-ground-v1-";
        public const byte Marker=0xCA;
        public const int MaxZones=128,MaxHealing=128;
        public static bool SelectedFingerprint(string value)=>value!=null&&value.StartsWith(Prefix,StringComparison.Ordinal)||CampfireInvocationProfile.SelectedFingerprint(value);
        public static bool IsSelected(Snapshot s)=>s?.CampfireGenesis!=null&&SelectedFingerprint(s.ContentFingerprint);
        public static bool Owns(Snapshot s,string owner,string feature)=>IsSelected(s)&&s.CharacterFeatureGrants.Any(x=>x.ActorId==owner
            &&x.FeatureId==feature&&x.ClassName=="Cleric"&&CampfireGenesisProfile.ValidGrant(s,x));
        public static bool ValidRechargeOwner(Snapshot s,CharacterAbilityRechargeRecord row)=>row!=null&&IsSelected(s)
            &&row.AbilityId==ConsecrationProfile.Consecrate&&Owns(s,row.ActorId,ConsecrationProfile.Consecrate);
        public static int RpPaidBefore(Snapshot s,string actor,long revision)=>!IsSelected(s)||s.SourceConsecration==null?0
            :checked(2*s.SourceConsecration.Zones.Count(x=>x.OwnerId==actor&&x.Revision<revision));
        public static bool Inside(SourceConsecrationZone zone,RuleQuantity x,RuleQuantity y)
        {
            if(zone==null)return false;
            var dx=x>=new RuleQuantity(zone.X)?x-new RuleQuantity(zone.X):new RuleQuantity(zone.X)-x;
            var dy=y>=new RuleQuantity(zone.Y)?y-new RuleQuantity(zone.Y):new RuleQuantity(zone.Y)-y;
            return dx<=new RuleQuantity(3)&&dy<=new RuleQuantity(3);
        }
        public static long AfterGround(Snapshot s,HealingRiteRecord rite)
        {
            if(rite==null)throw new ArgumentNullException(nameof(rite));
            if(!IsSelected(s))return rite.HpAfter;
            var ground=s.SourceConsecration?.Healing.SingleOrDefault(x=>x.RiteCommandId==rite.CommandId);
            if(ground==null)return rite.HpAfter;
            var zone=s.SourceConsecration.Zones.SingleOrDefault(x=>x.CommandId==ground.ZoneCommandId);
            if(!s.HealingRites.Contains(rite)||rite.ActualGain<=0||ground.Revision!=rite.Revision||ground.At!=rite.At
                ||ground.OwnerId!=rite.ActorId||ground.TargetId!=rite.TargetId||ground.HpBefore!=rite.HpAfter
                ||zone==null||zone.OwnerId!=rite.ActorId||!zone.PresentAtRevision(rite.At,rite.Revision)
                ||!Owns(s,rite.ActorId,ConsecrationProfile.Ground)||!Inside(zone,ground.TargetX,ground.TargetY)
                ||CampfireGenesisProfile.Character(s,rite.TargetId)==null
                ||ground.HpAfter>s.Lives.Single(x=>x.ActorId==rite.TargetId).MaximumHp)
                throw new ArgumentException("Unqualified source Ground intermediate predecessor.");
            // Original paid creation, not current creator consciousness/life, owns the terrain.
            return ground.HpAfter;
        }
        private static Command Receipt(Snapshot s,string id,long revision)
        {
            var row=s.Receipts.SingleOrDefault(x=>x.Id==id&&x.Revision==revision);
            if(row==null||revision<1||revision>s.Revision)throw new ArgumentException("Source Consecration lacks its actual receipt.");
            return CommandHistory.Read(row);
        }
        internal static void Validate(Snapshot s, Validation.ReceiptReader reader)
        {
            bool selected=IsSelected(s);
            if((s.SourceConsecration!=null)!=selected||SelectedFingerprint(s.ContentFingerprint)&&!selected)
                throw new ArgumentException("Source Consecration envelope mismatch.");
            if(!selected)return;
            var record=s.SourceConsecration;var calendar=s.WorldSchedule;
            if(!s.TestOnly||s.SchemaVersion!=Snapshot.SharedCharacterAdvancementSchema||s.Consecration!=null||s.FerryWraith!=null
                ||s.ConnectedClericRp||s.ConnectedClericSettlement||s.ConnectedFrightened||calendar==null||calendar.Order.Count!=10
                ||s.AbilityRecharges==null||s.AbilityRecharges.Any(x=>!ValidRechargeOwner(s,x)&&!CampfireInvocationProfile.ValidRechargeOwner(s,x))
                ||s.AbilityRecharges.Length>(CampfireInvocationProfile.IsSelected(s)?2:1))
                throw new ArgumentException("Invalid source Consecration identity or recharge envelope.");
            foreach(var zone in record.Zones) {
                var command=Receipt(s,zone.CommandId,zone.Revision);
                var source=s.CampfireGenesis.Sources.SingleOrDefault(x=>x.Id==zone.SourceBindingId);
                var character=CampfireGenesisProfile.Character(s,zone.OwnerId);
                var encounter=EncounterHistory.AtRevision(s,zone.Revision);
                var pool=s.ResonancePools.SingleOrDefault(x=>x.ActorId==zone.OwnerId);
                int actualTurn=encounter==null?-1:encounter.ObservedOrdinals.Where((x,i)=>encounter.StartRevisions[i]<=zone.Revision).DefaultIfEmpty(-1).Last();
                long deadlineStart=checked(zone.TurnOrdinal+3L*calendar.Order.Count);
                if(command.Kind!=CommandKind.UseConsecrate||command.Actor!=zone.OwnerId||command.Target!=""||command.GetConsecrateRequest()==null
                    ||command.GetConsecrateRequest().X!=zone.X||command.GetConsecrateRequest().Y!=zone.Y
                    ||source==null||zone.SourceBindingId!="cleric"||source.Revision!=zone.SourceRevision
                    ||character==null||!character.SourceBindingIds.Contains(zone.SourceBindingId)
                    ||!Owns(s,zone.OwnerId,ConsecrationProfile.Consecrate)||zone.CalendarId!=calendar.Id
                    ||encounter==null||actualTurn!=zone.TurnOrdinal||!EncounterHistory.MatchesTurn(encounter,zone.TurnOrdinal,zone.OwnerId)
                    ||!encounter.OrderAt(zone.TurnOrdinal).SequenceEqual(calendar.Order)
                    ||calendar.LatestStart(zone.OwnerId,zone.TurnOrdinal)!=zone.TurnOrdinal
                    ||zone.At<calendar.Start(zone.TurnOrdinal)||zone.At>=calendar.Start(checked(zone.TurnOrdinal+1))||zone.At>s.RuleClock
                    ||zone.ExpiresAt!=calendar.Start(deadlineStart)||pool==null
                    ||zone.RpBefore!=pool.InitialFunding.Amount-RpPaidBefore(s,zone.OwnerId,zone.Revision)
                        -s.HealingRites.Where(x=>x.ActorId==zone.OwnerId&&x.Revision<zone.Revision).Sum(x=>x.RpPaid)
                        -CampfireInvocationProfile.RpPaidBefore(s,zone.OwnerId,zone.Revision)
                        -CampfireChantProfile.RpPaidBefore(s,zone.OwnerId,zone.Revision)-CampfireWardProfile.PaidBefore(s,zone.OwnerId,zone.Revision))
                    throw new ArgumentException("Invalid source Consecrate source, payment, own turn or original deadline.");
                var previous=record.Zones.LastOrDefault(x=>x.OwnerId==zone.OwnerId&&x.Revision<zone.Revision);
                if(previous!=null&&(zone.CalendarId!=previous.CalendarId
                    ||zone.TurnOrdinal<checked(previous.TurnOrdinal+3L*calendar.Order.Count)
                    ||previous.End!=ConsecrationEnd.Expiry||previous.EndRevision>=zone.Revision||previous.ExpiresAt>zone.At))
                    throw new ArgumentException("Source Consecrate recast bypassed its recharge or prior expiry.");
                if(zone.End==ConsecrationEnd.Active) {
                    if(zone.ExpiresAt<=s.RuleClock)throw new ArgumentException("Expired source zone was left active.");
                } else {
                    // A3-round recharge and third-future-start expiry coincide in this fixed initiative profile.
                    // Active replacement remains a mechanical operation, not a fabricated wire120 campaign route.
                    if(zone.End!=ConsecrationEnd.Expiry||zone.EndAt!=zone.ExpiresAt||zone.EndAt>s.RuleClock)
                        throw new ArgumentException("Source zone has no admitted terminal producer.");
                    var ended=Receipt(s,s.Receipts.SingleOrDefault(x=>x.Revision==zone.EndRevision)?.Id,zone.EndRevision);
                    var endedEncounter=EncounterHistory.AtRevision(s,zone.EndRevision);
                    int endedTurn=endedEncounter==null?-1:endedEncounter.ObservedOrdinals.Where((x,i)=>endedEncounter.StartRevisions[i]<=zone.EndRevision).DefaultIfEmpty(-1).Last();
                    if(!CampfireApproachProfile.IsRegularEnd(s,ended)||endedEncounter==null||endedTurn!=deadlineStart
                        ||!EncounterHistory.MatchesTurn(endedEncounter,endedTurn,zone.OwnerId)||endedEncounter.StartAt(endedTurn)!=zone.EndAt)
                        throw new ArgumentException("Source zone expiry lacks its third actual future owner start.");
                }
            }
            if(s.Receipts.Count(x=>reader.Read(x).Kind==CommandKind.UseConsecrate)!=record.Zones.Count)
                throw new ArgumentException("Source Consecrate receipt coverage mismatch.");
            foreach(var ground in record.Healing) {
                var rite=s.HealingRites.SingleOrDefault(x=>x.CommandId==ground.RiteCommandId);
                if(rite==null||AfterGround(s,rite)!=ground.HpAfter)
                    throw new ArgumentException("Source Ground healing lacks its actual positive Rite.");
            }
            var recharges=s.AbilityRecharges.Where(x=>x.AbilityId==ConsecrationProfile.Consecrate).ToArray();
            if(recharges.Length!=(record.Zones.Count==0?0:1))throw new ArgumentException("Source Consecrate recharge has no paid origin.");
            if(recharges.Length!=0) {
                var last=record.Zones.Last();var recharge=recharges[0];
                long latest=calendar.LatestStart(last.OwnerId,calendar.ProcessedSlot);
                long ticks=(latest-last.TurnOrdinal)/calendar.Order.Count;
                if(latest<last.TurnOrdinal||recharge.ActorId!=last.OwnerId||recharge.EpochId!=last.CalendarId
                    ||recharge.LastLocalStart!=latest||recharge.LastStartAt!=calendar.Start(latest)||recharge.LastStartAt>s.RuleClock
                    ||recharge.Remaining!=Math.Max(0L,3L-ticks))
                    throw new ArgumentException("Source Consecrate recharge differs from its actual owner starts.");
            }
            // The selected policy additionally reconstructs historical positions, sensory predicates and every receipt.
        }
    }
}
