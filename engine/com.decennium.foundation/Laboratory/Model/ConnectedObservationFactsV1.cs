#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static bool ObservationFactsKindV1(CommandKind kind)
            =>kind==CommandKind.Hide||kind==CommandKind.Search||kind==CommandKind.CancelExplorationHide||kind==CommandKind.CancelExplorationSearch;
        private static bool OwnObservationActorV1(Snapshot s,Command c,Authority observation)
            =>observation!=null&&observation.Principal==PlayerGrant.Principal&&observation.Controls(c.Actor)&&s.Actors.Any(x=>x.Id==c.Actor);
        private static bool OrdinaryObservationActorV1(Snapshot s,Command c,Authority observation,bool hide)
            =>OwnObservationActorV1(s,c,observation)&&ConnectedExplorationObservation.IsSelected(s)
                &&(hide?s.ExplorationHide?.Definition.HiderId==c.Actor:s.ExplorationSearch?.Definition.SearcherId==c.Actor);
        private static ExpeditionConditionalObligationV1[] ObservationObligationsV1(Snapshot s,Command c,Authority observation,CommandReceipt receipt)
        {
            if(c.Kind!=CommandKind.Hide&&c.Kind!=CommandKind.Search)return Array.Empty<ExpeditionConditionalObligationV1>();
            bool hide=c.Kind==CommandKind.Hide;
            if(!OrdinaryObservationActorV1(s,c,observation,hide))return Array.Empty<ExpeditionConditionalObligationV1>();
            var h=hide?s.ExplorationHide.Pending:null;var q=!hide?s.ExplorationSearch.Pending:null;
            string id=hide?h?.Id:q?.Id,commandId=hide?h?.CommandId:q?.CommandId;
            long revision=hide?h?.Revision??0:q?.Revision??0;
            bool allowed=id!=null&&receipt!=null&&receipt.Id==commandId&&receipt.Revision==revision;
            return allowed?new[]{new ExpeditionConditionalObligationV1("observation.due_check",ExpeditionDiagnosticStageV1.NativeContinuation,
                ExpeditionObligationConditionV1.NativeOrdinaryObservationAttempt,ExpeditionObligationConsequenceV1.MayReachDueCheckOrEndBeforeIt)}
                :Array.Empty<ExpeditionConditionalObligationV1>();
        }
        private static CommandReceipt OwnObservationCauseV1(Snapshot s,Authority authority,string id,long revision)
            =>s.Receipts.SingleOrDefault(x=>x.Principal==authority.Principal&&x.Id==id&&x.Revision==revision);

        private static bool TacticalObservationReceiptV1(Snapshot s,Command c,CommandReceipt receipt)
        {
            if(receipt==null||c.Kind!=CommandKind.Hide&&c.Kind!=CommandKind.Search)return false;
            var encounter=EncounterHistory.AtRevision(s,receipt.Revision);
            if(encounter==null)return false;
            int index=Enumerable.Range(0,encounter.StartRevisions.Count).Last(x=>encounter.StartRevisions[x]<=receipt.Revision);
            int ordinal=encounter.ObservedOrdinals[index];
            return c.Target==encounter.Id+".turn."+ordinal.ToString(System.Globalization.CultureInfo.InvariantCulture)
                &&encounter.ActorAt(ordinal)==c.Actor;
        }
        private static ObservationActionRecord TacticalObservationActionV1(Snapshot s,Command c,CommandReceipt receipt)
        {
            if(!TacticalObservationReceiptV1(s,c,receipt))return null;
            var kind=c.Kind==CommandKind.Hide?ObservationActionKind.Hide:ObservationActionKind.Search;
            var action=s.ObservationActions.SingleOrDefault(x=>x.Revision==receipt.Revision&&x.ActorId==c.Actor&&x.Kind==kind);
            if(action==null)throw new InvalidOperationException("Committed tactical observation action is missing.");
            if(action.Id!="observation."+receipt.Revision.ToString(System.Globalization.CultureInfo.InvariantCulture)
                    +(kind==ObservationActionKind.Hide?".hide":".search"))
                throw new InvalidOperationException("Observation action lacks its exact tactical receipt binding.");
            return action;
        }

        private static bool ProjectObservationFactV1(List<ExpeditionFactV1> facts,ExpeditionFactDefinitionV1 definition,
            Snapshot s,Command c,Authority observation,Authority authority,CommandReceipt receipt,bool conflict)
        {
            if(!ObservationFactsKindV1(c.Kind))return false;
            string key=definition.Key;
            bool ordinary=key.StartsWith("hide.attempt.",StringComparison.Ordinal)||key.StartsWith("search.attempt.",StringComparison.Ordinal)
                ||key=="search.found_cell.x"||key=="search.found_cell.y";
            bool known=key.StartsWith("observation.known.",StringComparison.Ordinal);
            bool actionField=key.StartsWith("observation.action.",StringComparison.Ordinal)||key=="hide.action.recorded"
                ||key=="search.action.outcome"||key=="search.found_actor_id.current";
            bool guidance=key=="guidance.consumed.actual";
            if(!ordinary&&!known&&!actionField&&!guidance)return false;
            ExpeditionFactV1 Absent(ExpeditionFactAvailabilityV1 availability=ExpeditionFactAvailabilityV1.NotApplicable)
                =>new ExpeditionFactV1(definition,availability);
            ExpeditionFactV1 Present(ExpeditionValueV1 value,ExpeditionFactAvailabilityV1 availability,
                CommandReceipt cause=null,ExpeditionFactInstanceV1 instance=null)
                =>new ExpeditionFactV1(definition,availability,value,
                    causes:cause==null?null:new[]{new ExpeditionFactCauseV1(cause.Id,cause.Revision)},instance:instance);
            // Fixed regardless of request, benefit, observers, roll or native use record.
            if(guidance&&c.Kind==CommandKind.Hide) {facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
            if(!OwnObservationActorV1(s,c,observation)) {facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
            if(ordinary) {
                bool hide=key.StartsWith("hide.",StringComparison.Ordinal);
                if(!OrdinaryObservationActorV1(s,c,observation,hide)) {facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
                bool cancel=c.Kind==CommandKind.CancelExplorationHide||c.Kind==CommandKind.CancelExplorationSearch;
                var h=hide?s.ExplorationHide.Attempts.SingleOrDefault(x=>cancel?x.Id==c.Target
                    :receipt!=null&&x.CommandId==receipt.Id&&x.Revision==receipt.Revision):null;
                var q=!hide?s.ExplorationSearch.Attempts.SingleOrDefault(x=>cancel?x.Id==c.Target
                    :receipt!=null&&x.CommandId==receipt.Id&&x.Revision==receipt.Revision):null;
                if(h==null&&q==null) {
                    if(receipt!=null&&!TacticalObservationReceiptV1(s,c,receipt))
                        throw new InvalidOperationException("Committed ordinary observation attempt is missing.");
                    facts.Add(Absent(conflict?ExpeditionFactAvailabilityV1.Withheld:ExpeditionFactAvailabilityV1.NotApplicable));return true;
                }
                string startId=hide?h.CommandId:q.CommandId;long startRevision=hide?h.Revision:q.Revision;
                string endId=hide?h.End?.CommandId:q.End?.CommandId;
                long endRevision=hide?h.End?.Revision??0:q.End?.Revision??0;
                var start=OwnObservationCauseV1(s,authority,startId,startRevision);
                var end=endId==null?null:OwnObservationCauseV1(s,authority,endId,endRevision);
                if(cancel&&receipt!=null&&(end==null||receipt.Id!=end.Id||receipt.Revision!=end.Revision
                    ||(hide?h.Status!=ExplorationHideStatus.Cancelled:q.Status!=ExplorationSearchStatus.Cancelled)))
                    throw new InvalidOperationException("Cancellation receipt differs from its exact ended attempt.");
                if(start==null&&(!cancel||receipt==null||end==null)) {facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
                if(definition.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval) {facts.Add(Absent());return true;}
                // Same pure constructors used by the owning Simulation observation APIs;
                // never reenter those APIs from this already active native read scope.
                var hideView=hide?new ExplorationHideView(h):null;
                var result=!hide&&q.Status==ExplorationSearchStatus.Completed
                    ?s.ObservationActions.Single(x=>x.Id==q.End.ObservationId):null;
                var searchView=!hide?new ExplorationSearchView(q,result):null;
                if(key.EndsWith(".end_command_id",StringComparison.Ordinal)) {
                    facts.Add(end==null?Absent(ExpeditionFactAvailabilityV1.Withheld)
                        :Present(ExpeditionValueV1.OfIdentity(end.Id),ExpeditionFactAvailabilityV1.Retained,end));return true;
                }
                bool original=definition.TemporalMeaning==ExpeditionTemporalMeaningV1.OriginalCommit;
                bool current=definition.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentContinuation;
                if(!original&&!current&&endId==null) {facts.Add(Absent());return true;}
                ExpeditionValueV1 value;
                if(key.EndsWith(".id",StringComparison.Ordinal))value=ExpeditionValueV1.OfIdentity(hide?hideView.AttemptId:searchView.AttemptId);
                else if(key.EndsWith(".started_at",StringComparison.Ordinal))value=ExpeditionValueV1.OfTime(hide?hideView.StartedAt:searchView.StartedAt);
                else if(key.EndsWith(".due_boundary",StringComparison.Ordinal))value=ExpeditionValueV1.OfTime(hide?hideView.DueAt:searchView.DueAt);
                else if(key.EndsWith(".status.current",StringComparison.Ordinal))value=hide?ExpeditionValueV1.OfExplorationHideStatus(hideView.Status):ExpeditionValueV1.OfExplorationSearchStatus(searchView.Status);
                else if(key.EndsWith(".ended_at",StringComparison.Ordinal))value=ExpeditionValueV1.OfTime((hide?hideView.EndedAt:searchView.EndedAt).Value);
                else if(key.EndsWith(".start_revision",StringComparison.Ordinal))value=ExpeditionValueV1.OfInteger(startRevision);
                else if(key.EndsWith(".end_revision",StringComparison.Ordinal))value=ExpeditionValueV1.OfInteger(endRevision);
                else if(key=="search.found_cell.x"||key=="search.found_cell.y") {
                    if(searchView.Status!=ExplorationSearchViewStatus.Found) {facts.Add(Absent());return true;}
                    value=ExpeditionValueV1.OfInteger(key.EndsWith(".x",StringComparison.Ordinal)?searchView.FoundLocation.Value.X:searchView.FoundLocation.Value.Y);
                } else throw new InvalidOperationException("Unbound ordinary observation field.");
                facts.Add(Present(value,current?ExpeditionFactAvailabilityV1.ObservedCurrent:ExpeditionFactAvailabilityV1.Retained,
                    current?null:original?start:end));return true;
            }
            // Independently authorized current knowledge does not depend on retained action history.
            if(known&&ConnectedExplorationObservation.IsSelected(s)&&OrdinaryObservationOpen(s)) {
                    var locations=ObservationRules.KnownLocations(s,c.Actor);
                    if(locations.Count==0) {facts.Add(Absent());return true;}
                    for(int i=0;i<locations.Count;i++) {
                        var loc=locations[i];
                        var value=key=="observation.known.actor_id.current"?ExpeditionValueV1.OfIdentity(loc.ActorId)
                            :key=="observation.known.x.current"?ExpeditionValueV1.OfQuantity(loc.X,ExpeditionQuantityDimensionV1.GridCoordinate)
                            :key=="observation.known.y.current"?ExpeditionValueV1.OfQuantity(loc.Y,ExpeditionQuantityDimensionV1.GridCoordinate)
                            :key=="observation.known.evidence.current"?ExpeditionValueV1.OfObservationEvidence(loc.Evidence)
                            :ExpeditionValueV1.OfTime(loc.EvidenceAt);
                        facts.Add(Present(value,ExpeditionFactAvailabilityV1.ObservedCurrent,
                            instance:new ExpeditionFactInstanceV1(ExpeditionFactInstanceKindV1.KnownLocation,i,loc.ActorId)));
                    }
                    return true;
            }
            var action=TacticalObservationActionV1(s,c,receipt);
            bool tactical=s.ConnectedFrightened&&action!=null;
            if(known) {
                if(!tactical||!s.InventoryCombat||!s.Encounter.Order.Contains(c.Actor)||key.Contains(".evidence")) {
                    facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;
                }
                // Tactical extension is only existing VisibleOpponents identity/cell.
                // Its view carries no evidence kind/time, so those are not synthesized.
                var visible=s.Actors.Where(x=>!observation.Controls(x.Id)&&s.Encounter.Order.Contains(x.Id)
                    &&ObservationRules.CanSee(s,c.Actor,x.Id)).ToArray();
                if(visible.Length==0) {facts.Add(Absent());return true;}
                for(int i=0;i<visible.Length;i++) {
                    var actor=visible[i];var value=key=="observation.known.actor_id.current"?ExpeditionValueV1.OfIdentity(actor.Id)
                        :ExpeditionValueV1.OfQuantity(new RuleQuantity(key=="observation.known.x.current"?actor.X:actor.Y),ExpeditionQuantityDimensionV1.GridCoordinate);
                    facts.Add(Present(value,ExpeditionFactAvailabilityV1.ObservedCurrent,
                        instance:new ExpeditionFactInstanceV1(ExpeditionFactInstanceKindV1.KnownLocation,i,actor.Id)));
                }
                return true;
            }
            if(guidance) {
                if(!s.ConnectedClericCasting) {facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
                if(c.Guidance==null) {facts.Add(Absent());return true;}
                if(!tactical) {facts.Add(Absent(receipt==null&&!conflict?ExpeditionFactAvailabilityV1.NotApplicable:ExpeditionFactAvailabilityV1.Withheld));return true;}
                var benefit=s.SpellEffects.SingleOrDefault(x=>x.Id==c.Guidance.EffectId&&x.SpellId=="guidance"&&x.TargetId==c.Actor);
                if(benefit==null) {facts.Add(Absent(ExpeditionFactAvailabilityV1.Withheld));return true;}
                var use=s.GuidanceUses.SingleOrDefault(x=>x.EffectId==benefit.Id&&x.CommandId==receipt.Id&&x.Revision==receipt.Revision
                    &&x.ActorId==c.Actor&&x.CheckId==action.Id&&x.CheckKind==GuidanceCheckKind.Search);
                facts.Add(Present(ExpeditionValueV1.OfBoolean(use!=null),ExpeditionFactAvailabilityV1.Retained,receipt));return true;
            }
            if(!tactical) {facts.Add(Absent(receipt==null&&conflict?ExpeditionFactAvailabilityV1.Withheld:ExpeditionFactAvailabilityV1.NotApplicable));return true;}
            if(key=="search.found_actor_id.current") {
                bool knownTarget=action.Outcome==ObservationActionOutcome.SearchFound
                    &&(OrdinaryObservationOpen(s)&&ObservationRules.KnownLocations(s,c.Actor).Any(x=>x.ActorId==action.TargetId)
                        ||s.InventoryCombat&&s.Encounter.Order.Contains(c.Actor)&&s.Encounter.Order.Contains(action.TargetId)
                        &&!observation.Controls(action.TargetId)&&ObservationRules.CanSee(s,c.Actor,action.TargetId));
                facts.Add(knownTarget?Present(ExpeditionValueV1.OfIdentity(action.TargetId),ExpeditionFactAvailabilityV1.ObservedCurrent)
                    :Absent(ExpeditionFactAvailabilityV1.Withheld));return true;
            }
            var actionValue=key=="observation.action.id"?ExpeditionValueV1.OfIdentity(action.Id)
                :key=="observation.action.actor_id"?ExpeditionValueV1.OfIdentity(action.ActorId)
                :key=="observation.action.kind"?ExpeditionValueV1.OfObservationKind(action.Kind)
                :key=="observation.action.revision"?ExpeditionValueV1.OfInteger(action.Revision)
                :key=="observation.action.at"?ExpeditionValueV1.OfTime(action.At)
                :key=="observation.action.cell.x"?ExpeditionValueV1.OfQuantity(action.X,ExpeditionQuantityDimensionV1.GridCoordinate)
                :key=="observation.action.cell.y"?ExpeditionValueV1.OfQuantity(action.Y,ExpeditionQuantityDimensionV1.GridCoordinate)
                :key=="hide.action.recorded"?ExpeditionValueV1.OfBoolean(true)
                :key=="search.action.outcome"?ExpeditionValueV1.OfSearchOutcome(action.Outcome)
                :throw new InvalidOperationException("Unbound tactical observation field.");
            facts.Add(Present(actionValue,ExpeditionFactAvailabilityV1.Retained,receipt));return true;
        }
    }
}
#endif
