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
        private static void AssertResponseFactShape(ExpeditionAssessmentV1 read,bool sanctuary)
        {
            Require(read.KnownFacts.Select(x=>x.Key).Distinct().Count()==102,"Response omitted a registered field.");
            foreach(var fact in read.KnownFacts) {
                bool available=fact.Availability==ExpeditionFactAvailabilityV1.Retained||fact.Availability==ExpeditionFactAvailabilityV1.ObservedCurrent;
                Require(fact.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable&&fact.Availability!=ExpeditionFactAvailabilityV1.Immediate,
                    "Response projection failed or invented an attempt: "+fact.Key+"/"+fact.Availability);
                Require(available?(fact.Cardinality==ExpeditionCardinalityV1.Scalar?fact.Value!=null&&fact.Value.Kind==fact.ValueKind&&fact.Values==null
                    :fact.Value==null&&fact.Values!=null&&fact.Values.All(x=>x.Kind==fact.ValueKind))
                    :fact.Value==null&&fact.Values==null&&fact.Instance==null&&fact.Causes.Count==0,"Response value shape failed: "+fact.Key);
            }
            var expected=sanctuary?new[]{"sanctuary.conditional_response","attack.conditional_knockout","attack.conditional_press","move.conditional_opportunity"}
                :new[]{"attack.conditional_knockout","attack.conditional_press","move.conditional_opportunity","sanctuary.conditional_response"};
            Require(read.ConditionalObligations.Select(x=>x.Key).SequenceEqual(expected),"Response changed its ordered future obligations.");
        }
        private static void AddAdmittedResponseFactCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_opportunity_facts_genuine_decline_take_knockout_restore",()=> {
                var pending=ConnectedExpeditionSession.Start();
                foreach(var command in QualityWalkthrough().Take(7))CommitVialRoute(pending,command);
                var initial=CastingSimulation(pending).Capture();
                var step=new Command("oa-facts-step",ConnectedExpeditionSession.FirstOpponent,initial.Revision,CommandKind.TacticalStep,initial.Encounter.CurrentTurnId,x:4);
                Require(pending.Submit(ExpeditionSeat.FirstOpponent,step).Response==ExpeditionResponse.Committed,"Real OA departure failed.");
                string path=Path.Combine(directory,"response-facts-opportunity-before.ddsave");pending.Save(path);
                foreach(bool take in new[]{false,true}) {
                    var session=ConnectedExpeditionSession.Start();session.Restore(path);var restored=ConnectedExpeditionSession.Start();restored.Restore(path);
                    initial=CastingSimulation(session).Capture();var move=initial.TacticalMoves.Single(x=>x.Pending);
                    var command=new Command("oa-facts-response-"+take,ConnectedExpeditionSession.Hero,initial.Revision,CommandKind.RespondOpportunityAttack,move.Id,
                        combat:new CombatRequest(initial.Encounter.CurrentTurnId,take?TestOnlyClubAttackPolicy.ActorClub:"",
                            knockout:take?AttackKnockoutMode.AskIfEligible:AttackKnockoutMode.OrdinaryOutcome,choice:take));
                    foreach(var current in new[]{session,restored}) {
                        var sim=CastingSimulation(current);var before=Bytes(sim);
                        var fresh=current.AssessCommandV1(ExpeditionSeat.Player,command,initial.Revision);AssertResponseFactShape(fresh,false);
                        Require(fresh.Admissible&&OperatorFact(fresh,"decision.current.id").Value.Identity==move.Id
                            &&OperatorFact(fresh,"opportunity.response.taken").Availability==ExpeditionFactAvailabilityV1.Withheld
                            &&OperatorFact(fresh,"attack.id").Availability==ExpeditionFactAvailabilityV1.Withheld
                            &&before.SequenceEqual(Bytes(sim)),"Fresh OA request invented receipt history or mutated state.");
                        Require(current.Submit(ExpeditionSeat.Player,command).Response==ExpeditionResponse.Committed,"Actual OA response failed.");
                        var after=sim.Capture();before=Bytes(sim);
                        var read=current.AssessCommandV1(ExpeditionSeat.Player,command,after.Revision);AssertResponseFactShape(read,false);
                        Require(OperatorFact(read,"opportunity.response.taken").Value.Boolean==take
                            &&OperatorFact(read,"opportunity.response.move_id").Value.Identity==move.Id
                            &&OperatorFact(read,"opportunity.response.taken").Causes.Single().OperationId==command.Id
                            &&OperatorFact(read,"move.id").Value.Identity==move.Id&&OperatorFact(read,"move.id").Causes.Count==0
                            &&OperatorFact(read,"move.cost_paid").Availability==ExpeditionFactAvailabilityV1.Withheld
                            &&OperatorFact(read,"life.hp.current").Availability==ExpeditionFactAvailabilityV1.Withheld,
                            "OA lost original instruction/linked foreign move or disclosed its cause/cost/life.");
                        Require(after.TacticalActors.Single(x=>x.ActorId==command.Actor).ReactionAvailable==!take
                            &&after.WorldIntervals.Single(x=>x.ActorId==command.Actor).ActionSpent==initial.WorldIntervals.Single(x=>x.ActorId==command.Actor).ActionSpent,
                            "OA paid the wrong ledger.");
                        if(take) {
                            var attack=after.MeleeAttacks.Single(x=>x.Revision==after.Revision);
                            Require(attack.Pending&&attack.Opportunity&&OperatorFact(read,"attack.id").Value.Identity==attack.Id
                                &&OperatorFact(read,"attack.original_revision").Value.Integer==after.Revision
                                &&OperatorFact(read,"attack.knockout_instruction").Value.Code==AttackKnockoutMode.AskIfEligible.ToString()
                                &&OperatorFact(read,"move.terminal_status").Availability==ExpeditionFactAvailabilityV1.NotApplicable,"Taken OA lost pending KO/foreign move separation.");
                            var choice=new Command("oa-facts-ko",command.Actor,after.Revision,CommandKind.ResolveKnockout,attack.Id,combat:new CombatRequest(after.Encounter.CurrentTurnId));
                            Require(current.Submit(ExpeditionSeat.Player,choice).Response==ExpeditionResponse.Committed,"OA KO continuation failed.");
                            after=sim.Capture();read=current.AssessCommandV1(ExpeditionSeat.Player,command,after.Revision);AssertResponseFactShape(read,false);
                            Require(OperatorFact(read,"attack.id").Causes.Single().OperationId==command.Id
                                &&OperatorFact(read,"attack.resolving_revision").Causes.Single().OperationId==choice.Id
                                &&OperatorFact(read,"attack.knockout_chosen").Value.Boolean==false,"Later KO reparented original OA history.");
                        } else Require(after.RandomState==initial.RandomState&&OperatorFact(read,"attack.id").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                            &&OperatorFact(read,"move.terminal_status").Value.Code==TacticalMoveStatus.Completed.ToString(),"Decline rolled, attacked or failed to complete its actual move.");
                        before=Bytes(sim);Require(current.Submit(ExpeditionSeat.Player,command).Response==ExpeditionResponse.Duplicate&&before.SequenceEqual(Bytes(sim)),"OA retry executed twice.");
                        Require(current.AssessCommandV1(ExpeditionSeat.Player,command,sim.Capture().Revision-1).KnownFacts.All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Stale OA read leaked facts.");
                    }
                    Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(restored))),"OA restore/continuation differs.");
                    session.Save(Path.Combine(directory,"response-facts-opportunity-after-"+take+".ddsave"));
                }
            });
            cases.Add("int05_sanctuary_response_facts_genuine_forgo_retarget_restore",()=> {
                string archive=Path.Combine(Directory.GetCurrentDirectory(),"docs/unity/evidence/2026-11-16-tac10-ferry-wraith-runtime/sanctuary-checkpoint/development-sanctuary.zip");
                ConnectedExpeditionSession Load(string member,string hash,string name) {
                    byte[] bytes;using(var zip=System.IO.Compression.ZipFile.OpenRead(archive))
                    using(var stream=zip.GetEntry("regular/"+member+".ddsave").Open())
                    using(var memory=new MemoryStream()){stream.CopyTo(memory);bytes=memory.ToArray();}
                    using(var digest=System.Security.Cryptography.SHA256.Create())
                        Require(BitConverter.ToString(digest.ComputeHash(bytes)).Replace("-","").ToLowerInvariant()==hash,"Qualified Sanctuary input changed.");
                    string path=Path.Combine(directory,name+".ddsave");File.WriteAllBytes(path,bytes);var session=NewFerryExpedition();session.Restore(path);return session;
                }
                foreach(bool retarget in new[]{false,true}) {
                    var session=Load("pending-source-claw","328f6bfade08e10bea863ed78a1ef59e9c407439e361ae8e81329b0eba518042","response-sanctuary-before");
                    var restored=Load("pending-source-claw","328f6bfade08e10bea863ed78a1ef59e9c407439e361ae8e81329b0eba518042","response-sanctuary-before-copy");
                    var expected=Load(retarget?"retarget-resolved":"forgo-resolved",retarget?"a8cf4e7dd59ca88715e8c9323b9cd80f4e38ba5779d328b7eb3adee61821ef27":"d1d76cee7f749355a00791e06b7ef7f8d94ab0fd187a4bd847287da35be66086","response-sanctuary-expected");
                    var initial=CastingSimulation(session).Capture();var admission=initial.SanctuaryAdmissions.Single(x=>x.Pending);
                    var command=CommandHistory.Read(CastingSimulation(expected).Capture().Receipts.Single(x=>x.Revision==initial.Revision+1));
                    foreach(var current in new[]{session,restored}) {
                        var sim=CastingSimulation(current);var before=Bytes(sim);
                        var fresh=current.AssessCommandV1(ExpeditionSeat.FerryOpponent,command,initial.Revision);AssertResponseFactShape(fresh,true);
                        Require(fresh.Admissible&&OperatorFact(fresh,"sanctuary.admission_id").Value.Identity==admission.Id
                            &&OperatorFact(fresh,"sanctuary.pending.current").Value.Boolean==true
                            &&OperatorFact(fresh,"sanctuary.resolution_status").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                            &&OperatorFact(fresh,"attack.id").Availability==ExpeditionFactAvailabilityV1.NotApplicable&&before.SequenceEqual(Bytes(sim)),
                            "Sanctuary fresh read fabricated its future response or attack.");
                        Require(current.Submit(ExpeditionSeat.FerryOpponent,command).Response==ExpeditionResponse.Committed,"Genuine Sanctuary response failed.");
                        var after=sim.Capture();before=Bytes(sim);var read=current.AssessCommandV1(ExpeditionSeat.FerryOpponent,command,after.Revision);AssertResponseFactShape(read,true);
                        Require(before.SequenceEqual(Bytes(CastingSimulation(expected)))
                            &&OperatorFact(read,"sanctuary.source_command_id").Value.Identity==admission.SourceCommandId
                            &&OperatorFact(read,"sanctuary.source_command_id").Causes.Single().OperationId==admission.SourceCommandId
                            &&OperatorFact(read,"sanctuary.resolution_command_id").Value.Identity==command.Id
                            &&OperatorFact(read,"sanctuary.resolution_command_id").Causes.Single().OperationId==command.Id
                            &&OperatorFact(read,"opportunity.response.taken").Availability==ExpeditionFactAvailabilityV1.NotApplicable,
                            "Sanctuary changed qualified outcome, mixed original/response causes or invented OA history.");
                        if(retarget) {
                            var attack=after.MeleeAttacks.Single(x=>x.Revision==after.Revision);
                            Require(OperatorFact(read,"attack.id").Value.Identity==attack.Id&&OperatorFact(read,"attack.target_id").Value.Identity==command.SanctuaryResponse.TargetId
                                &&OperatorFact(read,"attack.id").Causes.Single().OperationId==command.Id,"Retarget attack was attached to original blocked command.");
                        } else Require(OperatorFact(read,"attack.id").Availability==ExpeditionFactAvailabilityV1.NotApplicable&&after.RandomState==initial.RandomState,"Forgo invented attack/RNG.");
                        Require(OperatorFact(read,"life.hp.current").Availability==ExpeditionFactAvailabilityV1.Withheld
                            &&current.Submit(ExpeditionSeat.FerryOpponent,command).Response==ExpeditionResponse.Duplicate&&before.SequenceEqual(Bytes(sim)),"Sanctuary leaked target life or retried execution.");
                    }
                    Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(restored))),"Sanctuary response facts changed restored continuation.");
                }
            });
        }
    }
}
#endif
