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
        private static void AssertInteractionCatalogComplete(ConnectedExpeditionSession live,string actor)
        {
            var sim=CastingSimulation(live);var before=Bytes(sim);
            var catalog=live.DescribeCommandsV1(ExpeditionSeat.Player,actor,sim.Capture().Revision);
            var descriptions=catalog.Operations.Where(d=>d.Kind==CommandKind.Interact).ToArray();
            Require(descriptions.Length==12,"Interact catalog lost fixed variants.");
            foreach(var d in descriptions)foreach(var e in d.Examples)
                Require(e.Assessment.Disposition!=ExpeditionAssessmentDispositionV1.ProjectionUnavailable,
                    "Intermediate interaction diagnostic missing: "+d.VariantKey+"/"+sim.QueryCommand(CastingAuthority(),e.Command).Code);
            Require(before.SequenceEqual(Bytes(sim)),"Intermediate interaction catalog mutated state.");
        }
        private static void InteractionExecute(ConnectedExpeditionSession live,Func<ConnectedExpeditionSession> factory,
            string directory,string actor,string variant)
        {
            AssertInteractionCatalogComplete(live,actor);
            var example=PhysicalDescription(live,actor,variant).Examples.Single();
            string path=Path.Combine(directory,"interaction-"+ShortRestCapture(live).Revision+"-"+variant+".ddsave");
            live.Save(path);var replay=factory();replay.Restore(path);ExecuteCatalogPair(live,replay,ExpeditionSeat.Player,example);
        }
        private static void AddAdmittedInteractionCatalogCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_interaction_catalog_trap_generated_lifecycle_restore",()=>{
                var live=ConnectedExpeditionSession.StartWithFishingTrap();const string actor=ConnectedExpeditionSession.Companion;
                const string hero=ConnectedExpeditionSession.Hero;
                Snapshot State()=>ShortRestCapture(live);
                void Execute(string variant)=>InteractionExecute(live,ConnectedExpeditionSession.StartWithFishingTrap,directory,actor,variant);
                void Advance(int seconds)=>ClericCommit(live,hero,CommandKind.AdvanceClock,x:seconds,y:1);
                foreach(string variant in new[]{"trap.pause","trap.pause-retrieval","trap.cancel"})
                    Require(PhysicalDescription(live,actor,variant).ConditionalObligations.Any(o=>o.ConsequenceCode==ExpeditionObligationConsequenceV1.CancelFutureWorkerBooking),
                        "Trap pause/cancel omitted future worker release.");
                var before=State();var set=PhysicalDescription(live,actor,"trap.set");
                Require(set.KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.ReservedWorkDuration).Amount.Time==new RuleTime(300)
                    &&set.KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.ReservedInventory).Amount.UnitId==SharedFishingTrapFixture.BaitUnit
                    &&set.KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.ScheduledCheckDelay).Amount.Time==new RuleTime(3300)
                    &&set.KnownCosts.All(c=>c.Kind!=ExpeditionCostKindV1.Action),"Trap source duration, native bait unit or Action cost changed.");
                Require(PhysicalDescription(live,actor,"trap.resume").KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.ReservedWorkDuration).Amount==null,
                    "Missing setup labor invented remaining work.");
                Execute("trap.set");var started=State();
                Require(started.RuleClock==before.RuleClock&&started.RandomState==before.RandomState
                    &&started.FishingTrapAttempts.Single().CheckDueAt==before.RuleClock.AddSeconds(3300),"Trap initiation advanced clock/RNG or moved its check.");
                Advance(120);Execute("trap.pause");
                Require(PhysicalDescription(live,actor,"trap.resume").KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.ReservedWorkDuration).Amount.Time==new RuleTime(180),
                    "Resume did not deduct actual public labor.");
                Execute("trap.resume");Execute("trap.cancel");var cancelled=State().FishingTrapAttempts.Single();
                Require(cancelled.Status==FishingTrapAttemptStatus.Cancelled&&cancelled.SetupLabor==new RuleTime(120)&&!cancelled.OpportunityCommitted,
                    "Cancellation lost labor or committed future opportunity.");
                Execute("trap.set");var due=State().FishingTrapAttempts.Last().CheckDueAt;
                Advance(120);Execute("trap.pause");Advance(60);Execute("trap.resume");Advance(180);
                Require(State().FishingTrapAttempts.Last().OpportunityCommitted&&State().FishingTrapAttempts.Last().CheckDueAt==due,
                    "Paused setup moved original check or failed to commit at 300 labor.");
                Advance(2940);Require(State().FishingTrapAttempts.Last().CheckResolvedAt==due,"Real scheduled trap check did not settle.");
                var retrieve=PhysicalDescription(live,actor,"trap.retrieve");
                Require(retrieve.Examples.Single().Command.Inventory.Amount==default(RuleQuantity)
                    &&retrieve.Parameters.Single(p=>p.ParameterPath=="Command.Inventory.Amount").Dimension==ExpeditionQuantityDimensionV1.CommandScalar,
                    "Retrieval sentinel became an invented physical quantity.");
                Execute("trap.retrieve");Advance(10);Execute("trap.pause-retrieval");var paused=State().FishingTrapRetrievals.Single();
                Require(State().FishingReceiveLocations.Single(r=>r.Id==paused.DestinationId).ReservedByRetrievalId==paused.Id
                    &&PhysicalDescription(live,actor,"trap.resume-retrieval").KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.ReservedWorkDuration).Amount.Time==new RuleTime(290),
                    "Paused retrieval released its receiver or lost exact remaining labor.");
                Execute("trap.resume-retrieval");string path=Path.Combine(directory,"interaction-retrieval-pending.ddsave");live.Save(path);
                var replay=ConnectedExpeditionSession.StartWithFishingTrap();replay.Restore(path);
                Advance(290);ClericCommit(replay,hero,CommandKind.AdvanceClock,x:290,y:1);
                Require(State().FishingTrapRetrievals.Single().Status==FishingTrapRetrievalStatus.Complete
                    &&State().FishingReceiveLocations.Single(r=>r.Id==paused.DestinationId).ReservedByRetrievalId==""
                    &&Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(replay))),"Generated retrieval settlement/save continuation diverged.");
                live.Save(Path.Combine(directory,"interaction-trap-complete.ddsave"));
            });
            cases.Add("int05_interaction_catalog_cache_generated_interrupt_open",()=>{
                var live=ConnectedExpeditionSession.Start();const string hero=ConnectedExpeditionSession.Hero;
                Snapshot State()=>ShortRestCapture(live);
                void Execute(string variant)=>InteractionExecute(live,()=>ConnectedExpeditionSession.Start(),directory,hero,variant);
                void Advance(int seconds)=>ClericCommit(live,hero,CommandKind.AdvanceClock,x:seconds,y:1);
                ClericCommit(live,hero,CommandKind.BeginWorldStep,"walk",x:1);Advance(2);
                ClericCommit(live,hero,CommandKind.BeginWorldStep,"walk",y:1);Advance(2);
                var tool=new Command("interaction.catalog.tools",hero,State().Revision,CommandKind.HandlePortableEquipment,SupplyCacheFixture.ToolsId,
                    inventory:new InventoryRequest(new RuleQuantity(1),handling:HandlingKind.Retrieve));
                CommitVialRoute(live,tool);Advance(1);
                var before=State();var pick=PhysicalDescription(live,hero,"cache.pick");
                Require(pick.KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.Action).Amount.Integer==1
                    &&pick.KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.ReservedWorkDuration).Amount.Time==new RuleTime(6),
                    "Ordinary cache pick omitted Action or six-second work.");
                Execute("cache.pick");Require(State().RuleClock==before.RuleClock&&State().RandomState==before.RandomState,"Pick initiation advanced clock/RNG.");
                Advance(2);Execute("cache.interrupt");
                Require(State().SupplyCacheAttempts.Single().Status==SupplyCacheAttemptStatus.Interrupted
                    &&State().RandomState==before.RandomState&&State().WorldIntervals.Single(w=>w.ActorId==hero).ActionSpent,
                    "Cache interruption returned Action, rolled early or lost actual outcome.");
                Advance(6);
                for(int n=0;n<12&&live.View(ExpeditionSeat.Player).Cache.Locked;n++){Execute("cache.pick");Advance(6);}
                Require(!live.View(ExpeditionSeat.Player).Cache.Locked,"Actual generated tool attempts did not unlock cache.");
                var open=PhysicalDescription(live,hero,"cache.open");before=State();
                Require(open.KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.HandlingElapsedTime).Amount.Time==new RuleTime(1),"Ordinary cache opening lost one second.");
                Execute("cache.open");Require(live.View(ExpeditionSeat.Player).Cache.Open&&State().RuleClock==before.RuleClock.AddSeconds(1),"Generated cache opening did not pay actual handling time.");
                live.Save(Path.Combine(directory,"interaction-cache-open.ddsave"));
            });
            cases.Add("int05_interaction_catalog_remote_domains_and_host_limits",()=>{
                const string actor=ConnectedExpeditionSession.Companion;const string hero=ConnectedExpeditionSession.Hero;
                var live=ConnectedExpeditionSession.StartWithFishingTrap();var sim=CastingSimulation(live);
                var unavailable=PhysicalDescription(live,actor,"trap.abandon");
                Require(unavailable.Support==ExpeditionOperationSupportV1.HostUnavailable&&unavailable.Examples.Count==0&&unavailable.KnownCosts.Count==0,
                    "Host-unavailable abandonment invented execution or costs.");
                var key=PhysicalDescription(live,hero,"cache.key");
                Require(key.Support==ExpeditionOperationSupportV1.HostUnavailable&&key.Examples.Count==0&&key.KnownCosts.Count==0,"Key route invented executable support.");
                Require(PhysicalDescription(ConnectedExpeditionSession.Start(),actor,"trap.set").Support==ExpeditionOperationSupportV1.NotSelected,
                    "Unselected trap profile acquired support.");
                InteractionExecute(live,ConnectedExpeditionSession.StartWithFishingTrap,directory,actor,"trap.set");
                ClericCommit(live,hero,CommandKind.AdvanceClock,x:1,y:2);
                InteractionExecute(live,ConnectedExpeditionSession.StartWithFishingTrap,directory,actor,"trap.pause");
                ClericCommit(live,actor,CommandKind.BeginWorldStep,"walk",x:1);ClericCommit(live,hero,CommandKind.AdvanceClock,x:6,y:1);
                Require(!live.View(ExpeditionSeat.Player).FishingTrap.ObservedLocally,"Remote producer did not leave observation range.");
                var retrieve=PhysicalDescription(live,actor,"trap.retrieve");
                Require(retrieve.Parameters.Single(p=>p.ParameterPath=="Command.Target").Alternatives.Single().Identity==SharedFishingTrapFixture.TrapId
                    &&retrieve.Parameters.Single(p=>p.ParameterPath=="Command.Inventory.Destination").Alternatives.Count==0&&retrieve.Examples.Count==0,
                    "Remote target was pruned or retrieval bypassed established local selector.");
                Require(PhysicalDescription(live,actor,"trap.resume").KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.ReservedWorkDuration).Amount.Time==new RuleTime(599,2),
                    "Remote public half-second labor was hidden or rounded.");
                var before=Bytes(sim);long revision=sim.Capture().Revision;
                AssertInteractionCatalogComplete(live,actor);
                Require(live.DescribeCommandsV1(ExpeditionSeat.Player,actor,revision-1).Operations.Count==0,"Stale catalog disclosed current targets.");
                live.SetSeatEnabled(ExpeditionSeat.Player,false);
                Require(live.DescribeCommandsV1(ExpeditionSeat.Player,actor,revision).Operations.Count==0&&before.SequenceEqual(Bytes(sim)),"Revoked catalog leaked or mutated state.");
            });
        }
    }
}
#endif
