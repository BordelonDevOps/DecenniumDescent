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
        private static ExpeditionAssessmentV1 ReadFillFactsV1(ConnectedExpeditionSession session,Command c)
        {
            var sim=CastingSimulation(session);var bytes=Bytes(sim);var read=session.AssessCommandV1(ExpeditionSeat.Player,c,sim.Capture().Revision);
            Require(read.KnownFacts.Select(x=>x.Key).Distinct().Count()==32&&read.ConditionalObligations.Count==0
                &&read.KnownFacts.All(x=>x.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable&&x.Availability!=ExpeditionFactAvailabilityV1.Immediate),
                "Fill fact projection failed: "+c.Id+"/"+string.Join(",",read.KnownFacts.Where(x=>x.Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable).Select(x=>x.Key)));
            Require(bytes.SequenceEqual(Bytes(sim)),"Fill facts mutated the simulation.");return read;
        }
        private static IReadOnlyList<ExpeditionFactV1> ProbeFillFactsV1(ConnectedExpeditionSession session,Command c,Snapshot s,Authority observation)
        {
            var type=typeof(ConnectedExpeditionSession);var owner=(Authority)type.GetField("PlayerGrant",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
            var receipt=s.Receipts.SingleOrDefault(x=>x.Id==c.Id&&x.Principal==owner.Principal);
            return (IReadOnlyList<ExpeditionFactV1>)type.GetMethod("ProjectWaterFillAssessmentFactsV1",BindingFlags.Static|BindingFlags.NonPublic)
                .Invoke(null,new object[]{s,c,observation,owner,receipt,false});
        }
        private static void AddAdmittedWaterFillFactCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_water_fill_facts_fractional_control_restore_and_replay",()=> {
                var session=NewWorkControlExpedition();var replay=NewWorkControlExpedition();var history=new List<Command>();
                string actor=ConnectedExpeditionSession.Companion;uint rng=CastingSimulation(session).Capture().RandomState;
                Snapshot State()=>CastingSimulation(session).Capture();
                void Same()=>Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(replay))),"Fill replay diverged.");
                void Commit(Command c) {
                    ReadFillFactsV1(session,c);
                    Require(session.Submit(ExpeditionSeat.Player,c).Response==ExpeditionResponse.Committed
                        &&replay.Submit(ExpeditionSeat.Player,c).Response==ExpeditionResponse.Committed,"Fill control failed: "+c.Kind);
                    history.Add(c);Same();
                    var read=ReadFillFactsV1(session,c);Require(read.Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted,"Fill exact retry reran eligibility.");
                    Require(read.KnownFacts.Where(x=>x.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval)
                        .All(x=>x.Availability==ExpeditionFactAvailabilityV1.NotRetained&&x.Causes.Count==0),"Fill assessment invented execution interval or terminal cause.");
                }
                void Clock(int n,int d=1) {
                    var c=new Command("fill-facts-clock."+State().Revision,ConnectedExpeditionSession.Hero,State().Revision,CommandKind.AdvanceClock,x:n,y:d);
                    Require(session.SubmitSessionCommand(c).Response==ExpeditionResponse.Committed&&replay.SubmitSessionCommand(c).Response==ExpeditionResponse.Committed,"Fill clock failed.");Same();
                }
                void Restore(string label) {
                    string path=Path.Combine(directory,"fill-facts-"+label+".ddsave");var before=Bytes(CastingSimulation(session));session.Save(path);
                    session=NewWorkControlExpedition();session.Restore(path);Require(before.SequenceEqual(Bytes(CastingSimulation(session))),"Fill restore changed state.");Same();
                    foreach(var c in history)ReadFillFactsV1(session,c);
                }
                var start=new Command("fill-facts-start",actor,0,CommandKind.StartWaterFill,TestOnlyFillingPolicy.SupplyId,
                    inventory:new InventoryRequest(new RuleQuantity(1,2),TestOnlyFillingPolicy.CompanionSkinId));
                Require(ReadFillFactsV1(session,start).KnownFacts.Where(x=>x.Key=="fill.output_lot.current"||x.Key=="fill.transferred.pints.current")
                    .All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Fresh fill disclosed absent output without I_VIEW.");
                Commit(start);Clock(1,2);var job=State().WaterFills.Single();var working=ReadFillFactsV1(session,start);
                Require(OperatorFact(working,"work.labor.current").Value.Time==new RuleTime(1,2)
                    &&OperatorFact(working,"work.remaining.current").Value.Time==new RuleTime(119,2)
                    &&OperatorFact(working,"fill.reserved_capacity.current").Value.Quantity==new RuleQuantity(1,2)
                    &&OperatorFact(working,"fill.opening_in_use.current").Value.Boolean==true,"Fill rational labor/capacity differs from native rules.");
                Require(OperatorFact(working,"work.started_at").Causes.Single().OperationId==start.Id
                    &&OperatorFact(working,"work.booking.end").Value.Time==new RuleTime(60)
                    &&OperatorFact(working,"work.booking.includes_future").Value.Boolean==true,"Original cause or future booking changed.");
                Require(working.KnownFacts.Where(x=>x.Key=="fill.output_lot.current"||x.Key=="fill.transferred.pints.current")
                    .All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Pending fill invented output permission or transferred zero.");
                Restore("working");
                Commit(new Command("fill-facts-pause",actor,State().Revision,CommandKind.PauseWaterFill,job.Id));Clock(1);
                var paused=ReadFillFactsV1(session,start);
                Require(OperatorFact(paused,"work.status.current").Value.Code=="Paused"
                    &&OperatorFact(paused,"work.booking.end").Value.Time==new RuleTime(1,2)
                    &&OperatorFact(paused,"work.booking.includes_future").Value.Boolean==false
                    &&OperatorFact(paused,"fill.reserved_capacity.current").Value.Quantity==new RuleQuantity(1,2)
                    &&OperatorFact(paused,"work.claim.remaining").Value.Quantity==new RuleQuantity(1,2),"Pause lost claim/capacity or confused booking with labor.");
                Require(OperatorFact(working,"work.booking.end").Value.Time==new RuleTime(60),"Returned facts were mutable.");Restore("paused");Clock(9,2);
                var resume=new Command("fill-facts-resume",actor,State().Revision,CommandKind.ResumeWaterFill,job.Id);Commit(resume);Clock(119,2);
                var done=ReadFillFactsV1(session,resume);var final=State();job=final.WaterFills.Single();
                Require(job.Status==WaterFillStatus.Complete&&final.RuleClock==new RuleTime(131,2)&&final.RandomState==rng
                    &&OperatorFact(done,"fill.transferred.pints.current").Value.Quantity==new RuleQuantity(1,2)
                    &&OperatorFact(done,"fill.transferred.pints.current").Value.UnitId==TestOnlyInventoryPolicy.WaterUnit
                    &&OperatorFact(done,"work.claim.consumed").Value.Quantity==default(RuleQuantity)
                    &&OperatorFact(done,"work.claim.released").Value.Quantity==new RuleQuantity(1,2)
                    &&OperatorFact(done,"work.claim.status").Value.Code=="Released"
                    &&OperatorFact(done,"fill.reserved_capacity.current").Value.Quantity==default(RuleQuantity)
                    &&OperatorFact(done,"work.started_at").Causes.Single().OperationId==start.Id,"Completion conflated release/transfer, cause, time or RNG.");
                var bookings=done.KnownFacts.Where(x=>x.Key=="work.booking.start").ToArray();
                Require(bookings.Length==2&&bookings[0].Instance.PublicOrdinal==0&&bookings[1].Instance.PublicOrdinal==1
                    &&bookings[0].Value.Time==default(RuleTime)&&bookings[1].Value.Time==new RuleTime(6)
                    &&OperatorFact(done,"work.booking.ids").Values.Select(x=>x.Identity).SequenceEqual(bookings.Select(x=>x.Instance.SubjectId)),"Bookings lost native ordered subject identities.");
                Restore("complete");var bytes=Bytes(CastingSimulation(session));
                foreach(var c in history)Require(session.Submit(ExpeditionSeat.Player,c).Response==ExpeditionResponse.Duplicate,"Exact fill retry failed.");
                Require(bytes.SequenceEqual(Bytes(CastingSimulation(session))),"Fill retries repeated water transfer.");
                var drink=new Command("fill-facts-drink",actor,State().Revision,CommandKind.StartIntake,job.OutputLotId,inventory:new InventoryRequest(new RuleQuantity(1,2)));
                Require(session.Submit(ExpeditionSeat.Player,drink).Response==ExpeditionResponse.Committed&&replay.Submit(ExpeditionSeat.Player,drink).Response==ExpeditionResponse.Committed,"Filled-water intake failed.");Clock(30);
                Require(State().Work.Lots.Single(x=>x.Id==job.OutputLotId).Amount==default(RuleQuantity)
                    &&OperatorFact(ReadFillFactsV1(session,start),"fill.transferred.pints.current").Value.Quantity==new RuleQuantity(1,2),"Current consumption replaced retained actual transfer quantity.");Restore("consumed");
                var next=new Command("fill-facts-second",actor,State().Revision,CommandKind.StartWaterFill,start.Target,inventory:start.Inventory);Commit(next);
                var second=State().WaterFills.Last();Commit(new Command("fill-facts-cancel",actor,State().Revision,CommandKind.CancelWaterFill,second.Id));Restore("cancelled");
                var cancel=ReadFillFactsV1(session,next);
                Require(OperatorFact(cancel,"work.status.current").Value.Code=="Cancelled"&&OperatorFact(cancel,"work.claim.released").Value.Quantity==new RuleQuantity(1,2)
                    &&OperatorFact(cancel,"work.claim.consumed").Value.Quantity==default(RuleQuantity),"Cancel consumed water or lost released reservation.");
                Require(cancel.KnownFacts.Where(x=>x.Key=="fill.output_lot.current"||x.Key=="fill.transferred.pints.current")
                    .All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Cancelled fill invented output permission or zero transfer.");
                Clock(6);
                for(int i=0;i<2;i++) {
                    var walk=new Command("fill-facts-walk."+i,actor,State().Revision,CommandKind.BeginWorldStep,"walk",1,0);
                    Require(session.Submit(ExpeditionSeat.Player,walk).Response==ExpeditionResponse.Committed&&replay.Submit(ExpeditionSeat.Player,walk).Response==ExpeditionResponse.Committed,"Post-fill walking failed.");Clock(3);
                }
                Require(!session.ObserveWork(ExpeditionSeat.Player,actor).Filling.Any(x=>x.SourceId==start.Target),"History witness still had source range.");
                Require(OperatorFact(ReadFillFactsV1(session,start),"work.status.current").Value.Code=="Complete","Leaving source range erased own fill work history.");
                Same();
            });
            cases.Add("int05_water_fill_facts_permissions_and_integrity",()=> {
                var session=NewWorkControlExpedition();var sim=CastingSimulation(session);string actor=ConnectedExpeditionSession.Companion;
                var owner=(Authority)typeof(ConnectedExpeditionSession).GetField("PlayerGrant",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
                var noInventory=new Authority(owner.Principal,new[]{actor});
                var start=new Command("fill-permissions",actor,0,CommandKind.StartWaterFill,TestOnlyFillingPolicy.SupplyId,
                    inventory:new InventoryRequest(new RuleQuantity(1,2),TestOnlyFillingPolicy.CompanionSkinId));
                Require(session.Submit(ExpeditionSeat.Player,start).Response==ExpeditionResponse.Committed,"Permission setup fill failed.");
                var state=sim.Capture();var hidden=ProbeFillFactsV1(session,start,state,noInventory);
                Require(hidden.Single(x=>x.Key=="work.id").Value.Identity==state.WaterFills.Single().Id
                    &&hidden.Single(x=>x.Key=="work.claim.ids").Values.Count==0
                    &&hidden.Where(x=>x.Key.StartsWith("work.claim.")&&x.Key!="work.claim.ids").All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld)
                    &&hidden.Where(x=>x.Key=="fill.destination_id.current"||x.Key=="fill.reserved_capacity.current"||x.Key=="fill.opening_in_use.current")
                        .All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Work control leaked inventory claims or vessel rights.");
                // Isolated negative controls; no fabricated state is saved or presented as gameplay.
                var changed=state.Copy();changed.Work=new WorkLedger(changed.Work.Lots.Select(x=>x.Id==start.Target?
                    new ResourceLot(x.Id,x.UnitId,x.Amount,x.LocationId,"TEST_ONLY.foreign-custodian"):x),changed.Work.WorkerIntervals,changed.Work.Reservations);
                var claims=ProbeFillFactsV1(session,start,changed,owner);
                Require(claims.Single(x=>x.Key=="work.claim.amount").Value.Quantity==new RuleQuantity(1,2),"Claim read incorrectly required current source custody.");
                changed=state.Copy();changed.Receipts=changed.Receipts.Where(x=>x.Id!=start.Id).ToArray();
                var control=new Command("fill-probe-pause",actor,changed.Revision,CommandKind.PauseWaterFill,state.WaterFills.Single().Id);
                Require(ProbeFillFactsV1(session,control,changed,owner).Single(x=>x.Key=="work.id").Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable,"Missing required origin became a valid work observation.");
                changed=state.Copy();changed.Work=new WorkLedger(changed.Work.Lots,changed.Work.WorkerIntervals,Array.Empty<ResourceReservation>());
                Require(ProbeFillFactsV1(session,start,changed,noInventory).Single(x=>x.Key=="work.claim.ids").Values.Count==0
                    &&ProbeFillFactsV1(session,start,changed,owner).Single(x=>x.Key=="work.claim.ids").Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable,
                    "Hidden missing claim leaked through list integrity or authorized missing claim was ignored.");
                var foreign=new Authority("TEST_ONLY.foreign",new[]{actor},inventoryOwners:new[]{actor});
                Require(ProbeFillFactsV1(session,start,state,foreign).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Foreign reader gained fill facts.");
                var bytes=Bytes(sim);session.SetSeatEnabled(ExpeditionSeat.Player,false);
                Require(session.AssessCommandV1(ExpeditionSeat.Player,start,state.Revision).Disposition==ExpeditionAssessmentDispositionV1.NotAuthorized
                    &&session.Submit(ExpeditionSeat.Player,start).Response==ExpeditionResponse.NotAuthorized&&bytes.SequenceEqual(Bytes(sim)),"Disabled seat reached receipt or changed state.");
            });
        }
    }
}
#endif
