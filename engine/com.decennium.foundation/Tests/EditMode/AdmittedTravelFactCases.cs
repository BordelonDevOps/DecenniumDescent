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
        private static ExpeditionAssessmentV1 ReadTravelFacts(ConnectedExpeditionSession session,Command command)
        {
            var sim=CastingSimulation(session);var bytes=Bytes(sim);
            var result=session.AssessCommandV1(ExpeditionSeat.Player,command,sim.Capture().Revision);
            int count=command.Kind==CommandKind.BeginWorldStep?63:command.Kind==CommandKind.SuspendWorldStep?66
                :command.Kind==CommandKind.ResumeWorldStep?69:71;
            Require(result.KnownFacts.Select(x=>x.Key).Distinct().Count()==count,"Travel omitted registered fields.");
            foreach(var fact in result.KnownFacts) {
                bool available=fact.Availability==ExpeditionFactAvailabilityV1.Retained||fact.Availability==ExpeditionFactAvailabilityV1.ObservedCurrent;
                Require(fact.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable&&fact.Availability!=ExpeditionFactAvailabilityV1.Immediate,
                    "Travel projection failed or invented an attempt: "+fact.Key+"/"+fact.Availability);
                Require(available?fact.Value!=null&&fact.Value.Kind==fact.ValueKind&&fact.Values==null
                    :fact.Value==null&&fact.Values==null&&fact.Instance==null&&fact.Causes.Count==0,"Travel payload mismatch: "+fact.Key);
            }
            Require(bytes.SequenceEqual(Bytes(sim)),"Travel assessment changed authoritative state.");
            return result;
        }
        private static void AddAdmittedTravelFactCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_travel_facts_fractional_suspend_resume_run_restore",()=> {
                var session=NewWorkControlExpedition();const string actor=ConnectedExpeditionSession.Hero;
                Snapshot State()=>CastingSimulation(session).Capture();
                Command Input(string id,CommandKind kind,string target="",int x=0,int y=0)
                    =>new Command(id,actor,State().Revision,kind,target,x,y);
                void Advance(ConnectedExpeditionSession current,string id,int n,int d=1) {
                    Require(current.SubmitSessionCommand(new Command(id,actor,CastingSimulation(current).Capture().Revision,
                        CommandKind.AdvanceClock,x:n,y:d)).Response==ExpeditionResponse.Committed,"Travel clock failed.");
                }
                var origin=State().Actors.Single(x=>x.Id==actor);
                var start=Input("travel-facts-start",CommandKind.BeginWorldStep,"walk",1);
                var fresh=ReadTravelFacts(session,start);
                Require(fresh.Admissible&&OperatorFact(fresh,"travel.edge_present.current").Value.Boolean==false
                    &&OperatorFact(fresh,"travel.edge.completed.actual").Availability==ExpeditionFactAvailabilityV1.NotApplicable,
                    "Fresh travel invented execution.");
                Require(session.Submit(ExpeditionSeat.Player,start).Response==ExpeditionResponse.Committed,"Travel begin failed.");
                Advance(session,"travel-facts-partial",1,7);
                var edge=State().WorldTraversals.Single(x=>x.ActorId==actor);
                var read=ReadTravelFacts(session,start);var own=session.View(ExpeditionSeat.Player).Actors.Single(x=>x.Position.Id==actor).Traversal;
                Require(edge.DistanceFeet>default(RuleQuantity)&&edge.DistanceFeet<new RuleQuantity(5)
                    &&OperatorFact(read,"travel.edge.distance_feet.current").Value.Quantity==edge.DistanceFeet
                    &&OperatorFact(read,"travel.edge.exact.x.current").Value.Quantity==own.ExactX
                    &&OperatorFact(read,"travel.edge.exact.x.current").Value.Dimension==ExpeditionQuantityDimensionV1.GridCoordinate
                    &&OperatorFact(read,"travel.edge.remaining_feet.current").Value.Quantity==new RuleQuantity(5)-edge.DistanceFeet
                    &&OperatorFact(read,"travel.edge.started_revision.current").Value.Integer==edge.StartedRevision
                    &&OperatorFact(read,"travel.edge.started_revision.current").Causes.Single().OperationId==start.Id
                    &&OperatorFact(read,"travel.edge.running.current").Value.Boolean==false
                    &&OperatorFact(read,"travel.edge.from.x.current").IntegerWidth==ExpeditionIntegerWidthV1.Int32,
                    "Partial travel lost exact distance/coordinate units or original cause.");
                var suspend=Input("travel-facts-suspend",CommandKind.SuspendWorldStep);ReadTravelFacts(session,suspend);
                Require(session.Submit(ExpeditionSeat.Player,suspend).Response==ExpeditionResponse.Committed,"Suspend failed.");
                Advance(session,"travel-facts-paused-clock",6);
                read=ReadTravelFacts(session,suspend);
                Require(OperatorFact(read,"travel.edge.status.current").Value.Code==nameof(WorldTraversalStatus.Suspended)
                    &&OperatorFact(read,"travel.edge.distance_feet.current").Value.Quantity==edge.DistanceFeet
                    &&OperatorFact(read,"travel.edge.started_revision.current").Causes.Single().OperationId==start.Id,
                    "Pause changed progress or rebound the original edge to its control receipt.");
                // Detached permission probes only; these do not establish a new reachable host origin.
                var detached=State();var startReceipt=detached.Receipts.Single(x=>x.Id==start.Id);
                startReceipt.Principal="TEST_ONLY.foreign-traveler";
                var grant=TestOnlySharedWorldPolicy.Host();
                var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static;
                var definitions=(System.Collections.IDictionary)typeof(ConnectedExpeditionSession).GetField("TacticalFactDefinitionsV1",flags).GetValue(null);
                ExpeditionFactV1 Probe(string key) {
                    var facts=new List<ExpeditionFactV1>();
                    typeof(ConnectedExpeditionSession).GetMethod("ProjectTravelFactV1",flags).Invoke(null,
                        new object[]{facts,definitions[key],detached,suspend,grant,grant,detached.Receipts.Single(x=>x.Id==suspend.Id),false,true});
                    return facts.Single();
                }
                Require(Probe("travel.edge.started_revision.current").Value.Integer==edge.StartedRevision
                    &&Probe("travel.edge.running.current").Value.Boolean==false
                    &&Probe("travel.edge.started_revision.current").Causes.Count==0,
                    "Exact own control did not authorize extension or leaked the foreign start cause.");
                detached.Receipts.Single(x=>x.Id==suspend.Id).Principal="TEST_ONLY.foreign-traveler";
                Require(Probe("travel.edge.running.current").Availability==ExpeditionFactAvailabilityV1.Withheld,
                    "Foreign start and control acquired private extension values.");
                string path=Path.Combine(directory,"travel-facts-paused.ddsave");session.Save(path);
                var restored=NewWorkControlExpedition();restored.Restore(path);
                var resume=Input("travel-facts-resume",CommandKind.ResumeWorldStep);
                foreach(var current in new[]{session,restored}) {
                    Require(ReadTravelFacts(current,resume).Admissible,"Restored resume unavailable.");
                    Require(current.Submit(ExpeditionSeat.Player,resume).Response==ExpeditionResponse.Committed,"Resume failed.");
                    Advance(current,"travel-facts-arrival",3);
                    var terminal=ReadTravelFacts(current,resume);
                    Require(OperatorFact(terminal,"travel.edge_present.current").Value.Boolean==false
                        &&OperatorFact(terminal,"travel.edge.started_revision.current").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                        &&OperatorFact(terminal,"travel.edge.running.current").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                        &&OperatorFact(terminal,"travel.edge.distance_feet.current").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                        &&OperatorFact(terminal,"travel.edge.terminal_historical").Availability==ExpeditionFactAvailabilityV1.NotRetained
                        &&OperatorFact(terminal,"travel.edge.completed.actual").Availability==ExpeditionFactAvailabilityV1.NotApplicable,
                        "Absent edge was promoted to historical completion.");
                    var before=Bytes(CastingSimulation(current));
                    Require(current.Submit(ExpeditionSeat.Player,resume).Response==ExpeditionResponse.Duplicate
                        &&before.SequenceEqual(Bytes(CastingSimulation(current))),"Travel duplicate executed twice.");
                }
                Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(restored)))
                    &&State().Actors.Single(x=>x.Id==actor).X==origin.X+1,"Restored travel diverged.");
                var run=Input("travel-facts-run",CommandKind.BeginWorldStep,"run",-1);
                foreach(var current in new[]{session,restored}) {
                    Require(current.Submit(ExpeditionSeat.Player,run).Response==ExpeditionResponse.Committed,"Running failed.");
                    read=ReadTravelFacts(current,run);
                    Require(OperatorFact(read,"travel.edge.running.current").Value.Boolean==true
                        &&OperatorFact(read,"ledger.dash_paid.current").Value.Boolean==true
                        &&OperatorFact(read,"cost.historical").Availability==ExpeditionFactAvailabilityV1.NotRetained,
                        "Run did not expose actual paid Dash independently of historical cost.");
                    var stale=current.AssessCommandV1(ExpeditionSeat.Player,run,CastingSimulation(current).Capture().Revision-1);
                    Require(stale.KnownFacts.All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Stale travel leaked values.");
                    current.SetSeatEnabled(ExpeditionSeat.Player,false);
                    Require(current.AssessCommandV1(ExpeditionSeat.Player,run,CastingSimulation(current).Capture().Revision).KnownFacts.Count==0,
                        "Revoked seat retained travel history.");current.SetSeatEnabled(ExpeditionSeat.Player,true);
                    Advance(current,"travel-facts-run-arrival",3);
                }
                Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(restored)))
                    &&State().Actors.Single(x=>x.Id==actor).X==origin.X,"Run continuation diverged after restore.");
                session.Save(Path.Combine(directory,"travel-facts-completed.ddsave"));
            });
            cases.Add("int05_reinforcement_facts_real_approach_control_admission_restore",()=> {
                var session=StartVialScenario(NewWorkControlExpedition());
                const string hero=ConnectedExpeditionSession.Hero,ally=ConnectedExpeditionSession.Companion;
                var walk=new Command("travel-facts-off-calendar",ally,CastingSimulation(session).Capture().Revision,CommandKind.BeginWorldStep,"walk",x:-1);
                Require(session.Submit(ExpeditionSeat.Player,walk).Response==ExpeditionResponse.Committed,"Off-calendar walk failed.");
                var ordinary=ReadTravelFacts(session,walk);
                Require(OperatorFact(ordinary,"travel.edge.personal_start.current").Value.Boolean==false
                    &&OperatorFact(ordinary,"activity.calendar_id.current").Value.Identity!=null,
                    "Own off-calendar traversal acquired a tactical calendar or lost its activity ledger.");
                ClericCommit(session,hero,CommandKind.AdvanceClock,x:6,y:1);
                ClericCommit(session,hero,CommandKind.BeginWorldStep,"walk",-1);
                ClericCommit(session,hero,CommandKind.AdvanceClock,x:12,y:1);
                var s=CastingSimulation(session).Capture();
                var begin=new Command("travel-facts-reinforcement",ally,s.Revision,CommandKind.BeginReinforcementApproach,s.Reinforcement.Definition.Id);
                var fresh=ReadTravelFacts(session,begin);
                Require(fresh.Admissible&&fresh.KnownFacts.Where(x=>x.Key.StartsWith("reinforcement.",StringComparison.Ordinal))
                    .All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Unowned approach existence was disclosed.");
                Require(session.Submit(ExpeditionSeat.Player,begin).Response==ExpeditionResponse.Committed,"Approach failed.");
                var read=ReadTravelFacts(session,begin);
                Require(OperatorFact(read,"reinforcement.pending.current").Value.Boolean==true
                    &&OperatorFact(read,"reinforcement.event.kind").Value.Code==nameof(ReinforcementEventKind.Began)
                    &&OperatorFact(read,"reinforcement.carried.action_spent").Availability==ExpeditionFactAvailabilityV1.NotApplicable,
                    "Beginning approach was confused with admission.");
                var pause=new Command("travel-facts-reinforcement-pause",ally,CastingSimulation(session).Capture().Revision,CommandKind.SuspendWorldStep);
                Require(session.Submit(ExpeditionSeat.Player,pause).Response==ExpeditionResponse.Committed,"Approach pause failed.");
                ReadTravelFacts(session,pause);
                string path=Path.Combine(directory,"travel-facts-reinforcement-paused.ddsave");session.Save(path);
                var restored=NewWorkControlExpedition();restored.Restore(path);
                var resume=new Command("travel-facts-reinforcement-resume",ally,CastingSimulation(session).Capture().Revision,CommandKind.ResumeWorldStep);
                foreach(var current in new[]{session,restored}) {
                    Require(ReadTravelFacts(current,resume).Admissible,"Approach resume unavailable.");
                    Require(current.Submit(ExpeditionSeat.Player,resume).Response==ExpeditionResponse.Committed,"Approach resume failed.");
                    ClericGuard(current,hero);
                    ClericCommit(current,hero,CommandKind.TacticalStep,current.View(ExpeditionSeat.Player).TurnId,y:2);
                    ClericDefender(current);ClericEnd(current,hero);ClericDefender(current);
                    var after=CastingSimulation(current).Capture();var record=after.Reinforcement;
                    Require(record.Admission!=null&&record.Arrival!=null&&record.Joined!=null,"Real approach did not reach admission.");
                    read=ReadTravelFacts(current,begin);
                    var events=read.KnownFacts.Where(x=>x.Key=="reinforcement.event.kind").ToArray();
                    Require(events.Select(x=>x.Value.Code).SequenceEqual(record.Events.Select(x=>x.Kind.ToString()))
                        &&events.Select(x=>x.Instance.PublicOrdinal).SequenceEqual(Enumerable.Range(0,events.Length))
                        &&events.All(x=>x.Instance.Kind==ExpeditionFactInstanceKindV1.ReinforcementEvent&&x.Instance.SubjectId==ally)
                        &&OperatorFact(read,"reinforcement.pending.current").Value.Boolean==false
                        &&OperatorFact(read,"reinforcement.carried.movement_spent").Value.Quantity==record.Admission.Carried.Single(x=>x.Interval.ActorId==ally).Interval.MovementSpent,
                        "Approach events or historical carried resources do not match native admission.");
                    foreach(var e in record.Events) {
                        var kind=events.Single(x=>x.Instance.PublicOrdinal==record.Events.ToList().IndexOf(e));
                        bool own=after.Receipts.Any(x=>x.Principal==TestOnlySharedWorldPolicy.Host().Principal&&x.Id==e.CommandId&&x.Revision==e.Revision);
                        Require(own?kind.Causes.Single().OperationId==e.CommandId:kind.Causes.Count==0,
                            "Reinforcement disclosed an unowned event cause.");
                    }
                    Require(read.KnownFacts.All(x=>x.Value?.Identity!=record.Definition.DirectorTieChoiceId),"Director tie identity leaked.");
                }
                // Detached receipt-ownership controls; no claim these substitutions are reachable saves.
                var detached=CastingSimulation(session).Capture();var recordForProbe=detached.Reinforcement;
                var grant=TestOnlySharedWorldPolicy.Host();var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static;
                var definitions=(System.Collections.IDictionary)typeof(ConnectedExpeditionSession).GetField("TacticalFactDefinitionsV1",flags).GetValue(null);
                ExpeditionFactV1[] Probe(string key,Command query) {
                    var facts=new List<ExpeditionFactV1>();
                    typeof(ConnectedExpeditionSession).GetMethod("ProjectTravelFactV1",flags).Invoke(null,
                        new object[]{facts,definitions[key],detached,query,grant,grant,detached.Receipts.Single(x=>x.Id==query.Id),false,true});
                    return facts.ToArray();
                }
                // Keep original and Resume owned, but make intervening Pause foreign.
                detached.Receipts.Single(x=>x.Id==pause.Id).Principal="TEST_ONLY.foreign-control";
                var ids=Probe("reinforcement.event.command_id",begin);
                Require(ids.All(x=>x.Value!=null&&x.Value.Identity!=pause.Id)
                    &&ids.Select(x=>x.Instance.PublicOrdinal).SequenceEqual(Enumerable.Range(0,ids.Length)),
                    "Foreign event identity created a placeholder count or a public ordinal gap.");
                detached.Receipts.Single(x=>x.Id==begin.Id).Principal="TEST_ONLY.foreign-start";
                var visible=Probe("reinforcement.event.kind",resume);
                Require(visible.Length==1&&visible[0].Value.Code==nameof(ReinforcementEventKind.Resumed)
                    &&visible[0].Instance.PublicOrdinal==0
                    &&Probe("reinforcement.carried.action_spent",resume).Single().Availability==ExpeditionFactAvailabilityV1.Withheld,
                    "Own control inherited foreign origin history or unrelated admission resources.");
                Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(restored)))
                    &&OperatorFactSignature(ReadTravelFacts(session,begin))==OperatorFactSignature(ReadTravelFacts(restored,begin)),
                    "Reinforcement save/restore changed gameplay or public facts.");
                session.Save(Path.Combine(directory,"travel-facts-reinforcement-admitted.ddsave"));
            });
        }
    }
}
#endif
