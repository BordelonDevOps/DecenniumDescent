#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
namespace Decennium.Foundation.Laboratory
{
    public enum ExpeditionSubmissionDispositionV1 { Rejected,Committed,Duplicate }
    public enum ExpeditionResultDetailAvailabilityV1 { Available,Withheld,ProjectionUnavailable }
    public enum ExpeditionResultExplanationDispositionV1 { Available,NotRetained,NotAuthorized,Unavailable,StaleObservation,ProjectionUnavailable }

    public sealed class ExpeditionContinuationV1
    {
        public long ObservedRevision { get; }
        public IReadOnlyList<ExpeditionFactV1> Facts { get; }
        internal ExpeditionContinuationV1(long revision,IEnumerable<ExpeditionFactV1> facts)
        { ObservedRevision=revision;Facts=Array.AsReadOnly(facts.Where(x=>x.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentContinuation).ToArray()); }
    }

    public sealed class ExpeditionSubmissionV1
    {
        public int ApiVersion=>1;
        public long ObservedRevision=>AfterObservationRevision;
        public string Profile { get; }
        public bool TestOnly=>true;
        public ExpeditionActionResult Legacy { get; }
        public ExpeditionSubmissionDispositionV1 Disposition { get; }
        public long BeforeObservationRevision { get; }
        public long AfterObservationRevision { get; }
        public bool CoreExecutionReached { get; }
        public long? NativeResultRevision { get; }
        public long? MatchingReceiptRevision { get; }
        public bool? NativeClockSuspended { get; }
        public ExpeditionDiagnosticV1 Diagnostic { get; }
        public ExpeditionResultDetailAvailabilityV1 DetailAvailability { get; }
        public IReadOnlyList<ExpeditionFactV1> Facts { get; }
        public ExpeditionContinuationV1 CurrentContinuation { get; }
        internal ExpeditionSubmissionV1(SubmissionAttemptV1 attempt,string profile,ExpeditionDiagnosticV1 diagnostic,
            ExpeditionResultDetailAvailabilityV1 availability,IEnumerable<ExpeditionFactV1> facts)
        {
            Profile=profile;Legacy=attempt.Legacy;BeforeObservationRevision=attempt.Before.Revision;AfterObservationRevision=attempt.After.Revision;
            Disposition=Legacy.Response==ExpeditionResponse.Committed?ExpeditionSubmissionDispositionV1.Committed
                :Legacy.Response==ExpeditionResponse.Duplicate?ExpeditionSubmissionDispositionV1.Duplicate:ExpeditionSubmissionDispositionV1.Rejected;
            CoreExecutionReached=attempt.NativeResult!=null;NativeResultRevision=attempt.NativeResult?.Revision;
            MatchingReceiptRevision=Disposition==ExpeditionSubmissionDispositionV1.Rejected?null:attempt.NativeResult?.Revision;
            NativeClockSuspended=attempt.NativeResult?.IsSuspended;Diagnostic=diagnostic;DetailAvailability=availability;
            Facts=Array.AsReadOnly((facts??Array.Empty<ExpeditionFactV1>()).ToArray());
            CurrentContinuation=new ExpeditionContinuationV1(ObservedRevision,Facts);
        }
    }

    public sealed class ExpeditionResultExplanationV1
    {
        public int ApiVersion=>1;
        public long ObservedRevision { get; }
        public string Profile { get; }
        public bool TestOnly=>true;
        public string Actor { get; }
        public CommandKind? Kind { get; }
        public ExpeditionResultExplanationDispositionV1 Disposition { get; }
        public string OperationId { get; }
        public long? MatchingReceiptRevision { get; }
        public ExpeditionDiagnosticV1 Diagnostic { get; }
        public ExpeditionResultDetailAvailabilityV1 DetailAvailability { get; }
        public IReadOnlyList<ExpeditionFactV1> Facts { get; }
        public ExpeditionContinuationV1 CurrentContinuation { get; }
        internal ExpeditionResultExplanationV1(long revision,string profile,string actor,CommandKind? kind,
            ExpeditionResultExplanationDispositionV1 disposition,string operationId=null,long? receipt=null,
            ExpeditionDiagnosticV1 diagnostic=null,IEnumerable<ExpeditionFactV1> facts=null)
        {
            ObservedRevision=revision;Profile=profile;Actor=actor;Kind=kind;Disposition=disposition;
            OperationId=operationId;MatchingReceiptRevision=receipt;Diagnostic=diagnostic;
            Facts=Array.AsReadOnly((facts??Array.Empty<ExpeditionFactV1>()).ToArray());
            DetailAvailability=disposition==ExpeditionResultExplanationDispositionV1.ProjectionUnavailable
                ||Facts.Any(f=>f.Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable)
                ?ExpeditionResultDetailAvailabilityV1.ProjectionUnavailable
                :disposition==ExpeditionResultExplanationDispositionV1.NotAuthorized?ExpeditionResultDetailAvailabilityV1.Withheld:ExpeditionResultDetailAvailabilityV1.Available;
            CurrentContinuation=new ExpeditionContinuationV1(revision,Facts);
        }
    }
}
#endif
