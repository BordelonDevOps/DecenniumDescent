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
        private static void AssertMovementFactShape(ExpeditionAssessmentV1 read,int count)
        {
            Require(read.KnownFacts.Select(x=>x.Key).Distinct().Count()==count,"Movement omitted a fixed field.");
            foreach(var fact in read.KnownFacts) {
                bool available=fact.Availability==ExpeditionFactAvailabilityV1.ObservedCurrent||fact.Availability==ExpeditionFactAvailabilityV1.Retained;
                Require(fact.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable&&fact.Availability!=ExpeditionFactAvailabilityV1.Immediate,
                    "Movement projection failed or invented execution: "+fact.Key+"/"+fact.Availability);
                Require(available?(fact.Cardinality==ExpeditionCardinalityV1.Scalar?fact.Value!=null&&fact.Value.Kind==fact.ValueKind&&fact.Values==null
                    :fact.Value==null&&fact.Values!=null&&fact.Values.All(x=>x.Kind==fact.ValueKind))
                    :fact.Value==null&&fact.Values==null&&fact.Instance==null&&fact.Causes.Count==0,"Movement payload shape failed: "+fact.Key);
            }
            Require(read.ConditionalObligations.Single().Key=="move.conditional_opportunity","Movement lost its separate future obligation.");
        }
        private static void AddAdmittedMovementFactCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_move_facts_pending_reaction_foreign_completion_restore",()=> {
                var session=ConnectedExpeditionSession.Start();foreach(var input in QualityWalkthrough().Take(7))CommitVialRoute(session,input);
                var sim=CastingSimulation(session);var initial=sim.Capture();const string actor=ConnectedExpeditionSession.FirstOpponent;
                var command=new Command("move-facts-depart",actor,initial.Revision,CommandKind.TacticalStep,initial.Encounter.CurrentTurnId,x:4);
                string path=Path.Combine(directory,"move-facts-before.ddsave");session.Save(path);var restored=ConnectedExpeditionSession.Start();restored.Restore(path);
                foreach(var current in new[]{session,restored}) {
                    var source=CastingSimulation(current);var before=Bytes(source);
                    var fresh=current.AssessCommandV1(ExpeditionSeat.FirstOpponent,command,initial.Revision);AssertMovementFactShape(fresh,69);
                    Require(fresh.Admissible&&OperatorFact(fresh,"move.id").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                        &&fresh.KnownFacts.Where(x=>x.Key.StartsWith("press.",StringComparison.Ordinal)).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld)
                        &&before.SequenceEqual(Bytes(source)),"Fresh move disclosed a hidden offer or changed state.");
                    Require(current.Submit(ExpeditionSeat.FirstOpponent,command).Response==ExpeditionResponse.Committed,"Genuine departure failed.");
                    var pendingState=source.Capture();var move=TestOnlyClubAttackPolicy.PendingMove(pendingState);before=Bytes(source);
                    Require(move!=null&&move.ActorId==actor,"Genuine departure did not reach pending reaction.");
                    var pending=current.AssessCommandV1(ExpeditionSeat.FirstOpponent,command,pendingState.Revision);AssertMovementFactShape(pending,69);
                    Require(OperatorFact(pending,"move.id").Value.Identity==move.Id
                        &&OperatorFact(pending,"move.from.x").Value.Integer==move.FromX
                        &&OperatorFact(pending,"move.to.x").Value.Integer==4
                        &&OperatorFact(pending,"move.from.x").Value.IntegerWidth==ExpeditionIntegerWidthV1.Int32
                        &&OperatorFact(pending,"move.original_revision").Value.IntegerWidth==ExpeditionIntegerWidthV1.Int64
                        &&OperatorFact(pending,"move.status.current").Value.Code==TacticalMoveStatus.AwaitingReactions.ToString()
                        &&OperatorFact(pending,"move.cost_paid").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                        &&OperatorFact(pending,"move.resolved_revision").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                        &&OperatorFact(pending,"move.id").Causes.Single().OperationId==command.Id
                        &&before.SequenceEqual(Bytes(source)),"Pending movement fabricated cost/completion or lost exact native geometry.");
                    var response=new Command("move-facts-decline",ConnectedExpeditionSession.Hero,pendingState.Revision,CommandKind.RespondOpportunityAttack,move.Id,
                        combat:new CombatRequest(pendingState.Encounter.CurrentTurnId));
                    Require(current.Submit(ExpeditionSeat.Player,response).Response==ExpeditionResponse.Committed,"Genuine declined reaction failed.");
                    var after=source.Capture();move=after.TacticalMoves.Single(x=>x.Id==move.Id);before=Bytes(source);
                    var history=current.AssessCommandV1(ExpeditionSeat.FirstOpponent,command,after.Revision);AssertMovementFactShape(history,69);
                    Require(move.Status==TacticalMoveStatus.Completed&&move.CostPaid==5
                        &&OperatorFact(history,"move.terminal_status").Value.Code==TacticalMoveStatus.Completed.ToString()
                        &&OperatorFact(history,"move.cost_paid").Value.Integer==5
                        &&OperatorFact(history,"move.cost_paid").Value.IntegerWidth==ExpeditionIntegerWidthV1.Int64
                        &&OperatorFact(history,"move.resolved_revision").Value.Integer==after.Revision
                        &&OperatorFact(history,"move.resolved_revision").Causes.Count==0
                        &&OperatorFact(history,"move.id").Causes.Single().OperationId==command.Id
                        &&after.RandomState==initial.RandomState
                        &&current.Submit(ExpeditionSeat.FirstOpponent,command).Response==ExpeditionResponse.Duplicate&&before.SequenceEqual(Bytes(source)),
                        "Foreign resolution identity leaked, movement retried or native payment changed.");
                    var stale=current.AssessCommandV1(ExpeditionSeat.FirstOpponent,command,after.Revision-1);
                    Require(stale.KnownFacts.All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Stale movement read exposed facts.");
                    current.SetSeatEnabled(ExpeditionSeat.FirstOpponent,false);
                    Require(current.AssessCommandV1(ExpeditionSeat.FirstOpponent,command,after.Revision).KnownFacts.Count==0,"Revoked mover kept historical access.");
                    current.SetSeatEnabled(ExpeditionSeat.FirstOpponent,true);
                }
                Require(Bytes(sim).SequenceEqual(Bytes(CastingSimulation(restored)))
                    &&OperatorFactSignature(session.AssessCommandV1(ExpeditionSeat.FirstOpponent,command,sim.Capture().Revision))
                        ==OperatorFactSignature(restored.AssessCommandV1(ExpeditionSeat.FirstOpponent,command,sim.Capture().Revision)),"Movement facts/replay diverged across restore.");
            });
            cases.Add("int05_press_facts_genuine_decline_follow_child_restore",()=> {
                string archive=Path.Combine(Directory.GetCurrentDirectory(),"docs/unity/evidence/2026-11-16-tac10-ferry-wraith-runtime/press-knockout-checkpoint/press-knockout.zip");
                byte[] bytes;
                using(var zip=System.IO.Compression.ZipFile.OpenRead(archive))
                using(var stream=zip.GetEntry("executed/press/source-press-pending.ddsave").Open())
                using(var memory=new MemoryStream()){stream.CopyTo(memory);bytes=memory.ToArray();}
                using(var hash=System.Security.Cryptography.SHA256.Create())
                    Require(BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-","").ToLowerInvariant()=="109eb9daee84d3cdedb7e4ee1d718356f7981a682d99db0bfd4662d1284210fd","Qualified Press predecessor changed.");
                string path=Path.Combine(directory,"press-facts-before.ddsave");File.WriteAllBytes(path,bytes);
                foreach(bool choice in new[]{false,true}) {
                    var session=NewFerryExpedition();session.Restore(path);var restored=NewFerryExpedition();restored.Restore(path);
                    var initial=CastingSimulation(session).Capture();var offer=TestOnlyClubAttackPolicy.CurrentPressOffer(initial);
                    Require(offer!=null&&offer.ActorId==FerryWraithProfile.Actor,"Qualified input lost actual source Press owner.");
                    var command=new Command("press-facts-response-"+choice,offer.ActorId,initial.Revision,CommandKind.RespondPress,offer.Id,
                        combat:new CombatRequest(initial.Encounter.CurrentTurnId,choice:choice));
                    foreach(var current in new[]{session,restored}) {
                        var sim=CastingSimulation(current);var before=Bytes(sim);
                        var fresh=current.AssessCommandV1(ExpeditionSeat.FerryOpponent,command,initial.Revision);AssertMovementFactShape(fresh,72);
                        Require(fresh.Admissible&&OperatorFact(fresh,"decision.current.id").Value.Identity==offer.Id
                            &&OperatorFact(fresh,"press.offer.id").Value.Identity==offer.Id
                            &&OperatorFact(fresh,"press.offer.status.current").Value.Code==PressOfferStatus.Pending.ToString()
                            &&OperatorFact(fresh,"press.offer.response_status").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                            &&OperatorFact(fresh,"press.arming.expiry_historical").Availability==ExpeditionFactAvailabilityV1.NotRetained
                            &&OperatorFact(fresh,"move.id").Availability==ExpeditionFactAvailabilityV1.Withheld
                            &&before.SequenceEqual(Bytes(sim)),"Own original hit did not bind pending offer, or assessment fabricated follow.");
                        Require(current.Submit(ExpeditionSeat.FerryOpponent,command).Response==ExpeditionResponse.Committed,"Actual Press response failed.");
                        var after=sim.Capture();before=Bytes(sim);var resolved=after.PressOffers.Single(x=>x.Id==offer.Id);
                        var read=current.AssessCommandV1(ExpeditionSeat.FerryOpponent,command,after.Revision);AssertMovementFactShape(read,72);
                        Require(OperatorFact(read,"press.offer.id").Value.Identity==offer.Id
                            &&OperatorFact(read,"press.offer.provoking_move_id").Value.Identity==offer.MoveId
                            &&OperatorFact(read,"press.offer.armed_revision").Value.Integer==offer.ArmedRevision
                            &&OperatorFact(read,"press.offer.response_status").Value.Code==resolved.Status.ToString()
                            &&OperatorFact(read,"press.offer.resolved_revision").Causes.Single().OperationId==command.Id
                            &&OperatorFact(read,"press.offer.id").Instance.Kind==ExpeditionFactInstanceKindV1.PressOffer
                            &&OperatorFact(read,"press.offer.id").Instance.PublicOrdinal==0
                            &&after.RandomState==initial.RandomState,"Press response lost distinct native history or unexpectedly rolled.");
                        var oldBudget=initial.TacticalActors.Single(x=>x.ActorId==offer.ActorId);var newBudget=after.TacticalActors.Single(x=>x.ActorId==offer.ActorId);
                        Require(oldBudget.ReactionAvailable==newBudget.ReactionAvailable&&newBudget.PressConsumed==choice
                            &&initial.WorldIntervals.Single(x=>x.ActorId==offer.ActorId).MovementSpent==after.WorldIntervals.Single(x=>x.ActorId==offer.ActorId).MovementSpent,
                            "Press changed Reaction/ordinary movement or spent the wrong follow entitlement.");
                        if(choice) {
                            var child=after.TacticalMoves.Single(x=>x.ParentPressOffer==offer.Id);var provoking=after.TacticalMoves.Single(x=>x.Id==offer.MoveId);
                            Require(child.Id!=provoking.Id&&child.Kind==TacticalMoveKind.Press&&child.ToX==provoking.FromX&&child.ToY==provoking.FromY
                                &&OperatorFact(read,"move.id").Value.Identity==child.Id
                                &&OperatorFact(read,"move.parent_press_offer_id").Value.Identity==offer.Id
                                &&OperatorFact(read,"move.kind").Value.Code==TacticalMoveKind.Press.ToString()
                                &&OperatorFact(read,"move.cost_paid").Value.Integer==child.CostPaid,"Follow facts used provoking geometry or misidentified native cost.");
                        } else Require(OperatorFact(read,"move.id").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                            &&!after.TacticalMoves.Any(x=>x.ParentPressOffer==offer.Id),"Decline fabricated a follow child.");
                        Require(current.Submit(ExpeditionSeat.FerryOpponent,command).Response==ExpeditionResponse.Duplicate
                            &&before.SequenceEqual(Bytes(sim)),"Press read/retry changed state or settled twice.");
                    }
                    Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(restored)))
                        &&OperatorFactSignature(session.AssessCommandV1(ExpeditionSeat.FerryOpponent,command,CastingSimulation(session).Capture().Revision))
                            ==OperatorFactSignature(restored.AssessCommandV1(ExpeditionSeat.FerryOpponent,command,CastingSimulation(restored).Capture().Revision)),
                        "Press facts/continuation diverged after restore.");
                    session.Save(Path.Combine(directory,"press-facts-after-"+choice+".ddsave"));
                }
            });
        }
    }
}
#endif
