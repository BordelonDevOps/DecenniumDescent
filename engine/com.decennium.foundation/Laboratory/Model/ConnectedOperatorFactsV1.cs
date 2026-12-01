#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        // Fixed accepted TACTICAL_OPERATOR_FACT_REGISTRY definitions/order. These are
        // projection metadata, not source authority or rules inferred from field names.
        private static readonly IReadOnlyDictionary<string,ExpeditionFactDefinitionV1> OperatorFactDefinitionsV1
            = new Dictionary<string,ExpeditionFactDefinitionV1>(StringComparer.Ordinal) {
                { "clock.before", new ExpeditionFactDefinitionV1("clock.before",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) }, // TO-F001
                { "clock.after", new ExpeditionFactDefinitionV1("clock.after",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) }, // TO-F002
                { "clock.current", new ExpeditionFactDefinitionV1("clock.current",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentObservation) }, // TO-F003
                { "clock.elapsed.actual", new ExpeditionFactDefinitionV1("clock.elapsed.actual",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) }, // TO-F004
                { "clock.elapsed.historical", new ExpeditionFactDefinitionV1("clock.elapsed.historical",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) }, // TO-F005
                { "clock.request.duration", new ExpeditionFactDefinitionV1("clock.request.duration",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F226
                { "clock.request.numerator", new ExpeditionFactDefinitionV1("clock.request.numerator",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) }, // TO-F227
                { "clock.request.denominator", new ExpeditionFactDefinitionV1("clock.request.denominator",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int32) }, // TO-F228
                { "clock.request.until.actual", new ExpeditionFactDefinitionV1("clock.request.until.actual",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) }, // TO-F229
                { "clock.core.reached_at.actual", new ExpeditionFactDefinitionV1("clock.core.reached_at.actual",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) }, // TO-F230
                { "clock.core.suspended.actual", new ExpeditionFactDefinitionV1("clock.core.suspended.actual",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.AttemptInterval) }, // TO-F231
                { "clock.native_suspended.current", new ExpeditionFactDefinitionV1("clock.native_suspended.current",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.CurrentContinuation) }, // TO-F232
                { "clock.native_suspended.historical", new ExpeditionFactDefinitionV1("clock.native_suspended.historical",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F233
                { "clock.recovery_pause.retained", new ExpeditionFactDefinitionV1("clock.recovery_pause.retained",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.OriginalCommit) }, // TO-F234
                { "clock.pending.target.current", new ExpeditionFactDefinitionV1("clock.pending.target.current",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentContinuation) }, // TO-F235
                { "clock.pending.original_revision.current", new ExpeditionFactDefinitionV1("clock.pending.original_revision.current",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.CurrentContinuation,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F236
                { "clock.pending.exit_after_slot.current", new ExpeditionFactDefinitionV1("clock.pending.exit_after_slot.current",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.CurrentContinuation) }, // TO-F237
                { "clock.pending.owner_decision.current", new ExpeditionFactDefinitionV1("clock.pending.owner_decision.current",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentContinuation) }, // TO-F238
                { "clock.stop.retained_at", new ExpeditionFactDefinitionV1("clock.stop.retained_at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.ResolvingCommit) }, // TO-F239
                { "clock.contact.requested_until", new ExpeditionFactDefinitionV1("clock.contact.requested_until",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.ResolvingCommit) }, // TO-F240
                { "clock.contact.status", new ExpeditionFactDefinitionV1("clock.contact.status",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.ResolvingCommit,codeFamily:nameof(PublicClockContactV1)) }, // TO-F241
                { "encounter.closed.actual", new ExpeditionFactDefinitionV1("encounter.closed.actual",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.AttemptInterval) }, // TO-F242
                { "encounter.initiative_active.current", new ExpeditionFactDefinitionV1("encounter.initiative_active.current",ExpeditionValueKindV1.Boolean,ExpeditionTemporalMeaningV1.CurrentObservation) }, // TO-F247
                { "encounter.closure.encounter_id", new ExpeditionFactDefinitionV1("encounter.closure.encounter_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.ResolvingCommit) }, // TO-F243
                { "encounter.closure.revision", new ExpeditionFactDefinitionV1("encounter.closure.revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.ResolvingCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) }, // TO-F244
                { "encounter.closure.at", new ExpeditionFactDefinitionV1("encounter.closure.at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.ResolvingCommit) }, // TO-F245
                { "encounter.closure.command_id", new ExpeditionFactDefinitionV1("encounter.closure.command_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.ResolvingCommit) }, // TO-F246
            };
        private static readonly string[] AdvanceClockFactKeysV1 = {
            "clock.before",
            "clock.after",
            "clock.current",
            "clock.elapsed.actual",
            "clock.elapsed.historical",
            "clock.request.duration",
            "clock.request.numerator",
            "clock.request.denominator",
            "clock.request.until.actual",
            "clock.core.reached_at.actual",
            "clock.core.suspended.actual",
            "clock.native_suspended.current",
            "clock.native_suspended.historical",
            "clock.recovery_pause.retained",
            "clock.pending.target.current",
            "clock.pending.original_revision.current",
            "clock.pending.exit_after_slot.current",
            "clock.pending.owner_decision.current",
            "clock.stop.retained_at",
            "clock.contact.requested_until",
            "clock.contact.status"
        };
        private static readonly string[] EndFixedEncounterFactKeysV1 = {
            "clock.before",
            "clock.after",
            "clock.current",
            "clock.elapsed.actual",
            "clock.elapsed.historical",
            "clock.core.reached_at.actual",
            "clock.core.suspended.actual",
            "clock.native_suspended.current",
            "clock.native_suspended.historical",
            "clock.recovery_pause.retained",
            "clock.pending.target.current",
            "clock.pending.original_revision.current",
            "clock.pending.exit_after_slot.current",
            "clock.pending.owner_decision.current",
            "clock.stop.retained_at",
            "clock.contact.requested_until",
            "clock.contact.status",
            "encounter.closed.actual",
            "encounter.initiative_active.current",
            "encounter.closure.encounter_id",
            "encounter.closure.revision",
            "encounter.closure.at",
            "encounter.closure.command_id"
        };
        private static readonly ExpeditionConditionalObligationV1[] ClockObligationsV1 = {
            new ExpeditionConditionalObligationV1("clock.request_and_continuations",ExpeditionDiagnosticStageV1.NativeContinuation,
                ExpeditionObligationConditionV1.NativeClockAdvance,ExpeditionObligationConsequenceV1.MayStopOrSuspendBeforeRequestedTarget,
                "Command.X","Command.Y")
        };
        private static readonly ExpeditionConditionalObligationV1[] CloseObligationsV1 = {
            new ExpeditionConditionalObligationV1("turn.native_boundary_order",ExpeditionDiagnosticStageV1.NativeContinuation,
                ExpeditionObligationConditionV1.OutgoingTurnBoundary,ExpeditionObligationConsequenceV1.DueEventsAndCapacityRemainAuthoritative),
            new ExpeditionConditionalObligationV1("exit.after_due_predicate",ExpeditionDiagnosticStageV1.NativeContinuation,
                ExpeditionObligationConditionV1.PostBoundaryEncounterExitPredicate,ExpeditionObligationConsequenceV1.ClosureRequiresPostBoundaryEligibility)
        };

        private static string[] OperatorFactKeysV1(CommandKind kind)
            =>kind==CommandKind.AdvanceClock?AdvanceClockFactKeysV1:EndFixedEncounterFactKeysV1;
        private static IReadOnlyList<ExpeditionFactV1> UnavailableOperatorFactsV1(CommandKind kind,ExpeditionFactAvailabilityV1 availability)
            =>Array.AsReadOnly(OperatorFactKeysV1(kind).Select(key=>new ExpeditionFactV1(OperatorFactDefinitionsV1[key],
                key=="clock.pending.owner_decision.current"?ExpeditionFactAvailabilityV1.Withheld:availability)).ToArray());

        private sealed class OperatorBoundaryV1
        {
            internal RuleTime? At { get; }
            internal RuleTime? RequestedUntil { get; }
            internal PublicClockContactV1? Contact { get; }
            internal OperatorBoundaryV1(RuleTime at,RuleTime? until=null,PublicClockContactV1? contact=null)
            { At=at;RequestedUntil=until;Contact=contact; }
        }
        private static OperatorBoundaryV1 OperatorBoundaryForReceiptV1(Snapshot current,CommandReceipt receipt)
        {
            // Native AcceptedResult precedence, followed by the explicitly approved
            // Recovery/Ferry retained-contact joins absent from that legacy result.
            var reentry=current.Reengagement?.Contacts.SingleOrDefault(x=>x.ArrivalRevision==receipt.Revision&&x.ArrivalCommandId==receipt.Id);
            if(reentry!=null)return new OperatorBoundaryV1(reentry.At,contact:reentry.Entered?PublicClockContactV1.Entered:PublicClockContactV1.Stopped);
            var entry=current.LaterEncounter?.Entry;
            if(entry!=null&&entry.ArrivalRevision==receipt.Revision&&entry.ArrivalCommandId==receipt.Id)
                return new OperatorBoundaryV1(entry.Epoch.Origin,entry.RequestedUntil,PublicClockContactV1.Entered);
            var interruption=current.LaterEncounter?.Interruptions.SingleOrDefault(x=>x.Revision==receipt.Revision);
            if(interruption!=null&&interruption.CommandId==receipt.Id)return new OperatorBoundaryV1(interruption.At);
            var search=current.ExplorationSearch?.Attempts.Select(x=>x.End)
                .SingleOrDefault(x=>x!=null&&x.Revision==receipt.Revision&&x.CommandId==receipt.Id);
            var hide=current.ExplorationHide?.Attempts.Select(x=>x.End)
                .SingleOrDefault(x=>x!=null&&x.Revision==receipt.Revision&&x.CommandId==receipt.Id);
            if(search!=null||hide!=null)return new OperatorBoundaryV1(search?.At??hide.At);
            var recovery=current.PostRecoveryEncounter?.Contacts.SingleOrDefault(x=>x.Revision==receipt.Revision&&x.CommandId==receipt.Id);
            if(recovery!=null)return new OperatorBoundaryV1(recovery.At,recovery.RequestedUntil,
                recovery.Failure==""?PublicClockContactV1.Entered:PublicClockContactV1.Stopped);
            var ferry=current.FerryWraith?.Contacts.SingleOrDefault(x=>x.Revision==receipt.Revision&&x.CommandId==receipt.Id);
            if(ferry!=null)return new OperatorBoundaryV1(ferry.At,ferry.RequestedUntil,
                ferry.Failure==""?PublicClockContactV1.Entered:PublicClockContactV1.Stopped);
            return null;
        }
        private static ClosedEncounterRecord OperatorClosureForReceiptV1(Snapshot current,CommandReceipt receipt)
        {
            var closed=current.ClosedEncounters.SingleOrDefault(x=>x.ClosedRevision==receipt.Revision&&x.Reason==receipt.Id);
            if(closed!=null)return closed;
            var first=current.LaterEncounter?.FirstExit;
            return first!=null&&first.ClosedRevision==receipt.Revision&&first.Reason==receipt.Id?first:null;
        }

        private static IReadOnlyList<ExpeditionFactV1> ProjectOperatorAssessmentFactsV1(Snapshot current,Command command,
            long? matchingReceiptRevision,bool conflictingReceipt,bool explainReceipt=false)
        {
            // The caller supplies matchingReceiptRevision only after Core has checked
            // current authority and exact same-principal private fingerprint equality.
            var receipt=matchingReceiptRevision.HasValue?current.Receipts.SingleOrDefault(x=>x.Principal==SessionPrincipal
                &&x.Id==command.Id&&x.Revision==matchingReceiptRevision.Value):null;
            var facts=new List<ExpeditionFactV1>();
            foreach(string key in OperatorFactKeysV1(command.Kind)) {
                var definition=OperatorFactDefinitionsV1[key];
                ExpeditionFactV1 Absent(ExpeditionFactAvailabilityV1 availability=ExpeditionFactAvailabilityV1.NotApplicable)
                    =>new ExpeditionFactV1(definition,availability);
                ExpeditionFactV1 Present(ExpeditionValueV1 value,ExpeditionFactAvailabilityV1 availability,bool causal=false)
                    =>new ExpeditionFactV1(definition,availability,value,causes:causal
                        ?new[]{new ExpeditionFactCauseV1(receipt.Id,receipt.Revision)}:null);
                try {
                    // This predicate is false independently of hidden decision existence.
                    if(key=="clock.pending.owner_decision.current") { facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));continue; }
                    if(key=="clock.current") { facts.Add(Present(ExpeditionValueV1.OfTime(current.RuleClock),ExpeditionFactAvailabilityV1.ObservedCurrent));continue; }
                    if(key=="encounter.initiative_active.current") { facts.Add(Present(ExpeditionValueV1.OfBoolean(current.InventoryCombat),ExpeditionFactAvailabilityV1.ObservedCurrent));continue; }
                    // No actual attempt occurs in a read. An authorized explanation of
                    // a receipt cannot recover these original before/after observations.
                    if(definition.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval&&key!="clock.elapsed.historical") {
                        facts.Add(Absent(explainReceipt&&receipt!=null?ExpeditionFactAvailabilityV1.NotRetained
                            :ExpeditionFactAvailabilityV1.NotApplicable));continue;
                    }
                    if(receipt==null) {
                        facts.Add(Absent(matchingReceiptRevision.HasValue?ExpeditionFactAvailabilityV1.ProjectionUnavailable
                            :conflictingReceipt?ExpeditionFactAvailabilityV1.Withheld:ExpeditionFactAvailabilityV1.NotApplicable));continue;
                    }
                    switch(key) {
                        case "clock.request.duration":facts.Add(Present(ExpeditionValueV1.OfTime(new RuleTime(command.X,command.Y)),ExpeditionFactAvailabilityV1.Retained,true));break;
                        case "clock.request.numerator":facts.Add(Present(ExpeditionValueV1.OfInteger(command.X),ExpeditionFactAvailabilityV1.Retained,true));break;
                        case "clock.request.denominator":facts.Add(Present(ExpeditionValueV1.OfInteger(command.Y),ExpeditionFactAvailabilityV1.Retained,true));break;
                        case "clock.elapsed.historical":
                        case "clock.native_suspended.historical":facts.Add(Absent(ExpeditionFactAvailabilityV1.NotRetained));break;
                        case "clock.native_suspended.current":facts.Add(Present(ExpeditionValueV1.OfBoolean(
                            Simulation.AcceptedClockAwaitingChoiceV1(current,receipt)),ExpeditionFactAvailabilityV1.ObservedCurrent,true));break;
                        case "clock.recovery_pause.retained":
                            facts.Add(current.ExpeditionStrainRecoveryOffers.Any(x=>x.InitiatingCommandId==receipt.Id&&x.Revision==receipt.Revision)
                                ?Present(ExpeditionValueV1.OfBoolean(true),ExpeditionFactAvailabilityV1.Retained,true):Absent());break;
                        case "clock.pending.target.current":
                        case "clock.pending.original_revision.current":
                        case "clock.pending.exit_after_slot.current":
                            var pending=current.ManufacturingAdvance;
                            if(pending==null||pending.CommandId!=receipt.Id||pending.CommandRevision!=receipt.Revision) { facts.Add(Absent());break; }
                            var pendingValue=key=="clock.pending.target.current"?ExpeditionValueV1.OfTime(pending.Target)
                                :key=="clock.pending.original_revision.current"?ExpeditionValueV1.OfInteger(pending.CommandRevision)
                                :ExpeditionValueV1.OfBoolean(pending.ExitAfterSlot);
                            facts.Add(Present(pendingValue,ExpeditionFactAvailabilityV1.ObservedCurrent,true));break;
                        case "clock.stop.retained_at":
                        case "clock.contact.requested_until":
                        case "clock.contact.status":
                            var boundary=OperatorBoundaryForReceiptV1(current,receipt);
                            ExpeditionValueV1 boundaryValue=null;
                            if(key=="clock.stop.retained_at"&&boundary?.At!=null)boundaryValue=ExpeditionValueV1.OfTime(boundary.At.Value);
                            if(key=="clock.contact.requested_until"&&boundary?.RequestedUntil!=null)boundaryValue=ExpeditionValueV1.OfTime(boundary.RequestedUntil.Value);
                            if(key=="clock.contact.status"&&boundary?.Contact!=null)boundaryValue=ExpeditionValueV1.OfClockContact(boundary.Contact.Value);
                            facts.Add(boundaryValue==null?Absent():Present(boundaryValue,ExpeditionFactAvailabilityV1.Retained,true));break;
                        case "encounter.closure.encounter_id":
                        case "encounter.closure.revision":
                        case "encounter.closure.at":
                        case "encounter.closure.command_id":
                            var closed=OperatorClosureForReceiptV1(current,receipt);
                            if(closed==null) { facts.Add(Absent());break; }
                            var closeValue=key=="encounter.closure.encounter_id"?ExpeditionValueV1.OfIdentity(closed.Encounter.Id)
                                :key=="encounter.closure.revision"?ExpeditionValueV1.OfInteger(closed.ClosedRevision)
                                :key=="encounter.closure.at"?ExpeditionValueV1.OfTime(closed.ClosedAt):ExpeditionValueV1.OfIdentity(closed.Reason);
                            facts.Add(Present(closeValue,ExpeditionFactAvailabilityV1.Retained,true));break;
                        default:facts.Add(Absent(ExpeditionFactAvailabilityV1.ProjectionUnavailable));break;
                    }
                } catch(Exception) {
                    // Detail projection failure never changes the native assessment result
                    // or erases independently authorized facts from the other definitions.
                    facts.Add(Absent(ExpeditionFactAvailabilityV1.ProjectionUnavailable));
                }
            }
            return Array.AsReadOnly(facts.ToArray());
        }
    }
}
#endif
