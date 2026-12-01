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
        private static ExpeditionCommandDescriptionV1 ExplorationDescription(ConnectedExpeditionSession session,string actor,string variant)
        {
            var sim=CastingSimulation(session);var before=Bytes(sim);var s=sim.Capture();
            var catalog=session.DescribeCommandsV1(ExpeditionSeat.Player,actor,s.Revision);
            Require(catalog.Disposition==ExpeditionCatalogDispositionV1.ProjectionUnavailable,"Incomplete Player catalog claimed completion.");
            Require(before.SequenceEqual(Bytes(sim)),"Exploration catalog changed state.");
            var description=catalog.Operations.Single(d=>d.VariantKey==variant);
            foreach(var e in description.Examples)Require(e.Assessment.Disposition!=ExpeditionAssessmentDispositionV1.ProjectionUnavailable,
                "Exploration example projection failed: "+variant+"/"+e.Command.X+","+e.Command.Y);
            for(int i=1;i<description.Examples.Count;i++)Require(CommandCanonicalOrderV1.Compare(description.Examples[i-1].Command,description.Examples[i].Command)<0,
                "Exploration examples not canonical and distinct.");
            return description;
        }
        private static RuleTime CatalogExpectedWait(RuleTime end,RuleTime start)
            =>new RuleTime(checked(end.Numerator*start.Denominator-start.Numerator*end.Denominator),checked(end.Denominator*start.Denominator));
        private static void CatalogClock(ConnectedExpeditionSession session,int numerator,int denominator=1)
        {
            var s=CastingSimulation(session).Capture();
            Require(session.SubmitSessionCommand(new Command("exploration-clock-"+s.Revision,ConnectedExpeditionSession.Hero,s.Revision,
                CommandKind.AdvanceClock,x:numerator,y:denominator)).Response==ExpeditionResponse.Committed,"Exploration clock command failed.");
        }
        private static void AddAdmittedExplorationCatalogCases(Dictionary<string,Action> cases,string directory)
        {
            const string hero=ConnectedExpeditionSession.Hero,ally=ConnectedExpeditionSession.Companion;
            cases.Add("int05_exploration_catalog_fractional_world_run_suspend_restore",()=> {
                var live=NewWorkControlExpedition();var restored=NewWorkControlExpedition();
                Snapshot State()=>CastingSimulation(live).Capture();var origin=State();
                var walk=ExplorationDescription(live,hero,"world.walk");AssertFerryEmptyCatalog(walk);
                Require(walk.Examples.Count==4&&walk.Examples.Select(e=>e.Command.X+","+e.Command.Y).OrderBy(x=>x)
                    .SequenceEqual(new[]{"-1,0","0,-1","0,1","1,0"}.OrderBy(x=>x)),"World cardinal domain pruned denied directions.");
                var blocked=walk.Examples.Single(e=>e.Command.X==-1&&e.Command.Y==0);
                Require(!blocked.Assessment.Admissible&&blocked.Assessment.Diagnostic.Code==ExpeditionConstraintCodeV1.PathUnavailable,
                    "Declared blocked boundary lost its independently public explanation.");
                var farSeal=ExplorationDescription(live,ally,"seal.tear-ordinary").Examples.Single();
                Require(!farSeal.Assessment.Admissible&&farSeal.Assessment.Diagnostic.Code==ExpeditionConstraintCodeV1.RangeConstraint,
                    "Visible distant seal lost its independently public range explanation.");
                var east=walk.Examples.Single(e=>e.Command.X==1&&e.Command.Y==0);
                Require(east.KnownCosts.Single().Trigger==ExpeditionCostTriggerV1.NativeWorldEdgeProgress
                    &&east.KnownCosts.Single().Amount.Quantity==new RuleQuantity(5),"Full edge cost became immediate spending or wrong terrain cost.");
                ExecuteCatalogPair(live,restored,ExpeditionSeat.Player,east);
                Require(State().RuleClock==origin.RuleClock&&State().WorldTraversals.Single().DistanceFeet==default(RuleQuantity),"Beginning edge granted distance/time.");
                foreach(var session in new[]{live,restored})CatalogClock(session,1,7);
                var partial=State().WorldTraversals.Single(e=>e.ActorId==hero);
                Require(partial.DistanceFeet>default(RuleQuantity)&&partial.DistanceFeet<new RuleQuantity(5),"Native fractional movement not reached.");
                ExecuteCatalogPair(live,restored,ExpeditionSeat.Player,ExplorationDescription(live,hero,"world.suspend").Examples.Single());
                foreach(var session in new[]{live,restored})CatalogClock(session,6);
                Require(State().WorldTraversals.Single().DistanceFeet==partial.DistanceFeet,"Suspended clock spent fractional movement.");
                string path=Path.Combine(directory,"exploration-catalog-partial.ddsave");live.Save(path);restored.Restore(path);
                Require(!ExplorationDescription(live,hero,"world.resume-waiting-running-activity").Examples.Any(),"Suspended walking edge became waiting-running variant.");
                ExecuteCatalogPair(live,restored,ExpeditionSeat.Player,ExplorationDescription(live,hero,"world.resume-suspended").Examples.Single());
                foreach(var session in new[]{live,restored})CatalogClock(session,3);
                Require(State().WorldTraversals.Length==0,"Actual resumed edge did not finish.");
                var run=ExplorationDescription(live,hero,"world.run-declared");
                Require(run.Examples.Count==4&&run.KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.Action).Amount.Integer==1,
                    "Unpaid running did not describe native conditional Dash payment.");
                ExecuteCatalogPair(live,restored,ExpeditionSeat.Player,run.Examples.Single(e=>e.Command.X==-1&&e.Command.Y==0));
                var paid=ExplorationDescription(live,hero,"world.run-declared");
                Require(paid.Examples.All(e=>!e.Assessment.Admissible&&e.Assessment.Diagnostic.Code==ExpeditionConstraintCodeV1.ActorBusy),
                    "Existing own edge lost its precise busy explanation or allowed a duplicate traversal.");
                Require(paid.KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.Action).Amount.Integer==0
                    &&!ExplorationDescription(live,hero,"world.run-predeclared").Examples.Any(),"Already paid Dash charged again or declared run duplicated denial variant.");
                foreach(var session in new[]{live,restored})CatalogClock(session,3);
                Require(Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(restored)))
                    &&State().Actors.Single(a=>a.Id==hero).X==origin.Actors.Single(a=>a.Id==hero).X,"Generated running continuation diverged.");
                var older=ConnectedExpeditionSession.Start();var unavailable=ExplorationDescription(older,hero,"world.run-predeclared");
                Require(unavailable.Support==ExpeditionOperationSupportV1.NotSelected&&unavailable.Examples.Count==4
                    &&unavailable.Examples.All(e=>!e.Assessment.Admissible)&&unavailable.KnownCosts.Count==0,"Old host gained running permission.");
            });
            cases.Add("int05_exploration_catalog_ordinary_search_hide_cancel_and_due",()=> {
                string path=CatalogInput(directory,"2026-11-23-int05-admitted-command-surface/observation-facts/before-ordinary-observation.ddsave",
                    "0943a8d14fb82c4b9e31c9c6767faebd5598cdfb2e3f26206b396fdd5744c596","catalog-ordinary-before");
                foreach(bool cancel in new[]{true,false}) {
                    var live=ConnectedExpeditionSession.Start();live.Restore(path);var restored=ConnectedExpeditionSession.Start();restored.Restore(path);
                    var initial=CastingSimulation(live).Capture();var hd=ExplorationDescription(live,hero,"hide.ordinary");
                    var due=initial.WorldSchedule.Start(initial.WorldIntervals.Single(a=>a.ActorId==hero).LastStart+initial.WorldSchedule.Order.Count);
                    Require(hd.Examples.Single().Command.Target==live.View(ExpeditionSeat.Player).Observation.HideStartId
                        &&hd.KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.PendingProcedureWait).Amount.Time==CatalogExpectedWait(due,initial.RuleClock)
                        &&hd.ConditionalObligations.Single().Key=="observation.due_check","Ordinary Hide token/wait/future due check changed.");
                    ExecuteCatalogPair(live,restored,ExpeditionSeat.Player,hd.Examples.Single());
                    var sd=ExplorationDescription(live,ally,"search.ordinary");var s=CastingSimulation(live).Capture();
                    var range=s.ObservationProfiles.Single(p=>p.ActorId==ally).SearchRangeFeet;var anchor=s.ExplorationSearch.Definition.Anchor;
                    int expected=0;for(int y=0;y<s.ObservationMapHeight;y++)for(int x=0;x<s.ObservationMapWidth;x++)
                        if(5L*Math.Max(Math.Abs((long)x-anchor.X),Math.Abs((long)y-anchor.Y))<=range)expected++;
                    Require(sd.Examples.Count==expected&&sd.Examples.All(e=>e.Command.Guidance==null),"Search pruned public candidate cells or elected ordinary Guidance.");
                    var searchDue=WorldActivityIntervalRecord.EndAt(s.WorldSchedule,s.WorldActivityIntervals.Single(a=>a.ActorId==ally).IntervalIndex);
                    Require(sd.KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.PendingProcedureWait).Amount.Time==CatalogExpectedWait(searchDue,s.RuleClock),
                        "Ordinary Search wait rounded or used tactical deadline.");
                    ExecuteCatalogPair(live,restored,ExpeditionSeat.Player,sd.Examples.Single(e=>e.Command.X==1&&e.Command.Y==0));
                    Require(CastingSimulation(live).Capture().RuleClock==initial.RuleClock,"Starting observation advanced time.");
                    string pending=Path.Combine(directory,"catalog-ordinary-pending-"+cancel+".ddsave");live.Save(pending);restored.Restore(pending);
                    Require(!ExplorationDescription(live,hero,"hide.ordinary").Examples.Any()
                        &&!ExplorationDescription(live,ally,"search.ordinary").Examples.Any(),"Pending procedure fabricated a new start.");
                    if(cancel) {
                        foreach(var pair in new[]{(hero,"hide.cancel"),(ally,"search.cancel")}) {
                            var description=ExplorationDescription(live,pair.Item1,pair.Item2);
                            Require(description.KnownCosts.Count==0&&description.ConditionalObligations.Count==0,"Cancellation acquired payment/refund or a future check.");
                            ExecuteCatalogPair(live,restored,ExpeditionSeat.Player,description.Examples.Single());
                        }
                        Require(CastingSimulation(live).Capture().RuleClock==initial.RuleClock
                            &&CastingSimulation(live).Capture().RandomState==initial.RandomState,"Cancellation advanced clock or rolled.");
                    } else foreach(var session in new[]{live,restored})CatalogClock(session,6);
                    var after=CastingSimulation(live).Capture();
                    Require(after.ExplorationHide.Pending==null&&after.ExplorationSearch.Pending==null
                        &&Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(restored))),"Actual ordinary completion/cancellation diverged after restore.");
                }
            });
            cases.Add("int05_exploration_catalog_reinforcement_approach_restore",()=> {
                var live=StartVialScenario(NewWorkControlExpedition());
                ClericCommit(live,ally,CommandKind.BeginWorldStep,"walk",-1);CatalogClock(live,6);
                ClericCommit(live,hero,CommandKind.BeginWorldStep,"walk",-1);CatalogClock(live,12);
                string path=Path.Combine(directory,"catalog-reinforcement-before.ddsave");live.Save(path);
                var restored=NewWorkControlExpedition();restored.Restore(path);var before=CastingSimulation(live).Capture();
                var begin=ExplorationDescription(live,ally,"reinforcement.begin");
                Require(begin.Examples.Single().Command.Target==before.Reinforcement.Definition.Id&&begin.KnownCosts.Count==0
                    &&begin.ConditionalObligations.Select(o=>o.Key).SequenceEqual(new[]{"reinforcement.end_round_admission","travel.future_progress"}),
                    "Fresh approach lacked immutable target/future admission or invented a new payment.");
                Require(!ExplorationDescription(live,hero,"reinforcement.begin").Examples.Any(),"Hero acquired companion approach selection.");
                ExecuteCatalogPair(live,restored,ExpeditionSeat.Player,begin.Examples.Single());
                var begun=CastingSimulation(live).Capture();
                Require(begun.RuleClock==before.RuleClock&&begun.RandomState==before.RandomState&&begun.Reinforcement.Admission==null,
                    "Beginning approach advanced clock or granted admission initiative.");
                ExecuteCatalogPair(live,restored,ExpeditionSeat.Player,ExplorationDescription(live,ally,"world.suspend").Examples.Single());
                path=Path.Combine(directory,"catalog-reinforcement-paused.ddsave");live.Save(path);restored.Restore(path);
                ExecuteCatalogPair(live,restored,ExpeditionSeat.Player,ExplorationDescription(live,ally,"world.resume-suspended").Examples.Single());
                foreach(var session in new[]{live,restored}) {
                    ClericGuard(session,hero);ClericCommit(session,hero,CommandKind.TacticalStep,session.View(ExpeditionSeat.Player).TurnId,y:2);
                    ClericDefender(session);ClericEnd(session,hero);ClericDefender(session);
                    var after=CastingSimulation(session).Capture();Require(after.Reinforcement.Admission!=null&&after.Reinforcement.Arrival!=null
                        &&after.Reinforcement.Joined!=null,"Generated approach did not reach real end-round admission.");
                }
                Require(Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(restored))),"Restored approach/admission diverged.");
            });
            cases.Add("int05_exploration_catalog_tactical_guidance_hide_restore",()=> {
                var ready=CastingFirstOwnTurn();const string cleric=ClericRpProfile.Actor;
                CommitVialRoute(ready,new Command("catalog-hide-benefit",cleric,ShortRestCapture(ready).Revision,CommandKind.CastKnownSpell,hero,
                    spellCast:new SpellCastRequest("guidance",willingTarget:true)));
                ClericEnd(ready,cleric);ClericGuard(ready,hero);
                ClericCommit(ready,hero,CommandKind.TacticalStep,ready.View(ExpeditionSeat.Player).TurnId,1,1);ClericDefender(ready);
                ClericCommit(ready,hero,CommandKind.TacticalStep,ready.View(ExpeditionSeat.Player).TurnId,2,0);ClericDefender(ready);
                string path=Path.Combine(directory,"catalog-guided-hide-before.ddsave");ready.Save(path);
                foreach(bool guided in new[]{false,true}) {
                    var live=NewCastingExpedition();live.Restore(path);var restored=NewCastingExpedition();restored.Restore(path);
                    var before=ShortRestCapture(live);var description=ExplorationDescription(live,hero,guided?"hide.tactical-guidance":"hide.tactical-decline");
                    Require(description.Examples.Count==1&&description.KnownCosts.Single().Kind==ExpeditionCostKindV1.Action
                        &&description.ConditionalObligations.Count==0,"Tactical Hide fabricated ordinary wait/check or lost its election.");
                    ExecuteCatalogPair(live,restored,ExpeditionSeat.Player,description.Examples.Single());
                    var after=ShortRestCapture(live);Require(after.RuleClock==before.RuleClock&&after.ObservationActions.Length==before.ObservationActions.Length+1,
                        "Generated Hide lost actual action record or advanced clock.");
                    if(!guided)Require(after.GuidanceUses.Length==before.GuidanceUses.Length,"Declined Guidance was consumed.");
                    // Guidance consumption for Hide depends on its actual check. The public
                    // descriptor never forecasts that private branch or its roll.
                }
            });
            cases.Add("int05_exploration_catalog_tactical_guidance_search_restore",()=> {
                string path=CatalogInput(directory,"2026-11-23-int05-admitted-command-surface/observation-facts/before-guided-search.ddsave",
                    "5729ddb56d66bec7372b2a9a0b955f637e0d2be5e1fdaf499527265cf2b5bd33","catalog-guided-before");
                var live=NewCastingExpedition();live.Restore(path);var restored=NewCastingExpedition();restored.Restore(path);
                var before=CastingSimulation(live).Capture();string actor=before.Encounter.CurrentActor;
                var decline=ExplorationDescription(live,actor,"search.tactical-decline");var guided=ExplorationDescription(live,actor,"search.tactical-guidance");
                Require(decline.Examples.Count>0&&guided.Examples.Count==decline.Examples.Count
                    &&decline.Examples.All(e=>e.Command.Guidance==null)&&decline.RequiredAbsentPayloads.Contains("Command.Guidance")
                    &&guided.RequiredPresentPayloads.SequenceEqual(new[]{"Command.Guidance"})&&!guided.RequiredAbsentPayloads.Contains("Command.Guidance"),
                    "Guidance variants lost explicit absence/election or public candidate cells.");
                Require(guided.Parameters.Single(p=>p.ParameterPath=="Command.Guidance.EffectId").Alternatives.Single().Identity
                    ==before.SpellEffects.Single(e=>e.Present&&e.SpellId=="guidance"&&e.TargetId==actor&&e.ExpiresAt>before.RuleClock).Id,
                    "Guidance domain not bound to actual own live benefit.");
                ExecuteCatalogPair(live,restored,ExpeditionSeat.Player,guided.Examples.Single(e=>e.Command.X==2&&e.Command.Y==0));
                var after=CastingSimulation(live).Capture();Require(after.GuidanceUses.Length==before.GuidanceUses.Length+1
                    &&after.GuidanceUses.Last().CheckKind==GuidanceCheckKind.Search&&after.RuleClock==before.RuleClock,"Generated tactical Search did not consume actual Guidance at its check.");
                Require(!ExplorationDescription(live,actor,"search.tactical-guidance").Examples.Any(),"Consumed Guidance remained selectable.");
            });
        }
    }
}
#endif
