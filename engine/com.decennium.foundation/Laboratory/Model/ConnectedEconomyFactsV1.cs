#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        // Report-specific causal authority: the authorized report binds its exact settlement
        // revision even when the clock operator committed it. This is not a general receipt reader.
        private static CommandReceipt EconomyReportCauseV1(Snapshot s,long start,long terminal)
        {
            if(terminal<=start)throw new InvalidOperationException("A completed report requires its later settlement revision.");
            return s.Receipts.SingleOrDefault(x=>x.Revision==terminal)
                ??throw new InvalidOperationException("Required report settlement receipt is missing.");
        }

        private IReadOnlyList<ExpeditionFactV1> ProjectEconomyAssessmentFactsV1(Snapshot s,Command c,
            Authority observation,Authority authority,CommandReceipt receipt,bool conflict)
        {
            var facts=new List<ExpeditionFactV1>();
            foreach(string key in EconomyFactKeysV1(c.Kind)) {
                var definition=EconomyFactDefinitionsV1[key];
                void Absent(ExpeditionFactAvailabilityV1 a=ExpeditionFactAvailabilityV1.NotApplicable)=>PhysicalAbsentV1(facts,definition,a);
                void Present(ExpeditionValueV1 value,CommandReceipt cause=null)=>PhysicalPresentV1(facts,definition,value,cause);
                try {
                    string target=c.Kind==CommandKind.StartHavenAppraisal?TestOnlyHavenAppraisalProfile.DeskId
                        :c.Kind==CommandKind.StartHavenSale?TestOnlyHavenSaleProfile.OfferVersionId
                        :c.Kind==CommandKind.PurchaseHavenMeal?TestOnlyHavenMealProfile.OfferVersionId:TestOnlyExpeditionBillProfile.BillVersionId;
                    if(conflict||!OwnPhysicalActorV1(s,observation,c.Actor)||c.Actor!=Companion||c.Target!=target) {
                        Absent(ExpeditionFactAvailabilityV1.Withheld);continue;
                    }
                    // The stock selector is the purchased root, never an arbitrary descendant or sum.
                    // Its current inventory permission is independent of retained purchase-report access.
                    if(key=="meal.stock.available.current") {
                        var item=PhysicalItemV1(s,observation,TestOnlyHavenMealProfile.MealLotId);
                        if(item==null) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                        var lot=s.Work.Lots.SingleOrDefault(x=>x.Id==item.Id);
                        var inventory=s.InventoryLots.SingleOrDefault(x=>x.LotId==item.Id);
                        if(!OwnedPhysicalLotUnitV1(s,observation,inventory,lot)) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                        if(!item.Available.HasValue)Absent();else Present(ExpeditionValueV1.OfQuantity(item.Available.Value,lot.UnitId));
                        continue;
                    }
                    if(key=="sale.total_received.current") {
                        Present(ExpeditionValueV1.OfInteger(s.HavenSales.Where(x=>observation.Controls(x.Basis.SellerId)).Sum(x=>x.PaymentCopper??0)));
                        continue;
                    }
                    bool workField=key.EndsWith(".status.current",StringComparison.Ordinal)||key.EndsWith(".remaining.current",StringComparison.Ordinal);
                    bool Terms(HavenAppraisalRecord a=null,HavenSaleRecord sale=null,HavenMealPurchaseRecord m=null,ExpeditionBillRecord b=null)
                        =>c.Kind==CommandKind.StartHavenAppraisal?policy.AppraisalReportAccessV1(a)
                            :c.Kind==CommandKind.StartHavenSale?policy.SaleReportAccessV1(s,sale)
                            :c.Kind==CommandKind.PurchaseHavenMeal?policy.MealReportAccessV1(s,m):policy.BillReportAccessV1(s,b);
                    if(!workField&&!Terms()) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                    if(receipt==null) {Absent();continue;}
                    if(authority==null||receipt.Principal!=authority.Principal||receipt.Id!=c.Id) {
                        Absent(ExpeditionFactAvailabilityV1.Withheld);continue;
                    }
                    var origin=CommandHistory.Read(receipt);
                    if(origin.Kind!=c.Kind||origin.Actor!=c.Actor||origin.Target!=c.Target)
                        throw new InvalidOperationException("Economy origin does not bind the requested operation.");
                    var appraisal=c.Kind==CommandKind.StartHavenAppraisal?s.HavenAppraisals.SingleOrDefault(x=>x.StartRevision==receipt.Revision):null;
                    var sale=c.Kind==CommandKind.StartHavenSale?s.HavenSales.SingleOrDefault(x=>x.StartRevision==receipt.Revision):null;
                    var meal=c.Kind==CommandKind.PurchaseHavenMeal?s.HavenMealPurchases.SingleOrDefault(x=>x.Revision==receipt.Revision):null;
                    var bill=c.Kind==CommandKind.StartExpeditionBill?s.ExpeditionBills.SingleOrDefault(x=>x.StartRevision==receipt.Revision):null;
                    string worker=appraisal?.WorkerId??sale?.Basis.SellerId??meal?.Offer.CustomerId??bill?.WorkerId;
                    string id=appraisal?.Id??sale?.Id??meal?.Id??bill?.Id;
                    if(id==null||worker!=c.Actor)throw new InvalidOperationException("Required own economy record is missing or inconsistent.");
                    if(workField) {
                        var work=ProjectWork(s,observation).SingleOrDefault(x=>x.Id==id&&x.ActorId==worker);
                        if(work==null) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                        if(key.EndsWith(".remaining.current",StringComparison.Ordinal)) {
                            if(work.Remaining.HasValue)Present(ExpeditionValueV1.OfTime(work.Remaining.Value));else Absent();
                        } else Present(appraisal!=null?ExpeditionValueV1.OfHavenAppraisalStatus(appraisal.Status)
                            :sale!=null?ExpeditionValueV1.OfHavenSaleStatus(sale.Status):ExpeditionValueV1.OfExpeditionBillStatus(bill.Status));
                        continue;
                    }
                    if(!Terms(appraisal,sale,meal,bill)) {Absent(ExpeditionFactAvailabilityV1.Withheld);continue;}
                    // An assessment cannot reconstruct execution-interval values from today's record.
                    if(definition.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval) {
                        Absent(ExpeditionFactAvailabilityV1.NotRetained);continue;
                    }
                    if(appraisal!=null) {
                        switch(key) {
                            case "appraisal.id":Present(ExpeditionValueV1.OfIdentity(appraisal.Id),receipt);break;
                            case "appraisal.started_at":Present(ExpeditionValueV1.OfTime(appraisal.StartedAt),receipt);break;
                            case "appraisal.subject_id":Present(ExpeditionValueV1.OfIdentity(appraisal.Basis.UnitId),receipt);break;
                            default:
                                if(appraisal.Status!=HavenAppraisalStatus.Completed) {Absent();break;}
                                if(!appraisal.ResultCopper.HasValue)throw new InvalidOperationException("Completed appraisal has no retained result.");
                                var cause=EconomyReportCauseV1(s,appraisal.StartRevision,appraisal.UpdatedRevision);
                                Present(key=="appraisal.result.copper"?ExpeditionValueV1.OfQuantity(appraisal.ResultCopper.Value,ExpeditionQuantityDimensionV1.CopperValue)
                                    :ExpeditionValueV1.OfTime(appraisal.UpdatedAt),cause);break;
                        }
                    } else if(sale!=null) {
                        switch(key) {
                            case "sale.id":Present(ExpeditionValueV1.OfIdentity(sale.Id),receipt);break;
                            case "sale.started_at":Present(ExpeditionValueV1.OfTime(sale.StartedAt),receipt);break;
                            case "sale.goods.id":Present(ExpeditionValueV1.OfIdentity(sale.Basis.GoodsLotId),receipt);break;
                            default:
                                if(sale.Status!=HavenSaleStatus.Paid) {Absent();break;}
                                if(!sale.PaymentCopper.HasValue)throw new InvalidOperationException("Paid sale has no retained payment.");
                                var cause=EconomyReportCauseV1(s,sale.StartRevision,sale.UpdatedRevision);
                                Present(key=="sale.payment.copper"?ExpeditionValueV1.OfInteger(sale.PaymentCopper.Value)
                                    :key=="sale.goods.quantity"?ExpeditionValueV1.OfQuantity(sale.Basis.GoodsQuantity,"mass-pound")
                                    :ExpeditionValueV1.OfTime(sale.UpdatedAt),cause);break;
                        }
                    } else if(meal!=null) {
                        ExpeditionValueV1 value;
                        switch(key) {
                            case "meal.id":value=ExpeditionValueV1.OfIdentity(meal.Id);break;
                            case "meal.started_at":value=ExpeditionValueV1.OfTime(meal.StartedAt);break;
                            case "meal.ended_at":value=ExpeditionValueV1.OfTime(meal.EndedAt);break;
                            case "meal.payment.copper":value=ExpeditionValueV1.OfInteger(meal.PaymentCopper);break;
                            case "meal.serving.id":value=ExpeditionValueV1.OfIdentity(meal.Offer.MealLotId);break;
                            case "meal.serving.pounds":value=ExpeditionValueV1.OfQuantity(meal.Offer.ServingPounds,"TEST_ONLY.ration-pound");break;
                            case "meal.serving.fresh_until":value=ExpeditionValueV1.OfTime(meal.Offer.FreshUntil);break;
                            case "meal.prior_sale.id":value=ExpeditionValueV1.OfIdentity(meal.PriorSaleId);break;
                            case "meal.prior_sale.payment_revision":value=ExpeditionValueV1.OfInteger(meal.PriorPaymentRevision);break;
                            default:throw new InvalidOperationException("Unmapped meal fact.");
                        }
                        Present(value,receipt);
                    } else {
                        var b=bill.Basis;ExpeditionValueV1 value;
                        switch(key) {
                            case "bill.id":value=ExpeditionValueV1.OfIdentity(bill.Id);break;
                            case "bill.started_at":value=ExpeditionValueV1.OfTime(bill.StartedAt);break;
                            case "bill.gross.copper":value=ExpeditionValueV1.OfInteger(b.GrossSaleCopper);break;
                            case "bill.meal_expense.copper":value=ExpeditionValueV1.OfInteger(b.MealExpenseCopper);break;
                            case "bill.direct_tax.copper":value=ExpeditionValueV1.OfInteger(b.DirectTaxCopper);break;
                            case "bill.mandatory.copper":value=ExpeditionValueV1.OfInteger(b.MandatoryRescueQuarantineCopper);break;
                            case "bill.sponsor_base.copper":value=ExpeditionValueV1.OfInteger(b.SponsorBaseCopper);break;
                            case "bill.sponsor_share.copper":value=ExpeditionValueV1.OfInteger(b.SponsorShareCopper);break;
                            case "bill.net_expedition.copper":value=ExpeditionValueV1.OfInteger(b.NetExpeditionCopper);break;
                            case "bill.accounted_cash_change.copper":value=ExpeditionValueV1.OfInteger(b.AccountedCashChangeCopper);break;
                            case "bill.cutoff.at":value=ExpeditionValueV1.OfTime(b.AccountingCutoff);break;
                            case "bill.profit.knowledge":value=ExpeditionValueV1.OfUnrepresentedProfitV1();break;
                            case "bill.report.tender_count":case "bill.report.tender_owner":
                                if(bill.Status!=ExpeditionBillStatus.Reconciled) {Absent();continue;}
                                if(bill.Report==null)throw new InvalidOperationException("Reconciled bill has no retained report.");
                                Present(key=="bill.report.tender_count"?ExpeditionValueV1.OfQuantity(bill.Report.PhysicalCount,TestOnlyHavenSaleProfile.CurrencyUnitId)
                                    :ExpeditionValueV1.OfIdentity(bill.Report.OwnerId),EconomyReportCauseV1(s,bill.StartRevision,bill.UpdatedRevision));continue;
                            default:throw new InvalidOperationException("Unmapped bill fact.");
                        }
                        Present(value,receipt);
                    }
                } catch(Exception ex) when(ex is ArgumentException||ex is InvalidOperationException||ex is OverflowException) {
                    Absent(ExpeditionFactAvailabilityV1.ProjectionUnavailable);
                }
            }
            return Array.AsReadOnly(facts.ToArray());
        }
    }
}
#endif
