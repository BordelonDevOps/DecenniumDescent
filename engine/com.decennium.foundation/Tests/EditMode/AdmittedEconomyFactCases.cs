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
        private static bool EconomyRequestV1(Command c)=>c.Kind==CommandKind.StartHavenAppraisal||c.Kind==CommandKind.StartHavenSale
            ||c.Kind==CommandKind.PurchaseHavenMeal||c.Kind==CommandKind.StartExpeditionBill;
        private static ExpeditionAssessmentV1 ReadEconomyFactsV1(ConnectedExpeditionSession session,Command c)
        {
            var sim=CastingSimulation(session);var before=Bytes(sim);
            var result=session.AssessCommandV1(ExpeditionSeat.Player,c,sim.Capture().Revision);
            int count=c.Kind==CommandKind.StartHavenAppraisal?9:c.Kind==CommandKind.StartHavenSale?11:c.Kind==CommandKind.PurchaseHavenMeal?10:18;
            Require(result.KnownFacts.Count==count&&result.KnownFacts.Select(x=>x.Key).Distinct().Count()==count
                &&result.KnownFacts.All(x=>x.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable&&x.Availability!=ExpeditionFactAvailabilityV1.Immediate),
                "Economy shape/projection failed: "+c.Id+"/"+string.Join(",",result.KnownFacts.Where(x=>x.Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable).Select(x=>x.Key)));
            Require(result.ConditionalObligations.Count==0,"Economy request inherited an unrelated tactical obligation.");
            Require(before.SequenceEqual(Bytes(sim)),"Economy assessment changed simulation bytes.");return result;
        }
        private static void AssertEconomyHistoryV1(ConnectedExpeditionSession session,Command c)
        {
            var s=CastingSimulation(session).Capture();var read=ReadEconomyFactsV1(session,c);
            var start=s.Receipts.Single(x=>x.Id==c.Id);
            Require(read.Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted,"Economy history re-ran fresh eligibility.");
            foreach(var fact in read.KnownFacts) {
                if(fact.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval)
                    Require(fact.Availability==ExpeditionFactAvailabilityV1.NotRetained&&fact.Value==null&&fact.Causes.Count==0,"Attempt interval reconstructed from current work.");
                if(fact.Availability==ExpeditionFactAvailabilityV1.Retained&&fact.TemporalMeaning==ExpeditionTemporalMeaningV1.OriginalCommit)
                    Require(fact.Causes.Count==1&&fact.Causes[0].OperationId==c.Id&&fact.Causes[0].Revision==start.Revision,"Economy origin cause changed.");
                if(fact.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentObservation)Require(fact.Causes.Count==0,"Current value inherited a historical cause.");
            }
            void Terminal(string key,long revision,bool ready)
            {
                var f=OperatorFact(read,key);
                if(!ready)Require(f.Availability==ExpeditionFactAvailabilityV1.NotApplicable&&f.Value==null&&f.Causes.Count==0,"Pending job exposed future settlement.");
                else {
                    var cause=s.Receipts.Single(x=>x.Revision==revision);
                    Require(cause.Principal!=start.Principal&&f.Availability==ExpeditionFactAvailabilityV1.Retained
                        &&f.Causes.Count==1&&f.Causes[0].OperationId==cause.Id&&f.Causes[0].Revision==revision,
                        "Authorized report lost the actual operator settlement cause.");
                }
            }
            if(c.Kind==CommandKind.StartHavenAppraisal) {
                var j=s.HavenAppraisals.Single();bool done=j.Status==HavenAppraisalStatus.Completed;
                Terminal("appraisal.result.copper",j.UpdatedRevision,done);Terminal("appraisal.report.at",j.UpdatedRevision,done);
                Require(OperatorFact(read,"appraisal.id").Value.Identity==j.Id&&OperatorFact(read,"appraisal.subject_id").Value.Identity==SharedMiningFixture.UnitA
                    &&OperatorFact(read,"appraisal.status.current").Value.Code==j.Status.ToString()
                    &&OperatorFact(read,"appraisal.remaining.current").Value.Time==j.Work.Remaining,"Appraisal native work/report binding failed.");
                if(done)Require(OperatorFact(read,"appraisal.result.copper").Value.Quantity==new RuleQuantity(15,2)
                    &&OperatorFact(read,"appraisal.result.copper").Value.Dimension==ExpeditionQuantityDimensionV1.CopperValue,"Documented whole-unit glut appraisal is not 7.5 copper.");
            } else if(c.Kind==CommandKind.StartHavenSale) {
                var j=s.HavenSales.Single();bool paid=j.Status==HavenSaleStatus.Paid;
                foreach(var key in new[]{"sale.payment.copper","sale.goods.quantity","sale.payment.at"})Terminal(key,j.UpdatedRevision,paid);
                Require(OperatorFact(read,"sale.total_received.current").Value.Integer==(paid?2:0)
                    &&OperatorFact(read,"sale.status.current").Value.Code==j.Status.ToString()
                    &&OperatorFact(read,"sale.remaining.current").Value.Time==j.Work.Remaining,"Sale work or actual controlled-seller aggregate changed.");
                if(paid)Require(OperatorFact(read,"sale.payment.copper").Value.Integer==2
                    &&OperatorFact(read,"sale.goods.quantity").Value.Quantity==new RuleQuantity(1)
                    &&OperatorFact(read,"sale.goods.quantity").Value.UnitId=="mass-pound"
                    &&!session.View(ExpeditionSeat.Player).Items.Any(x=>x.Id==SharedMiningFixture.UnitA),"Sale history confused buyer's current stock with delivered goods.");
            } else if(c.Kind==CommandKind.PurchaseHavenMeal) {
                var j=s.HavenMealPurchases.Single();
                Require(OperatorFact(read,"meal.payment.copper").Value.Integer==2
                    &&OperatorFact(read,"meal.serving.pounds").Value.Quantity==new RuleQuantity(2,3)
                    &&OperatorFact(read,"meal.serving.pounds").Value.UnitId=="TEST_ONLY.ration-pound"
                    &&OperatorFact(read,"meal.prior_sale.id").Value.Identity==j.PriorSaleId
                    &&OperatorFact(read,"meal.prior_sale.payment_revision").Value.Integer==28
                    &&OperatorFact(read,"meal.ended_at").Value.Time==j.StartedAt.AddSeconds(1),"Meal history lost actual payment, serving or predecessor.");
                var row=session.View(ExpeditionSeat.Player).Items.SingleOrDefault(x=>x.Id==j.Offer.MealLotId);
                var stock=OperatorFact(read,"meal.stock.available.current");
                Require(row==null?stock.Availability==ExpeditionFactAvailabilityV1.Withheld&&stock.Value==null
                    :row.Available.HasValue?stock.Availability==ExpeditionFactAvailabilityV1.ObservedCurrent&&stock.Value.Quantity==row.Available.Value&&stock.Value.UnitId=="TEST_ONLY.ration-pound"
                    :stock.Availability==ExpeditionFactAvailabilityV1.NotApplicable,"Meal stock diverged from exact root inventory access.");
            } else {
                var j=s.ExpeditionBills.Single();bool done=j.Status==ExpeditionBillStatus.Reconciled;
                Terminal("bill.report.tender_count",j.UpdatedRevision,done);Terminal("bill.report.tender_owner",j.UpdatedRevision,done);
                Require(OperatorFact(read,"bill.gross.copper").Value.Integer==2&&OperatorFact(read,"bill.meal_expense.copper").Value.Integer==2
                    &&OperatorFact(read,"bill.direct_tax.copper").Value.Integer==0&&OperatorFact(read,"bill.mandatory.copper").Value.Integer==0
                    &&OperatorFact(read,"bill.sponsor_base.copper").Value.Integer==2&&OperatorFact(read,"bill.sponsor_share.copper").Value.Integer==0
                    &&OperatorFact(read,"bill.net_expedition.copper").Value.Integer==2&&OperatorFact(read,"bill.accounted_cash_change.copper").Value.Integer==0
                    &&OperatorFact(read,"bill.profit.knowledge").Value.Code=="Unrepresented","Bill confused net, cash, expenses or unrepresented profit.");
                if(done)Require(OperatorFact(read,"bill.report.tender_count").Value.Quantity==new RuleQuantity(2)
                    &&OperatorFact(read,"bill.report.tender_count").Value.UnitId==TestOnlyHavenSaleProfile.CurrencyUnitId
                    &&OperatorFact(read,"bill.report.tender_owner").Value.Identity==TestOnlyHavenSaleProfile.BuyerId,"Bill lost its frozen physical tender observation.");
            }
        }

        private static void AssertMealIndependentPermissionsV1(ConnectedExpeditionSession session,Command meal)
        {
            var flags=BindingFlags.Instance|BindingFlags.NonPublic;var type=typeof(ConnectedExpeditionSession);
            var policy=type.GetField("policy",flags).GetValue(session);
            var field=policy.GetType().GetField("havenMealProfile",flags);var original=field.GetValue(policy);
            try {
                field.SetValue(policy,new TestOnlyHavenMealProfile(spendingCleared:false));
                var denied=ReadEconomyFactsV1(session,meal);
                Require(denied.KnownFacts.Take(9).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld&&x.Value==null&&x.Causes.Count==0)
                    &&OperatorFact(denied,"meal.stock.available.current").Availability==ExpeditionFactAvailabilityV1.ObservedCurrent
                    &&OperatorFact(denied,"meal.stock.available.current").Value.Quantity==new RuleQuantity(2,3),
                    "Revoked purchase report access hid independently owned current root stock.");
            } finally {field.SetValue(policy,original);}
            var state=CastingSimulation(session).Capture();var before=Bytes(CastingSimulation(session));
            var owner=(Authority)type.GetField("PlayerGrant",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
            var narrow=new Authority(owner.Principal,new[]{ConnectedExpeditionSession.Hero,ConnectedExpeditionSession.Companion});
            var receipt=state.Receipts.Single(x=>x.Id==meal.Id);
            var read=(IReadOnlyList<ExpeditionFactV1>)type.GetMethod("ProjectEconomyAssessmentFactsV1",flags).Invoke(session,
                new object[]{state,meal,narrow,owner,receipt,false});
            Require(read.Take(9).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Retained)
                &&read.Last().Availability==ExpeditionFactAvailabilityV1.Withheld&&read.Last().Value==null
                &&read.Last().Causes.Count==0&&before.SequenceEqual(Bytes(CastingSimulation(session))),
                "Purchase history granted missing inventory rights or depended on current root visibility.");
        }

        private static void AddAdmittedEconomyFactCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_economy_reports_survive_sale_consumption_restore_and_replay",()=> {
                var session=ConnectedExpeditionSession.Start();var replay=ConnectedExpeditionSession.Start();
                var requests=new List<Command>();
                foreach(var c in QualityWalkthrough().Where(x=>x.ExpectedRevision<55)) {
                    if(EconomyRequestV1(c)) {
                        var fresh=ReadEconomyFactsV1(session,c);
                        Require(fresh.Admissible&&fresh.KnownFacts.Where(x=>x.TemporalMeaning!=ExpeditionTemporalMeaningV1.CurrentObservation)
                            .All(x=>x.Availability==ExpeditionFactAvailabilityV1.NotApplicable),"Fresh assessment fabricated an economy report.");
                        requests.Add(c);
                    }
                    CommitVialRoute(session,c);CommitVialRoute(replay,c);
                    foreach(var request in requests)AssertEconomyHistoryV1(session,request);
                    Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(replay))),"Read/save continuation changed deterministic public replay.");
                    long revision=c.ExpectedRevision+1;
                    if(new long[]{23,27,30,51,52}.Contains(revision)) {
                        string path=Path.Combine(directory,"economy-"+revision+".ddsave");session.Save(path);
                        var restored=ConnectedExpeditionSession.Start();restored.Restore(path);
                        Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(restored))),"Economy pending/terminal restore changed bytes.");
                        session=restored;
                    }
                }
                foreach(var c in requests) {
                    var before=Bytes(CastingSimulation(session));
                    Require(session.Submit(ExpeditionSeat.Player,c).Response==ExpeditionResponse.Duplicate
                        &&before.SequenceEqual(Bytes(CastingSimulation(session))),"Economy retry paid again or changed state.");
                }
            });
            cases.Add("int05_economy_report_permissions_are_separate_from_work_and_stock",()=> {
                var session=ConnectedExpeditionSession.Start();var requests=QualityWalkthrough().Where(x=>x.ExpectedRevision<52).ToArray();
                foreach(var c in requests) {
                    CommitVialRoute(session,c);
                    if(c.Kind==CommandKind.PurchaseHavenMeal)AssertMealIndependentPermissionsV1(session,c);
                }
                var flags=BindingFlags.Instance|BindingFlags.NonPublic;var type=typeof(ConnectedExpeditionSession);
                var policy=type.GetField("policy",flags).GetValue(session);var state=CastingSimulation(session).Capture();
                foreach(var c in requests.Where(EconomyRequestV1)) {
                    string name=c.Kind==CommandKind.StartHavenAppraisal?"havenAppraisalProfile":c.Kind==CommandKind.StartHavenSale?"havenSaleProfile"
                        :c.Kind==CommandKind.PurchaseHavenMeal?"havenMealProfile":"expeditionBillProfile";
                    object replacement=c.Kind==CommandKind.StartHavenAppraisal?(object)new TestOnlyHavenAppraisalProfile(evidenceAccessible:false)
                        :c.Kind==CommandKind.StartHavenSale?new TestOnlyHavenSaleProfile(writtenExemption:false)
                        :c.Kind==CommandKind.PurchaseHavenMeal?new TestOnlyHavenMealProfile(spendingCleared:false):new TestOnlyExpeditionBillProfile(recordsAccessible:false);
                    var field=policy.GetType().GetField(name,flags);var original=field.GetValue(policy);
                    try {
                        field.SetValue(policy,replacement);var denied=ReadEconomyFactsV1(session,c);
                        Require(denied.KnownFacts.Where(x=>x.TemporalMeaning!=ExpeditionTemporalMeaningV1.CurrentObservation)
                            .All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld&&x.Value==null&&x.Causes.Count==0),"Revoked report terms disclosed historic values/applicability.");
                        foreach(var f in denied.KnownFacts.Where(x=>x.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentObservation&&x.Key!="meal.stock.available.current"))
                            Require(f.Availability==ExpeditionFactAvailabilityV1.ObservedCurrent,"Report terms revoked independently public own work/aggregate.");
                    } finally {field.SetValue(policy,original);}
                    AssertEconomyHistoryV1(session,c);
                }
                var owner=(Authority)type.GetField("PlayerGrant",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
                var project=type.GetMethod("ProjectEconomyAssessmentFactsV1",flags);
                var sale=requests.Single(x=>x.Kind==CommandKind.StartHavenSale);var receipt=state.Receipts.Single(x=>x.Id==sale.Id);
                var foreign=new Authority("TEST_ONLY.foreign-observer",new[]{ConnectedExpeditionSession.Companion},inventoryOwners:new[]{ConnectedExpeditionSession.Companion});
                var hidden=(IReadOnlyList<ExpeditionFactV1>)project.Invoke(session,new object[]{state,sale,foreign,owner,receipt,false});
                Require(hidden.Count==11&&hidden.All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld&&x.Value==null&&x.Causes.Count==0),"Foreign principal disclosed own report/work.");
                // Isolated corrupt-copy control: never saved, restored or used as gameplay evidence.
                var corrupt=state.Copy();long terminal=corrupt.HavenSales.Single().UpdatedRevision;
                corrupt.Receipts=corrupt.Receipts.Where(x=>x.Revision!=terminal).ToArray();
                var faulty=(IReadOnlyList<ExpeditionFactV1>)project.Invoke(session,new object[]{corrupt,sale,owner,owner,receipt,false});
                Require(faulty.Where(x=>x.TemporalMeaning==ExpeditionTemporalMeaningV1.ResolvingCommit).All(x=>x.Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable),"Missing mandatory cause was invented or silently downgraded.");
                var before=Bytes(CastingSimulation(session));session.SetSeatEnabled(ExpeditionSeat.Player,false);
                foreach(var c in requests.Where(EconomyRequestV1))Require(session.AssessCommandV1(ExpeditionSeat.Player,c,state.Revision).Disposition==ExpeditionAssessmentDispositionV1.NotAuthorized
                    &&session.Submit(ExpeditionSeat.Player,c).Response==ExpeditionResponse.NotAuthorized,"Revoked seat reached exact economy receipt.");
                Require(before.SequenceEqual(Bytes(CastingSimulation(session))),"Privacy controls changed authoritative simulation.");
            });
        }
    }
}
#endif
