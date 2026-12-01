#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static CommandReceipt WaterFillOriginV1(Snapshot s,Authority authority,WaterFillRecord job)
        {
            long revision=VesselHandling.CreationRevision(job.Id);
            if(job.Id!="inventory."+revision.ToString(CultureInfo.InvariantCulture)+".fill")
                throw new InvalidOperationException("Invalid canonical fill identity.");
            var origin=OwnFactReceiptV1(s,authority,revision);
            if(origin==null) {
                if(!s.Receipts.Any(x=>x.Revision==revision))throw new InvalidOperationException("Required fill origin is missing.");
                return null;
            }
            var command=CommandHistory.Read(origin);
            if(command.Kind!=CommandKind.StartWaterFill||command.Actor!=job.WorkerId||command.Target!=job.SourceLotId
                ||command.Inventory==null||command.Inventory.Destination!=job.DestinationId||command.Inventory.Amount!=job.Amount
                ||job.ReservationId!=job.Id+".water")throw new InvalidOperationException("Fill origin does not bind the retained job.");
            return origin;
        }

        private static IReadOnlyList<ExpeditionFactV1> ProjectWaterFillAssessmentFactsV1(Snapshot s,Command c,
            Authority observation,Authority authority,CommandReceipt receipt,bool conflict)
        {
            var facts=new List<ExpeditionFactV1>();
            bool start=c.Kind==CommandKind.StartWaterFill;
            bool exact=receipt!=null&&authority!=null&&receipt.Principal==authority.Principal&&receipt.Id==c.Id&&receipt.Fingerprint==c.Fingerprint;
            string id=start?(exact?"inventory."+receipt.Revision.ToString(CultureInfo.InvariantCulture)+".fill":null):c.Target;
            var job=id==null?null:s.WaterFills.SingleOrDefault(x=>x.Id==id);
            foreach(string key in WaterFillFactKeysV1()) {
                var definition=WaterFillFactDefinitionV1(key);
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
                    if(conflict||receipt!=null&&!exact||!WorkControlSelected(s)||!OwnPhysicalActorV1(s,observation,c.Actor)
                        ||job!=null&&job.WorkerId!=c.Actor) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                    if(job==null&&!exact&&!start) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                    string source=job?.SourceLotId??(start?c.Target:null),destination=job?.DestinationId??c.Inventory?.Destination;
                    bool claim=key.StartsWith("work.claim.",StringComparison.Ordinal)||key=="fill.source_id.current";
                    bool dest=key=="fill.destination_id.current"||key=="fill.reserved_capacity.current"||key=="fill.opening_in_use.current";
                    var sourceItem=source==null?null:s.InventoryLots.SingleOrDefault(x=>x.LotId==source);
                    var vessel=destination==null?null:s.Vessels.SingleOrDefault(x=>x.Id==destination);
                    // Element authorization for claims is owner-only, exactly as ObserveWork. It does not borrow I_VIEW/custody.
                    if(claim&&key!="work.claim.ids"&&(sourceItem==null||!observation.MayUseInventory(sourceItem.OwnerId))) {
                        Absent(ExpeditionFactAvailabilityV1.Withheld);continue;
                    }
                    if(dest&&(vessel==null||!observation.MayUseInventory(vessel.OwnerId))) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                    bool outputField=key=="fill.output_lot.current"||key=="fill.transferred.pints.current";
                    // GPT's inspected normalization precedence: no absent-child permission subject and no pre-completion zero.
                    // Only the actual current output can authorize these fields; source/vessel rights are not substitutes.
                    if(outputField&&(string.IsNullOrEmpty(job?.OutputLotId)||PhysicalItemV1(s,observation,job.OutputLotId)==null
                        ||!PhysicalLotRightsV1(s,observation,job.OutputLotId))) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                    if(job==null) {
                        if(exact)throw new InvalidOperationException("Committed fill request has no required retained job.");
                        if(!KnownWorkControlTarget(s,ExpeditionSeat.Player,c))Absent(ExpeditionFactAvailabilityV1.Withheld);
                        else Absent();
                        continue;
                    }
                    var origin=WaterFillOriginV1(s,authority,job);
                    if(origin==null) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                    if(exact&&(start?origin.Id!=receipt.Id:CommandHistory.Read(receipt).Target!=job.Id))
                        throw new InvalidOperationException("Fill request is not bound to its selected job.");
                    if(definition.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval) {Absent(ExpeditionFactAvailabilityV1.NotRetained);continue;}
                    if(claim) {
                        if(key=="work.claim.ids"&&(sourceItem==null||!observation.MayUseInventory(sourceItem.OwnerId))) {
                            List(Array.Empty<string>());continue;
                        }
                        var required=s.Work.Reservations.SingleOrDefault(x=>x.Id==job.ReservationId);
                        if(required==null||required.JobId!=job.Id||required.LotId!=job.SourceLotId||required.Amount!=job.Amount)
                            throw new InvalidOperationException("Required fill claim is missing or inconsistent.");
                        var authorized=s.Work.Reservations.Where(x=>x.JobId==job.Id)
                            .Where(x=>s.InventoryLots.Any(item=>item.LotId==x.LotId&&observation.MayUseInventory(item.OwnerId)))
                            .OrderBy(x=>x.Id,StringComparer.Ordinal).ToArray();
                        if(key=="work.claim.ids") {List(authorized.Select(x=>x.Id));continue;}
                        if(authorized.Length==0) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                        if(key=="fill.source_id.current") {Present(ExpeditionValueV1.OfIdentity(required.LotId));continue;}
                        for(int i=0;i<authorized.Length;i++) {
                            var row=authorized[i];var lot=s.Work.Lots.SingleOrDefault(x=>x.Id==row.LotId);
                            if(lot==null)throw new InvalidOperationException("Authorized claim has no resource lot.");
                            var instance=new ExpeditionFactInstanceV1(ExpeditionFactInstanceKindV1.WorkClaim,i,row.Id);
                            if(key=="work.claim.status")Present(ExpeditionValueV1.OfReservationStatus(row.Status),instance:instance);
                            else Present(ExpeditionValueV1.OfQuantity(key=="work.claim.amount"?row.Amount:key=="work.claim.consumed"?row.ConsumedAmount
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
                    if(key=="fill.output_lot.current"||key=="fill.transferred.pints.current") {
                        if(job.Status!=WaterFillStatus.Complete||job.OutputLotId!=job.Id+".output")
                            throw new InvalidOperationException("Output is not the canonical completed fill child.");
                        var output=s.InventoryLots.SingleOrDefault(x=>x.LotId==job.OutputLotId);
                        if(output==null)throw new InvalidOperationException("Complete fill has no required output provenance.");
                        var lot=s.Work.Lots.Single(x=>x.Id==output.LotId);
                        if(output.ParentId!=job.SourceLotId||output.CreatedAmount!=job.Amount||output.CreatedAt!=job.EndedAt
                            ||lot.UnitId!=TestOnlyInventoryPolicy.WaterUnit)throw new InvalidOperationException("Fill output lineage is inconsistent.");
                        Present(key=="fill.output_lot.current"?ExpeditionValueV1.OfIdentity(output.LotId):ExpeditionValueV1.OfQuantity(output.CreatedAmount,lot.UnitId));
                        continue;
                    }
                    switch(key) {
                        case "work.id":Present(ExpeditionValueV1.OfIdentity(job.Id));break;
                        case "work.started_at":Present(ExpeditionValueV1.OfTime(job.StartedAt),origin);break;
                        case "work.status.current":Present(ExpeditionValueV1.OfWaterFillStatus(job.Status));break;
                        case "work.labor.current":case "work.retained.current":Present(ExpeditionValueV1.OfTime(job.Progress));break;
                        case "work.remaining.current":Present(ExpeditionValueV1.OfTime(CampGreens.Subtract(new RuleTime(60),job.Progress)));break;
                        case "fill.destination_id.current":Present(ExpeditionValueV1.OfIdentity(vessel.Id));break;
                        case "fill.reserved_capacity.current":Present(ExpeditionValueV1.OfQuantity(job.Pending?job.Amount:default,TestOnlyInventoryPolicy.WaterUnit));break;
                        case "fill.opening_in_use.current":Present(ExpeditionValueV1.OfBoolean(job.Status==WaterFillStatus.Working));break;
                        case "fill.ended_at.current":if(job.EndedAt.HasValue)Present(ExpeditionValueV1.OfTime(job.EndedAt.Value));else Absent();break;
                        default:throw new InvalidOperationException("Unmapped water-fill fact.");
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
