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
        private static bool PhysicalOriginalIntervalV1(string key)=>key=="physical.inventory.createdOwnerId"||key=="physical.intake.attemptConsumedDelta"
            ||key=="physical.dose.recipientHpBefore"||key=="physical.dose.recipientHpAfter"||key=="physical.dose.intervalHpChange";

        private static ExpeditionSubmissionV1 SubmitPhysicalResultV1(ConnectedExpeditionSession session,Command command,string directory,bool restore=true)
        {
            var before=CastingSimulation(session).Capture();string stem=Path.Combine(directory,"physical-result-"+before.Revision+"-"+command.Kind);
            if(restore)session.Save(stem+"-before.ddsave");
            var result=session.SubmitCommandV1(ExpeditionSeat.Player,command);var after=CastingSimulation(session).Capture();
            Require(result.Disposition==ExpeditionSubmissionDispositionV1.Committed,"Physical result rejected actual operation: "+command.Kind);
            var bytes=Bytes(CastingSimulation(session));string signature=DiscoverySignature(result);
            var history=session.ExplainResultV1(ExpeditionSeat.Player,command,after.Revision);
            foreach(var field in history.Facts.Where(x=>x.Key.StartsWith("physical.",StringComparison.Ordinal))) {
                var actual=ResultFactV1(result,field.Key);
                bool captured=field.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentObservation||PhysicalOriginalIntervalV1(field.Key);
                if(!captured) {Require(DiscoverySignature(actual)==DiscoverySignature(field),"Original physical history/cause changed: "+field.Key);continue;}
                Require(actual.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval,"Fresh physical result kept assessment temporal meaning: "+field.Key);
                if(field.Availability==ExpeditionFactAvailabilityV1.Withheld||field.Availability==ExpeditionFactAvailabilityV1.NotApplicable) {
                    Require(actual.Availability==field.Availability&&actual.Value==null&&actual.Causes.Count==0,"Physical result widened disclosure or invented optional value: "+field.Key);continue;
                }
                Require(actual.Availability==ExpeditionFactAvailabilityV1.Immediate&&actual.Causes.Single().OperationId==command.Id
                    &&actual.Causes.Single().Revision==after.Revision,"Physical result lost actual transaction binding: "+field.Key);
                if(field.Availability==ExpeditionFactAvailabilityV1.ObservedCurrent)Require(DiscoverySignature(actual.Value)==DiscoverySignature(field.Value),"Physical post result differs from authorized current observation: "+field.Key);
                else Require(field.Availability==ExpeditionFactAvailabilityV1.NotRetained&&field.Value==null&&field.Causes.Count==0,"History fabricated original interval.");
            }
            var duplicate=session.SubmitCommandV1(ExpeditionSeat.Player,command);
            Require(duplicate.Disposition==ExpeditionSubmissionDispositionV1.Duplicate&&bytes.SequenceEqual(Bytes(CastingSimulation(session))),"Physical retry repeated native effects.");
            foreach(var fact in duplicate.Facts.Where(x=>PhysicalOriginalIntervalV1(x.Key)))
                Require(fact.Availability==ExpeditionFactAvailabilityV1.NotApplicable||fact.Availability==ExpeditionFactAvailabilityV1.Withheld,"Physical duplicate invented a new interval.");
            Require(duplicate.Facts.All(x=>x.Availability!=ExpeditionFactAvailabilityV1.Immediate),"Physical retry became a new transaction.");
            if(restore) {
                session.Save(stem+"-after.ddsave");session.Restore(stem+"-before.ddsave");
                var old=session.Submit(ExpeditionSeat.Player,command);
                Require(old.Response==result.Legacy.Response&&old.Revision==result.Legacy.Revision&&bytes.SequenceEqual(Bytes(CastingSimulation(session))),"Physical detail changed legacy state or RNG.");
                session.Restore(stem+"-after.ddsave");
                Require(DiscoverySignature(history)==DiscoverySignature(session.ExplainResultV1(ExpeditionSeat.Player,command,after.Revision)),"Strict restore changed physical history.");
            }
            Require(signature==DiscoverySignature(result),"Later reads changed immutable physical result.");return result;
        }

        private static void AddAdmittedPhysicalResultCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_physical_results_meal_portion_intake_restore",()=> {
                string path=CatalogInput(directory,"2026-11-23-int05-admitted-command-surface/management-catalog/CONNECTED_SAVES.zip",
                    "7b4a1e14c996ada98a71d60a57bc24f7a6901580b28eddf9c15f0b8c59658388","physical-meal","management-30.ddsave");
                var session=ConnectedExpeditionSession.Start();session.Restore(path);const string actor=ConnectedExpeditionSession.Companion;
                string meal=TestOnlyHavenMealProfile.MealLotId;
                var command=PhysicalDescription(session,actor,"inventory.portion-nutrition").Examples.Single(x=>x.Command.Target==meal&&x.Command.Inventory.Amount==new RuleQuantity(1,3)).Command;
                var result=SubmitPhysicalResultV1(session,command,directory);var state=CastingSimulation(session).Capture();
                string child=state.InventoryLots.Single(x=>x.ParentId==meal).LotId;
                Require(ResultFactV1(result,"physical.inventory.createdOwnerId").Value.Identity==actor
                    &&state.Work.Lots.Single(x=>x.Id==child).Amount==new RuleQuantity(1,3)&&state.Work.Lots.Single(x=>x.Id==meal).Amount==new RuleQuantity(1,3),"Portion lost original owner or conserved amount.");
                command=PhysicalDescription(session,actor,"intake.food").Examples.Single(x=>x.Command.Target==child&&x.Command.Inventory.Amount==new RuleQuantity(1,3)).Command;
                result=SubmitPhysicalResultV1(session,command,directory);
                Require(ResultFactV1(result,"physical.intake.attemptConsumedDelta").Availability==ExpeditionFactAvailabilityV1.NotApplicable,"Start intake invented prior claim.");
                ClericCommit(session,ConnectedExpeditionSession.Hero,CommandKind.AdvanceClock,x:150,y:1);
                var job=CastingSimulation(session).Capture().Intakes.Single(x=>x.LotId==child);
                command=PhysicalDescription(session,actor,"intake.interrupt").Examples.Single(x=>x.Command.Target==job.Id).Command;
                result=SubmitPhysicalResultV1(session,command,directory);state=CastingSimulation(session).Capture();
                Require(ResultFactV1(result,"physical.intake.attemptConsumedDelta").Value.Quantity==default(RuleQuantity)
                    &&ResultFactV1(result,"physical.intake.consumedAmount").Value.Quantity==new RuleQuantity(1,6)
                    &&ResultFactV1(result,"physical.intake.releasedAmount").Value.Quantity==new RuleQuantity(1,6)
                    &&state.Work.AvailableAmount(child)==new RuleQuantity(1,6),"Interrupt attributed earlier consumption to this command or lost untouched stock.");
            });
            cases.Add("int05_physical_results_cache_interrupt_and_trap_history",()=> {
                var session=ConnectedExpeditionSession.Start();const string hero=ConnectedExpeditionSession.Hero;
                void Advance(int seconds)=>ClericCommit(session,hero,CommandKind.AdvanceClock,x:seconds,y:1);
                ClericCommit(session,hero,CommandKind.BeginWorldStep,"walk",x:1);Advance(2);
                ClericCommit(session,hero,CommandKind.BeginWorldStep,"walk",y:1);Advance(2);
                var command=new Command("physical-tools",hero,CastingSimulation(session).Capture().Revision,CommandKind.HandlePortableEquipment,SupplyCacheFixture.ToolsId,
                    inventory:new InventoryRequest(new RuleQuantity(1),handling:HandlingKind.Retrieve));
                SubmitPhysicalResultV1(session,command,directory);Advance(1);
                command=PhysicalDescription(session,hero,"cache.pick").Examples.Single().Command;
                var first=SubmitPhysicalResultV1(session,command,directory);var pick=command;Advance(2);
                command=PhysicalDescription(session,hero,"cache.interrupt").Examples.Single().Command;
                var stopped=SubmitPhysicalResultV1(session,command,directory);
                Require(ResultFactV1(stopped,"physical.cache.attemptStatus").Value.Code=="Interrupted"
                    &&ResultFactV1(stopped,"physical.cache.pickAttemptId").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                    &&ResultFactV1(first,"physical.cache.attemptStatus").Value.Code=="Working","Interrupt lost old attempt or changed immutable start status.");
                Advance(6);command=PhysicalDescription(session,hero,"cache.pick").Examples.Single().Command;
                SubmitPhysicalResultV1(session,command,directory);
                Require(ExplanationFactV1(session.ExplainResultV1(ExpeditionSeat.Player,pick,CastingSimulation(session).Capture().Revision),"physical.cache.attemptStatus").Value.Code=="Interrupted","New active pick replaced exact original attempt.");
                session=ConnectedExpeditionSession.StartWithFishingTrap();string oldId=null;
                foreach(var operation in new[]{FishingTrapInteraction.Set,FishingTrapInteraction.Pause,FishingTrapInteraction.Resume,FishingTrapInteraction.Cancel,FishingTrapInteraction.Set}) {
                    var s=CastingSimulation(session).Capture();command=new Command("physical-trap."+s.Revision,ConnectedExpeditionSession.Companion,s.Revision,CommandKind.Interact,SharedFishingTrapFixture.TrapId,(int)operation);
                    var result=SubmitPhysicalResultV1(session,command,directory);
                    if(oldId==null)oldId=ResultFactV1(result,"physical.trap.attemptId").Value.Identity;
                    else if(operation==FishingTrapInteraction.Set)Require(ResultFactV1(result,"physical.trap.attemptId").Value.Identity!=oldId,"Second trap set reused old native attempt.");
                }
            });
            cases.Add("int05_physical_results_loose_dose_actual_hp_and_privacy",()=> {
                string path=CatalogInput(directory,"2026-11-23-int05-admitted-command-surface/dose-preservation-facts/saves/loose-dose-before-use.ddsave",
                    "8d5fa53fe3543dec2bf74976aa40434ba2717be7150994be6636991ac5545b76","physical-dose");
                var session=ConnectedExpeditionSession.Start();session.Restore(path);var before=CastingSimulation(session).Capture();
                var dose=before.AlchemyDoses.First();const string hero=ConnectedExpeditionSession.Hero;
                var command=new Command("physical-dose-use",hero,before.Revision,CommandKind.UseAlchemyDose,dose.Id,inventory:new InventoryRequest(new RuleQuantity(1),hero));
                var result=SubmitPhysicalResultV1(session,command,directory);var after=CastingSimulation(session).Capture();
                long left=before.Lives.Single(x=>x.ActorId==hero).Hp,right=after.Lives.Single(x=>x.ActorId==hero).Hp;
                Require(ResultFactV1(result,"physical.dose.recipientHpBefore").Value.Integer==left&&ResultFactV1(result,"physical.dose.recipientHpAfter").Value.Integer==right
                    &&ResultFactV1(result,"physical.dose.intervalHpChange").Value.Integer==right-left&&right>left,"Dose actual healing interval differs or has no positive witness.");
                Require(ResultFactV1(result,"physical.dose.currentSpent").Availability==ExpeditionFactAvailabilityV1.Withheld
                    &&!session.View(ExpeditionSeat.Player).Items.Any(x=>x.Id==dose.Id),"Spent loose-dose result widened current inventory visibility.");
                AssertDoseHistoryV1(session,command);
            });
            cases.Add("int05_physical_results_connected_route_legacy_parity",()=> {
                var session=NewWorkControlExpedition();var legacy=NewWorkControlExpedition();int physical=0;
                foreach(var command in QualityWalkthrough()) {
                    if(command.Kind==CommandKind.AdvanceClock||command.Kind==CommandKind.EndFixedEncounter||command.Actor==ConnectedExpeditionSession.FirstOpponent) {
                        CommitVialRoute(session,command);CommitVialRoute(legacy,command);continue;
                    }
                    var result=SubmitPhysicalResultV1(session,command,directory,false);CommitVialRoute(legacy,command);
                    physical+=result.Facts.Count(x=>x.Key.StartsWith("physical.",StringComparison.Ordinal)&&x.Availability==ExpeditionFactAvailabilityV1.Immediate);
                    Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(legacy))),"Physical result changed genuine connected gameplay.");
                }
                Require(physical>30,"Connected route omitted physical result coverage.");
                string path=Path.Combine(directory,"physical-connected-final.ddsave");session.Save(path);var restored=NewWorkControlExpedition();restored.Restore(path);
                Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(restored))),"Connected physical result route failed strict restore.");
            });
        }
    }
}
#endif
