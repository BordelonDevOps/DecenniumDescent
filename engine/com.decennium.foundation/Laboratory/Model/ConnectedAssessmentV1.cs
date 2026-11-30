#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        public ExpeditionAssessmentV1 AssessCommandV1(ExpeditionSeat seat, Command command,
            long expectedObservationRevision)
        {
            lock (gate) {
                var observed=simulation.Capture();
                string profile=observed.BishopEntry!=null?"TEST_ONLY.bishop-entry-v1"
                    :observed.PostRecoveryEncounter!=null?"TEST_ONLY.post-recovery-encounter-v1":Profile;
                var grant=SeatCommandGrant(observed,seat,command);
                bool authorized=grant!=null && command!=null && grant.Controls(command.Actor);
                bool supported=false;
                ExpeditionAssessmentV1 Respond(ExpeditionAssessmentDispositionV1 disposition,
                    ExpeditionConstraintCodeV1? code=null,ExpeditionDiagnosticStageV1? stage=null,
                    bool? eligible=null,bool? feasible=null,long? receipt=null)
                    => new ExpeditionAssessmentV1(observed.Revision,profile,authorized?command.Actor:"",
                        authorized?(CommandKind?)command.Kind:null,supported,disposition,
                        code.HasValue?new ExpeditionDiagnosticV1(code.Value,stage):null,eligible,feasible,receipt);
                ExpeditionAssessmentV1 ProjectionFailure()
                    => Respond(ExpeditionAssessmentDispositionV1.ProjectionUnavailable,
                        ExpeditionConstraintCodeV1.ProjectionUnavailable,ExpeditionDiagnosticStageV1.Projection);
                if(!authorized)return Respond(ExpeditionAssessmentDispositionV1.NotAuthorized,
                    ExpeditionConstraintCodeV1.AuthorityUnavailable,ExpeditionDiagnosticStageV1.HostAdmission);
                if(!ExposedCommand(observed,seat,command.Kind))return Respond(ExpeditionAssessmentDispositionV1.Unavailable,
                    ExpeditionConstraintCodeV1.OperationNotSelected,ExpeditionDiagnosticStageV1.HostAdmission);
                supported=true;
                grant=SubmissionGrantAfterHostPrefixV1(observed,seat,command,grant);
                if(!ValidHostPayloadV1(observed,command))return Respond(ExpeditionAssessmentDispositionV1.Unavailable,
                    ExpeditionConstraintCodeV1.InvalidRequest,ExpeditionDiagnosticStageV1.HostAdmission);
                if(expectedObservationRevision!=observed.Revision)return Respond(ExpeditionAssessmentDispositionV1.StaleObservation,
                    ExpeditionConstraintCodeV1.ObservationRevisionStale,ExpeditionDiagnosticStageV1.Observation);
                var previous=observed.Receipts.FirstOrDefault(x=>x.Principal==grant.Principal && x.Id==command.Id);
                if(previous==null && command.ExpectedRevision!=observed.Revision)
                    return Respond(ExpeditionAssessmentDispositionV1.Unavailable,
                        ExpeditionConstraintCodeV1.CommandRevisionStale,ExpeditionDiagnosticStageV1.HostAdmission);

                bool projected=simulation.TryReadCurrentV1((Snapshot current,NativeReadContextV1 context,
                    Func<Authority,Command,NativeCommandAssessmentV1> assess)=> {
                    using var conditions=ConditionResolutionScope.EnterRead(context,current);
                    if(previous==null && !KnownTarget(current,seat,command))
                        return Respond(ExpeditionAssessmentDispositionV1.Unavailable,
                            ExpeditionConstraintCodeV1.TargetUnavailable,ExpeditionDiagnosticStageV1.HostAdmission);
                    // Core current authority precedes disclosure of either a matching retry
                    // or a conflict. Exact retries do not run fresh gameplay eligibility.
                    var native=assess(grant,command);
                    if(native.Status==NativeAssessmentStatusV1.AlreadyCommitted)
                        return Respond(ExpeditionAssessmentDispositionV1.AlreadyCommitted,receipt:native.MatchingReceiptRevision);
                    if(native.Status==NativeAssessmentStatusV1.VerificationUnavailable)
                        return Respond(ExpeditionAssessmentDispositionV1.VerificationUnavailable,
                            ExpeditionConstraintCodeV1.VerificationUnavailable,ExpeditionDiagnosticStageV1.Verification);
                    if(native.Status==NativeAssessmentStatusV1.Available)
                        return Respond(ExpeditionAssessmentDispositionV1.Available,
                            eligible:native.InitialEligibility,feasible:native.CommitFeasibility);
                    if(native.Status==NativeAssessmentStatusV1.ProjectionUnavailable
                        ||native.Status==NativeAssessmentStatusV1.Unsupported)return ProjectionFailure();
                    if(!AssessmentDiagnosticBindingsV1.TryGet(native.Constraint,out var code))return ProjectionFailure();
                    var stage=code==ExpeditionConstraintCodeV1.RequestUnavailable
                        ?(ExpeditionDiagnosticStageV1?)null:native.Status==NativeAssessmentStatusV1.Rejected
                            ?ExpeditionDiagnosticStageV1.CorePreflight:ExpeditionDiagnosticStageV1.NativeEligibility;
                    return Respond(code==ExpeditionConstraintCodeV1.AuthorityUnavailable
                        ?ExpeditionAssessmentDispositionV1.NotAuthorized:ExpeditionAssessmentDispositionV1.Unavailable,
                        code,stage,native.InitialEligibility,native.CommitFeasibility);
                },out ExpeditionAssessmentV1 result);
                return projected?result:ProjectionFailure();
            }
        }
    }
}
#endif
