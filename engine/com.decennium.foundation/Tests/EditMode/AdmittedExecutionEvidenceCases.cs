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
        private static T ExecutionValueV1<T>(object value,string name)
            =>(T)value.GetType().GetProperty(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(value);
        private static object ExecutionEvidenceV1(CommandResult result)=>ExecutionValueV1<object>(result,"ExecutionEvidenceV1");
        private static void AssertResponseContinuationCapacityV1(TestOnlySharedWorldPolicy policy,Snapshot actual,
            Command response,TacticalMoveRecord exemplar,int sourceLine)
        {
            // Detached boundary control, not a lawful session/save or a capacity producer.
            // Repeat an actual completed record solely to reach the existing length guard.
            var boundary=actual.Copy();boundary.TacticalMoves=Enumerable.Repeat(exemplar,64).ToArray();
            var failure=CapturedCallV1(policy,"ResolveCoreFailureV1",boundary,response,false,false,null,false,false);
            var constraint=ExecutionValueV1<NativeCommandConstraintV1>(failure,"Constraint");
            Require(constraint?.NativeCode=="ContinuationCapacityReached"
                &&constraint.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs"
                &&constraint.SourceLine==sourceLine
                &&ExecutionValueV1<NativeAssessmentEnforcementStageV1?>(failure,"Stage")==NativeAssessmentEnforcementStageV1.NativeContinuation,
                "Post-response capacity rejection was mislabeled as initial eligibility.");
            Require(response.Kind==CommandKind.RespondCommandStep
                ?boundary.CommandStepOffers.Single(x=>x.Id==response.Target).Status==CommandStepOfferStatus.Accepted
                :boundary.DefensiveFormations.Single(x=>x.Id==response.Target).Shifts.Any(x=>x.RecipientActorId==response.Actor
                    &&x.Status==DefensiveFormationShiftStatus.Moving),"The capacity control did not cross the actual accepted-response boundary.");
        }
        private static object[] ExecutionEventsV1(object evidence)=>((IEnumerable)ExecutionValueV1<object>(evidence,"Events")).Cast<object>().ToArray();
        private static RuleQuantity ExecutionTotalV1(object evidence,string actor,string kind)
        {
            var total=default(RuleQuantity);
            foreach(var item in ExecutionEventsV1(evidence).Where(x=>ExecutionValueV1<string>(x,"Actor")==actor
                &&ExecutionValueV1<object>(x,"Kind").ToString()==kind))total+=ExecutionValueV1<RuleQuantity>(item,"Amount");
            return total;
        }
        // Detached execution-boundary control only; not gameplay authority/profile.
        private sealed class ExecutionProbePolicyV1:ICommandPolicy
        {
            public string ContentFingerprint=>"TEST_ONLY.lab-v1";
            public bool TestOnly=>true;
            public bool RejectResolution,RejectValidation,OverflowEvidence;
            public int Resolutions;
            private static void Emit(Snapshot s,long amount)
            {
                var assembly=typeof(Simulation).Assembly;
                var capture=assembly.GetType("Decennium.Foundation.NativeExecutionCaptureV1");
                var kind=Enum.Parse(assembly.GetType("Decennium.Foundation.NativeExecutionEventKindV1"),"Action");
                capture.GetMethod("Record",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{s,s.Actors[0].Id,kind,new RuleQuantity(amount)});
            }
            public string ValidateState(Snapshot state) {Emit(state,500);return RejectValidation?"ControlledValidationFailure":null;}
            public string Resolve(Snapshot state,Command command)
            {
                Resolutions++;
                typeof(Simulation).Assembly.GetType("Decennium.Foundation.NativeExecutionCaptureV1")
                    .GetMethod("Support",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{state});
                Emit(state.Copy(),100); // A copied probe shares values, but not the candidate identity.
                for(int i=0;i<(OverflowEvidence?8193:1);i++)Emit(state,1);
                return RejectResolution?"ControlledResolutionFailure":null;
            }
        }

        private static void AddAdmittedExecutionEvidenceCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_receipt_commit_feasibility_research_payload_restore_and_priority",()=> {
                var live=NewWorkControlExpedition();Command research=null;
                foreach(var command in QualityWalkthrough()) {
                    if(command.Kind==CommandKind.StartFormulaResearch) {research=command;break;}
                    CommitVialRoute(live,command);
                }
                Require(research!=null&&CastingSimulation(live).Capture().Consecration!=null,"Existing route lacks selected receipt-validation envelope.");
                string path=Path.Combine(directory,"receipt-feasibility-before-research.ddsave");live.Save(path);
                var restored=NewWorkControlExpedition();restored.Restore(path);
                var selection=new MiningSelectionRequest(SharedMiningFixture.DepositVersionId,new[]{SharedMiningFixture.CategoryA});
                var bad=new Command("feasibility.research.mining",research.Actor,research.ExpectedRevision,research.Kind,research.Target,
                    research.X,research.Y,miningSelection:selection);
                // Independent grammar witness; this is not assessment or a candidate run.
                bool grammarRejected=false;
                try {CommandHistory.Read(new CommandReceipt {Principal="TEST_ONLY.host",Id=bad.Id,Revision=bad.ExpectedRevision+1,Fingerprint=ExecutionValueV1<string>(bad,"Fingerprint")});}
                catch(ArgumentException) {grammarRejected=true;}
                Require(grammarRejected,"Malformed request does not exercise the receipt grammar.");
                foreach(var session in new[]{live,restored}) {
                    var sim=CastingSimulation(session);var before=Bytes(sim);long revision=sim.Capture().Revision;
                    for(int repeat=0;repeat<3;repeat++) {
                        var native=sim.AssessCommandFactsV1(CastingAuthority(),bad,revision);
                        Require(native.InitialEligibility==true&&native.CommitFeasibility==false&&!native.Admissible
                            &&native.NativeEnforcementStage==NativeAssessmentEnforcementStageV1.CommitValidation
                            &&native.Constraint==null&&ExecutionValueV1<object>(native,"CommitImpossibilityV1")?.ToString()=="SelectedReceiptGrammar"
                            &&native.ProhibitedCallAttempts.All(x=>x==0),
                            "Receipt feasibility lost its proven rejection/stage or invoked prohibited execution.");
                        var read=session.AssessCommandV1(ExpeditionSeat.Player,bad,revision);
                        Require(!read.Admissible&&read.InitialEligibility==true&&read.CommitFeasibility==false
                            &&read.Diagnostic.Code==ExpeditionConstraintCodeV1.InvalidRequest
                            &&read.Diagnostic.StageAvailability==ExpeditionFactAvailabilityV1.ObservedCurrent
                            &&read.Diagnostic.Stage==ExpeditionDiagnosticStageV1.CommitValidation&&before.SequenceEqual(Bytes(sim)),
                            "Public receipt feasibility lost disclosure or changed authoritative state.");
                    }
                    var denied=session.SubmitCommandV1(ExpeditionSeat.Player,bad);
                    Require(denied.Disposition==ExpeditionSubmissionDispositionV1.Rejected&&denied.CoreExecutionReached
                        &&denied.Diagnostic.Code==ExpeditionConstraintCodeV1.ExecutionUnavailable
                        &&denied.Diagnostic.Stage==ExpeditionDiagnosticStageV1.CommitValidation&&before.SequenceEqual(Bytes(sim)),
                        "Actual rejection disagreed with receipt feasibility or failed rollback.");
                    var earlier=new Command("feasibility.research.earlier",research.Actor,revision,research.Kind,"unknown-research-bench",
                        research.X,research.Y,miningSelection:selection);
                    var priority=sim.AssessCommandFactsV1(CastingAuthority(),earlier,revision);
                    Require(priority.InitialEligibility==false&&priority.CommitFeasibility==null
                        &&priority.NativeEnforcementStage==NativeAssessmentEnforcementStageV1.NativeEligibility,
                        "Receipt feasibility overrode earlier native eligibility.");
                    var good=session.AssessCommandV1(ExpeditionSeat.Player,research,revision);
                    Require(good.Admissible&&good.InitialEligibility==true&&good.CommitFeasibility==null,"Valid grammar promised successful commit.");
                    Require(session.SubmitCommandV1(ExpeditionSeat.Player,research).Disposition==ExpeditionSubmissionDispositionV1.Committed,
                        "Valid research no longer commits.");
                    var committed=Bytes(sim);var retry=session.AssessCommandV1(ExpeditionSeat.Player,research,sim.Capture().Revision);
                    Require(retry.Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted&&retry.InitialEligibility==null
                        &&retry.CommitFeasibility==null&&committed.SequenceEqual(Bytes(sim)),"Exact retry ran fresh feasibility.");
                }
                Require(Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(restored))),"Restored feasibility route diverged.");
            });
            cases.Add("int05_work_execution_fill_cancel_complete_restore",()=> {
                var live=NewWorkControlExpedition();const string actor=ConnectedExpeditionSession.Companion;
                var start=new Command("work-event.fill",actor,0,CommandKind.StartWaterFill,TestOnlyFillingPolicy.SupplyId,
                    inventory:new InventoryRequest(new RuleQuantity(1,2),TestOnlyFillingPolicy.CompanionSkinId));
                var started=live.SubmitCommandV1(ExpeditionSeat.Player,start);
                Require(started.Disposition==ExpeditionSubmissionDispositionV1.Committed
                    &&ResultFactV1(started,"fill.resolution.cause_id").Availability==ExpeditionFactAvailabilityV1.NotApplicable,
                    "A started fill fabricated terminal causation.");
                string save=Path.Combine(directory,"work-event-fill-start.ddsave");live.Save(save);
                var restored=NewWorkControlExpedition();restored.Restore(save);
                var cancel=new Command("work-event.fill-cancel",actor,1,CommandKind.CancelWaterFill,"inventory.1.fill");
                var result=live.SubmitCommandV1(ExpeditionSeat.Player,cancel);
                var fact=ResultFactV1(result,"fill.resolution.cause_id");
                Require(result.Disposition==ExpeditionSubmissionDispositionV1.Committed&&fact.Availability==ExpeditionFactAvailabilityV1.Immediate
                    &&fact.Value.Identity==cancel.Id&&fact.Causes.Single().Revision==2,"Actual cancellation cause was not bound to its command.");
                Require(live.ExplainResultV1(ExpeditionSeat.Player,cancel,2).Facts.Single(x=>x.Key==fact.Key).Availability==ExpeditionFactAvailabilityV1.NotRetained,
                    "History fabricated unretained cancellation identity.");
                Require(live.SubmitCommandV1(ExpeditionSeat.Player,cancel).Facts.All(x=>x.Availability!=ExpeditionFactAvailabilityV1.Immediate),
                    "Fill retry fabricated a second terminal transition.");
                live.SetSeatEnabled(ExpeditionSeat.Player,false);
                Require(live.ExplainResultV1(ExpeditionSeat.Player,cancel,2).Facts.Count==0,"Revoked fill receipt leaked a cause.");
                live.SetSeatEnabled(ExpeditionSeat.Player,true);live.Restore(save);
                var complete=new Command("work-event.fill-complete",ConnectedExpeditionSession.Hero,1,CommandKind.AdvanceClock,x:60,y:1);
                foreach(var session in new[]{live,restored}) {
                    var captured=CaptureRouteV1(session,complete);AssertCapturedCommitV1(captured,complete);
                    var evidence=ExecutionEvidenceV1(CarrierValueV1<CommandResult>(captured,"NativeResult"));
                    var terminal=ExecutionEventsV1(evidence).Single(x=>ExecutionValueV1<object>(x,"Kind").ToString()=="FillResolved");
                    Require(ExecutionValueV1<string>(terminal,"Actor")==actor&&ExecutionValueV1<string>(terminal,"SubjectId")=="inventory.1.fill"
                        &&ExecutionValueV1<string>(terminal,"CauseId")==complete.Id,"Clock completion lost its real worker/job/resolver.");
                    Require(CastingSimulation(session).Capture().WaterFills.Single().Status==WaterFillStatus.Complete,"Fill never completed.");
                }
                Require(Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(restored))),"Fill execution evidence changed restored gameplay.");
                live.Save(Path.Combine(directory,"work-event-fill-complete.ddsave"));
            });
            cases.Add("int05_work_execution_connected_checks_agreement_and_cancel",()=> {
                var live=NewWorkControlExpedition();var legacy=NewWorkControlExpedition();
                var counts=new Dictionary<string,int>();int agreements=0,cancellations=0;
                foreach(var command in QualityWalkthrough()) {
                    if(command.Kind==CommandKind.AdvanceClock||command.Kind==CommandKind.EndFixedEncounter) {
                        var captured=CaptureRouteV1(live,command);AssertCapturedCommitV1(captured,command);
                        var evidence=ExecutionEvidenceV1(CarrierValueV1<CommandResult>(captured,"NativeResult"));
                        Require(evidence!=null&&ExecutionValueV1<bool>(evidence,"Complete"),"Connected clock lost its actual event carrier.");
                        var after=CarrierValueV1<Snapshot>(captured,"After");
                        foreach(var item in ExecutionEventsV1(evidence)) {
                            string kind=ExecutionValueV1<object>(item,"Kind").ToString();
                            if(kind!="ResearchModifier"&&kind!="ManufacturingModifier"&&kind!="ResearchResolved"&&kind!="MiningResolved")continue;
                            counts[kind]=counts.TryGetValue(kind,out int n)?n+1:1;
                            string actor=ExecutionValueV1<string>(item,"Actor"),subject=ExecutionValueV1<string>(item,"SubjectId");
                            Require(actor==ConnectedExpeditionSession.Companion&&ExecutionValueV1<string>(item,"CauseId")==command.Id,
                                "Actual work check acquired another actor or replay cause.");
                            if(kind=="ResearchModifier"||kind=="ManufacturingModifier") {
                                // This genuine route uses ordinary suitable tools, no authored research-station bonus.
                                Require(!after.Structures.Any(x=>x.ProfileId==TestOnlyResearchStationProfile.StructureProfileId),"Unexpected station premise.");
                                var facts=CharacterStateFacts.ForActor(after,actor);
                                long expected=facts.Rules.AbilityModifier(CharacterAbility.Intelligence)+facts.Rules.ProficiencyBonus
                                    +facts.InjuryPenalty(CharacterAbility.Intelligence,toolCheck:true);
                                Require(ExecutionValueV1<long>(item,"Integer")==expected,"Actual native check modifier differs from source INT + proficiency + injury.");
                                Require(kind=="ResearchModifier"?after.FormulaWork.Any(x=>x.Id==subject):after.ManufacturingOrders.Any(x=>x.Id==subject),
                                    "Check modifier lost exact work identity.");
                            } else Require(kind=="ResearchResolved"?after.FormulaWork.Single(x=>x.Id==subject).Natural>0
                                :after.MiningAttempts.Single(x=>x.Id==subject).Natural>0,"Terminal cause was recorded without its actual native check.");
                        }
                    } else {
                        var seat=command.Actor==ConnectedExpeditionSession.FirstOpponent?ExpeditionSeat.FirstOpponent:ExpeditionSeat.Player;
                        var result=live.SubmitCommandV1(seat,command);
                        Require(result.Disposition==ExpeditionSubmissionDispositionV1.Committed,"Connected work execution rejected: "+command.Id);
                        if(command.Kind==CommandKind.AcceptNextCharter) {
                            agreements++;var fact=ResultFactV1(result,"agreement.departure.executed");
                            Require(fact.Availability==ExpeditionFactAvailabilityV1.Immediate&&fact.Value.Boolean==false,
                                "Agreement acceptance falsely departed or failed to expose actual no-departure.");
                            Require(ExplanationFactV1(live.ExplainResultV1(seat,command,result.AfterObservationRevision),fact.Key).Availability==ExpeditionFactAvailabilityV1.NotRetained,
                                "History predicted a departure interval.");
                        }
                        if(command.Kind==CommandKind.StartFormulaResearch) {
                            string save=Path.Combine(directory,"work-event-research-start.ddsave");live.Save(save);
                            var state=CastingSimulation(live).Capture();var job=state.FormulaWork.Single();
                            var cancel=new Command("work-event.research-cancel",command.Actor,state.Revision,CommandKind.CancelFormulaWork,job.Id);
                            var cancelled=live.SubmitCommandV1(seat,cancel);var fact=ResultFactV1(cancelled,"research.resolution.cause_id");
                            Require(cancelled.Disposition==ExpeditionSubmissionDispositionV1.Committed&&fact.Availability==ExpeditionFactAvailabilityV1.Immediate
                                &&fact.Value.Identity==cancel.Id,"Research cancellation lost its actual resolver identity.");
                            Require(ResultFactV1(cancelled,"research.check.modifier.immediate").Availability==ExpeditionFactAvailabilityV1.NotApplicable,
                                "Cancellation fabricated an unperformed check modifier.");
                            cancellations++;live.Restore(save);
                        }
                    }
                    CommitVialRoute(legacy,command);
                    Require(Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(legacy))),"Work-event capture changed legacy gameplay: "+command.Id);
                }
                Require(agreements==1&&cancellations==1&&new[]{"ResearchModifier","ManufacturingModifier","ResearchResolved","MiningResolved"}
                    .All(x=>counts.TryGetValue(x,out int n)&&n==1),"Connected route omitted or duplicated a native work check.");
                live.Save(Path.Combine(directory,"work-event-quality-pending.ddsave"));
            });
            cases.Add("int05_execution_evidence_candidate_scope_replay_rollback_and_capacity",()=> {
                foreach(string mode in new[]{"commit","resolver-reject","validation-reject","overflow"}) {
                    var policy=new ExecutionProbePolicyV1();var initial=new TestOnlyPolicy().Initial();
                    var sim=new Simulation(policy,initial,ExecutionProfile.Laboratory);
                    policy.RejectResolution=mode=="resolver-reject";policy.RejectValidation=mode=="validation-reject";
                    policy.OverflowEvidence=mode=="overflow";
                    var actor=initial.Actors[0].Id;var grant=new Authority("TEST_ONLY.capture",new[]{actor});
                    var command=new Command("capture.actual",actor,0,CommandKind.Move,"",1,0);
                    var before=Bytes(sim);var result=sim.Execute(grant,command);var evidence=ExecutionEvidenceV1(result);
                    Require(policy.Resolutions==1,"Actual execution was skipped/repeated.");
                    if(mode.EndsWith("reject",StringComparison.Ordinal)) {
                        Require(result.Outcome==Outcome.Rejected&&evidence==null&&before.SequenceEqual(Bytes(sim)),
                            "Rolled-back candidate events escaped or native rejection changed.");
                        var origin=ExecutionValueV1<NativeCommandConstraintV1>(result,"FailureConstraint");
                        if(mode=="validation-reject")Require(origin?.SourcePath=="engine/com.decennium.foundation/Runtime/Core/Simulation.cs"
                            &&origin.SourceLine==1619&&origin.NativeCode=="InvalidResult"
                            &&ExecutionValueV1<NativeAssessmentEnforcementStageV1?>(result,"FailureStage")==NativeAssessmentEnforcementStageV1.CommitValidation,
                            "Actual commit validation rejection lost its exact enforcement origin.");
                        else Require(origin==null,"Legacy string-only rejection invented an exact failure origin.");
                        continue;
                    }
                    Require(result.Outcome==Outcome.Committed&&evidence!=null,"Collector changed committed outcome.");
                    if(mode=="overflow")Require(!ExecutionValueV1<bool>(evidence,"Complete"),"Truncated evidence claimed a complete zero/count.");
                    else Require(ExecutionValueV1<bool>(evidence,"Complete")&&ExecutionEventsV1(evidence).Length==1
                        &&ExecutionTotalV1(evidence,actor,"Action")==new RuleQuantity(1),"Copied probe or validation replay contaminated actual payment.");
                    var committed=Bytes(sim);var duplicate=sim.Execute(grant,command);
                    Require(duplicate.Outcome==Outcome.Duplicate&&ExecutionEvidenceV1(duplicate)==null&&policy.Resolutions==1
                        &&committed.SequenceEqual(Bytes(sim)),"Duplicate retained a new execution interval or resolved again.");
                }
            });
            cases.Add("int05_execution_evidence_real_run_fractional_progress_restore_and_privacy",()=> {
                // The declared-geometry host admits running; the original Start host exposes walk only.
                var live=NewWorkControlExpedition();var legacy=NewWorkControlExpedition();
                string actor=ConnectedExpeditionSession.Hero;
                var initial=CastingSimulation(live).Capture();
                // PortableKit's carried load is Burdened: source30 minus10 =20feet/round.
                Require(initial.ActorMovement.Single(x=>x.ActorId==actor).BaseWalkingSpeed==30
                    &&PortableEquipmentRules.IsBurdened(initial,actor)&&TestOnlyClubAttackPolicy.WalkingSpeed(initial,actor)==20,
                    "The genuine carried-kit speed premise changed.");
                var run=new Command("events.run",actor,0,CommandKind.BeginWorldStep,"run",1,0);
                var result=live.SubmitCommandV1(ExpeditionSeat.Player,run);
                Require(result.Disposition==ExpeditionSubmissionDispositionV1.Committed,"Genuine running edge did not start.");
                Require(ResultFactV1(result,"cost.action.count.actual").Value.Integer==1
                    &&ResultFactV1(result,"cost.dash.count.actual").Value.Integer==1
                    &&ResultFactV1(result,"cost.reaction.count.actual").Value.Integer==0
                    &&ResultFactV1(result,"cost.press_entitlement.count.actual").Value.Integer==0
                    &&ResultFactV1(result,"cost.movement.feet.actual").Value.Quantity==default(RuleQuantity)
                    &&ResultFactV1(result,"travel.edge.completed.actual").Value.Boolean==false,
                    "Run must pay one Action and one Dash immediately, with no distance/edge completion yet.");
                Require(legacy.Submit(ExpeditionSeat.Player,run).Response==ExpeditionResponse.Committed
                    &&Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(legacy))),"Native payment capture changed gameplay state.");
                string save=Path.Combine(directory,"events-run-start.ddsave");live.Save(save);
                var restored=NewWorkControlExpedition();restored.Restore(save);
                Require(live.ExplainResultV1(ExpeditionSeat.Player,run,1).Facts.Where(x=>x.Key.StartsWith("cost.",StringComparison.Ordinal))
                    .All(x=>x.Availability==ExpeditionFactAvailabilityV1.NotRetained),"History recomputed unretained payment.");
                var first=new Command("events.half",actor,1,CommandKind.AdvanceClock,"",1,4);
                var a=CaptureRouteV1(live,first);var b=CaptureRouteV1(restored,first);
                AssertCapturedCommitV1(a,first);AssertCapturedCommitV1(b,first);
                var evidence=ExecutionEvidenceV1(CarrierValueV1<CommandResult>(a,"NativeResult"));
                Require(ExecutionValueV1<bool>(evidence,"Complete")&&ExecutionTotalV1(evidence,actor,"MovementFeet")==new RuleQuantity(5,3)
                    &&ExecutionTotalV1(evidence,actor,"WorldEdgeCompleted")==default(RuleQuantity)
                    &&ExecutionTotalV1(evidence,actor,"Dash")==default(RuleQuantity),"Quarter-second running interval must pay exactly5/3feet, without a second Dash or arrival.");
                var finish=new Command("events.arrival",actor,2,CommandKind.AdvanceClock,"",1,2);
                a=CaptureRouteV1(live,finish);b=CaptureRouteV1(restored,finish);AssertCapturedCommitV1(a,finish);AssertCapturedCommitV1(b,finish);
                evidence=ExecutionEvidenceV1(CarrierValueV1<CommandResult>(a,"NativeResult"));
                Require(ExecutionTotalV1(evidence,actor,"MovementFeet")==new RuleQuantity(10,3)
                    &&ExecutionTotalV1(evidence,actor,"WorldEdgeCompleted")==new RuleQuantity(1)
                    &&Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(restored))),"Arrival was inferred from absence or replay changed native payment.");
                live.SetSeatEnabled(ExpeditionSeat.Player,false);
                Require(live.ExplainResultV1(ExpeditionSeat.Player,run,3).Facts.Count==0,"Revocation leaked captured cost history.");
                live.SetSeatEnabled(ExpeditionSeat.Player,true);
                var duplicate=live.SubmitCommandV1(ExpeditionSeat.Player,run);
                Require(duplicate.Disposition==ExpeditionSubmissionDispositionV1.Duplicate
                    &&duplicate.Facts.All(x=>x.Availability!=ExpeditionFactAvailabilityV1.Immediate),"Retry invented another payment interval.");
                live.Save(Path.Combine(directory,"events-run-arrived.ddsave"));
            });
        }
    }
}
#endif
