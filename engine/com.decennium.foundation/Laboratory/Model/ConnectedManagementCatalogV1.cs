#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static readonly CommandKind[] ManagementCatalogKindsV1={CommandKind.StartHavenAppraisal,
            CommandKind.StartHavenSale,CommandKind.PurchaseHavenMeal,CommandKind.StartExpeditionBill,
            CommandKind.CloseExpeditionEpisode,CommandKind.StartNextCharterPlan,CommandKind.AcceptNextCharter,
            CommandKind.StartCharterAttempt,CommandKind.ObserveCharterApproach};

        private List<CommandDescriptionDraftV1> BuildManagementCatalogDraftsV1(Snapshot s,ExpeditionSeat seat,
            string actor,Authority observation,CommandKind[] selected,ConnectedCommandExampleIdsV1 ids)
        {
            var result=new List<CommandDescriptionDraftV1>();
            bool own=seat==ExpeditionSeat.Player&&OwnPhysicalActorV1(s,observation,actor);
            foreach(var kind in ManagementCatalogKindsV1.Where(selected.Contains)) {
                bool economy=kind==CommandKind.StartHavenAppraisal||kind==CommandKind.StartHavenSale
                    ||kind==CommandKind.PurchaseHavenMeal||kind==CommandKind.StartExpeditionBill;
                bool participant=own&&actor==(economy?Companion:Hero);
                // Service identity is public independently of current terms or stock. An attempt
                // target, however, must be the actual own record, never a guessed future ID.
                string target=kind==CommandKind.ObserveCharterApproach?s.CharterAttempt?.Id:KnownServices[kind];
                var targets=participant&&target!=null?new[]{target}:Array.Empty<string>();
                bool terms=participant&&(kind==CommandKind.StartHavenAppraisal?policy.AppraisalReportAccessV1(null)
                    :kind==CommandKind.StartHavenSale?policy.SaleReportAccessV1(s,null)
                    :kind==CommandKind.PurchaseHavenMeal?policy.MealReportAccessV1(s,null)
                    :kind==CommandKind.StartExpeditionBill?policy.BillReportAccessV1(s,null)
                    :kind==CommandKind.CloseExpeditionEpisode?policy.CloseReportAccessV1(s)
                    :kind==CommandKind.StartNextCharterPlan?policy.PlanReportAccessV1(s,null)
                    :kind==CommandKind.AcceptNextCharter?policy.AgreementReportAccessV1(s,null)
                    :policy.CharterReportAccessV1(s,null));
                var costs=new List<ExpeditionCostDescriptionV1>();
                var obligations=new List<ExpeditionConditionalObligationV1>();
                void Cost(string key,ExpeditionCostKindV1 type,ExpeditionValueV1 amount,
                    ExpeditionCostTriggerV1 trigger=ExpeditionCostTriggerV1.Request)
                    =>costs.Add(new ExpeditionCostDescriptionV1(key,type,trigger,amount,"Command.Target"));
                void Obligation(string key,ExpeditionObligationConditionV1 when,ExpeditionObligationConsequenceV1 then)
                    =>obligations.Add(WorkObligationV1(key,when,then));
                if(kind!=CommandKind.PurchaseHavenMeal)costs.Add(WorkZeroV1());
                if(terms) {
                    if(kind==CommandKind.StartHavenAppraisal||kind==CommandKind.StartHavenSale||kind==CommandKind.StartExpeditionBill
                        ||kind==CommandKind.StartNextCharterPlan)
                        costs.Add(WorkDurationV1("management.active-work",new RuleTime(kind==CommandKind.StartNextCharterPlan?3600:1800)));
                    if(kind==CommandKind.StartHavenAppraisal) {
                        Cost("appraisal.whole-subject",ExpeditionCostKindV1.ReservedInventory,
                            ExpeditionValueV1.OfQuantity(TestOnlyHavenAppraisalProfile.WholeUnitMass,"mass-pound"),ExpeditionCostTriggerV1.NativeWorkReservation);
                        Cost("appraisal.fee",ExpeditionCostKindV1.ServiceFee,ExpeditionValueV1.OfQuantity(default,ExpeditionQuantityDimensionV1.CopperValue));
                        Obligation("appraisal.completion",ExpeditionObligationConditionV1.NativeAppraisalWork,
                            ExpeditionObligationConsequenceV1.RevalidateSubjectAndAppointmentRetainWorkReleaseClaimForValuationOnly);
                    } else if(kind==CommandKind.StartHavenSale) {
                        // Generic offer quantities are terms, not assertions about private buyer stock.
                        Cost("sale.whole-goods",ExpeditionCostKindV1.ReservedInventory,
                            ExpeditionValueV1.OfQuantity(TestOnlyHavenAppraisalProfile.WholeUnitMass,"mass-pound"),ExpeditionCostTriggerV1.NativeWorkReservation);
                        Cost("sale.tender",ExpeditionCostKindV1.ReservedInventory,
                            ExpeditionValueV1.OfQuantity(new RuleQuantity(TestOnlyHavenSaleProfile.PaymentCopper),TestOnlyHavenSaleProfile.CurrencyUnitId),ExpeditionCostTriggerV1.NativeWorkReservation);
                        Cost("sale.quote",ExpeditionCostKindV1.QuotedValue,
                            ExpeditionValueV1.OfQuantity(TestOnlyHavenSaleProfile.QuoteCopper,ExpeditionQuantityDimensionV1.CopperValue));
                        Obligation("sale.settlement",ExpeditionObligationConditionV1.NativeSaleWork,
                            ExpeditionObligationConsequenceV1.BilateralSharedWorkAndRevalidatedEndpointExchangeOnly);
                    } else if(kind==CommandKind.PurchaseHavenMeal) {
                        Cost("meal.reserved-tender",ExpeditionCostKindV1.ReservedInventory,
                            ExpeditionValueV1.OfQuantity(new RuleQuantity(2),TestOnlyHavenSaleProfile.CurrencyUnitId),ExpeditionCostTriggerV1.NativeWorkReservation);
                        Cost("meal.reserved-serving",ExpeditionCostKindV1.ReservedInventory,
                            ExpeditionValueV1.OfQuantity(TestOnlyHavenMealProfile.ServingPounds,TestOnlyInventoryPolicy.FoodUnit),ExpeditionCostTriggerV1.NativeWorkReservation);
                        Cost("meal.conditional-time",ExpeditionCostKindV1.ImmediateElapsedTime,ExpeditionValueV1.OfTime(new RuleTime(1)),ExpeditionCostTriggerV1.NativeMealDelivery);
                        Cost("meal.conditional-payment",ExpeditionCostKindV1.ConditionalPayment,
                            ExpeditionValueV1.OfQuantity(new RuleQuantity(2),TestOnlyHavenSaleProfile.CurrencyUnitId),ExpeditionCostTriggerV1.NativeMealDelivery);
                        Cost("meal.conditional-acquisition",ExpeditionCostKindV1.ConditionalAcquisition,
                            ExpeditionValueV1.OfQuantity(TestOnlyHavenMealProfile.ServingPounds,TestOnlyInventoryPolicy.FoodUnit),ExpeditionCostTriggerV1.NativeMealDelivery);
                        Obligation("meal.delivery",ExpeditionObligationConditionV1.NativeMealDelivery,
                            ExpeditionObligationConsequenceV1.RevalidateAfterSharedSecondRollbackOnFailureAcquisitionNotIntake);
                    } else if(kind==CommandKind.StartExpeditionBill) {
                        Obligation("bill.report",ExpeditionObligationConditionV1.NativeBillWork,
                            ExpeditionObligationConsequenceV1.FrozenReceiptChainReportAtCompletionWithoutPayment);
                    } else if(kind==CommandKind.StartNextCharterPlan||kind==CommandKind.AcceptNextCharter) {
                        var type=kind==CommandKind.StartNextCharterPlan?ExpeditionCostKindV1.PlannedSupport:ExpeditionCostKindV1.NonexclusiveDesignation;
                        Cost("charter.intended-food",type,ExpeditionValueV1.OfQuantity(new RuleQuantity(2),TestOnlyInventoryPolicy.FoodUnit));
                        Cost("charter.reserve-food",type,ExpeditionValueV1.OfQuantity(new RuleQuantity(2),TestOnlyInventoryPolicy.FoodUnit));
                        Cost("charter.first-water-root",type,ExpeditionValueV1.OfQuantity(new RuleQuantity(4),TestOnlyInventoryPolicy.WaterUnit));
                        Cost("charter.distinct-reserve-water-root",type,ExpeditionValueV1.OfQuantity(new RuleQuantity(4),TestOnlyInventoryPolicy.WaterUnit));
                        if(kind==CommandKind.StartNextCharterPlan)Obligation("plan.report",ExpeditionObligationConditionV1.NativeCharterPlanWork,
                            ExpeditionObligationConsequenceV1.FiniteAuthorityAndWorkshopReportWithoutReservationOrDeparture);
                    }
                }
                if(kind==CommandKind.AcceptNextCharter||kind==CommandKind.StartCharterAttempt||kind==CommandKind.ObserveCharterApproach)
                    Obligation("charter.later-departure",ExpeditionObligationConditionV1.NativeCharterContinuation,
                        ExpeditionObligationConsequenceV1.SeparateDepartureObjectiveAndReturnRevalidateMandateReadinessAndMovement);
                var parameters=CatalogCommonV1(kind,actor,s.Revision,targets);
                parameters.Add(CatalogIntegerV1("Command.X",0));parameters.Add(CatalogIntegerV1("Command.Y",0));
                parameters.Add(CatalogCodesV1("Command.OverwatchRider",typeof(OverwatchRider).FullName,new[]{ExpeditionValueV1.OfOverwatchRiderV1(OverwatchRider.None)}));
                var commands=targets.Select((t,i)=>new Command(ids.Allocate(s.Revision,kind,0,i),actor,s.Revision,kind,t)).ToArray();
                result.Add(new CommandDescriptionDraftV1{Kind=kind,Variant=kind.ToString(),Ordinal=0,Support=ExpeditionOperationSupportV1.Selected,
                    Parameters=parameters.ToArray(),Costs=costs.ToArray(),Obligations=obligations.ToArray(),Examples=commands,
                    ExampleCosts=commands.Select(c=>costs.ToArray()).ToArray(),Present=Array.Empty<string>(),
                    Absent=FerryEmptyCatalogPayloadsV1.Append("Command.GetConsecrateRequest()").ToArray()});
            }
            return result;
        }
    }
}
#endif
