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
        private static string OperatorCatalogSignature(ExpeditionCommandCatalogV1 catalog)
            =>System.Text.Json.JsonSerializer.Serialize(catalog);
        private static void AssertOperatorCatalog(ConnectedExpeditionSession session)
        {
            var sim=CastingSimulation(session);var state=sim.Capture();var before=Bytes(sim);
            var catalog=session.DescribeSessionCommandsV1(state.Revision);
            Require(catalog.Disposition==ExpeditionCatalogDispositionV1.Available&&catalog.ApiVersion==1&&catalog.TestOnly
                &&catalog.ObservedRevision==state.Revision&&catalog.Actor==ConnectedExpeditionSession.Hero
                &&catalog.Operations.Select(x=>x.Kind).SequenceEqual(new[]{CommandKind.AdvanceClock,CommandKind.EndFixedEncounter}),
                "Operator catalog lost its envelope, native kind order or supported empty description.");
            var clock=catalog.Operations[0];var close=catalog.Operations[1];
            Require(catalog.Operations.All(x=>x.RequiredAbsentPayloads.SequenceEqual(new[]{"Command.Combat","Command.Inventory",
                "Command.IntimidatingPresence","Command.Guidance","Command.SanctuaryResponse"})),
                "Catalog lost exact EMPTY/CLOCK_RATIO payload bindings or imposed a blanket null rule.");
            Require(clock.Examples.Count==3&&clock.ExampleCoverage==ExpeditionDomainKindV1.IllustrativeOnly
                &&clock.Examples.Select(x=>x.Command.X+"/"+x.Command.Y).SequenceEqual(new[]{"1/1","1/2","6/1"}),
                "Clock recipes differ from accepted finite examples or claim exhaustive rational coverage.");
            Require(clock.Parameters.Single(x=>x.ParameterPath=="Command.Target").Alternatives.Single().Identity==""
                &&clock.Parameters.Single(x=>x.ParameterPath=="Command.ExpectedRevision").IntegerWidth==ExpeditionIntegerWidthV1.Int64,
                "Empty target became absence or command revision lost Int64 width.");
            foreach(string path in new[]{"Command.X","Command.Y"}) {
                var domain=clock.Parameters.Single(x=>x.ParameterPath==path);
                Require(domain.DomainKind==ExpeditionDomainKindV1.Constrained&&domain.Alternatives.Count==0
                    &&domain.LowerBound.Integer==1&&domain.UpperBound.Integer==int.MaxValue
                    &&domain.IntegerWidth==ExpeditionIntegerWidthV1.Int32&&domain.LowerInclusive&&domain.UpperInclusive,
                    "Clock ratio domain invented a quantum, dropped bounds or widened native integers.");
            }
            Require(clock.KnownCosts.Single().Amount==null
                &&clock.KnownCosts.Single().Kind==ExpeditionCostKindV1.RequestedElapsedTime
                &&clock.KnownCosts.Single().ParameterReferences.SequenceEqual(new[]{"Command.X","Command.Y"})
                &&close.KnownCosts.Single().Amount==null&&close.ConditionalObligations.Count==2,
                "Descriptor predicted an elapsed interval, paid action or closure result.");
            int expectedClose=state.InventoryCombat&&state.Encounter!=null&&!string.IsNullOrEmpty(state.Encounter.CurrentTurnId)?1:0;
            Require(close.Examples.Count==expectedClose
                &&close.Parameters.Single(x=>x.ParameterPath=="Command.Target").Alternatives.Count==expectedClose,
                "Close target enumeration depended on private eligibility or guessed an absent token.");
            if(expectedClose!=0)Require(close.Examples.Single().Command.Target==state.Encounter.CurrentTurnId,
                "Close example did not preserve actual current turn.");
            var all=catalog.Operations.SelectMany(x=>x.Examples).ToArray();
            Require(all.Select(x=>x.Command.Id).Distinct().Count()==all.Length
                &&all.All(x=>x.Command.ExpectedRevision==state.Revision&&x.Command.Actor==ConnectedExpeditionSession.Hero
                    &&x.Command.Id.StartsWith("hc1.r",StringComparison.Ordinal)&&x.Command.Id.Length<=57),
                "Example IDs or current request identity changed.");
            foreach(var example in all) {
                Require(example.Assessment.Disposition==session.AssessSessionCommandV1(example.Command,state.Revision).Disposition,
                    "Catalog substituted a different admission result.");
                Require(example.Assessment.KnownFacts.Single(x=>x.Key=="clock.pending.owner_decision.current").Availability==ExpeditionFactAvailabilityV1.Withheld,
                    "Operator description gained a private pending decision.");
            }
            Require(OperatorCatalogSignature(catalog)==OperatorCatalogSignature(session.DescribeSessionCommandsV1(state.Revision))
                &&before.SequenceEqual(Bytes(sim)),"Repeated catalog reads changed output, RNG, receipts or state.");
            var stale=session.DescribeSessionCommandsV1(state.Revision+1);
            Require(stale.Disposition==ExpeditionCatalogDispositionV1.StaleObservation&&stale.Operations.Count==0
                &&stale.Diagnostic.Code==ExpeditionConstraintCodeV1.ObservationRevisionStale,
                "Stale catalog disclosed current domains or examples.");
            var list=(IList<ExpeditionCommandDescriptionV1>)catalog.Operations;
            bool blocked=false;try{list.Clear();}catch(NotSupportedException){blocked=true;}
            Require(blocked&&catalog.Operations.Count==2,"Catalog exposed a mutable collection.");
        }
        private static void AddAdmittedOperatorCatalogCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_operator_catalog_fractional_restore_and_connected_closure",()=> {
                var session=ConnectedExpeditionSession.Start();AssertOperatorCatalog(session);
                session.SetSeatEnabled(ExpeditionSeat.Player,false);AssertOperatorCatalog(session);
                session.SetSeatEnabled(ExpeditionSeat.Player,true);
                var fraction=session.DescribeSessionCommandsV1(0).Operations[0].Examples.Single(x=>x.Command.Y==2).Command;
                Require(session.SubmitSessionCommand(fraction).Response==ExpeditionResponse.Committed
                    &&CastingSimulation(session).Capture().RuleClock==new RuleTime(1,2),"Real illustrative fraction failed to execute exactly.");
                string path=Path.Combine(directory,"operator-catalog-fraction.ddsave");session.Save(path);
                var restored=ConnectedExpeditionSession.Start();restored.Restore(path);
                Require(OperatorCatalogSignature(session.DescribeSessionCommandsV1(1))==OperatorCatalogSignature(restored.DescribeSessionCommandsV1(1)),
                    "Catalog changed after strict restore.");
                var next=session.DescribeSessionCommandsV1(1).Operations[0].Examples.First().Command;
                foreach(var current in new[]{session,restored}) {
                    Require(current.SubmitSessionCommand(fraction).Response==ExpeditionResponse.Duplicate,"Original example did not retry after restore.");
                    Require(current.SubmitSessionCommand(next).Response==ExpeditionResponse.Committed,"Continued generated command failed.");
                    AssertOperatorCatalog(current);
                }
                Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(restored))),"Generated continuation diverged after restore.");
                // Existing genuine public encounter path. No detached combat setup.
                var live=ConnectedExpeditionSession.Start();bool sawClose=false,sawDeniedClose=false;
                foreach(var command in QualityWalkthrough().Take(15)) {
                    AssertOperatorCatalog(live);
                    var view=live.DescribeSessionCommandsV1(CastingSimulation(live).Capture().Revision);
                    var close=view.Operations[1].Examples.SingleOrDefault();
                    if(close!=null&&!close.Assessment.Admissible)sawDeniedClose=true;
                    bool op=command.Kind==CommandKind.AdvanceClock||command.Kind==CommandKind.EndFixedEncounter;
                    if(command.Kind==CommandKind.EndFixedEncounter) {
                        Require(close!=null&&close.Assessment.Admissible,"Genuine resolved encounter lacked its close example.");
                        path=Path.Combine(directory,"operator-catalog-before-close.ddsave");live.Save(path);
                        var reloaded=ConnectedExpeditionSession.Start();reloaded.Restore(path);
                        Require(OperatorCatalogSignature(view)==OperatorCatalogSignature(reloaded.DescribeSessionCommandsV1(view.ObservedRevision)),
                            "Close domain changed after strict restore.");
                        Require(live.SubmitSessionCommand(close.Command).Response==ExpeditionResponse.Committed
                            &&reloaded.SubmitSessionCommand(close.Command).Response==ExpeditionResponse.Committed,
                            "Actual generated close failed.");
                        Require(Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(reloaded))),"Generated close diverged after restore.");
                        sawClose=true;break;
                    }
                    var result=op?live.SubmitSessionCommand(command):live.Submit(command.Actor==ConnectedExpeditionSession.FirstOpponent
                        ?ExpeditionSeat.FirstOpponent:ExpeditionSeat.Player,command);
                    Require(result.Response==ExpeditionResponse.Committed,"Original connected route failed: "+command.Id);
                }
                Require(sawClose&&sawDeniedClose,"Did not exercise supported denied and admissible real close domains.");
                AssertOperatorCatalog(live);
            });
            cases.Add("int05_example_ids_principal_isolation_and_core_order",()=> {
                // Detached DTO invariant: request empty sentinels never become available facts.
                var valueType=typeof(ExpeditionValueV1);
                var empty=(ExpeditionValueV1)valueType.GetMethod("OfParameterIdentityV1",BindingFlags.Static|BindingFlags.NonPublic)
                    .Invoke(null,new object[]{""});
                var definitionType=valueType.Assembly.GetType("Decennium.Foundation.Laboratory.ExpeditionFactDefinitionV1",true);
                foreach(var cardinality in new[]{ExpeditionCardinalityV1.Scalar,ExpeditionCardinalityV1.List}) {
                    var definition=definitionType.GetConstructors(BindingFlags.Instance|BindingFlags.NonPublic).Single().Invoke(new object[]{
                        "test.parameter-only-sentinel",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.CurrentObservation,
                        cardinality,null,null,null,false,true,false,false,null});
                    bool rejected=false;
                    try { typeof(ExpeditionFactV1).GetConstructors(BindingFlags.Instance|BindingFlags.NonPublic).Single().Invoke(new object[]{
                        definition,ExpeditionFactAvailabilityV1.ObservedCurrent,cardinality==ExpeditionCardinalityV1.Scalar?empty:null,
                        cardinality==ExpeditionCardinalityV1.List?new[]{empty}:null,null,null}); }
                    catch(TargetInvocationException e) when(e.InnerException is ArgumentException){rejected=true;}
                    Require(rejected,"Parameter empty sentinel escaped into an available identity fact.");
                }
                var type=typeof(ConnectedExpeditionSession).Assembly.GetType("Decennium.Foundation.Laboratory.ConnectedCommandExampleIdsV1",true);
                var allocate=type.GetMethod("Allocate",BindingFlags.Instance|BindingFlags.NonPublic);
                object Create(CommandReceipt[] receipts)=>Activator.CreateInstance(type,BindingFlags.Instance|BindingFlags.NonPublic,null,
                    new object[]{receipts,"own"},null);
                string Id(object ids,long revision=35,CommandKind kind=CommandKind.AdvanceClock,int variant=0,int example=0)
                    =>(string)allocate.Invoke(ids,new object[]{revision,kind,variant,example});
                const string prefix="hc1.rz.k2.v0.e0.n";
                var ids=Create(new[]{new CommandReceipt{Principal="own",Id=prefix+"0"},new CommandReceipt{Principal="foreign",Id=prefix+"1"},
                    new CommandReceipt{Principal="own",Id=prefix+"z"}});
                Require(Id(ids)==prefix+"1"&&Id(ids)==prefix+"2","Example allocator leaked foreign receipts, skipped nonce gaps or reused emitted ID.");
                var high=Id(Create(Array.Empty<CommandReceipt>()),long.MaxValue,(CommandKind)int.MaxValue,int.MaxValue,int.MaxValue);
                Require(high=="hc1.r1y2p0ij32e8e7.kzik0zj.vzik0zj.ezik0zj.n0"&&high.Length<=57,"Base36 exact-width envelope changed.");
                var a=new Command("id-a",ConnectedExpeditionSession.Hero,0,CommandKind.AdvanceClock,x:10,y:1);
                var b=new Command("id-b",ConnectedExpeditionSession.Hero,0,CommandKind.AdvanceClock,x:2,y:1);
                var same=new Command("other-id",a.Actor,0,a.Kind,x:10,y:1);
                Require(CommandCanonicalOrderV1.Compare(a,b)<0&&CommandCanonicalOrderV1.Compare(a,same)==0,
                    "Core order became numerical or incorporated command IDs.");
            });
        }
    }
}
#endif
