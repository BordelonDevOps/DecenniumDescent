#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static bool TravelFactsKindV1(CommandKind kind)
            =>kind==CommandKind.BeginWorldStep||kind==CommandKind.SuspendWorldStep
                ||kind==CommandKind.ResumeWorldStep||kind==CommandKind.BeginReinforcementApproach;

        // This is disclosure of the selected companion's committed record, not a
        // fresh eligibility/awareness check and not permission to publish initiative.
        private static bool ReinforcementFactsAllowedV1(Snapshot s,Command c,Authority observation,Authority authority,CommandReceipt receipt)
        {
            if(observation==null||observation.Principal!=PlayerGrant.Principal||!observation.Controls(c.Actor))return false;
            var record=s.Reinforcement;
            if(record==null||record.Definition.CompanionId!=c.Actor||record.Definition.ControllerId!=authority.Principal
                ||record.Definition.ParticipationMandateId==""||record.Definition.AlliedSideId==""
                ||record.Definition.PlayerTieChoiceId==""||record.Definition.DirectorTieChoiceId==""
                ||!SoldierTacticalFeatures.IsAlly(s,record.Definition.AllyId,c.Actor))return false;
            if(c.Kind==CommandKind.BeginReinforcementApproach&&c.Target!=record.Definition.Id)return false;
            if(record.Began!=null&&s.Receipts.Any(x=>x.Principal==authority.Principal
                &&x.Id==record.Began.CommandId&&x.Revision==record.Began.Revision))return true;
            return receipt!=null&&record.Events.Any(x=>x.CommandId==receipt.Id&&x.Revision==receipt.Revision);
        }

        private static ExpeditionConditionalObligationV1[] TravelObligationsV1(Snapshot s,Command c,
            Authority observation,Authority authority,CommandReceipt receipt,bool ledgerAllowed)
        {
            var result=new List<ExpeditionConditionalObligationV1>();
            if(observation!=null&&observation.Controls(c.Actor)&&s.Actors.Any(x=>x.Id==c.Actor))
                result.Add(new ExpeditionConditionalObligationV1("travel.future_progress",ExpeditionDiagnosticStageV1.NativeContinuation,
                    ExpeditionObligationConditionV1.NativePartialTraversal,ExpeditionObligationConsequenceV1.ProgressRequiresNativeClockAndAllowance));
            if(c.Kind==CommandKind.BeginReinforcementApproach&&ReinforcementFactsAllowedV1(s,c,observation,authority,receipt))
                result.Add(new ExpeditionConditionalObligationV1("reinforcement.end_round_admission",ExpeditionDiagnosticStageV1.NativeContinuation,
                    ExpeditionObligationConditionV1.NativeReinforcementArrival,ExpeditionObligationConsequenceV1.AdmissionRequiresNativeEndRoundChecks));
            if((c.Kind==CommandKind.BeginWorldStep||c.Kind==CommandKind.ResumeWorldStep)&&ledgerAllowed)result.Add(DashObligationsV1[0]);
            return result.ToArray();
        }

        private static CommandReceipt TravelOriginV1(Snapshot s,WorldTraversalRecord edge,Authority authority)
        {
            var source=OwnFactReceiptV1(s,authority,edge.StartedRevision);
            if(source==null)return null;
            var command=CommandHistory.Read(source);
            bool ordinary=command.Kind==CommandKind.BeginWorldStep&&command.Actor==edge.ActorId
                &&command.X==edge.ToX-edge.FromX&&command.Y==edge.ToY-edge.FromY
                &&command.Target==(edge.Running?"run":"walk");
            bool reinforcement=command.Kind==CommandKind.BeginReinforcementApproach&&command.Actor==edge.ActorId
                &&s.Reinforcement?.OwnsApproach(edge)==true&&command.Target==s.Reinforcement.Definition.Id
                &&source.Id==s.Reinforcement.Began.CommandId;
            if(!ordinary&&!reinforcement)throw new InvalidOperationException("Traversal does not match its exact originating instruction.");
            return source;
        }

        private static bool TravelControlMatchesV1(CommandReceipt receipt,WorldTraversalRecord edge)
        {
            var command=CommandHistory.Read(receipt);
            return command.Actor==edge.ActorId&&(command.Kind==CommandKind.SuspendWorldStep||command.Kind==CommandKind.ResumeWorldStep);
        }

        private static bool ProjectTravelFactV1(List<ExpeditionFactV1> facts,ExpeditionFactDefinitionV1 definition,
            Snapshot s,Command c,Authority observation,Authority authority,CommandReceipt receipt,bool conflict,bool ledgerAllowed)
        {
            if(!TravelFactsKindV1(c.Kind))return false;
            string key=definition.Key;
            bool travel=key.StartsWith("travel.",StringComparison.Ordinal),reinforcement=key.StartsWith("reinforcement.",StringComparison.Ordinal);
            ExpeditionFactV1 Absent(ExpeditionFactAvailabilityV1 availability=ExpeditionFactAvailabilityV1.NotApplicable)
                =>new ExpeditionFactV1(definition,availability);
            ExpeditionFactV1 Present(ExpeditionValueV1 value,ExpeditionFactAvailabilityV1 availability,
                CommandReceipt cause=null,ExpeditionFactInstanceV1 instance=null)
                =>new ExpeditionFactV1(definition,availability,value,
                    causes:cause==null?null:new[]{new ExpeditionFactCauseV1(cause.Id,cause.Revision)},instance:instance);
            if(!travel&&!reinforcement) {
                // An off-calendar traveler need not have tactical Reaction/Press rows.
                // Preserve the separate ledger permission before testing their absence.
                if(ledgerAllowed&&WorldTiming.ForActor(s,c.Actor)==null
                    &&(key=="ledger.reaction_available.current"||key=="ledger.press_consumed.current")
                    &&!s.TacticalActors.Any(x=>x.ActorId==c.Actor)) {facts.Add(Absent());return true;}
                return false;
            }
            if(observation==null||!observation.Controls(c.Actor)||!s.Actors.Any(x=>x.Id==c.Actor)) {
                facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;
            }
            if(travel) {
                if(definition.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval) {facts.Add(Absent());return true;}
                if(key=="travel.edge.terminal_historical") {
                    facts.Add(Absent(receipt!=null?ExpeditionFactAvailabilityV1.NotRetained
                        :conflict?ExpeditionFactAvailabilityV1.Withheld:ExpeditionFactAvailabilityV1.NotApplicable));return true;
                }
                var edge=s.WorldTraversals.SingleOrDefault(x=>x.ActorId==c.Actor);
                bool originField=key=="travel.edge.started_revision.current"||key=="travel.edge.running.current";
                // Extended fields require an independently owned exact start/control
                // receipt. Current no-edge is already visible through the own-actor view.
                var origin=originField&&edge!=null?TravelOriginV1(s,edge,authority):null;
                if(originField&&edge!=null&&origin==null&&!s.Receipts.Any(x=>x.Principal==authority.Principal
                    &&x.Revision>edge.StartedRevision&&TravelControlMatchesV1(x,edge))) {
                    facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;
                }
                if(key=="travel.edge_present.current") {
                    facts.Add(Present(ExpeditionValueV1.OfBoolean(edge!=null),ExpeditionFactAvailabilityV1.ObservedCurrent));return true;
                }
                if(edge==null) {facts.Add(Absent());return true;}
                if(originField) {
                    facts.Add(Present(key=="travel.edge.started_revision.current"?ExpeditionValueV1.OfInteger(edge.StartedRevision)
                        :ExpeditionValueV1.OfBoolean(edge.Running),ExpeditionFactAvailabilityV1.ObservedCurrent,origin));return true;
                }
                var view=new ExpeditionTraversalView(s,edge);
                ExpeditionValueV1 value;
                switch(key) {
                    case "travel.edge.started_revision.current":value=ExpeditionValueV1.OfInteger(edge.StartedRevision);break;
                    case "travel.edge.running.current":value=ExpeditionValueV1.OfBoolean(edge.Running);break;
                    case "travel.edge.from.x.current":value=ExpeditionValueV1.OfInteger(view.FromX);break;
                    case "travel.edge.from.y.current":value=ExpeditionValueV1.OfInteger(view.FromY);break;
                    case "travel.edge.to.x.current":value=ExpeditionValueV1.OfInteger(view.ToX);break;
                    case "travel.edge.to.y.current":value=ExpeditionValueV1.OfInteger(view.ToY);break;
                    case "travel.edge.distance_feet.current":value=ExpeditionValueV1.OfQuantity(view.DistanceFeet,ExpeditionQuantityDimensionV1.DistanceFeet);break;
                    case "travel.edge.status.current":value=ExpeditionValueV1.OfTraversalStatus(view.Status);break;
                    case "travel.edge.exact.x.current":value=ExpeditionValueV1.OfQuantity(view.ExactX,ExpeditionQuantityDimensionV1.GridCoordinate);break;
                    case "travel.edge.exact.y.current":value=ExpeditionValueV1.OfQuantity(view.ExactY,ExpeditionQuantityDimensionV1.GridCoordinate);break;
                    case "travel.edge.remaining_feet.current":value=ExpeditionValueV1.OfQuantity(view.EdgeFeetRemaining,ExpeditionQuantityDimensionV1.DistanceFeet);break;
                    case "travel.edge.calendar_id.current":value=ExpeditionValueV1.OfIdentity(view.CalendarId);break;
                    case "travel.edge.interval_index.current":value=ExpeditionValueV1.OfInteger(view.IntervalIndex);break;
                    case "travel.edge.personal_start.current":value=ExpeditionValueV1.OfBoolean(view.PersonalStart);break;
                    case "travel.edge.movement_spent.current":value=ExpeditionValueV1.OfQuantity(view.MovementSpent,ExpeditionQuantityDimensionV1.DistanceFeet);break;
                    case "travel.edge.movement_remaining.current":value=ExpeditionValueV1.OfQuantity(view.MovementRemaining,ExpeditionQuantityDimensionV1.DistanceFeet);break;
                    default:throw new InvalidOperationException("Unbound travel field.");
                }
                facts.Add(Present(value,ExpeditionFactAvailabilityV1.ObservedCurrent,origin));return true;
            }
            if(!ReinforcementFactsAllowedV1(s,c,observation,authority,receipt)) {
                facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;
            }
            var record=s.Reinforcement;
            if(key=="reinforcement.pending.current") {
                facts.Add(Present(ExpeditionValueV1.OfBoolean(record.Pending),ExpeditionFactAvailabilityV1.ObservedCurrent));return true;
            }
            bool ownOrigin=record.Began!=null&&s.Receipts.Any(x=>x.Principal==authority.Principal
                &&x.Id==record.Began.CommandId&&x.Revision==record.Began.Revision);
            bool EventAllowed(ReinforcementEvent e)=>ownOrigin||receipt!=null&&e.CommandId==receipt.Id&&e.Revision==receipt.Revision;
            if(key.StartsWith("reinforcement.carried.",StringComparison.Ordinal)) {
                if(!ownOrigin&&(record.Joined==null||!EventAllowed(record.Joined))) {
                    facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;
                }
                if(record.Admission==null) {facts.Add(Absent());return true;}
                var carried=record.Admission.Carried.Single(x=>x.Interval.ActorId==c.Actor);
                var cause=s.Receipts.SingleOrDefault(x=>x.Principal==authority.Principal
                    &&x.Id==record.Joined.CommandId&&x.Revision==record.Joined.Revision);
                var value=key=="reinforcement.carried.movement_spent"?ExpeditionValueV1.OfQuantity(carried.Interval.MovementSpent,ExpeditionQuantityDimensionV1.DistanceFeet)
                    :key=="reinforcement.carried.action_spent"?ExpeditionValueV1.OfBoolean(carried.Interval.ActionSpent)
                    :key=="reinforcement.carried.dash_paid"?ExpeditionValueV1.OfBoolean(carried.Interval.DashPaid)
                    :key=="reinforcement.carried.reaction_available"?ExpeditionValueV1.OfBoolean(carried.Interval.ReactionAvailable)
                    :key=="reinforcement.carried.bonus_action_available"?ExpeditionValueV1.OfBoolean(carried.BonusActionAvailable)
                    :throw new InvalidOperationException("Unbound reinforcement carry field.");
                facts.Add(Present(value,ExpeditionFactAvailabilityV1.Retained,cause));return true;
            }
            // Permission above establishes the exact selected approach. Event identities
            // and cause metadata still require each event's independently own receipt.
            bool identities=key=="reinforcement.event.command_id";
            var events=record.Events.Where(e=>EventAllowed(e)&&(!identities||s.Receipts.Any(x=>x.Principal==authority.Principal
                &&x.Id==e.CommandId&&x.Revision==e.Revision))).ToArray();
            if(events.Length==0) {facts.Add(Absent(identities?ExpeditionFactAvailabilityV1.Withheld:ExpeditionFactAvailabilityV1.NotApplicable));return true;}
            for(int i=0;i<events.Length;i++) {
                var e=events[i];
                var cause=s.Receipts.SingleOrDefault(x=>x.Principal==authority.Principal&&x.Id==e.CommandId&&x.Revision==e.Revision);
                var value=key=="reinforcement.event.kind"?ExpeditionValueV1.OfReinforcementEvent(e.Kind)
                    :key=="reinforcement.event.revision"?ExpeditionValueV1.OfInteger(e.Revision)
                    :key=="reinforcement.event.at"?ExpeditionValueV1.OfTime(e.At)
                    :key=="reinforcement.event.distance_feet"?ExpeditionValueV1.OfQuantity(e.Distance,ExpeditionQuantityDimensionV1.DistanceFeet)
                    :key=="reinforcement.event.command_id"?ExpeditionValueV1.OfIdentity(e.CommandId)
                    :throw new InvalidOperationException("Unbound reinforcement event field.");
                facts.Add(Present(value,ExpeditionFactAvailabilityV1.Retained,cause,
                    new ExpeditionFactInstanceV1(ExpeditionFactInstanceKindV1.ReinforcementEvent,i,c.Actor)));
            }
            return true;
        }
    }
}
#endif
