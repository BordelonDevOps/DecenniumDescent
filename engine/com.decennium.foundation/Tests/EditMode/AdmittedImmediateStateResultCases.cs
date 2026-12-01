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
        private static ExpeditionSubmissionV1 SubmitStateResultV1(ConnectedExpeditionSession session,ExpeditionSeat seat,
            Command command,string directory,params string[] required)
        {
            var sim=CastingSimulation(session);var before=sim.Capture();
            string stem=Path.Combine(directory,"state-result-"+before.Revision+"-"+command.Kind);
            session.Save(stem+"-before.ddsave");
            var result=session.SubmitCommandV1(seat,command);var after=sim.Capture();var bytes=Bytes(sim);
            Require(result.Disposition==ExpeditionSubmissionDispositionV1.Committed,"Actual state result did not commit: "+command.Kind);
            foreach(string key in required)Require(ResultFactV1(result,key).Availability==ExpeditionFactAvailabilityV1.Immediate,
                "Required actual field missing: "+command.Kind+"/"+key+"/"+ResultFactV1(result,key).Availability);
            foreach(var fact in result.Facts.Where(x=>x.Availability==ExpeditionFactAvailabilityV1.Immediate)) {
                Require(fact.Causes.Single().OperationId==command.Id&&fact.Causes.Single().Revision==after.Revision,"Actual field lost transaction identity.");
                string key=fact.Key;var selected=key.EndsWith(".before",StringComparison.Ordinal)?before:after;
                string subject=fact.Instance?.SubjectId??command.Actor;
                if(key=="life.hp.before"||key=="life.hp.after")Require(fact.Value.Integer==selected.Lives.Single(x=>x.ActorId==subject).Hp,"HP interval differs from actual state.");
                if(key=="life.hp.delta.actual")Require(fact.Value.Integer==(long)after.Lives.Single(x=>x.ActorId==subject).Hp-before.Lives.Single(x=>x.ActorId==subject).Hp,"HP delta is not the actual interval.");
                if(key=="life.dead.before"||key=="life.dead.after")Require(fact.Value.Boolean==selected.Lives.Single(x=>x.ActorId==subject).Dead,"Death interval differs from actual state.");
                if(key=="life.temporary_hp.before"||key=="life.temporary_hp.after")Require(fact.Value.Integer==selected.Lives.Single(x=>x.ActorId==subject).TemporaryHp,"Temporary HP interval differs from actual state.");
                if(key=="life.temporary_hp.delta.actual")Require(fact.Value.Integer==(long)after.Lives.Single(x=>x.ActorId==subject).TemporaryHp-before.Lives.Single(x=>x.ActorId==subject).TemporaryHp,"Temporary HP delta differs.");
                if(key.Contains(".action-spent."))Require(fact.Value.Boolean==selected.WorldIntervals.Single(x=>x.ActorId==command.Actor).ActionSpent,"Magic Action interval differs.");
                if(key.StartsWith("advancement.rp.",StringComparison.Ordinal))Require(fact.Value.Integer==selected.ResonancePools.Single(x=>x.ActorId==command.Actor).Current,"Resonance interval differs.");
                if(key.StartsWith("advancement.rp-maximum.",StringComparison.Ordinal))Require(fact.Value.Integer==selected.ResonancePools.Single(x=>x.ActorId==command.Actor).Maximum,"Resonance maximum differs.");
            }
            var history=session.ExplainResultV1(seat,command,after.Revision);
            foreach(string key in required)Require(ExplanationFactV1(history,key).Availability==ExpeditionFactAvailabilityV1.NotRetained,
                "Receipt explanation invented original interval: "+key);
            string signature=DiscoverySignature(result);session.Save(stem+"-after.ddsave");
            session.Restore(stem+"-before.ddsave");
            var old=session.Submit(seat,command);
            Require(old.Response==result.Legacy.Response&&old.Revision==result.Legacy.Revision&&bytes.SequenceEqual(Bytes(CastingSimulation(session))),"Detailed state fields changed legacy effects.");
            session.Restore(stem+"-after.ddsave");
            Require(DiscoverySignature(history)==DiscoverySignature(session.ExplainResultV1(seat,command,after.Revision)),"Restore changed receipt explanation.");
            Require(session.SubmitCommandV1(seat,command).Disposition==ExpeditionSubmissionDispositionV1.Duplicate
                &&bytes.SequenceEqual(Bytes(CastingSimulation(session)))&&signature==DiscoverySignature(result),"Retry changed state or retained result.");
            return result;
        }
        private static void AddAdmittedImmediateStateResultCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_immediate_state_presence_seal_and_target_privacy",()=> {
                string path=CatalogInput(directory,"2026-11-23-int05-admitted-command-surface/presence-facts/before-recovery-presence.ddsave",
                    "121d57bedcceb073be80a14c388018aaa8e8a91fe150f6d12afb866005c82615","state-presence");
                var live=NewPostRecoveryExpedition();live.Restore(path);
                var command=ReadCombatCatalog(live,ExpeditionSeat.RecoveryOpponent,PostRecoveryEncounterDefinition.Actor)
                    .Operations.Single(x=>x.VariantKey=="presence.recovery-source").Examples.First().Command;
                var result=SubmitStateResultV1(live,ExpeditionSeat.RecoveryOpponent,command,directory,"presence.recharge.remaining.after_attempt");
                Require(ResultFactV1(result,"presence.recharge.remaining.after_attempt").Value.Integer==3,"Presence did not expose its actual assigned recharge.");
                path=CatalogInput(directory,"2026-11-23-int05-admitted-command-surface/boundary-facts/seal-before.ddsave",
                    "54fc97d2e7ee3ceea76a2737392594870fd2cdb345d2e7327735eacd167509fa","state-seal");
                live=NewFerryExpedition();live.Restore(path);
                var sealCatalog=ReadCombatCatalog(live,ExpeditionSeat.Player,ConnectedExpeditionSession.Companion);
                var distantClub=sealCatalog.Operations.Single(x=>x.VariantKey=="cleric.club-pickup").Examples.Single();
                Require(distantClub.Assessment.Diagnostic?.Code==ExpeditionConstraintCodeV1.RequestUnavailable
                    &&distantClub.Assessment.Diagnostic.Stage==null&&distantClub.Assessment.InitialEligibility==null
                    &&distantClub.Assessment.CommitFeasibility==null,"Hidden club cell disclosed a range origin or assessment stage.");
                var meal=sealCatalog.Operations.Single(x=>x.VariantKey=="portable.pickup").Examples.Single(x=>x.Command.Target==TestOnlyHavenMealProfile.MealLotId).Assessment;
                Require(meal.Diagnostic?.Code==ExpeditionConstraintCodeV1.RequestUnavailable&&meal.Diagnostic.Stage==null
                    &&meal.InitialEligibility==null&&meal.CommitFeasibility==null,"Meal counter origin disclosed private geometry.");
                Require(sealCatalog.Operations.Single(x=>x.VariantKey=="reinforcement.begin").Examples.Single().Assessment.Diagnostic?.Code==ExpeditionConstraintCodeV1.WorkStateRequired,
                    "Owned retained reinforcement lost its already-attempted explanation.");
                Require(sealCatalog.Operations.Single(x=>x.VariantKey=="rest.long").Examples.Single().Assessment.Diagnostic?.Code==ExpeditionConstraintCodeV1.ContextRequired,
                    "Public berth/own position mismatch lost its context explanation.");
                command=sealCatalog.Operations.Single(x=>x.VariantKey=="seal.tear-ordinary").Examples.Single().Command;
                result=SubmitStateResultV1(live,ExpeditionSeat.Player,command,directory,"seal.torn.after_attempt");
                Require(ResultFactV1(result,"seal.torn.after_attempt").Value.Boolean==true,"Actual seal tear disappeared.");
                path=CatalogInput(directory,"2026-11-23-int05-admitted-command-surface/melee-assessment/public-ferry-before-claw.ddsave",
                    "5a1eab68c3d484823a333012f58c29c3c42e9fbd59f40c16118a80abf6ae1f54","state-claw");
                live=NewFerryExpedition();live.Restore(path);
                command=ReadCombatCatalog(live,ExpeditionSeat.FerryOpponent,FerryWraithProfile.Actor).Operations.Single(x=>x.VariantKey=="attack.ferry-claw").Examples.First(x=>x.Assessment.Admissible).Command;
                result=SubmitStateResultV1(live,ExpeditionSeat.FerryOpponent,command,directory);
                Require(result.Facts.Where(x=>x.Key.StartsWith("life.",StringComparison.Ordinal)&&!x.Key.StartsWith("life.event.",StringComparison.Ordinal)).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Creature control disclosed its target's private life.");
            });
            cases.Add("int05_immediate_state_ordinary_observation_cancel",()=> {
                string path=CatalogInput(directory,"2026-11-23-int05-admitted-command-surface/observation-facts/before-ordinary-observation.ddsave",
                    "0943a8d14fb82c4b9e31c9c6767faebd5598cdfb2e3f26206b396fdd5744c596","state-observation");
                var live=ConnectedExpeditionSession.Start();live.Restore(path);
                foreach(var pair in new[]{(ConnectedExpeditionSession.Hero,"hide"),(ConnectedExpeditionSession.Companion,"search")}) {
                    var examples=ExplorationDescription(live,pair.Item1,pair.Item2+".ordinary").Examples;
                    var command=examples.First(x=>x.Assessment.Admissible).Command;
                    var result=SubmitStateResultV1(live,ExpeditionSeat.Player,command,directory,pair.Item2+".attempt.status.after_attempt");
                    Require(ResultFactV1(result,pair.Item2+".attempt.status.after_attempt").Value.Code=="Pending","Ordinary start was not pending.");
                    command=ExplorationDescription(live,pair.Item1,pair.Item2+".cancel").Examples.Single().Command;
                    result=SubmitStateResultV1(live,ExpeditionSeat.Player,command,directory,pair.Item2+".attempt.status.after_attempt");
                    Require(ResultFactV1(result,pair.Item2+".attempt.status.after_attempt").Value.Code=="Cancelled","Ordinary cancellation lost its actual status.");
                }
            });
            cases.Add("int05_immediate_state_bishop_action_intervals",()=> {
                string path=CatalogInput(directory,"2026-11-23-int05-admitted-command-surface/magic-catalog/CONNECTED_SAVES.zip",
                    "23b40f7e24cb4ff4216e7f79cabb1b0d42782c701b46f28dafaa224fd5553da2","state-bishop-funded",
                    "focused/cases/int05_magic_catalog_generated_bishop_invocation_consecrate/magic-funded.ddsave");
                var session=NewWorkControlExpedition();session.Restore(path);ReachClericOwnSlot(session);
                SubmitStateResultV1(session,ExpeditionSeat.Player,MagicExample(session,"UseHealingRite.native",c=>c.Target==ClericRpProfile.Actor&&c.HealingRite==null),directory,
                    "rite.action-spent.before","rite.action-spent.after");
                session.Restore(path);ReachClericOwnSlot(session);
                SubmitStateResultV1(session,ExpeditionSeat.Player,MagicExample(session,"UseDivineInvocation.native",c=>c.DivineInvocation.TargetIds.Count==2&&c.DivineInvocation.CurePreference==RadianceCurePreference.None),directory,
                    "invocation.action-spent.before","invocation.action-spent.after");
                ClericCommit(session,ConnectedExpeditionSession.Hero,CommandKind.AdvanceClock,x:6,y:1);
                SubmitStateResultV1(session,ExpeditionSeat.Player,MagicExample(session,"UseConsecrate.native"),directory,
                    "consecrate.action-spent.before","consecrate.action-spent.after");
            });
            cases.Add("int05_immediate_state_earned_magic_and_resonance",()=> {
                const string hero=ConnectedExpeditionSession.Hero;
                var session=EarnClericObjective(false,selected:NewWorkControlExpedition());
                CommitVialRoute(session,MagicExample(session,"AwardCharacterMilestone.native",c=>c.Target==ClericMilestoneDeclaration.FixedId));
                SubmitStateResultV1(session,ExpeditionSeat.Player,MagicExample(session,"advance.cleric2"),directory,
                    "advancement.rp.before","advancement.rp.after","advancement.rp-maximum.before","advancement.rp-maximum.after");
                ReachClericOwnSlot(session);
                SubmitStateResultV1(session,ExpeditionSeat.Player,MagicExample(session,"cast.guidance",c=>c.Target==hero),directory,"cast.action-spent.before","cast.action-spent.after");
                ClericCommit(session,hero,CommandKind.AdvanceClock,x:6,y:1);
                SubmitStateResultV1(session,ExpeditionSeat.Player,MagicExample(session,"cast.detect-magic"),directory,"cast.action-spent.before","cast.action-spent.after");
                ClericCommit(session,hero,CommandKind.AdvanceClock,x:6,y:1);
                SubmitStateResultV1(session,ExpeditionSeat.Player,MagicExample(session,"FocusDetectedAura.native"),directory,"aura.focus.action-spent.before","aura.focus.action-spent.after");
                SubmitStateResultV1(session,ExpeditionSeat.Player,MagicExample(session,"EndSpellConcentration.native"),directory,"concentration.end.action-spent.before","concentration.end.action-spent.after");
                ClericCommit(session,hero,CommandKind.AdvanceClock,x:6,y:1);
                SubmitStateResultV1(session,ExpeditionSeat.Player,MagicExample(session,"GroundCastingStrain.native"),directory,"ground.action-spent.before","ground.action-spent.after");
            });
        }
    }
}
#endif
