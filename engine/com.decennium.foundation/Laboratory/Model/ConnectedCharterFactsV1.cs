#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static CommandReceipt OwnCharterReceiptV1(Snapshot s,Authority authority,long revision,CommandKind kind,string target,string id=null)
        {
            var receipt=OwnFactReceiptV1(s,authority,revision);
            if(receipt==null) {
                if(!s.Receipts.Any(x=>x.Revision==revision))throw new InvalidOperationException("Required charter receipt is missing.");
                return null;
            }
            var command=CommandHistory.Read(receipt);
            if(command.Kind!=kind||command.Actor!=Hero||command.Target!=target||id!=null&&receipt.Id!=id)
                throw new InvalidOperationException("Charter receipt does not bind its retained record.");
            return receipt;
        }

        private static void RequireAgreementLinksV1(Snapshot s,NextCharterAgreementRecord agreement)
        {
            var plan=s.NextCharterPlans.SingleOrDefault(x=>x.Id==agreement.PlanId);var close=s.ExpeditionEpisodeClose;
            if(plan?.Report==null||close==null||close.CloseRevision!=agreement.PriorCloseRevision
                ||plan.PriorCloseRevision!=close.CloseRevision||plan.Report.Revision!=agreement.PlanReportRevision
                ||plan.Terms.BindingKey!=agreement.Terms.PlanTerms.BindingKey)
                throw new InvalidOperationException("Required retained agreement predecessor is missing or inconsistent.");
        }

        private static string PlanSupplyUnitV1(Snapshot s,Authority observation,NextCharterSupplyObservation supply)
        {
            string unit=null;
            foreach(string id in supply.Lots.Select(x=>x.LotId).Append(supply.RootId).Distinct(StringComparer.Ordinal)) {
                if(PhysicalItemV1(s,observation,id)==null)return null;
                var inventory=s.InventoryLots.SingleOrDefault(x=>x.LotId==id);var lot=s.Work.Lots.SingleOrDefault(x=>x.Id==id);
                if(!OwnedPhysicalLotUnitV1(s,observation,inventory,lot))return null;
                if(unit!=null&&unit!=lot.UnitId)throw new InvalidOperationException("Plan supply mixes native units.");
                unit=lot.UnitId;
            }
            return unit;
        }

        private IReadOnlyList<ExpeditionFactV1> ProjectCharterAssessmentFactsV1(Snapshot s,Command c,
            Authority observation,Authority authority,CommandReceipt receipt,bool conflict)
        {
            var facts=new List<ExpeditionFactV1>();
            bool exactReceipt=receipt!=null&&authority!=null&&receipt.Principal==authority.Principal&&receipt.Id==c.Id&&receipt.Fingerprint==c.Fingerprint;
            foreach(string key in CharterFactKeysV1(c.Kind)) {
                var definition=CharterFactDefinitionV1(c.Kind,key);
                void Absent(ExpeditionFactAvailabilityV1 a=ExpeditionFactAvailabilityV1.NotApplicable)=>facts.Add(new ExpeditionFactV1(definition,a));
                void Present(ExpeditionValueV1 value,CommandReceipt cause=null,ExpeditionFactInstanceV1 instance=null)
                {
                    bool current=definition.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentObservation;
                    facts.Add(new ExpeditionFactV1(definition,current?ExpeditionFactAvailabilityV1.ObservedCurrent:ExpeditionFactAvailabilityV1.Retained,
                        value,causes:current||cause==null?null:new[]{new ExpeditionFactCauseV1(cause.Id,cause.Revision)},instance:instance));
                }
                try {
                    if(conflict||!OwnPhysicalActorV1(s,observation,c.Actor)||c.Actor!=Hero) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                    string target=c.Kind==CommandKind.StartNextCharterPlan?TestOnlyNextCharterPlanProfile.VersionId
                        :c.Kind==CommandKind.AcceptNextCharter?TestOnlyNextCharterAgreementProfile.OfferId
                        :c.Kind==CommandKind.StartCharterAttempt?TestOnlyNextCharterAgreementProfile.CharterId:s.CharterAttempt?.Id??(exactReceipt?c.Target:null);
                    if(c.Target!=target) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                    if(key=="charter.outcome.current") {
                        var actual=s.CharterAttempt;
                        if(actual==null) {
                            if(exactReceipt)throw new InvalidOperationException("Committed charter history has no required attempt.");
                            Absent();continue;
                        }
                        if(!ProjectWork(s,observation).Any(x=>x.Id==actual.Id&&x.ActorId==Hero)) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                        Present(ExpeditionValueV1.OfCharterAttemptOutcome(actual.Outcome));continue;
                    }
                    bool permission=c.Kind==CommandKind.StartNextCharterPlan?policy.PlanReportAccessV1(s,null)
                        :c.Kind==CommandKind.AcceptNextCharter?policy.AgreementReportAccessV1(s,null):policy.CharterReportAccessV1(s,null);
                    if(!permission) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                    if(key.StartsWith("plan.report.supply.",StringComparison.Ordinal)
                        &&!policy.PlanFactSupplyRootsV1().Any(id=>PhysicalItemV1(s,observation,id)!=null&&PhysicalLotRightsV1(s,observation,id))) {
                        Absent(ExpeditionFactAvailabilityV1.Withheld);continue;
                    }
                    if(receipt==null) {Absent();continue;}
                    if(authority==null||receipt.Principal!=authority.Principal||receipt.Id!=c.Id||receipt.Fingerprint!=c.Fingerprint) {
                        Absent(ExpeditionFactAvailabilityV1.Withheld);continue;
                    }
                    if(OwnCharterReceiptV1(s,authority,receipt.Revision,c.Kind,c.Target,c.Id)==null) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                    if(c.Kind==CommandKind.StartNextCharterPlan) {
                        var plan=s.NextCharterPlans.SingleOrDefault(x=>x.StartRevision==receipt.Revision);
                        if(plan==null||plan.WorkerId!=Hero||plan.Id!="next-charter.plan."+receipt.Revision.ToString(CultureInfo.InvariantCulture))
                            throw new InvalidOperationException("Required exact planning record is missing or inconsistent.");
                        if(s.ExpeditionEpisodeClose==null||s.ExpeditionEpisodeClose.CloseRevision!=plan.PriorCloseRevision)
                            throw new InvalidOperationException("Required planning close is missing or inconsistent.");
                        if(!policy.PlanReportAccessV1(s,plan)) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                        var passage=s.Receipts.SingleOrDefault(x=>x.Revision==plan.PassageRevision);
                        if(passage==null)throw new InvalidOperationException("Required retained passage receipt is missing.");
                        var walked=CommandHistory.Read(passage);var terms=plan.Terms;
                        if(walked.Kind!=CommandKind.BeginWorldStep||walked.Actor!=terms.PassageWitnessId||walked.Target!="walk"
                            ||walked.X!=terms.ApproachX-terms.StageX||walked.Y!=terms.ApproachY-terms.StageY
                            ||plan.PassageRevision>s.ExpeditionEpisodeClose.SourceRevision)
                            throw new InvalidOperationException("Retained passage does not bind the selected planning evidence.");
                        switch(key) {
                            case "plan.id":Present(ExpeditionValueV1.OfIdentity(plan.Id),receipt);continue;
                            case "plan.started_at":Present(ExpeditionValueV1.OfTime(plan.StartedAt),receipt);continue;
                            case "plan.status.current":Present(ExpeditionValueV1.OfNextCharterPlanStatus(plan.Status));continue;
                            case "plan.remaining.current":Present(ExpeditionValueV1.OfTime(plan.Work.Remaining));continue;
                            case "plan.status.after_attempt":case "plan.remaining.after_attempt":Absent(ExpeditionFactAvailabilityV1.NotRetained);continue;
                        }
                        var report=plan.Report;
                        if(report==null) {
                            if(plan.Status==NextCharterPlanStatus.CompletedConditional)throw new InvalidOperationException("Completed planning record has no report.");
                            Absent();continue;
                        }
                        if(plan.Status!=NextCharterPlanStatus.CompletedConditional||!report.Matches(terms))
                            throw new InvalidOperationException("Planning report does not match its terminal record.");
                        var cause=EconomyReportCauseV1(s,plan.StartRevision,report.Revision);
                        if(key.StartsWith("plan.report.supply.",StringComparison.Ordinal)) {
                            int ordinal=0;
                            foreach(var supply in report.Supplies) {
                                string unit=PlanSupplyUnitV1(s,observation,supply);if(unit==null)continue;
                                var instance=new ExpeditionFactInstanceV1(ExpeditionFactInstanceKindV1.PlanSupply,ordinal++,supply.RootId);
                                Present(key=="plan.report.supply.root_id"?ExpeditionValueV1.OfIdentity(supply.RootId)
                                    :ExpeditionValueV1.OfQuantity(supply.ReadyAvailable,unit),cause,instance);
                            }
                            if(ordinal==0)Absent(ExpeditionFactAvailabilityV1.Withheld);
                            continue;
                        }
                        ExpeditionValueV1 value;
                        switch(key) {
                            case "plan.report.at":value=ExpeditionValueV1.OfTime(report.At);break;
                            case "plan.report.revision":value=ExpeditionValueV1.OfInteger(report.Revision);break;
                            case "plan.report.walkable":value=ExpeditionValueV1.OfBoolean(report.Walkable);break;
                            case "plan.report.scout_capable":value=ExpeditionValueV1.OfBoolean(report.ScoutCapable);break;
                            case "plan.report.scout_at_stage":value=ExpeditionValueV1.OfBoolean(report.ScoutAtStage);break;
                            case "plan.report.hazard_safety_established":value=ExpeditionValueV1.OfBoolean(report.HazardSafetyEstablished);break;
                            case "plan.report.departure_permitted":value=ExpeditionValueV1.OfBoolean(report.DeparturePermitted);break;
                            case "plan.report.pressure.knowledge":value=ExpeditionValueV1.OfRepresentationKnowledgeV1(report.Pressure.HasValue);break;
                            case "plan.report.strain.knowledge":value=ExpeditionValueV1.OfRepresentationKnowledgeV1(report.Strain.HasValue);break;
                            case "plan.report.rest_debt.knowledge":value=ExpeditionValueV1.OfRepresentationKnowledgeV1(report.RestDebt.HasValue);break;
                            case "plan.report.occupied":value=ExpeditionValueV1.OfBoolean(report.Occupied);break;
                            case "plan.report.path_reserved":value=ExpeditionValueV1.OfBoolean(report.PathReserved);break;
                            case "plan.report.tactical_transition":value=ExpeditionValueV1.OfBoolean(report.TacticalTransition);break;
                            case "plan.report.approach_access.state":value=ExpeditionValueV1.OfNullableBooleanStateV1(report.ApproachAccess);break;
                            case "plan.report.can_carry.state":value=ExpeditionValueV1.OfNullableBooleanStateV1(report.CanCarry);break;
                            case "plan.report.burdened.state":value=ExpeditionValueV1.OfNullableBooleanStateV1(report.Burdened);break;
                            case "plan.report.actual_pounds":
                                if(!report.ActualPounds.HasValue) {Absent(ExpeditionFactAvailabilityV1.NotRetained);continue;}
                                value=ExpeditionValueV1.OfQuantity(report.ActualPounds.Value,ExpeditionQuantityDimensionV1.MassPounds);break;
                            case "plan.report.actual_load":
                                if(!report.ActualLoad.HasValue) {Absent(ExpeditionFactAvailabilityV1.NotRetained);continue;}
                                value=ExpeditionValueV1.OfQuantity(report.ActualLoad.Value,ExpeditionQuantityDimensionV1.PrintedLoad);break;
                            case "plan.report.actual_pounds.knowledge":value=ExpeditionValueV1.OfRepresentationKnowledgeV1(report.ActualPounds.HasValue);break;
                            case "plan.report.actual_load.knowledge":value=ExpeditionValueV1.OfRepresentationKnowledgeV1(report.ActualLoad.HasValue);break;
                            default:throw new InvalidOperationException("Unmapped planning fact.");
                        }
                        Present(value,cause);continue;
                    }
                    var agreement=s.NextCharterAgreement;
                    if(c.Kind==CommandKind.AcceptNextCharter) {
                        if(agreement==null||agreement.CommandId!=receipt.Id||agreement.AcceptedRevision!=receipt.Revision||agreement.ActorId!=Hero)
                            throw new InvalidOperationException("Required exact charter agreement is missing or inconsistent.");
                        RequireAgreementLinksV1(s,agreement);
                        if(!policy.AgreementReportAccessV1(s,agreement)) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                        if(key=="agreement.departure.executed") {Absent(ExpeditionFactAvailabilityV1.NotRetained);continue;}
                        ExpeditionValueV1 value;
                        switch(key) {
                            case "agreement.charter_id":value=ExpeditionValueV1.OfIdentity(agreement.Terms.CharterId);break;
                            case "agreement.accepted_at":value=ExpeditionValueV1.OfTime(agreement.AcceptedAt);break;
                            case "agreement.plan_id":value=ExpeditionValueV1.OfIdentity(agreement.PlanId);break;
                            case "agreement.plan_report_revision":value=ExpeditionValueV1.OfInteger(agreement.PlanReportRevision);break;
                            case "agreement.prior_close_revision":value=ExpeditionValueV1.OfInteger(agreement.PriorCloseRevision);break;
                            case "agreement.observed_at":value=ExpeditionValueV1.OfTime(agreement.Observation.At);break;
                            case "agreement.observed_scout_ready":value=ExpeditionValueV1.OfBoolean(agreement.Observation.ScoutAtStage);break;
                            case "agreement.status.current":value=ExpeditionValueV1.OfNextCharterAgreementStatus(agreement.StatusAt(s.RuleClock));break;
                            default:throw new InvalidOperationException("Unmapped agreement fact.");
                        }
                        Present(value,receipt);continue;
                    }
                    var attempt=s.CharterAttempt;
                    if(attempt==null||attempt.Id!="charter.attempt."+attempt.Admitted.Revision.ToString(CultureInfo.InvariantCulture))
                        throw new InvalidOperationException("Required native charter attempt is missing or inconsistent.");
                    if(agreement==null||attempt.CharterId!=agreement.Terms.CharterId||attempt.AgreementRevision!=agreement.AcceptedRevision
                        ||attempt.PlanId!=agreement.PlanId||attempt.CloseRevision!=agreement.PriorCloseRevision)
                        throw new InvalidOperationException("Required attempt agreement is missing or inconsistent.");
                    RequireAgreementLinksV1(s,agreement);
                    if(!policy.CharterReportAccessV1(s,attempt)) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                    var admitted=OwnCharterReceiptV1(s,authority,attempt.Admitted.Revision,CommandKind.StartCharterAttempt,attempt.CharterId,attempt.Admitted.CommandId);
                    if(admitted==null) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                    bool start=c.Kind==CommandKind.StartCharterAttempt;
                    var bound=start?attempt.Admitted:attempt.Observed;
                    if(bound==null||bound.CommandId!=receipt.Id||bound.Revision!=receipt.Revision)
                        throw new InvalidOperationException("Requested charter event is missing or inconsistent.");
                    switch(key) {
                        case "charter.id":Present(ExpeditionValueV1.OfIdentity(attempt.Id),admitted);continue;
                        case "charter.charter_id":Present(ExpeditionValueV1.OfIdentity(attempt.CharterId),admitted);continue;
                        case "charter.agreement_revision":Present(ExpeditionValueV1.OfInteger(attempt.AgreementRevision),admitted);continue;
                        case "charter.admission.strain":Present(ExpeditionValueV1.OfInteger(attempt.Admission.Strain),admitted);continue;
                        case "charter.admission.rest_debt":Present(ExpeditionValueV1.OfBoolean(attempt.Admission.RestDebtOwed),admitted);continue;
                    }
                    if(key.StartsWith("charter.event.",StringComparison.Ordinal)) {
                        int ordinal=0;
                        foreach(var entry in attempt.Events.Where(x=>x.CommandId==receipt.Id&&x.Revision==receipt.Revision)) {
                            var instance=new ExpeditionFactInstanceV1(ExpeditionFactInstanceKindV1.CharterEvent,ordinal++,attempt.Id);
                            Present(key=="charter.event.kind"?ExpeditionValueV1.OfCharterAttemptEventKind(entry.Kind)
                                :key=="charter.event.command_id"?ExpeditionValueV1.OfIdentity(entry.CommandId)
                                :key=="charter.event.revision"?ExpeditionValueV1.OfInteger(entry.Revision):ExpeditionValueV1.OfTime(entry.At),receipt,instance);
                        }
                        if(ordinal==0)throw new InvalidOperationException("Required exact request events are missing.");
                        continue;
                    }
                    var observed=attempt.Observation;
                    if(observed==null)throw new InvalidOperationException("Observed event has no retained observation.");
                    ExpeditionValueV1 observationValue;
                    switch(key) {
                        case "charter.observation.method":observationValue=ExpeditionValueV1.OfCharterApproachMethodV1(observed.MethodId);break;
                        case "charter.observation.x":observationValue=ExpeditionValueV1.OfInteger(observed.X);break;
                        case "charter.observation.y":observationValue=ExpeditionValueV1.OfInteger(observed.Y);break;
                        case "charter.observation.stage_walkable":observationValue=ExpeditionValueV1.OfBoolean(observed.StageSurfaceWalkable);break;
                        case "charter.observation.approach_walkable":observationValue=ExpeditionValueV1.OfBoolean(observed.ApproachSurfaceWalkable);break;
                        case "charter.observation.permission_version":observationValue=ExpeditionValueV1.OfIdentity(observed.PermissionVersionId);break;
                        case "charter.observation.hidden_established":observationValue=ExpeditionValueV1.OfBoolean(observed.HiddenConditionsEstablished);break;
                        case "charter.observation.future_passage_established":observationValue=ExpeditionValueV1.OfBoolean(observed.FuturePassageEstablished);break;
                        default:throw new InvalidOperationException("Unmapped charter observation fact.");
                    }
                    Present(observationValue,receipt);
                } catch(Exception ex) when(ex is ArgumentException||ex is InvalidOperationException||ex is OverflowException) {
                    Absent(ExpeditionFactAvailabilityV1.ProjectionUnavailable);
                }
            }
            return Array.AsReadOnly(facts.ToArray());
        }
    }
}
#endif
