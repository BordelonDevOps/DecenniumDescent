#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
namespace Decennium.Foundation.Laboratory
{
    public enum ExpeditionAutomaticDispositionV1 { Rejected,Committed,Duplicate,Waiting }
    public enum ExpeditionAutomaticAdmissionDispositionV1 { Admitted,AlreadyCommitted,Unavailable }

    /// <summary>Identity within this bounded dispatch, not a payload or a new receipt.</summary>
    public sealed class ExpeditionAutomaticCandidateV1
    {
        public int Ordinal { get; }
        public string Actor { get; }
        public CommandKind Kind { get; }
        internal ExpeditionAutomaticCandidateV1(int ordinal,Command command)
        { Ordinal=ordinal;Actor=command.Actor;Kind=command.Kind; }
    }

    public sealed class ExpeditionAutomaticAdmissionV1
    {
        public ExpeditionAutomaticCandidateV1 Candidate { get; }
        public ExpeditionAutomaticAdmissionDispositionV1 Disposition { get; }
        public ExpeditionDiagnosticV1 Diagnostic { get; }
        public ExpeditionResultDetailAvailabilityV1 DetailAvailability { get; }
        internal ExpeditionAutomaticAdmissionV1(int ordinal,DefenderAdmissionAttemptV1 attempt)
            :this(ordinal,attempt,null,ExpeditionResultDetailAvailabilityV1.ProjectionUnavailable) { }
        internal ExpeditionAutomaticAdmissionV1(int ordinal,DefenderAdmissionAttemptV1 attempt,
            ExpeditionDiagnosticV1 diagnostic,ExpeditionResultDetailAvailabilityV1 detail)
        {
            Candidate=new ExpeditionAutomaticCandidateV1(ordinal,attempt.Command);
            Disposition=attempt.Admission.Status==CommandAdmissionStatus.Admitted?ExpeditionAutomaticAdmissionDispositionV1.Admitted
                :attempt.Admission.Status==CommandAdmissionStatus.AlreadyCommitted?ExpeditionAutomaticAdmissionDispositionV1.AlreadyCommitted
                :ExpeditionAutomaticAdmissionDispositionV1.Unavailable;
            // The carrier retains the actual native status internally. Its bare code does
            // not authorize revealing RuleDenied versus a protected preflight origin.
            bool denied=Disposition==ExpeditionAutomaticAdmissionDispositionV1.Unavailable;
            Diagnostic=denied?diagnostic??new ExpeditionDiagnosticV1(ExpeditionConstraintCodeV1.RequestUnavailable,null):null;
            DetailAvailability=denied?detail:ExpeditionResultDetailAvailabilityV1.Available;
        }
    }

    public sealed class ExpeditionAutomaticSubmissionV1
    {
        public int ApiVersion=>1;
        public long ObservedRevision=>AfterObservationRevision;
        public string Profile { get; }
        public bool TestOnly=>true;
        public ExpeditionActionResult Legacy { get; }
        public ExpeditionAutomaticDispositionV1 Disposition { get; }
        public DefenderDispatchStatus? DispatchStatus { get; }
        public long BeforeObservationRevision { get; }
        public long AfterObservationRevision { get; }
        public bool CoreExecutionReached=>Submission!=null;
        public IReadOnlyList<ExpeditionAutomaticAdmissionV1> Admissions { get; }
        public ExpeditionAutomaticCandidateV1 TerminalCandidate { get; }
        public ExpeditionAutomaticCandidateV1 ExecutedCommand { get; }
        public string ExecutedOperationId { get; }
        public ExpeditionSubmissionV1 Submission { get; }
        public ExpeditionDiagnosticV1 Diagnostic { get; }
        public ExpeditionResultDetailAvailabilityV1 DetailAvailability { get; }
        public ExpeditionContinuationV1 CurrentContinuation { get; }
        internal ExpeditionAutomaticSubmissionV1(SubmissionAttemptV1 attempt,string profile,ExpeditionSubmissionV1 submission,ExpeditionDiagnosticV1 diagnostic)
            :this(attempt,profile,submission,diagnostic,null) { }
        internal ExpeditionAutomaticSubmissionV1(SubmissionAttemptV1 attempt,string profile,ExpeditionSubmissionV1 submission,
            ExpeditionDiagnosticV1 diagnostic,IEnumerable<ExpeditionAutomaticAdmissionV1> admissions)
        {
            Profile=profile;Legacy=attempt.Legacy;BeforeObservationRevision=attempt.Before.Revision;AfterObservationRevision=attempt.After.Revision;
            DispatchStatus=attempt.Automatic?.Status;Submission=submission;Diagnostic=diagnostic;
            Disposition=Legacy.Response==ExpeditionResponse.Committed?ExpeditionAutomaticDispositionV1.Committed
                :Legacy.Response==ExpeditionResponse.Duplicate?ExpeditionAutomaticDispositionV1.Duplicate
                :Legacy.Response==ExpeditionResponse.Waiting?ExpeditionAutomaticDispositionV1.Waiting:ExpeditionAutomaticDispositionV1.Rejected;
            var actual=attempt.Automatic;
            Admissions=Array.AsReadOnly((admissions??(actual?.Admissions??Array.Empty<DefenderAdmissionAttemptV1>())
                .Select((x,i)=>new ExpeditionAutomaticAdmissionV1(i,x))).ToArray());
            bool identityUnavailable=false;
            ExpeditionAutomaticCandidateV1 Identity(Command command) {
                if(command==null)return null;
                for(int i=0;i<actual.Admissions.Count;i++)if(ReferenceEquals(actual.Admissions[i].Command,command))return Admissions[i].Candidate;
                identityUnavailable=true;return null;
            }
            TerminalCandidate=Identity(actual?.TerminalCandidate);ExecutedCommand=Identity(actual?.ExecutedCommand);
            ExecutedOperationId=submission?.MatchingReceiptRevision.HasValue==true?actual?.ExecutedCommand?.Id:null;
            DetailAvailability=identityUnavailable||Admissions.Any(x=>x.DetailAvailability==ExpeditionResultDetailAvailabilityV1.ProjectionUnavailable)
                ||submission?.DetailAvailability==ExpeditionResultDetailAvailabilityV1.ProjectionUnavailable?ExpeditionResultDetailAvailabilityV1.ProjectionUnavailable
                :attempt.HostFailure==HostSubmissionFailureV1.Authority||Admissions.Any(x=>x.DetailAvailability==ExpeditionResultDetailAvailabilityV1.Withheld)
                    ?ExpeditionResultDetailAvailabilityV1.Withheld
                :submission?.DetailAvailability??ExpeditionResultDetailAvailabilityV1.Available;
            CurrentContinuation=submission?.CurrentContinuation??new ExpeditionContinuationV1(ObservedRevision,Array.Empty<ExpeditionFactV1>());
        }
    }
}
#endif
