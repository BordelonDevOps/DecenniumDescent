#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;
namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static ExpeditionFactV1 ProjectWorkExecutionResultV1(Command command,CommandReceipt receipt,
            SubmissionAttemptV1 attempt,bool explain,ExpeditionFactDefinitionV1 definition,ExpeditionFactV1 authorized)
        {
            NativeExecutionEventKindV1 kind;
            switch(definition.Key) {
                case "research.check.modifier.immediate":kind=NativeExecutionEventKindV1.ResearchModifier;break;
                case "manufacture.check.modifier.immediate":kind=NativeExecutionEventKindV1.ManufacturingModifier;break;
                case "research.resolution.cause_id":kind=NativeExecutionEventKindV1.ResearchResolved;break;
                case "mining.resolution.cause_id":kind=NativeExecutionEventKindV1.MiningResolved;break;
                case "fill.resolution.cause_id":kind=NativeExecutionEventKindV1.FillResolved;break;
                case "agreement.departure.executed":kind=NativeExecutionEventKindV1.AgreementAccepted;break;
                default:return null;
            }
            // The family has already bound the real job/origin and applied its own
            // disclosure predicate. Never upgrade an absent or denied family fact.
            if(authorized.Availability!=ExpeditionFactAvailabilityV1.NotRetained||explain)return authorized;
            var evidence=attempt?.NativeResult?.ExecutionEvidenceV1;
            if(evidence==null||!evidence.Complete||!ReferenceEquals(evidence.Command,command)||evidence.Principal!=receipt.Principal)
                return new ExpeditionFactV1(definition,ExpeditionFactAvailabilityV1.ProjectionUnavailable);
            string revision=receipt.Revision.ToString(System.Globalization.CultureInfo.InvariantCulture);
            string subject=command.Kind==CommandKind.StartWaterFill?"inventory."+revision+".fill"
                :command.Kind==CommandKind.StartMining?"mining.extraction."+revision
                :command.Kind==CommandKind.StartFormulaResearch?"formula."+revision
                :command.Kind==CommandKind.StartManufacturing?"manufacture.order."+revision:command.Target;
            var events=evidence.Events.Where(x=>x.Actor==command.Actor&&x.Kind==kind&&x.SubjectId==subject).ToArray();
            if(events.Length==0)return new ExpeditionFactV1(definition,ExpeditionFactAvailabilityV1.NotApplicable);
            if(events.Length!=1)throw new InvalidOperationException("Ambiguous actual work result.");
            var actual=events[0];ExpeditionValueV1 value;
            if(kind==NativeExecutionEventKindV1.AgreementAccepted) {
                // Acceptance records an agreement, not a departure. Prove the
                // actual interval stayed in place instead of predicting travel.
                var before=attempt.Before;var after=attempt.After;
                if(before.RuleClock!=after.RuleClock||!before.WorldTraversals.SequenceEqual(after.WorldTraversals)
                    ||!before.Actors.Select(x=>(x.Id,x.X,x.Y)).SequenceEqual(after.Actors.Select(x=>(x.Id,x.X,x.Y))))
                    throw new InvalidOperationException("Agreement unexpectedly changed travel.");
                value=ExpeditionValueV1.OfBoolean(false);
            } else if(kind==NativeExecutionEventKindV1.ResearchModifier||kind==NativeExecutionEventKindV1.ManufacturingModifier)
                value=ExpeditionValueV1.OfInteger(actual.Integer);
            else {
                if(string.IsNullOrEmpty(actual.CauseId))throw new InvalidOperationException("Actual resolver cause is unavailable.");
                value=ExpeditionValueV1.OfIdentity(actual.CauseId);
            }
            return new ExpeditionFactV1(definition,ExpeditionFactAvailabilityV1.Immediate,value,
                causes:new[]{new ExpeditionFactCauseV1(receipt.Id,receipt.Revision)});
        }

        private static ExpeditionFactV1 ProjectExecutionResultV1(Command command,CommandReceipt receipt,
            SubmissionAttemptV1 attempt,bool explain,ExpeditionFactDefinitionV1 definition)
        {
            NativeExecutionEventKindV1 kind;
            switch(definition.Key) {
                case "cost.action.count.actual":kind=NativeExecutionEventKindV1.Action;break;
                case "cost.reaction.count.actual":kind=NativeExecutionEventKindV1.Reaction;break;
                case "cost.dash.count.actual":kind=NativeExecutionEventKindV1.Dash;break;
                case "cost.movement.feet.actual":kind=NativeExecutionEventKindV1.MovementFeet;break;
                case "cost.press_entitlement.count.actual":kind=NativeExecutionEventKindV1.PressEntitlement;break;
                case "travel.edge.completed.actual":kind=NativeExecutionEventKindV1.WorldEdgeCompleted;break;
                default:return null;
            }
            if(explain)return new ExpeditionFactV1(definition,ExpeditionFactAvailabilityV1.NotRetained);
            var evidence=attempt?.NativeResult?.ExecutionEvidenceV1;
            if(evidence==null||!evidence.Complete||!ReferenceEquals(evidence.Command,command)||evidence.Principal!=receipt.Principal)
                return new ExpeditionFactV1(definition,ExpeditionFactAvailabilityV1.ProjectionUnavailable);
            var total=default(RuleQuantity);
            foreach(var item in evidence.Events.Where(x=>x.Actor==command.Actor&&x.Kind==kind))total+=item.Amount;
            ExpeditionValueV1 value;
            if(kind==NativeExecutionEventKindV1.WorldEdgeCompleted)value=ExpeditionValueV1.OfBoolean(total>default(RuleQuantity));
            else if(kind==NativeExecutionEventKindV1.MovementFeet)value=ExpeditionValueV1.OfQuantity(total,ExpeditionQuantityDimensionV1.DistanceFeet);
            else {
                if(total.Denominator!=1)throw new InvalidOperationException("A native count is not integral.");
                value=ExpeditionValueV1.OfInteger(total.Numerator);
            }
            return new ExpeditionFactV1(definition,ExpeditionFactAvailabilityV1.Immediate,value,
                causes:new[]{new ExpeditionFactCauseV1(receipt.Id,receipt.Revision)});
        }
    }
}
#endif
