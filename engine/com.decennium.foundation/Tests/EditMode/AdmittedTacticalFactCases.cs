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
        private static void AssertTacticalFactShape(ExpeditionAssessmentV1 read,int count)
        {
            Require(read.KnownFacts.Count==count&&read.KnownFacts.Select(x=>x.Key).Distinct().Count()==count,
                "Tactical fact shape omitted or duplicated a registered key.");
            foreach(var f in read.KnownFacts) {
                bool available=f.Availability==ExpeditionFactAvailabilityV1.ObservedCurrent||f.Availability==ExpeditionFactAvailabilityV1.Retained;
                Require(f.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable&&f.Availability!=ExpeditionFactAvailabilityV1.Immediate
                    &&f.Cardinality==ExpeditionCardinalityV1.Scalar&&f.Values==null
                    &&(available?f.Value!=null&&f.Value.Kind==f.ValueKind:f.Value==null&&f.Causes.Count==0),
                    "Tactical read violated availability/type rules: "+f.Key+"/"+f.Availability);
            }
        }
        private static void AddAdmittedTacticalFactCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_turn_boundary_facts_life_conditions_restore_and_history",()=> {
                var session=ConnectedExpeditionSession.Start();
                foreach(var input in QualityWalkthrough().Take(6))CommitVialRoute(session,input);
                var sim=CastingSimulation(session);var state=sim.Capture();const string actor=ConnectedExpeditionSession.FirstOpponent;
                Require(state.Encounter.CurrentActor==actor,"Genuine turn predecessor changed.");
                var command=new Command("facts-end",actor,state.Revision,CommandKind.EndRegularTurn,state.Encounter.CurrentTurnId);
                string path=Path.Combine(directory,"turn-before.ddsave");session.Save(path);
                var restored=ConnectedExpeditionSession.Start();restored.Restore(path);
                foreach(var current in new[]{session,restored}) {
                    var source=CastingSimulation(current);var before=Bytes(source);
                    var fresh=current.AssessCommandV1(ExpeditionSeat.FirstOpponent,command,state.Revision);
                    var own=current.View(ExpeditionSeat.FirstOpponent).Actors.Single(x=>x.Position.Id==actor);
                    Require(fresh.Admissible&&fresh.KnownFacts.Select(x=>x.Key).Distinct().Count()==63
                        &&fresh.KnownFacts.All(x=>x.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable)
                        &&OperatorFact(fresh,"life.hp.current").Value.Integer==own.Hp
                        &&OperatorFact(fresh,"life.temporary_hp.current").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                        &&OperatorFact(fresh,"life.conditions.current").Cardinality==ExpeditionCardinalityV1.List
                        &&OperatorFact(fresh,"life.conditions.current").Values.Select(x=>x.Code).SequenceEqual(own.Conditions.Select(x=>x.ToString()))
                        &&OperatorFact(fresh,"life.conditions.current").Values.All(x=>x.CodeFamily=="ConditionClause")
                        &&OperatorFact(fresh,"turn.ended_id").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                        &&fresh.ConditionalObligations.Single().Key=="turn.native_boundary_order"
                        &&before.SequenceEqual(Bytes(source)),"Fresh turn facts changed state, manufactured history or lost own life projection.");
                    var stale=current.AssessCommandV1(ExpeditionSeat.FirstOpponent,command,state.Revision-1);
                    Require(stale.KnownFacts.All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld&&x.Instance==null&&x.Values==null),
                        "Stale turn observation leaked values/instances.");
                    Require(current.Submit(ExpeditionSeat.FirstOpponent,command).Response==ExpeditionResponse.Committed,"Native End failed.");
                    var after=source.Capture();before=Bytes(source);
                    var retry=current.AssessCommandV1(ExpeditionSeat.FirstOpponent,command,after.Revision);
                    Require(retry.Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted
                        &&retry.KnownFacts.All(x=>x.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable)
                        &&OperatorFact(retry,"turn.ended_id").Value.Identity==command.Target
                        &&OperatorFact(retry,"turn.boundary.ordinal").Value.Integer==after.Encounter.TurnOrdinal
                        &&OperatorFact(retry,"turn.boundary.ordinal").IntegerWidth==ExpeditionIntegerWidthV1.Int32
                        &&OperatorFact(retry,"turn.boundary.at").Value.Time==after.Encounter.StartAt(after.Encounter.TurnOrdinal)
                        &&OperatorFact(retry,"turn.boundary.ordinal").Instance.Kind==ExpeditionFactInstanceKindV1.TurnBoundary
                        &&OperatorFact(retry,"turn.boundary.ordinal").Instance.PublicOrdinal==0
                        &&OperatorFact(retry,"stance.selected").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                        &&OperatorFact(retry,"life.hp.delta.historical").Availability==ExpeditionFactAvailabilityV1.NotRetained
                        &&OperatorFact(retry,"turn.ended_id").Causes.Single().OperationId==command.Id
                        &&current.Submit(ExpeditionSeat.FirstOpponent,command).Response==ExpeditionResponse.Duplicate
                        &&before.SequenceEqual(Bytes(source)),"End receipt/current turn/stance history was conflated or retried execution.");
                    current.SetSeatEnabled(ExpeditionSeat.FirstOpponent,false);
                    var denied=current.AssessCommandV1(ExpeditionSeat.FirstOpponent,command,after.Revision);
                    Require(denied.Disposition==ExpeditionAssessmentDispositionV1.NotAuthorized&&denied.KnownFacts.Count==0,"Revocation retained turn/life access.");
                    current.SetSeatEnabled(ExpeditionSeat.FirstOpponent,true);
                }
                Require(Bytes(sim).SequenceEqual(Bytes(CastingSimulation(restored)))
                    &&OperatorFactSignature(session.AssessCommandV1(ExpeditionSeat.FirstOpponent,command,sim.Capture().Revision))
                        ==OperatorFactSignature(restored.AssessCommandV1(ExpeditionSeat.FirstOpponent,command,sim.Capture().Revision)),"Turn boundary facts differ after strict restore/replay.");
            });
            cases.Add("int05_stance_facts_owned_ledger_expiry_restore_and_revocation",()=> {
                foreach(var stance in new[]{CombatStance.Aggressive,CombatStance.Guarded,CombatStance.Focused}) {
                    var session=ConnectedExpeditionSession.Start();
                    foreach(var input in QualityWalkthrough().Take(5))CommitVialRoute(session,input);
                    var sim=CastingSimulation(session);var state=sim.Capture();const string actor=ConnectedExpeditionSession.FirstOpponent;
                    var command=new Command("facts-stance-"+stance,actor,state.Revision,CommandKind.SelectCombatStance,
                        combat:new CombatRequest(state.Encounter.CurrentTurnId,stance:(int)stance));
                    var before=Bytes(sim);var fresh=session.AssessCommandV1(ExpeditionSeat.FirstOpponent,command,state.Revision);
                    AssertTacticalFactShape(fresh,29);
                    Require(fresh.Admissible&&OperatorFact(fresh,"stance.selected").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                        &&OperatorFact(fresh,"stance.active.current").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                        &&OperatorFact(fresh,"decision.current.kind").Value.Code==nameof(ExpeditionDecisionKind.None)
                        &&OperatorFact(fresh,"decision.current.id").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                        &&OperatorFact(fresh,"decision.current.actor_id").Value.Identity==actor
                        &&OperatorFact(fresh,"decision.current.turn_id").Value.Identity==state.Encounter.CurrentTurnId,
                        "Fresh stance read fabricated selection or lost owned ordinary-turn context.");
                    var ledger=state.WorldIntervals.Single(x=>x.ActorId==actor);
                    Require(OperatorFact(fresh,"ledger.action_spent.current").Value.Boolean==ledger.ActionSpent
                        &&OperatorFact(fresh,"ledger.movement_spent.current").Value.Quantity==ledger.MovementSpent
                        &&OperatorFact(fresh,"ledger.movement_spent.current").Value.Dimension==ExpeditionQuantityDimensionV1.DistanceFeet
                        &&OperatorFact(fresh,"ledger.movement_spent.current").Value.UnitId==null
                        &&fresh.ConditionalObligations.Count==1,"Own allowance or separate stance expiry obligation was lost.");
                    for(int i=0;i<3;i++)Require(OperatorFactSignature(fresh)==OperatorFactSignature(session.AssessCommandV1(ExpeditionSeat.FirstOpponent,command,state.Revision))
                        &&before.SequenceEqual(Bytes(sim)),"Pure stance read changed state or disclosure.");
                    var stale=session.AssessCommandV1(ExpeditionSeat.FirstOpponent,command,state.Revision-1);
                    Require(stale.KnownFacts.All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Stale observation exposed tactical facts.");
                    foreach(var denied in new[]{CombatStance.Mobile,CombatStance.Carrying}) {
                        var invalid=new Command("facts-denied-"+denied,actor,state.Revision,command.Kind,
                            combat:new CombatRequest(state.Encounter.CurrentTurnId,stance:(int)denied));
                        var read=session.AssessCommandV1(ExpeditionSeat.FirstOpponent,invalid,state.Revision);AssertTacticalFactShape(read,29);
                        Require(!read.Admissible&&OperatorFact(read,"stance.selected").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                            &&session.Submit(ExpeditionSeat.FirstOpponent,invalid).Response==ExpeditionResponse.Unavailable
                            &&before.SequenceEqual(Bytes(sim)),"Unsupported stance fabricated a record or changed native rejection.");
                    }
                    string path=Path.Combine(directory,"stance-before-"+stance+".ddsave");session.Save(path);
                    var restored=ConnectedExpeditionSession.Start();restored.Restore(path);
                    foreach(var current in new[]{session,restored}) {
                        Require(current.Submit(ExpeditionSeat.FirstOpponent,command).Response==ExpeditionResponse.Committed,"Actual stance failed.");
                        var after=CastingSimulation(current).Capture();var selected=after.Stances.Single(x=>x.Revision==after.Revision);
                        var read=current.AssessCommandV1(ExpeditionSeat.FirstOpponent,command,after.Revision);AssertTacticalFactShape(read,29);
                        Require(read.Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted
                            &&OperatorFact(read,"stance.selected").Value.Code==stance.ToString()
                            &&OperatorFact(read,"stance.selected").Value.CodeFamily==typeof(CombatStance).FullName
                            &&OperatorFact(read,"stance.turn_ordinal").Value.Integer==selected.TurnOrdinal
                            &&OperatorFact(read,"stance.turn_ordinal").Value.IntegerWidth==ExpeditionIntegerWidthV1.Int32
                            &&OperatorFact(read,"stance.expiry_boundary").Value.Time==selected.ExpiresAt
                            &&OperatorFact(read,"stance.active.current").Value.Code==stance.ToString()
                            &&OperatorFact(read,"stance.selected").Causes.Single().OperationId==command.Id,
                            "Retained stance did not bind exact native selection/expiry/receipt.");
                        Require(after.RuleClock==state.RuleClock&&after.RandomState==state.RandomState
                            &&after.WorldIntervals.Single(x=>x.ActorId==actor).ActionSpent==ledger.ActionSpent,
                            "Read/stance consumed an Action, time or RNG.");
                        current.SetSeatEnabled(ExpeditionSeat.FirstOpponent,false);
                        var revoked=current.AssessCommandV1(ExpeditionSeat.FirstOpponent,command,after.Revision);
                        Require(revoked.Disposition==ExpeditionAssessmentDispositionV1.NotAuthorized&&revoked.KnownFacts.Count==0
                            &&revoked.ConditionalObligations.Count==0,"Retained stance bypassed revoked observation authority.");
                        current.SetSeatEnabled(ExpeditionSeat.FirstOpponent,true);
                    }
                    var expiry=sim.Capture().Stances.Last().ExpiresAt;
                    for(int i=0;i<8&&sim.Capture().RuleClock<expiry;i++) {
                        var at=sim.Capture();string who=at.Encounter.CurrentActor;
                        var seat=who==actor?ExpeditionSeat.FirstOpponent:ExpeditionSeat.Player;
                        if(!at.Stances.Any(t=>t.TurnOrdinal==at.Encounter.TurnOrdinal&&EncounterHistory.InCurrent(at,t.Revision))) {
                            var choose=new Command("facts-continue-stance-"+at.Revision,who,at.Revision,CommandKind.SelectCombatStance,
                                combat:new CombatRequest(at.Encounter.CurrentTurnId,stance:(int)CombatStance.Guarded));
                            foreach(var current in new[]{session,restored})Require(current.Submit(seat,choose).Response==ExpeditionResponse.Committed,
                                "Genuine intervening turn stance failed.");
                            at=sim.Capture();
                        }
                        var end=new Command("facts-end-"+at.Revision,who,at.Revision,CommandKind.EndRegularTurn,at.Encounter.CurrentTurnId);
                        foreach(var current in new[]{session,restored})Require(current.Submit(seat,end).Response==ExpeditionResponse.Committed,"Native turn continuation failed.");
                    }
                    Require(sim.Capture().RuleClock>=expiry&&Bytes(sim).SequenceEqual(Bytes(CastingSimulation(restored))),"Stance expiry continuation did not replay.");
                    var expired=session.AssessCommandV1(ExpeditionSeat.FirstOpponent,command,sim.Capture().Revision);AssertTacticalFactShape(expired,29);
                    Require(OperatorFact(expired,"stance.active.current").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                        &&OperatorFact(expired,"stance.selected").Value.Code==stance.ToString()
                        &&OperatorFact(expired,"stance.expiry_boundary").Value.Time==expiry
                        &&OperatorFactSignature(expired)==OperatorFactSignature(restored.AssessCommandV1(ExpeditionSeat.FirstOpponent,command,sim.Capture().Revision)),
                        "Current expiry erased or rewrote original retained stance.");
                }
            });
            cases.Add("int05_tactical_facts_pending_decision_owner_and_current_actor_split",()=> {
                var session=ConnectedExpeditionSession.Start();foreach(var input in QualityWalkthrough().Take(6))CommitVialRoute(session,input);
                const string hero=ConnectedExpeditionSession.Hero,enemy=ConnectedExpeditionSession.FirstOpponent;
                foreach(int x in new[]{3,4}) {
                    var at=CastingSimulation(session).Capture();
                    Require(session.Submit(ExpeditionSeat.FirstOpponent,new Command("facts-pending-step-"+x,enemy,at.Revision,
                        CommandKind.TacticalStep,at.Encounter.CurrentTurnId,x:x)).Response==ExpeditionResponse.Committed,"Actual provoking step failed.");
                }
                var sim=CastingSimulation(session);var state=sim.Capture();var move=TestOnlyClubAttackPolicy.PendingMove(state);
                Require(move!=null&&move.Reactors[move.ResponseIndex]==hero,"Route did not create real owned OA.");
                foreach(var pair in new[]{(ExpeditionSeat.Player,hero),(ExpeditionSeat.FirstOpponent,enemy)}) {
                    var command=new Command("facts-pending-view-"+(int)pair.Item1,pair.Item2,state.Revision,CommandKind.SelectCombatStance,
                        combat:new CombatRequest(state.Encounter.CurrentTurnId,stance:(int)CombatStance.Guarded));
                    var before=Bytes(sim);var read=session.AssessCommandV1(pair.Item1,command,state.Revision);AssertTacticalFactShape(read,29);
                    Require(!read.Admissible&&OperatorFact(read,"ledger.action_spent.current").Availability==ExpeditionFactAvailabilityV1.ObservedCurrent
                        &&OperatorFact(read,"decision.current.turn_id").Value.Identity==state.Encounter.CurrentTurnId,
                        "Current actor or owned reactor lost independent ledger/turn observation.");
                    if(pair.Item1==ExpeditionSeat.Player)Require(OperatorFact(read,"decision.current.kind").Value.Code==nameof(ExpeditionDecisionKind.Opportunity)
                        &&OperatorFact(read,"decision.current.actor_id").Value.Identity==hero&&OperatorFact(read,"decision.current.id").Value.Identity==move.Id,
                        "Actual OA owner could not observe its own decision.");
                    else Require(read.KnownFacts.Where(x=>x.Key.StartsWith("decision.current.")&&x.Key!="decision.current.turn_id")
                        .All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Current actor learned another controller's pending decision.");
                    Require(before.SequenceEqual(Bytes(sim)),"Pending fact read resolved or normalized the movement.");
                }
            });
            cases.Add("int05_dash_facts_reuse_qualified_save_payment_restore_and_history",()=> {
                const string member="focused-build/saves/dash-companion-before.ddsave";
                string archive=Path.Combine(Directory.GetCurrentDirectory(),"docs/unity/evidence/2026-11-16-tac10-ferry-wraith-runtime/public-dash-checkpoint/public-dash.zip");
                byte[] source;
                using(var zip=System.IO.Compression.ZipFile.OpenRead(archive))
                using(var input=zip.GetEntry(member).Open())using(var buffer=new MemoryStream()){input.CopyTo(buffer);source=buffer.ToArray();}
                using(var hash=System.Security.Cryptography.SHA256.Create())Require(BitConverter.ToString(hash.ComputeHash(source)).Replace("-","").ToLowerInvariant()
                    =="f8f57a6fe47314d2d9384b7bab20c4f4396133855fb50d0bad9ad5757770baf5","Qualified public Dash source changed.");
                string path=Path.Combine(directory,"qualified-dash-before.ddsave");File.WriteAllBytes(path,source);
                var session=NewFerryExpedition();session.Restore(path);var restored=NewFerryExpedition();restored.Restore(path);
                var sim=CastingSimulation(session);var state=sim.Capture();string actor=ConnectedExpeditionSession.Companion;
                Require(state.Encounter.CurrentActor==actor,"Qualified save lost the genuine companion turn.");
                var command=new Command("facts-dash",actor,state.Revision,CommandKind.EncounterDash,state.Encounter.CurrentTurnId);
                foreach(var current in new[]{session,restored}) {
                    var before=Bytes(CastingSimulation(current));var fresh=current.AssessCommandV1(ExpeditionSeat.Player,command,state.Revision);AssertTacticalFactShape(fresh,34);
                    Require(fresh.Admissible&&OperatorFact(fresh,"ledger.dash_paid.current").Value.Boolean==false
                        &&OperatorFact(fresh,"dash.paid.after_attempt").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                        &&fresh.ConditionalObligations.Count==1&&before.SequenceEqual(Bytes(CastingSimulation(current))),"Dash quote became payment or changed state.");
                    Require(current.Submit(ExpeditionSeat.Player,command).Response==ExpeditionResponse.Committed,"Actual public Dash failed.");
                    var after=CastingSimulation(current).Capture();var read=current.AssessCommandV1(ExpeditionSeat.Player,command,after.Revision);AssertTacticalFactShape(read,34);
                    Require(read.Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted
                        &&OperatorFact(read,"ledger.dash_paid.current").Value.Boolean==true
                        &&OperatorFact(read,"ledger.action_spent.current").Value.Boolean==true
                        &&OperatorFact(read,"dash.payment.historical").Availability==ExpeditionFactAvailabilityV1.NotRetained
                        &&OperatorFact(read,"cost.historical").Availability==ExpeditionFactAvailabilityV1.NotRetained
                        &&OperatorFact(read,"cost.action.count.actual").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                        &&after.RuleClock==state.RuleClock&&after.RandomState==state.RandomState,
                        "Dash retry invented a historical payment/delta or lost present native allowances.");
                    var dash=ExpeditionStrainRules.DashLocked(after,actor)?after.ExpeditionDashLocks.Single(x=>x.ActorId==actor):null;
                    if(dash==null)Require(OperatorFact(read,"dash.lock.deadline.current").Availability==ExpeditionFactAvailabilityV1.NotApplicable,
                        "Dash fabricated a future restriction.");
                    else Require(OperatorFact(read,"dash.lock.deadline.current").Value.Time==dash.Deadline
                        &&OperatorFact(read,"dash.lock.applied_revision.current").Value.Integer==dash.AppliedRevision
                        &&OperatorFact(read,"dash.lock.deadline.current").Causes.Count==0,"Current lock was reparented to the assessed receipt.");
                    before=Bytes(CastingSimulation(current));Require(current.Submit(ExpeditionSeat.Player,command).Response==ExpeditionResponse.Duplicate
                        &&before.SequenceEqual(Bytes(CastingSimulation(current))),"Dash retry paid twice.");
                }
                Require(Bytes(sim).SequenceEqual(Bytes(CastingSimulation(restored)))
                    &&OperatorFactSignature(session.AssessCommandV1(ExpeditionSeat.Player,command,sim.Capture().Revision))
                        ==OperatorFactSignature(restored.AssessCommandV1(ExpeditionSeat.Player,command,sim.Capture().Revision)),"Dash facts/execution changed across restore.");
            });
        }
    }
}
#endif
