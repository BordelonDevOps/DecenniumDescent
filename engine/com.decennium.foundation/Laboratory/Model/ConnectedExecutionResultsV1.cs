#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;
namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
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
