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
        private static void AssertPublicInteractionReadV1(ConnectedExpeditionSession session,Command command)
        {
            var simulation=CastingSimulation(session);var before=Bytes(simulation);
            for(int i=0;i<2;i++) {
                var result=session.AssessCommandV1(ExpeditionSeat.Player,command,simulation.Capture().Revision);
                Require(result.Admissible && result.InitialEligibility==true && result.CommitFeasibility==null
                    && before.SequenceEqual(Bytes(simulation)),"Interaction read failed or changed state: "+command.Id+"/"+result.Diagnostic?.Code);
            }
        }
        private static void AssertPublicDefenderReadV1(ConnectedExpeditionSession session,Command command,
            ExpeditionAssessmentDispositionV1 disposition=ExpeditionAssessmentDispositionV1.Available)
        {
            var simulation=CastingSimulation(session);var before=Bytes(simulation);
            for(int i=0;i<2;i++) {
                var result=session.AssessDefenderCommandV1(LaterDefenderController.DefenderAuthority(),command,
                    simulation.Capture().Revision);
                Require(result.Disposition==disposition && result.CommitFeasibility==null
                    &&result.InitialEligibility==(disposition==ExpeditionAssessmentDispositionV1.Available?(bool?)true:null)
                    &&before.SequenceEqual(Bytes(simulation)),"Defender read failed or changed state: "+command.Id+"/"+result.Disposition+"/"+result.Diagnostic?.Code);
                if(command.Kind==CommandKind.SelectCombatStance) {
                    AssertTacticalFactShape(result,29);
                    Require(result.KnownFacts.Where(x=>!x.Key.StartsWith("clock.",StringComparison.Ordinal))
                        .All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld)&&result.ConditionalObligations.Count==0,
                        "Trusted defender grant acquired ordinary own-seat tactical observation.");
                }
                if(disposition==ExpeditionAssessmentDispositionV1.Unavailable)
                    Require(result.Diagnostic?.Code==ExpeditionConstraintCodeV1.RequestUnavailable&&result.Diagnostic.Stage==null,
                        "Protected defender failure disclosed its cause or enforcement stage.");
            }
        }
        private static ExpeditionFactV1 OperatorFact(ExpeditionAssessmentV1 read,string key)
            =>read.KnownFacts.Single(x=>x.Key==key);
        private static string OperatorFactSignature(ExpeditionAssessmentV1 read)
            =>System.Text.Json.JsonSerializer.Serialize(new {read.KnownFacts,read.ConditionalObligations});
        private static void AssertOperatorFactShape(ExpeditionAssessmentV1 read,int count)
        {
            Require(read.KnownFacts.Count==count&&read.KnownFacts.Select(x=>x.Key).Distinct().Count()==count,
                "Operator fact shape omitted or duplicated a registered field.");
            Require(OperatorFact(read,"clock.pending.owner_decision.current").Availability==ExpeditionFactAvailabilityV1.Withheld,
                "Operator permission disclosed an owner decision.");
            foreach(var fact in read.KnownFacts) {
                bool available=fact.Availability==ExpeditionFactAvailabilityV1.ObservedCurrent||fact.Availability==ExpeditionFactAvailabilityV1.Retained;
                Require(fact.Cardinality==ExpeditionCardinalityV1.Scalar&&fact.Values==null
                    &&(available?fact.Value!=null&&fact.Value.Kind==fact.ValueKind:fact.Value==null&&fact.Causes.Count==0),
                    "Unavailable fact carried a payload or available fact violated its registered type: "+fact.Key);
                Require(fact.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable
                    &&fact.Availability!=ExpeditionFactAvailabilityV1.Immediate,"Read fabricated an attempt or lost a projection: "+fact.Key);
            }
        }
        private static void AssertFerryClawDenialV1(ConnectedExpeditionSession session,int line,ExpeditionConstraintCodeV1 expected)
        {
            var sim=CastingSimulation(session);var state=sim.Capture();var before=Bytes(sim);
            const string actor=FerryWraithProfile.Actor;var grant=FerryWraithController.CreatureAuthority();
            var ns=BindingFlags.Static|BindingFlags.NonPublic;Command command;NativeCommandAssessmentV1 native;ExpeditionAssessmentV1 read;
#if HEADLESS_TESTS
            var auditType=typeof(NativeReadInspectionV1).Assembly.GetType("Decennium.Foundation.NativeReadAuditV1",true);
            using(var audit=(IDisposable)auditType.GetMethod("Begin",ns).Invoke(null,null))
#endif
            {
                var catalog=session.DescribeCommandsV1(ExpeditionSeat.FerryOpponent,actor,state.Revision);
                var claw=catalog.Operations.Single(x=>x.Kind==CommandKind.AttackCreatureFeature);
                int targets=claw.Parameters.Single(x=>x.ParameterPath=="Command.Target").Alternatives.Count;
                Require(targets>0&&claw.Examples.Count==targets*6,"Denied Claw lost targets or embedded elections.");
                command=claw.Examples[0].Command;native=sim.AssessCommandFactsV1(grant,command,state.Revision);
                read=session.AssessCommandV1(ExpeditionSeat.FerryOpponent,command,state.Revision);
                var collections=new[]{catalog.Operations,session.DiscoverCommandsV1(ExpeditionSeat.FerryOpponent,actor,state.Revision).Operations,
                    session.DescribeChoicesV1(ExpeditionSeat.FerryOpponent,actor,state.Revision).Operations};
                foreach(var ops in collections) {
                    var description=ops.Single(x=>x.Kind==CommandKind.AttackCreatureFeature);
                    Require(description.Examples.Count==targets*6&&description.Examples.All(x=>x.Assessment.Disposition==ExpeditionAssessmentDispositionV1.Unavailable
                        &&x.Assessment.Diagnostic?.Code==expected&&x.Assessment.Diagnostic.Stage==ExpeditionDiagnosticStageV1.NativeEligibility
                        &&x.Assessment.InitialEligibility==false&&x.Assessment.CommitFeasibility==null),"Claw catalog/discovery/choices lost its source-bound denial.");
                }
#if HEADLESS_TESTS
                var ni=BindingFlags.Instance|BindingFlags.NonPublic;var counts=(long[])auditType.GetMethod("Attempts",ni).Invoke(audit,null);
                Require((long)auditType.GetProperty("ScopeEntries",ni).GetValue(audit)>0&&counts.Length==9&&counts.All(x=>x==0),"Claw public reads attempted prohibited work.");
#endif
            }
            string token=line==226?"ActionAlreadySpent":"StanceRequired";
            Require(native.Status==NativeAssessmentStatusV1.Unavailable&&native.InitialEligibility==false&&native.CommitFeasibility==null
                &&native.Constraint?.NativeCode==token&&native.Constraint.SourceLine==line
                &&native.Constraint.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs"
                &&native.NativeEnforcementStage==NativeAssessmentEnforcementStageV1.NativeEligibility
                &&native.ProhibitedCallAttempts.Count==9&&native.ProhibitedCallAttempts.All(x=>x==0)
                &&read.Disposition==ExpeditionAssessmentDispositionV1.Unavailable&&read.Diagnostic?.Code==expected
                &&read.Diagnostic.Stage==ExpeditionDiagnosticStageV1.NativeEligibility&&read.Diagnostic.StageAvailability==ExpeditionFactAvailabilityV1.ObservedCurrent
                &&read.InitialEligibility==false&&read.CommitFeasibility==null&&before.SequenceEqual(Bytes(sim)),"Claw public/native denial disagreed or mutated state.");
            var mapper=typeof(ConnectedExpeditionSession).GetMethod("TryProjectCatalogConstraintV1",ns);
            void Protected(Snapshot current,Authority observer) {
                object[] args={current,observer,command,native.Constraint,default(ExpeditionConstraintCodeV1)};
                Require((bool)mapper.Invoke(null,args)&&(ExpeditionConstraintCodeV1)args[4]==ExpeditionConstraintCodeV1.RequestUnavailable,"Claw inferred private current-actor or composite-ledger permission.");
                var diagnostic=(ExpeditionDiagnosticV1)typeof(ExpeditionDiagnosticV1).GetConstructors(BindingFlags.Instance|BindingFlags.NonPublic).Single()
                    .Invoke(new object[]{args[4],ExpeditionDiagnosticStageV1.NativeEligibility,ExpeditionFactAvailabilityV1.ObservedCurrent});
                var protectedRead=(ExpeditionAssessmentV1)typeof(ExpeditionAssessmentV1).GetConstructors(BindingFlags.Instance|BindingFlags.NonPublic).Single()
                    .Invoke(new object[]{state.Revision,"TEST_ONLY.claw-projection-control",actor,command.Kind,true,ExpeditionAssessmentDispositionV1.Unavailable,diagnostic,false,null,null,null,null});
                Require(protectedRead.InitialEligibility==null&&protectedRead.CommitFeasibility==null&&protectedRead.Diagnostic.Stage==null
                    &&protectedRead.Diagnostic.StageAvailability==ExpeditionFactAvailabilityV1.Withheld,"Protected Claw reason disclosed progress.");
            }
            // Detached mapper controls only; no altered state is submitted or saved.
            Protected(state,null);Protected(state,TestOnlySharedWorldPolicy.Host());
            var noCombat=state.Copy();noCombat.InventoryCombat=false;Protected(noCombat,grant);
            if(line==226) {
                var fixedComposite=state.Copy();fixedComposite.WorldSchedule=null;Protected(fixedComposite,grant);
                var missing=state.Copy();missing.WorldIntervals=missing.WorldIntervals.Where(x=>x.ActorId!=actor).ToArray();Protected(missing,grant);
                var duplicate=state.Copy();duplicate.WorldIntervals=duplicate.WorldIntervals.Append(state.WorldIntervals.Single(x=>x.ActorId==actor)).ToArray();Protected(duplicate,grant);
            }
            var excluded=new Command("claw-unarmed-caller-excluded",actor,state.Revision,CommandKind.AttackUnarmed,command.Target,combat:command.Combat);
            object[] wrong={state,grant,excluded,native.Constraint,default(ExpeditionConstraintCodeV1)};
            Require(!(bool)mapper.Invoke(null,wrong),"Claw caller supplement expanded to unarmed attacks.");
            var actual=session.SubmitCommandV1(ExpeditionSeat.FerryOpponent,command);
            Require(actual.Disposition==ExpeditionSubmissionDispositionV1.Rejected&&actual.CoreExecutionReached&&actual.Legacy.Response==ExpeditionResponse.Unavailable
                &&actual.MatchingReceiptRevision==null&&actual.DetailAvailability==ExpeditionResultDetailAvailabilityV1.Available
                &&actual.Diagnostic?.Code==expected&&actual.Diagnostic.Stage==ExpeditionDiagnosticStageV1.NativeEligibility
                &&actual.Diagnostic.StageAvailability==ExpeditionFactAvailabilityV1.Immediate&&before.SequenceEqual(Bytes(sim)),"Actual Claw denial changed state or lost its diagnostic.");
            var rejected=sim.Execute(grant,command);
            Require(rejected.Outcome==Outcome.Rejected&&rejected.Code==token&&before.SequenceEqual(Bytes(sim))
                &&sim.Capture().RandomState==state.RandomState&&sim.Capture().RuleClock==state.RuleClock
                &&sim.Capture().Revision==state.Revision&&sim.Capture().Receipts.Length==state.Receipts.Length,"Rejected Claw consumed resources or created a receipt.");
        }
        private static void AddAdmittedPublicAssessmentCases(Dictionary<string,Action> cases,string directory)
        {
            AddAdmittedOperatorCatalogCases(cases,directory);
            AddAdmittedPlayerCatalogCases(cases,directory);
            AddAdmittedSpecialCatalogCases(cases,directory);
            AddAdmittedExplorationCatalogCases(cases,directory);
            AddAdmittedPhysicalCatalogCases(cases,directory);
            AddAdmittedQuantityCatalogCases(cases,directory);
            AddAdmittedCareCatalogCases(cases,directory);
            AddAdmittedInteractionCatalogCases(cases,directory);
            AddAdmittedWorkCatalogCases(cases,directory);
            AddAdmittedManagementCatalogCases(cases,directory);
            AddAdmittedMagicCatalogCases(cases,directory);
            AddAdmittedDefenderCatalogCases(cases,directory);
            AddAdmittedDiscoveryCases(cases,directory);
            AddAdmittedSubmissionCarrierCases(cases,directory);
            AddAdmittedOperatorResultCases(cases,directory);
            AddAdmittedSeatResultCases(cases,directory);
            AddAdmittedDefenderResultCases(cases,directory);
            AddAdmittedTacticalFactCases(cases,directory);
            AddAdmittedAttackFactCases(cases,directory);
            AddAdmittedMovementFactCases(cases,directory);
            AddAdmittedKnockoutFactCases(cases,directory);
            AddAdmittedResponseFactCases(cases,directory);
            AddAdmittedTravelFactCases(cases,directory);
            AddAdmittedObservationFactCases(cases,directory);
            AddAdmittedPresenceFactCases(cases,directory);
            AddAdmittedContainerFactCases(cases,directory);
            AddAdmittedCharterFactCases(cases,directory);
            AddAdmittedWaterFillFactCases(cases,directory);
            AddAdmittedMiningFactCases(cases,directory);
            AddAdmittedKnowledgeWorkFactCases(cases,directory);
            AddAdmittedCloseFactCases(cases,directory);
            AddAdmittedAdvancementFactCases(cases,directory);
            AddAdmittedMagicUtilityFactCases(cases,directory);
            AddAdmittedCastFactCases(cases,directory);
            AddAdmittedRiteFactCases(cases,directory);
            AddAdmittedFinalMagicFactCases(cases,directory);
            AddAdmittedEconomyFactCases(cases,directory);
            AddAdmittedInteractionFactCases(cases,directory);
            AddAdmittedDosePreservationFactCases(cases,directory);
            AddAdmittedRestFactCases(cases,directory);
            cases.Add("int05_operator_facts_fractional_retry_privacy_and_restore",()=> {
                var session=ConnectedExpeditionSession.Start();const string hero=ConnectedExpeditionSession.Hero;
                var sim=CastingSimulation(session);var before=Bytes(sim);
                var command=new Command("facts-clock",hero,0,CommandKind.AdvanceClock,x:2,y:4);
                var fresh=session.AssessSessionCommandV1(command,0);AssertOperatorFactShape(fresh,21);
                Require(fresh.Admissible&&OperatorFact(fresh,"clock.current").Value.Time==new RuleTime(0)
                    &&fresh.KnownFacts.Where(x=>x.Key!="clock.current"&&x.Key!="clock.pending.owner_decision.current")
                        .All(x=>x.Availability==ExpeditionFactAvailabilityV1.NotApplicable),
                    "Fresh assessment invented an executed request, history or continuation.");
                Require(fresh.ConditionalObligations.Count==1&&fresh.ConditionalObligations[0].ConditionCode==ExpeditionObligationConditionV1.NativeClockAdvance
                    &&fresh.ConditionalObligations[0].ParameterReferences.SequenceEqual(new[]{"Command.X","Command.Y"}),
                    "Future native clock requirement was missing or merged into observed facts.");
                for(int i=0;i<3;i++)Require(OperatorFactSignature(fresh)==OperatorFactSignature(session.AssessSessionCommandV1(command,0))
                    &&before.SequenceEqual(Bytes(sim)),"Repeated fact read changed state or disclosure.");
                var stale=session.AssessSessionCommandV1(command,1);AssertOperatorFactShape(stale,21);
                Require(stale.KnownFacts.All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Stale read disclosed current facts.");
                var wrong=new Command("facts-wrong-actor",ConnectedExpeditionSession.Companion,0,CommandKind.AdvanceClock,x:1,y:1);
                Require(session.AssessSessionCommandV1(wrong,0).KnownFacts.Count==0
                    &&session.AssessSessionCommandV1(wrong,0).ConditionalObligations.Count==0,"Wrong actor received operator facts.");
                bool immutable=false;try {((IList<ExpeditionFactV1>)fresh.KnownFacts).Clear();}catch(NotSupportedException){immutable=true;}
                Require(immutable,"Caller can mutate the fact collection.");
                immutable=false;try {((IList<string>)fresh.ConditionalObligations[0].ParameterReferences).Clear();}catch(NotSupportedException){immutable=true;}
                Require(immutable,"Caller can mutate future parameter references.");
                Require(session.SubmitSessionCommand(command).Response==ExpeditionResponse.Committed,"Actual fractional clock failed.");
                string path=Path.Combine(directory,"operator-facts-clock.ddsave");session.Save(path);
                var restored=ConnectedExpeditionSession.Start();restored.Restore(path);
                foreach(var current in new[]{session,restored}) {
                    var bytes=Bytes(CastingSimulation(current));var read=current.AssessSessionCommandV1(command,1);AssertOperatorFactShape(read,21);
                    Require(read.Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted
                        &&OperatorFact(read,"clock.current").Value.Time==new RuleTime(1,2)
                        &&OperatorFact(read,"clock.request.duration").Value.Time==new RuleTime(1,2)
                        &&OperatorFact(read,"clock.request.numerator").Value.Integer==2
                        &&OperatorFact(read,"clock.request.denominator").Value.Integer==4
                        &&OperatorFact(read,"clock.request.numerator").IntegerWidth==ExpeditionIntegerWidthV1.Int32
                        &&OperatorFact(read,"clock.request.numerator").Value.IntegerWidth==ExpeditionIntegerWidthV1.Int32,
                        "Retry lost exact normalized duration or original command numerator/denominator.");
                    Require(OperatorFact(read,"clock.elapsed.historical").Availability==ExpeditionFactAvailabilityV1.NotRetained
                        &&OperatorFact(read,"clock.native_suspended.historical").Availability==ExpeditionFactAvailabilityV1.NotRetained
                        &&OperatorFact(read,"clock.native_suspended.current").Value.Boolean==false
                        &&OperatorFact(read,"clock.before").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                        &&OperatorFact(read,"clock.elapsed.actual").Availability==ExpeditionFactAvailabilityV1.NotApplicable,
                        "Retry inferred historical elapsed time or confused a current read with execution.");
                    Require(read.KnownFacts.Where(x=>x.Availability==ExpeditionFactAvailabilityV1.Retained)
                        .All(x=>x.Causes.Count==1&&x.Causes[0].OperationId==command.Id&&x.Causes[0].Revision==1&&x.Causes[0].RecordId==null),
                        "Retained request lacked an exact own causal join or exposed a private record.");
                    var conflict=new Command(command.Id,hero,0,CommandKind.AdvanceClock,x:3,y:4);
                    var denied=current.AssessSessionCommandV1(conflict,1);AssertOperatorFactShape(denied,21);
                    Require(denied.Diagnostic?.Code==ExpeditionConstraintCodeV1.CommandIdentityConflict
                        &&OperatorFact(denied,"clock.request.duration").Availability==ExpeditionFactAvailabilityV1.Withheld
                        &&OperatorFact(denied,"clock.current").Value.Time==new RuleTime(1,2),
                        "Conflicting payload learned the original request or lost independent current clock disclosure.");
                    Require(current.SubmitSessionCommand(command).Response==ExpeditionResponse.Duplicate
                        &&bytes.SequenceEqual(Bytes(CastingSimulation(current))),"Fact read/retry changed state.");
                }
                Require(OperatorFactSignature(session.AssessSessionCommandV1(command,1))==OperatorFactSignature(restored.AssessSessionCommandV1(command,1)),
                    "Facts changed across strict restore.");
                var next=new Command("facts-continue",hero,1,CommandKind.AdvanceClock,x:1,y:3);
                foreach(var current in new[]{session,restored}) {
                    Require(current.SubmitSessionCommand(next).Response==ExpeditionResponse.Committed,"Continued fractional time failed.");
                    var read=current.AssessSessionCommandV1(command,2);
                    Require(OperatorFact(read,"clock.current").Value.Time==new RuleTime(5,6)
                        &&OperatorFact(read,"clock.request.duration").Value.Time==new RuleTime(1,2)
                        &&OperatorFact(read,"clock.elapsed.historical").Availability==ExpeditionFactAvailabilityV1.NotRetained,
                        "Later current time was reinterpreted as original elapsed history.");
                }
                Require(Bytes(sim).SequenceEqual(Bytes(CastingSimulation(restored))),"Fact-bearing continued play diverged after restore.");
            });
            cases.Add("int05_operator_facts_pending_manufacturing_restore_and_resolution",()=> {
                var session=ReachQualityChoice(2);var sim=CastingSimulation(session);var state=sim.Capture();
                var pending=state.ManufacturingAdvance;Require(pending!=null,"Genuine route did not suspend native time.");
                var command=QualityWalkthrough().Single(x=>x.Id==pending.CommandId);
                string path=Path.Combine(directory,"operator-facts-pending-quality.ddsave");session.Save(path);
                var restored=ConnectedExpeditionSession.Start();restored.Restore(path);
                foreach(var current in new[]{session,restored}) {
                    var before=Bytes(CastingSimulation(current));var read=current.AssessSessionCommandV1(command,state.Revision);AssertOperatorFactShape(read,21);
                    Require(read.Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted
                        &&OperatorFact(read,"clock.native_suspended.current").Value.Boolean==true
                        &&OperatorFact(read,"clock.pending.target.current").Value.Time==pending.Target
                        &&OperatorFact(read,"clock.pending.original_revision.current").Value.Integer==pending.CommandRevision
                        &&OperatorFact(read,"clock.pending.original_revision.current").IntegerWidth==ExpeditionIntegerWidthV1.Int64
                        &&OperatorFact(read,"clock.pending.original_revision.current").Value.IntegerWidth==ExpeditionIntegerWidthV1.Int64
                        &&OperatorFact(read,"clock.pending.exit_after_slot.current").Value.Boolean==pending.ExitAfterSlot,
                        "Matching receipt did not retain its actual pending target and suspension.");
                    var ownerRead=current.AssessCommandV1(ExpeditionSeat.Player,new Command("facts-pending-owner",
                        ConnectedExpeditionSession.Companion,state.Revision,CommandKind.SelectCombatStance,
                        combat:new CombatRequest("facts-not-a-combat-turn",stance:(int)CombatStance.Guarded)),state.Revision);
                    AssertTacticalFactShape(ownerRead,29);
                    Require(!state.InventoryCombat&&!ownerRead.Admissible
                        &&OperatorFact(ownerRead,"ledger.action_spent.current").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                        &&OperatorFact(ownerRead,"ledger.action_spent.before").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                        &&OperatorFact(ownerRead,"ledger.reaction_available.current").Availability==ExpeditionFactAvailabilityV1.ObservedCurrent
                        &&OperatorFact(ownerRead,"decision.current.kind").Value.Code==nameof(ExpeditionDecisionKind.ManufacturingQuality)
                        &&OperatorFact(ownerRead,"decision.current.turn_id").Availability==ExpeditionFactAvailabilityV1.Withheld,
                        "Owned manufacturing decision lost outside-combat ledger rights or acquired a tactical turn token.");
                    Require(OperatorFact(read,"clock.native_suspended.historical").Availability==ExpeditionFactAvailabilityV1.NotRetained
                        &&OperatorFact(read,"clock.pending.target.current").Causes.Single().OperationId==command.Id
                        &&before.SequenceEqual(Bytes(CastingSimulation(current))),"Pending read invented historical suspension or mutated the decision.");
                }
                Require(OperatorFactSignature(session.AssessSessionCommandV1(command,state.Revision))
                    ==OperatorFactSignature(restored.AssessSessionCommandV1(command,state.Revision)),"Pending facts diverged after restore.");
                var view=session.View(ExpeditionSeat.Player);
                var choice=new Command("facts-quality-choice",ConnectedExpeditionSession.Companion,state.Revision,
                    CommandKind.ResolveManufacturingQuality,view.DecisionId,x:(int)CraftQualityChoice.FullYield);
                foreach(var current in new[]{session,restored}) {
                    Require(current.Submit(ExpeditionSeat.Player,choice).Response==ExpeditionResponse.Committed,"Owned quality resolution failed.");
                    var after=CastingSimulation(current).Capture();var read=current.AssessSessionCommandV1(command,after.Revision);
                    AssertOperatorFactShape(read,21);
                    Require(after.ManufacturingAdvance==null&&OperatorFact(read,"clock.native_suspended.current").Value.Boolean==false
                        &&OperatorFact(read,"clock.pending.target.current").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                        &&OperatorFact(read,"clock.request.duration").Availability==ExpeditionFactAvailabilityV1.Retained
                        &&OperatorFact(read,"clock.native_suspended.historical").Availability==ExpeditionFactAvailabilityV1.NotRetained,
                        "Resolved continuation retained a stale current target or invented historical suspension.");
                }
                Require(Bytes(sim).SequenceEqual(Bytes(CastingSimulation(restored))),"Resolved quality continuation diverged after restore.");
            });
            cases.Add("int05_defender_assessment_automatic_restore_authority_and_retry",()=> {
                const string actor=TestOnlySharedWorldPolicy.LaterDefenderId,hero=ConnectedExpeditionSession.Hero;
                var grant=LaterDefenderController.DefenderAuthority();var genesis=NewCastingExpedition();
                var guard=new Command("defender-before-encounter",actor,0,CommandKind.SelectCombatStance,
                    combat:new CombatRequest("not-entered",stance:(int)CombatStance.Guarded));
                AssertPublicDefenderReadV1(genesis,guard,ExpeditionAssessmentDispositionV1.Unavailable);
                var zero=Bytes(CastingSimulation(genesis));
                Require(genesis.AssessDefenderCommandV1(null,guard,99).Disposition==ExpeditionAssessmentDispositionV1.NotAuthorized
                    &&genesis.AssessDefenderCommandV1(new Authority(grant.Principal,new[]{actor}),guard,99).Disposition
                        ==ExpeditionAssessmentDispositionV1.NotAuthorized,
                    "Defender current grant must precede observation and context.");
                Require(genesis.AssessDefenderCommandV1(grant,new Command("defender-wrong-kind",actor,0,CommandKind.AdvanceClock,x:1,y:1),99)
                    .Diagnostic?.Code==ExpeditionConstraintCodeV1.OperationNotSelected,"Unselected defender kind reached Core or observation.");
                Require(genesis.AssessDefenderCommandV1(grant,new Command("defender-missing-combat",actor,0,CommandKind.SelectCombatStance),99)
                    .Diagnostic?.Code==ExpeditionConstraintCodeV1.InvalidRequest,"Automatic Core shape no longer precedes observation.");
                Require(genesis.AssessDefenderCommandV1(grant,guard,99).Disposition==ExpeditionAssessmentDispositionV1.StaleObservation
                    &&genesis.AssessDefenderCommandV1(grant,new Command("defender-stale",actor,99,guard.Kind,combat:guard.Combat),0)
                        .Diagnostic?.Code==ExpeditionConstraintCodeV1.CommandRevisionStale,
                    "Defender fences were replaced by fresh context denial.");
                Require(zero.SequenceEqual(Bytes(CastingSimulation(genesis))),"Defender admission probes changed genesis.");
                var session=CastingFirstOwnTurn();
                ClericEnd(session,ClericRpProfile.Actor);ClericGuard(session,hero);ClericEnd(session,hero);
                string path=Path.Combine(directory,"int05-defender-before-automatic.ddsave");session.Save(path);
                var restored=NewCastingExpedition();restored.Restore(path);
                var kinds=new HashSet<CommandKind>();int delivered=0;Command last=null;
                for(int step=0;step<12&&session.View(ExpeditionSeat.Player).NextSeat==ExpeditionTurnSeat.AutomaticDefender;step++) {
                    var sim=CastingSimulation(session);var before=sim.Capture();var bytes=Bytes(sim);
                    // Test setup may plan the existing controller; the read API cannot.
                    var planned=new LaterDefenderController(sim,ClericPolicy(session)).Plan(grant).Primary;
                    Require(planned!=null,"Actual automatic slot had no candidate.");
                    AssertPublicDefenderReadV1(session,planned);AssertPublicDefenderReadV1(restored,planned);
                    var core=(NativeCommandAssessmentV1)typeof(Simulation).GetMethod("AssessHostPreflightV1",BindingFlags.Instance|BindingFlags.NonPublic)
                        .Invoke(sim,new object[]{grant,planned,before.Revision});
                    Require(core.Status==NativeAssessmentStatusV1.Available&&core.InitialEligibility==null&&core.CommitFeasibility==null
                        &&core.ProhibitedCallAttempts.All(x=>x==0),"Core-only preflight fabricated gameplay eligibility or invoked execution.");
                    var wide=new Authority(grant.Principal,new[]{actor,hero,ClericRpProfile.Actor},canAdvanceClock:true,
                        canModifyWorld:true,inventoryOwners:new[]{actor,hero,ClericRpProfile.Actor});
                    Require(session.AssessDefenderCommandV1(wide,planned,before.Revision).Admissible
                        &&session.AssessCommandV1(ExpeditionSeat.Player,planned,before.Revision).Disposition==ExpeditionAssessmentDispositionV1.NotAuthorized
                        &&session.Submit(ExpeditionSeat.Player,planned).Response==ExpeditionResponse.NotAuthorized
                        &&bytes.SequenceEqual(Bytes(sim)),"Defender assessment granted player dispatch or mutated a candidate.");
                    Require(session.AdvanceAutomaticDefender().Response==ExpeditionResponse.Committed
                        &&restored.AdvanceAutomaticDefender().Response==ExpeditionResponse.Committed
                        &&Bytes(sim).SequenceEqual(Bytes(CastingSimulation(restored))),"Assessed automatic delivery diverged after restore.");
                    var after=sim.Capture();var receipt=after.Receipts.Single(x=>x.Principal==grant.Principal&&x.Id==planned.Id);
                    Require(receipt.Revision==before.Revision+1,"Automatic route executed a different candidate.");
                    AssertPublicDefenderReadV1(session,planned,ExpeditionAssessmentDispositionV1.AlreadyCommitted);
                    var revoked=new Authority(grant.Principal,new[]{actor});
                    Require(session.AssessDefenderCommandV1(revoked,planned,after.Revision).Disposition==ExpeditionAssessmentDispositionV1.NotAuthorized,
                        "Matching receipt bypassed current defender authority.");
                    var conflict=new Command(planned.Id,actor,planned.ExpectedRevision,CommandKind.EndRegularTurn,"different-target");
                    Require(session.AssessDefenderCommandV1(grant,conflict,after.Revision).Diagnostic?.Code
                        ==ExpeditionConstraintCodeV1.CommandIdentityConflict,"Defender conflict was hidden by fresh eligibility.");
                    kinds.Add(planned.Kind);delivered++;last=planned;
                }
                Require(delivered>=2&&kinds.Contains(CommandKind.SelectCombatStance)&&kinds.Contains(CommandKind.EndRegularTurn),
                    "Genuine automatic turn did not assess and deliver stance and End.");
                AssertPublicDefenderReadV1(session,last,ExpeditionAssessmentDispositionV1.AlreadyCommitted);
                File.WriteAllText(Path.Combine(directory,"int05-defender-assessed-kinds.json"),System.Text.Json.JsonSerializer.Serialize(
                    new{delivered,kinds=kinds.OrderBy(x=>(int)x).Select(x=>x.ToString()),revision=CastingSimulation(session).Capture().Revision}));
            });
            cases.Add("int05_operator_assessment_explore_combat_close_restore_and_retry",()=> {
                var live=ConnectedExpeditionSession.Start();const string hero=ConnectedExpeditionSession.Hero;
                var initial=CastingSimulation(live);var genesis=Bytes(initial);
                var clock=new Command("operator-clock",hero,0,CommandKind.AdvanceClock,x:1,y:2);
                Require(live.AssessCommandV1(ExpeditionSeat.Player,clock,0).Disposition==ExpeditionAssessmentDispositionV1.Unavailable,
                    "Player assessment acquired an operator route.");
                live.SetSeatEnabled(ExpeditionSeat.Player,false);
                Require(live.AssessSessionCommandV1(clock,0).Admissible,"Player revocation incorrectly revoked the independent operator.");
                live.SetSeatEnabled(ExpeditionSeat.Player,true);
                Require(live.AssessSessionCommandV1(null,99).Disposition==ExpeditionAssessmentDispositionV1.NotAuthorized
                    &&live.AssessSessionCommandV1(new Command("operator-other",ConnectedExpeditionSession.Companion,0,
                        CommandKind.AdvanceClock,x:1,y:1),99).Disposition==ExpeditionAssessmentDispositionV1.NotAuthorized,
                    "Operator actor admission lost precedence over observation.");
                Require(live.AssessSessionCommandV1(new Command("operator-wrong-kind",hero,0,CommandKind.BeginWorldStep,"walk",x:1),99)
                    .Diagnostic?.Code==ExpeditionConstraintCodeV1.OperationNotSelected,"Operator kind admission lost precedence.");
                Require(live.AssessSessionCommandV1(new Command("operator-bad-payload",hero,0,CommandKind.AdvanceClock,
                    inventory:new InventoryRequest(Q(1),"unexpected-destination")),99).Diagnostic?.Code==ExpeditionConstraintCodeV1.InvalidRequest,
                    "Operator shape check did not precede observation.");
                Require(live.AssessSessionCommandV1(clock,1).Disposition==ExpeditionAssessmentDispositionV1.StaleObservation
                    &&live.AssessSessionCommandV1(new Command("operator-stale",hero,9,CommandKind.AdvanceClock,"bad-target",x:1,y:1),0)
                        .Diagnostic?.Code==ExpeditionConstraintCodeV1.CommandRevisionStale,
                    "Operator read fence or native command revision order changed.");
                Require(genesis.SequenceEqual(Bytes(initial)),"Operator admission probes changed authoritative state.");
                // Reuse the accepted public route; no detached combat arrangement.
                var route=QualityWalkthrough().Take(15).ToArray();
                foreach(var command in route) {
                    var sim=CastingSimulation(live);var before=Bytes(sim);
                    bool op=command.Kind==CommandKind.AdvanceClock||command.Kind==CommandKind.EndFixedEncounter;
                    if(op) {
                        for(int i=0;i<3;i++) {
                            var read=live.AssessSessionCommandV1(command,command.ExpectedRevision);
                            Require(read.Admissible&&read.InitialEligibility==true&&read.CommitFeasibility==null
                                &&before.SequenceEqual(Bytes(sim)),"Operator read advanced time, closed combat or promised full feasibility.");
                        }
                        if(command.Kind==CommandKind.EndFixedEncounter) {
                            var freshClose=live.AssessSessionCommandV1(command,command.ExpectedRevision);AssertOperatorFactShape(freshClose,23);
                            Require(OperatorFact(freshClose,"encounter.initiative_active.current").Value.Boolean==true
                                &&OperatorFact(freshClose,"encounter.closure.at").Availability==ExpeditionFactAvailabilityV1.NotApplicable,
                                "Fresh closure assessment invented the future closure.");
                            string path=Path.Combine(directory,"operator-before-close.ddsave");live.Save(path);
                            var restored=ConnectedExpeditionSession.Start();restored.Restore(path);
                            Require(restored.AssessSessionCommandV1(command,command.ExpectedRevision).Admissible
                                &&restored.SubmitSessionCommand(command).Response==ExpeditionResponse.Committed,
                                "Restored operator closure failed.");
                            Require(live.SubmitSessionCommand(command).Response==ExpeditionResponse.Committed
                                &&Bytes(sim).SequenceEqual(Bytes(CastingSimulation(restored))),"Operator closure diverged after restore.");
                            var after=Bytes(sim);long revision=sim.Capture().Revision;
                            var retry=live.AssessSessionCommandV1(command,revision);AssertOperatorFactShape(retry,23);
                            var closed=sim.Capture().LaterEncounter.FirstExit;
                            Require(closed!=null&&closed.ClosedRevision==revision,"First closure was not retained at its native source.");
                            Require(OperatorFact(retry,"encounter.closure.encounter_id").Value.Identity==closed.Encounter.Id
                                &&OperatorFact(retry,"encounter.closure.revision").Value.Integer==revision
                                &&OperatorFact(retry,"encounter.closure.at").Value.Time==closed.ClosedAt
                                &&OperatorFact(retry,"encounter.closure.command_id").Value.Identity==command.Id
                                &&OperatorFact(retry,"encounter.initiative_active.current").Value.Boolean==false
                                &&OperatorFact(retry,"encounter.closed.actual").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                                &&retry.ConditionalObligations.Count==2
                                &&OperatorFactSignature(retry)==OperatorFactSignature(restored.AssessSessionCommandV1(command,revision)),
                                "Closure read confused retained native closure, current initiative or actual execution.");
                            Require(retry.Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted
                                &&retry.MatchingReceiptRevision==revision&&retry.InitialEligibility==null&&retry.CommitFeasibility==null
                                &&live.SubmitSessionCommand(command).Response==ExpeditionResponse.Duplicate
                                &&after.SequenceEqual(Bytes(sim)),"Exact closure retry reapplied current encounter target gates or executed twice.");
                            continue;
                        }
                    }
                    var result=op?live.SubmitSessionCommand(command)
                        :live.Submit(command.Actor==ConnectedExpeditionSession.FirstOpponent?ExpeditionSeat.FirstOpponent:ExpeditionSeat.Player,command);
                    Require(result.Response==ExpeditionResponse.Committed,"Existing route failed: "+command.Id);
                    if(sim.Capture().Revision==5) {
                        var paused=new Command("operator-paused",hero,5,CommandKind.AdvanceClock,x:1,y:1);
                        var read=live.AssessSessionCommandV1(paused,5);var bytes=Bytes(sim);
                        Require(read.Disposition==ExpeditionAssessmentDispositionV1.Unavailable
                            &&read.Diagnostic?.Code==ExpeditionConstraintCodeV1.RequestUnavailable&&read.Diagnostic.Stage==null
                            &&read.InitialEligibility==null&&read.CommitFeasibility==null,
                            "Operator learned a pending-decision cause or failed to report truthful refusal.");
                        Require(live.SubmitSessionCommand(paused).Response==ExpeditionResponse.Unavailable
                            &&bytes.SequenceEqual(Bytes(sim)),"Paused clock executed or changed state.");
                        var prior=route[1];
                        Require(live.AssessSessionCommandV1(prior,5).Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted,
                            "Clock retry reran fresh paused-clock eligibility.");
                        var conflict=new Command(prior.Id,hero,prior.ExpectedRevision,CommandKind.AdvanceClock,x:3,y:1);
                        Require(live.AssessSessionCommandV1(conflict,5).Diagnostic?.Code==ExpeditionConstraintCodeV1.CommandIdentityConflict,
                            "Operator receipt conflict was not assessed under its principal.");
                    }
                }
                var final=CastingSimulation(live).Capture();
                Require(final.Revision==15&&!final.InventoryCombat,"Actual assessed closure did not leave combat.");
                var continuation=new Command("operator-continue",hero,final.Revision,CommandKind.AdvanceClock,x:1,y:2);
                Require(live.AssessSessionCommandV1(continuation,final.Revision).Admissible
                    &&live.SubmitSessionCommand(continuation).Response==ExpeditionResponse.Committed,
                    "Operator could not continue shared time after closure.");
                Require(CastingSimulation(live).Capture().RuleClock==new RuleTime(checked(2*final.RuleClock.Numerator+final.RuleClock.Denominator),checked(2*final.RuleClock.Denominator)),
                    "Continued operator time was not exact.");
            });
            cases.Add("int05_public_opportunity_commit_prefix_keeps_initial_and_later_stages",()=> {
                var session=ConnectedExpeditionSession.Start();const string hero=ConnectedExpeditionSession.Hero;
                for(int i=0;i<3;i++) {
                    var revision=CastingSimulation(session).Capture().Revision;
                    Require(session.Submit(ExpeditionSeat.Player,new Command("feasible-approach-"+i,hero,revision,
                        CommandKind.BeginWorldStep,"walk",x:1)).Response==ExpeditionResponse.Committed,"World approach failed.");
                    if(i<2)Require(session.SubmitSessionCommand(new Command("feasible-time-"+i,hero,revision+1,
                        CommandKind.AdvanceClock,x:2,y:1)).Response==ExpeditionResponse.Committed,"World travel failed.");
                }
                var state=CastingSimulation(session).Capture();string actor=state.Encounter.CurrentActor,turn=state.Encounter.CurrentTurnId;
                Require(session.Submit(ExpeditionSeat.FirstOpponent,new Command("feasible-stance",actor,state.Revision,
                    CommandKind.SelectCombatStance,combat:new CombatRequest(turn,stance:(int)CombatStance.Aggressive)))
                    .Response==ExpeditionResponse.Committed,"Enemy stance failed.");
                foreach(int x in new[]{3,4})Require(session.Submit(ExpeditionSeat.FirstOpponent,new Command("feasible-step-"+x,
                    actor,CastingSimulation(session).Capture().Revision,CommandKind.TacticalStep,turn,x:x))
                    .Response==ExpeditionResponse.Committed,"Enemy departure failed.");
                state=CastingSimulation(session).Capture();var pending=TestOnlyClubAttackPolicy.PendingMove(state);
                Require(pending!=null&&pending.Reactors[pending.ResponseIndex]==hero,"Actual departure did not produce hero OA.");
                var bad=new Command("feasible-no-weapon",hero,state.Revision,CommandKind.RespondOpportunityAttack,pending.Id,
                    combat:new CombatRequest(turn,choice:true));
                var good=new Command("feasible-own-weapon",hero,state.Revision,CommandKind.RespondOpportunityAttack,pending.Id,
                    combat:new CombatRequest(turn,TestOnlyClubAttackPolicy.ActorClub,choice:true));
                string path=Path.Combine(directory,"feasibility-pending-opportunity.ddsave");session.Save(path);
                var restored=ConnectedExpeditionSession.Start();restored.Restore(path);
                foreach(var current in new[]{session,restored}) {
                    var sim=CastingSimulation(current);var before=Bytes(sim);
                    for(int i=0;i<3;i++) {
                        var read=current.AssessCommandV1(ExpeditionSeat.Player,bad,state.Revision);
                        Require(!read.Admissible&&read.InitialEligibility==true&&read.CommitFeasibility==false
                            &&read.Diagnostic?.Code==ExpeditionConstraintCodeV1.EquipmentRequired
                            &&read.Diagnostic.Stage==ExpeditionDiagnosticStageV1.NativeContinuation,
                            "Public OA assessment conflated initial eligibility with later equipment feasibility.");
                        var native=sim.AssessCommandFactsV1(CastingAuthority(),bad,state.Revision);
                        Require(native.ProhibitedCallAttempts.All(x=>x==0)&&native.Constraint.SourceLine==253
                            &&native.NativeEnforcementStage==NativeAssessmentEnforcementStageV1.NativeContinuation,
                            "OA prefix read lost its guard origin/stage or invoked execution.");
                        Require(before.SequenceEqual(Bytes(sim)),"OA read spent Reaction, advanced response, rolled or changed state.");
                    }
                    // Exercise the existing admission branch on this genuine pending
                    // state. This does not claim that the defender controller controls hero.
                    var policy=typeof(Simulation).GetField("policy",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(sim);
                    var admissionFailure=CapturedCallV1(policy,"ResolveCoreFailureV1",sim.Capture(),bad,false,true,null,false,false);
                    var admissionAttack=ExecutionValueV1<Command>(admissionFailure,"EffectiveCommand");
                    Require(admissionAttack?.Kind==CommandKind.AttackClub&&admissionAttack.Target==pending.ActorId
                        &&ExecutionValueV1<NativeAssessmentEnforcementStageV1?>(admissionFailure,"Stage")==NativeAssessmentEnforcementStageV1.NativeEligibility,
                        "Admission lost its actual attack subject or invented a continuation stage.");
                    var rejected=current.SubmitCommandV1(ExpeditionSeat.Player,bad);
                    Require(rejected.Disposition==ExpeditionSubmissionDispositionV1.Rejected&&rejected.CoreExecutionReached
                        &&rejected.DetailAvailability==ExpeditionResultDetailAvailabilityV1.Available
                        &&rejected.Diagnostic.Code==ExpeditionConstraintCodeV1.EquipmentRequired
                        &&rejected.Diagnostic.Stage==ExpeditionDiagnosticStageV1.NativeContinuation
                        &&before.SequenceEqual(Bytes(sim)),"Actual OA continuation lost its exact origin, effective attack subject, or rollback.");
                    var nativeRejected=sim.Execute(CastingAuthority(),bad);
                    var exactOrigin=ExecutionValueV1<NativeCommandConstraintV1>(nativeRejected,"FailureConstraint");
                    var effective=ExecutionValueV1<Command>(nativeRejected,"FailureCommandV1");
                    Require(exactOrigin?.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs"
                        &&exactOrigin.SourceLine==253&&exactOrigin.NativeCode=="ClubNotHeld"
                        &&effective.Kind==CommandKind.AttackClub&&effective.Target==pending.ActorId
                        &&before.SequenceEqual(Bytes(sim)),"Actual OA failure substituted the response for the executed attack or guessed its origin.");
                    RejectUnchanged(sim,CastingAuthority(),bad,"ClubNotHeld");
                    var goodRead=current.AssessCommandV1(ExpeditionSeat.Player,good,state.Revision);
                    Require(goodRead.Admissible&&goodRead.InitialEligibility==true&&goodRead.CommitFeasibility==null,
                        "Successful prefix falsely promised complete commit feasibility.");
                    Require(current.Submit(ExpeditionSeat.Player,good).Response==ExpeditionResponse.Committed,
                        "Actual feasible-prefix OA did not execute.");
                    var after=Bytes(sim);var retry=current.AssessCommandV1(ExpeditionSeat.Player,good,sim.Capture().Revision);
                    Require(retry.Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted
                        &&retry.InitialEligibility==null&&retry.CommitFeasibility==null
                        &&current.Submit(ExpeditionSeat.Player,good).Response==ExpeditionResponse.Duplicate
                        &&after.SequenceEqual(Bytes(sim)),"Exact retry repeated attack or fresh eligibility.");
                }
                var final=CastingSimulation(session).Capture();
                Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(restored)))
                    &&final.MeleeAttacks.Last().Opportunity&&!final.WorldIntervals.Single(x=>x.ActorId==hero).ReactionAvailable
                    &&final.RuleClock==state.RuleClock,"Saved OA continuation changed Reaction cost, clock or deterministic identity.");
            });
            cases.Add("int05_clock_assessment_fractional_work_movement_restore_and_retry",()=> {
                var policy=ConnectedPolicy();var sim=World(policy);var host=TestOnlySharedWorldPolicy.Host();
                FarmWork(sim,CommandKind.PlantCrop);WorldStep(sim,1,0);var before=sim.Capture();
                var clock=IC(sim,CommandKind.AdvanceClock,x:2,y:5);
                string path=Path.Combine(directory,"initial-clock-before-advance.ddsave");new FileSaveStore().Save(path,before);
                var restored=new Simulation(policy,new FileSaveStore().Load(path),ExecutionProfile.Laboratory);
                foreach(var current in new[]{sim,restored}) {AssertNativeInitialAssessmentV1(current,clock,host);AssertNativeInitialAssessmentV1(current,clock,host);WorldCommit(current,clock);}
                var after=sim.Capture();var bytes=Bytes(sim);
                Require(after.RuleClock==T(2,5)&&after.WorldTraversals.Single().DistanceFeet==new RuleQuantity(2)
                    &&WorldLedger(sim).MovementSpent==new RuleQuantity(2)&&Crop(sim).Tasks[0].Progress==T(2,5)
                    &&after.RandomState==before.RandomState&&bytes.SequenceEqual(Bytes(restored)),
                    "Assessed fractional advance changed shared travel/work or restored identity.");
                Require(sim.AssessCommandFactsV1(host,clock,after.Revision).Status==NativeAssessmentStatusV1.AlreadyCommitted
                    &&sim.Execute(host,clock).Outcome==Outcome.Duplicate&&bytes.SequenceEqual(Bytes(sim)),"Clock retry advanced twice.");
                WorldAdvance(sim,3,5);WorldAdvance(restored,3,5);
                Require(Bytes(sim).SequenceEqual(Bytes(restored))&&sim.Capture().Actors.Single(x=>x.Id==TestOnlyPolicy.ActorId).X==1
                    &&Crop(sim).Tasks[0].Progress==T(1),"Continued clock did not settle the same edge and work.");
                var active=ConnectedArena();var paused=IC(active,CommandKind.AdvanceClock,x:1,y:1);
                AssertNativeInitialAssessmentV1(active,paused,host,"TacticalDecisionClockPaused");RejectUnchanged(active,host,paused,"TacticalDecisionClockPaused");
                var invalid=IC(sim,CommandKind.AdvanceClock,x:0,y:1);
                AssertNativeInitialAssessmentV1(sim,invalid,host,"InvalidWorldAdvance");RejectUnchanged(sim,host,invalid,"InvalidWorldAdvance");
            });
            cases.Add("int05_seal_assessment_reuses_qualified_save_and_owned_action",()=> {
                // Reuse the exact accepted genuine pre-contact save. No replay of the whole
                // TAC-10 qualification and no detached arrangement is used for this witness.
                string archive=Path.Combine(Directory.GetCurrentDirectory(),"docs/unity/evidence/2026-11-16-tac10-ferry-wraith-runtime/world-seal-checkpoint/development-world-seal.zip");
                byte[] source;
                using(var zip=System.IO.Compression.ZipFile.OpenRead(archive))
                using(var stream=zip.GetEntry("executed/own-slot/verified-input.ddsave").Open())
                using(var memory=new MemoryStream()) {stream.CopyTo(memory);source=memory.ToArray();}
                using(var hash=System.Security.Cryptography.SHA256.Create())
                    Require(BitConverter.ToString(hash.ComputeHash(source)).Replace("-","").ToLowerInvariant()=="54fc97d2e7ee3ceea76a2737392594870fd2cdb345d2e7327735eacd167509fa","Qualified seal input identity changed.");
                string path=Path.Combine(directory,"qualified-seal-input.ddsave");File.WriteAllBytes(path,source);
                var session=NewFerryExpedition();session.Restore(path);var restored=NewFerryExpedition();restored.Restore(path);
                var before=CastingSimulation(session).Capture();const string actor=ConnectedExpeditionSession.Companion;
                Require(before.Revision==344&&!before.InventoryCombat&&!before.FerryWraith.SealDestroyed
                    &&session.ObserveExposedSeal(ExpeditionSeat.Player,actor)!=null,"Qualified input did not provide actual exposed seal access.");
                var command=new Command("int05.seal.tear",actor,before.Revision,CommandKind.TearExposedSeal,FerryWraithProfile.Seal);
                foreach(var current in new[]{session,restored}) {
                    AssertNativeInitialAssessmentV1(CastingSimulation(current),command,CastingAuthority());
                    AssertPublicInteractionReadV1(current,command);
                    var fresh=current.AssessCommandV1(ExpeditionSeat.Player,command,before.Revision);AssertTacticalFactShape(fresh,50);
                    Require(OperatorFact(fresh,"seal.id.current").Value.Identity==FerryWraithProfile.Seal
                        &&OperatorFact(fresh,"seal.torn.current").Value.Boolean==false
                        &&OperatorFact(fresh,"seal.tear.revision").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                        &&fresh.ConditionalObligations.Single().Key=="seal.physical_action_cost","Fresh seal facts invented a tear or hid physical access.");
                    Require(current.Submit(ExpeditionSeat.Player,command).Response==ExpeditionResponse.Committed,"Actual assessed seal tear failed.");
                }
                var sim=CastingSimulation(session);var after=sim.Capture();var bytes=Bytes(sim);
                Require(after.FerryWraith.SealDestroyed&&after.FerryWraith.Rupture.ActionLedger==SealActionLedger.Scheduled
                    &&after.WorldIntervals.Single(x=>x.ActorId==actor).ActionSpent&&after.RuleClock==before.RuleClock
                    &&after.RandomState==before.RandomState&&after.FerryWraith.Rupture.ExpiresAt==before.RuleClock.AddSeconds(6)
                    &&bytes.SequenceEqual(Bytes(CastingSimulation(restored))),"Seal changed source Action, deadline, clock/RNG or restore continuation.");
                Require(session.Submit(ExpeditionSeat.Player,command).Response==ExpeditionResponse.Duplicate&&bytes.SequenceEqual(Bytes(sim)),"Seal retry charged twice.");
                var read=session.AssessCommandV1(ExpeditionSeat.Player,command,after.Revision);AssertTacticalFactShape(read,50);
                var rupture=after.FerryWraith.Rupture;
                Require(OperatorFact(read,"seal.torn.current").Value.Boolean==true
                    &&OperatorFact(read,"seal.tear.revision").Value.Integer==rupture.Revision
                    &&OperatorFact(read,"seal.tear.actor_id").Value.Identity==actor
                    &&OperatorFact(read,"seal.tear.at").Value.Time==rupture.At
                    &&OperatorFact(read,"seal.tear.action_ledger").Value.Code==rupture.ActionLedger.ToString()
                    &&OperatorFact(read,"seal.tear.action_calendar_id").Value.Identity==rupture.ActionCalendarId
                    &&OperatorFact(read,"seal.tear.in_initiative").Value.Boolean==rupture.InInitiative
                    &&OperatorFact(read,"seal.tear.revision").Causes.Single().OperationId==command.Id
                    &&OperatorFact(read,"seal.torn.after_attempt").Availability==ExpeditionFactAvailabilityV1.NotApplicable,
                    "Seal current physical state and retained paid tear were not correctly separated.");
                if(rupture.ActionLedger==SealActionLedger.OffCalendar)Require(
                    OperatorFact(read,"activity.action.current").Value.Code==nameof(WorldActionCommitment.SealTear)
                    &&OperatorFact(read,"activity.action.command_id.current").Value.Identity==command.Id
                    &&OperatorFact(read,"activity.action.revision.current").Value.Integer==rupture.Revision,
                    "Off-calendar paid tear lost its own command cause.");
                Require(OperatorFactSignature(read)==OperatorFactSignature(restored.AssessCommandV1(ExpeditionSeat.Player,command,after.Revision)),
                    "Seal projections changed across restore/replay.");
                var second=new Command("int05.seal.again",actor,after.Revision,CommandKind.TearExposedSeal,FerryWraithProfile.Seal);
                AssertNativeInitialAssessmentV1(sim,second,CastingAuthority(),"ExposedSealAlreadyTorn");RejectUnchanged(sim,CastingAuthority(),second,"ExposedSealAlreadyTorn");
                session.Save(Path.Combine(directory,"initial-seal-torn.ddsave"));
            });
            cases.Add("int05_reaction_pending_oa_press_reads_save_restore_and_retry",()=> {
                var host=TestOnlySharedWorldPolicy.Host();var policy=ConnectedPolicy(seed:SeedForDeath(16));var sim=ConnectedArena(policy);
                WorldCommit(sim,Tac(sim,CommandKind.AttackUnarmed,AdditionalTacticalActor.Id));
                Require(sim.Capture().MeleeAttacks.Last().Attack.Hit,"Source hit did not arm Press.");
                ConnectedEnd(sim);WorldCommit(sim,Tac(sim,CommandKind.SelectCombatStance,stance:(int)CombatStance.Aggressive));
                TacStep(sim,4,1);TacStep(sim,4,2);var pending=sim.Capture();var move=TestOnlyClubAttackPolicy.PendingMove(pending);
                Require(move!=null&&move.Reactors[move.ResponseIndex]==TestOnlyPolicy.ActorId,"Enemy departure did not produce the real hero OA.");
                void Deny(Command command,string code) {AssertNativeInitialAssessmentV1(sim,command,host,code);RejectUnchanged(sim,host,command,code);}
                Deny(Tac(sim,CommandKind.RespondPress,move.Id,TestOnlyPolicy.ActorId),"OpportunityChoicePending");
                Deny(Tac(sim,CommandKind.RespondOpportunityAttack,move.Id,AdditionalTacticalActor.Id),"WrongReactionController");
                // Native attack equipment rejection follows response-index and Reaction writes on
                // the candidate. Initial eligibility must not silently absorb that later stage.
                var badWeapon=Opportunity(sim,true,"not-held.club");
                var infeasible=sim.AssessCommandFactsV1(host,badWeapon,pending.Revision);
                Require(infeasible.Status==NativeAssessmentStatusV1.Unavailable&&infeasible.InitialEligibility==true
                    &&infeasible.CommitFeasibility==false&&infeasible.Constraint?.NativeCode=="ClubNotHeld"
                    &&infeasible.NativeEnforcementStage==NativeAssessmentEnforcementStageV1.NativeContinuation
                    &&infeasible.ProhibitedCallAttempts.All(x=>x==0),"Later OA equipment check lost its feasibility stage.");
                RejectUnchanged(sim,host,badWeapon,"ClubNotHeld");
                Require(Bytes(sim).SequenceEqual(new SnapshotCodec().Encode(pending)),"Later rejected OA changed its pending state.");
                var response=Opportunity(sim,false);var store=new FileSaveStore();
                string path=Path.Combine(directory,"reaction-assessment-opportunity.ddsave");store.Save(path,pending);
                var restored=new Simulation(policy,store.Load(path),ExecutionProfile.Laboratory);
                foreach(var current in new[]{sim,restored}) {AssertNativeInitialAssessmentV1(current,response,host);WorldCommit(current,response);}
                Require(Bytes(sim).SequenceEqual(Bytes(restored)),"Declined OA did not replay identically.");
                var pressState=sim.Capture();var offer=TestOnlyClubAttackPolicy.CurrentPressOffer(pressState);
                Require(offer!=null&&offer.ActorId==TestOnlyPolicy.ActorId&&WorldLedger(sim,TestOnlyPolicy.ActorId).ReactionAvailable
                    &&pressState.RandomState==pending.RandomState,"Decline spent Reaction/RNG or lost the real Press offer.");
                Deny(Tac(sim,CommandKind.RespondOpportunityAttack,offer.Id,TestOnlyPolicy.ActorId),"PressChoicePending");
                Deny(Tac(sim,CommandKind.RespondPress,offer.Id,AdditionalTacticalActor.Id),"InvalidPressResponse");
                path=Path.Combine(directory,"reaction-assessment-press.ddsave");store.Save(path,pressState);
                restored=new Simulation(policy,store.Load(path),ExecutionProfile.Laboratory);var follow=PressChoice(sim,true);
                foreach(var current in new[]{sim,restored}) {AssertNativeInitialAssessmentV1(current,follow,host);AssertNativeInitialAssessmentV1(current,follow,host);WorldCommit(current,follow);}
                var after=sim.Capture();var bytes=Bytes(sim);
                Require(Body(sim).X==4&&Body(sim).Y==1&&Resources(sim).PressConsumed&&after.RandomState==pressState.RandomState
                    &&after.RuleClock==pressState.RuleClock&&WorldLedger(sim,TestOnlyPolicy.ActorId).MovementSpent
                        ==pressState.WorldIntervals.Single(x=>x.ActorId==TestOnlyPolicy.ActorId).MovementSpent
                    &&bytes.SequenceEqual(Bytes(restored)),"Press follow changed ordinary movement, clock/RNG or replay identity.");
                Require(sim.AssessCommandFactsV1(host,follow,after.Revision).Status==NativeAssessmentStatusV1.AlreadyCommitted
                    &&sim.Execute(host,follow).Outcome==Outcome.Duplicate&&bytes.SequenceEqual(Bytes(sim)),"Press retry repeated movement.");
            });
            cases.Add("int05_knockout_response_pure_reads_preserve_both_saved_outcomes",()=> {
                var host=TestOnlySharedWorldPolicy.Host();var policy=ConnectedPolicy(1,SeedForDeath(16));var original=ConnectedArena(policy);
                WorldCommit(original,Tac(original,CommandKind.AttackUnarmed,AdditionalTacticalActor.Id,knockout:AttackKnockoutMode.AskIfEligible));
                var pending=original.Capture();var attack=pending.MeleeAttacks.Single();Require(attack.Pending&&WorldLedger(original).ActionSpent,"Genuine paid attack did not suspend for knockout.");
                var store=new FileSaveStore();string path=Path.Combine(directory,"reaction-assessment-knockout.ddsave");store.Save(path,pending);
                foreach(bool choose in new[]{false,true}) {
                    var sim=new Simulation(policy,store.Load(path),ExecutionProfile.Laboratory);
                    var restored=new Simulation(policy,store.Load(path),ExecutionProfile.Laboratory);
                    var wrong=Tac(sim,CommandKind.ResolveKnockout,attack.Id,actor:AdditionalTacticalActor.Id,choice:choose);
                    AssertNativeInitialAssessmentV1(sim,wrong,host,"InvalidKnockoutChoice");RejectUnchanged(sim,host,wrong,"InvalidKnockoutChoice");
                    var other=Tac(sim,CommandKind.RespondPress,attack.Id,actor:TestOnlyPolicy.ActorId);
                    AssertNativeInitialAssessmentV1(sim,other,host,"KnockoutChoicePending");RejectUnchanged(sim,host,other,"KnockoutChoicePending");
                    var response=Tac(sim,CommandKind.ResolveKnockout,attack.Id,choice:choose);
                    foreach(var current in new[]{sim,restored}) {AssertNativeInitialAssessmentV1(current,response,host);AssertNativeInitialAssessmentV1(current,response,host);WorldCommit(current,response);}
                    var bytes=Bytes(sim);var after=sim.Capture();
                    Require(!after.MeleeAttacks.Single().Pending&&WorldLedger(sim).ActionSpent&&after.RuleClock==pending.RuleClock
                        &&bytes.SequenceEqual(Bytes(restored))&&(!choose||after.Lives.Single(x=>x.ActorId==attack.TargetId).Stable),
                        "Knockout choice changed paid Action, time or restored outcome.");
                    Require(sim.AssessCommandFactsV1(host,response,after.Revision).Status==NativeAssessmentStatusV1.AlreadyCommitted
                        &&sim.Execute(host,response).Outcome==Outcome.Duplicate&&bytes.SequenceEqual(Bytes(sim)),"Knockout retry settled twice.");
                }
            });
            cases.Add("int05_reaction_outside_and_missing_choice_priority",()=> {
                var host=TestOnlySharedWorldPolicy.Host();var outside=World(ConnectedPolicy());var active=ConnectedArena();
                foreach(var kind in new[]{CommandKind.RespondOpportunityAttack,CommandKind.RespondPress,CommandKind.ResolveKnockout}) {
                    var command=new Command("reaction.outside."+kind,TestOnlyPolicy.ActorId,outside.Capture().Revision,kind,
                        combat:new CombatRequest("world.unstarted-turn"));
                    AssertNativeInitialAssessmentV1(outside,command,host,"SharedCombatHandoffNotImplemented");RejectUnchanged(outside,host,command,"SharedCombatHandoffNotImplemented");
                    command=Tac(active,kind);string code=kind==CommandKind.ResolveKnockout?"NoPendingKnockout":"NoPendingMovementChoice";
                    AssertNativeInitialAssessmentV1(active,command,host,code);RejectUnchanged(active,host,command,code);
                }
            });
            cases.Add("int05_formation_pending_read_restore_shift_and_retry",()=> {
                var policy=DefensiveFormationPolicy();var sim=World(policy);var host=TestOnlySharedWorldPolicy.Host();
                AdvanceSoldierToDefensiveFormation(sim);BeginEncounter(sim);
                var activation=ActivateFormation(sim,new[]{TestOnlyPolicy.ActorId},"assessment.formation");
                var beforeActivation=sim.Capture();WorldCommit(sim,activation);var pending=sim.Capture();
                Require(beforeActivation.BonusActions.Single(x=>x.ActorId==TestOnlyPolicy.ActorId).Available
                    &&!pending.BonusActions.Single(x=>x.ActorId==TestOnlyPolicy.ActorId).Available
                    &&pending.DefensiveFormations.Single().Shifts.Single().Status==DefensiveFormationShiftStatus.AwaitingResponse,
                    "Formation did not spend its source Bonus Action and await the real recipient.");
                var wrongKind=new Command("formation.wrong-kind",TestOnlyPolicy.ActorId,pending.Revision,CommandKind.RespondCommandStep,
                    combat:new CombatRequest(pending.Encounter.CurrentTurnId));
                AssertNativeInitialAssessmentV1(sim,wrongKind,host,"DefensiveFormationChoicePending");RejectUnchanged(sim,host,wrongKind,"DefensiveFormationChoicePending");
                var wrongActor=new Command("formation.wrong-actor",TestOnlyPolicy.CompanionId,pending.Revision,CommandKind.RespondDefensiveFormation,
                    activation.Id,combat:new CombatRequest(pending.Encounter.CurrentTurnId));
                AssertNativeInitialAssessmentV1(sim,wrongActor,host,"WrongDefensiveFormationController");RejectUnchanged(sim,host,wrongActor,"WrongDefensiveFormationController");
                var invalidDecline=new Command("formation.bad-decline",TestOnlyPolicy.ActorId,pending.Revision,CommandKind.RespondDefensiveFormation,
                    activation.Id,x:1,combat:new CombatRequest(pending.Encounter.CurrentTurnId));
                AssertNativeInitialAssessmentV1(sim,invalidDecline,host,"InvalidDefensiveFormationResponse");RejectUnchanged(sim,host,invalidDecline,"InvalidDefensiveFormationResponse");
                var choice=sim.DiscoverCommands(host,TestOnlyPolicy.ActorId).First(x=>x.Command.Kind==CommandKind.RespondDefensiveFormation
                    &&x.Command.Combat.Choice&&x.Query.Admissible).Command;
                string path=Path.Combine(directory,"formation-assessment-pending.ddsave");var store=new FileSaveStore();store.Save(path,pending);
                var restored=new Simulation(policy,store.Load(path),ExecutionProfile.Laboratory);
                foreach(var current in new[]{sim,restored}) {
                    AssertNativeInitialAssessmentV1(current,choice,host);AssertNativeInitialAssessmentV1(current,choice,host);WorldCommit(current,choice);
                }
                var after=sim.Capture();var bytes=Bytes(sim);
                Require(after.DefensiveFormations.Single().Shifts.Single().Status==DefensiveFormationShiftStatus.Moved
                    &&after.Actors.Single(x=>x.Id==TestOnlyPolicy.ActorId).X==choice.X&&after.Actors.Single(x=>x.Id==TestOnlyPolicy.ActorId).Y==choice.Y
                    &&after.WorldIntervals.Single(x=>x.ActorId==TestOnlyPolicy.ActorId).MovementSpent==pending.WorldIntervals.Single(x=>x.ActorId==TestOnlyPolicy.ActorId).MovementSpent
                    &&after.RandomState==pending.RandomState&&after.RuleClock==pending.RuleClock&&bytes.SequenceEqual(Bytes(restored)),
                    "Assessed formation shift changed normal movement cost, RNG, time or replay identity.");
                Require(sim.AssessCommandFactsV1(host,choice,after.Revision).Status==NativeAssessmentStatusV1.AlreadyCommitted
                    &&sim.Execute(host,choice).Outcome==Outcome.Duplicate&&bytes.SequenceEqual(Bytes(sim)),"Formation response retry moved twice.");
            });
            cases.Add("int05_formation_outer_and_missing_choice_native_priority",()=> {
                var host=TestOnlySharedWorldPolicy.Host();
                foreach(var policy in new[]{new TestOnlySharedWorldPolicy(),DefensiveFormationPolicy()}) {
                    var sim=World(policy);
                    foreach(var kind in new[]{CommandKind.OfferCommandStep,CommandKind.RespondCommandStep,
                        CommandKind.ActivateDefensiveFormation,CommandKind.RespondDefensiveFormation}) {
                        var command=new Command("formation.outside."+kind,TestOnlyPolicy.ActorId,sim.Capture().Revision,kind,
                            combat:kind!=CommandKind.ActivateDefensiveFormation?new CombatRequest("world.unstarted-turn"):null,
                            defensiveFormation:kind==CommandKind.ActivateDefensiveFormation
                                ?new DefensiveFormationRequest("world.unstarted-turn",new[]{TestOnlyPolicy.ActorId}):null);
                        string code=kind==CommandKind.OfferCommandStep||kind==CommandKind.RespondCommandStep
                            ?"CommandStepRequiresEncounter":"DefensiveFormationRequiresEncounter";
                        AssertNativeInitialAssessmentV1(sim,command,host,code);RejectUnchanged(sim,host,command,code);
                    }
                }
                var active=World(DefensiveFormationPolicy());BeginEncounter(active);
                foreach(var kind in new[]{CommandKind.RespondCommandStep,CommandKind.RespondDefensiveFormation}) {
                    var command=new Command("formation.missing."+kind,TestOnlyPolicy.ActorId,active.Capture().Revision,kind,
                        combat:new CombatRequest("wrong.but.valid-turn"));
                    string code=kind==CommandKind.RespondCommandStep?"NoPendingCommandStepChoice":"NoPendingDefensiveFormationChoice";
                    AssertNativeInitialAssessmentV1(active,command,host,code);RejectUnchanged(active,host,command,code);
                }
            });

            cases.Add("int05_public_tactical_step_reads_restore_and_retry_without_motion",()=> {
                var session=ConnectedExpeditionSession.Start();const string hero=ConnectedExpeditionSession.Hero;
                for(int i=0;i<3;i++) {
                    var r=CastingSimulation(session).Capture().Revision;
                    Require(session.Submit(ExpeditionSeat.Player,new Command("step-approach-"+i,hero,r,CommandKind.BeginWorldStep,"walk",x:1)).Response==ExpeditionResponse.Committed,"Step approach failed.");
                    if(i<2)Require(session.SubmitSessionCommand(new Command("step-time-"+i,hero,r+1,CommandKind.AdvanceClock,x:2,y:1)).Response==ExpeditionResponse.Committed,"Step travel failed.");
                }
                const ExpeditionSeat seat=ExpeditionSeat.FirstOpponent;var state=CastingSimulation(session).Capture();
                string actor=state.Encounter.CurrentActor,turn=state.Encounter.CurrentTurnId;
                Require(session.Submit(seat,new Command("step-stance",actor,state.Revision,CommandKind.SelectCombatStance,
                    combat:new CombatRequest(turn,stance:(int)CombatStance.Aggressive))).Response==ExpeditionResponse.Committed,"Step stance failed.");
                state=CastingSimulation(session).Capture();var step=new Command("step-move",actor,state.Revision,CommandKind.TacticalStep,turn,x:3);
                string path=Path.Combine(directory,"tactical-assessment-before-step.ddsave");session.Save(path);
                var restored=ConnectedExpeditionSession.Start();restored.Restore(path);
                foreach(var current in new[]{session,restored}) {
                    var sim=CastingSimulation(current);var before=Bytes(sim);
                    for(int i=0;i<3;i++) {
                        var read=current.AssessCommandV1(seat,step,state.Revision);
                        Require(read.Admissible&&read.InitialEligibility==true&&read.CommitFeasibility==null
                            &&before.SequenceEqual(Bytes(sim)),"Tactical assessment moved, paid, rolled or changed eligibility.");
                    }
                    Require(current.Submit(seat,step).Response==ExpeditionResponse.Committed,"Assessed tactical step failed.");
                }
                var after=CastingSimulation(session).Capture();var bytes=Bytes(CastingSimulation(session));
                Require(after.Actors.Single(x=>x.Id==actor).X==3&&after.RandomState==state.RandomState&&after.RuleClock==state.RuleClock
                    &&!after.WorldIntervals.Single(x=>x.ActorId==actor).ActionSpent&&after.TacticalMoves.Length==state.TacticalMoves.Length+1
                    &&bytes.SequenceEqual(Bytes(CastingSimulation(restored))),"Tactical movement changed Action/time/RNG or replay identity.");
                Require(session.AssessCommandV1(seat,step,after.Revision).Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted
                    &&session.Submit(seat,step).Response==ExpeditionResponse.Duplicate&&bytes.SequenceEqual(Bytes(CastingSimulation(session))),"Tactical retry moved twice.");
            });
            cases.Add("int05_tactical_declaration_outer_order_and_pending_step_denials",()=> {
                var host=TestOnlySharedWorldPolicy.Host();
                foreach(var policy in new[]{new TestOnlySharedWorldPolicy(),ConnectedPolicy()}) {
                    var sim=World(policy);
                    foreach(var kind in new[]{CommandKind.TacticalStep,CommandKind.TacticalRepositionStep,CommandKind.ActivateTacticalReposition,
                        CommandKind.Ready,CommandKind.DesignateOverwatch,CommandKind.CurePeriodicRider}) {
                        var command=new Command("declaration-outside-"+kind,TestOnlyPolicy.ActorId,sim.Capture().Revision,kind,
                            combat:kind==CommandKind.Ready?new CombatRequest("world.unstarted-turn"):null);
                        string code=kind==CommandKind.CurePeriodicRider?"MedicineRequiresTacticalAction"
                            :kind==CommandKind.Ready?"SharedCombatHandoffNotImplemented":"SharedCommandNotImplemented";
                        AssertNativeInitialAssessmentV1(sim,command,host,code);RejectUnchanged(sim,host,command,code);
                    }
                }
                var active=ConnectedArena();var occupied=Tac(active,CommandKind.TacticalStep,x:4);
                AssertNativeInitialAssessmentV1(active,occupied,host,"OccupiedTacticalStep");RejectUnchanged(active,host,occupied,"OccupiedTacticalStep");
                WorldCommit(active,Tac(active,CommandKind.TacticalStep,x:2));
                Require(TestOnlyClubAttackPolicy.PendingMove(active.Capture())!=null,"Departure did not create its genuine pending opportunity.");
                var next=Tac(active,CommandKind.TacticalStep,x:1);
                AssertNativeInitialAssessmentV1(active,next,host,"OpportunityChoicePending");RejectUnchanged(active,host,next,"OpportunityChoicePending");
            });

            cases.Add("int05_ranged_native_read_conserves_ammunition_and_saved_continuation",()=> {
                var policy=RangedPolicy(SeedForNatural(20));var sim=World(policy);var host=TestOnlySharedWorldPolicy.Host();
                BeginEncounter(sim);
                var empty=RangedCommand(sim,CommandKind.AttackRepeatingCrossbow,AdditionalTacticalActor.Id);
                AssertNativeInitialAssessmentV1(sim,empty,host,"NoAmmunition");RejectUnchanged(sim,host,empty,"NoAmmunition");
                var over=RangedCommand(sim,CommandKind.ReloadRepeatingCrossbow,amount:6);
                AssertNativeInitialAssessmentV1(sim,over,host,"ReloadExceedsMagazineCapacity");RejectUnchanged(sim,host,over,"ReloadExceedsMagazineCapacity");
                var beforeReload=sim.Capture();WorldCommit(sim,RangedCommand(sim,CommandKind.ReloadRepeatingCrossbow,amount:5));
                var loaded=sim.Capture();Require(loaded.RandomState==beforeReload.RandomState
                    &&loaded.RepeatingCrossbows.Single().LoadedBoltLots.Count==5&&loaded.AmmunitionLots.Single().AvailableQuantity==15,
                    "Reload did not conserve ammunition without RNG.");
                WorldCommit(sim,Tac(sim,CommandKind.SelectCombatStance,stance:(int)CombatStance.Aggressive));
                WorldCommit(sim,Tac(sim,CommandKind.EndRegularTurn));
                WorldCommit(sim,Tac(sim,CommandKind.SelectCombatStance,actor:AdditionalTacticalActor.Id,stance:(int)CombatStance.Guarded));
                WorldCommit(sim,Tac(sim,CommandKind.EndRegularTurn,actor:AdditionalTacticalActor.Id));
                WorldCommit(sim,Tac(sim,CommandKind.SelectCombatStance,stance:(int)CombatStance.Aggressive));
                var attack=RangedCommand(sim,CommandKind.AttackRepeatingCrossbow,AdditionalTacticalActor.Id);var before=sim.Capture();
                var path=Path.Combine(directory,"ranged-assessment-before-shot.ddsave");var store=new FileSaveStore();store.Save(path,before);
                var restored=new Simulation(policy,store.Load(path),ExecutionProfile.Laboratory);
                foreach(var current in new[]{sim,restored}) {
                    AssertNativeInitialAssessmentV1(current,attack,host);AssertNativeInitialAssessmentV1(current,attack,host);
                    WorldCommit(current,attack);
                }
                var after=sim.Capture();var bytes=Bytes(sim);
                Require(after.RandomState!=before.RandomState&&after.RepeatingCrossbows.Single().LoadedBoltLots.Count==4
                    &&after.AmmunitionLots.Single().AvailableQuantity==15&&after.WorldIntervals.Single(x=>x.ActorId==TestOnlyPolicy.ActorId).ActionSpent
                    &&after.RangedAttacks.Single().Attack.Critical&&bytes.SequenceEqual(Bytes(restored)),"Ranged assessed continuation lost RNG, cost or replay identity.");
                var retry=sim.AssessCommandFactsV1(host,attack,after.Revision);
                Require(retry.Status==NativeAssessmentStatusV1.AlreadyCommitted&&sim.Execute(host,attack).Outcome==Outcome.Duplicate
                    &&bytes.SequenceEqual(Bytes(sim)),"Ranged retry paid or rolled again.");
                var spent=RangedCommand(sim,CommandKind.ReloadRepeatingCrossbow,amount:1);
                AssertNativeInitialAssessmentV1(sim,spent,host,"ActionAlreadySpent");RejectUnchanged(sim,host,spent,"ActionAlreadySpent");
            });
            cases.Add("int05_ranged_native_outside_encounter_matches_specific_dispatch",()=> {
                foreach(bool ranged in new[]{false,true}) {
                    var policy=ranged?RangedPolicy():new TestOnlySharedWorldPolicy();var sim=World(policy);var host=TestOnlySharedWorldPolicy.Host();
                    foreach(var kind in new[]{CommandKind.AttackRepeatingCrossbow,CommandKind.ReloadRepeatingCrossbow,
                        CommandKind.WarningShot,CommandKind.CoveringFire,CommandKind.SuppressionFire,CommandKind.TacticalAssessment}) {
                        var command=new Command("ranged-outside-"+kind,TestOnlyPolicy.ActorId,sim.Capture().Revision,kind,
                            combat:kind==CommandKind.TacticalAssessment?new CombatRequest("world.unstarted-turn"):null,
                            suppressionFire:kind==CommandKind.SuppressionFire?new SuppressionFireRequest("world.unstarted-turn",
                                RepeatingCrossbowFixture.WeaponId,new[]{AdditionalTacticalActor.Id}):null,
                            ranged:kind!=CommandKind.TacticalAssessment&&kind!=CommandKind.SuppressionFire
                                ?new RangedRequest("world.unstarted-turn",RepeatingCrossbowFixture.WeaponId,"",0):null);
                        string code=kind==CommandKind.TacticalAssessment?"TacticalAssessmentRequiresEncounter"
                            :ranged?"RangedCombatRequiresEncounter":"RangedCommandNotImplemented";
                        AssertNativeInitialAssessmentV1(sim,command,host,code);RejectUnchanged(sim,host,command,code);
                    }
                }
            });

            cases.Add("int05_ranged_native_hidden_geometry_denials_preserve_state",()=> {
                var host=TestOnlySharedWorldPolicy.Host();
                foreach(var item in new[]{
                    new{Fixture=new RepeatingCrossbowFixture(targetLocationKnown:false),Code="RangedAttackUnknownTargetLocation"},
                    new{Fixture=new RepeatingCrossbowFixture(lineOfFireClear:false),Code="RangedAttackBlockedLineOfFire"},
                    new{Fixture=new RepeatingCrossbowFixture(targetCover:CombatCover.Total),Code="RangedAttackTotalCover"}}) {
                    var sim=World(RangedPolicy(fixture:item.Fixture));PrepareRangedActorTurn(sim);
                    var attack=RangedCommand(sim,CommandKind.AttackRepeatingCrossbow,AdditionalTacticalActor.Id);
                    AssertNativeInitialAssessmentV1(sim,attack,host,item.Code);RejectUnchanged(sim,host,attack,item.Code);
                }
            });

            cases.Add("int05_public_melee_attack_preserves_rng_restore_and_retry",()=> {
                var session=ConnectedExpeditionSession.Start();const string hero=ConnectedExpeditionSession.Hero;
                for(int i=0;i<3;i++) {
                    var r=CastingSimulation(session).Capture().Revision;
                    Require(session.Submit(ExpeditionSeat.Player,new Command("melee-approach-"+i,hero,r,CommandKind.BeginWorldStep,"walk",x:1)).Response==ExpeditionResponse.Committed,"Melee approach failed.");
                    if(i<2)Require(session.SubmitSessionCommand(new Command("melee-time-"+i,hero,r+1,CommandKind.AdvanceClock,x:2,y:1)).Response==ExpeditionResponse.Committed,"Melee travel failed.");
                }
                const ExpeditionSeat seat=ExpeditionSeat.FirstOpponent;
                var state=CastingSimulation(session).Capture();string actor=state.Encounter.CurrentActor,turn=state.Encounter.CurrentTurnId;
                Require(session.Submit(seat,new Command("melee-stance",actor,state.Revision,CommandKind.SelectCombatStance,
                    combat:new CombatRequest(turn,stance:(int)CombatStance.Aggressive))).Response==ExpeditionResponse.Committed,"Melee stance failed.");
                Require(session.Submit(seat,new Command("melee-step",actor,CastingSimulation(session).Capture().Revision,
                    CommandKind.TacticalStep,turn,x:3)).Response==ExpeditionResponse.Committed,"Melee approach step failed.");
                state=CastingSimulation(session).Capture();var attack=new Command("melee-attack",actor,state.Revision,CommandKind.AttackClub,hero,
                    combat:new CombatRequest(turn,AdditionalTacticalActor.ClubId));
                string path=Path.Combine(directory,"public-melee-before-attack.ddsave");session.Save(path);
                var restored=ConnectedExpeditionSession.Start();restored.Restore(path);
                foreach(var current in new[]{session,restored}) {
                    var sim=CastingSimulation(current);var before=Bytes(sim);
                    for(int i=0;i<3;i++) {
                        var read=current.AssessCommandV1(seat,attack,state.Revision);
                        Require(read.Admissible&&read.InitialEligibility==true&&read.CommitFeasibility==null
                            &&before.SequenceEqual(Bytes(sim)),"Melee assessment rolled, paid or changed admission.");
                    }
                    Require(current.Submit(seat,attack).Response==ExpeditionResponse.Committed,"Assessed melee attack failed.");
                }
                var after=CastingSimulation(session).Capture();var bytes=Bytes(CastingSimulation(session));
                Require(after.MeleeAttacks.Length==state.MeleeAttacks.Length+1&&after.RandomState!=state.RandomState
                    &&after.WorldIntervals.Single(x=>x.ActorId==actor).ActionSpent
                    &&bytes.SequenceEqual(Bytes(CastingSimulation(restored))),"Actual attack lost payment, RNG or deterministic continuation.");
                Require(session.AssessCommandV1(seat,attack,after.Revision).Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted
                    &&session.Submit(seat,attack).Response==ExpeditionResponse.Duplicate&&bytes.SequenceEqual(Bytes(CastingSimulation(session))),"Melee retry rolled or paid twice.");
            });

            cases.Add("int05_melee_native_source_payload_order_and_unarmed",()=> {
                var sim=ConnectedArena();var host=TestOnlySharedWorldPolicy.Host();string actor=TestOnlyPolicy.ActorId,target=AdditionalTacticalActor.Id;
                void Deny(Command c,string code) {AssertNativeInitialAssessmentV1(sim,c,host,code);RejectUnchanged(sim,host,c,code);}
                Deny(Tac(sim,CommandKind.AttackClub,TestOnlyPolicy.CompanionId,weapon:"missing"),"TargetOutsideEncounter");
                Deny(Tac(sim,CommandKind.AttackClub,target,weapon:"missing"),"ClubNotHeld");
                Deny(Tac(sim,CommandKind.AttackUnarmed,target,weapon:TestOnlyClubAttackPolicy.ActorClub),"InvalidUnarmedRequest");
                var state=sim.Capture();var unsupported=new Command("melee-no-creature-source",actor,state.Revision,CommandKind.AttackCreatureFeature,target,
                    combat:new CombatRequest(state.Encounter.CurrentTurnId,featureId:FerryWraithProfile.Feature));
                var beforeSource=Bytes(sim);var sourceRead=sim.AssessCommandFactsV1(host,unsupported,state.Revision);
                Require(sourceRead.Status==NativeAssessmentStatusV1.Rejected && sourceRead.InitialEligibility==null
                    &&sourceRead.CommitFeasibility==null && sourceRead.Constraint?.NativeCode=="CreatureAttackSourceUnavailable"
                    &&sourceRead.Constraint.SourcePath=="engine/com.decennium.foundation/Runtime/Core/Simulation.cs"
                    &&sourceRead.Constraint.SourceLine==1325 && sourceRead.ProhibitedCallAttempts.All(x=>x==0)
                    &&beforeSource.SequenceEqual(Bytes(sim)),"Core source rejection reached gameplay eligibility or changed state.");
                RejectUnchanged(sim,host,unsupported,"CreatureAttackSourceUnavailable");
                WorldCommit(sim,Tac(sim,CommandKind.AttackUnarmed,target));
                Require(sim.Capture().MeleeAttacks.Last().WeaponId==CombatProfileIds.OrdinaryUnarmed&&WorldLedger(sim).ActionSpent,"Unarmed attack did not use its actual source and action.");
                Deny(Tac(sim,CommandKind.AttackClub,target,weapon:"missing"),"ActionAlreadySpent");
            });

            cases.Add("int05_public_ferry_claw_initial_read_and_saved_attack",()=> {
                var session=RunFerryAdmission(directory);const string hero=FerryWraithProfile.Hero,creature=FerryWraithProfile.Actor;
                var state=ShortRestCapture(session);
                BishopCommit(session,new Command("melee-ferry-guard",hero,state.Revision,CommandKind.SelectCombatStance,
                    combat:new CombatRequest(state.Encounter.CurrentTurnId,stance:(int)CombatStance.Guarded)));
                state=ShortRestCapture(session);BishopCommit(session,new Command("melee-ferry-end",hero,state.Revision,CommandKind.EndRegularTurn,state.Encounter.CurrentTurnId));
                Command attack=null;bool checkedStance=false;
                for(int i=0;i<16&&session.View(ExpeditionSeat.Player).NextSeat==ExpeditionTurnSeat.FerryOpponent;i++) {
                    var turn=ShortRestCapture(session);
                    if(!checkedStance&&!turn.Stances.Any(x=>x.TurnOrdinal==turn.Encounter.TurnOrdinal&&EncounterHistory.InCurrent(turn,x.Revision))) {
                        AssertFerryClawDenialV1(session,232,ExpeditionConstraintCodeV1.PrerequisiteRequired);
                        string unselectedPath=Path.Combine(directory,"public-ferry-claw-no-stance.ddsave");session.Save(unselectedPath);
                        var unselected=NewFerryExpedition();unselected.Restore(unselectedPath);
                        AssertFerryClawDenialV1(unselected,232,ExpeditionConstraintCodeV1.PrerequisiteRequired);
                        Require(Bytes(CastingSimulation(unselected)).SequenceEqual(Bytes(CastingSimulation(session))),"Restored Claw stance denial changed state.");
                        checkedStance=true;
                    }
                    attack=session.DiscoverCastingCommands(ExpeditionSeat.FerryOpponent,creature)
                        .FirstOrDefault(x=>x.Command.Kind==CommandKind.AttackCreatureFeature&&x.Query.Admissible)?.Command;
                    if(attack!=null)break;
                    Require(session.AdvanceAutomaticDefender().Response==ExpeditionResponse.Committed,"Real Ferry approach failed before Claw.");
                }
                Require(attack!=null&&checkedStance,"No genuine regular Claw and pre-stance denial reached by existing controller.");
                state=ShortRestCapture(session);string path=Path.Combine(directory,"public-ferry-before-claw.ddsave");session.Save(path);
                var restored=NewFerryExpedition();restored.Restore(path);
                foreach(var current in new[]{session,restored}) {
                    var sim=CastingSimulation(current);var before=Bytes(sim);
                    AssertNativeInitialAssessmentV1(sim,attack,FerryWraithController.CreatureAuthority());
                    var read=current.AssessCommandV1(ExpeditionSeat.FerryOpponent,attack,state.Revision);
                    Require(read.Admissible&&read.InitialEligibility==true&&read.CommitFeasibility==null&&before.SequenceEqual(Bytes(sim)),"Claw read changed source, outcome or state.");
                    Require(current.Submit(ExpeditionSeat.FerryOpponent,attack).Response==ExpeditionResponse.Committed,"Assessed Claw failed.");
                }
                var after=ShortRestCapture(session);
                Require(after.MeleeAttacks.Length==state.MeleeAttacks.Length+1&&after.MeleeAttacks.Last().WeaponId==FerryWraithProfile.Feature
                    &&after.RandomState!=state.RandomState&&after.WorldIntervals.Single(x=>x.ActorId==creature).ActionSpent
                    &&Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(restored))),"Genuine source Claw diverged after restore.");
                AssertFerryClawDenialV1(session,226,ExpeditionConstraintCodeV1.AllowanceUnavailable);
                string spentPath=Path.Combine(directory,"public-ferry-claw-action-spent.ddsave");session.Save(spentPath);restored.Restore(spentPath);
                AssertFerryClawDenialV1(restored,226,ExpeditionConstraintCodeV1.AllowanceUnavailable);
                Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(restored))),"Restored Claw action denial changed state.");
            });

            cases.Add("int05_public_stance_end_restore_and_authorized_retry",()=> {
                var session=ConnectedExpeditionSession.Start();const string hero=ConnectedExpeditionSession.Hero;
                for(int i=0;i<3;i++) {
                    var revision=CastingSimulation(session).Capture().Revision;
                    Require(session.Submit(ExpeditionSeat.Player,new Command("basic-approach-"+i,hero,revision,
                        CommandKind.BeginWorldStep,"walk",x:1)).Response==ExpeditionResponse.Committed,"Public approach failed.");
                    if(i<2)Require(session.SubmitSessionCommand(new Command("basic-time-"+i,hero,revision+1,
                        CommandKind.AdvanceClock,x:2,y:1)).Response==ExpeditionResponse.Committed,"Public travel time failed.");
                }
                var state=CastingSimulation(session).Capture();const ExpeditionSeat seat=ExpeditionSeat.FirstOpponent;
                Require(state.InventoryCombat && state.Encounter.CurrentActor==ConnectedExpeditionSession.FirstOpponent,"Expected actual opponent turn.");
                void Commit(ConnectedExpeditionSession target,Command command) {
                    var sim=CastingSimulation(target);var before=Bytes(sim);
                    for(int i=0;i<2;i++) {
                        var read=target.AssessCommandV1(seat,command,sim.Capture().Revision);
                        Require(read.Admissible && read.InitialEligibility==true && read.CommitFeasibility==null
                            && before.SequenceEqual(Bytes(sim)),"Public basic tactical read changed state or admission.");
                    }
                    Require(target.Submit(seat,command).Response==ExpeditionResponse.Committed,"Assessed public tactical command failed.");
                }
                var stance=new Command("basic-public-stance",state.Encounter.CurrentActor,state.Revision,CommandKind.SelectCombatStance,
                    combat:new CombatRequest(state.Encounter.CurrentTurnId,stance:(int)CombatStance.Guarded));
                Commit(session,stance);
                string path=Path.Combine(directory,"public-basic-tactical.ddsave");session.Save(path);
                var restored=ConnectedExpeditionSession.Start();restored.Restore(path);
                state=CastingSimulation(session).Capture();var end=new Command("basic-public-end",state.Encounter.CurrentActor,
                    state.Revision,CommandKind.EndRegularTurn,state.Encounter.CurrentTurnId);
                Commit(session,end);Commit(restored,end);
                var beforeRetry=Bytes(CastingSimulation(session));
                Require(beforeRetry.SequenceEqual(Bytes(CastingSimulation(restored))),"Public end continuation diverged after save/restore.");
                var retry=session.AssessCommandV1(seat,stance,CastingSimulation(session).Capture().Revision);
                Require(retry.Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted && retry.InitialEligibility==null
                    && session.Submit(seat,stance).Response==ExpeditionResponse.Duplicate
                    && beforeRetry.SequenceEqual(Bytes(CastingSimulation(session))),"Historical stance retry re-evaluated the new turn.");
                session.SetSeatEnabled(seat,false);
                Require(!session.AssessCommandV1(seat,stance,CastingSimulation(session).Capture().Revision).Admissible
                    && session.Submit(seat,stance).Response==ExpeditionResponse.NotAuthorized
                    && beforeRetry.SequenceEqual(Bytes(CastingSimulation(session))),"Historical stance bypassed current authority.");
            });

            cases.Add("int05_basic_tactical_initial_order_costs_and_restore",()=> {
                var policy=ConnectedPolicy().EnableDodgeAction();var simulation=ConnectedArena(policy);
                var host=TestOnlySharedWorldPolicy.Host();
                void Denied(Command c,string code) {
                    AssertNativeInitialAssessmentV1(simulation,c,host,code);RejectUnchanged(simulation,host,c,code);
                }
                Denied(Tac(simulation,CommandKind.SelectCombatStance,stance:(int)CombatStance.Mobile),"SharedMobileDistanceNotImplemented");
                Denied(Tac(simulation,CommandKind.SelectCombatStance,stance:(int)CombatStance.Guarded),"StanceAlreadySelected");
                Denied(Tac(simulation,CommandKind.EndFixedEncounter),"ConflictNotResolved");
                Denied(Tac(simulation,CommandKind.EndRegularTurn,actor:TestOnlyPolicy.CompanionId),"WrongRegularTurn");
                Denied(Tac(simulation,CommandKind.EncounterDash,actor:TestOnlyPolicy.CompanionId),"ActorOutsideEncounter");
                Denied(Tac(simulation,CommandKind.StandFromProne),"ActorNotProne");
                var movement=WorldLedger(simulation).MovementSpent;
                WorldCommit(simulation,Tac(simulation,CommandKind.DropProne));
                Require(WorldLedger(simulation).MovementSpent==movement && !WorldLedger(simulation).ActionSpent,"Drop spent movement or action.");
                Denied(Tac(simulation,CommandKind.DropProne),"ActorAlreadyProne");
                WorldCommit(simulation,Tac(simulation,CommandKind.StandFromProne));
                Require(WorldLedger(simulation).MovementSpent==movement+new RuleQuantity(15) && !WorldLedger(simulation).ActionSpent,"Stand lost its current-speed movement cost.");
                WorldCommit(simulation,Tac(simulation,CommandKind.Disengage));
                Denied(Tac(simulation,CommandKind.EncounterDash),"ActionAlreadySpent");
                var saved=Bytes(simulation);var restored=new Simulation(policy,new SnapshotCodec().Decode(saved),ExecutionProfile.Laboratory);
                var end=Tac(simulation,CommandKind.EndRegularTurn);WorldCommit(simulation,end);WorldCommit(restored,end);
                Require(Bytes(simulation).SequenceEqual(Bytes(restored)),"Basic tactical save continuation diverged.");
                simulation=ConnectedArena(policy);var dash=Tac(simulation,CommandKind.EncounterDash);WorldCommit(simulation,dash);
                Require(WorldLedger(simulation).DashPaid && WorldLedger(simulation).ActionSpent,"Dash assessment replaced actual payment.");
                Denied(Tac(simulation,CommandKind.Disengage),"ActionAlreadySpent");
                var before=Bytes(simulation);var retry=simulation.AssessCommandFactsV1(host,dash,simulation.Capture().Revision);
                Require(retry.Status==NativeAssessmentStatusV1.AlreadyCommitted && simulation.Execute(host,dash).Outcome==Outcome.Duplicate
                    && before.SequenceEqual(Bytes(simulation)),"Dash retry paid again.");
            });

            cases.Add("int05_public_trap_setup_check_retrieval_restore_and_retry",()=> {
                var session=ConnectedExpeditionSession.StartWithFishingTrap();
                const string actor=ConnectedExpeditionSession.Companion;
                Snapshot State()=>CastingSimulation(session).Capture();
                Command Request(string id,FishingTrapInteraction operation)=>new Command(id,actor,State().Revision,
                    CommandKind.Interact,SharedFishingTrapFixture.TrapId,(int)operation,
                    inventory:operation==FishingTrapInteraction.Retrieve
                        ?new InventoryRequest(default,new SharedFishingTrapFixture().ReceiverIdentity,HandlingKind.Retrieve):null);
                void Commit(ConnectedExpeditionSession target,Command command) {
                    AssertPublicInteractionReadV1(target,command);
                    AssertInteractionCurrentV1(target,command);
                    Require(target.Submit(ExpeditionSeat.Player,command).Response==ExpeditionResponse.Committed,"Assessed trap operation failed: "+command.Id);
                    AssertInteractionCurrentV1(target,command);
                }
                void Advance(ConnectedExpeditionSession target,string id,int seconds) {
                    var state=CastingSimulation(target).Capture();
                    Require(target.SubmitSessionCommand(new Command(id,ConnectedExpeditionSession.Hero,state.Revision,
                        CommandKind.AdvanceClock,x:seconds,y:1)).Response==ExpeditionResponse.Committed,"Trap time failed: "+id);
                }
                Commit(session,Request("public-trap-set",FishingTrapInteraction.Set));
                var originalSet=CommandHistory.Read(State().Receipts.Single(x=>x.Id=="public-trap-set"));
                Advance(session,"public-trap-first-labor",120);
                Commit(session,Request("public-trap-pause",FishingTrapInteraction.Pause));
                Require(State().FishingTrapAttempts.Single().SetupLabor==new RuleTime(120),"Pause lost paid trap setup.");
                Commit(session,Request("public-trap-resume",FishingTrapInteraction.Resume));
                Advance(session,"public-trap-finish-setup",180);
                Advance(session,"public-trap-due-check",3000);
                var attempt=State().FishingTrapAttempts.Single();
                Require(attempt.CheckResolvedAt.HasValue,"Real trap check did not settle at its authored deadline.");
                var retrieve=Request("public-trap-retrieve",FishingTrapInteraction.Retrieve);Commit(session,retrieve);
                Advance(session,"public-trap-retrieval-labor",10);
                Commit(session,Request("public-trap-pause-retrieval",FishingTrapInteraction.PauseRetrieval));
                string path=Path.Combine(directory,"public-trap-retrieval-paused.ddsave");session.Save(path);
                var restored=ConnectedExpeditionSession.StartWithFishingTrap();restored.Restore(path);
                var resume=Request("public-trap-resume-retrieval",FishingTrapInteraction.ResumeRetrieval);
                Commit(session,resume);Commit(restored,resume);
                Advance(session,"public-trap-retrieval-finish",290);Advance(restored,"public-trap-retrieval-finish",290);
                Require(State().FishingTrapRetrievals.Single().Status==FishingTrapRetrievalStatus.Complete
                    && Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(restored))),"Actual trap retrieval diverged after restore.");
                AssertTrapExactHistoryV1(session,originalSet,retrieve);AssertTrapExactHistoryV1(restored,originalSet,retrieve);
                AssertTrapResumeHistoryV1(session,originalSet,"public-trap-resume");
                AssertTrapResumeHistoryV1(restored,originalSet,"public-trap-resume-retrieval");
                var before=Bytes(CastingSimulation(session));var retry=session.AssessCommandV1(ExpeditionSeat.Player,retrieve,State().Revision);
                Require(retry.Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted && retry.InitialEligibility==null
                    && session.Submit(ExpeditionSeat.Player,retrieve).Response==ExpeditionResponse.Duplicate
                    && before.SequenceEqual(Bytes(CastingSimulation(session))),"Retrieval retry restarted work or moved the catch twice.");
                session.Save(Path.Combine(directory,"public-trap-retrieval-completed.ddsave"));
                session=ConnectedExpeditionSession.StartWithFishingTrap();
                Commit(session,Request("public-cancel-set",FishingTrapInteraction.Set));
                Commit(session,Request("public-cancel",FishingTrapInteraction.Cancel));
                Require(State().FishingTrapAttempts.Single().Status==FishingTrapAttemptStatus.Cancelled
                    && State().FishingTrapAttempts.Single().BaitExposedAt==null,"Unexposed cancellation changed bait exposure.");
                session.Save(Path.Combine(directory,"public-trap-cancelled.ddsave"));
            });

            cases.Add("int05_other_native_interaction_remains_unqualified",()=> {
                var simulation=World();var before=Bytes(simulation);
                var command=IC(simulation,CommandKind.Interact,"unqualified.interaction");
                var result=simulation.AssessCommandFactsV1(TestOnlySharedWorldPolicy.Host(),command,simulation.Capture().Revision);
                Require(result.Status==NativeAssessmentStatusV1.VerificationUnavailable && result.InitialEligibility==null
                    && result.CommitFeasibility==null && result.Constraint==null
                    && result.ProhibitedCallAttempts.All(x=>x==0) && before.SequenceEqual(Bytes(simulation)),
                    "An unimplemented interaction assessment fabricated gameplay eligibility.");
            });

            cases.Add("int05_public_inventory_portions_preserve_quantity_restore_and_retry",()=> {
                var session=NewWorkControlExpedition();const string actor=ConnectedExpeditionSession.Hero;
                Snapshot State()=>CastingSimulation(session).Capture();
                Command Portion(string id,string target,RuleQuantity amount)=>new Command(id,actor,State().Revision,
                    CommandKind.PortionInventory,target,inventory:new InventoryRequest(amount));
                void Commit(ConnectedExpeditionSession target,Command command) {
                    var simulation=CastingSimulation(target);var before=Bytes(simulation);var state=simulation.Capture();
                    for(int i=0;i<2;i++) {
                        var read=target.AssessCommandV1(ExpeditionSeat.Player,command,state.Revision);
                        Require(read.Admissible && read.InitialEligibility==true && read.CommitFeasibility==null
                            && before.SequenceEqual(Bytes(simulation)),"Portion assessment failed for "+command.Id+": "+read.Disposition+"/"+read.Diagnostic?.Code);
                    }
                    Require(target.Submit(ExpeditionSeat.Player,command).Response==ExpeditionResponse.Committed
                        && simulation.Capture().RuleClock==state.RuleClock,"Portioning failed or charged time.");
                    AssertInventoryHistoryV1(target,command);
                }
                var food=Portion("public-food-portion",PortableKitFixture.Rations,new RuleQuantity(1,3));
                var originalFood=State().Work.Lots.Single(x=>x.Id==PortableKitFixture.Rations).Amount;
                Commit(session,food);
                var child=State().InventoryLots.Single(x=>x.ParentId==PortableKitFixture.Rations);
                Require(child.OwnerId==actor && child.CreatedAmount==new RuleQuantity(1,3)
                    && State().Work.Lots.Single(x=>x.Id==PortableKitFixture.Rations).Amount==originalFood-new RuleQuantity(1,3),
                    "Food portion changed title or failed exact conservation.");
                var enclosedWater=Portion("public-enclosed-water",PortableKitFixture.Water,new RuleQuantity(1,2));
                AssertNativeInventoryDenialV1(CastingSimulation(session),enclosedWater,"InventoryOutOfReach");
                var retrieve=new Command("public-water-ready",actor,State().Revision,CommandKind.HandlePortableEquipment,
                    PortableKitFixture.Skin,inventory:new InventoryRequest(new RuleQuantity(1),handling:HandlingKind.Retrieve));
                var beforeRetrieval=State().RuleClock;
                Require(session.AssessCommandV1(ExpeditionSeat.Player,retrieve,State().Revision).Admissible
                    && session.Submit(ExpeditionSeat.Player,retrieve).Response==ExpeditionResponse.Committed
                    && State().RuleClock==beforeRetrieval.AddSeconds(1),"Water preparation did not retrieve the actual skin at its paid cost.");
                string path=Path.Combine(directory,"public-inventory-portioned.ddsave");session.Save(path);
                var restored=NewWorkControlExpedition();restored.Restore(path);
                var water=Portion("public-water-portion",PortableKitFixture.Water,new RuleQuantity(1,2));
                var originalWater=State().Work.Lots.Single(x=>x.Id==PortableKitFixture.Water);
                Commit(session,water);Commit(restored,water);
                var liquid=State().InventoryLots.Single(x=>x.ParentId==PortableKitFixture.Water);
                Require(State().Work.Lots.Single(x=>x.Id==liquid.LotId).LocationId==originalWater.LocationId
                    && State().Work.Lots.Single(x=>x.Id==PortableKitFixture.Water).Amount==originalWater.Amount-new RuleQuantity(1,2)
                    && Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(restored))),
                    "Water portion moved its vessel, lost quantity or diverged after restore.");
                var before=Bytes(CastingSimulation(session));
                Require(session.AssessCommandV1(ExpeditionSeat.Player,food,State().Revision).Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted
                    && session.Submit(ExpeditionSeat.Player,food).Response==ExpeditionResponse.Duplicate
                    && before.SequenceEqual(Bytes(CastingSimulation(session))),"Portion retry duplicated a descendant.");
                var excessive=Portion("public-excessive-portion",PortableKitFixture.Rations,new RuleQuantity(100));
                Require(!session.AssessCommandV1(ExpeditionSeat.Player,excessive,State().Revision).Admissible
                    && session.Submit(ExpeditionSeat.Player,excessive).Response!=ExpeditionResponse.Committed
                    && before.SequenceEqual(Bytes(CastingSimulation(session))),"Unavailable portion mutated stock.");
            });

            cases.Add("int05_public_portable_access_custody_restore_and_retry",()=> {
                var session=NewWorkControlExpedition();
                Snapshot State()=>CastingSimulation(session).Capture();
                Command Request(string id,CommandKind kind,string target,HandlingKind handling=HandlingKind.Pickup,string destination="",string who=ConnectedExpeditionSession.Hero)
                    =>new Command(id,who,State().Revision,kind,target,inventory:kind==CommandKind.HandlePortableEquipment
                        ?new InventoryRequest(new RuleQuantity(1),destination,handling):null);
                void Commit(ConnectedExpeditionSession target,Command command) {
                    var sim=CastingSimulation(target);var before=Bytes(sim);var state=sim.Capture();
                    for(int i=0;i<2;i++) {
                        var read=target.AssessCommandV1(ExpeditionSeat.Player,command,state.Revision);
                        Require(read.Admissible && read.InitialEligibility==true && read.CommitFeasibility==null
                            && before.SequenceEqual(Bytes(sim)),"Portable assessment changed state or failed for "+command.Id+": "+read.Disposition+"/"+read.Diagnostic?.Code);
                    }
                    Require(target.Submit(ExpeditionSeat.Player,command).Response==ExpeditionResponse.Committed,"Assessed portable operation failed.");
                    Require(sim.Capture().RuleClock==state.RuleClock.AddSeconds(1),"Ordinary handling did not pay exactly one second.");
                    if(command.Kind==CommandKind.OpenPortableContainer||command.Kind==CommandKind.ClosePortableContainer)
                        AssertContainerHistoryV1(target,command);
                    if(command.Kind==CommandKind.HandlePortableEquipment||command.Kind==CommandKind.EquipPortableItem
                        ||command.Kind==CommandKind.RemovePortableItem)AssertPortableHistoryV1(target,command);
                }
                AssertPortableRationQuantityV1(session);
                Commit(session,Request("portable-close",CommandKind.ClosePortableContainer,PortableKitFixture.Pack));
                Commit(session,Request("portable-open",CommandKind.OpenPortableContainer,PortableKitFixture.Pack));
                var retrieve=Request("portable-retrieve",CommandKind.HandlePortableEquipment,PortableKitFixture.Tools,HandlingKind.Retrieve);
                Commit(session,retrieve);
                Require(State().PortableEquipment.Single(x=>x.Id==PortableKitFixture.Tools).ParentId=="","Retrieval did not change actual access.");
                string path=Path.Combine(directory,"public-portable-retrieved.ddsave");session.Save(path);
                var restored=NewWorkControlExpedition();restored.Restore(path);
                var stow=Request("portable-stow",CommandKind.HandlePortableEquipment,PortableKitFixture.Tools,HandlingKind.Stow,PortableKitFixture.Pack);
                var deniedBefore=Bytes(CastingSimulation(session));
                Require(session.AssessCommandV1(ExpeditionSeat.Player,stow,State().Revision).Diagnostic?.Code==ExpeditionConstraintCodeV1.InvalidRequest
                    && session.Submit(ExpeditionSeat.Player,stow).Response!=ExpeditionResponse.Committed
                    && deniedBefore.SequenceEqual(Bytes(CastingSimulation(session))),"Assessment widened the host's selected stow domain.");
                var drop=Request("portable-tool-drop",CommandKind.HandlePortableEquipment,PortableKitFixture.Tools,HandlingKind.Drop);
                Commit(session,drop);Commit(restored,drop);
                Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(restored))),"Physical custody diverged after restore.");
                var prior=ReadPortableFactsV1(session,retrieve);
                Require(OperatorFact(prior,"physical.portable.placementBefore").Value.Code=="Contained"
                    &&OperatorFact(prior,"physical.portable.placementAfter").Value.Code=="Carried"
                    &&OperatorFact(prior,"physical.portable.currentPlacement").Value.Code=="Ground"
                    &&OperatorFact(prior,"physical.portable.parentBeforeId").Value.Identity==PortableKitFixture.Pack
                    &&OperatorFact(prior,"physical.portable.parentAfterId").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                    &&OperatorFactSignature(prior)==OperatorFactSignature(ReadPortableFactsV1(restored,retrieve)),
                    "Older retrieval history was replaced by current placement or diverged on restore.");
                var beforeRetry=Bytes(CastingSimulation(session));var retry=session.AssessCommandV1(ExpeditionSeat.Player,retrieve,State().Revision);
                Require(retry.Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted && retry.InitialEligibility==null
                    && session.Submit(ExpeditionSeat.Player,retrieve).Response==ExpeditionResponse.Duplicate
                    && beforeRetry.SequenceEqual(Bytes(CastingSimulation(session))),"Retrieval retry moved the now-grounded tool or paid twice.");
                Commit(session,Request("portable-tool-pickup",CommandKind.HandlePortableEquipment,PortableKitFixture.Tools));
                const string companion=ConnectedExpeditionSession.Companion;
                Commit(session,Request("portable-focus-remove",CommandKind.RemovePortableItem,SpellCastingProfile.FocusId,who:companion));
                Commit(session,Request("portable-focus-drop",CommandKind.HandlePortableEquipment,SpellCastingProfile.FocusId,HandlingKind.Drop,who:companion));
                Commit(session,Request("portable-focus-pickup",CommandKind.HandlePortableEquipment,SpellCastingProfile.FocusId,who:companion));
                Commit(session,Request("portable-focus-equip",CommandKind.EquipPortableItem,SpellCastingProfile.FocusId,who:companion));
                Require(State().PortableEquipment.Single(x=>x.Id==SpellCastingProfile.FocusId).Placement==PortablePlacement.Worn
                    && State().PortableEquipment.Single(x=>x.Id==PortableKitFixture.Tools).Placement==PortablePlacement.Carried,
                    "Continued handling lost the worn focus or recovered tool.");
            });

            cases.Add("int05_portable_native_guards_and_source_paid_shield_doff",()=> {
                var sim=PortableWorld();var host=TestOnlySharedWorldPolicy.Host();
                void Denial(Simulation target,Command command,string expected) {
                    var before=Bytes(target);var read=target.AssessCommandFactsV1(host,command,target.Capture().Revision);
                    Require(!read.Admissible && read.Constraint?.NativeCode==expected
                        && read.ProhibitedCallAttempts.All(x=>x==0) && before.SequenceEqual(Bytes(target))
                        && target.Execute(host,command).Code==expected && before.SequenceEqual(Bytes(target)),"Portable guard/order/purity changed: "+expected);
                }
                Denial(sim,Portable(sim,CommandKind.HandlePortableEquipment,PortableKitFixture.Pack,handling:HandlingKind.Drop),"RemoveWornContainerFirst");
                PortableCommit(sim,Portable(sim,CommandKind.ClosePortableContainer,PortableKitFixture.Pack));
                Denial(sim,Portable(sim,CommandKind.HandlePortableEquipment,PortableKitFixture.Tools,handling:HandlingKind.Retrieve),"PortableItemOutOfReach");
                var policy=TacticalTechniquePolicy();var soldier=World(policy);
                string shield=soldier.Capture().InitialCharacterLoadouts.Single(x=>x.ActorId==TestOnlyPolicy.ActorId).ShieldId;
                Denial(soldier,Portable(soldier,CommandKind.DoffPortableShield,shield),"ShieldDoffRequiresTacticalCombat");
                BeginEncounter(soldier);var before=soldier.Capture();
                WorldCommit(soldier,Portable(soldier,CommandKind.DoffPortableShield,shield));
                var after=soldier.Capture();
                Require(after.RuleClock==before.RuleClock && WorldLedger(soldier).ActionSpent
                    && after.PortableEquipment.Single(x=>x.Id==shield).HeldHands==1
                    && after.RepeatingCrossbows.Single(x=>x.HeldBy==TestOnlyPolicy.ActorId).GripHands==1,
                    "Shield doff failed its source Action/one-hand grip transition.");
                string path=Path.Combine(directory,"portable-shield-doff.ddsave");new FileSaveStore().Save(path,after);
                var restored=new Simulation(TacticalTechniquePolicy(),new FileSaveStore().Load(path),ExecutionProfile.Laboratory);
                Require(Bytes(soldier).SequenceEqual(Bytes(restored)),"Paid shield removal failed replay-bound restore.");
            });

            cases.Add("int05_public_movement_partial_pause_restore_continue_retry",()=> {
                var session=NewWorkControlExpedition();const string actor=ConnectedExpeditionSession.Hero;
                Snapshot State()=>CastingSimulation(session).Capture();
                Command Movement(string id,CommandKind kind,string mode="",int dx=0,int dy=0)
                    =>new Command(id,actor,State().Revision,kind,mode,dx,dy);
                void Assess(ConnectedExpeditionSession target,Command command) {
                    var sim=CastingSimulation(target);var before=Bytes(sim);
                    for(int i=0;i<2;i++) {
                        var result=target.AssessCommandV1(ExpeditionSeat.Player,command,sim.Capture().Revision);
                        Require(result.Admissible && result.InitialEligibility==true && result.CommitFeasibility==null
                            && before.SequenceEqual(Bytes(sim)),"Movement assessment failed or changed state: "+result.Disposition+"/"+result.Diagnostic?.Code);
                    }
                }
                void Commit(ConnectedExpeditionSession target,Command command) {
                    Assess(target,command);
                    Require(target.Submit(ExpeditionSeat.Player,command).Response==ExpeditionResponse.Committed,"Assessed movement failed.");
                }
                void Advance(ConnectedExpeditionSession target,string id,int numerator,int denominator=1) {
                    var command=new Command(id,actor,CastingSimulation(target).Capture().Revision,CommandKind.AdvanceClock,x:numerator,y:denominator);
                    Require(target.SubmitSessionCommand(command).Response==ExpeditionResponse.Committed,"Movement clock failed.");
                }
                var origin=State().Actors.Single(x=>x.Id==actor);
                var start=Movement("movement-start",CommandKind.BeginWorldStep,"walk",1);Commit(session,start);
                Advance(session,"movement-partial",1,7);
                var edge=State().WorldTraversals.Single();
                Require(edge.DistanceFeet>default(RuleQuantity) && edge.DistanceFeet<new RuleQuantity(5),"Real clock did not leave a partial traversal.");
                Commit(session,Movement("movement-pause",CommandKind.SuspendWorldStep));
                Advance(session,"movement-paused-time",6);
                Require(State().WorldTraversals.Single().DistanceFeet==edge.DistanceFeet,"Suspended traversal accrued movement.");
                var resume=Movement("movement-resume",CommandKind.ResumeWorldStep);Assess(session,resume);
                string path=Path.Combine(directory,"public-movement-paused.ddsave");session.Save(path);
                var restored=NewWorkControlExpedition();restored.Restore(path);
                foreach(var target in new[]{session,restored}) {
                    Commit(target,resume);Advance(target,"movement-arrival",3);
                }
                Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(restored)))
                    && State().WorldTraversals.Length==0 && State().Actors.Single(x=>x.Id==actor).X==origin.X+1,
                    "Restored movement failed to reach the same position and state.");
                var before=Bytes(CastingSimulation(session));
                var retry=session.AssessCommandV1(ExpeditionSeat.Player,resume,State().Revision);
                Require(retry.Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted && retry.InitialEligibility==null
                    && session.Submit(ExpeditionSeat.Player,resume).Response==ExpeditionResponse.Duplicate
                    && before.SequenceEqual(Bytes(CastingSimulation(session))),"Resume retry repeated movement or required a still-open edge.");
                var run=Movement("movement-run-back",CommandKind.BeginWorldStep,"run",-1);Commit(session,run);
                Require(State().WorldIntervals.Single(x=>x.ActorId==actor).DashPaid,"Actual run did not pay its Dash.");
                Advance(session,"movement-run-arrival",3);
                Require(State().WorldTraversals.Length==0 && State().Actors.Single(x=>x.Id==actor).X==origin.X,
                    "Continue after restore could not return through actual paid running.");
            });

            cases.Add("int05_native_movement_guards_preserve_order_and_no_payment",()=> {
                var sim=World();var host=TestOnlySharedWorldPolicy.Host();
                void Denial(Command command,string expected) {
                    var before=Bytes(sim);var read=sim.AssessCommandFactsV1(host,command,sim.Capture().Revision);
                    Require(!read.Admissible && read.Constraint?.NativeCode==expected && read.CommitFeasibility==null
                        && read.ProhibitedCallAttempts.All(x=>x==0) && before.SequenceEqual(Bytes(sim)),
                        "Movement guard origin/purity disagreed: "+expected+" / "+read.Constraint?.NativeCode);
                    Require(sim.Execute(host,command).Code==expected && before.SequenceEqual(Bytes(sim)),"Movement execution disagreed with assessment.");
                }
                Denial(IC(sim,CommandKind.ResumeWorldStep),"NoPendingTraversal");
                Denial(IC(sim,CommandKind.BeginWorldStep,"run",x:9),"InvalidWorldStep");
                var start=IC(sim,CommandKind.BeginWorldStep,"run",x:1);
                AssertNativeInitialAssessmentV1(sim,start,host);
                Require(!WorldLedger(sim).DashPaid,"Read paid a Dash.");WorldCommit(sim,start);
                WorldAdvance(sim,1,7);
                Denial(IC(sim,CommandKind.BeginWorldStep,"walk",x:1),"TraversalAlreadyPending");
                Denial(IC(sim,CommandKind.ResumeWorldStep),"TraversalNotSuspended");
                WorldCommit(sim,IC(sim,CommandKind.SuspendWorldStep));
                Denial(IC(sim,CommandKind.SuspendWorldStep),"TraversalAlreadySuspended");
                var spent=WorldLedger(sim).MovementSpent;WorldCommit(sim,IC(sim,CommandKind.ResumeWorldStep));
                Require(WorldLedger(sim).MovementSpent==spent,"Resume or assessment reset paid movement.");
            });

            cases.Add("int05_reinforcement_movement_uses_early_owned_control",()=> {
                var policy=ReinforcementPolicy(terrain:TerrainCost.Severe);
                var sim=ReinforcementStaged(policy);EnterLater(sim);
                void Commit(Command command) {
                    AssertNativeInitialAssessmentV1(sim,command,LaterHost());LaterCommit(sim,command);
                }
                Commit(ReinforcementCommand(sim));
                Commit(ReinforcementCommand(sim,CommandKind.SuspendWorldStep));
                var before=sim.Capture();
                Require(before.InventoryCombat && !before.Encounter.Order.Contains(ReinforcingCompanion)
                    && before.Reinforcement.Pending,"Regression requires an owned approach outside the active tactical roster.");
                string path=Path.Combine(directory,"movement-reinforcement-paused.ddsave");
                new FileSaveStore().Save(path,before);
                var restored=new Simulation(ReinforcementPolicy(terrain:TerrainCost.Severe),new FileSaveStore().Load(path),ExecutionProfile.Laboratory);
                var resume=ReinforcementCommand(sim,CommandKind.ResumeWorldStep);
                AssertNativeInitialAssessmentV1(restored,resume,LaterHost());Commit(resume);LaterCommit(restored,resume);
                Require(Bytes(sim).SequenceEqual(Bytes(restored)),"Owned reinforcement continuation diverged after restore.");
                Commit(ReinforcementCommand(sim,CommandKind.CancelReinforcementApproach));
                var denied=ReinforcementCommand(sim,CommandKind.ResumeWorldStep);
                var unchanged=Bytes(sim);var result=sim.AssessCommandFactsV1(LaterHost(),denied,sim.Capture().Revision);
                Require(result.Constraint?.NativeCode=="ReinforcementApproachNotPending"
                    && sim.Execute(LaterHost(),denied).Code==result.Constraint.NativeCode
                    && unchanged.SequenceEqual(Bytes(sim)),"Cancelled owned approach fell through to generic tactical control.");
            });

            cases.Add("int05_movement_encounter_entry_capacity_guard_mechanical",()=> {
                // Detached adversarial capacity probe, not an authentic supported save or full gameplay path.
                var policy=ConnectedPolicy();var sim=World(policy);WorldStep(sim,1,0);WorldAdvance(sim,1);WorldStep(sim,1,0);WorldAdvance(sim,1);
                var state=sim.Capture();var schedule=state.WorldSchedule;
                state.WorldSchedule=new WorldScheduleRecord(schedule.Id,schedule.Origin,schedule.Order,int.MaxValue);
                var command=IC(sim,CommandKind.BeginWorldStep,"walk",x:1);
                var method=typeof(TestOnlySharedWorldPolicy).GetMethod("MovementBranchConstraintV1",BindingFlags.Instance|BindingFlags.NonPublic);
                var result=(NativeCommandConstraintV1)method.Invoke(policy,new object[]{state,command});
                Require(result?.NativeCode=="CombatCalendarCapacityReached" && result.SourceLine==265
                    && !state.InventoryCombat && state.Encounter==null && state.WorldTraversals.Length==0,
                    "Movement initial checks missed the pre-entry capacity rejection or entered combat.");
            });

            cases.Add("int05_public_intake_partial_consumption_interrupt_restore_retry",()=> {
                var session=NewWorkControlExpedition();string actor=ConnectedExpeditionSession.Hero;
                Snapshot State()=>CastingSimulation(session).Capture();
                Command Intake(string id,string lot,RuleQuantity amount)=>new Command(id,actor,State().Revision,
                    CommandKind.StartIntake,lot,inventory:new InventoryRequest(amount));
                void Assess(Command command) {
                    var before=Bytes(CastingSimulation(session));
                    var result=session.AssessCommandV1(ExpeditionSeat.Player,command,State().Revision);
                    Require(result.Admissible && result.InitialEligibility==true && result.CommitFeasibility==null
                        && before.SequenceEqual(Bytes(CastingSimulation(session))),"Public intake read failed or changed state: "+result.Disposition+"/"+result.Diagnostic?.Code);
                }
                void Submit(Command command) {
                    Assess(command);
                    Require(session.Submit(ExpeditionSeat.Player,command).Response==ExpeditionResponse.Committed,"Assessed intake command failed.");
                }
                void Advance(string id,int seconds) {
                    var command=new Command(id,actor,State().Revision,CommandKind.AdvanceClock,x:seconds,y:1);
                    Require(session.SubmitSessionCommand(command).Response==ExpeditionResponse.Committed,"Shared intake time failed.");
                }
                void Prepare(CommandKind kind,string target,InventoryRequest request) {
                    var command=new Command("intake-prepare-"+State().Revision,actor,State().Revision,kind,target,inventory:request);
                    Require(session.Submit(ExpeditionSeat.Player,command).Response==ExpeditionResponse.Committed,
                        "Existing physical supply preparation failed: "+kind+"/"+target);
                }
                Prepare(CommandKind.PortionInventory,PortableKitFixture.Rations,new InventoryRequest(new RuleQuantity(1,3)));
                string serving=State().InventoryLots.Single(x=>x.ParentId==PortableKitFixture.Rations).LotId;
                Prepare(CommandKind.HandlePortableEquipment,serving,new InventoryRequest(new RuleQuantity(1),handling:HandlingKind.Retrieve));
                Advance("food-ready",6);
                Prepare(CommandKind.HandlePortableEquipment,PortableKitFixture.Skin,new InventoryRequest(new RuleQuantity(1),handling:HandlingKind.Retrieve));
                Advance("water-ready",6);
                var food=Intake("public-food",serving,new RuleQuantity(1,3));Submit(food);
                Advance("food-half",150);
                AssertIntakeAmountsV1(session,food,new RuleQuantity(1,3),new RuleQuantity(1,6),new RuleQuantity(1,6),default);
                Require(OrdinaryInventory.Consumed(State(),actor,NutritionKind.FoodPounds)==new RuleQuantity(1,6),
                    "Food consumption did not follow the existing900 seconds per pound rate.");
                var job=State().Intakes.Single(x=>x.Status==IntakeStatus.Working);
                var stop=new Command("public-food-stop",actor,State().Revision,CommandKind.InterruptIntake,job.Id);Assess(stop);
                string path=Path.Combine(directory,"public-intake-pending.ddsave");session.Save(path);
                var restored=NewWorkControlExpedition();restored.Restore(path);
                Require(restored.AssessCommandV1(ExpeditionSeat.Player,stop,State().Revision).Admissible,
                    "Restored pending intake lost its interrupt assessment.");
                Submit(stop);
                Require(restored.Submit(ExpeditionSeat.Player,stop).Response==ExpeditionResponse.Committed
                    && Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(restored))),
                    "Pending intake interrupt diverged after restore.");
                AssertIntakeAmountsV1(session,stop,new RuleQuantity(1,3),new RuleQuantity(1,6),default,new RuleQuantity(1,6));
                Require(OperatorFactSignature(ReadInventoryFactsV1(session,stop))==OperatorFactSignature(ReadInventoryFactsV1(restored,stop)),
                    "Intake retained/current facts diverged after restore.");
                var water=Intake("public-water",PortableKitFixture.Water,new RuleQuantity(1,2));Submit(water);
                Advance("water-half",15);
                AssertIntakeAmountsV1(session,water,new RuleQuantity(1,2),new RuleQuantity(1,4),new RuleQuantity(1,4),default);
                AssertMissingIntakeBoundaryV1(session,food);
                Require(OrdinaryInventory.Consumed(State(),actor,NutritionKind.WaterPints)==new RuleQuantity(1,4),
                    "Water consumption did not follow the existing60 seconds per pint rate.");
                var beforeRetry=Bytes(CastingSimulation(session));
                var retry=session.AssessCommandV1(ExpeditionSeat.Player,water,State().Revision);
                Require(retry.Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted && retry.InitialEligibility==null
                    && session.Submit(ExpeditionSeat.Player,water).Response==ExpeditionResponse.Duplicate
                    && beforeRetry.SequenceEqual(Bytes(CastingSimulation(session))),"Intake retry spent more resources or reran eligibility.");
            });

            cases.Add("int05_protected_assessment_projection_withholds_progress",()=> {
                // Projection-level paired carriers, not proof of reachable hidden gameplay states.
                var diagnosticConstructor=typeof(ExpeditionDiagnosticV1).GetConstructors(BindingFlags.Instance|BindingFlags.NonPublic).Single();
                var assessmentConstructor=typeof(ExpeditionAssessmentV1).GetConstructors(BindingFlags.Instance|BindingFlags.NonPublic).Single();
                foreach(var stage in new[]{ExpeditionDiagnosticStageV1.CorePreflight,ExpeditionDiagnosticStageV1.NativeEligibility,
                    ExpeditionDiagnosticStageV1.NativeContinuation,ExpeditionDiagnosticStageV1.CommitValidation})
                foreach(bool? eligible in new bool?[]{null,false,true})
                foreach(bool? feasible in new bool?[]{null,false,true}) {
                    var diagnostic=(ExpeditionDiagnosticV1)diagnosticConstructor.Invoke(new object[]{ExpeditionConstraintCodeV1.RequestUnavailable,stage,ExpeditionFactAvailabilityV1.ObservedCurrent});
                    var result=(ExpeditionAssessmentV1)assessmentConstructor.Invoke(new object[]{
                        7L,"TEST_ONLY.projection-control",ConnectedExpeditionSession.Companion,CommandKind.StartWaterFill,true,
                        ExpeditionAssessmentDispositionV1.Unavailable,diagnostic,eligible,feasible,null,null,null});
                    Require(result.InitialEligibility==null && result.CommitFeasibility==null
                        && result.Diagnostic.Stage==null && result.Diagnostic.StageAvailability==ExpeditionFactAvailabilityV1.Withheld,
                        "Protected assessment exposed native progress through stage or eligibility.");
                    Require(result.ApiVersion==1 && result.TestOnly && result.ObservedRevision==7
                        && result.Profile=="TEST_ONLY.projection-control" && result.Actor==ConnectedExpeditionSession.Companion
                        && result.Kind==CommandKind.StartWaterFill && result.Supported && !result.Admissible
                        && result.Disposition==ExpeditionAssessmentDispositionV1.Unavailable
                        && result.Diagnostic.Code==ExpeditionConstraintCodeV1.RequestUnavailable && result.MatchingReceiptRevision==null,
                        "Privacy projection changed the truthful outcome or authorized public fields.");
                }
                var available=(ExpeditionAssessmentV1)assessmentConstructor.Invoke(new object[]{
                    7L,"TEST_ONLY.projection-control",ConnectedExpeditionSession.Companion,CommandKind.StartWaterFill,true,
                    ExpeditionAssessmentDispositionV1.Available,null,true,true,null,null,null});
                Require(available.Admissible && available.InitialEligibility==true && available.CommitFeasibility==true,
                    "Protected-field suppression removed independently permitted positive eligibility.");
            });

            cases.Add("int05_public_assessment_order_fill_restore_retry_and_revocation",()=> {
                var session=NewWorkControlExpedition();
                string actor=ConnectedExpeditionSession.Companion;
                Command Fill(string id,long revision,string target=TestOnlyFillingPolicy.SupplyId,long numerator=1)
                    =>new Command(id,actor,revision,CommandKind.StartWaterFill,target,
                        inventory:new InventoryRequest(new RuleQuantity(numerator,2),TestOnlyFillingPolicy.CompanionSkinId));
                var start=Fill("public-fill",0);
                byte[] initial=Bytes(CastingSimulation(session));
                void Code(Command command,long observation,ExpeditionConstraintCodeV1 expected)
                    =>Require(session.AssessCommandV1(ExpeditionSeat.Player,command,observation).Diagnostic?.Code==expected,
                        "Public assessment ordering or safe diagnostic changed: "+expected);
                var denied=session.AssessCommandV1(ExpeditionSeat.FirstOpponent,start,99);
                Require(denied.Disposition==ExpeditionAssessmentDispositionV1.NotAuthorized && denied.Actor==""
                    && !denied.Kind.HasValue && denied.Diagnostic.Code==ExpeditionConstraintCodeV1.AuthorityUnavailable,
                    "Authority must precede stale observation without confirming an actor.");
                Code(new Command("operator-via-seat",ConnectedExpeditionSession.Hero,0,CommandKind.AdvanceClock,x:1,y:1),99,
                    ExpeditionConstraintCodeV1.OperationNotSelected);
                Code(start,99,ExpeditionConstraintCodeV1.ObservationRevisionStale);
                Code(Fill("stale-and-unknown",12,"unknown-source"),0,ExpeditionConstraintCodeV1.CommandRevisionStale);
                Code(Fill("unknown",0,"unknown-source"),0,ExpeditionConstraintCodeV1.TargetUnavailable);
                for(int i=0;i<2;i++) {
                    var available=session.AssessCommandV1(ExpeditionSeat.Player,start,0);
                    Require(available.ApiVersion==1 && available.TestOnly && available.Supported && available.Admissible
                        && available.InitialEligibility==true && available.CommitFeasibility==null
                        && available.Diagnostic==null && !available.MatchingReceiptRevision.HasValue,
                        "A real lawful fill was not assessed through the pure public boundary.");
                }
                Require(initial.SequenceEqual(Bytes(CastingSimulation(session))),"Public reads changed authoritative bytes.");
                Require(session.Submit(ExpeditionSeat.Player,start).Response==ExpeditionResponse.Committed,
                    "Assessed fill failed actual native submission.");
                var state=CastingSimulation(session).Capture();
                var job=state.WaterFills.Single();
                var pause=new Command("public-pause",actor,state.Revision,CommandKind.PauseWaterFill,job.Id);
                Require(session.AssessCommandV1(ExpeditionSeat.Player,pause,state.Revision).Admissible,
                    "Actual pending work lost its public pause assessment.");
                var retry=session.AssessCommandV1(ExpeditionSeat.Player,start,state.Revision);
                Require(retry.Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted
                    && retry.MatchingReceiptRevision==1 && retry.InitialEligibility==null,
                    "Exact retry reran fresh work eligibility or lost the actual receipt.");
                Code(Fill(start.Id,0,numerator:2),state.Revision,ExpeditionConstraintCodeV1.CommandIdentityConflict);
                string path=Path.Combine(directory,"public-fill-pending.ddsave");session.Save(path);
                var restored=NewWorkControlExpedition();restored.Restore(path);
                Require(restored.AssessCommandV1(ExpeditionSeat.Player,pause,state.Revision).Admissible
                    && restored.AssessCommandV1(ExpeditionSeat.Player,start,state.Revision).MatchingReceiptRevision==1,
                    "Strict restore changed current assessment or exact retry.");
                session.SetSeatEnabled(ExpeditionSeat.Player,false);
                Require(session.AssessCommandV1(ExpeditionSeat.Player,start,0).Disposition
                    ==ExpeditionAssessmentDispositionV1.NotAuthorized,"Revocation was bypassed by a stale observation or receipt.");
                session.SetSeatEnabled(ExpeditionSeat.Player,true);
                Require(session.Submit(ExpeditionSeat.Player,pause).Response==ExpeditionResponse.Committed,
                    "Read-only checks prevented actual pause continuation.");
            });

            cases.Add("int05_host_read_scope_lifetime_and_caught_reentry_fail_closed",()=> {
                var sim=CastingSimulation(NewWorkControlExpedition());var before=Bytes(sim);
                var method=typeof(Simulation).GetMethod("TryReadCurrentV1",BindingFlags.Instance|BindingFlags.NonPublic)
                    .MakeGenericMethod(typeof(int));
                Func<Authority,Command,NativeCommandAssessmentV1> escaped=null;
                Func<Snapshot,NativeReadContextV1,Func<Authority,Command,NativeCommandAssessmentV1>,int> project=
                    (state,context,assess)=>{escaped=assess;return 17;};
                object[] arguments={project,0};
                Require((bool)method.Invoke(sim,arguments) && (int)arguments[1]==17,"Owning read failed to return its immutable projection.");
                Throws<InvalidOperationException>(()=>escaped(HavenSaleHost(),null));
                project=(state,context,assess)=>{try {sim.Capture();} catch(InvalidOperationException) {}return 23;};
                arguments=new object[]{project,0};
                Require(!(bool)method.Invoke(sim,arguments) && (int)arguments[1]==0,
                    "Catching an owner-reentry exception concealed a prohibited read operation.");
                Require(before.SequenceEqual(Bytes(sim)),"Failed host projection changed state or leaked the read scope.");
                Require(typeof(Simulation).GetMethod("TryReadCurrentV1",BindingFlags.Instance|BindingFlags.Public)==null,
                    "Owning read bridge became a public capability supplier.");
            });
        }
    }
}
#endif
