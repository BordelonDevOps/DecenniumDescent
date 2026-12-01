#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static CommandReceipt KnowledgeWorkOriginV1(Snapshot s,Authority authority,FormulaWorkRecord research,ManufacturingOrderRecord manufacture)
        {
            string id=research?.Id??manufacture.Id,prefix=research!=null?"formula.":"manufacture.order.";
            if(!id.StartsWith(prefix,StringComparison.Ordinal)||!long.TryParse(id.Substring(prefix.Length),NumberStyles.None,
                CultureInfo.InvariantCulture,out long revision)||revision<1||id!=prefix+revision.ToString(CultureInfo.InvariantCulture))
                throw new InvalidOperationException("Invalid canonical knowledge-work identity.");
            var origin=OwnFactReceiptV1(s,authority,revision);
            if(origin==null) {
                if(!s.Receipts.Any(x=>x.Revision==revision))throw new InvalidOperationException("Required knowledge-work origin is missing.");
                return null;
            }
            var command=CommandHistory.Read(origin);
            if(research!=null) {
                if(command.Kind!=CommandKind.StartFormulaResearch||command.Actor!=research.WorkerId||command.Target!=research.EvidenceId
                    ||SharedResearchFixture.RecipeForSelector(command.Y)!=research.RecipeId||research.Kind!=FormulaWorkKind.Research
                    ||command.X<0||command.X>1||research.MethodId!=(command.X==0?"method.sequence-analysis":"method.independent-comparison"))
                    throw new InvalidOperationException("Research origin does not bind the retained job.");
            } else if(command.Kind!=CommandKind.StartManufacturing||command.Actor!=manufacture.WorkerId||command.Target!=manufacture.RecipeId
                ||command.X!=manufacture.MaterialSet||command.Y!=manufacture.ExtraVials||manufacture.TakeTen
                ||s.ConnectedBatch==null||s.ConnectedBatch.OrderId!=manufacture.Id||s.ConnectedBatch.ChargeRevision!=revision)
                throw new InvalidOperationException("Manufacturing origin does not bind the retained batch.");
            return origin;
        }

        private static bool ManufacturingRecipeFactAccessV1(Snapshot s,Authority grant,string worker,string recipe)
        {
            if(recipe!=Recipe||!grant.MayUseInventory(worker)||!FormulaResearchRules.Knows(s,worker,recipe))return false;
            var source=QualitySource.ResolveSemantic("crafting",recipe);
            return source!=null&&source.Visibility==ContentVisibility.Public&&source.ViewerAccess==ContentViewerAccess.RequiresExistingKnowledge
                &&QualitySource.Supports(source,ContentOperation.Manufacture)&&QualitySource.Supports(source,ContentOperation.UseProducedItem);
        }

        private static AlchemyDoseRecord[] AuthorizedManufacturingOutputsV1(Snapshot s,Authority grant,string order)
        {
            var visible=new HashSet<string>(ProjectItems(s,grant).Select(x=>x.Id),StringComparer.Ordinal);
            return s.AlchemyDoses.Where(d=>d.OrderId==order&&(visible.Contains(d.Id)
                ||s.PortableEquipment.Any(p=>p.LinkKind==PortableLinkKind.AlchemyDose&&p.LinkedId==d.Id&&visible.Contains(p.Id)))).ToArray();
        }

        private IReadOnlyList<ExpeditionFactV1> ProjectKnowledgeWorkAssessmentFactsV1(Snapshot s,Command c,
            Authority observation,Authority authority,CommandReceipt receipt,bool conflict)
        {
            var facts=new List<ExpeditionFactV1>();
            bool research=c.Kind==CommandKind.StartFormulaResearch||c.Kind==CommandKind.PauseFormulaWork
                ||c.Kind==CommandKind.ResumeFormulaWork||c.Kind==CommandKind.CancelFormulaWork;
            bool start=c.Kind==CommandKind.StartFormulaResearch||c.Kind==CommandKind.StartManufacturing;
            bool control=research?c.Kind==CommandKind.PauseFormulaWork||c.Kind==CommandKind.CancelFormulaWork
                :c.Kind==CommandKind.PauseManufacturing||c.Kind==CommandKind.ResumeManufacturing||c.Kind==CommandKind.CancelManufacturing;
            bool exact=receipt!=null&&authority!=null&&receipt.Principal==authority.Principal&&receipt.Id==c.Id&&receipt.Fingerprint==c.Fingerprint;
            string id=start?(exact?(research?"formula.":"manufacture.order.")+receipt.Revision.ToString(CultureInfo.InvariantCulture):null):c.Target;
            var formula=research&&id!=null?s.FormulaWork.SingleOrDefault(x=>x.Id==id):null;
            var order=!research&&id!=null?s.ManufacturingOrders.SingleOrDefault(x=>x.Id==id):null;
            string worker=formula?.WorkerId??order?.WorkerId;
            var progress=formula?.Work??order?.Work;
            // A missing committed record must not masquerade as missing permission. Its actual own origin
            // still supplies the subject of current evidence/inventory permission, never a fabricated record.
            Command missingSource=null;
            if(progress==null&&exact&&id!=null) {
                string prefix=research?"formula.":"manufacture.order.";
                if(id.StartsWith(prefix,StringComparison.Ordinal)&&long.TryParse(id.Substring(prefix.Length),NumberStyles.None,CultureInfo.InvariantCulture,out long revision)) {
                    var own=OwnFactReceiptV1(s,authority,revision);
                    if(own!=null) {
                        var source=CommandHistory.Read(own);
                        if(source.Actor==c.Actor&&source.Kind==(research?CommandKind.StartFormulaResearch:CommandKind.StartManufacturing))missingSource=source;
                    }
                }
            }
            foreach(string key in KnowledgeWorkFactKeysV1(c.Kind)) {
                var definition=KnowledgeWorkFactDefinitionV1(c.Kind,key);
                void Absent(ExpeditionFactAvailabilityV1 a=ExpeditionFactAvailabilityV1.NotApplicable)=>facts.Add(new ExpeditionFactV1(definition,a));
                bool Current()=>definition.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentObservation
                    ||definition.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentContinuation;
                void Present(ExpeditionValueV1 value,CommandReceipt cause=null,ExpeditionFactInstanceV1 instance=null)
                    =>facts.Add(new ExpeditionFactV1(definition,Current()?ExpeditionFactAvailabilityV1.ObservedCurrent:ExpeditionFactAvailabilityV1.Retained,
                        value,causes:Current()||cause==null?null:new[]{new ExpeditionFactCauseV1(cause.Id,cause.Revision)},instance:instance));
                void List(IEnumerable<string> values,CommandReceipt cause=null)
                    =>facts.Add(new ExpeditionFactV1(definition,Current()?ExpeditionFactAvailabilityV1.ObservedCurrent:ExpeditionFactAvailabilityV1.Retained,
                        values:values.Select(ExpeditionValueV1.OfIdentity),causes:Current()||cause==null?null:new[]{new ExpeditionFactCauseV1(cause.Id,cause.Revision)}));
                try {
                    if(conflict||receipt!=null&&!exact||!OwnPhysicalActorV1(s,observation,c.Actor)||control&&!WorkControlSelected(s)
                        ||worker!=null&&worker!=c.Actor||formula!=null&&formula.Kind!=FormulaWorkKind.Research) {
                        Absent(ExpeditionFactAvailabilityV1.Withheld);continue;
                    }
                    bool outcome=key.StartsWith("research.",StringComparison.Ordinal)||key.StartsWith("manufacture.",StringComparison.Ordinal);
                    bool clock=key.StartsWith("manufacture.continuation.clock.",StringComparison.Ordinal);
                    bool pendingCause=key=="manufacture.continuation.original_cause_id";
                    if(outcome&&!clock) {
                        bool permission=research?policy.ResearchOutcomeFactAccessV1(formula?.WorkerId??missingSource?.Actor,
                            formula?.RecipeId??(missingSource==null?null:SharedResearchFixture.RecipeForSelector(missingSource.Y)),
                            formula?.EvidenceId??missingSource?.Target,formula?.MethodId??(missingSource?.X==0?"method.sequence-analysis":null))
                            :s.ConnectedBatch?.OrderId==id&&(order!=null||missingSource!=null)
                                &&ManufacturingRecipeFactAccessV1(s,observation,order?.WorkerId??missingSource.Actor,order?.RecipeId??missingSource.Target);
                        if(!permission) {
                            Absent(ExpeditionFactAvailabilityV1.Withheld);continue;
                        }
                        if(pendingCause||key=="manufacture.quality.current"&&order!=null&&order.Status==ManufacturingStatus.AwaitingChoice&&order.Quality==CraftQuality.Exceptional) {
                            if(order==null) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                            if(OwnedQualityOrder(s,observation,s.Revision,order.Id)==null) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                        }
                    }
                    bool claim=key.StartsWith("work.claim.",StringComparison.Ordinal)||key.StartsWith("manufacture.settlement.claim.",StringComparison.Ordinal);
                    var claims=id==null?Array.Empty<ResourceReservation>():s.Work.Reservations.Where(x=>x.JobId==id
                        &&s.InventoryLots.Any(item=>item.LotId==x.LotId&&observation.MayUseInventory(item.OwnerId))).OrderBy(x=>x.Id,StringComparer.Ordinal).ToArray();
                    if(claim&&key!="work.claim.ids"&&claims.Length==0
                        &&(order==null||!TestOnlySharedWorldPolicy.ManufacturingFactClaimOwnerV1(s,order,observation))) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                    bool specimen=key.StartsWith("manufacture.specimen.",StringComparison.Ordinal);
                    if(specimen&&(s.BloodSpecimen==null||!s.InventoryLots.Any(x=>x.LotId==s.BloodSpecimen.LotId&&observation.MayUseInventory(x.OwnerId)))) {
                        Absent(ExpeditionFactAvailabilityV1.Withheld);continue;
                    }
                    bool output=key.StartsWith("manufacture.output.",StringComparison.Ordinal);
                    var outputs=output&&order!=null?AuthorizedManufacturingOutputsV1(s,observation,order.Id):Array.Empty<AlchemyDoseRecord>();
                    if(output&&key!="manufacture.output.ids"&&outputs.Length==0) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                    if(progress==null) {
                        if(exact)throw new InvalidOperationException("Committed knowledge-work request has no retained job.");
                        if(!start||!KnownTarget(s,ExpeditionSeat.Player,c))Absent(ExpeditionFactAvailabilityV1.Withheld);else Absent();
                        continue;
                    }
                    if(!WorkControlSelected(s)&&!ProjectWork(s,observation).Any(x=>x.Id==id&&x.ActorId==worker)) {
                        Absent(ExpeditionFactAvailabilityV1.Withheld);continue;
                    }
                    var origin=KnowledgeWorkOriginV1(s,authority,formula,order);
                    if(origin==null) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                    if(exact&&(start?origin.Id!=receipt.Id:CommandHistory.Read(receipt).Target!=id))
                        throw new InvalidOperationException("Knowledge-work request does not bind the selected job.");
                    if(specimen)TestOnlySharedWorldPolicy.ValidateManufacturingFactSpecimenV1(s,order);
                    if(definition.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval) {Absent(ExpeditionFactAvailabilityV1.NotRetained);continue;}
                    if(pendingCause) {
                        var continuation=s.ManufacturingAdvance;
                        if(continuation==null) {Absent();continue;}
                        var cause=OwnFactReceiptV1(s,authority,continuation.CommandRevision);
                        if(cause==null) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                        if(cause.Id!=continuation.CommandId)throw new InvalidOperationException("Manufacturing continuation cause is inconsistent.");
                        Present(ExpeditionValueV1.OfIdentity(cause.Id));continue;
                    }
                    CommandReceipt settlement=null;
                    bool terminal=order!=null&&(order.Status==ManufacturingStatus.Complete||order.Status==ManufacturingStatus.Cancelled);
                    if(definition.TemporalMeaning==ExpeditionTemporalMeaningV1.ResolvingCommit) {
                        if(!terminal) {Absent();continue;}
                        var batch=s.ConnectedBatch;
                        if(batch==null||batch.OrderId!=order.Id||batch.SettlementRevision<=batch.ChargeRevision
                            ||batch.Disposition!=ConnectedSpecimenDisposition.Returned&&batch.Disposition!=ConnectedSpecimenDisposition.Consumed)
                            throw new InvalidOperationException("Terminal manufacturing batch has no exact settlement.");
                        settlement=EconomyReportCauseV1(s,batch.ChargeRevision,batch.SettlementRevision);
                    }
                    if(claim) {
                        if(order!=null)TestOnlySharedWorldPolicy.ValidateManufacturingFactClaimsV1(s,order,observation);
                        if(key=="work.claim.ids") {List(claims.Select(x=>x.Id));continue;}
                        for(int i=0;i<claims.Length;i++) {
                            var row=claims[i];var lot=s.Work.Lots.SingleOrDefault(x=>x.Id==row.LotId);
                            if(lot==null)throw new InvalidOperationException("Authorized knowledge-work claim has no resource lot.");
                            Present(key=="work.claim.status"?ExpeditionValueV1.OfReservationStatus(row.Status)
                                :ExpeditionValueV1.OfQuantity(key.EndsWith(".consumed",StringComparison.Ordinal)?row.ConsumedAmount
                                    :key.EndsWith(".released",StringComparison.Ordinal)?row.ReleasedAmount:key=="work.claim.amount"?row.Amount:row.RemainingAmount,lot.UnitId),
                                settlement,new ExpeditionFactInstanceV1(ExpeditionFactInstanceKindV1.WorkClaim,i,row.Id));
                        }
                        continue;
                    }
                    if(key.StartsWith("work.booking.",StringComparison.Ordinal)) {
                        var bookings=s.Work.WorkerIntervals.Where(x=>x.JobId==id&&x.WorkerId==worker).OrderBy(x=>x.Start).ThenBy(x=>x.Id,StringComparer.Ordinal).ToArray();
                        if(key=="work.booking.ids") {List(bookings.Select(x=>x.Id));continue;}
                        if(bookings.Length==0) {Absent();continue;}
                        for(int i=0;i<bookings.Length;i++) {
                            var row=bookings[i];Present(key=="work.booking.start"?ExpeditionValueV1.OfTime(row.Start)
                                :key=="work.booking.end"?ExpeditionValueV1.OfTime(row.End):ExpeditionValueV1.OfBoolean(row.End>s.RuleClock),
                                instance:new ExpeditionFactInstanceV1(ExpeditionFactInstanceKindV1.WorkBooking,i,row.Id));
                        }
                        continue;
                    }
                    if(output) {
                        if(key=="manufacture.output.ids") {List(outputs.Select(x=>x.Id),settlement);continue;}
                        for(int i=0;i<outputs.Length;i++) {
                            var row=outputs[i];Present(key=="manufacture.output.created_at"?ExpeditionValueV1.OfTime(row.CreatedAt)
                                :ExpeditionValueV1.OfInteger(key=="manufacture.output.maximum_structural_hp"?row.MaximumHp:row.Hp),
                                settlement,new ExpeditionFactInstanceV1(ExpeditionFactInstanceKindV1.ManufacturingOutput,i,row.Id));
                        }
                        continue;
                    }
                    if(key.StartsWith("research.check.",StringComparison.Ordinal)) {
                        if(formula.Status!=FormulaWorkStatus.Success&&formula.Status!=FormulaWorkStatus.Failure||key=="research.check.second_die.current"&&formula.Second==0) {Absent();continue;}
                        Present(ExpeditionValueV1.OfInteger(key=="research.check.first_die.current"?formula.First:key=="research.check.second_die.current"?formula.Second:formula.Natural));continue;
                    }
                    if(key.StartsWith("manufacture.check.",StringComparison.Ordinal)||key=="manufacture.quality.current") {
                        if(order.Status!=ManufacturingStatus.AwaitingChoice&&order.Status!=ManufacturingStatus.Complete
                            ||key=="manufacture.check.second_die.current"&&order.Second==0) {Absent();continue;}
                        Present(key=="manufacture.quality.current"?ExpeditionValueV1.OfCraftQuality(order.Quality)
                            :ExpeditionValueV1.OfInteger(key=="manufacture.check.first_die.current"?order.First:key=="manufacture.check.second_die.current"?order.Second:order.Natural));continue;
                    }
                    if(key=="manufacture.settlement.choice"||key=="manufacture.settlement.retained_catalyst_index"
                        ||key=="manufacture.settlement.xp_awarded"||key=="manufacture.settlement.mishap_code") {
                        if(order.Status!=ManufacturingStatus.Complete||key=="manufacture.settlement.retained_catalyst_index"&&order.RetainedCatalyst<0
                            ||key=="manufacture.settlement.mishap_code"&&order.Mishap==0) {Absent();continue;}
                        Present(key=="manufacture.settlement.choice"?ExpeditionValueV1.OfCraftQualityChoice(order.Choice)
                            :ExpeditionValueV1.OfInteger(key=="manufacture.settlement.retained_catalyst_index"?order.RetainedCatalyst
                                :key=="manufacture.settlement.xp_awarded"?order.XpAward:order.Mishap),settlement);continue;
                    }
                    switch(key) {
                        case "work.id":Present(ExpeditionValueV1.OfIdentity(id));break;
                        case "work.started_at":Present(ExpeditionValueV1.OfTime(formula?.StartedAt??order.StartedAt),origin);break;
                        case "work.status.current":Present(research?ExpeditionValueV1.OfFormulaWorkStatus(formula.Status):ExpeditionValueV1.OfManufacturingStatus(order.Status));break;
                        case "work.labor.current":Present(ExpeditionValueV1.OfTime(progress.Labor));break;
                        case "work.retained.current":Present(ExpeditionValueV1.OfTime(progress.Retained));break;
                        case "work.remaining.current":Present(ExpeditionValueV1.OfTime(progress.Remaining));break;
                        case "work.completed_phases":Present(ExpeditionValueV1.OfInteger(progress.CompletedPhases));break;
                        case "work.partial_phase":Present(ExpeditionValueV1.OfTime(progress.Partial));break;
                        case "research.recipe_id":Present(ExpeditionValueV1.OfIdentity(formula.RecipeId),origin);break;
                        case "research.evidence_id":Present(ExpeditionValueV1.OfIdentity(formula.EvidenceId),origin);break;
                        case "research.method_id":Present(ExpeditionValueV1.OfIdentity(formula.MethodId),origin);break;
                        case "research.previous_attempt_id":if(formula.PreviousAttemptId=="")Absent();else Present(ExpeditionValueV1.OfIdentity(formula.PreviousAttemptId),origin);break;
                        case "research.known.current":Present(ExpeditionValueV1.OfBoolean(FormulaResearchRules.Knows(s,worker,formula.RecipeId)));break;
                        case "manufacture.recipe_id":Present(ExpeditionValueV1.OfIdentity(order.RecipeId),origin);break;
                        case "manufacture.material_set":Present(ExpeditionValueV1.OfInteger(order.MaterialSet),origin);break;
                        case "manufacture.supplementary_vials_reserved":Present(ExpeditionValueV1.OfInteger(order.ExtraVials),origin);break;
                        case "manufacture.stabilized_at.current":if(order.StabilizedAt.HasValue)Present(ExpeditionValueV1.OfTime(order.StabilizedAt.Value));else Absent();break;
                        case "manufacture.specimen.disposition":case "manufacture.specimen.disposition.current":Present(ExpeditionValueV1.OfConnectedSpecimenDisposition(s.ConnectedBatch.Disposition),settlement);break;
                        case "manufacture.settlement.revision":Present(ExpeditionValueV1.OfInteger(s.ConnectedBatch.SettlementRevision),settlement);break;
                        default:throw new InvalidOperationException("Unmapped research/manufacturing fact: "+key);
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
