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
        private static ExpeditionFactV1 ResultFactV1(ExpeditionSubmissionV1 result,string key)=>result.Facts.Single(f=>f.Key==key);
        private static ExpeditionFactV1 ExplanationFactV1(ExpeditionResultExplanationV1 result,string key)=>result.Facts.Single(f=>f.Key==key);
        private static void AssertOperatorResultShapeV1(ExpeditionSubmissionV1 result)
        {
            Require(result.ApiVersion==1&&result.TestOnly&&result.ObservedRevision==result.AfterObservationRevision
                &&result.DetailAvailability==ExpeditionResultDetailAvailabilityV1.Available
                &&result.Facts.Count>0&&result.Facts.Select(f=>f.Key).Distinct().Count()==result.Facts.Count,
                "Operator result lost typed detail or registry shape.");
            var hidden=ResultFactV1(result,"clock.pending.owner_decision.current");
            Require(hidden.Availability==ExpeditionFactAvailabilityV1.Withheld&&hidden.Value==null&&hidden.Causes.Count==0,
                "Clock authority disclosed a participant's pending identity.");
            Require(result.CurrentContinuation.ObservedRevision==result.ObservedRevision
                &&result.CurrentContinuation.Facts.All(f=>f.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentContinuation),
                "Current continuation was relabelled as an original event.");
            foreach(var f in result.Facts) {
                Require(f.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable,"Required operator fact projection failed: "+f.Key);
                if(f.Availability==ExpeditionFactAvailabilityV1.Immediate)Require(f.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval
                    &&f.Value!=null&&f.Causes.Count==1&&f.Causes[0].Revision==result.MatchingReceiptRevision,
                    "Immediate field lacks the actual attempt/receipt binding: "+f.Key);
            }
        }
        private static void AddAdmittedOperatorResultCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_operator_results_connected_clock_closure_quality_and_restore",()=> {
                var live=NewWorkControlExpedition();var legacy=NewWorkControlExpedition();Command suspendedCommand=null;
                ExpeditionSubmissionV1 suspendedResult=null;int closures=0,operators=0;
                foreach(var command in QualityWalkthrough()) {
                    var before=CastingSimulation(live).Capture();
                    if(command.Kind==CommandKind.AdvanceClock||command.Kind==CommandKind.EndFixedEncounter) {
                        var result=live.SubmitSessionCommandV1(command);operators++;AssertOperatorResultShapeV1(result);
                        Require(result.Disposition==ExpeditionSubmissionDispositionV1.Committed&&result.CoreExecutionReached
                            &&result.NativeResultRevision==before.Revision+1&&result.MatchingReceiptRevision==before.Revision+1
                            &&result.BeforeObservationRevision==before.Revision&&result.AfterObservationRevision==before.Revision+1,
                            "Committed result misreported native/receipt/observation revisions.");
                        var after=CastingSimulation(live).Capture();
                        Require(ResultFactV1(result,"clock.before").Value.Time==before.RuleClock
                            &&ResultFactV1(result,"clock.after").Value.Time==after.RuleClock
                            &&ResultFactV1(result,"clock.elapsed.actual").Value.Time==RuleTime.FromFraction(
                                (System.Numerics.BigInteger)after.RuleClock.Numerator*before.RuleClock.Denominator
                                -(System.Numerics.BigInteger)before.RuleClock.Numerator*after.RuleClock.Denominator,
                                (System.Numerics.BigInteger)after.RuleClock.Denominator*before.RuleClock.Denominator),
                            "Actual clock interval was predicted or rounded.");
                        if(command.Kind==CommandKind.EndFixedEncounter) {
                            bool actual=after.ClosedEncounters.Any(x=>x.Encounter.Id==before.Encounter.Id&&x.ClosedRevision==after.Revision&&x.Reason==command.Id)
                                ||after.LaterEncounter?.FirstExit?.Encounter.Id==before.Encounter.Id
                                    &&after.LaterEncounter.FirstExit.ClosedRevision==after.Revision&&after.LaterEncounter.FirstExit.Reason==command.Id;
                            Require(ResultFactV1(result,"encounter.closed.actual").Value.Boolean==actual,"Committed was mistaken for actual encounter closure.");
                            if(actual)closures++;
                        }
                        if(result.NativeClockSuspended==true) {suspendedCommand=command;suspendedResult=result;}
                        var expected=legacy.SubmitSessionCommand(command);
                        Require(DiscoverySignature(result.Legacy)==DiscoverySignature(expected),"Public result changed the legacy operator response.");
                    } else { CommitVialRoute(live,command);CommitVialRoute(legacy,command); }
                    Require(Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(legacy))),"Public operator route diverged from legacy at "+command.Id);
                }
                Require(operators>10&&closures>0&&suspendedCommand!=null&&suspendedResult!=null,"Connected route did not exercise closure and committed quality suspension.");
                string retained=DiscoverySignature(suspendedResult);var state=CastingSimulation(live).Capture();
                Require(ResultFactV1(suspendedResult,"clock.core.suspended.actual").Value.Boolean==true
                    &&ResultFactV1(suspendedResult,"clock.native_suspended.current").Value.Boolean==true,
                    "Native current and immediate suspended fields disagree at the original attempt.");
                string path=Path.Combine(directory,"operator-result-quality-pending.ddsave");live.Save(path);
                var restored=NewWorkControlExpedition();restored.Restore(path);
                var explanation=live.ExplainSessionResultV1(suspendedCommand,state.Revision);
                Require(explanation.Disposition==ExpeditionResultExplanationDispositionV1.Available
                    &&explanation.DetailAvailability==ExpeditionResultDetailAvailabilityV1.Available
                    &&DiscoverySignature(explanation)==DiscoverySignature(restored.ExplainSessionResultV1(suspendedCommand,state.Revision))
                    &&ExplanationFactV1(explanation,"clock.core.suspended.actual").Availability==ExpeditionFactAvailabilityV1.NotRetained
                    &&ExplanationFactV1(explanation,"clock.native_suspended.current").Value.Boolean==true,
                    "Restored explanation backfilled an original interval or lost actual current suspension.");
                var response=live.DescribeChoicesV1(ExpeditionSeat.Player,ConnectedExpeditionSession.Companion,state.Revision).Choices.Single()
                    .Responses.SelectMany(d=>d.Examples).First(e=>e.Assessment.Admissible).Command;
                CommitVialRoute(live,response);CommitVialRoute(restored,response);
                state=CastingSimulation(live).Capture();var bytes=Bytes(CastingSimulation(live));
                explanation=live.ExplainSessionResultV1(suspendedCommand,state.Revision);
                Require(ExplanationFactV1(explanation,"clock.native_suspended.current").Value.Boolean==false
                    &&ExplanationFactV1(explanation,"clock.native_suspended.historical").Availability==ExpeditionFactAvailabilityV1.NotRetained
                    &&retained==DiscoverySignature(suspendedResult)&&bytes.SequenceEqual(Bytes(CastingSimulation(live)))
                    &&bytes.SequenceEqual(Bytes(CastingSimulation(restored))),"Resolving quality rewrote immutable original result or replayed historical time.");
                live.Save(Path.Combine(directory,"operator-result-quality-continued.ddsave"));
            });
            cases.Add("int05_operator_results_duplicate_receipt_explanation_and_denials",()=> {
                var live=ConnectedExpeditionSession.Start();var sim=CastingSimulation(live);var commands=QualityWalkthrough().Take(3).ToArray();
                CommitVialRoute(live,commands[0]);var original=live.SubmitSessionCommandV1(commands[1]);AssertOperatorResultShapeV1(original);
                CommitVialRoute(live,commands[2]);var before=Bytes(sim);long revision=sim.Capture().Revision;
                var duplicate=live.SubmitSessionCommandV1(commands[1]);AssertOperatorResultShapeV1(duplicate);
                Require(duplicate.Disposition==ExpeditionSubmissionDispositionV1.Duplicate&&duplicate.MatchingReceiptRevision==2
                    &&duplicate.NativeResultRevision==2&&duplicate.Legacy.Revision==3&&duplicate.ObservedRevision==3
                    &&ResultFactV1(duplicate,"clock.elapsed.actual").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                    &&duplicate.Facts.All(f=>f.Availability!=ExpeditionFactAvailabilityV1.Immediate)&&before.SequenceEqual(Bytes(sim)),
                    "Duplicate paid time again or confused original and current revisions.");
                var history=live.ExplainSessionResultV1(commands[1],revision);
                Require(history.Disposition==ExpeditionResultExplanationDispositionV1.Available&&history.MatchingReceiptRevision==2
                    &&ExplanationFactV1(history,"clock.before").Availability==ExpeditionFactAvailabilityV1.NotRetained
                    &&ExplanationFactV1(history,"clock.request.duration").Availability==ExpeditionFactAvailabilityV1.Retained,
                    "Historical explanation reconstructed original time or forgot retained request.");
                Require(live.ExplainSessionResultV1(commands[1],revision-1).Disposition==ExpeditionResultExplanationDispositionV1.StaleObservation,
                    "Stale observation exposed receipt history.");
                var conflict=new Command(commands[1].Id,ConnectedExpeditionSession.Hero,commands[1].ExpectedRevision,CommandKind.AdvanceClock,x:3,y:1);
                Require(live.ExplainSessionResultV1(conflict,revision).Diagnostic.Code==ExpeditionConstraintCodeV1.CommandIdentityConflict,
                    "Different payload acquired matching receipt details.");
                var missing=new Command("operator.no-history",ConnectedExpeditionSession.Hero,0,CommandKind.AdvanceClock,x:1,y:1);
                Require(live.ExplainSessionResultV1(missing,revision).Disposition==ExpeditionResultExplanationDispositionV1.NotRetained,
                    "No receipt triggered fresh gameplay eligibility or invented history.");
                var unauthorized=new Command(commands[1].Id,ConnectedExpeditionSession.Companion,0,CommandKind.AdvanceClock,x:2,y:1);
                var denied=live.ExplainSessionResultV1(unauthorized,revision-1);
                Require(denied.Disposition==ExpeditionResultExplanationDispositionV1.NotAuthorized&&denied.OperationId==null
                    &&denied.MatchingReceiptRevision==null&&denied.Facts.Count==0,"Operator authority did not precede history/freshness.");
                var coreBad=new Command("operator.core-shape",ConnectedExpeditionSession.Hero,revision,CommandKind.AdvanceClock,x:1,y:1,combat:new CombatRequest("not-a-real-turn"));
                var coreDenied=live.SubmitSessionCommandV1(coreBad);
                Require(coreDenied.Disposition==ExpeditionSubmissionDispositionV1.Rejected&&coreDenied.CoreExecutionReached
                    &&coreDenied.Diagnostic.Code==ExpeditionConstraintCodeV1.InvalidRequest
                    &&coreDenied.Diagnostic.Stage==ExpeditionDiagnosticStageV1.CorePreflight
                    &&coreDenied.Diagnostic.StageAvailability==ExpeditionFactAvailabilityV1.Immediate
                    &&coreDenied.MatchingReceiptRevision==null&&coreDenied.Facts.Count==0,
                    "Actual Core rejection lost its originating check or was re-assessed.");
                var nativeBad=new Command("operator.native-denied",ConnectedExpeditionSession.Hero,revision,CommandKind.AdvanceClock,x:1,y:0);
                var nativeDenied=live.SubmitSessionCommandV1(nativeBad);
                // SharedLaterEncounter original62 is the approved public request
                // shape origin. Actual dispatch now retains that exact constraint.
                Require(nativeDenied.Disposition==ExpeditionSubmissionDispositionV1.Rejected&&nativeDenied.CoreExecutionReached
                    &&nativeDenied.DetailAvailability==ExpeditionResultDetailAvailabilityV1.Available
                    &&nativeDenied.Diagnostic.Code==ExpeditionConstraintCodeV1.InvalidRequest
                    &&nativeDenied.Diagnostic.Stage==ExpeditionDiagnosticStageV1.NativeEligibility
                    &&nativeDenied.Diagnostic.StageAvailability==ExpeditionFactAvailabilityV1.Immediate
                    &&nativeDenied.MatchingReceiptRevision==null&&nativeDenied.Facts.Count==0
                    &&live.ExplainSessionResultV1(nativeBad,revision).Disposition==ExpeditionResultExplanationDispositionV1.NotRetained,
                    "Actual native payload rejection lost its source-bound diagnostic or fabricated receipt history.");
                Require(before.SequenceEqual(Bytes(sim)),"Read/retry/denial probes changed authoritative state.");
                live.Save(Path.Combine(directory,"operator-results-receipt-controls.ddsave"));
            });
            cases.Add("int05_operator_results_projection_failure_preserves_actual_commit",()=> {
                var live=ConnectedExpeditionSession.Start();var sim=CastingSimulation(live);
                var command=new Command("operator.projection-fault",ConnectedExpeditionSession.Hero,0,CommandKind.AdvanceClock,x:1,y:1);
                var attempt=CapturedCallV1(live,"SubmitSessionCommandCapturedV1",command);
                Require(CarrierValueV1<CommandResult>(attempt,"NativeResult").Outcome==Outcome.Committed,"Projection fault control did not actually commit.");
                var committed=Bytes(sim);var field=typeof(Simulation).GetField("readStateV1",BindingFlags.Instance|BindingFlags.NonPublic);
                var projection=field.GetValue(sim);field.SetValue(sim,null);
                try {
                    var result=(ExpeditionSubmissionV1)CapturedCallV1(live,"ProjectOperatorSubmissionV1",attempt);
                    Require(result.Disposition==ExpeditionSubmissionDispositionV1.Committed&&result.Legacy.Response==ExpeditionResponse.Committed
                        &&result.CoreExecutionReached&&result.NativeResultRevision==1&&result.MatchingReceiptRevision==1
                        &&result.DetailAvailability==ExpeditionResultDetailAvailabilityV1.ProjectionUnavailable
                        &&ResultFactV1(result,"clock.pending.owner_decision.current").Availability==ExpeditionFactAvailabilityV1.Withheld
                        &&committed.SequenceEqual(Bytes(sim)),"Failed rich projection rejected or repeated an already committed transaction.");
                    var read=live.ExplainSessionResultV1(command,1);
                    Require(read.Disposition==ExpeditionResultExplanationDispositionV1.ProjectionUnavailable&&read.MatchingReceiptRevision==1
                        &&committed.SequenceEqual(Bytes(sim)),"Explanation failure lost a real receipt or mutated state.");
                } finally {field.SetValue(sim,projection);}
                var duplicate=live.SubmitSessionCommandV1(command);AssertOperatorResultShapeV1(duplicate);
                Require(duplicate.Disposition==ExpeditionSubmissionDispositionV1.Duplicate&&committed.SequenceEqual(Bytes(sim)),
                    "Retry after failed projection executed the original command again.");
                live.Save(Path.Combine(directory,"operator-results-projection-committed.ddsave"));
            });
        }
    }
}
#endif
