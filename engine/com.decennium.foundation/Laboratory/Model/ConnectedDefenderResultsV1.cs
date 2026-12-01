#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        public ExpeditionSubmissionV1 SubmitDefenderIntimidatingPresenceV1(Authority grant,Command command)
        {
            lock(gate)return ProjectCommandSubmissionV1(SubmitDefenderIntimidatingPresenceCapturedV1(grant,command),null,true);
        }

        public ExpeditionSubmissionV1 SubmitDefenderSanctuaryV1(Authority grant,Command command)
        {
            lock(gate)return ProjectCommandSubmissionV1(SubmitDefenderSanctuaryCapturedV1(grant,command),null,true);
        }

        private bool TryProjectResultConstraintV1(Snapshot current,SubmissionAttemptV1 attempt,Authority observation,
            bool restrictedDefender,out ExpeditionConstraintCodeV1 code)
        {
            return TryProjectExecutionConstraintV1(current,attempt.Grant,observation,
                attempt.NativeResult.FailureCommandV1??attempt.Command,attempt.NativeResult.FailureConstraint,restrictedDefender,out code);
        }

        private bool TryProjectExecutionConstraintV1(Snapshot current,Authority grant,Authority observation,Command command,
            NativeCommandConstraintV1 origin,bool restrictedDefender,out ExpeditionConstraintCodeV1 code)
        {
            code=ExpeditionConstraintCodeV1.RequestUnavailable;
            if(origin==null)return false;
            if(!restrictedDefender)return TryProjectAssessmentConstraintV1(current,grant,observation,command,origin,out code);
            // Trusted control alone grants no ordinary actor, inventory or target view.
            if(!AssessmentDiagnosticBindingsV1.TryGet(origin,out code))return false;
            if(origin.SourcePath!="engine/com.decennium.foundation/Runtime/Core/Simulation.cs"||!OperatorConstraintDisclosureV1(origin))
                code=ExpeditionConstraintCodeV1.RequestUnavailable;
            return true;
        }

        public ExpeditionResultExplanationV1 ExplainDefenderResultV1(Authority grant,Command exactCommand,long expectedObservationRevision)
        {
            lock(gate) {
                var s=simulation.Capture();var c=exactCommand;
                bool authorized=LaterDefenderController.HasGrant(grant)&&c?.Actor==TestOnlySharedWorldPolicy.LaterDefenderId;
                bool explicitRoute=authorized&&(c.Kind==CommandKind.UseIntimidatingPresence||c.Kind==CommandKind.RespondSanctuary);
                bool supported=authorized&&(explicitRoute
                    ?c.Kind==CommandKind.UseIntimidatingPresence?s.ConnectedFrightened:s.ConnectedClericCasting
                    :AutomaticDefenderAssessmentKindV1(c.Kind)&&((ICommandAdmissionPolicy)policy).SupportsAdmission(c.Kind));
                ExpeditionResultExplanationV1 Respond(ExpeditionResultExplanationDispositionV1 disposition,
                    ExpeditionConstraintCodeV1? code=null,ExpeditionDiagnosticStageV1? stage=null,long? receipt=null,IEnumerable<ExpeditionFactV1> facts=null)
                    =>new ExpeditionResultExplanationV1(s.Revision,ResultProfileV1(s),authorized?c.Actor:"",authorized?(CommandKind?)c.Kind:null,
                        disposition,receipt.HasValue?c.Id:null,receipt,code.HasValue?new ExpeditionDiagnosticV1(code.Value,stage):null,facts);
                if(!authorized)return Respond(ExpeditionResultExplanationDispositionV1.NotAuthorized,ExpeditionConstraintCodeV1.AuthorityUnavailable,ExpeditionDiagnosticStageV1.HostAdmission);
                if(!supported)return Respond(ExpeditionResultExplanationDispositionV1.Unavailable,ExpeditionConstraintCodeV1.OperationNotSelected,ExpeditionDiagnosticStageV1.HostAdmission);
                if(explicitRoute&&!ValidHostPayloadV1(s,c))return Respond(ExpeditionResultExplanationDispositionV1.Unavailable,ExpeditionConstraintCodeV1.InvalidRequest,ExpeditionDiagnosticStageV1.HostAdmission);
                var effective=explicitRoute?grant:LaterDefenderController.DefenderAuthority();
                // Do not invoke the controller's fresh context/eligibility, Plan or admission.
                var native=simulation.AssessHostPreflightV1(effective,c,expectedObservationRevision);
                if(native.Status==NativeAssessmentStatusV1.StaleObservation)return Respond(ExpeditionResultExplanationDispositionV1.StaleObservation,
                    ExpeditionConstraintCodeV1.ObservationRevisionStale,ExpeditionDiagnosticStageV1.Observation);
                if(native.Status==NativeAssessmentStatusV1.AlreadyCommitted) {
                    bool projected=simulation.TryReadCurrentV1((Snapshot current,NativeReadContextV1 context,
                        Func<Authority,Command,NativeCommandAssessmentV1> assess)=> {
                        using var conditions=ConditionResolutionScope.EnterRead(context,current);
                        var receipt=current.Receipts.Single(x=>x.Principal==effective.Principal&&x.Id==c.Id&&x.Revision==native.MatchingReceiptRevision);
                        return ProjectResultFactsV1(current,c,null,effective,receipt,null,true);
                    },out IReadOnlyList<ExpeditionFactV1> facts);
                    if(!projected)facts=UnavailableRequestedFactsV1(c,ExpeditionFactAvailabilityV1.ProjectionUnavailable,false,false);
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
                if(origin!=null&&AssessmentDiagnosticBindingsV1.TryGet(origin,out var code)) {
                    if(origin.SourcePath!="engine/com.decennium.foundation/Runtime/Core/Simulation.cs"||!OperatorConstraintDisclosureV1(origin))
                        code=ExpeditionConstraintCodeV1.RequestUnavailable;
                    return Respond(code==ExpeditionConstraintCodeV1.AuthorityUnavailable?ExpeditionResultExplanationDispositionV1.NotAuthorized
                        :ExpeditionResultExplanationDispositionV1.Unavailable,code,code==ExpeditionConstraintCodeV1.RequestUnavailable?null:ExpeditionDiagnosticStageV1.CorePreflight);
                }
                return Respond(ExpeditionResultExplanationDispositionV1.ProjectionUnavailable,ExpeditionConstraintCodeV1.RequestUnavailable);
            }
        }

        public ExpeditionAutomaticSubmissionV1 AdvanceAutomaticDefenderV1()
        {
            lock(gate) {
                var attempt=AdvanceAutomaticDefenderCapturedV1();
                return ProjectAutomaticSubmissionV1(attempt);
            }
        }

        private ExpeditionAutomaticSubmissionV1 ProjectAutomaticSubmissionV1(SubmissionAttemptV1 attempt)
        {
            var observation=attempt.Route==SubmissionRouteV1.FerryAutomatic?SeatGrant(ExpeditionSeat.FerryOpponent):null;
            var submission=attempt.NativeResult==null?null:ProjectCommandSubmissionV1(attempt,observation,attempt.Route==SubmissionRouteV1.LaterAutomatic);
            var admissions=(attempt.Automatic?.Admissions??Array.Empty<DefenderAdmissionAttemptV1>())
                .Select((item,ordinal)=>ProjectAutomaticAdmissionV1(attempt,item,ordinal,observation)).ToArray();
            return new ExpeditionAutomaticSubmissionV1(attempt,ResultProfileV1(attempt.After),submission,
                SubmissionHostDiagnosticV1(attempt.HostFailure),admissions);
        }

        private ExpeditionAutomaticAdmissionV1 ProjectAutomaticAdmissionV1(SubmissionAttemptV1 attempt,
            DefenderAdmissionAttemptV1 item,int ordinal,Authority observation)
        {
            if(item.Admission.Status==CommandAdmissionStatus.Admitted||item.Admission.Status==CommandAdmissionStatus.AlreadyCommitted)
                return new ExpeditionAutomaticAdmissionV1(ordinal,item);
            ExpeditionDiagnosticV1 diagnostic=null;
            var detail=ExpeditionResultDetailAvailabilityV1.ProjectionUnavailable;
            bool projected=simulation.TryReadCurrentV1((Snapshot current,NativeReadContextV1 context,
                Func<Authority,Command,NativeCommandAssessmentV1> assess)=> {
                using var conditions=ConditionResolutionScope.EnterRead(context,current);
                if(current.Revision!=attempt.After.Revision)return false;
                if(!TryProjectExecutionConstraintV1(current,attempt.Grant,observation,
                    item.Admission.FailureCommandV1??item.Command,item.Admission.FailureConstraint,
                    attempt.Route==SubmissionRouteV1.LaterAutomatic,out var code))return false;
                diagnostic=new ExpeditionDiagnosticV1(code,PublicAssessmentStageV1(item.Admission.FailureStage),ExpeditionFactAvailabilityV1.Immediate);
                detail=code==ExpeditionConstraintCodeV1.RequestUnavailable?ExpeditionResultDetailAvailabilityV1.Withheld
                    :ExpeditionResultDetailAvailabilityV1.Available;
                return true;
            },out bool success);
            return projected&&success?new ExpeditionAutomaticAdmissionV1(ordinal,item,diagnostic,detail)
                :new ExpeditionAutomaticAdmissionV1(ordinal,item);
        }
    }
}
#endif
