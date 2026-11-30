#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static ExpeditionDiagnosticStageV1? PublicAssessmentStageV1(NativeAssessmentEnforcementStageV1? stage)
        {
            switch(stage) {
                case NativeAssessmentEnforcementStageV1.CorePreflight:return ExpeditionDiagnosticStageV1.CorePreflight;
                case NativeAssessmentEnforcementStageV1.NativeEligibility:return ExpeditionDiagnosticStageV1.NativeEligibility;
                case NativeAssessmentEnforcementStageV1.NativeContinuation:return ExpeditionDiagnosticStageV1.NativeContinuation;
                case NativeAssessmentEnforcementStageV1.CommitValidation:return ExpeditionDiagnosticStageV1.CommitValidation;
                default:return null;
            }
        }

        private static bool TryProjectAssessmentConstraintV1(Snapshot state,Authority grant,Command command,
            NativeCommandConstraintV1 constraint,out ExpeditionConstraintCodeV1 code)
        {
            // Accepted exact origin: PUBLIC_DENIAL_VOCABULARY_PROPOSAL /nativeMappings/234.
            // OWN_ACTOR and OWN_ITEMS use the established owned-club view predicate.
            if(constraint?.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs"
                &&constraint.SourceLine==253&&constraint.NativeCode=="ClubNotHeld") {
                string weapon=command.Combat?.WeaponId;
                bool own=grant.Controls(command.Actor) && (weapon=="" || state.Clubs.Any(x=>x.Id==weapon
                    &&grant.MayUseInventory(x.OwnerId)&&grant.Controls(x.CustodianId)));
                code=own?ExpeditionConstraintCodeV1.EquipmentRequired:ExpeditionConstraintCodeV1.RequestUnavailable;
                return true;
            }
            return AssessmentDiagnosticBindingsV1.TryGet(constraint,out code);
        }

        private static bool OperatorConstraintDisclosureV1(NativeCommandConstraintV1 constraint)
        {
            if(constraint.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedLaterEncounter.cs")
                return constraint.SourceLine==62&&constraint.NativeCode=="InvalidWorldAdvance";
            if(constraint.SourcePath!="engine/com.decennium.foundation/Runtime/Core/Simulation.cs")return false;
            switch(constraint.SourceLine) {
                case 1313:return constraint.NativeCode=="InvalidCommand";
                case 1320:return constraint.NativeCode=="UnexpectedCombatPayload";
                case 1327:return constraint.NativeCode=="UnexpectedCommandPayload";
                case 1328:return constraint.NativeCode=="CommandFingerprintTooLong";
                case 1329:return constraint.NativeCode=="UnexpectedConsecratePayload";
                case 1422:return constraint.NativeCode=="NotAuthorized";
                case 1439:return constraint.NativeCode=="NotAuthorized";
                case 1563:return constraint.NativeCode=="CommandIdConflict";
                case 1564:return constraint.NativeCode=="StaleRevision";
                default:return false;
            }
        }

        /// <summary>Trusted host assessment of the existing operator routes. The embedding
        /// host must bind this separately from player seats, as with SubmitSessionCommand.
        /// Clock/world permission supplies no character, inventory or pending-choice view.</summary>
        public ExpeditionAssessmentV1 AssessSessionCommandV1(Command command,long expectedObservationRevision)
        {
            lock(gate) {
                var observed=simulation.Capture();
                string profile=observed.BishopEntry!=null?"TEST_ONLY.bishop-entry-v1"
                    :observed.PostRecoveryEncounter!=null?"TEST_ONLY.post-recovery-encounter-v1":Profile;
                bool authorized=command!=null&&command.Actor==Hero;
                var grant=authorized?SessionCommandGrantV1(command):null;
                bool supported=grant!=null;
                bool factsCoherent=false,conflictingReceipt=false;
                long? factReceiptRevision=null;
                System.Collections.Generic.IReadOnlyList<ExpeditionFactV1> Facts(ExpeditionAssessmentDispositionV1 disposition)
                {
                    if(!authorized||!supported)return Array.Empty<ExpeditionFactV1>();
                    if(!factsCoherent||disposition==ExpeditionAssessmentDispositionV1.NotAuthorized)
                        return UnavailableOperatorFactsV1(command.Kind,ExpeditionFactAvailabilityV1.Withheld);
                    bool projected=simulation.TryReadCurrentV1((Snapshot current,NativeReadContextV1 context,
                        Func<Authority,Command,NativeCommandAssessmentV1> assess)=>
                            ProjectOperatorAssessmentFactsV1(current,command,factReceiptRevision,conflictingReceipt),
                        out System.Collections.Generic.IReadOnlyList<ExpeditionFactV1> facts);
                    return projected?facts:UnavailableOperatorFactsV1(command.Kind,ExpeditionFactAvailabilityV1.ProjectionUnavailable);
                }

                ExpeditionAssessmentV1 Respond(ExpeditionAssessmentDispositionV1 disposition,
                    ExpeditionConstraintCodeV1? code=null,ExpeditionDiagnosticStageV1? stage=null,
                    bool? eligible=null,bool? feasible=null,long? receipt=null)
                    =>new ExpeditionAssessmentV1(observed.Revision,profile,authorized?command.Actor:"",
                        authorized?(CommandKind?)command.Kind:null,supported,disposition,
                        code.HasValue?new ExpeditionDiagnosticV1(code.Value,stage):null,eligible,feasible,receipt,
                        Facts(disposition),authorized&&supported&&disposition!=ExpeditionAssessmentDispositionV1.NotAuthorized
                            ?command.Kind==CommandKind.AdvanceClock?ClockObligationsV1:CloseObligationsV1:null);
                ExpeditionAssessmentV1 ProjectionFailure()
                    =>Respond(ExpeditionAssessmentDispositionV1.ProjectionUnavailable,
                        ExpeditionConstraintCodeV1.ProjectionUnavailable,ExpeditionDiagnosticStageV1.Projection);
                if(!authorized)return Respond(ExpeditionAssessmentDispositionV1.NotAuthorized,
                    ExpeditionConstraintCodeV1.AuthorityUnavailable,ExpeditionDiagnosticStageV1.HostAdmission);
                if(!supported)return Respond(ExpeditionAssessmentDispositionV1.Unavailable,
                    ExpeditionConstraintCodeV1.OperationNotSelected,ExpeditionDiagnosticStageV1.HostAdmission);
                if(!ValidHostPayloadV1(observed,command))return Respond(ExpeditionAssessmentDispositionV1.Unavailable,
                    ExpeditionConstraintCodeV1.InvalidRequest,ExpeditionDiagnosticStageV1.HostAdmission);
                if(expectedObservationRevision!=observed.Revision)return Respond(ExpeditionAssessmentDispositionV1.StaleObservation,
                    ExpeditionConstraintCodeV1.ObservationRevisionStale,ExpeditionDiagnosticStageV1.Observation);
                factsCoherent=true;
                var previous=observed.Receipts.FirstOrDefault(x=>x.Principal==grant.Principal&&x.Id==command.Id);
                conflictingReceipt=previous!=null;
                if(previous==null) {
                    if(command.ExpectedRevision!=observed.Revision)return Respond(ExpeditionAssessmentDispositionV1.Unavailable,
                        ExpeditionConstraintCodeV1.CommandRevisionStale,ExpeditionDiagnosticStageV1.HostAdmission);
                    if(!SessionTargetAllowedV1(observed,command))return Respond(ExpeditionAssessmentDispositionV1.Unavailable,
                        ExpeditionConstraintCodeV1.TargetUnavailable,ExpeditionDiagnosticStageV1.HostAdmission);
                }
                // Core retains current authority before conflict/receipt recognition and
                // owns the read context. Exact retry bypasses fresh gameplay/target checks.
                var native=simulation.AssessCommandFactsV1(grant,command,expectedObservationRevision);
                if(native.Status==NativeAssessmentStatusV1.AlreadyCommitted) {
                    factReceiptRevision=native.MatchingReceiptRevision;conflictingReceipt=false;
                    return Respond(ExpeditionAssessmentDispositionV1.AlreadyCommitted,receipt:native.MatchingReceiptRevision);
                }
                if(native.Status==NativeAssessmentStatusV1.Available)
                    return Respond(ExpeditionAssessmentDispositionV1.Available,eligible:native.InitialEligibility,
                        feasible:native.CommitFeasibility);
                if(native.Status==NativeAssessmentStatusV1.VerificationUnavailable)
                    return Respond(ExpeditionAssessmentDispositionV1.VerificationUnavailable,
                        ExpeditionConstraintCodeV1.VerificationUnavailable,ExpeditionDiagnosticStageV1.Verification);
                if(native.Status==NativeAssessmentStatusV1.ProjectionUnavailable
                    ||native.Status==NativeAssessmentStatusV1.Unsupported)return ProjectionFailure();
                if(!AssessmentDiagnosticBindingsV1.TryGet(native.Constraint,out var code))return ProjectionFailure();
                // Only exact registered request/authority/identity origins below have
                // an operator disclosure predicate independent of character observation.
                // Other known origins retain their protected fallback; missing bindings
                // above remain projection defects rather than silently becoming a denial.
                if(!OperatorConstraintDisclosureV1(native.Constraint))code=ExpeditionConstraintCodeV1.RequestUnavailable;
                return Respond(code==ExpeditionConstraintCodeV1.AuthorityUnavailable
                    ?ExpeditionAssessmentDispositionV1.NotAuthorized:ExpeditionAssessmentDispositionV1.Unavailable,
                    code,code==ExpeditionConstraintCodeV1.RequestUnavailable?null:PublicAssessmentStageV1(native.NativeEnforcementStage),
                    native.InitialEligibility,native.CommitFeasibility);
            }
        }

        private static bool AutomaticDefenderAssessmentKindV1(CommandKind kind)
            => kind==CommandKind.SelectCombatStance || kind==CommandKind.AttackClub
                || kind==CommandKind.TacticalStep || kind==CommandKind.EndRegularTurn
                || kind==CommandKind.RespondOpportunityAttack;

        /// <summary>Trusted LaterDefender assessment. Explicit Presence/Sanctuary retain
        /// their supplied grant; automatic kinds use the controller's canonical grant.
        /// This read adds no manual dispatch route and grants no party observation.</summary>
        private ExpeditionAssessmentV1 AssessDefenderCommandBaseV1(Authority grant,Command command,
            long expectedObservationRevision)
        {
            lock(gate) {
                var observed=simulation.Capture();
                string profile=observed.BishopEntry!=null?"TEST_ONLY.bishop-entry-v1"
                    :observed.PostRecoveryEncounter!=null?"TEST_ONLY.post-recovery-encounter-v1":Profile;
                bool authorized=LaterDefenderController.HasGrant(grant)
                    &&command?.Actor==TestOnlySharedWorldPolicy.LaterDefenderId;
                bool explicitRoute=authorized&&(command.Kind==CommandKind.UseIntimidatingPresence
                    ||command.Kind==CommandKind.RespondSanctuary);
                bool supported=authorized&&(explicitRoute
                    ?command.Kind==CommandKind.UseIntimidatingPresence?observed.ConnectedFrightened:observed.ConnectedClericCasting
                    :AutomaticDefenderAssessmentKindV1(command.Kind)
                        &&((ICommandAdmissionPolicy)policy).SupportsAdmission(command.Kind));
                ExpeditionAssessmentV1 Respond(ExpeditionAssessmentDispositionV1 disposition,
                    ExpeditionConstraintCodeV1? code=null,ExpeditionDiagnosticStageV1? stage=null,
                    bool? eligible=null,bool? feasible=null,long? receipt=null)
                    =>new ExpeditionAssessmentV1(observed.Revision,profile,authorized?command.Actor:"",
                        authorized?(CommandKind?)command.Kind:null,supported,disposition,
                        code.HasValue?new ExpeditionDiagnosticV1(code.Value,stage):null,eligible,feasible,receipt);
                ExpeditionAssessmentV1 ProjectionFailure()
                    =>Respond(ExpeditionAssessmentDispositionV1.ProjectionUnavailable,
                        ExpeditionConstraintCodeV1.ProjectionUnavailable,ExpeditionDiagnosticStageV1.Projection);
                ExpeditionAssessmentV1 Project(NativeCommandAssessmentV1 native)
                {
                    if(native.Status==NativeAssessmentStatusV1.AlreadyCommitted)
                        return Respond(ExpeditionAssessmentDispositionV1.AlreadyCommitted,receipt:native.MatchingReceiptRevision);
                    if(native.Status==NativeAssessmentStatusV1.Available)
                        return Respond(ExpeditionAssessmentDispositionV1.Available,
                            eligible:native.InitialEligibility,feasible:native.CommitFeasibility);
                    if(native.Status==NativeAssessmentStatusV1.StaleObservation)
                        return Respond(ExpeditionAssessmentDispositionV1.StaleObservation,
                            ExpeditionConstraintCodeV1.ObservationRevisionStale,ExpeditionDiagnosticStageV1.Observation);
                    if(native.Status==NativeAssessmentStatusV1.VerificationUnavailable)
                        return Respond(ExpeditionAssessmentDispositionV1.VerificationUnavailable,
                            ExpeditionConstraintCodeV1.VerificationUnavailable,ExpeditionDiagnosticStageV1.Verification);
                    if(native.Status==NativeAssessmentStatusV1.ProjectionUnavailable
                        ||native.Status==NativeAssessmentStatusV1.Unsupported)return ProjectionFailure();
                    if(!AssessmentDiagnosticBindingsV1.TryGet(native.Constraint,out var code))return ProjectionFailure();
                    // Only the registered Core request/grant/receipt origins have an
                    // independent disclosure predicate here. Defender control is not a
                    // party inventory, target or pending-choice disclosure entitlement.
                    if(native.Constraint.SourcePath!="engine/com.decennium.foundation/Runtime/Core/Simulation.cs"
                        ||!OperatorConstraintDisclosureV1(native.Constraint))code=ExpeditionConstraintCodeV1.RequestUnavailable;
                    return Respond(code==ExpeditionConstraintCodeV1.AuthorityUnavailable
                        ?ExpeditionAssessmentDispositionV1.NotAuthorized:ExpeditionAssessmentDispositionV1.Unavailable,
                        code,code==ExpeditionConstraintCodeV1.RequestUnavailable?null:PublicAssessmentStageV1(native.NativeEnforcementStage),
                        native.InitialEligibility,native.CommitFeasibility);
                }
                if(!authorized)return Respond(ExpeditionAssessmentDispositionV1.NotAuthorized,
                    ExpeditionConstraintCodeV1.AuthorityUnavailable,ExpeditionDiagnosticStageV1.HostAdmission);
                if(!supported)return Respond(ExpeditionAssessmentDispositionV1.Unavailable,
                    ExpeditionConstraintCodeV1.OperationNotSelected,ExpeditionDiagnosticStageV1.HostAdmission);
                if(explicitRoute) {
                    if(!ValidHostPayloadV1(observed,command))return Respond(ExpeditionAssessmentDispositionV1.Unavailable,
                        ExpeditionConstraintCodeV1.InvalidRequest,ExpeditionDiagnosticStageV1.HostAdmission);
                    if(expectedObservationRevision!=observed.Revision)return Respond(ExpeditionAssessmentDispositionV1.StaleObservation,
                        ExpeditionConstraintCodeV1.ObservationRevisionStale,ExpeditionDiagnosticStageV1.Observation);
                    var previous=observed.Receipts.FirstOrDefault(x=>x.Principal==grant.Principal&&x.Id==command.Id);
                    if(previous==null) {
                        if(command.ExpectedRevision!=observed.Revision)return Respond(ExpeditionAssessmentDispositionV1.Unavailable,
                            ExpeditionConstraintCodeV1.CommandRevisionStale,ExpeditionDiagnosticStageV1.HostAdmission);
                        bool target=command.Kind==CommandKind.UseIntimidatingPresence?command.IntimidatingPresence!=null
                            :TestOnlySharedWorldPolicy.PendingSanctuary(observed)?.Id==command.Target;
                        if(!target)return Respond(ExpeditionAssessmentDispositionV1.Unavailable,
                            ExpeditionConstraintCodeV1.TargetUnavailable,ExpeditionDiagnosticStageV1.HostAdmission);
                    }
                    return Project(simulation.AssessCommandFactsV1(grant,command,expectedObservationRevision));
                }
                // Preserve automatic admission order: support above, canonical grant,
                // Core authority/shape/retry, then fresh controller context and eligibility.
                // No Plan, legacy admission resolver or fallback is invoked by this read.
                var effective=LaterDefenderController.DefenderAuthority();
                var preflight=simulation.AssessHostPreflightV1(effective,command,expectedObservationRevision);
                if(preflight.Status!=NativeAssessmentStatusV1.Available)return Project(preflight);
                bool projected=simulation.TryReadCurrentV1((Snapshot current,NativeReadContextV1 context,
                    Func<Authority,Command,NativeCommandAssessmentV1> assess)=> {
                    var failure=policy.DefenderAdmissionContextConstraintV1(current,command);
                    if(failure!=null)return Project(new NativeCommandAssessmentV1(current.Revision,false,null,failure));
                    return Project(assess(effective,command));
                },out ExpeditionAssessmentV1 result);
                return projected?result:ProjectionFailure();
            }
        }

        private ExpeditionAssessmentV1 AssessSeatCommandBaseV1(ExpeditionSeat seat, Command command,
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
                    if(!TryProjectAssessmentConstraintV1(current,grant,command,native.Constraint,out var code))return ProjectionFailure();
                    var stage=code==ExpeditionConstraintCodeV1.RequestUnavailable
                        ?(ExpeditionDiagnosticStageV1?)null:PublicAssessmentStageV1(native.NativeEnforcementStage);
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
