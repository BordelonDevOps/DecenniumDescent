#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Decennium.Foundation.Laboratory;
namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void AddAdmittedSeatResultCases(Dictionary<string,Action> cases,string directory)
        {
            AddAdmittedImmediateStateResultCases(cases,directory);
            AddAdmittedWorkResourceResultCases(cases,directory);
            AddAdmittedPhysicalResultCases(cases,directory);
            AddAdmittedExecutionEvidenceCases(cases,directory);
            cases.Add("int05_seat_results_connected_legacy_parity_restore_and_history",()=> {
                var live=NewWorkControlExpedition();var legacy=NewWorkControlExpedition();int seats=0,immediate=0;
                Command first=null;ExpeditionSubmissionV1 firstResult=null;string firstSignature=null;
                foreach(var command in QualityWalkthrough()) {
                    var before=CastingSimulation(live).Capture();
                    if(command.Kind==CommandKind.AdvanceClock||command.Kind==CommandKind.EndFixedEncounter) {
                        CommitVialRoute(live,command);CommitVialRoute(legacy,command);continue;
                    }
                    var seat=command.Actor==ConnectedExpeditionSession.FirstOpponent?ExpeditionSeat.FirstOpponent:ExpeditionSeat.Player;
                    var result=live.SubmitCommandV1(seat,command);var old=legacy.Submit(seat,command);
                    var after=CastingSimulation(live).Capture();seats++;
                    Require(result.Disposition==ExpeditionSubmissionDispositionV1.Committed&&result.Legacy.Response==old.Response
                        &&result.Legacy.Revision==old.Revision&&result.BeforeObservationRevision==before.Revision
                        &&result.AfterObservationRevision==after.Revision&&result.MatchingReceiptRevision==after.Revision
                        &&Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(legacy))),
                        "Detailed seat endpoint diverged from the genuine legacy transaction: "+command.Id);
                    foreach(var fact in result.Facts.Where(x=>x.Availability==ExpeditionFactAvailabilityV1.Immediate)) {
                        immediate++;
                        Require(fact.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval&&fact.Causes.Single().OperationId==command.Id
                            &&fact.Causes.Single().Revision==after.Revision,"Immediate fact lost its real committed attempt binding.");
                        if(fact.Key=="clock.before")Require(fact.Value.Time.Value==before.RuleClock,"Before clock was reconstructed.");
                        if(fact.Key=="clock.after")Require(fact.Value.Time.Value==after.RuleClock,"After clock was reconstructed.");
                        if(fact.Key=="travel.edge_present.before")Require(fact.Value.Boolean==before.WorldTraversals.Any(x=>x.ActorId==command.Actor),"Before edge existence differs from actual native state.");
                        if(fact.Key=="travel.edge_present.after")Require(fact.Value.Boolean==after.WorldTraversals.Any(x=>x.ActorId==command.Actor),"After edge existence differs from actual native state.");
                    }
                    if(first==null) {first=command;firstResult=result;firstSignature=DiscoverySignature(result);}
                }
                Require(seats>40&&immediate>50,"Connected route did not exercise sufficient actual seat operations.");
                var sim=CastingSimulation(live);var snapshot=sim.Capture();var bytes=Bytes(sim);
                var history=live.ExplainResultV1(ExpeditionSeat.Player,first,snapshot.Revision);
                Require(history.Disposition==ExpeditionResultExplanationDispositionV1.Available&&history.MatchingReceiptRevision==1
                    &&ExplanationFactV1(history,"clock.before").Availability==ExpeditionFactAvailabilityV1.NotRetained,
                    "Later receipt explanation reassessed an old request or invented original time.");
                var duplicate=live.SubmitCommandV1(ExpeditionSeat.Player,first);
                Require(duplicate.Disposition==ExpeditionSubmissionDispositionV1.Duplicate&&duplicate.NativeResultRevision==1
                    &&duplicate.ObservedRevision==snapshot.Revision&&duplicate.Facts.All(x=>x.Availability!=ExpeditionFactAvailabilityV1.Immediate)
                    &&firstSignature==DiscoverySignature(firstResult)&&bytes.SequenceEqual(Bytes(sim)),"Retry repeated effects or rewrote retained immutable result.");
                string save=Path.Combine(directory,"seat-results-connected.ddsave");live.Save(save);
                var restored=NewWorkControlExpedition();restored.Restore(save);
                Require(DiscoverySignature(history)==DiscoverySignature(restored.ExplainResultV1(ExpeditionSeat.Player,first,snapshot.Revision))
                    &&bytes.SequenceEqual(Bytes(CastingSimulation(restored))),"Strict restore changed authorized receipt explanation.");
                var response=live.DescribeChoicesV1(ExpeditionSeat.Player,ConnectedExpeditionSession.Companion,snapshot.Revision)
                    .Choices.Single().Responses.SelectMany(x=>x.Examples).First(x=>x.Assessment.Admissible).Command;
                var continued=live.SubmitCommandV1(ExpeditionSeat.Player,response);
                var continuedRestore=restored.SubmitCommandV1(ExpeditionSeat.Player,response);
                Require(continued.Disposition==ExpeditionSubmissionDispositionV1.Committed
                    &&DiscoverySignature(continued)==DiscoverySignature(continuedRestore)
                    &&Bytes(sim).SequenceEqual(Bytes(CastingSimulation(restored))),"Restored public-result continuation was not deterministic.");
                live.Save(Path.Combine(directory,"seat-results-quality-continued.ddsave"));
            });
            cases.Add("int05_seat_results_authority_receipts_and_projection_fault",()=> {
                var live=ConnectedExpeditionSession.Start();var sim=CastingSimulation(live);var commands=QualityWalkthrough().Take(3).ToArray();
                var result=live.SubmitCommandV1(ExpeditionSeat.Player,commands[0]);
                Require(result.Disposition==ExpeditionSubmissionDispositionV1.Committed
                    &&ResultFactV1(result,"travel.edge_present.before").Value.Boolean==false
                    &&ResultFactV1(result,"travel.edge_present.after").Value.Boolean==true
                    &&ResultFactV1(result,"travel.edge.completed.actual").Availability==ExpeditionFactAvailabilityV1.Immediate
                    &&ResultFactV1(result,"travel.edge.completed.actual").Value.Boolean==false,
                    "Traversal result guessed completion from edge existence or lost the real interval.");
                CommitVialRoute(live,commands[1]);CommitVialRoute(live,commands[2]);
                var before=Bytes(sim);long revision=sim.Capture().Revision;
                Require(live.ExplainResultV1(ExpeditionSeat.Player,commands[0],revision-1).Disposition==ExpeditionResultExplanationDispositionV1.StaleObservation,
                    "Stale observation acquired receipt details.");
                var conflict=new Command(commands[0].Id,commands[0].Actor,commands[0].ExpectedRevision,CommandKind.BeginWorldStep,"walk",-1);
                Require(live.ExplainResultV1(ExpeditionSeat.Player,conflict,revision).Diagnostic.Code==ExpeditionConstraintCodeV1.CommandIdentityConflict,
                    "Conflicting payload acquired another command's receipt.");
                var absent=new Command("seat.no-history",commands[0].Actor,0,CommandKind.BeginWorldStep,"walk",99);
                Require(live.ExplainResultV1(ExpeditionSeat.Player,absent,revision).Disposition==ExpeditionResultExplanationDispositionV1.NotRetained,
                    "Missing history triggered a fresh native movement check.");
                var malformed=new Command("seat.core-shape",commands[0].Actor,revision,CommandKind.BeginWorldStep,"walk",1,combat:new CombatRequest("not-a-turn"));
                var denied=live.SubmitCommandV1(ExpeditionSeat.Player,malformed);
                Require(denied.Disposition==ExpeditionSubmissionDispositionV1.Rejected&&denied.CoreExecutionReached
                    &&denied.Diagnostic.Code==ExpeditionConstraintCodeV1.InvalidRequest&&denied.Diagnostic.Stage==ExpeditionDiagnosticStageV1.CorePreflight
                    &&denied.Facts.Count==0&&before.SequenceEqual(Bytes(sim)),"Actual Core denial was guessed or mutated state.");
                live.SetSeatEnabled(ExpeditionSeat.Player,false);
                var unauthorized=live.ExplainResultV1(ExpeditionSeat.Player,commands[0],revision-1);
                Require(unauthorized.Disposition==ExpeditionResultExplanationDispositionV1.NotAuthorized&&unauthorized.MatchingReceiptRevision==null
                    &&unauthorized.OperationId==null&&unauthorized.Facts.Count==0
                    &&live.SubmitCommandV1(ExpeditionSeat.Player,commands[0]).Disposition==ExpeditionSubmissionDispositionV1.Rejected,
                    "Revoked seat retained historical or retry authority.");
                live.SetSeatEnabled(ExpeditionSeat.Player,true);
                // Detached infrastructure-fault control; not a gameplay reachability claim.
                var fault=ConnectedExpeditionSession.Start();var faultSim=CastingSimulation(fault);
                var attempt=CapturedCallV1(fault,"SubmitCapturedV1",ExpeditionSeat.Player,commands[0]);
                var grant=CapturedCallV1(fault,"SeatGrant",ExpeditionSeat.Player);
                var committed=Bytes(faultSim);var field=typeof(Simulation).GetField("readStateV1",BindingFlags.Instance|BindingFlags.NonPublic);
                var publication=field.GetValue(faultSim);field.SetValue(faultSim,null);
                try {
                    var broken=(ExpeditionSubmissionV1)CapturedCallV1(fault,"ProjectSeatSubmissionV1",attempt,grant);
                    Require(broken.Disposition==ExpeditionSubmissionDispositionV1.Committed&&broken.MatchingReceiptRevision==1
                        &&broken.DetailAvailability==ExpeditionResultDetailAvailabilityV1.ProjectionUnavailable
                        &&committed.SequenceEqual(Bytes(faultSim)),"Projection defect replaced or repeated the real commit.");
                    Require(fault.ExplainResultV1(ExpeditionSeat.Player,commands[0],1).MatchingReceiptRevision==1,
                        "Failed optional explanation lost the known receipt.");
                } finally {field.SetValue(faultSim,publication);}
                Require(fault.SubmitCommandV1(ExpeditionSeat.Player,commands[0]).Disposition==ExpeditionSubmissionDispositionV1.Duplicate
                    &&committed.SequenceEqual(Bytes(faultSim)),"Retry after detail fault executed again.");
                fault.Save(Path.Combine(directory,"seat-results-fault-committed.ddsave"));
            });
        }
    }
}
#endif
