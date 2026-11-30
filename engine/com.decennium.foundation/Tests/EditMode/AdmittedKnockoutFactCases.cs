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
        private static void AddAdmittedKnockoutFactCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_knockout_facts_own_opportunity_foreign_move_entitlement",()=> {
                var session=ConnectedExpeditionSession.Start();
                foreach(var command in QualityWalkthrough().Take(7))CommitVialRoute(session,command);
                var sim=CastingSimulation(session);var state=sim.Capture();
                var step=new Command("ko-facts-provoker",ConnectedExpeditionSession.FirstOpponent,state.Revision,CommandKind.TacticalStep,state.Encounter.CurrentTurnId,x:4);
                Require(session.Submit(ExpeditionSeat.FirstOpponent,step).Response==ExpeditionResponse.Committed,"Genuine provoking move failed.");
                state=sim.Capture();var move=state.TacticalMoves.Single(x=>x.Pending);
                var oa=new Command("ko-facts-oa",ConnectedExpeditionSession.Hero,state.Revision,CommandKind.RespondOpportunityAttack,move.Id,
                    combat:new CombatRequest(state.Encounter.CurrentTurnId,TestOnlyClubAttackPolicy.ActorClub,knockout:AttackKnockoutMode.AskIfEligible,choice:true));
                Require(session.Submit(ExpeditionSeat.Player,oa).Response==ExpeditionResponse.Committed,"Genuine OA failed.");
                state=sim.Capture();var attack=state.MeleeAttacks.Single(x=>x.Pending);
                var commandKo=new Command("ko-facts-choice",attack.AttackerId,state.Revision,CommandKind.ResolveKnockout,attack.Id,
                    combat:new CombatRequest(state.Encounter.CurrentTurnId));
                var before=Bytes(sim);var fresh=session.AssessCommandV1(ExpeditionSeat.Player,commandKo,state.Revision);AssertMovementFactShape(fresh,98);
                Require(fresh.Admissible&&OperatorFact(fresh,"move.id").Value.Identity==move.Id
                    &&OperatorFact(fresh,"move.id").Causes.Count==0
                    &&OperatorFact(fresh,"attack.id").Causes.Single().OperationId==oa.Id
                    &&OperatorFact(fresh,"move.cost_paid").Availability==ExpeditionFactAvailabilityV1.Withheld
                    &&before.SequenceEqual(Bytes(sim)),"Own original OA did not independently authorize its visible foreign mover, or revealed its cost/cause.");
                string path=Path.Combine(directory,"knockout-facts-opportunity-before.ddsave");session.Save(path);
                var restored=ConnectedExpeditionSession.Start();restored.Restore(path);
                foreach(var current in new[]{session,restored}) {
                    Require(current.Submit(ExpeditionSeat.Player,commandKo).Response==ExpeditionResponse.Committed,"Genuine off-turn KO failed.");
                    var after=CastingSimulation(current).Capture();
                    var history=current.AssessCommandV1(ExpeditionSeat.Player,commandKo,after.Revision);AssertMovementFactShape(history,98);
                    Require(OperatorFact(history,"move.id").Value.Identity==move.Id
                        &&OperatorFact(history,"move.resolved_revision").Value.Integer==after.Revision
                        &&OperatorFact(history,"move.resolved_revision").Causes.Single().OperationId==commandKo.Id
                        &&OperatorFact(history,"move.cost_paid").Availability==ExpeditionFactAvailabilityV1.Withheld,
                        "Off-turn KO lost its exact move resolution or exposed private payment.");
                }
                Require(Bytes(sim).SequenceEqual(Bytes(CastingSimulation(restored))),"Off-turn KO restore continuation differs.");
            });
            cases.Add("int05_knockout_facts_genuine_choices_original_history_restore",()=> {
                string archive=Path.Combine(Directory.GetCurrentDirectory(),"docs/unity/evidence/2026-11-16-tac10-ferry-wraith-runtime/press-knockout-checkpoint/press-knockout.zip");
                byte[] Read(string member) {
                    using(var zip=System.IO.Compression.ZipFile.OpenRead(archive))
                    using(var stream=zip.GetEntry("executed/knockout/"+member+".ddsave").Open())
                    using(var memory=new MemoryStream()){stream.CopyTo(memory);return memory.ToArray();}
                }
                var bytes=Read("source-knockout-pending");
                using(var hash=System.Security.Cryptography.SHA256.Create())
                    Require(BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-","").ToLowerInvariant()=="a80acd468de6fe31c63fee7984196adb6170ec2fb570db783c6d623a89825a5f","Qualified knockout predecessor changed.");
                string path=Path.Combine(directory,"knockout-facts-before.ddsave");File.WriteAllBytes(path,bytes);
                foreach(bool choice in new[]{false,true}) {
                    var session=NewFerryExpedition();session.Restore(path);var restored=NewFerryExpedition();restored.Restore(path);
                    var initial=CastingSimulation(session).Capture();var attack=initial.MeleeAttacks.Single(x=>x.Pending);
                    Require(attack.AttackerId==FerryWraithProfile.Actor&&attack.Instruction==AttackKnockoutMode.AskIfEligible,"Original pending source attack missing.");
                    // Use the exact qualified native choice so the resulting whole save
                    // can be compared to the accepted predecessor, not merely to itself.
                    var expectedBytes=Read(choice?"source-knockout-resolved":"source-ordinary-resolved");
                    string expectedPath=Path.Combine(directory,"knockout-facts-expected-"+choice+".ddsave");File.WriteAllBytes(expectedPath,expectedBytes);
                    var expected=NewFerryExpedition();expected.Restore(expectedPath);
                    var expectedState=CastingSimulation(expected).Capture();
                    var command=CommandHistory.Read(expectedState.Receipts.Single(x=>x.Revision==initial.Revision+1));
                    Require(command.Kind==CommandKind.ResolveKnockout&&command.Target==attack.Id&&command.Combat.Choice==choice,"Qualified result lacks exact KO response.");
                    // Detached disclosure controls, not executable gameplay witnesses.
                    var detached=CastingSimulation(session).Capture();detached.InventoryCombat=false;
                    var originalReceipt=detached.Receipts.Single(x=>x.Revision==attack.Revision);
                    var hidden=new Authority(originalReceipt.Principal,new[]{attack.AttackerId});
                    var ownedTarget=new Authority(originalReceipt.Principal,new[]{attack.AttackerId,attack.TargetId});
                    var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static;
                    var definitions=(System.Collections.IDictionary)typeof(ConnectedExpeditionSession).GetField("TacticalFactDefinitionsV1",flags).GetValue(null);
                    ExpeditionFactV1 Probe(Authority observation) {
                        var facts=new List<ExpeditionFactV1>();
                        typeof(ConnectedExpeditionSession).GetMethod("ProjectKnockoutFactV1",flags).Invoke(null,
                            new object[]{facts,definitions["move.id"],detached,command,observation,observation,null,false});
                        return facts.Single();
                    }
                    Require(!attack.Opportunity&&Probe(hidden).Availability==ExpeditionFactAvailabilityV1.Withheld
                        &&Probe(ownedTarget).Availability==ExpeditionFactAvailabilityV1.NotApplicable,
                        "Non-OA move absence escaped its current participant disclosure predicate.");
                    var fallback=typeof(ConnectedExpeditionSession).GetMethod("OwnsTacticalFactLifeV1",flags);
                    Require(!(bool)fallback.Invoke(null,new object[]{detached,command,hidden,hidden})
                        &&(bool)fallback.Invoke(null,new object[]{detached,command,ownedTarget,ownedTarget}),
                        "KO fallback confused its attack identity with the actual affected actor.");
                    foreach(var current in new[]{session,restored}) {
                        var sim=CastingSimulation(current);var before=Bytes(sim);
                        var fresh=current.AssessCommandV1(ExpeditionSeat.FerryOpponent,command,initial.Revision);AssertMovementFactShape(fresh,98);
                        Require(fresh.Admissible&&OperatorFact(fresh,"attack.id").Value.Identity==attack.Id
                            &&OperatorFact(fresh,"attack.original_revision").Value.Integer==attack.Revision
                            &&OperatorFact(fresh,"attack.pending.current").Value.Boolean==true
                            &&OperatorFact(fresh,"attack.knockout_chosen").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                            &&OperatorFact(fresh,"attack.incoming_damage.effective").Value.Integer==attack.Damage.Total
                            &&OperatorFact(fresh,"life.hp.current").Availability==ExpeditionFactAvailabilityV1.Withheld
                            &&before.SequenceEqual(Bytes(sim)),"Fresh KO facts rerolled, lost attack history or exposed target HP.");
                        Require(current.Submit(ExpeditionSeat.FerryOpponent,command).Response==ExpeditionResponse.Committed,"Actual source knockout response failed.");
                        var after=sim.Capture();before=Bytes(sim);var resolved=after.MeleeAttacks.Single(x=>x.Id==attack.Id);
                        var read=current.AssessCommandV1(ExpeditionSeat.FerryOpponent,command,after.Revision);AssertMovementFactShape(read,98);
                        Require(OperatorFact(read,"attack.id").Value.Identity==attack.Id
                            &&OperatorFact(read,"attack.original_revision").Value.Integer==attack.Revision
                            &&OperatorFact(read,"attack.resolving_revision").Value.Integer==after.Revision
                            &&OperatorFact(read,"attack.knockout_chosen").Value.Boolean==choice
                            &&OperatorFact(read,"attack.knockout_chosen").Causes.Single().OperationId==command.Id
                            &&OperatorFact(read,"attack.at").Value.Time==attack.At
                            &&resolved.Attack.SameAs(attack.Attack)&&resolved.Damage.Total==attack.Damage.Total
                            &&resolved.PressInstruction==attack.PressInstruction
                            &&OperatorFact(read,"attack.resolved_at.historical").Availability==ExpeditionFactAvailabilityV1.NotRetained
                            &&OperatorFact(read,"life.hp.current").Availability==ExpeditionFactAvailabilityV1.Withheld,
                            "KO response replaced original attack, confused cause/time or exposed private life.");
                        Require(before.SequenceEqual(Bytes(CastingSimulation(expected))),"Public KO continuation differs from retained qualified native outcome.");
                        Require(current.Submit(ExpeditionSeat.FerryOpponent,command).Response==ExpeditionResponse.Duplicate&&before.SequenceEqual(Bytes(sim)),"KO read/retry settled again.");
                        var stale=current.AssessCommandV1(ExpeditionSeat.FerryOpponent,command,after.Revision-1);
                        Require(stale.KnownFacts.All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Stale KO facts escaped.");
                        current.SetSeatEnabled(ExpeditionSeat.FerryOpponent,false);
                        Require(current.AssessCommandV1(ExpeditionSeat.FerryOpponent,command,after.Revision).KnownFacts.Count==0,"Revoked KO history remained visible.");
                        current.SetSeatEnabled(ExpeditionSeat.FerryOpponent,true);
                    }
                    Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(restored)))
                        &&OperatorFactSignature(session.AssessCommandV1(ExpeditionSeat.FerryOpponent,command,CastingSimulation(session).Capture().Revision))
                            ==OperatorFactSignature(restored.AssessCommandV1(ExpeditionSeat.FerryOpponent,command,CastingSimulation(restored).Capture().Revision)),"KO facts differ after strict restore and replay.");
                }
            });
        }
    }
}
#endif
