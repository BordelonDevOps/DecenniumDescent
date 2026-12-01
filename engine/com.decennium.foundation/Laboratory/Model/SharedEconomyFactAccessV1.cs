#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        // Report permission uses the selected policy's existing terms only. Physical eligibility,
        // facility windows, current goods and transaction resolvers are deliberately not re-evaluated.
        internal bool AppraisalReportAccessV1(HavenAppraisalRecord job)
        {
            if(havenAppraisalProfile==null||AppraisalTermsFailure()!=null)return false;
            if(job==null)return true;
            var b=job.Basis;
            return job.WorkerId==TestOnlyHavenAppraisalProfile.WorkerId
                &&b.DeskId==TestOnlyHavenAppraisalProfile.DeskId&&b.ProviderId==TestOnlyHavenAppraisalProfile.ProviderId
                &&b.UnitId==SharedMiningFixture.UnitA&&b.DepositVersionId==SharedMiningFixture.DepositVersionId
                &&b.OwnerId==job.WorkerId&&b.CustodianId==job.WorkerId
                &&b.EvidenceId==TestOnlyHavenAppraisalProfile.EvidenceId&&b.ClearanceId==TestOnlyHavenAppraisalProfile.ClearanceId
                &&b.ServiceTermsId==TestOnlyHavenAppraisalProfile.ServiceTermsId&&b.AssessmentContextId==TestOnlyHavenAppraisalProfile.ContextId;
        }

        internal bool SaleReportAccessV1(Snapshot s,HavenSaleRecord job)
        {
            if(havenSaleProfile==null||SaleTermsFailure()!=null)return false;
            if(job==null)return true;
            var b=job.Basis;var appraisal=s.HavenAppraisals.SingleOrDefault(x=>x.Id==b.AppraisalId);
            return b.OfferId==TestOnlyHavenSaleProfile.OfferId&&b.OfferVersionId==TestOnlyHavenSaleProfile.OfferVersionId
                &&b.SellerId==TestOnlyHavenSaleProfile.SellerId&&b.BuyerId==TestOnlyHavenSaleProfile.BuyerId
                &&b.CounterId==TestOnlyHavenSaleProfile.CounterId&&b.MandateId==TestOnlyHavenSaleProfile.MandateId
                &&b.ClearanceId==TestOnlyHavenSaleProfile.ClearanceId&&b.ExemptionId==TestOnlyHavenSaleProfile.ExemptionId
                &&b.ExemptionIssuerId==TestOnlyHavenSaleProfile.IssuerId&&b.JurisdictionId==TestOnlyHavenSaleProfile.JurisdictionId
                &&b.GoodsLotId==SharedMiningFixture.UnitA&&b.TenderLotId==TestOnlyHavenSaleProfile.TenderLotId
                &&b.CurrencyUnitId==TestOnlyHavenSaleProfile.CurrencyUnitId&&b.MintId==TestOnlyHavenSaleProfile.MintId
                &&b.ValidFrom==havenSaleProfile.ValidFrom&&b.ExpiresAt==havenSaleProfile.ExpiresAt
                &&appraisal!=null&&appraisal.WorkerId==b.SellerId&&appraisal.Status==HavenAppraisalStatus.Completed
                &&appraisal.UpdatedRevision<job.StartRevision&&appraisal.Basis.UnitId==b.GoodsLotId
                &&appraisal.Basis.Quantity==b.GoodsQuantity;
        }

        internal bool MealReportAccessV1(Snapshot s,HavenMealPurchaseRecord job)
        {
            if(havenMealProfile==null||MealTermsFailure()!=null)return false;
            if(job==null)return true;
            var b=job.Offer;var selected=havenMealProfile.Offer;
            var prior=s.HavenSales.SingleOrDefault(x=>x.Id==job.PriorSaleId);
            return b.VersionId==selected.VersionId&&b.CustomerId==selected.CustomerId&&b.VendorId==selected.VendorId
                &&b.CounterId==selected.CounterId&&b.ServingSurfaceId==selected.ServingSurfaceId
                &&b.VendorMandateId==selected.VendorMandateId&&b.StockTitleId==selected.StockTitleId
                &&b.SpendingClearanceId==selected.SpendingClearanceId&&b.MealLotId==selected.MealLotId
                &&b.TenderLotId==selected.TenderLotId&&b.CurrencyUnitId==selected.CurrencyUnitId
                &&b.ServingPounds==selected.ServingPounds&&b.ExactQuoteCopper==selected.ExactQuoteCopper
                &&b.ValidFrom==selected.ValidFrom&&b.ExpiresAt==selected.ExpiresAt&&b.FreshUntil==selected.FreshUntil
                &&prior!=null&&prior.Status==HavenSaleStatus.Paid&&prior.UpdatedRevision==job.PriorPaymentRevision
                &&prior.Basis.SellerId==b.CustomerId&&prior.Basis.BuyerId==b.VendorId
                &&prior.Basis.TenderLotId==b.TenderLotId&&prior.Basis.CurrencyUnitId==b.CurrencyUnitId
                &&prior.PaymentCopper==job.PaymentCopper;
        }

        internal bool BillReportAccessV1(Snapshot s,ExpeditionBillRecord job)
        {
            if(expeditionBillProfile==null||ExpeditionBillAuthorityFailure(s)!=null)return false;
            return job==null||job.WorkerId==expeditionBillProfile.Charter.RepresentativeId
                &&job.Basis.MatchesReceipts(s,expeditionBillProfile.Charter);
        }
    }
}
#endif
