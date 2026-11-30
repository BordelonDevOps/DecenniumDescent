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
        private static void AddAdmittedPublicAssessmentCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_protected_assessment_projection_withholds_progress",()=> {
                // Projection-level paired carriers, not proof of reachable hidden gameplay states.
                var diagnosticConstructor=typeof(ExpeditionDiagnosticV1).GetConstructors(BindingFlags.Instance|BindingFlags.NonPublic).Single();
                var assessmentConstructor=typeof(ExpeditionAssessmentV1).GetConstructors(BindingFlags.Instance|BindingFlags.NonPublic).Single();
                foreach(var stage in new[]{ExpeditionDiagnosticStageV1.CorePreflight,ExpeditionDiagnosticStageV1.NativeEligibility})
                foreach(bool? eligible in new bool?[]{null,false,true})
                foreach(bool? feasible in new bool?[]{null,false,true}) {
                    var diagnostic=(ExpeditionDiagnosticV1)diagnosticConstructor.Invoke(new object[]{ExpeditionConstraintCodeV1.RequestUnavailable,stage});
                    var result=(ExpeditionAssessmentV1)assessmentConstructor.Invoke(new object[]{
                        7L,"TEST_ONLY.projection-control",ConnectedExpeditionSession.Companion,CommandKind.StartWaterFill,true,
                        ExpeditionAssessmentDispositionV1.Unavailable,diagnostic,eligible,feasible,null});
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
                    ExpeditionAssessmentDispositionV1.Available,null,true,true,null});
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
