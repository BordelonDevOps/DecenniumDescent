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
        private static void QuantityExecute(ConnectedExpeditionSession session,Func<ConnectedExpeditionSession> factory,
            string directory,ExpeditionCommandExampleV1 example)
        {
            var sim=CastingSimulation(session);var before=sim.Capture();
            string path=Path.Combine(directory,"quantity-"+before.Revision+"-"+example.Command.Kind+".ddsave");session.Save(path);
            var restored=factory();restored.Restore(path);ExecuteCatalogPair(session,restored,ExpeditionSeat.Player,example);
            var after=sim.Capture();Require(after.RuleClock==before.RuleClock&&after.RandomState==before.RandomState,
                "Portion/intake request spent time or RNG before actual work.");
        }
        private static void AddAdmittedQuantityCatalogCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_schedule_arithmetic_native_stages_genuine_restore_and_rollback",()=>{
                var auditType=typeof(NativeReadInspectionV1).Assembly.GetType("Decennium.Foundation.NativeReadAuditV1",true);
                var flags=System.Reflection.BindingFlags.NonPublic;
                for(int scenario=0;scenario<4;scenario++) {
                    var session=NewWorkControlExpedition();
                    Snapshot State()=>CastingSimulation(session).Capture();
                    const string hero=ConnectedExpeditionSession.Hero,companion=ConnectedExpeditionSession.Companion;
                    void Commit(Command c)=>CommitVialRoute(session,c);
                    void Clock(int n,int d)=>Commit(new Command("schedule.clock."+scenario+"."+State().Revision,hero,State().Revision,CommandKind.AdvanceClock,x:n,y:d));
                    Command request;
                    if(scenario<=1) {
                        request=new Command("schedule.fill",companion,State().Revision,CommandKind.StartWaterFill,TestOnlyFillingPolicy.SupplyId,
                            inventory:new InventoryRequest(new RuleQuantity(1,2),TestOnlyFillingPolicy.CompanionSkinId));
                        if(scenario==1) {
                            Commit(request);string job=State().WaterFills.Single().Id;
                            Commit(new Command("schedule.pause",companion,State().Revision,CommandKind.PauseWaterFill,job));
                            request=new Command("schedule.resume",companion,State().Revision,CommandKind.ResumeWaterFill,job);
                        }
                    } else if(scenario==2) {
                        Commit(new Command("schedule.portion",hero,State().Revision,CommandKind.PortionInventory,PortableKitFixture.Rations,
                            inventory:new InventoryRequest(new RuleQuantity(1,3))));
                        string child=State().InventoryLots.Single(x=>x.ParentId==PortableKitFixture.Rations).LotId;
                        Clock(2,1);
                        request=new Command("schedule.retrieve",hero,State().Revision,CommandKind.HandlePortableEquipment,child,
                            inventory:new InventoryRequest(new RuleQuantity(1),handling:HandlingKind.Retrieve));
                    } else {
                        request=null;
                        foreach(var c in QualityWalkthrough()) {
                            if(c.Kind==CommandKind.StartHavenAppraisal) {request=c;break;}
                            Commit(c);
                        }
                        Require(request!=null,"Existing genuine route lacks appraisal.");
                    }
                    var initial=CastingSimulation(session).AssessCommandFactsV1(HavenSaleHost(),request,State().Revision);
                    Require(initial.Admissible&&initial.CommitFeasibility==null,"Representable schedule was denied or certified: "+scenario+"/"+initial.Constraint?.NativeCode);
                    long seconds=scenario==2?1:scenario==3?HavenAppraisalRecord.RequiredSeconds:60;
                    var clock=State().RuleClock;Require(clock.Denominator==1,"Boundary setup requires an actual whole-second route checkpoint.");
                    int first=(int)Math.Min(int.MaxValue,Math.Floor(Math.Sqrt((double)long.MaxValue/(clock.Numerator+seconds/2.0))));
                    int second=first-1;
                    var den=(System.Numerics.BigInteger)first*second;
                    var num=(System.Numerics.BigInteger)clock.Numerator*den+first+second;
                    var gcd=System.Numerics.BigInteger.GreatestCommonDivisor(num,den);
                    var end=num+seconds*den;var endGcd=System.Numerics.BigInteger.GreatestCommonDivisor(end,den);
                    Require(num/gcd<=long.MaxValue&&den/gcd<=long.MaxValue&&end/endGcd>long.MaxValue,
                        "Independent normalized integer calculation does not prove the selected boundary.");
                    Clock(1,first);Clock(1,second);
                    request=new Command(request.Id+".boundary",request.Actor,State().Revision,request.Kind,request.Target,request.X,request.Y,inventory:request.Inventory);
                    string path=Path.Combine(directory,"schedule-arithmetic-"+scenario+".ddsave");session.Save(path);
                    for(int restored=0;restored<2;restored++) {
                        if(restored!=0) {session=NewWorkControlExpedition();session.Restore(path);}
                        var sim=CastingSimulation(session);var bytes=Bytes(sim);
                        NativeCommandAssessmentV1 native;ExpeditionAssessmentV1 read;
                        using(var audit=(IDisposable)auditType.GetMethod("Begin",flags|System.Reflection.BindingFlags.Static).Invoke(null,null)) {
                            native=sim.AssessCommandFactsV1(HavenSaleHost(),request,State().Revision);
                            read=session.AssessCommandV1(ExpeditionSeat.Player,request,State().Revision);
                            long entries=(long)auditType.GetProperty("ScopeEntries",flags|System.Reflection.BindingFlags.Instance).GetValue(audit);
                            var attempts=(long[])auditType.GetMethod("Attempts",flags|System.Reflection.BindingFlags.Instance).Invoke(audit,null);
                            Require(entries>=2&&attempts.All(x=>x==0),"Arithmetic inspection executed prohibited work.");
                        }
                        Require(native.Status==NativeAssessmentStatusV1.Unavailable&&native.Constraint==null
                            &&native.InitialEligibility==(scenario!=3)&&native.CommitFeasibility==(scenario==3?(bool?)null:false)
                            &&native.NativeEnforcementStage==(scenario==0?NativeAssessmentEnforcementStageV1.NativeContinuation:NativeAssessmentEnforcementStageV1.NativeEligibility),
                            "Arithmetic failed at the wrong native stage: "+scenario+"/"+native.Status+"/"+native.Constraint?.NativeCode+"/"+native.InitialEligibility+"/"+native.NativeEnforcementStage);
                        Require(!read.Admissible&&read.Diagnostic?.Code==ExpeditionConstraintCodeV1.RequestUnavailable
                            &&read.Diagnostic.Stage==null&&read.InitialEligibility==null&&read.CommitFeasibility==null&&bytes.SequenceEqual(Bytes(sim)),
                            "New arithmetic proof leaked a protected origin or changed state.");
                        var actual=sim.Execute(HavenSaleHost(),request);
                        Require(actual.Outcome==Outcome.Rejected&&actual.Code=="PolicyFailure"&&bytes.SequenceEqual(Bytes(sim)),
                            "Independent native execution did not reject atomically: "+scenario+"/"+actual.Code);
                    }
                }
            });
            cases.Add("int05_immediate_arithmetic_feasibility_genuine_restore_and_priority",()=>{
                const string actor=ConnectedExpeditionSession.Hero;
                var session=NewWorkControlExpedition();
                Snapshot State()=>CastingSimulation(session).Capture();
                Command Make(string id,CommandKind kind,string target,RuleQuantity amount)=>new Command(id,actor,State().Revision,kind,target,
                    inventory:new InventoryRequest(amount));
                void Impossible(Command c,bool disclose,bool clock=false) {
                    string path=Path.Combine(directory,c.Id+".ddsave");session.Save(path);
                    for(int restored=0;restored<2;restored++) {
                        if(restored!=0)session.Restore(path);
                        var sim=CastingSimulation(session);var before=Bytes(sim);
                        var native=sim.AssessCommandFactsV1(HavenSaleHost(),c,State().Revision);
                        Require(!native.Admissible&&native.InitialEligibility==true&&native.CommitFeasibility==false
                            &&native.Constraint==null&&native.NativeEnforcementStage==NativeAssessmentEnforcementStageV1.NativeEligibility
                            &&native.ProhibitedCallAttempts.All(x=>x==0),"Exact immediate arithmetic lacks a pure assessed impossibility: "+c.Id);
                        var read=clock?session.AssessSessionCommandV1(c,State().Revision):session.AssessCommandV1(ExpeditionSeat.Player,c,State().Revision);
                        Require(!read.Admissible&&read.Diagnostic?.Code==(disclose?ExpeditionConstraintCodeV1.InvalidRequest:ExpeditionConstraintCodeV1.RequestUnavailable)
                            &&(disclose?read.InitialEligibility==true&&read.CommitFeasibility==false&&read.Diagnostic.Stage==ExpeditionDiagnosticStageV1.NativeEligibility
                                :read.InitialEligibility==null&&read.CommitFeasibility==null&&read.Diagnostic.Stage==null)
                            &&before.SequenceEqual(Bytes(sim)),"Arithmetic operand permissions or immutable read failed: "+c.Id);
                        var actual=sim.Execute(HavenSaleHost(),c);
                        Require(actual.Outcome==Outcome.Rejected&&actual.Code=="PolicyFailure"&&before.SequenceEqual(Bytes(sim)),
                            "Arithmetic proof changed the independent native rejection/rollback: "+c.Id);
                        var projected=clock?session.SubmitSessionCommandV1(c):session.SubmitCommandV1(ExpeditionSeat.Player,c);
                        Require(projected.Disposition==ExpeditionSubmissionDispositionV1.Rejected&&before.SequenceEqual(Bytes(sim)),
                            "Detailed submission turned arithmetic failure into progress.");
                    }
                }
                var tiny=new RuleQuantity(1,long.MaxValue);
                var stock=State().Work.Lots.Single(x=>x.Id==PortableKitFixture.Rations).Amount;
                var numerator=(System.Numerics.BigInteger)stock.Numerator*long.MaxValue-stock.Denominator;
                var denominator=(System.Numerics.BigInteger)stock.Denominator*long.MaxValue;
                var divisor=System.Numerics.BigInteger.GreatestCommonDivisor(numerator,denominator);
                Require(numerator/divisor>long.MaxValue,"Original finite rations must prove unrepresentable remainder independently.");
                Impossible(Make("arithmetic.portion",CommandKind.PortionInventory,PortableKitFixture.Rations,tiny),false);
                CommitVialRoute(session,Make("arithmetic.valid-portion",CommandKind.PortionInventory,PortableKitFixture.Rations,new RuleQuantity(1,3)));
                string serving=State().InventoryLots.Single(x=>x.ParentId==PortableKitFixture.Rations).LotId;
                CommitVialRoute(session,new Command("arithmetic.retrieve",actor,State().Revision,CommandKind.HandlePortableEquipment,serving,
                    inventory:new InventoryRequest(new RuleQuantity(1),handling:HandlingKind.Retrieve)));
                CommitVialRoute(session,new Command("arithmetic.ready",actor,State().Revision,CommandKind.AdvanceClock,x:6,y:1));
                Require(State().RuleClock.Denominator==1&&State().RuleClock.Numerator>0
                    &&System.Numerics.BigInteger.GreatestCommonDivisor(long.MaxValue,900)==1,
                    "Intake witness requires genuine positive whole-second clock and coprime selected food rate.");
                Impossible(Make("arithmetic.intake",CommandKind.StartIntake,serving,tiny),true);
                var earlier=Make("arithmetic.zero",CommandKind.StartIntake,serving,default);
                var denied=CastingSimulation(session).AssessCommandFactsV1(HavenSaleHost(),earlier,State().Revision);
                Require(!denied.Admissible&&denied.InitialEligibility==false&&denied.Constraint!=null,
                    "Arithmetic feasibility replaced an earlier actual native denial.");
                var valid=Make("arithmetic.valid-intake",CommandKind.StartIntake,serving,new RuleQuantity(1,6));
                Require(session.AssessCommandV1(ExpeditionSeat.Player,valid,State().Revision).CommitFeasibility==null,
                    "Representability falsely certified all future commitment.");
                CommitVialRoute(session,valid);var bytes=Bytes(CastingSimulation(session));
                var retry=session.AssessCommandV1(ExpeditionSeat.Player,valid,State().Revision);
                Require(retry.Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted&&retry.InitialEligibility==null
                    &&retry.CommitFeasibility==null&&session.SubmitCommandV1(ExpeditionSeat.Player,valid).Disposition==ExpeditionSubmissionDispositionV1.Duplicate
                    &&bytes.SequenceEqual(Bytes(CastingSimulation(session))),"Exact retry rechecked new arithmetic or paid twice.");
                session.Save(Path.Combine(directory,"arithmetic-valid-intake.ddsave"));
                session=NewWorkControlExpedition();
                CommitVialRoute(session,new Command("arithmetic.clock-seven",actor,State().Revision,CommandKind.AdvanceClock,x:7,y:1));
                CommitVialRoute(session,new Command("arithmetic.clock-first-fraction",actor,State().Revision,CommandKind.AdvanceClock,x:1,y:int.MaxValue));
                var current=State().RuleClock;int nextDenominator=int.MaxValue-18;
                numerator=(System.Numerics.BigInteger)current.Numerator*nextDenominator+current.Denominator;
                denominator=(System.Numerics.BigInteger)current.Denominator*nextDenominator;
                divisor=System.Numerics.BigInteger.GreatestCommonDivisor(numerator,denominator);
                Require(numerator/divisor>long.MaxValue||denominator/divisor>long.MaxValue,
                    "Genuine clock sum must independently exceed exact normalized capacity.");
                Impossible(new Command("arithmetic.clock-endpoint",actor,State().Revision,CommandKind.AdvanceClock,x:1,y:nextDenominator),true,true);
                var next=new Command("arithmetic.clock-valid",actor,State().Revision,CommandKind.AdvanceClock,x:1,y:int.MaxValue);
                Require(session.AssessSessionCommandV1(next,State().Revision).CommitFeasibility==null,"Safe clock sum became a full future-settlement certificate.");
                CommitVialRoute(session,next);session.Save(Path.Combine(directory,"arithmetic-clock-continued.ddsave"));
            });
            cases.Add("int05_quantity_catalog_target_units_and_denied_candidates",()=>{
                var session=NewCastingExpedition();var sim=CastingSimulation(session);var state=sim.Capture();var before=Bytes(sim);
                const string actor=ConnectedExpeditionSession.Companion;
                var portion=PhysicalDescription(session,actor,"inventory.portion-nutrition");
                var targets=portion.Parameters.Single(p=>p.ParameterPath=="Command.Target").Alternatives.Select(x=>x.Identity).ToArray();
                var publicPurify=session.DiscoverCastingCommands(ExpeditionSeat.Player,actor).Where(x=>x.Command.Kind==CommandKind.CastKnownSpell
                    &&x.Command.SpellCast.SpellId=="purify-food-and-drink").Select(x=>x.Command.Target).ToArray();
                Require(publicPurify.Contains(SpellCastingProfile.ContaminatedWaterId)&&targets.Contains(SpellCastingProfile.ContaminatedWaterId),
                    "Existing public Purify identity lost the actual vessel-water lot.");
                foreach(var p in portion.Parameters.Where(p=>p.ParameterPath=="Command.Inventory.Amount")) {
                    Require(p.WhenParameterPath=="Command.Target"&&targets.Contains(p.WhenValue.Identity),"Amount domain lost its public target selector.");
                    var lot=state.Work.Lots.Single(l=>l.Id==p.WhenValue.Identity);
                    if(p.Disclosure==ExpeditionParameterDisclosureV1.Withheld) {
                        Require(p.UnitId==null&&p.Dimension==null&&p.LowerBound==null&&p.UpperBound==null&&p.Examples.Count==0
                            &&!portion.Examples.Any(e=>e.Command.Target==lot.Id),"Withheld units leaked magnitudes or commands.");continue;
                    }
                    Require(p.UnitId==lot.UnitId&&p.Dimension==null&&p.UpperBound.Quantity==state.Work.AvailableAmount(lot.Id)
                        &&p.LowerBound.Quantity==default(RuleQuantity)&&!p.LowerInclusive,"Per-lot unit or exact positive bound changed.");
                    Require(portion.Examples.Where(e=>e.Command.Target==lot.Id).All(e=>p.Examples.Any(v=>v.Quantity==e.Command.Inventory.Amount)),
                        "Generated quantity escaped its own target domain.");
                }
                var unavailable=PhysicalDescription(session,actor,"inventory.portion-generic-harvest-mass");
                Require(unavailable.Support==ExpeditionOperationSupportV1.HostRouteNotEstablished&&unavailable.Examples.Count==0,
                    "Unestablished generic-harvest host route invented a target.");
                var water=PhysicalDescription(session,actor,"intake.water");
                Require(water.Examples.Any(e=>e.Command.Target==SpellCastingProfile.ContaminatedWaterId&&!e.Assessment.Admissible),
                    "Unsafe/unready actual water was pruned instead of assessed.");
                var protectedWater=water.Examples.First(e=>e.Command.Target==SpellCastingProfile.ContaminatedWaterId).Assessment;
                Require(protectedWater.Diagnostic.Code==ExpeditionConstraintCodeV1.RequestUnavailable&&protectedWater.Diagnostic.Stage==null
                    &&protectedWater.InitialEligibility==null&&protectedWater.CommitFeasibility==null,
                    "Protected contamination guard disclosed native origin/progress.");
                Require(before.SequenceEqual(Bytes(sim)),"Quantity descriptions or discovery mutated the source.");
                var stale=session.DescribeCommandsV1(ExpeditionSeat.Player,actor,state.Revision+1);
                var denied=session.DescribeCommandsV1(ExpeditionSeat.FirstOpponent,actor,state.Revision);
                Require(stale.Operations.Count==0&&denied.Operations.Count==0,"Unauthorized or stale amount domains leaked.");
            });
            cases.Add("int05_quantity_catalog_food_portion_intake_interrupt_restore",()=>{
                var session=ConnectedExpeditionSession.Start();const string actor=ConnectedExpeditionSession.Companion,hero=ConnectedExpeditionSession.Hero;
                foreach(var c in QualityWalkthrough().Take(30)) {
                    var response=c.Kind==CommandKind.AdvanceClock||c.Kind==CommandKind.EndFixedEncounter?session.SubmitSessionCommand(c)
                        :session.Submit(c.Actor==ConnectedExpeditionSession.FirstOpponent?ExpeditionSeat.FirstOpponent:ExpeditionSeat.Player,c);
                    Require(response.Response==ExpeditionResponse.Committed,"Genuine meal producer failed: "+c.Id);
                }
                var sim=CastingSimulation(session);var initial=sim.Capture();string meal=TestOnlyHavenMealProfile.MealLotId;
                Require(initial.Work.Lots.Single(x=>x.Id==meal).Amount==new RuleQuantity(2,3),"Authored meal amount changed.");
                var portion=PhysicalDescription(session,actor,"inventory.portion-nutrition").Examples.Single(e=>e.Command.Target==meal&&e.Command.Inventory.Amount==new RuleQuantity(1,3));
                QuantityExecute(session,()=>ConnectedExpeditionSession.Start(),directory,portion);
                var split=sim.Capture();string child=split.InventoryLots.Single(x=>x.ParentId==meal).LotId;
                Require(split.Work.Lots.Single(x=>x.Id==child).Amount==new RuleQuantity(1,3)
                    &&split.Work.Lots.Single(x=>x.Id==meal).Amount==new RuleQuantity(1,3),"Generated portion violated source conservation.");
                var intake=PhysicalDescription(session,actor,"intake.food");
                Require(intake.KnownCosts.Any(c=>c.Kind==ExpeditionCostKindV1.ReservedWorkDuration&&c.WhenValue.Identity==child
                    &&c.PerQuantityUnitId=="TEST_ONLY.ration-pound"&&c.Amount.Time==new RuleTime(900)),"Food rate lost its exact target/unit binding.");
                var start=intake.Examples.Single(e=>e.Command.Target==child&&e.Command.Inventory.Amount==new RuleQuantity(1,3));
                Require(start.KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.ReservedWorkDuration).Amount.Time==new RuleTime(300),"Food duration is not proportional.");
                QuantityExecute(session,()=>ConnectedExpeditionSession.Start(),directory,start);
                var booked=sim.Capture();Require(booked.Work.AvailableAmount(child)==default&&booked.Work.Lots.Single(x=>x.Id==child).Amount==new RuleQuantity(1,3),
                    "Starting intake consumed stock rather than reserving it.");
                ClericCommit(session,hero,CommandKind.AdvanceClock,x:150,y:1);
                var half=sim.Capture();var job=half.Intakes.Single(x=>x.LotId==child);
                Require(half.Work.Lots.Single(x=>x.Id==child).Amount==new RuleQuantity(1,6),"150 seconds did not consume exactly one sixth pound.");
                var stop=PhysicalDescription(session,actor,"intake.interrupt").Examples.Single(e=>e.Command.Target==job.Id);
                QuantityExecute(session,()=>ConnectedExpeditionSession.Start(),directory,stop);
                var stopped=sim.Capture();Require(stopped.Intakes.Single(x=>x.Id==job.Id).Status==IntakeStatus.Interrupted
                    &&stopped.Work.AvailableAmount(child)==new RuleQuantity(1,6),"Interrupt lost consumed credit or retained untouched reservation.");
                var again=PhysicalDescription(session,actor,"intake.food").Examples.Single(e=>e.Command.Target==child&&e.Command.Inventory.Amount==new RuleQuantity(1,6));
                QuantityExecute(session,()=>ConnectedExpeditionSession.Start(),directory,again);
                ClericCommit(session,hero,CommandKind.AdvanceClock,x:150,y:1);
                var complete=sim.Capture();Require(complete.Work.Lots.Single(x=>x.Id==child).Amount==default
                    &&complete.Work.Lots.Single(x=>x.Id==meal).Amount==new RuleQuantity(1,3)
                    &&complete.Intakes.Any(x=>x.LotId==child&&x.Status==IntakeStatus.Complete),"Continued intake did not settle exact remaining food.");
                session.Save(Path.Combine(directory,"food-complete.ddsave"));
            });
            cases.Add("int05_quantity_catalog_cache_acquire_manage_consume_restore",()=>{
                var session=ConnectedExpeditionSession.Start();const string hero=ConnectedExpeditionSession.Hero;
                var sim=CastingSimulation(session);int number=0;
                void Commit(CommandKind kind,string target="",InventoryRequest inventory=null,int x=0) {
                    var state=sim.Capture();CommitVialRoute(session,new Command("quantity.cache."+(++number),hero,state.Revision,kind,target,x,inventory:inventory));
                }
                ClericCommit(session,hero,CommandKind.BeginWorldStep,"walk",x:1);ClericCommit(session,hero,CommandKind.AdvanceClock,x:2,y:1);
                ClericCommit(session,hero,CommandKind.BeginWorldStep,"walk",y:1);ClericCommit(session,hero,CommandKind.AdvanceClock,x:2,y:1);
                Require(PhysicalDescription(session,hero,"cache.ration-pickup").Examples.Count==0,"Closed cache disclosed its stock.");
                Commit(CommandKind.HandlePortableEquipment,SupplyCacheFixture.ToolsId,new InventoryRequest(new RuleQuantity(1),handling:HandlingKind.Retrieve));
                ClericCommit(session,hero,CommandKind.AdvanceClock,x:1,y:1);
                for(int attempt=0;attempt<6&&session.View(ExpeditionSeat.Player).Cache.Locked;attempt++) {
                    Commit(CommandKind.Interact,SupplyCacheFixture.CacheId,x:(int)SupplyCacheInteraction.PickWithTools);
                    ClericCommit(session,hero,CommandKind.AdvanceClock,x:6,y:1);
                }
                Require(!session.View(ExpeditionSeat.Player).Cache.Locked,"Actual tool attempts did not unlock cache.");
                Commit(CommandKind.Interact,SupplyCacheFixture.CacheId,x:(int)SupplyCacheInteraction.Open);
                var before=sim.Capture();var pickup=PhysicalDescription(session,hero,"cache.ration-pickup").Examples.Single(e=>e.Command.Inventory.Amount==new RuleQuantity(1));
                string save=Path.Combine(directory,"cache-before-pickup.ddsave");session.Save(save);var restored=ConnectedExpeditionSession.Start();restored.Restore(save);
                ExecuteCatalogPair(session,restored,ExpeditionSeat.Player,pickup);var acquired=sim.Capture();
                string child=acquired.InventoryLots.Single(x=>x.ParentId==TestOnlyInventoryPolicy.FoodId).LotId;
                Require(acquired.RuleClock==before.RuleClock.AddSeconds(1)&&acquired.RandomState==before.RandomState
                    &&acquired.Work.Lots.Single(x=>x.Id==child).Amount==new RuleQuantity(1)
                    &&session.View(ExpeditionSeat.Player).Cache.AvailablePounds==new RuleQuantity(1),"Generated pickup lost paid time or root/child conservation.");
                var portion=PhysicalDescription(session,hero,"inventory.portion-nutrition").Examples.Single(e=>e.Command.Target==child&&e.Command.Inventory.Amount==new RuleQuantity(1,2));
                QuantityExecute(session,()=>ConnectedExpeditionSession.Start(),directory,portion);
                var split=sim.Capture();string serving=split.InventoryLots.Single(x=>x.ParentId==child).LotId;
                var intake=PhysicalDescription(session,hero,"intake.food").Examples.Single(e=>e.Command.Target==serving&&e.Command.Inventory.Amount==new RuleQuantity(1,2));
                QuantityExecute(session,()=>ConnectedExpeditionSession.Start(),directory,intake);
                ClericCommit(session,hero,CommandKind.AdvanceClock,x:450,y:1);var end=sim.Capture();
                Require(end.Work.Lots.Single(x=>x.Id==serving).Amount==default&&end.Work.Lots.Single(x=>x.Id==child).Amount==new RuleQuantity(1,2)
                    &&session.View(ExpeditionSeat.Player).Cache.AvailablePounds==new RuleQuantity(1),"Connected acquire/portion/intake did not conserve the unconsumed cache and carried stock.");
                session.Save(Path.Combine(directory,"cache-managed-complete.ddsave"));
            });
            cases.Add("int05_quantity_catalog_exact_rational_duration_boundary",()=>{
                var session=NewCastingExpedition();session.Restore(CatalogInput(directory,
                    "2026-11-23-int05-admitted-command-surface/quantity-catalog/inputs/purified-water-intake-started.ddsave",
                    "2cf5e0cb7a9e966b9e0b1dc16b6f3466b4485c8e0503b4a852519eddf86a90ec","rational-input"));
                const string actor=ConnectedExpeditionSession.Companion;var sim=CastingSimulation(session);
                var job=sim.Capture().Intakes.Single(x=>x.Status==IntakeStatus.Working);
                QuantityExecute(session,NewCastingExpedition,directory,PhysicalDescription(session,actor,"intake.interrupt").Examples.Single(e=>e.Command.Target==job.Id));
                var before=sim.Capture();var amount=new RuleQuantity(long.MaxValue-1,long.MaxValue);
                var portion=new Command("quantity.exact.rational",actor,before.Revision,CommandKind.PortionInventory,
                    SpellCastingProfile.ContaminatedWaterId,inventory:new InventoryRequest(amount));
                CommitVialRoute(session,portion);var split=sim.Capture();string child=split.InventoryLots.Single(x=>x.ParentId==portion.Target).LotId;
                var bytes=Bytes(sim);var d=PhysicalDescription(session,actor,"intake.water");
                var e=d.Examples.Single(x=>x.Command.Target==child&&x.Command.Inventory.Amount==amount);
                var duration=e.KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.ReservedWorkDuration);
                Require(duration.PerQuantityUnitId=="prototype.potable-water.pint"&&duration.Amount.Time==new RuleTime(60)
                    &&duration.WhenValue.Identity==child&&duration.ParameterReferences.SequenceEqual(new[]{"Command.Inventory.Amount"}),
                    "Unrepresentable future duration lost its exact source rate or erased the candidate.");
                var domain=d.Parameters.Single(p=>p.ParameterPath=="Command.Inventory.Amount"&&p.WhenValue?.Identity==child);
                Require(domain.UpperBound.Quantity==amount&&bytes.SequenceEqual(Bytes(sim)),"Exact large rational amount was rounded or changed by description.");
                // The remaining 1/MaxValue amount has no representable half; only that illustration is omitted.
                var remaining=d.Parameters.Single(p=>p.ParameterPath=="Command.Inventory.Amount"&&p.WhenValue?.Identity==portion.Target);
                Require(remaining.UpperBound.Quantity==new RuleQuantity(1,long.MaxValue)&&remaining.Examples.Count==1
                    &&remaining.ConstraintCodes.Contains("HalfExampleUnrepresentable"),"Unrepresentable half was rounded or silently lost.");
                session.Save(Path.Combine(directory,"rational-portion.ddsave"));
            });
            cases.Add("int05_quantity_catalog_carried_water_interrupt_complete_restore",()=>{
                var session=NewCastingExpedition();session.Restore(CatalogInput(directory,
                    "2026-11-23-int05-admitted-command-surface/quantity-catalog/inputs/purified-water-intake-started.ddsave",
                    "2cf5e0cb7a9e966b9e0b1dc16b6f3466b4485c8e0503b4a852519eddf86a90ec","water-input"));
                const string actor=ConnectedExpeditionSession.Companion,hero=ConnectedExpeditionSession.Hero;
                var sim=CastingSimulation(session);var initial=sim.Capture();var job=initial.Intakes.Single(x=>x.Status==IntakeStatus.Working);
                QuantityExecute(session,NewCastingExpedition,directory,PhysicalDescription(session,actor,"intake.interrupt").Examples.Single(e=>e.Command.Target==job.Id));
                var ready=sim.Capture();var water=PhysicalDescription(session,actor,"intake.water");
                var start=water.Examples.Single(e=>e.Command.Target==SpellCastingProfile.ContaminatedWaterId&&e.Command.Inventory.Amount==new RuleQuantity(1));
                Require(ready.Work.Lots.Single(x=>x.Id==start.Command.Target).LocationId==TestOnlyFillingPolicy.FlaskId
                    &&start.KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.ReservedWorkDuration).Amount.Time==new RuleTime(60),
                    "Actual carried-vessel water route or one-pint duration lost.");
                QuantityExecute(session,NewCastingExpedition,directory,start);
                ClericCommit(session,hero,CommandKind.AdvanceClock,x:30,y:1);
                var halfway=sim.Capture();Require(halfway.Work.Lots.Single(x=>x.Id==start.Command.Target).Amount==new RuleQuantity(1,2),
                    "30 seconds did not consume exactly half a pint.");
                string path=Path.Combine(directory,"water-halfway.ddsave");session.Save(path);var restored=NewCastingExpedition();restored.Restore(path);
                ClericCommit(session,hero,CommandKind.AdvanceClock,x:30,y:1);ClericCommit(restored,hero,CommandKind.AdvanceClock,x:30,y:1);
                Require(Bytes(sim).SequenceEqual(Bytes(CastingSimulation(restored)))&&sim.Capture().Work.Lots.Single(x=>x.Id==start.Command.Target).Amount==default,
                    "Water save/restore continuation diverged or failed to consume the final half pint.");
                Require(sim.Capture().RandomState==initial.RandomState,"Pure water consumption consumed RNG.");
                session.Save(Path.Combine(directory,"water-complete.ddsave"));
            });
        }
    }
}
#endif
