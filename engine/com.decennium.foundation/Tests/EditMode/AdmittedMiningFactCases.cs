#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static ExpeditionAssessmentV1 ReadMiningFactsV1(ConnectedExpeditionSession session,Command c)
        {
            var sim=CastingSimulation(session);var before=Bytes(sim);var read=session.AssessCommandV1(ExpeditionSeat.Player,c,sim.Capture().Revision);
            Require(read.KnownFacts.Select(x=>x.Key).Distinct().Count()==40&&read.ConditionalObligations.Count==0
                &&read.KnownFacts.All(x=>x.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable&&x.Availability!=ExpeditionFactAvailabilityV1.Immediate),
                "Mining fact shape failed: "+c.Id+"/"+string.Join(",",read.KnownFacts.Where(x=>x.Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable).Select(x=>x.Key)));
            Require(before.SequenceEqual(Bytes(sim)),"Mining read mutated state.");return read;
        }
        private static IReadOnlyList<ExpeditionFactV1> ProbeMiningFactsV1(ConnectedExpeditionSession session,Command c,Snapshot state,Authority observation)
        {
            var type=typeof(ConnectedExpeditionSession);var owner=(Authority)type.GetField("PlayerGrant",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
            var receipt=state.Receipts.SingleOrDefault(x=>x.Id==c.Id&&x.Principal==owner.Principal);
            return (IReadOnlyList<ExpeditionFactV1>)type.GetMethod("ProjectMiningAssessmentFactsV1",BindingFlags.Static|BindingFlags.NonPublic)
                .Invoke(null,new object[]{state,c,observation,owner,receipt,false});
        }
        private static void AssertMiningLocalFactsV1(ConnectedExpeditionSession session,Command c)
        {
            var read=ReadMiningFactsV1(session,c);var state=CastingSimulation(session).Capture();var job=state.MiningAttempts.Single();
            Require(OperatorFact(read,"work.id").Value.Identity==job.Id&&OperatorFact(read,"work.status.current").Value.Code==job.Status.ToString()
                &&OperatorFact(read,"work.labor.current").Value.Time==job.WorkDone&&OperatorFact(read,"work.retained.current").Value.Time==job.WorkDone
                &&OperatorFact(read,"work.remaining.current").Value.Time==RuleTime.FromFraction(job.DurationSeconds*job.WorkDone.Denominator-job.WorkDone.Numerator,job.WorkDone.Denominator)
                &&OperatorFact(read,"mining.stage.current").Value.Code==MiningExtractionRules.Stage(job).ToString(),"Mining work values differ from retained native record.");
            var visible=read.KnownFacts.Where(x=>x.Key=="mining.visible_unit.category.current").ToArray();
            Require(OperatorFact(read,"mining.visible_unit.ids").Values.Select(x=>x.Identity).SequenceEqual(visible.Select(x=>x.Instance.SubjectId))
                &&visible.Select(x=>x.Instance.PublicOrdinal).SequenceEqual(Enumerable.Range(0,visible.Length)),"Mining units lost native projection order or exposed index gaps.");
            foreach(var f in read.KnownFacts.Where(x=>x.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentObservation))Require(f.Causes.Count==0,"Current mining outcome invented terminal receipt.");
            foreach(var f in read.KnownFacts.Where(x=>x.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval))Require(f.Availability==ExpeditionFactAvailabilityV1.NotRetained,"Assessment fabricated mining attempt interval.");
            if(job.ResolvedAt.HasValue) {
                Require(OperatorFact(read,"mining.check.first_die.current").Value.Integer==job.FirstDie
                    &&OperatorFact(read,"mining.check.first_die.current").IntegerWidth==ExpeditionIntegerWidthV1.Int32
                    &&OperatorFact(read,"mining.check.natural.current").Value.Integer==job.Natural
                    &&OperatorFact(read,"mining.check.modifier.current").Value.Integer==job.CheckModifier
                    &&OperatorFact(read,"mining.check.degree.current").Value.Code==job.Degree.ToString()
                    &&OperatorFact(read,"mining.check.resolved_at.current").Value.Time==job.ResolvedAt.Value,"Mining check changed native recorded values.");
                if(job.DiceSelection==MiningDiceSelection.Normal)Require(OperatorFact(read,"mining.check.second_die.current").Availability==ExpeditionFactAvailabilityV1.NotApplicable,"Absent second die became roll zero.");
                foreach(var f in read.KnownFacts.Where(x=>x.Key=="mining.visible_unit.received_lot.current"&&x.Value!=null))
                    Require(f.Value.Identity==state.MiningUnits.Single(x=>x.Id==f.Instance.SubjectId).ReceivedLotId,"Received lot identity changed.");
            } else Require(read.KnownFacts.Where(x=>x.Key.StartsWith("mining.check.")).All(x=>x.Availability==ExpeditionFactAvailabilityV1.NotApplicable),"Unresolved mining invented check result.");
        }
        private static void AddAdmittedMiningFactCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_mining_facts_work_controls_restore_replay_and_local_history",()=> {
                var session=NewWorkControlExpedition();var replay=NewWorkControlExpedition();var history=new List<Command>();
                foreach(var c in QualityWalkthrough().Take(15)) {CommitVialRoute(session,c);CommitVialRoute(replay,c);}
                Snapshot State()=>CastingSimulation(session).Capture();
                void Same()=>Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(replay))),"Mining deterministic replay diverged.");
                void Commit(Command c) {
                    ReadMiningFactsV1(session,c);CommitVialRoute(session,c);CommitVialRoute(replay,c);history.Add(c);Same();
                    AssertMiningLocalFactsV1(session,c);
                    Require(ReadMiningFactsV1(session,c).Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted,"Mining retry reran current eligibility.");
                }
                void Clock(int n,int d=1) {
                    var c=new Command("mining-facts-clock."+State().Revision,ConnectedExpeditionSession.Hero,State().Revision,CommandKind.AdvanceClock,x:n,y:d);
                    CommitVialRoute(session,c);CommitVialRoute(replay,c);Same();
                }
                void Restore(string label) {
                    string path=Path.Combine(directory,"mining-facts-"+label+".ddsave");session.Save(path);var prior=Bytes(CastingSimulation(session));
                    session=NewWorkControlExpedition();session.Restore(path);Require(prior.SequenceEqual(Bytes(CastingSimulation(session))),"Mining restore changed state.");Same();
                    foreach(var c in history)AssertMiningLocalFactsV1(session,c);
                }
                var start=QualityWalkthrough().Single(x=>x.Kind==CommandKind.StartMining);Commit(start);Clock(1,2);
                var job=State().MiningAttempts.Single();string actor=job.WorkerId;
                var initial=ReadMiningFactsV1(session,start);
                Require(OperatorFact(initial,"work.labor.current").Value.Time==new RuleTime(1,2)
                    &&OperatorFact(initial,"mining.committed_at.current").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                    &&OperatorFact(initial,"work.claim.remaining").Value.Quantity==State().MiningUnits.Single(x=>x.Id==job.SelectedUnitIds.Single()).MassPounds,
                    "Fractional setup committed removal early or changed its native claim.");Restore("working");
                var pause=new Command("mining-facts-pause",actor,State().Revision,CommandKind.PauseMining,job.Id);Commit(pause);
                Require(OperatorFact(ReadMiningFactsV1(session,pause),"work.booking.includes_future").Value.Boolean==false,"Paused mining retained a future worker booking.");Restore("paused");Clock(6);
                var resume=new Command("mining-facts-resume",actor,State().Revision,CommandKind.ResumeMining,job.Id);Commit(resume);
                Clock(job.SetupSeconds*2-1,2);
                Require(State().MiningAttempts.Single().WorkDone==new RuleTime(job.SetupSeconds)
                    &&OperatorFact(ReadMiningFactsV1(session,start),"mining.committed_at.current").Availability==ExpeditionFactAvailabilityV1.NotApplicable,"Setup boundary incorrectly counted positive removal.");
                Clock(1,2);Require(OperatorFact(ReadMiningFactsV1(session,resume),"mining.committed_at.current").Value.Time.HasValue,"Positive removal lost commitment.");Restore("committed");
                Clock((job.DurationSeconds-job.SetupSeconds)*2-1,2);job=State().MiningAttempts.Single();
                Require(job.Status==MiningAttemptStatus.Success&&job.ResolvedAt.HasValue,"Authored connected mining path changed outcome.");AssertMiningLocalFactsV1(session,start);Restore("complete");
                Require(history.All(c=>OperatorFact(ReadMiningFactsV1(session,c),"work.started_at").Causes.Single().OperationId==start.Id),"Control receipt replaced original mining start.");
                var current=ReadMiningFactsV1(session,start);var bookings=current.KnownFacts.Where(x=>x.Key=="work.booking.start").ToArray();
                Require(bookings.Length==2&&bookings.Select(x=>x.Instance.PublicOrdinal).SequenceEqual(new[]{0,1})
                    &&OperatorFact(current,"work.claim.consumed").Value.Quantity==default(RuleQuantity)
                    &&OperatorFact(current,"work.claim.released").Value.Quantity==State().MiningUnits.Single(x=>x.Id==job.SelectedUnitIds.Single()).MassPounds,
                    "Mining booking order or terminal release changed.");
                var retrieve=new Command("mining-facts-retrieve",actor,State().Revision,CommandKind.HandlePortableEquipment,job.SelectedUnitIds.Single(),
                    inventory:new InventoryRequest(new RuleQuantity(1),"",HandlingKind.Retrieve));CommitVialRoute(session,retrieve);CommitVialRoute(replay,retrieve);
                for(int i=0;i<2;i++) {
                    var walk=new Command("mining-facts-walk."+i,actor,State().Revision,CommandKind.BeginWorldStep,"walk",-1,0);
                    CommitVialRoute(session,walk);CommitVialRoute(replay,walk);Clock(6);
                }
                foreach(var c in history) {
                    var read=ReadMiningFactsV1(session,c);
                    Require(read.KnownFacts.Where(x=>x.Key.StartsWith("mining.visible_unit.")||x.Key.StartsWith("mining.check.")||x.Key=="mining.resolution.cause_id")
                        .All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld)&&OperatorFact(read,"work.status.current").Value.Code=="Success", "Remote observation disclosed mine details or erased authorized work history.");
                    var before=Bytes(CastingSimulation(session));Require(session.Submit(ExpeditionSeat.Player,c).Response==ExpeditionResponse.Duplicate&&before.SequenceEqual(Bytes(CastingSimulation(session))),"Mining exact retry repeated work or extraction.");
                }
                string remote=Path.Combine(directory,"mining-facts-remote.ddsave");session.Save(remote);var restored=NewWorkControlExpedition();restored.Restore(remote);session=restored;Same();ReadMiningFactsV1(session,start);
            });
            cases.Add("int05_mining_facts_predecessor_permissions_and_integrity",()=> {
                // Same genuine non-cleric profile and revision that exposed the five-path order drift.
                var orderSession=ConnectedExpeditionSession.StartWithFishingTrap();
                var set=new Command("mining-order-trap-set",ConnectedExpeditionSession.Companion,0,CommandKind.Interact,
                    SharedFishingTrapFixture.TrapId,(int)FishingTrapInteraction.Set);
                Require(orderSession.Submit(ExpeditionSeat.Player,set).Response==ExpeditionResponse.Committed,"Mining-order trap prefix failed.");
                string MiningPublicOrder(ConnectedExpeditionSession target) {
                    var beforeOrder=Bytes(CastingSimulation(target));var stateOrder=CastingSimulation(target).Capture();
                    var expectedUnits=new[]{SharedMiningFixture.UnitB,SharedMiningFixture.UnitA};
                    var wholeView=target.View(ExpeditionSeat.Player);var site=wholeView.MiningSite;
                    Require(wholeView.Items.Select(x=>x.Id).SequenceEqual(wholeView.Items.OrderBy(x=>x.Id,StringComparer.Ordinal).Select(x=>x.Id))
                        &&wholeView.Work.Select(x=>x.Kind+":"+x.Id).SequenceEqual(wholeView.Work.OrderBy(x=>x.Kind,StringComparer.Ordinal)
                            .ThenBy(x=>x.Id,StringComparer.Ordinal).Select(x=>x.Kind+":"+x.Id)),"Legacy item/work view is not in stable public identity order.");
                    Require(site!=null&&site.ObservedLocally&&site.Units.Select(x=>x.Id).SequenceEqual(expectedUnits),
                        "Public mining view is not in canonical visible identity order.");
                    var rows=new List<string>{System.Text.Json.JsonSerializer.Serialize(wholeView)};
                    foreach(string actorOrder in new[]{ConnectedExpeditionSession.Hero,ConnectedExpeditionSession.Companion}) {
                        var catalog=target.DescribeCommandsV1(ExpeditionSeat.Player,actorOrder,stateOrder.Revision);
                        var examples=catalog.Operations.Where(x=>x.Kind==CommandKind.StartMining).SelectMany(x=>x.Examples).ToArray();
                        Require(catalog.Disposition==ExpeditionCatalogDispositionV1.Available&&examples.Length>0,"Mining-order catalog is absent.");
                        foreach(var example in examples) {
                            var readOrder=example.Assessment;
                            Require(OperatorFact(readOrder,"mining.visible_unit.ids").Values.Select(x=>x.Identity).SequenceEqual(expectedUnits),
                                "Mining identity-list fact differs from public canonical order.");
                            var categories=readOrder.KnownFacts.Where(x=>x.Key=="mining.visible_unit.category.current").ToArray();
                            var statuses=readOrder.KnownFacts.Where(x=>x.Key=="mining.visible_unit.status.current").ToArray();
                            Require(categories.Select(x=>x.Instance.SubjectId).SequenceEqual(expectedUnits)
                                &&categories.Select(x=>x.Value.Identity).SequenceEqual(new[]{SharedMiningFixture.CategoryB,SharedMiningFixture.CategoryA})
                                &&categories.Select(x=>x.Instance.PublicOrdinal).SequenceEqual(new[]{0,1})
                                &&statuses.Select(x=>x.Instance.SubjectId).SequenceEqual(expectedUnits)
                                &&statuses.Select(x=>x.Instance.PublicOrdinal).SequenceEqual(new[]{0,1}),"Mining repeated facts changed identity/category/ordinal binding.");
                        }
                        rows.Add(System.Text.Json.JsonSerializer.Serialize(examples));
                    }
                    Require(beforeOrder.SequenceEqual(Bytes(CastingSimulation(target))),"Mining public-order reads changed canonical state.");
                    return string.Join("\n",rows);
                }
                var beforeRestoreOrder=MiningPublicOrder(orderSession);
                string orderPath=Path.Combine(directory,"mining-public-order-before-restore.ddsave");orderSession.Save(orderPath);
                var orderBytes=Bytes(CastingSimulation(orderSession));var restoredOrder=ConnectedExpeditionSession.StartWithFishingTrap();restoredOrder.Restore(orderPath);
                Require(orderBytes.SequenceEqual(Bytes(CastingSimulation(restoredOrder)))&&beforeRestoreOrder==MiningPublicOrder(restoredOrder),
                    "Mining public view/catalog/facts changed order after exact restore.");
                // Real zero-labor starts and interruptions cross the unpadded revision 9/10 boundary.
                void OrderCommit(Command c)=>Require(orderSession.Submit(ExpeditionSeat.Player,c).Response==ExpeditionResponse.Committed,"Legacy-order producer rejected "+c.Id);
                Snapshot OrderState()=>CastingSimulation(orderSession).Capture();
                const string orderActor=ConnectedExpeditionSession.Hero;
                OrderCommit(new Command("ordering.portion",orderActor,OrderState().Revision,CommandKind.PortionInventory,PortableKitFixture.Rations,
                    inventory:new InventoryRequest(new RuleQuantity(1,3))));
                string orderServing=OrderState().InventoryLots.Single(x=>x.ParentId==PortableKitFixture.Rations).LotId;
                OrderCommit(new Command("ordering.retrieve",orderActor,OrderState().Revision,CommandKind.HandlePortableEquipment,orderServing,
                    inventory:new InventoryRequest(new RuleQuantity(1),handling:HandlingKind.Retrieve)));
                Require(orderSession.SubmitSessionCommand(new Command("ordering.ready",orderActor,OrderState().Revision,CommandKind.AdvanceClock,x:6,y:1))
                    .Response==ExpeditionResponse.Committed,"Legacy-order intake preparation time failed.");
                for(int i=0;i<4;i++) {
                    OrderCommit(new Command("ordering.start."+i,orderActor,OrderState().Revision,CommandKind.StartIntake,orderServing,
                        inventory:new InventoryRequest(new RuleQuantity(1,3))));
                    string activeIntake=OrderState().Intakes.Single(x=>x.Status==IntakeStatus.Working).Id;
                    OrderCommit(new Command("ordering.stop."+i,orderActor,OrderState().Revision,CommandKind.InterruptIntake,activeIntake));
                }
                Require(OrderState().Intakes.Select(x=>x.Id).SequenceEqual(new[]{"inventory.5.intake","inventory.7.intake","inventory.9.intake","inventory.11.intake"})
                    &&OrdinaryInventory.Consumed(OrderState(),orderActor,NutritionKind.FoodPounds)==default(RuleQuantity),
                    "Legacy Work order witness lost its genuine crossing or consumed unworked food.");
                string workOrder=MiningPublicOrder(orderSession);var workBytes=Bytes(CastingSimulation(orderSession));
                string workPath=Path.Combine(directory,"legacy-work-order-before-restore.ddsave");orderSession.Save(workPath);
                var restoredWorkOrder=ConnectedExpeditionSession.StartWithFishingTrap();restoredWorkOrder.Restore(workPath);
                Require(workBytes.SequenceEqual(Bytes(CastingSimulation(restoredWorkOrder)))&&workOrder==MiningPublicOrder(restoredWorkOrder),
                    "Full legacy view and mining facts changed after the genuine intake-history restore.");
                var castingFactories=new Func<ConnectedExpeditionSession>[] {NewCastingExpedition,NewClericLongRestExpedition,NewPostRecoveryExpedition};
                for(int i=0;i<castingFactories.Length;i++) {
                    var castingOrder=castingFactories[i]();var castingBytes=Bytes(CastingSimulation(castingOrder));
                    string viewBefore=System.Text.Json.JsonSerializer.Serialize(castingOrder.View(ExpeditionSeat.Player));
                    string discoveryBefore=System.Text.Json.JsonSerializer.Serialize(castingOrder.DiscoverCastingCommands(ExpeditionSeat.Player,ConnectedExpeditionSession.Companion));
                    string castingPath=Path.Combine(directory,"legacy-casting-order-"+i+".ddsave");castingOrder.Save(castingPath);
                    var castingRestored=castingFactories[i]();castingRestored.Restore(castingPath);
                    Require(castingBytes.SequenceEqual(Bytes(CastingSimulation(castingOrder)))&&castingBytes.SequenceEqual(Bytes(CastingSimulation(castingRestored)))
                        &&viewBefore==System.Text.Json.JsonSerializer.Serialize(castingRestored.View(ExpeditionSeat.Player))
                        &&discoveryBefore==System.Text.Json.JsonSerializer.Serialize(castingRestored.DiscoverCastingCommands(ExpeditionSeat.Player,ConnectedExpeditionSession.Companion))
                        &&castingBytes.SequenceEqual(Bytes(CastingSimulation(castingRestored))),"Legacy full view/discovery identities changed after restore.");
                }
                var session=ConnectedExpeditionSession.Start();var start=QualityWalkthrough().Single(x=>x.Kind==CommandKind.StartMining);
                foreach(var c in QualityWalkthrough().Take(15))CommitVialRoute(session,c);
                var owner=(Authority)typeof(ConnectedExpeditionSession).GetField("PlayerGrant",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
                var narrow=new Authority(owner.Principal,new[]{ConnectedExpeditionSession.Companion});var state=CastingSimulation(session).Capture();
                var fresh=ProbeMiningFactsV1(session,start,state,narrow);
                Require(fresh.Where(x=>x.Key.StartsWith("work.claim.")&&x.Key!="work.claim.ids"||x.Key.StartsWith("mining.visible_unit.")||x.Key.StartsWith("mining.check."))
                    .All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Fresh missing inventory rights exposed protected applicability.");
                foreach(var c in QualityWalkthrough().Skip(15).Take(2))CommitVialRoute(session,c);
                state=CastingSimulation(session).Capture();AssertMiningLocalFactsV1(session,start);
                var read=ReadMiningFactsV1(session,start);Require(OperatorFact(read,"work.id").Value!=null,"Predecessor profile lost approved mining history.");
                var hidden=ProbeMiningFactsV1(session,start,state,narrow);
                Require(hidden.Single(x=>x.Key=="work.claim.ids").Values.Count==0&&hidden.Single(x=>x.Key=="work.status.current").Value.Code=="Success"
                    &&hidden.Where(x=>x.Key.StartsWith("mining.visible_unit.")||x.Key.StartsWith("mining.check.")).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"History control leaked inventory/local details.");
                var job=state.MiningAttempts.Single();var clone=state.Copy();clone.Work=new WorkLedger(clone.Work.Lots,clone.Work.WorkerIntervals,clone.Work.Reservations.Where(x=>x.JobId!=job.Id));
                Require(ProbeMiningFactsV1(session,start,clone,owner).Single(x=>x.Key=="work.claim.ids").Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable
                    &&ProbeMiningFactsV1(session,start,clone,narrow).Single(x=>x.Key=="work.claim.ids").Values.Count==0,"Missing required claim leaked hidden state or escaped authorized integrity check.");
                clone=state.Copy();clone.MiningAttempts=Array.Empty<MiningAttemptRecord>();
                Require(ProbeMiningFactsV1(session,start,clone,owner).Single(x=>x.Key=="work.id").Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable,"Missing own committed mining job became absence.");
                var foreign=new Authority("TEST_ONLY.foreign",new[]{job.WorkerId},inventoryOwners:new[]{job.WorkerId});
                Require(ProbeMiningFactsV1(session,start,state,foreign).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Foreign principal gained mining history.");
                var control=new Command("mining-predecessor-control",job.WorkerId,state.Revision,CommandKind.PauseMining,job.Id);
                Require(ProbeMiningFactsV1(session,control,state,owner).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"History extension enabled predecessor work-control facts.");
                var bytes=Bytes(CastingSimulation(session));session.SetSeatEnabled(ExpeditionSeat.Player,false);
                Require(session.AssessCommandV1(ExpeditionSeat.Player,start,state.Revision).Disposition==ExpeditionAssessmentDispositionV1.NotAuthorized
                    &&session.Submit(ExpeditionSeat.Player,start).Response==ExpeditionResponse.NotAuthorized&&bytes.SequenceEqual(Bytes(CastingSimulation(session))),"Disabled seat reached mining history or mutated state.");
            });
        }
    }
}
#endif
