#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static bool TryProjectQuantityCatalogConstraintV1(Snapshot s,Authority observation,Command c,
            NativeCommandConstraintV1 origin,out ExpeditionConstraintCodeV1 code)
        {
            code=ExpeditionConstraintCodeV1.RequestUnavailable;
            if(origin==null)return false;
            bool portion=c.Kind==CommandKind.PortionInventory,intake=c.Kind==CommandKind.StartIntake;
            bool Bound(int line,string token)=>origin.SourceLine==line&&origin.NativeCode==token;
            bool own=OwnPhysicalActorV1(s,observation,c.Actor);
            // Vocabulary49/455: the public selected tactical slice rejects these ordinary operations.
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs"
                &&Bound(158,"ClubCommandNotImplemented")&&(portion||intake)) {
                if(own&&s.InventoryCombat&&s.Encounter!=null)code=ExpeditionConstraintCodeV1.OperationNotSelected;
                return true;
            }
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs"
                &&Bound(407,"ActorOutsideEncounter")&&(portion||intake)) {
                if(own&&s.InventoryCombat&&s.Encounter!=null&&!s.Encounter.Order.Contains(c.Actor))code=ExpeditionConstraintCodeV1.ContextRequired;
                return true;
            }
            // Actual GPT exact supplement retained in quantity-catalog/GPT_EXACT_ORIGIN_RAW.txt.
            // Three operation/origin pairs only; source41 and StartWaterFill remain excluded.
            if(origin.SourcePath=="engine/com.decennium.foundation/Runtime/Core/SpellCastingProfile.cs") {
                if(Bound(35,"UnsafeConsumableIntakeUnsupported")&&intake)return true;
                if(Bound(37,"ContaminationPropagationUnsupported")&&(portion||c.Kind==CommandKind.HandleInventory))return true;
            }
            // Existing physical origins: public item placement/access is not public
            // location, parent geometry or vessel custody. Keep the complete reason protected.
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/TestOnlyInventoryPolicy.cs") {
                if(Bound(155,"InventoryOutOfReach")&&(portion||intake||c.Kind==CommandKind.HandleInventory))return true;
                if(Bound(165,"IntakeRequiresReadyCustody")&&intake)return true;
            }
            // Vocabulary205/217, exact water wrapper origins, not all same-token guards.
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs") {
                if(Bound(124,"InventoryOutOfReach")&&(portion||intake))return true;
                if(Bound(131,"IntakeRequiresReadyCustody")&&intake)return true;
            }
            return false;
        }

        private static readonly CommandKind[] QuantityCatalogKindsV1={CommandKind.HandleInventory,
            CommandKind.PortionInventory,CommandKind.StartIntake,CommandKind.InterruptIntake};

        private IEnumerable<string> PublicQuantityLotsV1(Snapshot s,ExpeditionSeat seat,string actor,Authority grant)
        {
            var items=ProjectItems(s,grant).ToArray();
            var visible=new HashSet<string>(s.InventoryLots.Where(i=>items.Any(x=>x.Id==i.LotId)
                &&(!s.PortableEquipment.Any(p=>p.Id==i.LotId||p.LinkedId==i.LotId)
                    ||s.PortableEquipment.Any(p=>p.Id==i.LotId&&p.LinkKind==PortableLinkKind.InventoryLot&&p.LinkedId==i.LotId)))
                .Select(i=>i.LotId),StringComparer.Ordinal);
            // A different linked ID is not public merely because its enclosing item is public.
            // Only the actual existing Purify candidate route independently discloses that ID.
            foreach(string id in policy.PublicPurifyLotCandidatesV1(s,grant,Companion)) {
                var c=new Command("hc1.temporary",Companion,s.Revision,CommandKind.CastKnownSpell,id,
                    spellCast:new SpellCastRequest("purify-food-and-drink",SpellCastingProfile.FocusId,false));
                if(ExposedCommand(s,seat,c.Kind)&&ExposedPayload(s,c)&&KnownTarget(s,seat,c))visible.Add(id);
            }
            return s.InventoryLots.Where(i=>visible.Contains(i.LotId)&&PhysicalLotRightsV1(s,grant,i.LotId)
                &&KnownTarget(s,seat,new Command("hc1.temporary",actor,s.Revision,CommandKind.PortionInventory,i.LotId,
                    inventory:new InventoryRequest(new RuleQuantity(1),"",HandlingKind.Pickup))))
                .Select(i=>i.LotId).OrderBy(x=>x,StringComparer.Ordinal).ToArray();
        }

        private static bool PublicQuantityAmountWitnessV1(Snapshot s,Authority grant,string id)
        {
            if(!PhysicalLotRightsV1(s,grant,id))return false;
            var items=ProjectItems(s,grant).ToArray();
            if(!s.PortableEquipment.Any(p=>p.Id==id||p.LinkedId==id))
                return items.Any(p=>p.Id==id&&p.Available.HasValue);
            return s.PortableEquipment.Any(p=>p.LinkKind==PortableLinkKind.InventoryLot&&p.LinkedId==id
                &&grant.MayUseInventory(p.OwnerId)&&grant.Controls(p.CustodianId)
                &&items.Any(i=>i.Id==p.Id&&i.Available.HasValue));
        }

        private static RuleQuantity[] QuantityExamplesV1(RuleQuantity available,bool counted)
        {
            if(available==default)return Array.Empty<RuleQuantity>();
            if(counted) {
                long whole=available.Numerator/available.Denominator;
                return whole>0?new[]{new RuleQuantity(whole)}:Array.Empty<RuleQuantity>();
            }
            BigInteger n=available.Numerator,d=(BigInteger)available.Denominator*2;
            var gcd=BigInteger.GreatestCommonDivisor(n,d);n/=gcd;d/=gcd;
            return d<=long.MaxValue&&n<=long.MaxValue?new[]{available,new RuleQuantity((long)n,(long)d)}:new[]{available};
        }

        private List<CommandDescriptionDraftV1> BuildQuantityCatalogDraftsV1(Snapshot s,ExpeditionSeat seat,string actor,
            Authority grant,CommandKind[] selected,ConnectedCommandExampleIdsV1 ids)
        {
            var result=new List<CommandDescriptionDraftV1>();
            bool own=seat==ExpeditionSeat.Player&&Party.Contains(actor)&&OwnPhysicalActorV1(s,grant,actor);
            var lots=own?PublicQuantityLotsV1(s,seat,actor,grant).ToArray():Array.Empty<string>();
            Command Make(CommandKind kind,string target,RuleQuantity amount)
                =>new Command("hc1.temporary",actor,s.Revision,kind,target,
                    inventory:kind==CommandKind.InterruptIntake?null:new InventoryRequest(amount,"",HandlingKind.Pickup));
            bool Counted(string id) {
                var item=s.PortableEquipment.SingleOrDefault(x=>x.LinkKind==PortableLinkKind.InventoryLot&&x.LinkedId==id);
                var lot=s.Work.Lots.Single(x=>x.Id==id);
                return s.SchemaVersion>=Snapshot.PortableCountedLotSchema&&item?.MassBasis==PortableMassBasis.CountedQuantity
                    &&PortableStorageProfileValidation.Find(s,item.ProfileId) is PortableStorageProfileRecord p
                    &&p.QuantityUnitId==lot.UnitId&&p.MassPerUnitLb.HasValue&&p.PackedVolumePerUnitCubicFeet.HasValue;
            }
            ExpeditionCostDescriptionV1 IntakeDuration(Command c,long rate) {
                try {return new ExpeditionCostDescriptionV1("intake.future-labor",ExpeditionCostKindV1.ReservedWorkDuration,
                    ExpeditionCostTriggerV1.NativeIntakeReservation,ExpeditionValueV1.OfTime(OrdinaryInventory.Duration(c.Inventory.Amount,rate)));}
                catch(OverflowException) {
                    // The exact public rate survives even when the total cannot fit RuleTime.
                    // This promises neither eventual admission nor representable future settlement.
                    return new ExpeditionCostDescriptionV1("intake.future-labor",ExpeditionCostKindV1.ReservedWorkDuration,
                        ExpeditionCostTriggerV1.NativeIntakeReservation,ExpeditionValueV1.OfTime(new RuleTime(rate)),
                        s.Work.Lots.Single(l=>l.Id==c.Target).UnitId,"Command.Target",ExpeditionValueV1.OfParameterIdentityV1(c.Target),
                        new[]{"Command.Inventory.Amount"});
                }
            }
            void Add(CommandKind kind,string variant,int ordinal,string[] targets,bool counted=false,
                long intakeRate=0,bool supported=true)
            {
                if(!selected.Contains(kind))return;
                bool interrupt=kind==CommandKind.InterruptIntake,cache=kind==CommandKind.HandleInventory;
                var parameters=CatalogCommonV1(kind,actor,s.Revision,targets);
                parameters.Add(CatalogIntegerV1("Command.X",0));parameters.Add(CatalogIntegerV1("Command.Y",0));
                parameters.Add(CatalogCodesV1("Command.OverwatchRider",typeof(OverwatchRider).FullName,
                    new[]{ExpeditionValueV1.OfOverwatchRiderV1(OverwatchRider.None)}));
                var recipes=new List<Command>();var costs=new List<ExpeditionCostDescriptionV1>();
                var obligations=new List<ExpeditionConditionalObligationV1>();
                if(!interrupt) {
                    parameters.Add(CatalogIdentityV1("Command.Inventory.Destination",new[]{""}));
                    parameters.Add(CatalogCodesV1("Command.Inventory.Handling",nameof(HandlingKind),
                        new[]{ExpeditionValueV1.OfHandlingKind(HandlingKind.Pickup)},ExpeditionParameterRequirementV1.Required));
                    foreach(string target in targets) {
                        var item=s.InventoryLots.Single(x=>x.LotId==target);var lot=s.Work.Lots.Single(x=>x.Id==target);
                        bool unit=cache?PhysicalCacheStockV1(s,grant,target)&&lot.UnitId=="TEST_ONLY.ration-pound"
                            :PublicQuantityAmountWitnessV1(s,grant,target)&&OwnedPhysicalLotUnitV1(s,grant,item,lot);
                        var selector=ExpeditionValueV1.OfParameterIdentityV1(target);
                        if(!unit) {
                            parameters.Add(new ExpeditionParameterDomainV1("Command.Inventory.Amount",ExpeditionValueKindV1.Quantity,
                                ExpeditionParameterRequirementV1.Required,ExpeditionDomainKindV1.Constrained,
                                whenParameterPath:"Command.Target",whenValue:selector,disclosure:ExpeditionParameterDisclosureV1.Withheld));
                            continue;
                        }
                        var available=s.Work.AvailableAmount(target);var amounts=QuantityExamplesV1(available,counted);
                        parameters.Add(new ExpeditionParameterDomainV1("Command.Inventory.Amount",ExpeditionValueKindV1.Quantity,
                            ExpeditionParameterRequirementV1.Required,ExpeditionDomainKindV1.Constrained,
                            examples:amounts.Select(q=>ExpeditionValueV1.OfQuantity(q,lot.UnitId)),
                            lower:ExpeditionValueV1.OfQuantity(default,lot.UnitId),upper:ExpeditionValueV1.OfQuantity(available,lot.UnitId),
                            lowerInclusive:false,unit:lot.UnitId,whenParameterPath:"Command.Target",whenValue:selector,
                            constraints:counted?new[]{"PositiveAvailable","WholeCount"}:available!=default&&amounts.Length==1
                                ?new[]{"PositiveAvailable","ExactInt64Rational","HalfExampleUnrepresentable"}:new[]{"PositiveAvailable","ExactInt64Rational"}));
                        recipes.AddRange(amounts.Select(q=>Make(kind,target,q)));
                        if(intakeRate>0)costs.Add(new ExpeditionCostDescriptionV1("intake.future-labor",ExpeditionCostKindV1.ReservedWorkDuration,
                            ExpeditionCostTriggerV1.NativeIntakeReservation,ExpeditionValueV1.OfTime(new RuleTime(intakeRate)),lot.UnitId,
                            "Command.Target",selector,new[]{"Command.Inventory.Amount"}));
                    }
                    // An empty target set is an empty conditional domain, not an invented unit/lot.
                    if(targets.Length==0)parameters.Add(new ExpeditionParameterDomainV1("Command.Inventory.Amount",ExpeditionValueKindV1.Quantity,
                        ExpeditionParameterRequirementV1.Required,ExpeditionDomainKindV1.Constrained,
                        disclosure:ExpeditionParameterDisclosureV1.Withheld));
                } else recipes.AddRange(targets.Where(t=>s.Intakes.Single(x=>x.Id==t).Status==IntakeStatus.Working)
                    .Select(t=>Make(kind,t,default)));
                if(cache) {
                    if(!s.InventoryCombat) {
                        costs.Add(new ExpeditionCostDescriptionV1("handling.elapsed",ExpeditionCostKindV1.HandlingElapsedTime,
                            ExpeditionCostTriggerV1.NativeHandlingExecution,ExpeditionValueV1.OfTime(new RuleTime(1))));
                        obligations.Add(new ExpeditionConditionalObligationV1("handling.completed-time",ExpeditionDiagnosticStageV1.NativeContinuation,
                            ExpeditionObligationConditionV1.NativeOrdinaryHandling,ExpeditionObligationConsequenceV1.PhysicalChangeRequiresCompletedHandling));
                    } else {
                        costs.Add(new ExpeditionCostDescriptionV1("handling.interaction",ExpeditionCostKindV1.Interaction,
                            ExpeditionCostTriggerV1.NativeInteractionPayment,ExpeditionValueV1.OfInteger(1)));
                        costs.Add(new ExpeditionCostDescriptionV1("handling.second-interaction-action",ExpeditionCostKindV1.Action,
                            ExpeditionCostTriggerV1.NativeSecondInteractionPayment,ExpeditionValueV1.OfInteger(1)));
                        obligations.Add(new ExpeditionConditionalObligationV1("handling.second-interaction",ExpeditionDiagnosticStageV1.NativeContinuation,
                            ExpeditionObligationConditionV1.NativeTacticalInteraction,ExpeditionObligationConsequenceV1.SecondInteractionRequiresEligibleAction));
                    }
                } else costs.Add(new ExpeditionCostDescriptionV1("inventory.immediate-time",ExpeditionCostKindV1.ImmediateElapsedTime,
                    ExpeditionValueV1.OfTime(default)));
                if(intakeRate>0) {
                    costs.Add(new ExpeditionCostDescriptionV1("intake.stock",ExpeditionCostKindV1.ReservedInventory,
                        ExpeditionCostTriggerV1.NativeIntakeReservation,null,"Command.Target","Command.Inventory.Amount"));
                    obligations.Add(new ExpeditionConditionalObligationV1("intake.elapsed-consumption",ExpeditionDiagnosticStageV1.NativeContinuation,
                        ExpeditionObligationConditionV1.NativeIntakeWork,ExpeditionObligationConsequenceV1.IntakeRequiresElapsedWorkAndMayStop));
                }
                if(interrupt)obligations.Add(new ExpeditionConditionalObligationV1("intake.release-untouched",ExpeditionDiagnosticStageV1.NativeContinuation,
                    ExpeditionObligationConditionV1.NativeIntakeInterruption,ExpeditionObligationConsequenceV1.RetainConsumedReleaseUntouchedAndCancelFutureWork));
                recipes.Sort(CommandCanonicalOrderV1.Compare);
                var unique=new List<Command>();foreach(var c in recipes)
                    if(unique.Count==0||CommandCanonicalOrderV1.Compare(unique[unique.Count-1],c)!=0)unique.Add(c);
                var commands=unique.Select((c,i)=>CatalogReidentifyV1(c,ids.Allocate(s.Revision,kind,ordinal,i))).ToArray();
                result.Add(new CommandDescriptionDraftV1 {Kind=kind,Variant=variant,Ordinal=ordinal,
                    Support=supported?ExpeditionOperationSupportV1.Selected:ExpeditionOperationSupportV1.HostRouteNotEstablished,
                    Parameters=parameters.ToArray(),Costs=supported?costs.ToArray():Array.Empty<ExpeditionCostDescriptionV1>(),Obligations=obligations,
                    Examples=commands,ExampleCosts=commands.Select(c=>costs.Where(x=>x.PerQuantityUnitId==null).Concat(intakeRate==0
                        ?Array.Empty<ExpeditionCostDescriptionV1>():new[]{IntakeDuration(c,intakeRate)})
                        .ToArray()).ToArray(),
                    Absent=FerryEmptyCatalogPayloadsV1.Where(p=>interrupt||p!="Command.Inventory").Append("Command.GetConsecrateRequest()").ToArray(),
                    Present=interrupt?Array.Empty<string>():new[]{"Command.Inventory"}});
            }
            var cache=own&&actor==Hero?ReachableCache(s):null;
            Add(CommandKind.HandleInventory,"cache.ration-pickup",0,cache!=null&&PhysicalCacheStockV1(s,grant,cache.RationLotId)
                ?new[]{cache.RationLotId}:Array.Empty<string>());
            var nutrition=lots.Where(id=>s.InventoryLots.Single(x=>x.LotId==id).Nutrition!=NutritionKind.None).ToArray();
            Add(CommandKind.PortionInventory,"inventory.portion-nutrition",0,nutrition);
            Add(CommandKind.PortionInventory,"inventory.portion-counted",1,lots.Where(id=>s.InventoryLots.Single(x=>x.LotId==id).Nutrition==NutritionKind.None&&Counted(id)).ToArray(),counted:true);
            Add(CommandKind.PortionInventory,"inventory.portion-generic-harvest-mass",2,Array.Empty<string>(),supported:false);
            Add(CommandKind.StartIntake,"intake.food",0,nutrition.Where(id=>s.InventoryLots.Single(x=>x.LotId==id).Nutrition==NutritionKind.FoodPounds).ToArray(),intakeRate:900);
            Add(CommandKind.StartIntake,"intake.water",1,nutrition.Where(id=>s.InventoryLots.Single(x=>x.LotId==id).Nutrition==NutritionKind.WaterPints).ToArray(),intakeRate:60);
            var publicWork=own?new HashSet<string>(ProjectWork(s,grant).Select(x=>x.Id),StringComparer.Ordinal):new HashSet<string>(StringComparer.Ordinal);
            Add(CommandKind.InterruptIntake,"intake.interrupt",0,s.Intakes.Where(x=>x.ActorId==actor&&publicWork.Contains(x.Id)
                &&KnownTarget(s,seat,Make(CommandKind.InterruptIntake,x.Id,default))).Select(x=>x.Id).OrderBy(x=>x,StringComparer.Ordinal).ToArray());
            return result;
        }
    }
}
#endif
