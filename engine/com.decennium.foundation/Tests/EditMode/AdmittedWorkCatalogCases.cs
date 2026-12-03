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
        private static ExpeditionCommandDescriptionV1 WorkDescription(ConnectedExpeditionSession live,string actor,string variant)
        {
            var sim=CastingSimulation(live);var before=Bytes(sim);var state=sim.Capture();
            var read=live.DescribeCommandsV1(ExpeditionSeat.Player,actor,state.Revision);
            var work=read.Operations.Where(d=>d.VariantKey.StartsWith("fill.")||d.VariantKey.StartsWith("mining.")
                ||d.VariantKey.StartsWith("research.")||d.VariantKey.StartsWith("manufacture.")).ToArray();
            Require(work.Length==26,"Work catalog lost fixed variants: "+work.Length);
            foreach(var d in work)foreach(var e in d.Examples)
                Require(e.Assessment.Disposition!=ExpeditionAssessmentDispositionV1.ProjectionUnavailable,
                    "Work diagnostic missing: "+state.Revision+"/"+d.VariantKey+"/"+e.Command.Target+"/"+e.Assessment.Diagnostic?.Code);
            Require(before.SequenceEqual(Bytes(sim)),"Work catalog mutated state.");
            return work.Single(d=>d.VariantKey==variant);
        }
        private static void WorkExecute(ConnectedExpeditionSession live,string directory,string actor,string variant,
            Func<ExpeditionCommandExampleV1,bool> choose=null)
        {
            var d=WorkDescription(live,actor,variant);var e=choose==null?d.Examples.Single():d.Examples.Single(choose);
            string path=Path.Combine(directory,"work-catalog-"+ShortRestCapture(live).Revision+"-"+variant+".ddsave");
            live.Save(path);var replay=NewWorkControlExpedition();replay.Restore(path);
            ExecuteCatalogPair(live,replay,ExpeditionSeat.Player,e);
        }
        private static void AssertWorkDenialV1(ConnectedExpeditionSession live,string directory,Command command,
            ExpeditionConstraintCodeV1 code,string nativeCode,string nativeFile,int nativeLine)
        {
            string saved=Path.Combine(directory,command.Id+".ddsave");live.Save(saved);
            var restored=NewWorkControlExpedition();restored.Restore(saved);
            foreach(var session in new[]{live,restored}) {
                var sim=CastingSimulation(session);var before=Bytes(sim);var state=sim.Capture();
                var assessment=session.AssessCommandV1(ExpeditionSeat.Player,command,state.Revision);
                Require(assessment.Disposition==ExpeditionAssessmentDispositionV1.Unavailable
                    &&assessment.Diagnostic.Code==code&&assessment.Diagnostic.Stage==ExpeditionDiagnosticStageV1.NativeEligibility
                    &&assessment.InitialEligibility==false&&assessment.CommitFeasibility==null
                    &&assessment.KnownFacts.All(f=>f.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable),
                    "Exact public work denial is missing or technical.");
                var result=session.SubmitCommandV1(ExpeditionSeat.Player,command);
                Require(result.Disposition==ExpeditionSubmissionDispositionV1.Rejected&&result.Legacy.Response==ExpeditionResponse.Unavailable
                    &&result.DetailAvailability==ExpeditionResultDetailAvailabilityV1.Available&&result.Diagnostic.Code==code
                    &&result.Diagnostic.Stage==ExpeditionDiagnosticStageV1.NativeEligibility&&result.MatchingReceiptRevision==null
                    &&before.SequenceEqual(Bytes(sim)),"Work denial changed native outcome/state or lost actual provenance.");
                // Mechanical projection control only: an unowned observation cannot
                // use the reached origin to learn profile/choice progress.
                var method=typeof(ConnectedExpeditionSession).GetMethod("TryProjectWorkCatalogConstraintV1",
                    System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                var args=new object[]{state,new Authority("int05.unowned",Array.Empty<string>()),command,
                    new NativeCommandConstraintV1(nativeCode,"engine/com.decennium.foundation/Laboratory/Model/"+nativeFile+".cs",nativeLine),null};
                Require((bool)method.Invoke(session,args)&&(ExpeditionConstraintCodeV1)args[4]==ExpeditionConstraintCodeV1.RequestUnavailable
                    &&before.SequenceEqual(Bytes(sim)),"Unowned work origin disclosed protected details or changed state.");
            }
        }
        private static void AddAdmittedWorkCatalogCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_work_catalog_fill_generated_fractional_restore",()=>{
                var live=NewWorkControlExpedition();const string actor=ConnectedExpeditionSession.Companion,hero=ConnectedExpeditionSession.Hero;
                Snapshot State()=>ShortRestCapture(live);
                void Execute(string v,Func<ExpeditionCommandExampleV1,bool> choose=null)=>WorkExecute(live,directory,actor,v,choose);
                void Clock(int n,int d=1)=>ClericCommit(live,hero,CommandKind.AdvanceClock,x:n,y:d);
                var start=WorkDescription(live,actor,"fill.start");
                Require(start.Parameters.Single(p=>p.ParameterPath=="Command.Inventory.Handling").Requirement==ExpeditionParameterRequirementV1.Required
                    &&start.KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.UsableHands).Amount.Integer==2
                    &&start.KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.ReservedWorkDuration).Amount.Time==new RuleTime(60),"Fill source costs changed.");
                var amount=start.Parameters.Where(p=>p.ParameterPath=="Command.Inventory.Amount").ToArray();
                Require(amount.Any(p=>p.WhenParameterPath=="Command.Target")&&amount.Any(p=>p.WhenParameterPath=="Command.Inventory.Destination")
                    &&amount.All(p=>!p.LowerInclusive&&p.UnitId==TestOnlyInventoryPolicy.WaterUnit),"Fill source/capacity intersection lost its exact unit or strict positive bound.");
                Func<ExpeditionCommandExampleV1,bool> half=e=>e.Command.Target==TestOnlyFillingPolicy.SupplyId
                    &&e.Command.Inventory.Destination==TestOnlyFillingPolicy.CompanionSkinId&&e.Command.Inventory.Amount==new RuleQuantity(1,2);
                uint rng=State().RandomState;Execute("fill.start",half);Clock(1,2);Execute("fill.pause");
                var resume=WorkDescription(live,actor,"fill.resume");
                Require(resume.Examples.Single().KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.ReservedWorkDuration).Amount.Time==new RuleTime(119,2)
                    &&State().WaterFills.Single().Progress==new RuleTime(1,2),"Fractional fill lost exact retained labor.");
                Clock(6);Execute("fill.resume");
                string pending=Path.Combine(directory,"work-fill-pending.ddsave");live.Save(pending);var clone=NewWorkControlExpedition();clone.Restore(pending);
                Clock(119,2);ClericCommit(clone,hero,CommandKind.AdvanceClock,x:119,y:2);
                Require(Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(clone)))&&State().RandomState==rng
                    &&State().WaterFills.Single().Status==WaterFillStatus.Complete,"Fill completion replay or RNG changed.");
                var filled=State().WaterFills.Single();Require(State().Work.Lots.Single(l=>l.Id==filled.OutputLotId).Amount==new RuleQuantity(1,2),"Fill did not transfer exactly half a pint.");
                Execute("fill.start",half);Execute("fill.cancel");
                Require(State().WaterFills.Last().Status==WaterFillStatus.Cancelled
                    &&State().Work.Lots.Single(l=>l.Id==filled.OutputLotId).Amount==new RuleQuantity(1,2),"Cancel moved water.");
                live.Save(Path.Combine(directory,"work-fill-complete.ddsave"));
            });
            cases.Add("int05_work_catalog_mining_generated_controls_restore",()=>{
                var live=NewWorkControlExpedition();foreach(var c in QualityWalkthrough().Take(15))CommitVialRoute(live,c);
                var native=QualityWalkthrough().Single(c=>c.Kind==CommandKind.StartMining);string actor=native.Actor;
                Snapshot State()=>ShortRestCapture(live);
                var start=WorkDescription(live,actor,"mining.start");
                Require(start.KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.ReservedInventory).Amount==null
                    &&start.KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.ReservedWorkDuration).Formula==ExpeditionCostFormulaV1.MiningSelectedCategoryDuration,
                    "Mining disclosed private preclaim mass or lost its duration formula.");
                Require(start.Examples.Any(e=>e.Command.MiningSelection.Hurried)&&start.Examples.Any(e=>e.Command.MiningSelection.Ability==MiningAbilityChoice.Strength)
                    &&start.Examples.Any(e=>e.Command.MiningSelection.FailureVictimPreference!="")&&start.Examples.Any(e=>e.Command.MiningSelection.CriticalRecoveryPreference!=""),"Mining recipe choices were eligibility-filtered.");
                foreach(var e in start.Examples) {
                    int categories=start.Parameters.Single(p=>p.ParameterPath=="Command.MiningSelection.CategoryIds").Examples.Count;
                    int minutes=Math.Max(1,(60*e.Command.MiningSelection.CategoryIds.Length+categories-1)/categories);
                    if(e.Command.MiningSelection.Hurried)minutes=(minutes+1)/2;
                    Require(e.KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.ReservedWorkDuration).Amount.Time==new RuleTime(minutes*60),"Mining exact cost disagrees with independently derived source duration.");
                }
                var selected=native.MiningSelection;
                AssertWorkDenialV1(live,directory,new Command("work.denial.assistant",actor,State().Revision,native.Kind,native.Target,
                    miningSelection:new MiningSelectionRequest(selected.DepositVersionId,selected.CategoryIds,selected.Ability,selected.Hurried,
                        selected.FailureVictimPreference,selected.CriticalRecoveryPreference,ConnectedExpeditionSession.Hero)),
                    ExpeditionConstraintCodeV1.OperationNotSelected,"MiningAssistantRequiresSchema77","SharedMining",1130);
                WorkExecute(live,directory,actor,"mining.start",e=>CommandCanonicalOrderV1.Compare(e.Command,native)==0);
                ClericCommit(live,ConnectedExpeditionSession.Hero,CommandKind.AdvanceClock,x:1,y:2);
                WorkExecute(live,directory,actor,"mining.pause.working");var job=State().MiningAttempts.Single();
                Require(WorkDescription(live,actor,"mining.resume.paused").Examples.Single().KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.ReservedWorkDuration).Amount.Time
                    ==new RuleTime(job.DurationSeconds*2-1,2),"Mining resume lost fractional labor.");
                WorkExecute(live,directory,actor,"mining.resume.paused");
                string pending=Path.Combine(directory,"work-mining-pending.ddsave");live.Save(pending);var clone=NewWorkControlExpedition();clone.Restore(pending);
                ClericCommit(live,ConnectedExpeditionSession.Hero,CommandKind.AdvanceClock,x:job.DurationSeconds*2-1,y:2);
                ClericCommit(clone,ConnectedExpeditionSession.Hero,CommandKind.AdvanceClock,x:job.DurationSeconds*2-1,y:2);
                Require(Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(clone)))&&State().MiningAttempts.Single().Status==MiningAttemptStatus.Success,"Mining completion replay failed.");
                live.Save(Path.Combine(directory,"work-mining-complete.ddsave"));
            });
            cases.Add("int05_work_catalog_knowledge_generated_quality_continuation",()=>{
                var live=NewWorkControlExpedition();const string actor=ConnectedExpeditionSession.Companion;
                var unknown=WorkDescription(live,actor,"manufacture.recipe4.start");
                Require(unknown.KnownCosts.All(c=>c.Kind==ExpeditionCostKindV1.ImmediateElapsedTime),"Unknown recipe disclosed ingredient or phase quantities.");
                var kinds=new[]{CommandKind.StartFormulaResearch,CommandKind.ResumeFormulaWork,CommandKind.StartManufacturing};
                foreach(var native in QualityWalkthrough()) {
                    if(kinds.Contains(native.Kind)) {
                        string variant=native.Kind==CommandKind.StartFormulaResearch?"research.start":native.Kind==CommandKind.ResumeFormulaWork?"research.resume.paused":"manufacture.recipe4.start";
                        WorkExecute(live,directory,actor,variant,e=>CommandCanonicalOrderV1.Compare(e.Command,native)==0);
                    } else CommitVialRoute(live,native);
                }
                var before=ShortRestCapture(live);Require(before.ManufacturingOrders.Single().Status==ManufacturingStatus.AwaitingChoice,"Genuine producer did not reach quality decision.");
                AssertWorkDenialV1(live,directory,new Command("work.denial.standard",actor,before.Revision,CommandKind.ResolveManufacturingQuality,
                    before.ManufacturingOrders.Single().Id,0,0),ExpeditionConstraintCodeV1.ChoiceUnavailable,
                    "NoManufacturingQualityChoice","SharedManufacturing",180);
                AssertWorkDenialV1(live,directory,new Command("work.denial.cancel-pending",actor,before.Revision,CommandKind.CancelManufacturing,
                    before.ManufacturingOrders.Single().Id),ExpeditionConstraintCodeV1.ChoicePending,
                    "ManufacturingChoicePending","TestOnlySharedWorldPolicy",1003);
                var choice=WorkDescription(live,actor,"manufacture.quality.exceptional.durability");
                Require(choice.KnownCosts.All(c=>c.Kind!=ExpeditionCostKindV1.ImmediateElapsedTime)
                    &&WorkDescription(live,actor,"manufacture.quality.masterwork.fullyield").Examples.Count==0,"Quality response invented immediate time or a Masterwork opportunity.");
                WorkExecute(live,directory,actor,"manufacture.quality.exceptional.durability");
                var state=ShortRestCapture(live);Require(state.ManufacturingOrders.Single().Status==ManufacturingStatus.Complete,"Quality selection did not complete real batch.");
                var read=ReadKnowledgeFactsV1(live,choice.Examples.Single().Command);
                Require(OperatorFact(read,"manufacture.output.ids").Values.Count==5
                    &&read.KnownFacts.Where(f=>f.Key=="manufacture.output.maximum_structural_hp").All(f=>f.Value.Integer==2),"Durability no longer produces five two-HP vials.");
                ClericCommit(live,actor,CommandKind.BeginWorldStep,"walk",x:1);
                ClericCommit(live,ConnectedExpeditionSession.Hero,CommandKind.AdvanceClock,x:6,y:1);
                live.Save(Path.Combine(directory,"work-quality-continued.ddsave"));
            });
            cases.Add("int05_work_catalog_knowledge_fractional_cancel",()=>{
                foreach(bool research in new[]{true,false}) {
                    var live=NewWorkControlExpedition();foreach(var c in QualityWalkthrough().Take(research?94:104))CommitVialRoute(live,c);
                    const string actor=ConnectedExpeditionSession.Companion;string family=research?"research":"manufacture";
                    ClericCommit(live,ConnectedExpeditionSession.Hero,CommandKind.AdvanceClock,x:1,y:2);
                    WorkExecute(live,directory,actor,family+".pause.working");
                    var state=ShortRestCapture(live);var work=research?state.FormulaWork.Single().Work:state.ManufacturingOrders.Single().Work;
                    Require(work.Labor==new RuleTime(1,2)&&work.Retained==(research?new RuleTime(1,2):default),"Knowledge retention and manufacturing phase loss were flattened.");
                    WorkExecute(live,directory,actor,family+".resume.paused");
                    WorkExecute(live,directory,actor,family+".cancel.working");
                    state=ShortRestCapture(live);
                    Require(research?state.FormulaWork.Single().Status==FormulaWorkStatus.Cancelled:state.ManufacturingOrders.Single().Status==ManufacturingStatus.Cancelled,"Generated cancellation failed.");
                    live.Save(Path.Combine(directory,"work-"+family+"-cancelled.ddsave"));
                }
            });
            cases.Add("int05_work_catalog_protected_fill_origins_and_native_payload",()=>{
                var live=NewWorkControlExpedition();const string actor=ConnectedExpeditionSession.Companion;
                var read=WorkDescription(live,actor,"fill.start");
                var denied=read.Examples.First(e=>e.Command.Target==SpellCastingProfile.ContaminatedWaterId);
                Require(!denied.Assessment.Admissible&&denied.Assessment.Diagnostic.Code==ExpeditionConstraintCodeV1.RequestUnavailable
                    &&denied.Assessment.Diagnostic.Stage==null&&denied.Assessment.InitialEligibility==null&&denied.Assessment.CommitFeasibility==null,
                    "Contaminated-source rejection disclosed its origin or eligibility progress.");
                var before=Bytes(CastingSimulation(live));live.Submit(ExpeditionSeat.Player,denied.Command);
                Require(before.SequenceEqual(Bytes(CastingSimulation(live))),"Rejected fill mutated state.");
                // Detached source/destination hidden-cause controls; never saved or claimed as genuine gameplay.
                var s=ShortRestCapture(live);var clean=read.Examples.First(e=>e.Command.Target==TestOnlyFillingPolicy.SupplyId).Command;
                var destination=s.Copy();destination.VesselContents=destination.VesselContents
                    .Where(v=>v.LotId!=SpellCastingProfile.ContaminatedWaterId)
                    .Append(new VesselContentRecord(SpellCastingProfile.ContaminatedWaterId,clean.Inventory.Destination)).ToArray();
                var first=SpellCastingProfile.PhysicalConstraintV1(s,denied.Command);
                var second=SpellCastingProfile.PhysicalConstraintV1(destination,clean);
                Require(first.SourceLine==37&&second.SourceLine==41,"Detached controls did not reach the two exact native origins.");
                var method=typeof(ConnectedExpeditionSession).GetMethod("TryProjectWorkCatalogConstraintV1",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                foreach(var pair in new[]{(s,denied.Command,first),(destination,clean,second)}) {
                    var args=new object[]{pair.Item1,CastingAuthority(),pair.Item2,pair.Item3,null};
                    Require((bool)method.Invoke(live,args)&&(ExpeditionConstraintCodeV1)args[4]==ExpeditionConstraintCodeV1.RequestUnavailable,
                        "Hidden source and destination causes received different projection.");
                }
                foreach(var c in QualityWalkthrough().Take(93))CommitVialRoute(live,c);
                var research=WorkDescription(live,actor,"research.start");
                Require(!research.RequiredAbsentPayloads.Contains("Command.MiningSelection"),"Research descriptor invented a forbidden native optional field.");
                var original=research.Examples.Single().Command;
                var legacy=new Command("work.catalog.legacy-research",actor,original.ExpectedRevision,original.Kind,original.Target,
                    miningSelection:QualityWalkthrough().Single(c=>c.Kind==CommandKind.StartMining).MiningSelection);
                var sim=CastingSimulation(live);before=Bytes(sim);var assessment=live.AssessCommandV1(ExpeditionSeat.Player,legacy,sim.Capture().Revision);
                Require(!assessment.Admissible&&assessment.Disposition==ExpeditionAssessmentDispositionV1.Unavailable&&before.SequenceEqual(Bytes(sim)),"Receipt-grammar assessment lost its proven refusal or changed state.");
                Require(assessment.InitialEligibility==true&&assessment.CommitFeasibility==false
                    &&assessment.Diagnostic.Code==ExpeditionConstraintCodeV1.InvalidRequest
                    &&assessment.Diagnostic.Stage==ExpeditionDiagnosticStageV1.CommitValidation
                    &&assessment.Diagnostic.StageAvailability==ExpeditionFactAvailabilityV1.ObservedCurrent
                    &&assessment.MatchingReceiptRevision==null
                    &&research.ConditionalObligations.Any(o=>o.ConsequenceCode==ExpeditionObligationConsequenceV1.NonMiningReceiptCannotEncodeMiningPayload),
                    "Selected receipt grammar lost initial eligibility, commit impossibility, or its exact disclosed stage.");
                Require(live.Submit(ExpeditionSeat.Player,legacy).Response==ExpeditionResponse.Unavailable
                    &&before.SequenceEqual(Bytes(sim)),"Existing receipt-validation refusal did not roll back atomically.");
            });
        }
    }
}
#endif
