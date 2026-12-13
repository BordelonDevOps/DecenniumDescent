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
        private static void AddCampfireApproachMovementCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_approach_genuine_fractional_forward_reverse_and_guarded_budget",()=>{
                var policy=CampfireSourceScenario.CreateApproachPolicy();var sim=World(policy);
                string actor=CampfireSourceRosterContent.Thief;
                EntryBegin(policy,sim,actor);var initial=sim.Capture();
                EntryClockTo(policy,sim,actor,initial.WorldSchedule.Start(initial.WorldSchedule.Order.ToList().IndexOf(actor)));
                EntryCommit(sim,EntryOptions(policy,sim,actor).First(c=>c.Kind==CommandKind.Hide));
                EntryCommit(sim,EntryOptions(policy,sim,actor,true).First(c=>c.Kind==CommandKind.AdvanceClock));
                Require(sim.Capture().ObserverKnowledge.Any(x=>x.TargetId==actor&&x.HiddenAttemptId!=""),"Movement route did not earn its real Hide.");
                var route=new[]{(4,3),(3,3),(2,3),(1,3),(1,4),(1,5),(1,6),(1,7),(1,8),(1,9),(1,10)};
                foreach(var point in route){
                    if(sim.Capture().SourceApproach.Phase!=CampfireApproachPhase.Approach)break;
                    var body=sim.Capture().Actors.Single(x=>x.Id==actor);
                    EntryCommit(sim,EntryOptions(policy,sim,actor).First(c=>c.Kind==CommandKind.BeginWorldStep&&c.X==point.Item1-body.X&&c.Y==point.Item2-body.Y));
                    for(int guard=0;sim.Capture().WorldTraversals.Length>0&&sim.Capture().SourceApproach.Phase==CampfireApproachPhase.Approach;guard++){
                        Require(guard<12,"Actual approach edge did not reach its next native boundary.");
                        EntryCommit(sim,EntryOptions(policy,sim,actor,true).First(c=>c.Kind==CommandKind.AdvanceClock));
                    }
                }
                EntryResolveTie(policy,sim);
                for(int guard=0;sim.Capture().Encounter.CurrentActor!=actor;guard++){
                    Require(guard<10,"Actual first Thief turn was not reached.");EntryAdvanceTurn(policy,sim);
                }
                var unstanced=sim.Capture();var edge=unstanced.WorldTraversals.Single(x=>x.ActorId==actor);
                Require(edge.Status==WorldTraversalStatus.Suspended&&edge.DistanceFeet==new RuleQuantity(30,17)
                    &&unstanced.WorldIntervals.Single(x=>x.ActorId==actor).MovementSpent==new RuleQuantity(455,17),
                    "Regression must retain its genuine exact detection position and already-paid movement.");
                EntrySave(sim,Path.Combine(directory,"approach-movement-before-stance.ddsave"));
                Command Stance(Simulation state,CombatStance kind)=>EntryOptions(policy,state,actor)
                    .Single(c=>c.Kind==CommandKind.SelectCombatStance&&c.Combat.Stance==(int)kind);
                var guarded=EntryCopy(sim);EntryCommit(guarded,Stance(guarded,CombatStance.Guarded));
                var guardedState=guarded.Capture();var guardedBytes=Bytes(guarded);
                Require(TestOnlyClubAttackPolicy.WalkingSpeed(guardedState,actor)==25,"Actual Guarded Speed must retain its five-foot penalty.");
                foreach(var destination in new[]{(edge.FromX,edge.FromY),(edge.ToX,edge.ToY)}){
                    var command=new Command("approach.guard-refusal."+destination.Item1+"."+destination.Item2,actor,guardedState.Revision,
                        CommandKind.TacticalStep,guardedState.Encounter.CurrentTurnId,destination.Item1,destination.Item2);
                    var query=guarded.QueryCommand(EntryGrant(command),command);
                    Require(!query.Admissible&&query.Code=="InsufficientMovement"
                        &&guarded.Execute(EntryGrant(command),command).Outcome==Outcome.Rejected&&guardedBytes.SequenceEqual(Bytes(guarded)),
                        "Guarded must not invent fresh movement after the carried expenditure exceeds its current Speed.");
                }
                EntryCommit(sim,Stance(sim,CombatStance.Aggressive));var before=sim.Capture();var beforeBytes=Bytes(sim);
                Require(TestOnlyClubAttackPolicy.WalkingSpeed(before,actor)==30,"Aggressive must retain actual thirty-foot Speed.");
                foreach(bool reverse in new[]{false,true}){
                    int x=reverse?edge.FromX:edge.ToX,y=reverse?edge.FromY:edge.ToY;
                    var expected=reverse?new RuleQuantity(30,17):new RuleQuantity(55,17);
                    var option=EntryOptions(policy,sim,actor).SingleOrDefault(c=>c.Kind==CommandKind.TacticalStep&&c.X==x&&c.Y==y);
                    Require(option!=null,"An actual legal fractional endpoint is missing from native discovery.");
                    var query=sim.QueryCommand(EntryGrant(option),option);
                    Require(query.Admissible&&query.Costs.Single(c=>c.Kind=="movement-feet").ExactAmount==expected
                        &&beforeBytes.SequenceEqual(Bytes(sim)),"Endpoint discovery/query quoted nominal cost or mutated state.");
                    var branch=EntryCopy(sim);var restored=EntryCopy(branch);EntryCommit(branch,option);EntryCommit(restored,option);
                    var after=branch.Capture();var move=after.TacticalMoves.Last();var body=after.Actors.Single(a=>a.Id==actor);
                    Require(Bytes(branch).SequenceEqual(Bytes(restored))&&body.X==x&&body.Y==y&&!after.WorldTraversals.Any(e=>e.ActorId==actor)
                        &&move.Status==TacticalMoveStatus.Completed&&move.SourceApproachContext.CostFeet==expected
                        &&after.WorldIntervals.Single(a=>a.ActorId==actor).MovementSpent==new RuleQuantity(455,17)+expected
                        &&after.RandomState==before.RandomState,"Real endpoint settlement lost position, exact charge, RNG or restore equality.");
                    var final=Bytes(branch);Require(branch.Execute(EntryGrant(option),option).Outcome==Outcome.Duplicate&&final.SequenceEqual(Bytes(branch)),
                        "Matching endpoint retry charged or moved twice.");
                    EntrySave(branch,Path.Combine(directory,reverse?"approach-movement-reverse.ddsave":"approach-movement-forward.ddsave"));EntryReplay(branch);
                }
                File.WriteAllText(Path.Combine(directory,"approach-fractional-endpoint-coverage.txt"),
                    "GENUINE: paid Hide/path -> exact30/17 entry edge,455/17 spent -> Guarded25 correctly refuses -> separate Aggressive30 forks discover and commit forward55/17 and reverse30/17, with exact cost, restores, retries and complete receipt replay. No state/position/HP arrangements.\n");
            });
        }
    }
}
#endif
