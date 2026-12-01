#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static readonly CommandKind[] WorkCatalogKindsV1={CommandKind.StartWaterFill,CommandKind.PauseWaterFill,
            CommandKind.ResumeWaterFill,CommandKind.CancelWaterFill,CommandKind.StartMining,CommandKind.PauseMining,CommandKind.ResumeMining,
            CommandKind.StartFormulaResearch,CommandKind.PauseFormulaWork,CommandKind.ResumeFormulaWork,CommandKind.CancelFormulaWork,
            CommandKind.StartManufacturing,CommandKind.PauseManufacturing,CommandKind.ResumeManufacturing,CommandKind.CancelManufacturing,
            CommandKind.ResolveManufacturingQuality};

        private static ExpeditionCostDescriptionV1 WorkZeroV1()=>new ExpeditionCostDescriptionV1("work.immediate-time",
            ExpeditionCostKindV1.ImmediateElapsedTime,ExpeditionCostTriggerV1.Request,ExpeditionValueV1.OfTime(new RuleTime(0)));
        private static ExpeditionCostDescriptionV1 WorkDurationV1(string key,RuleTime amount,string target=null)
            =>target==null?new ExpeditionCostDescriptionV1(key,ExpeditionCostKindV1.ReservedWorkDuration,
                ExpeditionCostTriggerV1.NativeWorkReservation,ExpeditionValueV1.OfTime(amount),"Command.Actor","Command.Target")
            :new ExpeditionCostDescriptionV1(key,ExpeditionCostKindV1.ReservedWorkDuration,ExpeditionCostTriggerV1.NativeWorkReservation,
                ExpeditionValueV1.OfTime(amount),"Command.Target",ExpeditionValueV1.OfParameterIdentityV1(target),new[]{"Command.Actor","Command.Target"});
        private static ExpeditionConditionalObligationV1 WorkObligationV1(string key,ExpeditionObligationConditionV1 condition,
            ExpeditionObligationConsequenceV1 consequence)=>new ExpeditionConditionalObligationV1(key,
                ExpeditionDiagnosticStageV1.NativeContinuation,condition,consequence,"Command.Target");
        private static CommandDescriptionDraftV1 WorkDraftV1(Snapshot s,string actor,ConnectedCommandExampleIdsV1 ids,
            CommandKind kind,string variant,int ordinal,IEnumerable<string> targets,IEnumerable<Command> recipes,
            IEnumerable<ExpeditionCostDescriptionV1> costs,IEnumerable<ExpeditionConditionalObligationV1> obligations,
            IEnumerable<ExpeditionParameterDomainV1> extra=null,int[] xs=null,int[] ys=null,string payload=null,
            Func<Command,ExpeditionCostDescriptionV1[]> exampleCosts=null)
        {
            var parameters=CatalogCommonV1(kind,actor,s.Revision,targets.OrderBy(x=>x,StringComparer.Ordinal));
            foreach(var axis in new[]{("Command.X",xs??new[]{0}),("Command.Y",ys??new[]{0})})
                parameters.Add(new ExpeditionParameterDomainV1(axis.Item1,ExpeditionValueKindV1.Integer,ExpeditionParameterRequirementV1.Required,
                    ExpeditionDomainKindV1.FiniteComplete,axis.Item2.Select(ExpeditionValueV1.OfInteger),width:ExpeditionIntegerWidthV1.Int32));
            parameters.Add(CatalogCodesV1("Command.OverwatchRider",typeof(OverwatchRider).FullName,new[]{ExpeditionValueV1.OfOverwatchRiderV1(OverwatchRider.None)}));
            if(extra!=null)parameters.AddRange(extra);
            var canonical=recipes.ToArray();Array.Sort(canonical,CommandCanonicalOrderV1.Compare);var unique=new List<Command>();
            foreach(var c in canonical)if(unique.Count==0||CommandCanonicalOrderV1.Compare(unique[unique.Count-1],c)!=0)unique.Add(c);
            var commands=unique.Select((c,i)=>CatalogReidentifyV1(c,ids.Allocate(s.Revision,kind,ordinal,i))).ToArray();
            var known=costs.ToArray();
            return new CommandDescriptionDraftV1{Kind=kind,Variant=variant,Ordinal=ordinal,Support=ExpeditionOperationSupportV1.Selected,
                Parameters=parameters.ToArray(),Costs=known,Obligations=(kind==CommandKind.StartFormulaResearch||kind==CommandKind.PauseFormulaWork||kind==CommandKind.ResumeFormulaWork
                    ||kind==CommandKind.CancelFormulaWork||kind==CommandKind.StartManufacturing||kind==CommandKind.PauseManufacturing
                    ||kind==CommandKind.ResumeManufacturing||kind==CommandKind.CancelManufacturing||kind==CommandKind.ResolveManufacturingQuality
                    ?obligations.Append(new ExpeditionConditionalObligationV1("work.receipt-payload-kind",ExpeditionDiagnosticStageV1.CommitValidation,
                        ExpeditionObligationConditionV1.LegacyMiningPayloadSupplied,ExpeditionObligationConsequenceV1.NonMiningReceiptCannotEncodeMiningPayload,"Command.MiningSelection"))
                    :obligations).ToArray(),Examples=commands,
                ExampleCosts=commands.Select(c=>exampleCosts!=null?exampleCosts(c):known.Where(cost=>cost.WhenParameterPath==null||cost.WhenValue.Identity==c.Target).ToArray()).ToArray(),
                Present=payload==null?Array.Empty<string>():new[]{payload},
                Absent=FerryEmptyCatalogPayloadsV1.Where(p=>p!=payload && (p!="Command.MiningSelection" || kind==CommandKind.StartWaterFill || kind==CommandKind.PauseWaterFill || kind==CommandKind.ResumeWaterFill || kind==CommandKind.CancelWaterFill || kind==CommandKind.StartMining || kind==CommandKind.PauseMining || kind==CommandKind.ResumeMining)).Append("Command.GetConsecrateRequest()").ToArray()};
        }

        private List<CommandDescriptionDraftV1> BuildWorkCatalogDraftsV1(Snapshot s,ExpeditionSeat seat,string actor,
            Authority grant,CommandKind[] selected,ConnectedCommandExampleIdsV1 ids)
        {
            var result=new List<CommandDescriptionDraftV1>();
            bool own=seat==ExpeditionSeat.Player&&Party.Contains(actor)&&OwnPhysicalActorV1(s,grant,actor);
            Command Make(CommandKind kind,string target,int x=0,int y=0,InventoryRequest inventory=null)
                =>new Command("hc1.temporary",actor,s.Revision,kind,target,x,y,inventory:inventory);
            void Add(CommandKind kind,string variant,int ordinal,IEnumerable<string> targets,IEnumerable<Command> recipes,
                IEnumerable<ExpeditionCostDescriptionV1> costs,IEnumerable<ExpeditionConditionalObligationV1> obligations,
                IEnumerable<ExpeditionParameterDomainV1> extra=null,int[] xs=null,int[] ys=null,string payload=null,
                Func<Command,ExpeditionCostDescriptionV1[]> exampleCosts=null)
            {
                if(selected.Contains(kind))result.Add(WorkDraftV1(s,actor,ids,kind,variant,ordinal,targets,recipes,costs,obligations,extra,xs,ys,payload,exampleCosts));
            }
            var none=Array.Empty<ExpeditionConditionalObligationV1>();
            var pairs=own&&selected.Contains(CommandKind.StartWaterFill)?FillParameters(s,actor,grant).ToArray():Array.Empty<ExpeditionFillParameters>();
            var fillDomains=new List<ExpeditionParameterDomainV1>();
            ExpeditionParameterDomainV1 Bound(string selector,string id,RuleQuantity maximum)=>new ExpeditionParameterDomainV1("Command.Inventory.Amount",
                ExpeditionValueKindV1.Quantity,ExpeditionParameterRequirementV1.Required,ExpeditionDomainKindV1.Constrained,
                lower:ExpeditionValueV1.OfQuantity(default,TestOnlyInventoryPolicy.WaterUnit),upper:ExpeditionValueV1.OfQuantity(maximum,TestOnlyInventoryPolicy.WaterUnit),
                lowerInclusive:false,unit:TestOnlyInventoryPolicy.WaterUnit,constraints:new[]{"fill.all-applicable-source-and-destination-bounds-intersect","quantity.exact-representable-positive-rational"},
                whenParameterPath:selector,whenValue:ExpeditionValueV1.OfParameterIdentityV1(id));
            foreach(var source in pairs.GroupBy(p=>p.SourceId).OrderBy(g=>g.Key,StringComparer.Ordinal)) {
                fillDomains.Add(new ExpeditionParameterDomainV1("Command.Inventory.Destination",ExpeditionValueKindV1.Identity,
                    ExpeditionParameterRequirementV1.Required,ExpeditionDomainKindV1.FiniteComplete,
                    source.Select(p=>p.DestinationId).Distinct().OrderBy(x=>x,StringComparer.Ordinal).Select(ExpeditionValueV1.OfParameterIdentityV1),
                    whenParameterPath:"Command.Target",whenValue:ExpeditionValueV1.OfParameterIdentityV1(source.Key)));
                fillDomains.Add(Bound("Command.Target",source.Key,source.First().AvailableSource));
            }
            foreach(var destination in pairs.GroupBy(p=>p.DestinationId).OrderBy(g=>g.Key,StringComparer.Ordinal))
                fillDomains.Add(Bound("Command.Inventory.Destination",destination.Key,destination.First().FreeDestinationCapacity));
            if(pairs.Length==0) {
                fillDomains.Add(CatalogIdentityV1("Command.Inventory.Destination",Array.Empty<string>()));
                fillDomains.Add(new ExpeditionParameterDomainV1("Command.Inventory.Amount",ExpeditionValueKindV1.Quantity,
                    ExpeditionParameterRequirementV1.Required,ExpeditionDomainKindV1.Constrained,unit:TestOnlyInventoryPolicy.WaterUnit,
                    lower:ExpeditionValueV1.OfQuantity(default,TestOnlyInventoryPolicy.WaterUnit),lowerInclusive:false,
                    constraints:new[]{"fill.requires-current-authorized-source-destination-pair"}));
            }
            fillDomains.Add(CatalogCodesV1("Command.Inventory.Handling",nameof(HandlingKind),new[]{ExpeditionValueV1.OfHandlingKind(HandlingKind.Pickup)},ExpeditionParameterRequirementV1.Required));
            ExpeditionCostDescriptionV1[] FillCosts(Command c=null)=>new[]{WorkZeroV1(),WorkDurationV1("fill.worker",new RuleTime(60)),
                new ExpeditionCostDescriptionV1("fill.hands",ExpeditionCostKindV1.UsableHands,ExpeditionCostTriggerV1.NativeWorkReservation,ExpeditionValueV1.OfInteger(2),"Command.Actor"),
                new ExpeditionCostDescriptionV1("fill.source-claim",ExpeditionCostKindV1.ReservedInventory,ExpeditionCostTriggerV1.NativeWorkReservation,
                    c==null?null:ExpeditionValueV1.OfQuantity(c.Inventory.Amount,TestOnlyInventoryPolicy.WaterUnit),"Command.Target","Command.Inventory.Amount"),
                new ExpeditionCostDescriptionV1("fill.capacity",ExpeditionCostKindV1.ReservedCapacity,ExpeditionCostTriggerV1.NativeWorkReservation,
                    c==null?null:ExpeditionValueV1.OfQuantity(c.Inventory.Amount,TestOnlyInventoryPolicy.WaterUnit),"Command.Inventory.Destination","Command.Inventory.Amount")};
            var fillComplete=new[]{WorkObligationV1("fill.endpoint",ExpeditionObligationConditionV1.NativeWaterFilling,ExpeditionObligationConsequenceV1.CompleteFillAfterNativeRevalidation)};
            Add(CommandKind.StartWaterFill,"fill.start",0,pairs.Select(p=>p.SourceId).Distinct(),
                pairs.SelectMany(p=>p.ExampleAmounts.Select(a=>Make(CommandKind.StartWaterFill,p.SourceId,inventory:new InventoryRequest(a,p.DestinationId)))),
                FillCosts(),fillComplete,fillDomains,payload:"Command.Inventory",exampleCosts:FillCosts);
            foreach(var kind in new[]{CommandKind.PauseWaterFill,CommandKind.ResumeWaterFill,CommandKind.CancelWaterFill}) {
                var jobs=own?s.WaterFills.Where(j=>j.WorkerId==actor&&(kind==CommandKind.PauseWaterFill?j.Status==WaterFillStatus.Working
                    :kind==CommandKind.ResumeWaterFill?j.Status==WaterFillStatus.Paused:j.Pending)).ToArray():Array.Empty<WaterFillRecord>();
                var costs=new List<ExpeditionCostDescriptionV1>{WorkZeroV1()};
                if(kind==CommandKind.ResumeWaterFill)costs.AddRange(jobs.Select(j=>WorkDurationV1("fill.remaining."+j.Id,CampGreens.Subtract(new RuleTime(60),j.Progress),j.Id)));
                var obligations=kind==CommandKind.PauseWaterFill?new[]{WorkObligationV1("fill.pause-claims",ExpeditionObligationConditionV1.NativeWaterFilling,
                    ExpeditionObligationConsequenceV1.RetainFillClaimsReleaseFutureWorkerAndOpening)}:kind==CommandKind.CancelWaterFill?
                    new[]{WorkObligationV1("fill.cancel-claims",ExpeditionObligationConditionV1.NativeWaterFilling,ExpeditionObligationConsequenceV1.ReleaseFillClaimsWithoutTransfer)}:fillComplete;
                Add(kind,kind==CommandKind.PauseWaterFill?"fill.pause":kind==CommandKind.ResumeWaterFill?"fill.resume":"fill.cancel",0,
                    jobs.Select(j=>j.Id),jobs.Select(j=>Make(kind,j.Id)),costs,obligations);
            }

            var researchObligation=new[]{WorkObligationV1("research.windows-check",ExpeditionObligationConditionV1.NativeResearchWork,
                ExpeditionObligationConsequenceV1.ResearchWorkUsesFixedWindowsAndRealCheck)};
            var researchTarget=own&&actor==Companion?new[]{ResearchSource}:Array.Empty<string>();
            Add(CommandKind.StartFormulaResearch,"research.start",0,researchTarget,researchTarget.Select(t=>Make(CommandKind.StartFormulaResearch,t)),
                new[]{WorkZeroV1(),WorkDurationV1("research.worker",new RuleTime(28800))},researchObligation);
            foreach(var kind in new[]{CommandKind.PauseFormulaWork,CommandKind.ResumeFormulaWork,CommandKind.CancelFormulaWork}) {
                var statuses=kind==CommandKind.PauseFormulaWork?new[]{FormulaWorkStatus.Working}:kind==CommandKind.ResumeFormulaWork?
                    new[]{FormulaWorkStatus.Paused,FormulaWorkStatus.AwaitingCheck}:new[]{FormulaWorkStatus.Working,FormulaWorkStatus.Paused,FormulaWorkStatus.AwaitingCheck};
                for(int n=0;n<statuses.Length;n++) {
                    var status=statuses[n];var jobs=own?s.FormulaWork.Where(j=>j.WorkerId==actor&&j.Kind==FormulaWorkKind.Research&&j.RecipeId==Recipe&&j.Status==status).ToArray():Array.Empty<FormulaWorkRecord>();
                    var costs=new List<ExpeditionCostDescriptionV1>{WorkZeroV1()};
                    if(kind==CommandKind.ResumeFormulaWork&&status==FormulaWorkStatus.Paused)costs.AddRange(jobs.Select(j=>WorkDurationV1("research.remaining."+j.Id,j.Work.Remaining,j.Id)));
                    string verb=kind==CommandKind.PauseFormulaWork?"pause":kind==CommandKind.ResumeFormulaWork?"resume":"cancel";
                    var obligations=new List<ExpeditionConditionalObligationV1>();
                    if(kind!=CommandKind.CancelFormulaWork)obligations.AddRange(researchObligation);
                    else obligations.Add(WorkObligationV1("research.cancel-close",ExpeditionObligationConditionV1.NativeResearchWork,ExpeditionObligationConsequenceV1.CloseResearchWithoutKnowledgeOrCheck));
                    if(kind==CommandKind.PauseFormulaWork)obligations.Add(WorkObligationV1("research.pause",ExpeditionObligationConditionV1.NativeResearchWork,ExpeditionObligationConsequenceV1.RetainWorkAndOriginalSelection));
                    if(kind!=CommandKind.ResumeFormulaWork)obligations.Add(WorkObligationV1("research.release-worker",ExpeditionObligationConditionV1.NativeResearchWork,ExpeditionObligationConsequenceV1.CancelFutureWorkerBooking));
                    Add(kind,"research."+verb+"."+status.ToString().ToLowerInvariant(),n,jobs.Select(j=>j.Id),jobs.Select(j=>Make(kind,j.Id)),costs,obligations);
                }
            }

            bool recipeKnown=own&&actor==Companion&&ManufacturingRecipeFactAccessV1(s,grant,actor,Recipe);
            var batchTargets=own&&actor==Companion?new[]{Recipe}:Array.Empty<string>();
            var recipe=ManufacturingRules.Recipe(Recipe);
            ExpeditionCostDescriptionV1[] BatchCosts(Command c=null) {
                var costs=new List<ExpeditionCostDescriptionV1>{WorkZeroV1()};
                if(!recipeKnown)return costs.ToArray();
                costs.Add(WorkDurationV1("manufacture.total-work",CampGreens.Add(recipe.FirstPhase,recipe.RemainingPhase)));
                costs.Add(new ExpeditionCostDescriptionV1("manufacture.first-phase",ExpeditionCostKindV1.WorkPhaseDuration,ExpeditionValueV1.OfTime(recipe.FirstPhase)));
                costs.Add(new ExpeditionCostDescriptionV1("manufacture.remaining-phase",ExpeditionCostKindV1.WorkPhaseDuration,ExpeditionValueV1.OfTime(recipe.RemainingPhase)));
                for(int n=0;n<recipe.Components.Count;n++)costs.Add(new ExpeditionCostDescriptionV1("manufacture.component."+n,
                    ExpeditionCostKindV1.ReservedInventory,ExpeditionCostTriggerV1.NativeWorkReservation,
                    ExpeditionValueV1.OfQuantity(new RuleQuantity(recipe.Components[n].Quantity),recipe.Components[n].Id),"Command.Target"));
                if(c==null||c.Y>0)costs.Add(new ExpeditionCostDescriptionV1("manufacture.supplementary-vials",ExpeditionCostKindV1.ReservedInventory,
                    ExpeditionCostTriggerV1.NativeWorkReservation,c==null?null:ExpeditionValueV1.OfQuantity(new RuleQuantity(c.Y),"ordinary.glass-vial-1gp"),"Command.Y"));
                return costs.ToArray();
            }
            var phases=WorkObligationV1("manufacture.phases",ExpeditionObligationConditionV1.NativeManufacturingWork,ExpeditionObligationConsequenceV1.ManufacturingLosesPartialPhaseRetainsLabor);
            var blood=WorkObligationV1("manufacture.blood-stabilization",ExpeditionObligationConditionV1.NativeManufacturingWork,ExpeditionObligationConsequenceV1.ActualFirstPhaseStabilizesBloodWithSpoilageBeforeTies);
            var check=WorkObligationV1("manufacture.check",ExpeditionObligationConditionV1.NativeManufacturingWork,ExpeditionObligationConsequenceV1.ManufacturingCheckMayCreateQualityChoice);
            Add(CommandKind.StartManufacturing,"manufacture.recipe4.start",0,batchTargets,batchTargets.SelectMany(t=>new[]{0,1,2}.Select(y=>Make(CommandKind.StartManufacturing,t,y:y))),
                BatchCosts(),(recipeKnown?new[]{phases,blood,check}:new[]{phases,check}).Append(WorkObligationV1("manufacture.declared",ExpeditionObligationConditionV1.NativeManufacturingWork,
                    ExpeditionObligationConsequenceV1.NativeBatchDeclarationPermanent)),ys:new[]{0,1,2},exampleCosts:BatchCosts);
            foreach(var kind in new[]{CommandKind.PauseManufacturing,CommandKind.ResumeManufacturing,CommandKind.CancelManufacturing}) {
                var statuses=kind==CommandKind.PauseManufacturing?new[]{ManufacturingStatus.Working}:kind==CommandKind.ResumeManufacturing?
                    new[]{ManufacturingStatus.Paused,ManufacturingStatus.AwaitingCheck}:new[]{ManufacturingStatus.Working,ManufacturingStatus.Paused,ManufacturingStatus.AwaitingCheck};
                for(int n=0;n<statuses.Length;n++) {
                    var status=statuses[n];var jobs=own?s.ManufacturingOrders.Where(j=>j.WorkerId==actor&&j.RecipeId==Recipe&&j.Status==status).ToArray():Array.Empty<ManufacturingOrderRecord>();
                    var costs=new List<ExpeditionCostDescriptionV1>{WorkZeroV1()};
                    if(kind==CommandKind.ResumeManufacturing&&status==ManufacturingStatus.Paused)costs.AddRange(jobs.Select(j=>WorkDurationV1("manufacture.remaining."+j.Id,j.Work.Remaining,j.Id)));
                    string verb=kind==CommandKind.PauseManufacturing?"pause":kind==CommandKind.ResumeManufacturing?"resume":"cancel";
                    var obligations=kind==CommandKind.CancelManufacturing?new[]{WorkObligationV1("manufacture.cancel-settlement",ExpeditionObligationConditionV1.NativeManufacturingWork,
                        ExpeditionObligationConsequenceV1.ManufacturingCancellationSettlesByActualLabor)}:(recipeKnown?new[]{phases,blood,check}:new[]{phases,check});
                    Add(kind,"manufacture."+verb+"."+status.ToString().ToLowerInvariant(),n,jobs.Select(j=>j.Id),jobs.Select(j=>Make(kind,j.Id)),costs,kind==CommandKind.ResumeManufacturing?obligations:obligations.Append(WorkObligationV1("manufacture.release-worker",ExpeditionObligationConditionV1.NativeManufacturingWork,ExpeditionObligationConsequenceV1.CancelFutureWorkerBooking)));
                }
            }
            var currentActor=ActingActor(s,out var decision,out var currentId);
            var current=recipeKnown&&decision==ExpeditionDecisionKind.ManufacturingQuality&&currentActor==actor&&s.ConnectedBatch?.OrderId==currentId
                ?s.ManufacturingOrders.SingleOrDefault(j=>j.Id==currentId&&j.WorkerId==actor&&j.RecipeId==Recipe&&j.Status==ManufacturingStatus.AwaitingChoice):null;
            for(int ordinal=0;ordinal<4;ordinal++) {
                var quality=ordinal<2?CraftQuality.Exceptional:CraftQuality.Masterwork;int choice=ordinal%2+1;
                var targets=current?.Quality==quality?new[]{current.Id}:Array.Empty<string>();
                var ys=quality==CraftQuality.Exceptional?new[]{0}:new[]{1,4};
                Add(CommandKind.ResolveManufacturingQuality,"manufacture.quality."+(ordinal<2?"exceptional":"masterwork")+"."+(choice==1?"fullyield":"durability"),ordinal,
                    targets,targets.SelectMany(t=>ys.Select(y=>Make(CommandKind.ResolveManufacturingQuality,t,choice,y))),
                    new[]{new ExpeditionCostDescriptionV1("quality.new-labor",ExpeditionCostKindV1.ReservedWorkDuration,ExpeditionValueV1.OfTime(new RuleTime(0)))},
                    new[]{WorkObligationV1("quality.funding-events",ExpeditionObligationConditionV1.NativeManufacturingQuality,ExpeditionObligationConsequenceV1.FundedQualityOutputAndDueEventsRequired),WorkObligationV1("quality.resume-clock",ExpeditionObligationConditionV1.NativeManufacturingQuality,ExpeditionObligationConsequenceV1.ResumeOriginalManufacturingAdvance)},xs:new[]{choice},ys:ys);
            }
            result.AddRange(BuildMiningCatalogDraftsV1(s,seat,actor,grant,selected,ids));
            return result;
        }
    }
}
#endif
