#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static string ResultProfileV1(Snapshot state)=>state.BishopEntry!=null?"TEST_ONLY.bishop-entry-v1"
            :state.PostRecoveryEncounter!=null?"TEST_ONLY.post-recovery-encounter-v1":Profile;

        /// <summary>Trusted existing operator route. Captures one actual dispatch before optional detail projection.</summary>
        public ExpeditionSubmissionV1 SubmitSessionCommandV1(Command command)
        {
            lock(gate) {
                var attempt=SubmitSessionCommandCapturedV1(command);
                return ProjectOperatorSubmissionV1(attempt);
            }
        }

        private ExpeditionSubmissionV1 ProjectOperatorSubmissionV1(SubmissionAttemptV1 attempt)
        {
            var diagnostic=SubmissionHostDiagnosticV1(attempt.HostFailure);
            var availability=attempt.HostFailure==HostSubmissionFailureV1.Authority
                ?ExpeditionResultDetailAvailabilityV1.Withheld:ExpeditionResultDetailAvailabilityV1.Available;
            if(attempt.NativeResult?.Outcome==Outcome.Rejected) {
                var origin=attempt.NativeResult.FailureConstraint;
                if(origin!=null&&AssessmentDiagnosticBindingsV1.TryGet(origin,out var code))
                    diagnostic=OperatorConstraintDisclosureV1(origin)
                        ?new ExpeditionDiagnosticV1(code,PublicAssessmentStageV1(attempt.NativeResult.FailureStage),ExpeditionFactAvailabilityV1.Immediate)
                        :new ExpeditionDiagnosticV1(ExpeditionConstraintCodeV1.RequestUnavailable,null);
                else if(ProtectedOperatorConstraintV1(attempt.Command,origin))
                    diagnostic=new ExpeditionDiagnosticV1(ExpeditionConstraintCodeV1.RequestUnavailable,null);
                else {
                    // Missing exact resolver-origin capture remains an explicit coverage
                    // defect. Never reconstruct it from the token or a second assessment.
                    diagnostic=new ExpeditionDiagnosticV1(ExpeditionConstraintCodeV1.RequestUnavailable,null);
                    availability=ExpeditionResultDetailAvailabilityV1.ProjectionUnavailable;
                }
            }
            IReadOnlyList<ExpeditionFactV1> facts=Array.Empty<ExpeditionFactV1>();
            bool supported=attempt.Grant!=null&&attempt.Command!=null
                &&(attempt.Command.Kind==CommandKind.AdvanceClock||attempt.Command.Kind==CommandKind.EndFixedEncounter);
            // Host admission and Core shape failures do not supply an accepted fact context.
            bool accepted=attempt.NativeResult!=null&&attempt.NativeResult.Outcome!=Outcome.Rejected;
            if(supported&&accepted) {
                try {
                    bool projected=simulation.TryReadCurrentV1((Snapshot current,NativeReadContextV1 context,
                        Func<Authority,Command,NativeCommandAssessmentV1> assess)=> {
                        if(current.Revision!=attempt.After.Revision)throw new InvalidOperationException("Submission projection left its transaction.");
                        var observed=ProjectOperatorAssessmentFactsV1(current,attempt.Command,attempt.NativeResult.Revision,false);
                        return attempt.NativeResult.Outcome==Outcome.Committed?ActualOperatorFactsV1(attempt,observed):observed;
                    },out IReadOnlyList<ExpeditionFactV1> projectedFacts);
                    facts=projected?projectedFacts:UnavailableOperatorFactsV1(attempt.Command.Kind,ExpeditionFactAvailabilityV1.ProjectionUnavailable);
                } catch(Exception) {
                    facts=UnavailableOperatorFactsV1(attempt.Command.Kind,ExpeditionFactAvailabilityV1.ProjectionUnavailable);
                }
                if(facts.Any(f=>f.Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable))
                    availability=ExpeditionResultDetailAvailabilityV1.ProjectionUnavailable;
            }
            return new ExpeditionSubmissionV1(attempt,ResultProfileV1(attempt.After),diagnostic,availability,facts);
        }

        private static ExpeditionDiagnosticV1 SubmissionHostDiagnosticV1(HostSubmissionFailureV1? failure)
        {
            if(!failure.HasValue)return null;
            var code=failure.Value switch {
                HostSubmissionFailureV1.Authority=>ExpeditionConstraintCodeV1.AuthorityUnavailable,
                HostSubmissionFailureV1.Operation=>ExpeditionConstraintCodeV1.OperationNotSelected,
                HostSubmissionFailureV1.Payload=>ExpeditionConstraintCodeV1.InvalidRequest,
                HostSubmissionFailureV1.ReceiptConflict=>ExpeditionConstraintCodeV1.CommandIdentityConflict,
                HostSubmissionFailureV1.Revision=>ExpeditionConstraintCodeV1.CommandRevisionStale,
                _=>ExpeditionConstraintCodeV1.TargetUnavailable
            };
            return new ExpeditionDiagnosticV1(code,ExpeditionDiagnosticStageV1.HostAdmission,ExpeditionFactAvailabilityV1.Immediate);
        }

        private static IReadOnlyList<ExpeditionFactV1> ActualOperatorFactsV1(SubmissionAttemptV1 attempt,IReadOnlyList<ExpeditionFactV1> observed)
        {
            var c=attempt.Command;var before=attempt.Before;var after=attempt.After;var native=attempt.NativeResult;
            var receipt=after.Receipts.Single(x=>x.Principal==attempt.Grant.Principal&&x.Id==c.Id&&x.Revision==native.Revision);
            var facts=new List<ExpeditionFactV1>(observed.Count);
            foreach(var fact in observed) {
                var definition=OperatorFactDefinitionsV1[fact.Key];
                if(definition.TemporalMeaning!=ExpeditionTemporalMeaningV1.AttemptInterval||fact.Key=="clock.elapsed.historical") {facts.Add(fact);continue;}
                ExpeditionValueV1 value=null;
                switch(fact.Key) {
                    case "clock.before":value=ExpeditionValueV1.OfTime(before.RuleClock);break;
                    case "clock.after":value=ExpeditionValueV1.OfTime(after.RuleClock);break;
                    case "clock.elapsed.actual":value=ExpeditionValueV1.OfTime(CampGreens.Subtract(after.RuleClock,before.RuleClock));break;
                    case "clock.request.until.actual":value=ExpeditionValueV1.OfTime(CampGreens.Add(before.RuleClock,new RuleTime(c.X,c.Y)));break;
                    case "clock.core.reached_at.actual":if(native.ReachedClock.HasValue)value=ExpeditionValueV1.OfTime(native.ReachedClock.Value);break;
                    case "clock.core.suspended.actual":value=ExpeditionValueV1.OfBoolean(native.IsSuspended);break;
                    case "encounter.closed.actual":
                        var closed=OperatorClosureForReceiptV1(after,receipt);
                        value=ExpeditionValueV1.OfBoolean(closed!=null&&before.Encounter!=null&&closed.Encounter.Id==before.Encounter.Id);break;
                    default:throw new InvalidOperationException("Missing actual operator field: "+fact.Key);
                }
                facts.Add(new ExpeditionFactV1(definition,value==null?ExpeditionFactAvailabilityV1.NotApplicable:ExpeditionFactAvailabilityV1.Immediate,
                    value,causes:value==null?null:new[]{new ExpeditionFactCauseV1(receipt.Id,receipt.Revision)}));
            }
            return Array.AsReadOnly(facts.ToArray());
        }

        /// <summary>Current authorized receipt/history read. Does not replay a failed attempt, reassess native eligibility or execute.</summary>
        public ExpeditionResultExplanationV1 ExplainSessionResultV1(Command exactCommand,long expectedObservationRevision)
        {
            lock(gate) {
                var s=simulation.Capture();var c=exactCommand;
                bool authorized=c!=null&&c.Actor==Hero;var grant=authorized?SessionCommandGrantV1(c):null;
                ExpeditionResultExplanationV1 Respond(ExpeditionResultExplanationDispositionV1 disposition,
                    ExpeditionConstraintCodeV1? code=null,ExpeditionDiagnosticStageV1? stage=null,long? receipt=null,
                    IEnumerable<ExpeditionFactV1> facts=null)
                    =>new ExpeditionResultExplanationV1(s.Revision,ResultProfileV1(s),authorized?c.Actor:"",authorized?(CommandKind?)c.Kind:null,
                        disposition,receipt.HasValue?c.Id:null,receipt,code.HasValue?new ExpeditionDiagnosticV1(code.Value,stage):null,facts);
                if(!authorized)return Respond(ExpeditionResultExplanationDispositionV1.NotAuthorized,ExpeditionConstraintCodeV1.AuthorityUnavailable,ExpeditionDiagnosticStageV1.HostAdmission);
                if(grant==null)return Respond(ExpeditionResultExplanationDispositionV1.Unavailable,ExpeditionConstraintCodeV1.OperationNotSelected,ExpeditionDiagnosticStageV1.HostAdmission);
                if(!ValidHostPayloadV1(s,c))return Respond(ExpeditionResultExplanationDispositionV1.Unavailable,ExpeditionConstraintCodeV1.InvalidRequest,ExpeditionDiagnosticStageV1.HostAdmission);
                // Core checks its current shape/authority before the read freshness fence.
                // It stops at receipts, never calling native eligibility or resolving rules.
                var native=simulation.AssessHostPreflightV1(grant,c,expectedObservationRevision);
                if(native.Status==NativeAssessmentStatusV1.StaleObservation)return Respond(ExpeditionResultExplanationDispositionV1.StaleObservation,
                    ExpeditionConstraintCodeV1.ObservationRevisionStale,ExpeditionDiagnosticStageV1.Observation);
                if(native.Status==NativeAssessmentStatusV1.AlreadyCommitted) {
                    bool projected=simulation.TryReadCurrentV1((Snapshot current,NativeReadContextV1 context,
                        Func<Authority,Command,NativeCommandAssessmentV1> assess)=>ProjectOperatorAssessmentFactsV1(current,c,native.MatchingReceiptRevision,false,true),
                        out IReadOnlyList<ExpeditionFactV1> facts);
                    if(!projected)facts=UnavailableOperatorFactsV1(c.Kind,ExpeditionFactAvailabilityV1.ProjectionUnavailable);
                    return Respond(projected?ExpeditionResultExplanationDispositionV1.Available:ExpeditionResultExplanationDispositionV1.ProjectionUnavailable,
                        receipt:native.MatchingReceiptRevision,facts:facts);
                }
                var origin=native.Constraint;
                bool noReceipt=native.Status==NativeAssessmentStatusV1.Available
                    ||origin?.SourcePath=="engine/com.decennium.foundation/Runtime/Core/Simulation.cs"
                        &&(origin.SourceLine==1564&&origin.NativeCode=="StaleRevision"
                            ||origin.SourceLine==1565&&origin.NativeCode=="UnknownActor"
                            ||origin.SourceLine==1567&&origin.NativeCode=="SessionCapacityReached");
                if(noReceipt)return Respond(ExpeditionResultExplanationDispositionV1.NotRetained);
                if(origin!=null&&OperatorConstraintDisclosureV1(origin)&&AssessmentDiagnosticBindingsV1.TryGet(origin,out var code))
                    return Respond(code==ExpeditionConstraintCodeV1.AuthorityUnavailable?ExpeditionResultExplanationDispositionV1.NotAuthorized
                        :ExpeditionResultExplanationDispositionV1.Unavailable,code,ExpeditionDiagnosticStageV1.CorePreflight);
                return Respond(ExpeditionResultExplanationDispositionV1.ProjectionUnavailable,
                    ExpeditionConstraintCodeV1.RequestUnavailable,null);
            }
        }
    }
}
#endif
