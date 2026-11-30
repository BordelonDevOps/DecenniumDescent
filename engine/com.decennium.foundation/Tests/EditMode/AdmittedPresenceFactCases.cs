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
        private static ExpeditionAssessmentV1 ReadPresenceFacts(ConnectedExpeditionSession session,Command c)
        {
            var sim=CastingSimulation(session);var before=Bytes(sim);
            var read=session.AssessCommandV1(ExpeditionSeat.RecoveryOpponent,c,sim.Capture().Revision);
            Require(read.KnownFacts.Select(x=>x.Key).Distinct().Count()==65,"Presence fixed field shape incomplete.");
            foreach(var f in read.KnownFacts) {
                Require(f.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable&&f.Availability!=ExpeditionFactAvailabilityV1.Immediate,
                    "Presence projection failed or fabricated execution: "+f.Key+"/"+f.Availability);
                if(f.Key.StartsWith("presence.target.save.",StringComparison.Ordinal))Require(f.Availability==ExpeditionFactAvailabilityV1.Withheld
                    &&f.Value==null&&f.Values==null&&f.Instance==null&&f.Causes.Count==0,"Source owner learned private target save detail.");
            }
            Require(before.SequenceEqual(Bytes(sim)),"Presence assessment mutated native state.");return read;
        }
        private static void AddAdmittedPresenceFactCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_presence_facts_recovery_target_subsets_restore_recharge",()=> {
                const string source=PostRecoveryEncounterDefinition.Actor,hero=ConnectedExpeditionSession.Hero,ally=ConnectedExpeditionSession.Companion;
                var ready=EnterPostRecoveryExpedition(directory);
                for(int i=0;i<5&&ShortRestCapture(ready).Encounter.CurrentActor!=source;i++) {PostRecoveryChooseStance(ready);PostRecoveryEnd(ready);}
                Require(ShortRestCapture(ready).Encounter.CurrentActor==source,"Genuine Recovery source turn not reached.");
                PostRecoveryChooseStance(ready);
                string path=Path.Combine(directory,"presence-facts-before-use.ddsave");ready.Save(path);
                foreach(var targets in new[]{new[]{hero},new[]{ally},new[]{hero,ally}}) {
                    var session=NewPostRecoveryExpedition();session.Restore(path);
                    var restored=NewPostRecoveryExpedition();restored.Restore(path);
                    var c=new Command("presence-facts-use-"+targets.Length+"-"+targets[0],source,ShortRestCapture(session).Revision,
                        CommandKind.UseIntimidatingPresence,intimidatingPresence:new IntimidatingPresenceRequest(targets));
                    foreach(var current in new[]{session,restored}) {
                        var fresh=ReadPresenceFacts(current,c);
                        Require(fresh.Admissible&&fresh.ConditionalObligations.Count==0,"Fresh source use unavailable or invented retained future descriptor.");
                        PostRecoveryCommit(current,c);var paid=ShortRestCapture(current);var use=paid.FrightenedUses.Last();var read=ReadPresenceFacts(current,c);
                        Require(OperatorFact(read,"presence.use.id").Value.Identity==use.Id
                            &&OperatorFact(read,"presence.use.command_id").Causes.Single().OperationId==c.Id
                            &&OperatorFact(read,"presence.targets").Values.Select(x=>x.Identity).SequenceEqual(use.TargetIds)
                            &&OperatorFact(read,"presence.recharge.remaining.current").Value.Integer==3
                            &&OperatorFact(read,"presence.recharge.remaining.after_attempt").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                            &&read.ConditionalObligations.Single().Key=="presence.repeat_and_recharge",
                            "Presence use lost exact causal/list/current recharge separation.");
                        // Detached missing-history control only; never submitted or saved.
                        var missing=paid.Copy();missing.FrightenedUses=Array.Empty<FrightenedUseRecord>();
                        var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static;
                        var type=typeof(ConnectedExpeditionSession);var grant=(Authority)type.GetField("RecoveryOpponentGrant",flags).GetValue(null);
                        var receipt=missing.Receipts.Single(x=>x.Id==c.Id);
                        var descriptors=(ExpeditionConditionalObligationV1[])type.GetMethod("PresenceObligationsV1",flags)
                            .Invoke(null,new object[]{missing,c,grant,receipt});
                        var broken=(IReadOnlyList<ExpeditionFactV1>)type.GetMethod("ProjectTacticalAssessmentFactsV1",flags)
                            .Invoke(null,new object[]{missing,c,grant,grant,receipt,false,true,source,ExpeditionDecisionKind.None,""});
                        Require(descriptors.Length==0&&broken.Single(x=>x.Key=="presence.use.id").Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable
                            &&broken.Where(x=>x.Key.StartsWith("presence.target.save.",StringComparison.Ordinal)).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),
                            "Missing required Presence history invented a descriptor or private target disclosure.");
                        var fallback=(IReadOnlyList<ExpeditionFactV1>)type.GetMethod("UnavailableTacticalFactsV1",flags)
                            .Invoke(null,new object[]{CommandKind.UseIntimidatingPresence,ExpeditionFactAvailabilityV1.ProjectionUnavailable,true,true});
                        Require(fallback.Where(x=>x.Key.StartsWith("presence.target.save.",StringComparison.Ordinal)).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),
                            "Technical fallback changed fixed target-save privacy.");
                        var before=Bytes(CastingSimulation(current));
                        Require(current.Submit(ExpeditionSeat.RecoveryOpponent,c).Response==ExpeditionResponse.Duplicate
                            &&before.SequenceEqual(Bytes(CastingSimulation(current))),"Presence duplicate spent or rolled again.");
                        var end=new Command("presence-facts-end",source,paid.Revision,CommandKind.EndRegularTurn,paid.Encounter.CurrentTurnId);
                        PostRecoveryCommit(current,end);
                        for(int i=0;i<5&&ShortRestCapture(current).Encounter.CurrentActor!=source;i++) {PostRecoveryChooseStance(current);PostRecoveryEnd(current);}
                        var after=ShortRestCapture(current);var recharge=after.AbilityRecharges.Single(x=>x.ActorId==source&&x.AbilityId==FrightenedProfile.SourceId);
                        Require(after.Encounter.CurrentActor==source&&recharge.Remaining==2,"Native own-start recharge did not progress.");
                        read=ReadPresenceFacts(current,c);
                        Require(OperatorFact(read,"presence.use.local_start").Value.Integer==use.LocalStart
                            &&OperatorFact(read,"presence.recharge.remaining.current").Value.Integer==2
                            &&OperatorFact(read,"presence.recharge.last_local_start.current").Value.Integer==recharge.LastLocalStart,
                            "Current recharge was reconstructed as original use or rebound its local start.");
                        var endRead=current.AssessCommandV1(ExpeditionSeat.RecoveryOpponent,end,after.Revision);
                        Require(OperatorFact(endRead,"presence.recharge.remaining.current").Value.Integer==2,
                            "EndRegularTurn incorrectly required automatic-defender identity for owned Recovery recharge.");
                        Require(current.AssessCommandV1(ExpeditionSeat.Player,c,after.Revision).KnownFacts.Count==0,"Player inherited source receipt rights.");
                        Require(current.AssessCommandV1(ExpeditionSeat.RecoveryOpponent,c,after.Revision-1).KnownFacts.All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),
                            "Stale Presence read disclosed retained values.");
                        current.SetSeatEnabled(ExpeditionSeat.RecoveryOpponent,false);
                        Require(current.AssessCommandV1(ExpeditionSeat.RecoveryOpponent,c,after.Revision).KnownFacts.Count==0,"Revoked source retained receipt access.");
                        current.SetSeatEnabled(ExpeditionSeat.RecoveryOpponent,true);
                    }
                    Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(restored)))
                        &&OperatorFactSignature(ReadPresenceFacts(session,c))==OperatorFactSignature(ReadPresenceFacts(restored,c)),"Presence restore/replay diverged.");
                }
            });
            cases.Add("int05_presence_facts_automatic_defender_has_no_observation_grant",()=> {
                var session=FrightenedArrival();var state=ShortRestCapture(session);var use=state.FrightenedUses.Single();
                var command=new Command(use.CommandId,use.ActorId,use.Revision-1,CommandKind.UseIntimidatingPresence,
                    intimidatingPresence:new IntimidatingPresenceRequest(use.TargetIds));
                var bytes=Bytes(CastingSimulation(session));
                var read=session.AssessDefenderCommandV1(LaterDefenderController.DefenderAuthority(),command,state.Revision);
                Require(read.Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted&&read.KnownFacts.Count==65
                    &&read.KnownFacts.Where(x=>!x.Key.StartsWith("clock.",StringComparison.Ordinal)).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld)
                    &&read.ConditionalObligations.Count==0&&bytes.SequenceEqual(Bytes(CastingSimulation(session))),
                    "Trusted defender acquired source-seat observation rights or repeat execution.");
            });
        }
    }
}
#endif
