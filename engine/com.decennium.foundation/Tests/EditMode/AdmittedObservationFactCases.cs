#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static ExpeditionAssessmentV1 ReadObservationFacts(ConnectedExpeditionSession session,Command command)
        {
            var sim=CastingSimulation(session);var before=Bytes(sim);
            var read=session.AssessCommandV1(ExpeditionSeat.Player,command,sim.Capture().Revision);
            int count=command.Kind==CommandKind.Hide?52:command.Kind==CommandKind.Search?62:command.Kind==CommandKind.CancelExplorationHide?37:32;
            Require(read.KnownFacts.Select(x=>x.Key).Distinct().Count()==count,"Observation omitted its registered field shape.");
            foreach(var f in read.KnownFacts) {
                bool available=f.Availability==ExpeditionFactAvailabilityV1.Retained||f.Availability==ExpeditionFactAvailabilityV1.ObservedCurrent;
                Require(f.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable&&f.Availability!=ExpeditionFactAvailabilityV1.Immediate,
                    "Observation projection failed or fabricated execution: "+f.Key+"/"+f.Availability);
                Require(available?f.Value!=null&&f.Value.Kind==f.ValueKind&&f.Values==null
                    :f.Value==null&&f.Values==null&&f.Instance==null&&f.Causes.Count==0,"Observation payload mismatch: "+f.Key);
            }
            Require(before.SequenceEqual(Bytes(sim)),"Observation read changed authoritative state.");return read;
        }
        // Deliberately malformed detached copies test technical-failure disclosure only;
        // they are not saved, submitted or represented as reachable gameplay states.
        private static IReadOnlyList<ExpeditionFactV1> DetachedObservationFacts(Snapshot state,Command command)
        {
            var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static;
            var grant=TestOnlySharedWorldPolicy.Host();
            return (IReadOnlyList<ExpeditionFactV1>)typeof(ConnectedExpeditionSession).GetMethod("ProjectTacticalAssessmentFactsV1",flags)
                .Invoke(null,new object[]{state,command,grant,grant,state.Receipts.Single(x=>x.Id==command.Id),false,false,"",ExpeditionDecisionKind.None,""});
        }
        private static void AddAdmittedObservationFactCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_observation_facts_ordinary_complete_cancel_restore",()=> {
                var ready=ConnectedExpeditionSession.Start();
                foreach(var c in QualityWalkthrough().Take(90))CommitVialRoute(ready,c);
                const string hero=ConnectedExpeditionSession.Hero,ally=ConnectedExpeditionSession.Companion;
                void Advance(ConnectedExpeditionSession target,int seconds) {
                    var s=CastingSimulation(target).Capture();
                    Require(target.SubmitSessionCommand(new Command("obs-clock-"+s.Revision,hero,s.Revision,CommandKind.AdvanceClock,x:seconds,y:1))
                        .Response==ExpeditionResponse.Committed,"Observation clock failed.");
                }
                void Walk(string actor,int dx,int dy) {ClericCommit(ready,actor,CommandKind.BeginWorldStep,"walk",dx,dy);Advance(ready,6);}
                var pose=CastingSimulation(ready).Capture().Actors.Single(x=>x.Id==ally);
                Require(pose.X==4&&pose.Y==3,"Qualified approach predecessor moved Companion.");Walk(ally,-1,0);Walk(ally,0,-1);
                pose=CastingSimulation(ready).Capture().Actors.Single(x=>x.Id==hero);
                Require(pose.X==1&&pose.Y==3,"Qualified approach predecessor moved Hero.");
                for(int i=0;i<3;i++)Walk(hero,0,-1);
                for(int i=0;i<6&&(ready.View(ExpeditionSeat.Player).Observation.HideStartId==null
                    ||ready.View(ExpeditionSeat.Player).Observation.SearchStartId==null);i++)Advance(ready,1);
                var view=ready.View(ExpeditionSeat.Player).Observation;
                Require(view.OrdinaryStageOpen&&view.HideStartId!=null&&view.SearchStartId!=null,"Real ordinary observation window not reached.");
                string path=Path.Combine(directory,"observation-facts-before.ddsave");ready.Save(path);
                foreach(bool cancel in new[]{false,true}) {
                    var session=ConnectedExpeditionSession.Start();session.Restore(path);
                    var restored=ConnectedExpeditionSession.Start();restored.Restore(path);
                    var state=CastingSimulation(session).Capture();
                    var hide=new Command("obs-hide-"+cancel,hero,state.Revision,CommandKind.Hide,view.HideStartId);
                    var search=new Command("obs-search-"+cancel,ally,state.Revision+1,CommandKind.Search,view.SearchStartId,1,0);
                    foreach(var current in new[]{session,restored}) {
                        var fresh=ReadObservationFacts(current,hide);
                        Require(fresh.Admissible&&fresh.ConditionalObligations.Count==0,"Fresh Hide invented an already pending obligation.");CommitVialRoute(current,hide);
                        Require(ReadObservationFacts(current,search).Admissible,"Ordinary Search assessment failed.");CommitVialRoute(current,search);
                        var pending=CastingSimulation(current).Capture();var h=pending.ExplorationHide.Pending;var q=pending.ExplorationSearch.Pending;
                        var read=ReadObservationFacts(current,hide);
                        Require(read.ConditionalObligations.Single().Key=="observation.due_check"
                            &&OperatorFact(read,"hide.attempt.status.current").Value.Code==nameof(ExplorationHideStatus.Pending)
                            &&OperatorFact(read,"hide.attempt.due_boundary").Value.Time==h.DueAt
                            &&OperatorFact(read,"guidance.consumed.actual").Availability==ExpeditionFactAvailabilityV1.Withheld
                            &&OperatorFact(read,"observation.action.id").Availability==ExpeditionFactAvailabilityV1.NotApplicable,
                            "Ordinary Hide exposed tactical/private outcome or lost pending lifecycle.");
                        read=ReadObservationFacts(current,search);
                        Require(OperatorFact(read,"search.attempt.id").Value.Identity==q.Id
                            &&OperatorFact(read,"search.attempt.status.current").Value.Code==nameof(ExplorationSearchViewStatus.Pending),
                            "Ordinary Search lost its public pending view.");
                        var missing=pending.Copy();missing.ExplorationHide=new ExplorationHideRecord(missing.ExplorationHide.Definition);
                        var broken=DetachedObservationFacts(missing,hide);
                        Require(broken.Single(x=>x.Key=="hide.attempt.id").Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable
                            &&broken.Where(x=>x.Key.StartsWith("observation.known.",StringComparison.Ordinal)).All(x=>x.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable)
                            &&broken.Single(x=>x.Key=="guidance.consumed.actual").Availability==ExpeditionFactAvailabilityV1.Withheld,
                            "Missing ordinary history became absence, hid independent knowledge or disclosed Hide Guidance.");
                        missing=pending.Copy();missing.ExplorationSearch=new ExplorationSearchRecord(missing.ExplorationSearch.Definition);
                        Require(DetachedObservationFacts(missing,search).Single(x=>x.Key=="search.attempt.id").Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable,
                            "Missing committed Search history became absence.");
                        if(cancel) {
                            var hc=new Command("obs-cancel-hide",hero,pending.Revision,CommandKind.CancelExplorationHide,h.Id);
                            Require(ReadObservationFacts(current,hc).Admissible&&ReadObservationFacts(current,hc).ConditionalObligations.Count==0,"Hide pending cancellation unavailable.");CommitVialRoute(current,hc);
                            var sc=new Command("obs-cancel-search",ally,pending.Revision+1,CommandKind.CancelExplorationSearch,q.Id);
                            Require(ReadObservationFacts(current,sc).Admissible,"Search cancellation unavailable.");CommitVialRoute(current,sc);
                            read=ReadObservationFacts(current,hc);
                            Require(OperatorFact(read,"hide.attempt.end_command_id").Value.Identity==hc.Id
                                &&OperatorFact(read,"hide.attempt.start_revision").Value.Integer==h.Revision,
                                "Cancellation rebound start or omitted own ending cause.");
                            var bytes=Bytes(CastingSimulation(current));
                            Require(current.Submit(ExpeditionSeat.Player,sc).Response==ExpeditionResponse.Duplicate
                                &&bytes.SequenceEqual(Bytes(CastingSimulation(current))),"Cancellation duplicate mutated state.");
                        } else Advance(current,6);
                        var after=CastingSimulation(current).Capture();h=after.ExplorationHide.Attempts.Single(x=>x.Id==h.Id);
                        q=after.ExplorationSearch.Attempts.Single(x=>x.Id==q.Id);
                        read=ReadObservationFacts(current,hide);var sr=ReadObservationFacts(current,search);
                        var publicSearch=current.View(ExpeditionSeat.Player).Observation.SearchAttempts.Single(x=>x.AttemptId==q.Id);
                        Require(OperatorFact(read,"hide.attempt.status.current").Value.Code==h.Status.ToString()
                            &&OperatorFact(read,"hide.attempt.end_revision").Value.Integer==h.End.Revision
                            &&OperatorFact(read,"hide.attempt.ended_at").Value.Time==h.End.At
                            &&OperatorFact(sr,"search.attempt.status.current").Value.Code==publicSearch.Status.ToString()
                            &&OperatorFact(sr,"search.attempt.end_revision").Value.Integer==q.End.Revision,
                            "Ended public attempt history mismatched native views.");
                        Require(read.ConditionalObligations.Count==0&&sr.ConditionalObligations.Count==0,"Ended attempt retained a pending due obligation.");
                        if(!cancel)Require(OperatorFact(read,"hide.attempt.end_command_id").Availability==ExpeditionFactAvailabilityV1.Withheld
                            &&OperatorFact(read,"hide.attempt.ended_at").Causes.Count==0
                            &&OperatorFact(sr,"search.attempt.end_command_id").Availability==ExpeditionFactAvailabilityV1.Withheld,
                            "Own attempt disclosed foreign operator clock identity.");
                        var stale=current.AssessCommandV1(ExpeditionSeat.Player,hide,after.Revision-1);
                        Require(stale.KnownFacts.All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Stale observation leaked facts.");
                        current.SetSeatEnabled(ExpeditionSeat.Player,false);
                        Require(current.AssessCommandV1(ExpeditionSeat.Player,hide,after.Revision).KnownFacts.Count==0,"Revoked observation retained history.");
                        current.SetSeatEnabled(ExpeditionSeat.Player,true);
                    }
                    Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(restored)))
                        &&OperatorFactSignature(ReadObservationFacts(session,search))==OperatorFactSignature(ReadObservationFacts(restored,search)),
                        "Ordinary observation restore diverged.");
                    session.Save(Path.Combine(directory,"observation-facts-after-"+cancel+".ddsave"));
                }
            });
            cases.Add("int05_observation_facts_tactical_hide_guided_search_restore",()=> {
                const string hero=ConnectedExpeditionSession.Hero,actor=ClericRpProfile.Actor;
                var session=CastingFirstOwnTurn();
                CommitVialRoute(session,new Command("obs-hide-benefit",actor,ShortRestCapture(session).Revision,CommandKind.CastKnownSpell,hero,
                    spellCast:new SpellCastRequest("guidance",willingTarget:true)));
                string hideBenefit=ShortRestCapture(session).SpellEffects.Last().Id;
                ClericEnd(session,actor);ClericGuard(session,hero);
                string initialPath=Path.Combine(directory,"observation-facts-before-empty-search.ddsave");session.Save(initialPath);
                var empty=NewCastingExpedition();empty.Restore(initialPath);var before=ShortRestCapture(empty);var pos=before.Actors.Single(x=>x.Id==hero);
                var noFinding=new Command("obs-empty-search",hero,before.Revision,CommandKind.Search,empty.View(ExpeditionSeat.Player).TurnId,pos.X,pos.Y,
                    guidance:new GuidanceChoice(hideBenefit));
                ReadObservationFacts(empty,noFinding);CommitVialRoute(empty,noFinding);var emptyRead=ReadObservationFacts(empty,noFinding);
                Require(OperatorFact(emptyRead,"search.action.outcome").Value.Code==nameof(ObservationActionOutcome.SearchNoFinding)
                    &&OperatorFact(emptyRead,"guidance.consumed.actual").Value.Boolean==false
                    &&ShortRestCapture(empty).RandomState==before.RandomState,"Empty Search invented Guidance use or roll.");
                ClericCommit(session,hero,CommandKind.TacticalStep,session.View(ExpeditionSeat.Player).TurnId,1,1);ClericDefender(session);
                ClericCommit(session,hero,CommandKind.TacticalStep,session.View(ExpeditionSeat.Player).TurnId,2,0);ClericDefender(session);
                var hide=new Command("obs-tactical-hide",hero,ShortRestCapture(session).Revision,CommandKind.Hide,
                    session.View(ExpeditionSeat.Player).TurnId,guidance:new GuidanceChoice(hideBenefit));
                Require(ReadObservationFacts(session,hide).Admissible,"Tactical Hide assessment unavailable.");CommitVialRoute(session,hide);
                var hidden=ShortRestCapture(session);var hr=ReadObservationFacts(session,hide);
                Require(OperatorFact(hr,"hide.action.recorded").Value.Boolean==true
                    &&OperatorFact(hr,"guidance.consumed.actual").Availability==ExpeditionFactAvailabilityV1.Withheld
                    &&OperatorFact(hr,"observation.action.id").Value.Identity==hidden.ObservationActions.Last().Id,
                    "Tactical Hide leaked check/use state or lost constant public recorded outcome.");
                var missing=hidden.Copy();missing.ObservationActions=missing.ObservationActions.Where(x=>x.Revision!=hidden.Revision).ToArray();
                var broken=DetachedObservationFacts(missing,hide);
                Require(broken.Single(x=>x.Key=="observation.action.id").Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable
                    &&broken.Single(x=>x.Key=="guidance.consumed.actual").Availability==ExpeditionFactAvailabilityV1.Withheld,
                    "Missing tactical history became absence or disclosed Hide Guidance.");
                var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static;
                var fallback=(IReadOnlyList<ExpeditionFactV1>)typeof(ConnectedExpeditionSession).GetMethod("UnavailableTacticalFactsV1",flags)
                    .Invoke(null,new object[]{CommandKind.Hide,ExpeditionFactAvailabilityV1.ProjectionUnavailable,true,true});
                Require(fallback.Single(x=>x.Key=="guidance.consumed.actual").Availability==ExpeditionFactAvailabilityV1.Withheld,
                    "Technical fallback changed fixed Hide Guidance privacy.");
                ClericEnd(session,hero);ClericDefender(session);ClericGuard(session,actor);
                CommitVialRoute(session,new Command("obs-search-benefit",actor,ShortRestCapture(session).Revision,CommandKind.CastKnownSpell,actor,
                    spellCast:new SpellCastRequest("guidance",willingTarget:true)));
                string benefit=ShortRestCapture(session).SpellEffects.Last().Id;
                ClericEnd(session,actor);ClericGuard(session,hero);ClericEnd(session,hero);ClericDefender(session);ClericGuard(session,actor);
                string path=Path.Combine(directory,"observation-facts-before-guided-search.ddsave");session.Save(path);
                var restored=NewCastingExpedition();restored.Restore(path);before=ShortRestCapture(session);
                var search=new Command("obs-guided-search",actor,before.Revision,CommandKind.Search,session.View(ExpeditionSeat.Player).TurnId,2,0,
                    guidance:new GuidanceChoice(benefit));
                foreach(var current in new[]{session,restored}) {
                    Require(ReadObservationFacts(current,search).Admissible,"Guided Search assessment failed.");CommitVialRoute(current,search);
                    var after=ShortRestCapture(current);var action=after.ObservationActions.Last();var read=ReadObservationFacts(current,search);
                    Require(after.GuidanceUses.Last().CheckKind==GuidanceCheckKind.Search
                        &&OperatorFact(read,"guidance.consumed.actual").Value.Boolean==true
                        &&OperatorFact(read,"guidance.consumed.actual").Causes.Single().OperationId==search.Id
                        &&OperatorFact(read,"search.action.outcome").Value.Code==action.Outcome.ToString()
                        &&OperatorFact(read,"search.found_actor_id.current").Availability==ExpeditionFactAvailabilityV1.Withheld
                        &&OperatorFact(read,"observation.known.evidence.current").Availability==ExpeditionFactAvailabilityV1.Withheld,
                        "Guided Search lost own consumption/outcome or expanded target/evidence disclosure.");
                    var bytes=Bytes(CastingSimulation(current));Require(current.Submit(ExpeditionSeat.Player,search).Response==ExpeditionResponse.Duplicate
                        &&bytes.SequenceEqual(Bytes(CastingSimulation(current))),"Guided Search retry rolled again.");
                }
                Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(restored)))
                    &&OperatorFactSignature(ReadObservationFacts(session,search))==OperatorFactSignature(ReadObservationFacts(restored,search)),
                    "Tactical observation replay diverged.");
            });
        }
    }
}
#endif
