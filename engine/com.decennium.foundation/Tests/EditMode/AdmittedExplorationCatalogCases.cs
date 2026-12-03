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
            Require(catalog.Disposition==ExpectedPlayerCatalogDispositionV1(s),"Selected Player catalog completeness mismatch.");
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
            cases.Add("int05_original_checkpoint_operator_and_inventory_diagnostics",()=> {
                var probes=new (Func<ConnectedExpeditionSession> Factory,string Save,string Hash,bool Operator,string File,int Line,string Token,ExpeditionConstraintCodeV1 Code,Command Command)[]{
                    (NewWorkControlExpedition,"mining-r017.ddsave","57713c0839a293d7a4ac2be43373e0f329df148897ab4806c6cc46e38492bf68",false,
                        "SharedPortableEquipment.cs",312,"PortableItemHasPendingWork",ExpeditionConstraintCodeV1.RequestUnavailable,
                        new Command("checkpoint-mining-close-17",ally,17,CommandKind.ClosePortableContainer,"TEST_ONLY.mining.receiver")),
                    (NewWorkControlExpedition,"mining-r024.ddsave","8726daf29649583241d65048af9ba1f5f551d2bc2ee8a9db540a77c2a5bc40b3",false,
                        "SharedPortableEquipment.cs",312,"PortableItemHasPendingWork",ExpeditionConstraintCodeV1.RequestUnavailable,
                        new Command("checkpoint-mining-close-24",ally,24,CommandKind.ClosePortableContainer,"TEST_ONLY.mining.receiver")),
                    (NewWorkControlExpedition,"mining-r025.ddsave","da42a9c458c4d2e8b38117adfa20462e4aaeed7854feaebf9f1d37108174ebea",false,
                        "SharedPortableEquipment.cs",312,"PortableItemHasPendingWork",ExpeditionConstraintCodeV1.RequestUnavailable,
                        new Command("checkpoint-mining-close-25",ally,25,CommandKind.ClosePortableContainer,"TEST_ONLY.mining.receiver")),
                    (()=>ConnectedExpeditionSession.StartWithClericCompanion(ClericInitialSelection.AuthoredExample()),"wire105-middle.ddsave","3d92a29a33aac6f7fe37ad8685d9375a0f3ab4fc3a6bb73bffc2a931903688bf",false,
                        "SharedConnectedBloodSpecimen.cs",116,"BloodTreatmentContainerFitNotEstablished",ExpeditionConstraintCodeV1.PrerequisiteRequired,
                        new Command("checkpoint-blood",ally,90,CommandKind.StartHarvestPreservationTreatment,"manufacture.recipe14.set0.component2",inventory:new InventoryRequest(new RuleQuantity(1)))),
                    (()=>ConnectedExpeditionSession.StartWithPostRecoveryEncounter(ClericInitialSelection.AuthoredExample(),ClericRepertoireSelection.AuthoredExample(),ClericMilestoneDeclaration.AuthoredExample()),"wire111-middle.ddsave","c2f1ad548c5e9693a631987e73b71f92bb5a8dbfe53ebc73cfc45ea3441d17a1",false,
                        "SharedCompanionStabilization.cs",39,"ActionAlreadySpent",ExpeditionConstraintCodeV1.AllowanceUnavailable,
                        new Command("checkpoint-medicine",hero,165,CommandKind.StabilizeCompanion,ally)),
                    (()=>ConnectedExpeditionSession.StartWithFerryWraith(ClericInitialSelection.AuthoredExample(),ClericRepertoireSelection.AuthoredExample(),ClericMilestoneDeclaration.AuthoredExample(),BishopEntryRecord.Announced()),"wire114-middle.ddsave","4209e50424c1779faf24c1281d912c70cd3f5f73e9fa96f1ebd08517b702fbf3",false,
                        "SharedClericLongRest.cs",52,"LongRestRequiresSettledEncounterClosure",ExpeditionConstraintCodeV1.PrerequisiteRequired,
                        new Command("checkpoint-long-rest",ally,231,CommandKind.BeginLongRest,"TEST_ONLY.cleric-long-rest-berth")),
                    (()=>ConnectedExpeditionSession.StartWithConsecration(ClericInitialSelection.AuthoredExample(),ClericRepertoireSelection.AuthoredExample(),ClericMilestoneDeclaration.AuthoredExample(),BishopEntryRecord.Announced()),"wire115-middle.ddsave","1393722a086fdb3a332a3495d4ca3736f08a4e1cce329101ead8e8ef0022080a",false,
                        "SharedPortableEquipment.cs",168,"TraversalRequiresStationaryInteraction",ExpeditionConstraintCodeV1.ContextRequired,
                        new Command("checkpoint-club",ally,214,CommandKind.HandlePortableEquipment,"TEST_ONLY.companion-club",inventory:new InventoryRequest(new RuleQuantity(1),handling:HandlingKind.Pickup))),
                    (NewWorkControlExpedition,"r106.ddsave","4d7fc70cd789bf1913d9acbe65a760ddc9b886901baaf9285249f7d495a38d27",true,
                        "TestOnlySharedWorldPolicy.cs",1003,"ManufacturingChoicePending",ExpeditionConstraintCodeV1.RequestUnavailable,
                        new Command("checkpoint-clock",hero,106,CommandKind.AdvanceClock,x:1,y:1)),
                    (NewWorkControlExpedition,"r128.ddsave","7596f7315fbaebf0973354de5b269d916c95726402cc11ce9453def9a59c52bc",true,
                        "SharedWorldCombatPolicy.cs",385,"WrongRegularTurn",ExpeditionConstraintCodeV1.RequestUnavailable,
                        new Command("checkpoint-close",hero,128,CommandKind.EndFixedEncounter,"TEST_ONLY.later-conflict.turn.2")),
                    (ConnectedExpeditionSession.StartWithStowedVial,"wire97-middle.ddsave","da736e4f95975f30ce9dfa8c64f88412a182f3b696493bf0e3857cfa2b064a58",false,
                        "TestOnlySharedWorldPolicy.cs",1124,"TraversalRequiresStationaryInteraction",ExpeditionConstraintCodeV1.ContextRequired,
                        new Command("checkpoint-portion",hero,84,CommandKind.PortionInventory,"TEST_ONLY.clean-pool",inventory:new InventoryRequest(new RuleQuantity(16)))),
                    (ConnectedExpeditionSession.StartWithStowedVial,"wire97-middle.ddsave","da736e4f95975f30ce9dfa8c64f88412a182f3b696493bf0e3857cfa2b064a58",false,
                        "TestOnlySharedWorldPolicy.cs",1124,"TraversalRequiresStationaryInteraction",ExpeditionConstraintCodeV1.ContextRequired,
                        new Command("checkpoint-intake",hero,84,CommandKind.StartIntake,"TEST_ONLY.pack-rations",inventory:new InventoryRequest(new RuleQuantity(1)))),
                    (ConnectedExpeditionSession.StartWithCompanionStabilization,"wire100-middle.ddsave","c3cb9fb92aa660e8200c2e4d0cce8342d3937294b7c79f727d08e2bb9110eb74",false,
                        "SharedPortableEquipment.cs",220,"WrongRegularTurn",ExpeditionConstraintCodeV1.TurnRequired,
                        new Command("checkpoint-portable",hero,175,CommandKind.HandlePortableEquipment,"manufacture.order.104.dose0",
                            inventory:new InventoryRequest(new RuleQuantity(1),handling:HandlingKind.Retrieve)))
                };
                var type=typeof(ConnectedExpeditionSession);var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.Instance;
                foreach(var p in probes)foreach(bool again in new[]{false,true}) {
                    string path=CatalogInput(directory,"2026-11-23-int05-admitted-command-surface/final-read-corrections/"+p.Save,p.Hash,p.Command.Id);
                    var session=p.Factory();session.Restore(path);
                    if(again) {string saved=Path.Combine(directory,p.Command.Id+".again.ddsave");session.Save(saved);session=p.Factory();session.Restore(saved);}
                    var sim=CastingSimulation(session);var before=Bytes(sim);var s=sim.Capture();var c=p.Command;
                    var grant=p.Operator?(Authority)type.GetMethod("SessionCommandGrantV1",flags).Invoke(null,new object[]{c})
                        :(Authority)type.GetMethod("SeatCommandGrant",flags).Invoke(session,new object[]{s,ExpeditionSeat.Player,c});
                    if(!p.Operator)grant=(Authority)type.GetMethod("SubmissionGrantAfterHostPrefixV1",flags).Invoke(session,new object[]{s,ExpeditionSeat.Player,c,grant});
                    var native=sim.AssessCommandFactsV1(grant,c,s.Revision);
                    Require(native.Constraint?.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/"+p.File
                        &&native.Constraint.SourceLine==p.Line&&native.Constraint.NativeCode==p.Token&&native.InitialEligibility==false
                        &&native.ProhibitedCallAttempts.All(x=>x==0),"Original checkpoint selected a different native guard: "+c.Id);
                    var read=p.Operator?session.AssessSessionCommandV1(c,s.Revision):session.AssessCommandV1(ExpeditionSeat.Player,c,s.Revision);
                    Require(read.Disposition==ExpeditionAssessmentDispositionV1.Unavailable&&read.Diagnostic.Code==p.Code,"Indexed checkpoint diagnostic missing: "+c.Id);
                    if(p.Code==ExpeditionConstraintCodeV1.RequestUnavailable)Require(read.Diagnostic.Stage==null&&read.InitialEligibility==null&&read.CommitFeasibility==null,
                        "Operator world permission disclosed a private turn or pending choice.");
                    else {
                        var args=new object[]{s,grant,new Authority("TEST_ONLY.checkpoint-observer",Array.Empty<string>()),c,native.Constraint,default(ExpeditionConstraintCodeV1)};
                        Require((bool)type.GetMethod("TryProjectAssessmentConstraintV1",flags).Invoke(session,args)
                            &&(ExpeditionConstraintCodeV1)args[5]==ExpeditionConstraintCodeV1.RequestUnavailable,"Checkpoint reason ignored independent observation rights.");
                    }
                    Require(before.SequenceEqual(Bytes(sim)),"Checkpoint read changed authoritative state.");
                    var actual=sim.Execute(grant,c);Require(actual.Outcome==Outcome.Rejected&&actual.Code==p.Token&&before.SequenceEqual(Bytes(sim)),"Native denial/rollback changed.");
                    var result=p.Operator?session.SubmitSessionCommandV1(c):session.SubmitCommandV1(ExpeditionSeat.Player,c);
                    Require(result.Legacy.Response==ExpeditionResponse.Unavailable&&result.Diagnostic.Code==p.Code&&before.SequenceEqual(Bytes(sim)),"Checkpoint detailed rejection changed outcome or state.");
                }
            });
            cases.Add("int05_connected_denial_origins_genuine_restore_and_privacy",()=> {
                var probes=new (int Revision,string Hash,string File,int Line,string Token,ExpeditionConstraintCodeV1 Code,Command Command)[]{
                    (16,"84587e676176e20006a81281b1436ec3ee95f8b89460fba85926e0616cd9a7a9","TestOnlyFillingPolicy.cs",130,"WorkerBusy",ExpeditionConstraintCodeV1.ActorBusy,
                        new Command("connected-origin-16-130","TEST_ONLY.companion",16,CommandKind.StartIntake,"TEST_ONLY.clean-pool",0,0,inventory:new InventoryRequest(new RuleQuantity(16,1),"",HandlingKind.Pickup))),
                    (16,"84587e676176e20006a81281b1436ec3ee95f8b89460fba85926e0616cd9a7a9","VesselHandling.cs",47,"WorkerBusy",ExpeditionConstraintCodeV1.ActorBusy,
                        new Command("connected-origin-16-47","TEST_ONLY.companion",16,CommandKind.HandleVessel,"TEST_ONLY.plot-flask",0,0,inventory:new InventoryRequest(new RuleQuantity(1,1),"",HandlingKind.Pickup))),
                    (16,"84587e676176e20006a81281b1436ec3ee95f8b89460fba85926e0616cd9a7a9","SharedWorldCommandQueries.cs",50,"WorkerBusy",ExpeditionConstraintCodeV1.ActorBusy,
                        new Command("connected-origin-16-50","TEST_ONLY.companion",16,CommandKind.BeginWorldStep,"walk",-1,0,inventory:null)),
                    (16,"84587e676176e20006a81281b1436ec3ee95f8b89460fba85926e0616cd9a7a9","SharedPortableEquipment.cs",229,"WorkerBusy",ExpeditionConstraintCodeV1.ActorBusy,
                        new Command("connected-origin-16-229","TEST_ONLY.companion",16,CommandKind.HandlePortableEquipment,"TEST_ONLY.cleric-casting.holy-symbol",0,0,inventory:new InventoryRequest(new RuleQuantity(1,1),"",HandlingKind.Pickup))),
                    (16,"84587e676176e20006a81281b1436ec3ee95f8b89460fba85926e0616cd9a7a9","SharedPortableEquipment.cs",165,"WorkerBusy",ExpeditionConstraintCodeV1.ActorBusy,
                        new Command("connected-origin-16-165","TEST_ONLY.companion",16,CommandKind.HandlePortableEquipment,"TEST_ONLY.companion-club",0,0,inventory:new InventoryRequest(new RuleQuantity(1,1),"",HandlingKind.Pickup))),
                    (17,"6c0fddde1819d4350da3976ec80329490843692c909d9e4e30bd5c28fe62da6b","TestOnlySharedWorldPolicy.cs",418,"OffCalendarLaborOverlapsActivity",ExpeditionConstraintCodeV1.RequestUnavailable,
                        new Command("connected-origin-17-418","TEST_ONLY.companion",17,CommandKind.BeginWorldStep,"run",-1,0,inventory:null)),
                    (27,"9642060263f7aedf423ba2b1208fac8eb531d8cb6b75bd6134f7ffd706c16a6e","TestOnlySharedWorldPolicy.cs",990,"OffCalendarActionAlreadySpent",ExpeditionConstraintCodeV1.RequestUnavailable,
                        new Command("connected-origin-27-990","TEST_ONLY.companion",27,CommandKind.StartIntake,"TEST_ONLY.pack-rations",0,0,inventory:new InventoryRequest(new RuleQuantity(10,1),"",HandlingKind.Pickup))),
                    (30,"925ebe48bfc3b86623efd9383da6f73057a632b5073443aff3d9a8a20ba27f42","SharedHavenMeal.cs",245,"HavenMealUnpackedTakeawayUnsupported",ExpeditionConstraintCodeV1.RequestUnavailable,
                        new Command("connected-origin-30-245","TEST_ONLY.companion",30,CommandKind.BeginWorldStep,"walk",-1,0,inventory:null)),
                    (94,"fa5bf5a434f9b6347b258ea2c7e13f84ae465d48d1121532da0c184a723c60f9","SharedSupplyCache.cs",158,"ActualThievesToolsRequired",ExpeditionConstraintCodeV1.EquipmentRequired,
                        new Command("connected-origin-94-158","TEST_ONLY.actor",94,CommandKind.Interact,"TEST_ONLY.supply-cache",2,0,inventory:null)),
                    (94,"fa5bf5a434f9b6347b258ea2c7e13f84ae465d48d1121532da0c184a723c60f9","SharedConnectedBloodSpecimen.cs",186,"CleanPreservationToolUnavailable",ExpeditionConstraintCodeV1.RequestUnavailable,
                        new Command("connected-origin-94-186","TEST_ONLY.companion",94,CommandKind.OpenPortableContainer,"TEST_ONLY.preservation.sealable-vessel",0,0,inventory:null))
                };
                var flags=System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
                var type=typeof(ConnectedExpeditionSession);
                foreach(var p in probes)foreach(bool restored in new[]{false,true}) {
                    string path=CatalogInput(directory,"2026-11-23-int05-admitted-command-surface/connected-read-repairs/r"+p.Revision.ToString("D3")+".ddsave",p.Hash,"connected-origin-"+p.Revision);
                    var session=NewWorkControlExpedition();session.Restore(path);
                    if(restored) {
                        string again=Path.Combine(directory,"connected-origin-again.ddsave");session.Save(again);
                        session=NewWorkControlExpedition();session.Restore(again);
                    }
                    var sim=CastingSimulation(session);var before=Bytes(sim);var s=sim.Capture();var c=p.Command;
                    var grant=(Authority)type.GetMethod("SeatCommandGrant",flags).Invoke(session,new object[]{s,ExpeditionSeat.Player,c});
                    grant=(Authority)type.GetMethod("SubmissionGrantAfterHostPrefixV1",flags).Invoke(session,new object[]{s,ExpeditionSeat.Player,c,grant});
                    var native=sim.AssessCommandFactsV1(grant,c,s.Revision);
                    Require(native.Constraint?.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/"+p.File
                        &&native.Constraint.SourceLine==p.Line&&native.Constraint.NativeCode==p.Token
                        &&native.InitialEligibility==false&&native.ProhibitedCallAttempts.All(x=>x==0),"Connected exact origin changed: "+p.File+":"+p.Line);
                    var read=session.AssessCommandV1(ExpeditionSeat.Player,c,s.Revision);
                    Require(read.Disposition==ExpeditionAssessmentDispositionV1.Unavailable&&!read.Admissible
                        &&read.Diagnostic.Code==p.Code,"Connected denial mapping mismatch: "+p.File+":"+p.Line+" got "+read.Diagnostic.Code);
                    if(p.Code==ExpeditionConstraintCodeV1.RequestUnavailable)
                        Require(read.Diagnostic.Stage==null&&read.InitialEligibility==null&&read.CommitFeasibility==null,"Protected cause disclosed assessment progress.");
                    // Independently remove observation rights while preserving the actual native origin.
                    // This is a disclosure unit control, not a new gameplay state or producer.
                    var restricted=new Authority("TEST_ONLY.origin-review",Array.Empty<string>());
                    var args=new object[]{s,grant,restricted,c,native.Constraint,default(ExpeditionConstraintCodeV1)};
                    Require((bool)type.GetMethod("TryProjectAssessmentConstraintV1",flags).Invoke(session,args)
                        &&(ExpeditionConstraintCodeV1)args[5]==ExpeditionConstraintCodeV1.RequestUnavailable,"Origin disclosed a cause without independent observation rights.");
                    Require(before.SequenceEqual(Bytes(sim)),"Connected assessment or disclosure mutated canonical state.");
                    var result=session.SubmitCommandV1(ExpeditionSeat.Player,c);
                    Require(result.Legacy.Response==ExpeditionResponse.Unavailable&&result.Diagnostic.Code==p.Code
                        &&before.SequenceEqual(Bytes(sim)),"Connected rejected submission changed state/outcome: "+p.File+":"+p.Line);
                }
            });
            cases.Add("int05_world_run_spent_action_exact_origin_and_restore",()=> {
                string path=CatalogInput(directory,"2026-11-23-int05-admitted-command-surface/connected-read-repairs/r015.ddsave",
                    "070a9665da1dd14b42e6510ecdc277c32b836cca3963132838cf1d338e355596","world-run-spent-action");
                foreach(bool restored in new[]{false,true}) {
                    var session=NewWorkControlExpedition();session.Restore(path);
                    if(restored) {
                        string again=Path.Combine(directory,"world-run-restored.ddsave");session.Save(again);
                        session=NewWorkControlExpedition();session.Restore(again);
                    }
                    var sim=CastingSimulation(session);var before=Bytes(sim);var state=sim.Capture();
                    var c=new Command("world-run-denied",hero,state.Revision,CommandKind.BeginWorldStep,"run",-1,0);
                    var flags=System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic;
                    var grant=(Authority)typeof(ConnectedExpeditionSession).GetField("PlayerGrant",flags).GetValue(null);
                    var native=sim.AssessCommandFactsV1(grant,c,state.Revision);
                    Require(native.Constraint?.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs"
                        &&native.Constraint.SourceLine==420&&native.Constraint.NativeCode=="ActionAlreadySpent"
                        &&native.InitialEligibility==false&&native.ProhibitedCallAttempts.All(x=>x==0),
                        "Genuine route must retain its exact native Dash allowance denial.");
                    var read=session.AssessCommandV1(ExpeditionSeat.Player,c,state.Revision);
                    Require(read.Disposition==ExpeditionAssessmentDispositionV1.Unavailable&&!read.Admissible
                        &&read.Diagnostic.Code==ExpeditionConstraintCodeV1.RequestUnavailable&&read.Diagnostic.Stage==null
                        &&read.InitialEligibility==null&&read.CommitFeasibility==null
                        &&read.KnownFacts.Where(x=>x.Key.StartsWith("ledger.")).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),
                        "A private action ledger must yield a coarse denial without projection failure or progress disclosure.");
                    ExplorationDescription(session,hero,"world.run-declared");
                    Require(before.SequenceEqual(Bytes(sim)),"Running description or assessment changed the genuine saved state.");
                    var result=session.SubmitCommandV1(ExpeditionSeat.Player,c);
                    Require(result.Legacy.Response==ExpeditionResponse.Unavailable&&result.Diagnostic.Code==ExpeditionConstraintCodeV1.RequestUnavailable
                        &&before.SequenceEqual(Bytes(sim)),"Actual denied run changed state or exposed its protected allowance cause.");
                }
            });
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
