#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public enum TacticalAssessmentReadStatusV1
    {
        Available, Unavailable, NotAuthorized, StaleObservation, Unsupported,
        NotRetained, ProjectionUnavailable, VerificationUnavailable
    }

    /// <summary>A paid observation at its original revision, never a current enemy view.
    /// Non-available results withhold all identities and observation facts.</summary>
    public sealed class TacticalAssessmentResultV1
    {
        public TacticalAssessmentReadStatusV1 Status { get; }
        public long ObservedRevision { get; }
        public long? CommitRevision { get; }
        public string CommandId { get; }
        public string Actor { get; }
        public string Enemy { get; }
        public string Ally { get; }
        public RuleTime? AppliedAt { get; }
        public string ArmorCategory { get; }
        public bool? HasCover { get; }
        public TacticalAssessmentSourceContext SourceContext { get; }
        internal TacticalAssessmentResultV1(TacticalAssessmentReadStatusV1 status,long observedRevision,
            TacticalAssessmentRecord record=null)
        {
            Status=status;ObservedRevision=observedRevision;
            if(status!=TacticalAssessmentReadStatusV1.Available)record=null;
            CommitRevision=record?.AppliedRevision;CommandId=record?.Id??"";Actor=record?.SourceActorId??"";
            Enemy=record?.EnemyActorId??"";Ally=record?.AllyActorId??"";AppliedAt=record?.AppliedAt;
            ArmorCategory=record?.ArmorCategory??"";HasCover=record?.HasCover;SourceContext=record?.SourceContext;
        }
    }

    /// <summary>The trusted embedding host supplies two CURRENT grants: command authority
    /// and independently authorized character observation. Passing a command grant alone
    /// confers no observation right. Authority objects are host assertions, not credentials.
    /// The host serializes this adapter with other uses of its owning Simulation.</summary>
    public sealed class TacticalAssessmentResultsV1
    {
        private readonly Simulation simulation;
        private readonly object gate=new object();
        public TacticalAssessmentResultsV1(Simulation simulation)
        {this.simulation=simulation??throw new ArgumentNullException(nameof(simulation));}

        public TacticalAssessmentResultV1 Read(Authority currentCommandGrant,Authority currentObservationGrant,
            Command exactAssessment,long expectedObservationRevision)
        {
            lock(gate) {
                bool read=simulation.TryReadCurrentV1((Snapshot s,NativeReadContextV1 context,
                    Func<Authority,Command,NativeCommandAssessmentV1> assess)=> {
                    using var scope=ConditionResolutionScope.EnterRead(context,s);
                    TacticalAssessmentResultV1 Result(TacticalAssessmentReadStatusV1 status)
                        =>new TacticalAssessmentResultV1(status,s.Revision);
                    // Current observation/control is checked before even recognizing an
                    // existing receipt, stale request, selected profile or learned fact.
                    if(exactAssessment==null||currentCommandGrant==null||currentObservationGrant==null
                        ||currentCommandGrant.Principal!=currentObservationGrant.Principal
                        ||!currentCommandGrant.Controls(exactAssessment.Actor)
                        ||!currentObservationGrant.Controls(exactAssessment.Actor)
                        ||exactAssessment.Actor!=CampfireCommanderProfile.OwnerId
                        ||!s.Actors.Any(x=>x.Id==exactAssessment.Actor))
                        return Result(TacticalAssessmentReadStatusV1.NotAuthorized);
                    if(expectedObservationRevision!=s.Revision)return Result(TacticalAssessmentReadStatusV1.StaleObservation);
                    if(!CampfireCommanderProfile.IsSelected(s)||exactAssessment.Kind!=CommandKind.TacticalAssessment)
                        return Result(TacticalAssessmentReadStatusV1.Unsupported);
                    var native=assess(currentCommandGrant,exactAssessment);
                    if(native.Status!=NativeAssessmentStatusV1.AlreadyCommitted) {
                        var status=native.Status==NativeAssessmentStatusV1.Available?TacticalAssessmentReadStatusV1.NotRetained
                            :native.Status==NativeAssessmentStatusV1.ProjectionUnavailable?TacticalAssessmentReadStatusV1.ProjectionUnavailable
                            :native.Status==NativeAssessmentStatusV1.VerificationUnavailable?TacticalAssessmentReadStatusV1.VerificationUnavailable
                            :TacticalAssessmentReadStatusV1.Unavailable;
                        return Result(status);
                    }
                    var receipt=s.Receipts.SingleOrDefault(x=>x.Principal==currentCommandGrant.Principal
                        &&x.Id==exactAssessment.Id&&x.Fingerprint==exactAssessment.Fingerprint
                        &&x.Revision==native.MatchingReceiptRevision);
                    var record=s.TacticalAssessments.SingleOrDefault(x=>x.Id==exactAssessment.Id);
                    if(receipt==null||record==null||record.AppliedRevision!=receipt.Revision
                        ||record.SourceActorId!=exactAssessment.Actor||record.EnemyActorId!=exactAssessment.Target
                        ||record.AllyActorId!=exactAssessment.Combat?.WeaponId||record.SourceContext==null)
                        return Result(TacticalAssessmentReadStatusV1.ProjectionUnavailable);
                    // No fresh sight, range, equipment, ally-benefit state or native
                    // activation eligibility is queried after exact receipt recognition.
                    return new TacticalAssessmentResultV1(TacticalAssessmentReadStatusV1.Available,s.Revision,record);
                },out TacticalAssessmentResultV1 result);
                return read?result:new TacticalAssessmentResultV1(TacticalAssessmentReadStatusV1.ProjectionUnavailable,
                    simulation.Capture().Revision);
            }
        }
    }
}
#endif
