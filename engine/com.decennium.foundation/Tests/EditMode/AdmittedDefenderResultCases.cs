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
        private static void AddAdmittedDefenderResultCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_defender_results_explicit_presence_sanctuary_history_privacy",()=> {
                var grant=LaterDefenderController.DefenderAuthority();
                foreach(bool presence in new[]{true,false}) {
                    string member=presence?"focused/cases/int05_defender_catalog_presence_recharge_generated_restore/defender-catalog-before-presence.ddsave"
                        :"focused/cases/int05_defender_catalog_generated_sanctuary_choices/defender-catalog-pending-sanctuary.ddsave";
                    string hash=presence?"fdaafe5495754b8a25e07ffec87f32a9104cfeb6c4db9a48eeaa20d9fefa07fa"
                        :"6887ad38692d56b84a4d19428d6975bc05d83c44eb7687290ef0260e2bce3461";
                    string path=CatalogInput(directory,"2026-11-23-int05-admitted-command-surface/defender-catalog/CONNECTED_SAVES.zip",hash,
                        presence?"result-presence-input":"result-sanctuary-input",member);
                    var live=presence?NewFrightenedExpedition():NewCastingExpedition();var old=presence?NewFrightenedExpedition():NewCastingExpedition();
                    live.Restore(path);old.Restore(path);var sim=CastingSimulation(live);long initial=sim.Capture().Revision;
                    var command=presence?ReadDefenderCatalog(live).Operations.Single(x=>x.VariantKey=="presence.later-defender").Examples
                        .Single(x=>x.Command.IntimidatingPresence.TargetIds.Count==2).Command
                        :live.DescribeDefenderChoicesV1(grant,initial).Choices.Single().Responses.Single(x=>x.VariantKey=="sanctuary.forgo").Examples.Single().Command;
                    var result=presence?live.SubmitDefenderIntimidatingPresenceV1(grant,command):live.SubmitDefenderSanctuaryV1(grant,command);
                    var legacy=presence?old.SubmitDefenderIntimidatingPresence(grant,command):old.SubmitDefenderSanctuary(grant,command);
                    Require(result.Disposition==ExpeditionSubmissionDispositionV1.Committed&&result.MatchingReceiptRevision==initial+1
                        &&DiscoverySignature(result.Legacy)==DiscoverySignature(legacy)&&Bytes(sim).SequenceEqual(Bytes(CastingSimulation(old))),
                        "Explicit detailed defender submission changed its legacy transaction.");
                    Require(result.Facts.Where(x=>x.Key.StartsWith("life.",StringComparison.Ordinal)||x.Key.StartsWith("presence.",StringComparison.Ordinal))
                        .All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld&&x.Value==null&&x.Causes.Count==0),
                        "Trusted defender grant gained party/source-seat life or Presence disclosure.");
                    long revision=sim.Capture().Revision;var bytes=Bytes(sim);
                    var explanation=live.ExplainDefenderResultV1(grant,command,revision);
                    Require(explanation.Disposition==ExpeditionResultExplanationDispositionV1.Available&&explanation.MatchingReceiptRevision==revision
                        &&ExplanationFactV1(explanation,"clock.before").Availability==ExpeditionFactAvailabilityV1.NotRetained,
                        "Defender explanation replayed eligibility or reconstructed historical time.");
                    var duplicate=presence?live.SubmitDefenderIntimidatingPresenceV1(grant,command):live.SubmitDefenderSanctuaryV1(grant,command);
                    Require(duplicate.Disposition==ExpeditionSubmissionDispositionV1.Duplicate&&duplicate.Facts.All(x=>x.Availability!=ExpeditionFactAvailabilityV1.Immediate),
                        "Defender retry gained a new interval.");
                    var denied=live.ExplainDefenderResultV1(null,command,revision-1);
                    Require(denied.Disposition==ExpeditionResultExplanationDispositionV1.NotAuthorized&&denied.MatchingReceiptRevision==null&&denied.Facts.Count==0
                        &&live.ExplainDefenderResultV1(grant,command,revision-1).Disposition==ExpeditionResultExplanationDispositionV1.StaleObservation,
                        "Defender authority or read freshness did not precede receipt history.");
                    Require(bytes.SequenceEqual(Bytes(sim)),"Defender read/retry mutated authoritative state.");
                    string saved=Path.Combine(directory,presence?"result-presence-committed.ddsave":"result-sanctuary-committed.ddsave");live.Save(saved);
                    old.Restore(saved);
                    Require(DiscoverySignature(explanation)==DiscoverySignature(old.ExplainDefenderResultV1(grant,command,revision)),
                        "Defender receipt explanation changed across strict restore.");
                }
            });
            cases.Add("int05_automatic_results_genuine_later_ferry_and_waiting",()=> {
                var waiting=NewCastingExpedition();var untouched=Bytes(CastingSimulation(waiting));
                var idle=waiting.AdvanceAutomaticDefenderV1();
                Require(idle.Disposition==ExpeditionAutomaticDispositionV1.Waiting&&!idle.CoreExecutionReached&&idle.Admissions.Count==0
                    &&idle.ExecutedCommand==null&&idle.TerminalCandidate==null&&idle.Submission==null
                    &&untouched.SequenceEqual(Bytes(CastingSimulation(waiting))),"Waiting fabricated an admission, execution or receipt.");
                foreach(bool ferry in new[]{false,true}) {
                    ConnectedExpeditionSession live,old;
                    if(ferry) {
                        string input=CatalogInput(directory,"2026-11-23-int05-admitted-command-surface/melee-assessment/public-ferry-before-claw.ddsave",
                            "5a1eab68c3d484823a333012f58c29c3c42e9fbd59f40c16118a80abf6ae1f54","result-ferry-input");
                        live=NewFerryExpedition();old=NewFerryExpedition();live.Restore(input);old.Restore(input);
                    } else {
                        live=CastingFirstOwnTurn();var state=CastingSimulation(live).Capture();
                        var departure=live.DiscoverCommandsV1(ExpeditionSeat.Player,ClericRpProfile.Actor,state.Revision).Candidates
                            .Single(x=>x.Command.Kind==CommandKind.TacticalStep&&x.Command.X==2&&x.Command.Y==3).Command;
                        CommitVialRoute(live,departure);string input=Path.Combine(directory,"result-later-pending.ddsave");live.Save(input);
                        old=NewCastingExpedition();old.Restore(input);
                    }
                    var sim=CastingSimulation(live);var result=live.AdvanceAutomaticDefenderV1();var legacy=old.AdvanceAutomaticDefender();
                    Require(result.Disposition==ExpeditionAutomaticDispositionV1.Committed&&result.CoreExecutionReached
                        &&result.Submission.Disposition==ExpeditionSubmissionDispositionV1.Committed&&result.Admissions.Count==1
                        &&result.TerminalCandidate.Ordinal==0&&result.ExecutedCommand.Ordinal==0
                        &&result.ExecutedCommand.Kind==(ferry?CommandKind.AttackCreatureFeature:CommandKind.RespondOpportunityAttack)
                        &&DiscoverySignature(result.Legacy)==DiscoverySignature(legacy)&&Bytes(sim).SequenceEqual(Bytes(CastingSimulation(old))),
                        "Genuine automatic detailed dispatch changed selected execution or legacy state.");
                    long revision=sim.Capture().Revision;var receipt=sim.Capture().Receipts.Single(x=>x.Revision==revision);
                    var exact=CommandHistory.Read(receipt);var before=Bytes(sim);
                    Require(result.ExecutedOperationId==receipt.Id&&result.Submission.MatchingReceiptRevision==revision,
                        "Automatic executed identity did not bind its actual receipt.");
                    var history=ferry?live.ExplainResultV1(ExpeditionSeat.FerryOpponent,exact,revision)
                        :live.ExplainDefenderResultV1(LaterDefenderController.DefenderAuthority(),exact,revision);
                    Require(history.Disposition==ExpeditionResultExplanationDispositionV1.Available&&history.MatchingReceiptRevision==revision
                        &&before.SequenceEqual(Bytes(sim)),"Automatic history triggered fresh controller admission or execution.");
                    string save=Path.Combine(directory,ferry?"result-ferry-committed.ddsave":"result-later-committed.ddsave");live.Save(save);old.Restore(save);
                    var restored=ferry?old.ExplainResultV1(ExpeditionSeat.FerryOpponent,exact,revision)
                        :old.ExplainDefenderResultV1(LaterDefenderController.DefenderAuthority(),exact,revision);
                    Require(DiscoverySignature(history)==DiscoverySignature(restored),"Automatic receipt explanation changed across restore.");
                    if(ferry) {
                        live.SetSeatEnabled(ExpeditionSeat.FerryOpponent,false);var denied=live.AdvanceAutomaticDefenderV1();
                        Require(denied.Legacy.Response==ExpeditionResponse.NotAuthorized&&!denied.CoreExecutionReached&&denied.Admissions.Count==0
                            &&denied.ExecutedOperationId==null&&before.SequenceEqual(Bytes(sim)),"Revoked Ferry controller dispatched or exposed an execution.");
                    }
                }
            });
            cases.Add("int05_automatic_results_bounded_primary_fallback_projection",()=> {
                // Actual controller calls against the existing counted test double. This
                // isolates dispatch/result identity; it is not a gameplay producer.
                foreach(bool ferry in new[]{false,true})foreach(bool fallbackDenied in new[]{false,true}) {
                    var policy=new CarrierDispatchPolicyV1 {PrimaryFailure="BlockedTacticalStep",SecondaryFailure=fallbackDenied?"ManufacturingChoicePending":null};
                    var initial=new TestOnlyPolicy().Initial();string actor=ferry?FerryWraithProfile.Actor:TestOnlySharedWorldPolicy.LaterDefenderId;
                    initial.Actors[0].Id=actor;var sim=new Simulation(policy,initial,ExecutionProfile.Laboratory);var nativePolicy=new TestOnlySharedWorldPolicy();
                    object controller=ferry?(object)new FerryWraithController(sim,nativePolicy):new LaterDefenderController(sim,nativePolicy);
                    var grant=ferry?FerryWraithController.CreatureAuthority():LaterDefenderController.DefenderAuthority();
                    var primary=new Command("carrier.primary",actor,0,CommandKind.TacticalStep);var fallback=new Command("carrier.fallback",actor,0,CommandKind.EndRegularTurn);
                    object decision=Activator.CreateInstance(ferry?typeof(FerryDecision):typeof(LaterDefenderDecision),BindingFlags.Instance|BindingFlags.NonPublic,null,
                        new object[]{controller,null,ferry?(object)default(FerryIntent):default(DefenderIntent),primary,fallback},null);
                    var before=sim.Capture();var dispatch=CapturedCallV1(controller,"DispatchCapturedV1",grant,decision);var after=sim.Capture();
                    var status=CarrierValueV1<DefenderDispatchStatus>(dispatch,"Status");var native=CarrierValueV1<CommandResult>(dispatch,"NativeResult");
                    var response=status==DefenderDispatchStatus.Committed?ExpeditionResponse.Committed:status==DefenderDispatchStatus.Waiting?ExpeditionResponse.Waiting:ExpeditionResponse.Unavailable;
                    var legacy=(ExpeditionActionResult)Activator.CreateInstance(typeof(ExpeditionActionResult),BindingFlags.Instance|BindingFlags.NonPublic,null,new object[]{response,after,false},null);
                    var assembly=typeof(ConnectedExpeditionSession).Assembly;var route=Enum.Parse(assembly.GetType("Decennium.Foundation.Laboratory.SubmissionRouteV1"),ferry?"FerryAutomatic":"LaterAutomatic");
                    var attempt=Activator.CreateInstance(assembly.GetType("Decennium.Foundation.Laboratory.SubmissionAttemptV1"),BindingFlags.Instance|BindingFlags.NonPublic,null,
                        new object[]{legacy,before,after,route,grant,CarrierValueV1<Command>(dispatch,"ExecutedCommand"),native,null,dispatch},null);
                    var submission=native==null?null:(ExpeditionSubmissionV1)Activator.CreateInstance(typeof(ExpeditionSubmissionV1),BindingFlags.Instance|BindingFlags.NonPublic,null,
                        new object[]{attempt,ConnectedExpeditionSession.Profile,null,ExpeditionResultDetailAvailabilityV1.Available,Array.Empty<ExpeditionFactV1>()},null);
                    var result=(ExpeditionAutomaticSubmissionV1)Activator.CreateInstance(typeof(ExpeditionAutomaticSubmissionV1),BindingFlags.Instance|BindingFlags.NonPublic,null,
                        new object[]{attempt,ConnectedExpeditionSession.Profile,submission,null},null);
                    Require(result.Admissions.Count==2&&result.Admissions[0].Candidate.Ordinal==0&&result.Admissions[1].Candidate.Ordinal==1
                        &&result.Admissions[0].Disposition==ExpeditionAutomaticAdmissionDispositionV1.Unavailable
                        &&result.Admissions[0].Diagnostic.Code==ExpeditionConstraintCodeV1.RequestUnavailable&&result.Admissions[0].Diagnostic.Stage==null
                        &&result.DetailAvailability==ExpeditionResultDetailAvailabilityV1.ProjectionUnavailable,
                        "Actual admission list lost order or inferred a protected denial origin.");
                    if(fallbackDenied)Require(result.TerminalCandidate.Ordinal==(ferry?0:1)&&result.ExecutedCommand==null&&!result.CoreExecutionReached
                        &&result.DispatchStatus==(ferry?DefenderDispatchStatus.Rejected:DefenderDispatchStatus.Waiting)&&policy.Resolved==0,
                        "Native terminal identity was replaced by the last candidate or an invented execution.");
                    else Require(result.ExecutedCommand.Ordinal==1&&result.TerminalCandidate.Ordinal==1&&result.ExecutedOperationId==fallback.Id
                        &&result.CoreExecutionReached&&policy.Resolved==1,"Fallback result was attributed to primary or executed twice.");
                    Require(policy.Assessed.SequenceEqual(new[]{primary.Id,fallback.Id}),"Projection assessed the candidates again.");
                }
            });
        }
    }
}
#endif
