#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static CommandReceipt MiningOriginV1(Snapshot s,Authority authority,MiningAttemptRecord job)
        {
            const string prefix="mining.extraction.";
            if(!job.Id.StartsWith(prefix,StringComparison.Ordinal)||!long.TryParse(job.Id.Substring(prefix.Length),NumberStyles.None,
                CultureInfo.InvariantCulture,out long revision)||revision<1||job.Id!=prefix+revision.ToString(CultureInfo.InvariantCulture))
                throw new InvalidOperationException("Invalid canonical mining identity.");
            var origin=OwnFactReceiptV1(s,authority,revision);
            if(origin==null) {
                if(!s.Receipts.Any(x=>x.Revision==revision))throw new InvalidOperationException("Required mining origin is missing.");
                return null;
            }
            var command=CommandHistory.Read(origin);var request=command.MiningSelection;
            if(command.Kind!=CommandKind.StartMining||command.Actor!=job.WorkerId||command.Target!=job.DepositId||request==null
                ||request.DepositVersionId!=job.DepositVersionId||request.Ability!=job.Ability||request.Hurried!=job.Hurried
                ||!request.CategoryIds.SequenceEqual(job.SelectedCategoryIds)||request.FailureVictimPreference!=job.FailureVictimPreference
                ||request.CriticalRecoveryPreference!=job.CriticalRecoveryPreference||request.AssistantId!=job.AssistantId)
                throw new InvalidOperationException("Mining origin does not bind the retained selection.");
            // SelectedUnitIds are the native expansion of categories, never a requested value/damage shortlist.
            var selected=s.MiningCategories.Where(x=>x.DepositId==job.DepositId&&job.SelectedCategoryIds.Contains(x.Id,StringComparer.Ordinal)).ToArray();
            if(selected.Length!=job.SelectedCategoryIds.Length
                ||!selected.SelectMany(x=>x.UnitIds).OrderBy(x=>x,StringComparer.Ordinal).SequenceEqual(job.SelectedUnitIds))
                throw new InvalidOperationException("Required native mining category expansion is inconsistent.");
            return origin;
        }

        private static IReadOnlyList<ExpeditionFactV1> ProjectMiningAssessmentFactsV1(Snapshot s,Command c,
            Authority observation,Authority authority,CommandReceipt receipt,bool conflict)
        {
            var facts=new List<ExpeditionFactV1>();bool start=c.Kind==CommandKind.StartMining;
            bool exact=receipt!=null&&authority!=null&&receipt.Principal==authority.Principal&&receipt.Id==c.Id&&receipt.Fingerprint==c.Fingerprint;
            string id=start?(exact?"mining.extraction."+receipt.Revision.ToString(CultureInfo.InvariantCulture):null):c.Target;
            var job=id==null?null:s.MiningAttempts.SingleOrDefault(x=>x.Id==id);
            foreach(string key in MiningFactKeysV1(c.Kind)) {
                var definition=MiningFactDefinitionV1(c.Kind,key);
                void Absent(ExpeditionFactAvailabilityV1 a=ExpeditionFactAvailabilityV1.NotApplicable)=>facts.Add(new ExpeditionFactV1(definition,a));
                void Present(ExpeditionValueV1 value,CommandReceipt cause=null,ExpeditionFactInstanceV1 instance=null)
                {
                    bool current=definition.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentObservation;
                    facts.Add(new ExpeditionFactV1(definition,current?ExpeditionFactAvailabilityV1.ObservedCurrent:ExpeditionFactAvailabilityV1.Retained,
                        value,causes:current||cause==null?null:new[]{new ExpeditionFactCauseV1(cause.Id,cause.Revision)},instance:instance));
                }
                void List(IEnumerable<string> values)=>facts.Add(new ExpeditionFactV1(definition,ExpeditionFactAvailabilityV1.ObservedCurrent,
                    values:values.Select(ExpeditionValueV1.OfIdentity)));
                try {
                    if(conflict||receipt!=null&&!exact||!OwnPhysicalActorV1(s,observation,c.Actor)||!start&&!WorkControlSelected(s)
                        ||job!=null&&job.WorkerId!=c.Actor||start&&c.Target!=SharedMiningFixture.DepositId) {
                        Absent(ExpeditionFactAvailabilityV1.Withheld);continue;
                    }
                    bool visible=key.StartsWith("mining.visible_unit.",StringComparison.Ordinal);
                    bool check=key.StartsWith("mining.check.",StringComparison.Ordinal)||key=="mining.accident.packet_damage.current"||key=="mining.resolution.cause_id";
                    if(visible||check) {
                        var site=ProjectMiningSite(s,observation);
                        string deposit=start?c.Target:job?.DepositId;
                        if(site==null||!site.ObservedLocally||site.DepositId!=deposit) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                        if(visible) {
                            var units=site.Units.ToArray();
                            if(key=="mining.visible_unit.ids") {List(units.Select(x=>x.Id));continue;}
                            if(key=="mining.visible_unit.received_lot.current")units=units.Where(x=>!string.IsNullOrEmpty(x.RecoveredLotId)).ToArray();
                            if(units.Length==0) {Absent();continue;}
                            for(int i=0;i<units.Length;i++) {
                                var unit=units[i];Present(key=="mining.visible_unit.category.current"?ExpeditionValueV1.OfIdentity(unit.CategoryId)
                                    :key=="mining.visible_unit.status.current"?ExpeditionValueV1.OfMiningUnitStatus(unit.Status):ExpeditionValueV1.OfIdentity(unit.RecoveredLotId),
                                    instance:new ExpeditionFactInstanceV1(ExpeditionFactInstanceKindV1.MiningUnit,i,unit.Id));
                            }
                            continue;
                        }
                    }
                    bool claimField=key.StartsWith("work.claim.",StringComparison.Ordinal);
                    string[] selected=job?.SelectedUnitIds??s.MiningCategories.Where(x=>x.DepositId==c.Target
                        &&c.MiningSelection!=null&&c.MiningSelection.CategoryIds.Contains(x.Id,StringComparer.Ordinal)).SelectMany(x=>x.UnitIds).ToArray();
                    bool claimOwner=selected.Any(unit=>s.InventoryLots.Any(item=>item.LotId==unit&&observation.MayUseInventory(item.OwnerId)));
                    if(claimField&&key!="work.claim.ids"&&!claimOwner) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                    if(job==null) {
                        if(exact)throw new InvalidOperationException("Committed mining request has no required work record.");
                        if(!start||!KnownTarget(s,ExpeditionSeat.Player,c))Absent(ExpeditionFactAvailabilityV1.Withheld);else Absent();
                        continue;
                    }
                    if(!WorkControlSelected(s)&&!ProjectWork(s,observation).Any(x=>x.Id==job.Id&&x.ActorId==job.WorkerId)) {
                        Absent(ExpeditionFactAvailabilityV1.Withheld);continue;
                    }
                    var origin=MiningOriginV1(s,authority,job);
                    if(origin==null) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                    if(exact&&(start?origin.Id!=receipt.Id:CommandHistory.Read(receipt).Target!=job.Id))
                        throw new InvalidOperationException("Mining request does not bind its selected job.");
                    if(definition.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval) {Absent(ExpeditionFactAvailabilityV1.NotRetained);continue;}
                    if(key.StartsWith("work.claim.",StringComparison.Ordinal)) {
                        for(int i=0;i<job.SelectedUnitIds.Length;i++) {
                            string unitId=job.SelectedUnitIds[i];var item=s.InventoryLots.SingleOrDefault(x=>x.LotId==unitId);
                            if(item==null||!observation.MayUseInventory(item.OwnerId))continue;
                            var required=s.Work.Reservations.SingleOrDefault(x=>x.Id==MiningIds.Reservation(job.Id,i));
                            var unit=s.MiningUnits.SingleOrDefault(x=>x.Id==unitId);
                            if(required==null||required.JobId!=job.Id||required.LotId!=unitId||unit==null||required.Amount!=unit.MassPounds)
                                throw new InvalidOperationException("Authorized required mining claim is missing or inconsistent.");
                        }
                        var claims=s.Work.Reservations.Where(x=>x.JobId==job.Id)
                            .Where(x=>s.InventoryLots.Any(item=>item.LotId==x.LotId&&observation.MayUseInventory(item.OwnerId)))
                            .OrderBy(x=>x.Id,StringComparer.Ordinal).ToArray();
                        if(key=="work.claim.ids") {List(claims.Select(x=>x.Id));continue;}
                        if(claims.Length==0) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                        for(int i=0;i<claims.Length;i++) {
                            var row=claims[i];var lot=s.Work.Lots.SingleOrDefault(x=>x.Id==row.LotId);
                            if(lot==null)throw new InvalidOperationException("Authorized mining claim has no resource lot.");
                            var instance=new ExpeditionFactInstanceV1(ExpeditionFactInstanceKindV1.WorkClaim,i,row.Id);
                            Present(key=="work.claim.status"?ExpeditionValueV1.OfReservationStatus(row.Status)
                                :ExpeditionValueV1.OfQuantity(key=="work.claim.amount"?row.Amount:key=="work.claim.consumed"?row.ConsumedAmount
                                    :key=="work.claim.released"?row.ReleasedAmount:row.RemainingAmount,lot.UnitId),instance:instance);
                        }
                        continue;
                    }
                    if(key.StartsWith("work.booking.",StringComparison.Ordinal)) {
                        var bookings=s.Work.WorkerIntervals.Where(x=>x.JobId==job.Id&&x.WorkerId==job.WorkerId)
                            .OrderBy(x=>x.Start).ThenBy(x=>x.Id,StringComparer.Ordinal).ToArray();
                        if(key=="work.booking.ids") {List(bookings.Select(x=>x.Id));continue;}
                        if(bookings.Length==0) {Absent();continue;}
                        for(int i=0;i<bookings.Length;i++) {
                            var row=bookings[i];Present(key=="work.booking.start"?ExpeditionValueV1.OfTime(row.Start)
                                :key=="work.booking.end"?ExpeditionValueV1.OfTime(row.End):ExpeditionValueV1.OfBoolean(row.End>s.RuleClock),
                                instance:new ExpeditionFactInstanceV1(ExpeditionFactInstanceKindV1.WorkBooking,i,row.Id));
                        }
                        continue;
                    }
                    if(check) {
                        bool resolved=job.Status==MiningAttemptStatus.Success||job.Status==MiningAttemptStatus.CriticalSuccess
                            ||job.Status==MiningAttemptStatus.Failure||job.Status==MiningAttemptStatus.CriticalFailure;
                        if(!resolved) {Absent();continue;}
                        if(!job.ResolvedAt.HasValue||job.Degree==MiningCheckDegree.None||job.DiceSelection==MiningDiceSelection.None)
                            throw new InvalidOperationException("Required resolved mining check is inconsistent.");
                        switch(key) {
                            case "mining.check.degree.current":Present(ExpeditionValueV1.OfMiningCheckDegree(job.Degree));break;
                            case "mining.check.first_die.current":Present(ExpeditionValueV1.OfInteger(job.FirstDie));break;
                            case "mining.check.second_die.current":if(job.SecondDie==0&&job.DiceSelection==MiningDiceSelection.Normal)Absent();else Present(ExpeditionValueV1.OfInteger(job.SecondDie));break;
                            case "mining.check.natural.current":Present(ExpeditionValueV1.OfInteger(job.Natural));break;
                            case "mining.check.modifier.current":Present(ExpeditionValueV1.OfInteger(job.CheckModifier));break;
                            case "mining.check.resolved_at.current":Present(ExpeditionValueV1.OfTime(job.ResolvedAt.Value));break;
                            case "mining.accident.packet_damage.current":if(job.Status==MiningAttemptStatus.CriticalFailure)Present(ExpeditionValueV1.OfInteger(job.DamageApplied));else Absent();break;
                            default:throw new InvalidOperationException("Unmapped mining check fact.");
                        }
                        continue;
                    }
                    switch(key) {
                        case "work.id":Present(ExpeditionValueV1.OfIdentity(job.Id));break;
                        case "work.started_at":Present(ExpeditionValueV1.OfTime(job.StartedAt),origin);break;
                        case "work.status.current":Present(ExpeditionValueV1.OfMiningAttemptStatus(job.Status));break;
                        case "work.labor.current":case "work.retained.current":Present(ExpeditionValueV1.OfTime(job.WorkDone));break;
                        case "work.remaining.current":Present(ExpeditionValueV1.OfTime(CampGreens.Subtract(new RuleTime(job.DurationSeconds),job.WorkDone)));break;
                        case "mining.stage.current":Present(ExpeditionValueV1.OfMiningWorkStage(MiningExtractionRules.Stage(job)));break;
                        case "mining.committed_at.current":if(job.CommittedAt.HasValue)Present(ExpeditionValueV1.OfTime(job.CommittedAt.Value));else Absent();break;
                        default:throw new InvalidOperationException("Unmapped mining work fact.");
                    }
                } catch(ArgumentException) {Absent(ExpeditionFactAvailabilityV1.ProjectionUnavailable);}
                  catch(InvalidOperationException) {Absent(ExpeditionFactAvailabilityV1.ProjectionUnavailable);}
                  catch(OverflowException) {Absent(ExpeditionFactAvailabilityV1.ProjectionUnavailable);}
            }
            return Array.AsReadOnly(facts.ToArray());
        }
    }
}
#endif
