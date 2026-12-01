#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public enum ExpeditionAssessmentDispositionV1
    { Available, AlreadyCommitted, Unavailable, NotAuthorized, StaleObservation, VerificationUnavailable, ProjectionUnavailable }
    public enum ExpeditionConstraintCodeV1 { InvalidRequest, OperationNotSelected, AuthorityUnavailable, CommandIdentityConflict, CommandRevisionStale, ObservationRevisionStale, TargetUnavailable, ChoicePending, ChoiceUnavailable, TurnRequired, ContextRequired, ActorUnavailable, HandsUnavailable, ActorBusy, AllowanceUnavailable, RangeConstraint, PathUnavailable, InventoryAccessUnavailable, OwnedResourceUnavailable, EquipmentRequired, WorkStateRequired, PrerequisiteRequired, RechargeRequired, WindowUnavailable, TimingConstraint, CapacityConstraint, RequestUnavailable, VerificationUnavailable, ProjectionUnavailable, ExecutionUnavailable }
    public enum ExpeditionDiagnosticStageV1 { Observation, HostAdmission, CorePreflight, NativeEligibility, NativeContinuation, CommitValidation, Verification, Projection }
    public enum ExpeditionFactAvailabilityV1
    { Immediate, Retained, NotRetained, NotApplicable, Withheld, ProjectionUnavailable, ObservedCurrent }

    public sealed class ExpeditionDiagnosticV1
    {
        public ExpeditionConstraintCodeV1 Code { get; }
        public ExpeditionDiagnosticStageV1? Stage { get; }
        public ExpeditionFactAvailabilityV1 StageAvailability { get; }
        internal ExpeditionDiagnosticV1(ExpeditionConstraintCodeV1 code, ExpeditionDiagnosticStageV1? stage,
            ExpeditionFactAvailabilityV1 stageAvailability=ExpeditionFactAvailabilityV1.ObservedCurrent)
        {
            Code=code;
            Stage=code==ExpeditionConstraintCodeV1.RequestUnavailable?null:stage;
            StageAvailability=Stage.HasValue?stageAvailability:ExpeditionFactAvailabilityV1.Withheld;
        }
    }

    public sealed class ExpeditionAssessmentV1
    {
        public int ApiVersion => 1;
        public long ObservedRevision { get; }
        public string Profile { get; }
        public bool TestOnly => true;
        public string Actor { get; }
        public CommandKind? Kind { get; }
        public bool Supported { get; }
        public ExpeditionAssessmentDispositionV1 Disposition { get; }
        public bool Admissible => Disposition==ExpeditionAssessmentDispositionV1.Available;
        public bool? InitialEligibility { get; }
        public bool? CommitFeasibility { get; }
        public long? MatchingReceiptRevision { get; }
        public ExpeditionDiagnosticV1 Diagnostic { get; }
        public IReadOnlyList<ExpeditionFactV1> KnownFacts { get; }
        public IReadOnlyList<ExpeditionConditionalObligationV1> ConditionalObligations { get; }
        internal ExpeditionAssessmentV1(long revision,string profile,string actor,CommandKind? kind,bool supported,
            ExpeditionAssessmentDispositionV1 disposition,ExpeditionDiagnosticV1 diagnostic=null,
            bool? initialEligibility=null,bool? commitFeasibility=null,long? matchingReceiptRevision=null,
            IEnumerable<ExpeditionFactV1> knownFacts=null,IEnumerable<ExpeditionConditionalObligationV1> conditionalObligations=null)
        {
            ObservedRevision=revision;Profile=profile;Actor=actor;Kind=kind;Supported=supported;
            Disposition=disposition;Diagnostic=diagnostic;
            // No current protected-origin binding independently permits these fields.
            // Null versus false must not reveal the withheld enforcement boundary.
            // Other origins still require their own disclosure checks at the caller.
            bool protectedOrigin=diagnostic?.Code==ExpeditionConstraintCodeV1.RequestUnavailable;
            InitialEligibility=protectedOrigin?null:initialEligibility;
            CommitFeasibility=protectedOrigin?null:commitFeasibility;
            MatchingReceiptRevision=matchingReceiptRevision;
            var facts=(knownFacts??Array.Empty<ExpeditionFactV1>()).ToArray();
            var obligations=(conditionalObligations??Array.Empty<ExpeditionConditionalObligationV1>()).ToArray();
            if(facts.Any(x=>x==null)||obligations.Any(x=>x==null))throw new ArgumentException("Projection collections cannot contain null.");
            KnownFacts=Array.AsReadOnly(facts);ConditionalObligations=Array.AsReadOnly(obligations);
        }
    }
}
#endif
