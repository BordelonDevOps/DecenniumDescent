#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        /// <summary>One actual existing seat submission, followed by optional authorized detail projection.</summary>
        public ExpeditionSubmissionV1 SubmitCommandV1(ExpeditionSeat seat,Command command)
        {
            lock(gate) {
                var attempt=SubmitCapturedV1(seat,command);
                return ProjectSeatSubmissionV1(attempt,SeatGrant(seat));
            }
        }

        private ExpeditionSubmissionV1 ProjectSeatSubmissionV1(SubmissionAttemptV1 attempt,Authority observation)
            =>ProjectCommandSubmissionV1(attempt,observation,false);

        private ExpeditionSubmissionV1 ProjectCommandSubmissionV1(SubmissionAttemptV1 attempt,Authority observation,bool restrictedDefender)
        {
            var diagnostic=SubmissionHostDiagnosticV1(attempt.HostFailure);
            var availability=attempt.HostFailure==HostSubmissionFailureV1.Authority
                ?ExpeditionResultDetailAvailabilityV1.Withheld:ExpeditionResultDetailAvailabilityV1.Available;
            IReadOnlyList<ExpeditionFactV1> facts=Array.Empty<ExpeditionFactV1>();
            var native=attempt.NativeResult;
            if(native!=null) {
                bool projected=simulation.TryReadCurrentV1((Snapshot current,NativeReadContextV1 context,
                    Func<Authority,Command,NativeCommandAssessmentV1> assess)=> {
                    using var conditions=ConditionResolutionScope.EnterRead(context,current);
                    if(current.Revision!=attempt.After.Revision)throw new InvalidOperationException("Result projection left its transaction.");
                    if(native.Outcome==Outcome.Rejected) {
                        if(!TryProjectResultConstraintV1(current,attempt,observation,restrictedDefender,out var code))return false;
                        diagnostic=new ExpeditionDiagnosticV1(code,PublicAssessmentStageV1(native.FailureStage),ExpeditionFactAvailabilityV1.Immediate);
                        if(code==ExpeditionConstraintCodeV1.RequestUnavailable)availability=ExpeditionResultDetailAvailabilityV1.Withheld;
                        return true;
                    }
                    var receipt=current.Receipts.Single(x=>x.Principal==attempt.Grant.Principal&&x.Id==attempt.Command.Id&&x.Revision==native.Revision);
                    facts=ProjectResultFactsV1(current,attempt.Command,observation,attempt.Grant,receipt,
                        native.Outcome==Outcome.Committed?attempt:null,false);
                    return true;
                },out bool success);
                if(!projected||!success) {
                    availability=ExpeditionResultDetailAvailabilityV1.ProjectionUnavailable;
                    if(native.Outcome==Outcome.Rejected)diagnostic=new ExpeditionDiagnosticV1(ExpeditionConstraintCodeV1.RequestUnavailable,null);
                    else facts=UnavailableRequestedFactsV1(attempt.Command,ExpeditionFactAvailabilityV1.ProjectionUnavailable,
                        observation!=null,OwnsTacticalFactLifeV1(attempt.After,attempt.Command,observation,attempt.Grant));
                }
                if(facts.Any(x=>x.Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable))availability=ExpeditionResultDetailAvailabilityV1.ProjectionUnavailable;
            }
            return new ExpeditionSubmissionV1(attempt,ResultProfileV1(attempt.After),diagnostic,availability,facts);
        }

        /// <summary>Exact current-principal receipt lookup without native eligibility or original-command replay.</summary>
        public ExpeditionResultExplanationV1 ExplainResultV1(ExpeditionSeat seat,Command exactCommand,long expectedObservationRevision)
        {
            lock(gate) {
                var s=simulation.Capture();var c=exactCommand;var grant=SeatCommandGrant(s,seat,c);var observation=SeatGrant(seat);
                bool authorized=grant!=null&&c!=null&&grant.Controls(c.Actor);
                ExpeditionResultExplanationV1 Respond(ExpeditionResultExplanationDispositionV1 disposition,
                    ExpeditionConstraintCodeV1? code=null,ExpeditionDiagnosticStageV1? stage=null,long? receipt=null,
                    IEnumerable<ExpeditionFactV1> facts=null)
                    =>new ExpeditionResultExplanationV1(s.Revision,ResultProfileV1(s),authorized?c.Actor:"",authorized?(CommandKind?)c.Kind:null,
                        disposition,receipt.HasValue?c.Id:null,receipt,code.HasValue?new ExpeditionDiagnosticV1(code.Value,stage):null,facts);
                if(!authorized)return Respond(ExpeditionResultExplanationDispositionV1.NotAuthorized,ExpeditionConstraintCodeV1.AuthorityUnavailable,ExpeditionDiagnosticStageV1.HostAdmission);
                if(!ExposedCommand(s,seat,c.Kind))return Respond(ExpeditionResultExplanationDispositionV1.Unavailable,ExpeditionConstraintCodeV1.OperationNotSelected,ExpeditionDiagnosticStageV1.HostAdmission);
                grant=SubmissionGrantAfterHostPrefixV1(s,seat,c,grant);
                if(!ValidHostPayloadV1(s,c))return Respond(ExpeditionResultExplanationDispositionV1.Unavailable,ExpeditionConstraintCodeV1.InvalidRequest,ExpeditionDiagnosticStageV1.HostAdmission);
                var native=simulation.AssessHostPreflightV1(grant,c,expectedObservationRevision);
                if(native.Status==NativeAssessmentStatusV1.StaleObservation)return Respond(ExpeditionResultExplanationDispositionV1.StaleObservation,
                    ExpeditionConstraintCodeV1.ObservationRevisionStale,ExpeditionDiagnosticStageV1.Observation);
                if(native.Status==NativeAssessmentStatusV1.AlreadyCommitted) {
                    bool projected=simulation.TryReadCurrentV1((Snapshot current,NativeReadContextV1 context,
                        Func<Authority,Command,NativeCommandAssessmentV1> assess)=> {
                        using var conditions=ConditionResolutionScope.EnterRead(context,current);
                        var receipt=current.Receipts.Single(x=>x.Principal==grant.Principal&&x.Id==c.Id&&x.Revision==native.MatchingReceiptRevision);
                        return ProjectResultFactsV1(current,c,observation,grant,receipt,null,true);
                    },out IReadOnlyList<ExpeditionFactV1> facts);
                    if(!projected)facts=UnavailableRequestedFactsV1(c,ExpeditionFactAvailabilityV1.ProjectionUnavailable,
                        observation!=null,OwnsTacticalFactLifeV1(s,c,observation,grant));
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
                // Only actual Core preflight origins are possible here; no gameplay query is needed.
                if(origin!=null&&AssessmentDiagnosticBindingsV1.TryGet(origin,out var code))
                    return Respond(code==ExpeditionConstraintCodeV1.AuthorityUnavailable?ExpeditionResultExplanationDispositionV1.NotAuthorized
                        :ExpeditionResultExplanationDispositionV1.Unavailable,code,ExpeditionDiagnosticStageV1.CorePreflight);
                return Respond(ExpeditionResultExplanationDispositionV1.ProjectionUnavailable,ExpeditionConstraintCodeV1.RequestUnavailable);
            }
        }

        private IReadOnlyList<ExpeditionFactV1> ProjectResultFactsV1(Snapshot current,Command command,
            Authority observation,Authority grant,CommandReceipt receipt,SubmissionAttemptV1 attempt,bool explain)
        {
            string acting=ActingActor(current,out var decision,out string decisionId);
            bool ownsActor=observation!=null&&observation.Controls(command.Actor)&&current.Actors.Any(x=>x.Id==command.Actor);
            bool ledgerAllowed=ownsActor&&(receipt!=null||current.InventoryCombat&&current.Encounter.CurrentActor==command.Actor||acting==command.Actor);
            var observed=ProjectSelectedCommandFactsV1(current,command,observation,grant,receipt,false,ledgerAllowed,acting,decision,decisionId);
            var facts=new List<ExpeditionFactV1>();
            foreach(var fact in observed) {
                if(PhysicalResultFieldV1(fact.Key)) {
                    var physicalDefinition=AssessmentKindFactDefinitionV1(command.Kind,fact.Key);
                    if(attempt!=null)physicalDefinition=PhysicalAttemptDefinitionV1(physicalDefinition);
                    try {facts.Add(ProjectPhysicalResultFactV1(current,command,grant,receipt,attempt,explain,physicalDefinition,fact));}
                    catch(Exception) {facts.Add(new ExpeditionFactV1(physicalDefinition,ExpeditionFactAvailabilityV1.ProjectionUnavailable));}
                    continue;
                }
                if(attempt==null&&!explain) {facts.Add(fact);continue;} // A duplicate has no new interval.
                if(fact.TemporalMeaning!=ExpeditionTemporalMeaningV1.AttemptInterval||fact.Availability==ExpeditionFactAvailabilityV1.Withheld
                    ||fact.Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable
                    ||fact.Availability==ExpeditionFactAvailabilityV1.NotRetained&&fact.Key.EndsWith(".historical",StringComparison.Ordinal)) {facts.Add(fact);continue;}
                var definition=AssessmentKindFactDefinitionV1(command.Kind,fact.Key);
                try {
                    var immediate=ProjectWorkExecutionResultV1(command,receipt,attempt,explain,definition,fact)
                        ??ProjectExecutionResultV1(command,receipt,attempt,explain,definition)
                        ??ProjectWorkResourceResultV1(current,command,receipt,attempt,explain,definition,fact)
                        ??ProjectImmediateStateFactV1(current,command,observation,grant,receipt,attempt,explain,definition);
                    if(immediate!=null) {facts.Add(immediate);continue;}
                } catch(Exception) {facts.Add(new ExpeditionFactV1(definition,ExpeditionFactAvailabilityV1.ProjectionUnavailable));continue;}
                bool bound=BoundImmediateSeatFieldV1(fact.Key);
                // Unimplemented per-family attempt projections remain explicit acceptance
                // defects. Never relabel assessment-only absence as a completed result.
                if(!bound) {facts.Add(new ExpeditionFactV1(definition,ExpeditionFactAvailabilityV1.ProjectionUnavailable));continue;}
                if(explain) {facts.Add(new ExpeditionFactV1(definition,ExpeditionFactAvailabilityV1.NotRetained));continue;}
                var value=ImmediateSeatValueV1(attempt,fact.Key);
                facts.Add(new ExpeditionFactV1(definition,value==null?ExpeditionFactAvailabilityV1.NotApplicable:ExpeditionFactAvailabilityV1.Immediate,
                    value,causes:value==null?null:new[]{new ExpeditionFactCauseV1(receipt.Id,receipt.Revision)}));
            }
            return Array.AsReadOnly(facts.ToArray());
        }

        private static bool BoundImmediateSeatFieldV1(string key)
            =>key=="clock.before"||key=="clock.after"||key=="clock.elapsed.actual"
                ||key=="ledger.action_spent.before"||key=="ledger.action_spent.after"
                ||key=="ledger.dash_paid.before"||key=="ledger.dash_paid.after"
                ||key=="ledger.movement_spent.before"||key=="ledger.movement_spent.after"
                ||key=="ledger.reaction_available.before"||key=="ledger.reaction_available.after"
                ||key=="dash.paid.after_attempt"||key=="travel.edge_present.before"||key=="travel.edge_present.after"
                ||key=="travel.edge.after_attempt.started_revision"||key=="travel.edge.after_attempt.distance_feet"
                ||key=="travel.edge.after_attempt.status";

        private static ExpeditionValueV1 ImmediateSeatValueV1(SubmissionAttemptV1 attempt,string key)
        {
            var before=attempt.Before;var after=attempt.After;
            var selected=key.EndsWith(".before",StringComparison.Ordinal)?before:after;string actor=attempt.Command.Actor;
            if(key=="clock.before"||key=="clock.after")return ExpeditionValueV1.OfTime(selected.RuleClock);
            if(key=="clock.elapsed.actual")return ExpeditionValueV1.OfTime(CampGreens.Subtract(after.RuleClock,before.RuleClock));
            if(key.StartsWith("travel.",StringComparison.Ordinal)) {
                var edge=selected.WorldTraversals.SingleOrDefault(x=>x.ActorId==actor);
                if(key=="travel.edge_present.before"||key=="travel.edge_present.after")return ExpeditionValueV1.OfBoolean(edge!=null);
                if(edge==null)return null;
                return key=="travel.edge.after_attempt.started_revision"?ExpeditionValueV1.OfInteger(edge.StartedRevision)
                    :key=="travel.edge.after_attempt.distance_feet"?ExpeditionValueV1.OfQuantity(edge.DistanceFeet,ExpeditionQuantityDimensionV1.DistanceFeet)
                    :ExpeditionValueV1.OfTraversalStatus(edge.Status);
            }
            var ledger=selected.WorldIntervals.SingleOrDefault(x=>x.ActorId==actor);
            switch(key) {
                case "ledger.action_spent.before":case "ledger.action_spent.after":return ledger==null?null:ExpeditionValueV1.OfBoolean(ledger.ActionSpent);
                case "ledger.dash_paid.before":case "ledger.dash_paid.after":case "dash.paid.after_attempt":return ledger==null?null:ExpeditionValueV1.OfBoolean(ledger.DashPaid);
                case "ledger.movement_spent.before":case "ledger.movement_spent.after":return ledger==null?null:ExpeditionValueV1.OfQuantity(ledger.MovementSpent,ExpeditionQuantityDimensionV1.DistanceFeet);
                case "ledger.reaction_available.before":case "ledger.reaction_available.after":
                    var tactical=selected.TacticalActors.SingleOrDefault(x=>x.ActorId==actor);
                    return tactical==null?null:ExpeditionValueV1.OfBoolean(tactical.ReactionAvailable);
                default:throw new InvalidOperationException("Missing actual seat field: "+key);
            }
        }
    }
}
#endif
