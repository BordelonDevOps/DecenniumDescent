#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Decennium.Foundation.Laboratory;
namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static object CapturedCallV1(object owner,string name,params object[] args)
        {
            try { return owner.GetType().GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(owner,args); }
            catch(TargetInvocationException ex) { throw ex.InnerException; }
        }
        private static T CarrierValueV1<T>(object carrier,string name)
            =>(T)carrier.GetType().GetProperty(name).GetValue(carrier);
        private static object[] CarrierAdmissionsV1(object carrier)
            =>((IEnumerable)carrier.GetType().GetProperty("Admissions").GetValue(carrier)).Cast<object>().ToArray();
        private static object CaptureRouteV1(ConnectedExpeditionSession session,Command command)
            =>command.Kind==CommandKind.AdvanceClock||command.Kind==CommandKind.EndFixedEncounter
                ?CapturedCallV1(session,"SubmitSessionCommandCapturedV1",command)
                :CapturedCallV1(session,"SubmitCapturedV1",command.Actor==ConnectedExpeditionSession.FirstOpponent
                    ?ExpeditionSeat.FirstOpponent:ExpeditionSeat.Player,command);
        private static void AssertCapturedCommitV1(object carrier,Command command)
        {
            var native=CarrierValueV1<CommandResult>(carrier,"NativeResult");
            var legacy=CarrierValueV1<ExpeditionActionResult>(carrier,"Legacy");
            var before=CarrierValueV1<Snapshot>(carrier,"Before");var after=CarrierValueV1<Snapshot>(carrier,"After");
            Require(native?.Outcome==Outcome.Committed&&legacy.Response==ExpeditionResponse.Committed
                &&before.Revision==command.ExpectedRevision&&after.Revision==before.Revision+1
                &&native.Revision==after.Revision&&legacy.Revision==after.Revision
                &&after.Receipts.Length==before.Receipts.Length+1&&ReferenceEquals(command,CarrierValueV1<Command>(carrier,"Command")),
                "Carrier lost the actual single commit, command identity or bounded revisions.");
        }

        // A bounded dispatch test double, not a gameplay profile or reachability witness.
        // It makes primary/fallback admission and actual Resolve counts independently observable.
        private sealed class CarrierDispatchPolicyV1:ICommandPolicy,ICommandAdmissionPolicy
        {
            public string ContentFingerprint=>"TEST_ONLY.lab-v1";
            public bool TestOnly=>true;
            public readonly List<string> Assessed=new List<string>();
            public int Resolved;
            public string PrimaryFailure,SecondaryFailure,ExecutionFailure;
            public string ValidateState(Snapshot state)=>null;
            public bool SupportsAdmission(CommandKind kind)=>true;
            public string AssessAdmission(Snapshot state,Command command)
            { Assessed.Add(command.Id);return command.Id=="carrier.primary"?PrimaryFailure:SecondaryFailure; }
            public string Resolve(Snapshot state,Command command) { Resolved++;return ExecutionFailure; }
        }
        private static void AddAdmittedSubmissionCarrierCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_submission_carrier_host_prefix_native_rejection_and_receipt",()=> {
                var live=ConnectedExpeditionSession.Start();var sim=CastingSimulation(live);var bytes=Bytes(sim);
                void Host(Command command,string reason,ExpeditionSeat seat=ExpeditionSeat.Player) {
                    var result=CapturedCallV1(live,"SubmitCapturedV1",seat,command);
                    Require(CarrierValueV1<object>(result,"HostFailure")?.ToString()==reason
                        &&CarrierValueV1<CommandResult>(result,"NativeResult")==null&&Bytes(sim).SequenceEqual(bytes),
                        "Host prefix lost its actual rejection or reached execution: "+reason);
                }
                Host(null,"Authority");
                Host(new Command("carrier.operation",ConnectedExpeditionSession.Hero,0,CommandKind.Move),"Operation");
                Host(new Command("bad id",ConnectedExpeditionSession.Hero,0,CommandKind.BeginWorldStep,"walk",1),"Payload");
                Host(new Command("carrier.stale",ConnectedExpeditionSession.Hero,1,CommandKind.BeginWorldStep,"walk",1),"Revision");
                var denied=CaptureRouteV1(live,new Command("carrier.native",ConnectedExpeditionSession.Hero,0,CommandKind.BeginWorldStep,"walk",99));
                Require(CarrierValueV1<CommandResult>(denied,"NativeResult")?.Outcome==Outcome.Rejected
                    &&CarrierValueV1<object>(denied,"HostFailure")==null&&Bytes(sim).SequenceEqual(bytes),
                    "Native rejection was misreported as a host denial or mutated state.");
                var commands=QualityWalkthrough().Take(2).ToArray();
                foreach(var c in commands)AssertCapturedCommitV1(CaptureRouteV1(live,c),c);
                bytes=Bytes(sim);var duplicate=CaptureRouteV1(live,commands[0]);
                Require(CarrierValueV1<CommandResult>(duplicate,"NativeResult").Outcome==Outcome.Duplicate
                    &&CarrierValueV1<CommandResult>(duplicate,"NativeResult").Revision==1
                    &&CarrierValueV1<ExpeditionActionResult>(duplicate,"Legacy").Revision==2
                    &&Bytes(sim).SequenceEqual(bytes),"Original receipt revision was overwritten or duplicate executed again.");
                Host(new Command(commands[0].Id,commands[0].Actor,0,commands[0].Kind,"walk",-1),"ReceiptConflict");
                live.SetSeatEnabled(ExpeditionSeat.Player,false);Host(commands[0],"Authority");
                live.SetSeatEnabled(ExpeditionSeat.Player,true);
                live.Save(Path.Combine(directory,"carrier-commit-and-retry.ddsave"));
            });
            cases.Add("int05_submission_carrier_connected_quality_legacy_restore_parity",()=> {
                var live=NewWorkControlExpedition();var legacy=NewWorkControlExpedition();object suspended=null;
                foreach(var c in QualityWalkthrough()) {
                    var captured=CaptureRouteV1(live,c);AssertCapturedCommitV1(captured,c);CommitVialRoute(legacy,c);
                    Require(Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(legacy))),
                        "Captured and legacy connected executions diverged at "+c.Id);
                    var native=CarrierValueV1<CommandResult>(captured,"NativeResult");
                    if(native.IsSuspended)suspended=captured;
                }
                Require(suspended!=null&&CarrierValueV1<CommandResult>(suspended,"NativeResult").Outcome==Outcome.Committed,
                    "Genuine quality clock suspension lost its independently committed outcome.");
                string save=Path.Combine(directory,"carrier-quality-pending.ddsave");live.Save(save);
                var restored=NewWorkControlExpedition();restored.Restore(save);
                var command=live.DescribeChoicesV1(ExpeditionSeat.Player,ConnectedExpeditionSession.Companion,
                    CastingSimulation(live).Capture().Revision).Choices.Single().Responses.SelectMany(d=>d.Examples).First(e=>e.Assessment.Admissible).Command;
                var a=CaptureRouteV1(live,command);var b=CaptureRouteV1(restored,command);AssertCapturedCommitV1(a,command);AssertCapturedCommitV1(b,command);
                Require(Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(restored))),"Carrier restore continuation diverged.");
                var oldClock=CarrierValueV1<Command>(suspended,"Command");var receipt=CarrierValueV1<CommandResult>(suspended,"NativeResult").Revision;
                var before=Bytes(CastingSimulation(live));var repeated=CaptureRouteV1(live,oldClock);
                Require(CarrierValueV1<CommandResult>(repeated,"NativeResult").Outcome==Outcome.Duplicate
                    &&CarrierValueV1<CommandResult>(repeated,"NativeResult").Revision==receipt
                    &&CarrierValueV1<ExpeditionActionResult>(repeated,"Legacy").Revision>receipt
                    &&before.SequenceEqual(Bytes(CastingSimulation(live))),"Resolved clock retry repeated settlement or lost historical receipt metadata.");
                live.Save(Path.Combine(directory,"carrier-quality-continued.ddsave"));
            });
            cases.Add("int05_submission_carrier_genuine_automatic_and_explicit_defender",()=> {
                var live=CastingFirstOwnTurn();var state=CastingSimulation(live).Capture();
                var departure=live.DiscoverCommandsV1(ExpeditionSeat.Player,ClericRpProfile.Actor,state.Revision).Candidates
                    .Single(e=>e.Command.Kind==CommandKind.TacticalStep&&e.Command.X==2&&e.Command.Y==3).Command;
                CommitVialRoute(live,departure);
                string save=Path.Combine(directory,"carrier-automatic-pending.ddsave");live.Save(save);
                var restored=NewCastingExpedition();restored.Restore(save);
                var auto=CapturedCallV1(live,"AdvanceAutomaticDefenderCapturedV1");var old=restored.AdvanceAutomaticDefender();
                var dispatch=CarrierValueV1<object>(auto,"Automatic");var executed=CarrierValueV1<Command>(dispatch,"ExecutedCommand");
                Require(executed?.Kind==CommandKind.RespondOpportunityAttack&&CarrierAdmissionsV1(dispatch).Length==1
                    &&ReferenceEquals(CarrierValueV1<CommandResult>(dispatch,"NativeResult"),CarrierValueV1<CommandResult>(auto,"NativeResult"))
                    &&DiscoverySignature(old)==DiscoverySignature(CarrierValueV1<ExpeditionActionResult>(auto,"Legacy"))
                    &&Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(restored))),"Actual automatic OA lost provenance or legacy parity.");
                AssertCapturedCommitV1(auto,executed);live.Save(Path.Combine(directory,"carrier-automatic-continued.ddsave"));
                string path=CatalogInput(directory,
                    "2026-11-23-int05-admitted-command-surface/defender-catalog/CONNECTED_SAVES.zip",
                    "6887ad38692d56b84a4d19428d6975bc05d83c44eb7687290ef0260e2bce3461","carrier-sanctuary-input",
                    "focused/cases/int05_defender_catalog_generated_sanctuary_choices/defender-catalog-pending-sanctuary.ddsave");
                live=NewCastingExpedition();live.Restore(path);restored=NewCastingExpedition();restored.Restore(path);
                var grant=LaterDefenderController.DefenderAuthority();
                var command=live.DescribeDefenderChoicesV1(grant,CastingSimulation(live).Capture().Revision).Choices.Single()
                    .Responses.Single(d=>d.VariantKey=="sanctuary.forgo").Examples.Single().Command;
                var captured=CapturedCallV1(live,"SubmitDefenderSanctuaryCapturedV1",grant,command);AssertCapturedCommitV1(captured,command);
                old=restored.SubmitDefenderSanctuary(grant,command);
                Require(DiscoverySignature(old)==DiscoverySignature(CarrierValueV1<ExpeditionActionResult>(captured,"Legacy"))
                    &&Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(restored))),"Explicit trusted path changed legacy behavior.");
                var denied=CapturedCallV1(live,"SubmitDefenderSanctuaryCapturedV1",null,command);
                Require(CarrierValueV1<CommandResult>(denied,"NativeResult")==null
                    &&CarrierValueV1<ExpeditionActionResult>(denied,"Legacy").Response==ExpeditionResponse.NotAuthorized,
                    "Unauthorized defender retry reached Core.");
            });
            cases.Add("int05_submission_carrier_controller_primary_fallback_provenance",()=> {
                foreach(bool ferry in new[]{false,true})foreach(bool fallbackDenied in new[]{false,true}) {
                    var policy=new CarrierDispatchPolicyV1 {PrimaryFailure="BlockedTacticalStep",SecondaryFailure=fallbackDenied?"ManufacturingChoicePending":null};
                    var initial=new TestOnlyPolicy().Initial();string actor=ferry?FerryWraithProfile.Actor:TestOnlySharedWorldPolicy.LaterDefenderId;
                    initial.Actors[0].Id=actor;var sim=new Simulation(policy,initial,ExecutionProfile.Laboratory);
                    var nativePolicy=new TestOnlySharedWorldPolicy();object controller=ferry?(object)new FerryWraithController(sim,nativePolicy):new LaterDefenderController(sim,nativePolicy);
                    var grant=ferry?FerryWraithController.CreatureAuthority():LaterDefenderController.DefenderAuthority();
                    var primary=new Command("carrier.primary",actor,0,CommandKind.TacticalStep);var fallback=new Command("carrier.fallback",actor,0,CommandKind.EndRegularTurn);
                    var decisionType=ferry?typeof(FerryDecision):typeof(LaterDefenderDecision);
                    object Make(Command first,Command second)=>Activator.CreateInstance(decisionType,BindingFlags.Instance|BindingFlags.NonPublic,null,
                        new object[]{controller,null,ferry?(object)default(FerryIntent):default(DefenderIntent),first,second},null);
                    var decision=Make(primary,fallback);var before=Bytes(sim);
                    var captured=CapturedCallV1(controller,"DispatchCapturedV1",grant,decision);
                    var admissions=CarrierAdmissionsV1(captured);
                    Require(admissions.Length==2&&policy.Assessed.SequenceEqual(new[]{primary.Id,fallback.Id})
                        &&ReferenceEquals(CarrierValueV1<Command>(admissions[0],"Command"),primary)
                        &&ReferenceEquals(CarrierValueV1<Command>(admissions[1],"Command"),fallback),"Actual ordered admissions were reconstructed or omitted.");
                    if(fallbackDenied) {
                        Require(CarrierValueV1<DefenderDispatchStatus>(captured,"Status")== (ferry?DefenderDispatchStatus.Rejected:DefenderDispatchStatus.Waiting)
                            &&ReferenceEquals(CarrierValueV1<Command>(captured,"TerminalCandidate"),ferry?primary:fallback)
                            &&CarrierValueV1<Command>(captured,"ExecutedCommand")==null&&CarrierValueV1<CommandResult>(captured,"NativeResult")==null
                            &&policy.Resolved==0&&before.SequenceEqual(Bytes(sim)),"Controller-specific terminal candidate/status or no-execution semantics changed.");
                        policy.PrimaryFailure=null;policy.ExecutionFailure="CarrierExecutionRejected";
                        var failed=CapturedCallV1(controller,"DispatchCapturedV1",grant,decision);
                        Require(CarrierAdmissionsV1(failed).Length==1&&CarrierValueV1<CommandResult>(failed,"NativeResult")?.Outcome==Outcome.Rejected
                            &&CarrierValueV1<CommandResult>(failed,"NativeResult").Code=="CarrierExecutionRejected"
                            &&ReferenceEquals(CarrierValueV1<Command>(failed,"ExecutedCommand"),primary)
                            &&policy.Resolved==1&&before.SequenceEqual(Bytes(sim)),"Actual rejected execution was confused with admission or repeated.");
                    } else {
                        Require(CarrierValueV1<DefenderDispatchStatus>(captured,"Status")==DefenderDispatchStatus.Committed
                            &&ReferenceEquals(CarrierValueV1<Command>(captured,"ExecutedCommand"),fallback)
                            &&policy.Resolved==1&&sim.Capture().Receipts.Single().Id==fallback.Id,"Fallback was not the sole actual execution.");
                        before=Bytes(sim);var retry=CapturedCallV1(controller,"DispatchCapturedV1",grant,decision);
                        Require(CarrierAdmissionsV1(retry).Length==2&&CarrierValueV1<CommandResult>(retry,"NativeResult").Outcome==Outcome.Duplicate
                            &&CarrierValueV1<CommandResult>(retry,"NativeResult").Revision==1&&policy.Resolved==1&&before.SequenceEqual(Bytes(sim)),
                            "Stale primary/fallback receipt retry resolved again or lost native receipt.");
                    }
                    var count=policy.Assessed.Count;var waiting=CapturedCallV1(controller,"DispatchCapturedV1",grant,Make(null,null));
                    Require(CarrierValueV1<DefenderDispatchStatus>(waiting,"Status")==DefenderDispatchStatus.Waiting
                        &&CarrierAdmissionsV1(waiting).Length==0&&CarrierValueV1<CommandResult>(waiting,"NativeResult")==null
                        &&policy.Assessed.Count==count,"No-command Waiting fabricated an assessed or executed command.");
                    var revoked=CapturedCallV1(controller,"DispatchCapturedV1",null,decision);
                    Require(CarrierValueV1<DefenderDispatchStatus>(revoked,"Status")==DefenderDispatchStatus.Rejected
                        &&CarrierAdmissionsV1(revoked).Length==0&&policy.Assessed.Count==count,"Revoked dispatch evaluated a candidate.");
                }
            });
        }
    }
}
#endif
