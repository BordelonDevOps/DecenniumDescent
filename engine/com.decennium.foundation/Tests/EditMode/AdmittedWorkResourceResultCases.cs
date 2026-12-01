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
        private static void CheckWorkResultV1(ExpeditionSubmissionV1 result,Snapshot before,Snapshot after)
        {
            string id=ResultFactV1(result,"work.id").Value.Identity;
            foreach(string side in new[]{"before_attempt","after_attempt"}) {
                var s=side=="before_attempt"?before:after;
                var fill=s.WaterFills.SingleOrDefault(x=>x.Id==id);var mine=s.MiningAttempts.SingleOrDefault(x=>x.Id==id);
                var formula=s.FormulaWork.SingleOrDefault(x=>x.Id==id);var order=s.ManufacturingOrders.SingleOrDefault(x=>x.Id==id);
                bool present=fill!=null||mine!=null||formula!=null||order!=null;
                foreach(string name in new[]{"status","labor","retained","remaining"}) {
                    var fact=ResultFactV1(result,"work."+name+"."+side);
                    Require(fact.Availability==(present?ExpeditionFactAvailabilityV1.Immediate:ExpeditionFactAvailabilityV1.NotApplicable),"Wrong work interval availability: "+fact.Key);
                    if(!present) {Require(fact.Value==null&&fact.Causes.Count==0,"Missing pre-start work acquired a payload.");continue;}
                    if(name=="status") {
                        string status=fill!=null?fill.Status.ToString():mine!=null?mine.Status.ToString():formula!=null?formula.Status.ToString():order.Status.ToString();
                        Require(fact.Value.Code==status,"Work interval lost exact native status.");
                    } else {
                        var progress=formula?.Work??order?.Work;
                        RuleTime expected=fill!=null?(name=="remaining"?new RuleTime(60*fill.Progress.Denominator-fill.Progress.Numerator,fill.Progress.Denominator):fill.Progress)
                            :mine!=null?(name=="remaining"?new RuleTime(mine.DurationSeconds*mine.WorkDone.Denominator-mine.WorkDone.Numerator,mine.WorkDone.Denominator):mine.WorkDone)
                            :name=="labor"?progress.Labor:name=="retained"?progress.Retained:progress.Remaining;
                        Require(fact.Value.Time==expected,"Work interval changed exact labor/retention/remaining.");
                    }
                }
            }
        }
        private static void AddAdmittedWorkResourceResultCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_work_results_fractional_fill_controls_restore",()=> {
                var live=NewWorkControlExpedition();const string actor=ConnectedExpeditionSession.Companion;
                Command C(CommandKind kind,string target)=>new Command("result-fill."+live.View(ExpeditionSeat.Player).Revision,actor,live.View(ExpeditionSeat.Player).Revision,kind,target);
                var start=new Command("result-fill-start",actor,0,CommandKind.StartWaterFill,TestOnlyFillingPolicy.SupplyId,
                    inventory:new InventoryRequest(new RuleQuantity(1,2),TestOnlyFillingPolicy.CompanionSkinId));
                var before=CastingSimulation(live).Capture();var result=SubmitStateResultV1(live,ExpeditionSeat.Player,start,directory,"work.status.after_attempt","work.remaining.after_attempt");
                var after=CastingSimulation(live).Capture();CheckWorkResultV1(result,before,after);
                string id=after.WaterFills.Single().Id;
                CommitVialRoute(live,new Command("result-fill-half",ConnectedExpeditionSession.Hero,after.Revision,CommandKind.AdvanceClock,x:1,y:2));
                foreach(var kind in new[]{CommandKind.PauseWaterFill,CommandKind.ResumeWaterFill,CommandKind.CancelWaterFill}) {
                    before=CastingSimulation(live).Capture();var command=C(kind,id);
                    result=SubmitStateResultV1(live,ExpeditionSeat.Player,command,directory,"work.status.before_attempt","work.status.after_attempt","work.labor.before_attempt","work.labor.after_attempt",
                        "work.retained.before_attempt","work.retained.after_attempt","work.remaining.before_attempt","work.remaining.after_attempt");
                    after=CastingSimulation(live).Capture();CheckWorkResultV1(result,before,after);
                    Require(ResultFactV1(result,"work.labor.after_attempt").Value.Time==new RuleTime(1,2)
                        &&ResultFactV1(result,"work.remaining.after_attempt").Value.Time==new RuleTime(119,2),"Control invented labor or rounded fractional work.");
                }
                Require(after.RandomState==before.RandomState&&after.WaterFills.Single().Status==WaterFillStatus.Cancelled
                    &&after.Work.Reservations.Where(x=>x.JobId==id).All(x=>x.ConsumedAmount==default),"Cancelled half-fill drew RNG or transferred liquid.");
            });
            cases.Add("int05_work_results_connected_management_and_quality",()=> {
                var live=NewWorkControlExpedition();var legacy=NewWorkControlExpedition();int jobs=0,economy=0;
                foreach(var command in QualityWalkthrough()) {
                    if(command.Kind==CommandKind.AdvanceClock||command.Kind==CommandKind.EndFixedEncounter) {CommitVialRoute(live,command);CommitVialRoute(legacy,command);continue;}
                    var before=CastingSimulation(live).Capture();var seat=command.Actor==ConnectedExpeditionSession.FirstOpponent?ExpeditionSeat.FirstOpponent:ExpeditionSeat.Player;
                    var result=live.SubmitCommandV1(seat,command);var old=legacy.Submit(seat,command);var after=CastingSimulation(live).Capture();
                    Require(result.Disposition==ExpeditionSubmissionDispositionV1.Committed&&old.Response==result.Legacy.Response
                        &&Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(legacy))),"Management result changed actual legacy transaction: "+command.Kind);
                    if(result.Facts.Any(x=>x.Key=="work.status.after_attempt")) {
                        CheckWorkResultV1(result,before,after);
                        if(command.Kind==CommandKind.StartMining||command.Kind==CommandKind.StartFormulaResearch||command.Kind==CommandKind.StartManufacturing) {
                            jobs++;Require(ResultFactV1(result,"work.labor.after_attempt").Value.Time==default(RuleTime),"New job invented productive labor.");
                        }
                        if(command.Kind==CommandKind.StartMining)Require(ResultFactV1(result,"actor.hp.before_attempt").Value.Integer==before.Lives.Single(x=>x.ActorId==command.Actor).Hp
                            &&ResultFactV1(result,"actor.hp.after_attempt").Value.Integer==after.Lives.Single(x=>x.ActorId==command.Actor).Hp,"Mining actor interval differs.");
                    }
                    if(command.Kind==CommandKind.StartMining||command.Kind==CommandKind.StartFormulaResearch||command.Kind==CommandKind.StartManufacturing) {
                        string checkpoint=Path.Combine(directory,"work-control-branch-"+after.Revision+".ddsave");live.Save(checkpoint);
                        string id=ResultFactV1(result,"work.id").Value.Identity;
                        CommitVialRoute(live,new Command("resource-half."+after.Revision,ConnectedExpeditionSession.Hero,after.Revision,CommandKind.AdvanceClock,x:1,y:2));
                        var kinds=command.Kind==CommandKind.StartMining?new[]{CommandKind.PauseMining,CommandKind.ResumeMining}
                            :command.Kind==CommandKind.StartFormulaResearch?new[]{CommandKind.PauseFormulaWork,CommandKind.ResumeFormulaWork,CommandKind.CancelFormulaWork}
                            :new[]{CommandKind.PauseManufacturing,CommandKind.ResumeManufacturing,CommandKind.CancelManufacturing};
                        foreach(var kind in kinds) {
                            var controlBefore=CastingSimulation(live).Capture();
                            var control=new Command("resource-control."+controlBefore.Revision,command.Actor,controlBefore.Revision,kind,id);
                            var changed=SubmitStateResultV1(live,ExpeditionSeat.Player,control,directory,"work.status.before_attempt","work.status.after_attempt",
                                "work.labor.before_attempt","work.labor.after_attempt","work.retained.before_attempt","work.retained.after_attempt","work.remaining.before_attempt","work.remaining.after_attempt");
                            CheckWorkResultV1(changed,controlBefore,CastingSimulation(live).Capture());
                            Require(ResultFactV1(changed,"work.labor.after_attempt").Value.Time==new RuleTime(1,2)
                                &&ResultFactV1(changed,"work.retained.after_attempt").Value.Time==(command.Kind==CommandKind.StartManufacturing?default(RuleTime):new RuleTime(1,2)),
                                "Result flattened manufacturing phase loss into research/mining retained labor.");
                        }
                        live.Restore(checkpoint);
                        Require(Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(legacy))),"Restored branch changed original management route.");
                    }
                    string prefix=command.Kind==CommandKind.StartHavenAppraisal?"appraisal":command.Kind==CommandKind.StartHavenSale?"sale"
                        :command.Kind==CommandKind.StartExpeditionBill?"bill":command.Kind==CommandKind.StartNextCharterPlan?"plan":null;
                    if(prefix!=null) {
                        economy++;var status=ResultFactV1(result,prefix+".status.after_attempt");var remaining=ResultFactV1(result,prefix+".remaining.after_attempt");
                        Require(status.Availability==ExpeditionFactAvailabilityV1.Immediate&&status.Value.Code=="Working"
                            &&remaining.Availability==ExpeditionFactAvailabilityV1.Immediate&&remaining.Value.Time>default(RuleTime),"Management start lost actual work interval: "+prefix);
                        var history=live.ExplainResultV1(seat,command,after.Revision);
                        Require(ExplanationFactV1(history,status.Key).Availability==ExpeditionFactAvailabilityV1.NotRetained,"Management history invented start status.");
                    }
                }
                Require(jobs==3&&economy==4,"Connected route omitted work/economy families.");
                var view=live.View(ExpeditionSeat.Player);
                var quality=new Command("result-quality",ConnectedExpeditionSession.Companion,view.Revision,CommandKind.ResolveManufacturingQuality,view.DecisionId,x:(int)CraftQualityChoice.FullYield);
                var left=CastingSimulation(live).Capture();
                var actual=SubmitStateResultV1(live,ExpeditionSeat.Player,quality,directory,"work.status.before_attempt","work.status.after_attempt",
                    "manufacture.continuation.clock.before","manufacture.continuation.clock.after");
                var right=CastingSimulation(live).Capture();CheckWorkResultV1(actual,left,right);
                Require(ResultFactV1(actual,"work.status.before_attempt").Value.Code=="AwaitingChoice"
                    &&ResultFactV1(actual,"work.status.after_attempt").Value.Code=="Complete"
                    &&ResultFactV1(actual,"manufacture.continuation.clock.before").Value.Time==left.RuleClock
                    &&ResultFactV1(actual,"manufacture.continuation.clock.after").Value.Time==right.RuleClock,"Quality lost its real completion and continuation interval.");
                Require(right.AlchemyDoses.Length-left.AlchemyDoses.Length==6,"FullYield did not settle native six-dose output.");
            });
            AddPinnedMagicResourceResultCases(cases,directory);
        }
        private static void AddPinnedMagicResourceResultCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_work_results_pinned_earned_magic_restore",()=> {
                var pairs=new[]{
                ("focused/cases/int05_immediate_state_bishop_action_intervals/state-result-219-UseDivineInvocation-before.ddsave","f4c309209ceee337d9fd1d9e586c5af0eb0f8ee1b3a538452367b7185dc08e19","focused/cases/int05_immediate_state_bishop_action_intervals/state-result-219-UseDivineInvocation-after.ddsave","07f29e222b5f926a210c821d217fa98e7a5cd17b5c96f99a76e9beacff0d816b",new[]{"invocation.recharge.assigned"}),
                ("focused/cases/int05_immediate_state_bishop_action_intervals/state-result-219-UseHealingRite-before.ddsave","f4c309209ceee337d9fd1d9e586c5af0eb0f8ee1b3a538452367b7185dc08e19","focused/cases/int05_immediate_state_bishop_action_intervals/state-result-219-UseHealingRite-after.ddsave","fd0a5d2378218418b01e8e76fd14960a806c2f87bcd622c9b1b9f9ffc560a99d",new[]{"rite.interval.hp-before","rite.interval.hp-after"}),
                ("focused/cases/int05_immediate_state_bishop_action_intervals/state-result-221-UseConsecrate-before.ddsave","3afc4f173678415e8af6d94d0373eb0e1e54bfb4a10860c6ee34b0177f3e1b5b","focused/cases/int05_immediate_state_bishop_action_intervals/state-result-221-UseConsecrate-after.ddsave","6da0368cefdf93a8287adccf96d347da04d8f1d70e8f0f0af73c64318f141862",new[]{"consecrate.recharge.assigned"}),
                ("focused/cases/int05_immediate_state_earned_magic_and_resonance/state-result-217-AdvanceCharacterLevel-before.ddsave","007c1db942c438faa24baf02323d903cb93a2eb0d372abf5d1edc6ce24469998","focused/cases/int05_immediate_state_earned_magic_and_resonance/state-result-217-AdvanceCharacterLevel-after.ddsave","9f6854d330085b6e8b44407b41cab0edc802aaadb01f74ffecdb762b35ccbdd8",new[]{"advancement.at","advancement.hit-die.initial-spent"}),
                ("focused/cases/int05_immediate_state_earned_magic_and_resonance/state-result-223-FocusDetectedAura-before.ddsave","f5db0f86833569d7be7258a597d1825b4e787368bbc7776a8781137f9c17a5d2","focused/cases/int05_immediate_state_earned_magic_and_resonance/state-result-223-FocusDetectedAura-after.ddsave","003975b84e552be2af3becb09c1a0e9726bdc9a6b04b5eccbd88eccb38436e78",new[]{"aura.focus.cell-at-attempt"})
                };
                int index=0;
                foreach(var pair in pairs) {
                    string archive="2026-11-23-int05-admitted-command-surface/immediate-state-results/CONNECTED_SAVES.zip";
                    string beforePath=CatalogInput(directory,archive,pair.Item2,"resource-before-"+index,pair.Item1);
                    string afterPath=CatalogInput(directory,archive,pair.Item4,"resource-after-"+index,pair.Item3);index++;
                    var session=NewWorkControlExpedition();session.Restore(afterPath);
                    var expected=CastingSimulation(session).Capture();var bytes=Bytes(CastingSimulation(session));
                    var command=CommandHistory.Read(expected.Receipts.Single(x=>x.Revision==expected.Revision));
                    session.Restore(beforePath);var before=CastingSimulation(session).Capture();
                    var result=SubmitStateResultV1(session,ExpeditionSeat.Player,command,directory,pair.Item5);
                    Require(bytes.SequenceEqual(Bytes(CastingSimulation(session))),"New result changed pinned legacy gameplay state.");
                    if(command.Kind==CommandKind.UseHealingRite)Require(ResultFactV1(result,"rite.interval.hp-before").Value.Integer==before.Lives.Single(x=>x.ActorId==command.Target).Hp
                        &&ResultFactV1(result,"rite.interval.hp-after").Value.Integer==expected.Lives.Single(x=>x.ActorId==command.Target).Hp,"Rite interval differs from actual target life.");
                    if(command.Kind==CommandKind.UseDivineInvocation||command.Kind==CommandKind.UseConsecrate)
                        Require(ResultFactV1(result,pair.Item5[0]).Value.Integer==3,"Actual recharge assignment does not match sourced three starts.");
                    if(command.Kind==CommandKind.AdvanceCharacterLevel)Require(ResultFactV1(result,"advancement.at").Value.Time==expected.RuleClock
                        &&ResultFactV1(result,"advancement.hit-die.initial-spent").Value.Boolean==false,"Earned advancement lost timestamp or new unspent die.");
                    if(command.Kind==CommandKind.FocusDetectedAura) {
                        var aura=session.View(ExpeditionSeat.Player).Actors.Single(x=>x.Position.Id==command.Actor).Casting.Auras.Single(x=>x.ObservationId==command.Target);
                        Require(ResultFactV1(result,"aura.focus.cell-at-attempt").Value.GridCell.Value.Equals(new CombatCell(aura.X,aura.Y)),"Focus cell differs from authorized aura.");
                    }
                }
                Require(index==5,"Pinned magic inputs missing.");
            });
        }
    }
}
#endif
