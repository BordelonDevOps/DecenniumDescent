#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        // Accepted management registry MW-F001..048 and value normalization.
        private static readonly IReadOnlyDictionary<string,ExpeditionFactDefinitionV1> EconomyFactDefinitionsV1 =
            new Dictionary<string,ExpeditionFactDefinitionV1>(StringComparer.Ordinal) {
                { "appraisal.id",new ExpeditionFactDefinitionV1("appraisal.id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "appraisal.started_at",new ExpeditionFactDefinitionV1("appraisal.started_at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "appraisal.status.current",new ExpeditionFactDefinitionV1("appraisal.status.current",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentObservation,codeFamily:"HavenAppraisalStatus") },
                { "appraisal.status.after_attempt",new ExpeditionFactDefinitionV1("appraisal.status.after_attempt",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.AttemptInterval,codeFamily:"HavenAppraisalStatus") },
                { "appraisal.remaining.current",new ExpeditionFactDefinitionV1("appraisal.remaining.current",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "appraisal.remaining.after_attempt",new ExpeditionFactDefinitionV1("appraisal.remaining.after_attempt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "appraisal.result.copper",new ExpeditionFactDefinitionV1("appraisal.result.copper",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.ResolvingCommit,quantityDimension:ExpeditionQuantityDimensionV1.CopperValue) },
                { "appraisal.report.at",new ExpeditionFactDefinitionV1("appraisal.report.at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.ResolvingCommit) },
                { "appraisal.subject_id",new ExpeditionFactDefinitionV1("appraisal.subject_id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "sale.id",new ExpeditionFactDefinitionV1("sale.id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "sale.started_at",new ExpeditionFactDefinitionV1("sale.started_at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "sale.status.current",new ExpeditionFactDefinitionV1("sale.status.current",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentObservation,codeFamily:"HavenSaleStatus") },
                { "sale.status.after_attempt",new ExpeditionFactDefinitionV1("sale.status.after_attempt",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.AttemptInterval,codeFamily:"HavenSaleStatus") },
                { "sale.remaining.current",new ExpeditionFactDefinitionV1("sale.remaining.current",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "sale.remaining.after_attempt",new ExpeditionFactDefinitionV1("sale.remaining.after_attempt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "sale.payment.copper",new ExpeditionFactDefinitionV1("sale.payment.copper",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.ResolvingCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "sale.goods.quantity",new ExpeditionFactDefinitionV1("sale.goods.quantity",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.ResolvingCommit,nativeUnit:true) },
                { "sale.goods.id",new ExpeditionFactDefinitionV1("sale.goods.id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "sale.payment.at",new ExpeditionFactDefinitionV1("sale.payment.at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.ResolvingCommit) },
                { "sale.total_received.current",new ExpeditionFactDefinitionV1("sale.total_received.current",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.CurrentObservation,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "meal.id",new ExpeditionFactDefinitionV1("meal.id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "meal.started_at",new ExpeditionFactDefinitionV1("meal.started_at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "meal.ended_at",new ExpeditionFactDefinitionV1("meal.ended_at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "meal.payment.copper",new ExpeditionFactDefinitionV1("meal.payment.copper",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "meal.serving.id",new ExpeditionFactDefinitionV1("meal.serving.id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "meal.serving.pounds",new ExpeditionFactDefinitionV1("meal.serving.pounds",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.OriginalCommit,nativeUnit:true) },
                { "meal.serving.fresh_until",new ExpeditionFactDefinitionV1("meal.serving.fresh_until",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "meal.prior_sale.id",new ExpeditionFactDefinitionV1("meal.prior_sale.id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "meal.prior_sale.payment_revision",new ExpeditionFactDefinitionV1("meal.prior_sale.payment_revision",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "meal.stock.available.current",new ExpeditionFactDefinitionV1("meal.stock.available.current",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.CurrentObservation,nativeUnit:true) },
                { "bill.id",new ExpeditionFactDefinitionV1("bill.id",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "bill.started_at",new ExpeditionFactDefinitionV1("bill.started_at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "bill.status.current",new ExpeditionFactDefinitionV1("bill.status.current",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.CurrentObservation,codeFamily:"ExpeditionBillStatus") },
                { "bill.status.after_attempt",new ExpeditionFactDefinitionV1("bill.status.after_attempt",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.AttemptInterval,codeFamily:"ExpeditionBillStatus") },
                { "bill.remaining.current",new ExpeditionFactDefinitionV1("bill.remaining.current",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.CurrentObservation) },
                { "bill.remaining.after_attempt",new ExpeditionFactDefinitionV1("bill.remaining.after_attempt",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.AttemptInterval) },
                { "bill.gross.copper",new ExpeditionFactDefinitionV1("bill.gross.copper",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "bill.meal_expense.copper",new ExpeditionFactDefinitionV1("bill.meal_expense.copper",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "bill.direct_tax.copper",new ExpeditionFactDefinitionV1("bill.direct_tax.copper",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "bill.mandatory.copper",new ExpeditionFactDefinitionV1("bill.mandatory.copper",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "bill.sponsor_base.copper",new ExpeditionFactDefinitionV1("bill.sponsor_base.copper",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "bill.sponsor_share.copper",new ExpeditionFactDefinitionV1("bill.sponsor_share.copper",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "bill.net_expedition.copper",new ExpeditionFactDefinitionV1("bill.net_expedition.copper",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "bill.accounted_cash_change.copper",new ExpeditionFactDefinitionV1("bill.accounted_cash_change.copper",ExpeditionValueKindV1.Integer,ExpeditionTemporalMeaningV1.OriginalCommit,integerWidth:ExpeditionIntegerWidthV1.Int64) },
                { "bill.cutoff.at",new ExpeditionFactDefinitionV1("bill.cutoff.at",ExpeditionValueKindV1.Time,ExpeditionTemporalMeaningV1.OriginalCommit) },
                { "bill.profit.knowledge",new ExpeditionFactDefinitionV1("bill.profit.knowledge",ExpeditionValueKindV1.Code,ExpeditionTemporalMeaningV1.OriginalCommit,codeFamily:"RepresentationKnowledge") },
                { "bill.report.tender_count",new ExpeditionFactDefinitionV1("bill.report.tender_count",ExpeditionValueKindV1.Quantity,ExpeditionTemporalMeaningV1.ResolvingCommit,nativeUnit:true) },
                { "bill.report.tender_owner",new ExpeditionFactDefinitionV1("bill.report.tender_owner",ExpeditionValueKindV1.Identity,ExpeditionTemporalMeaningV1.ResolvingCommit) },
            };
        private static bool EconomyFactsKindV1(CommandKind kind)
            =>kind==CommandKind.StartHavenAppraisal||kind==CommandKind.StartHavenSale||kind==CommandKind.PurchaseHavenMeal||kind==CommandKind.StartExpeditionBill;
        private static string[] EconomyFactKeysV1(CommandKind kind)
        {
            switch(kind) {
                case CommandKind.StartHavenAppraisal:return new[]{"appraisal.id","appraisal.started_at","appraisal.status.current","appraisal.status.after_attempt","appraisal.remaining.current","appraisal.remaining.after_attempt","appraisal.result.copper","appraisal.report.at","appraisal.subject_id"};
                case CommandKind.StartHavenSale:return new[]{"sale.id","sale.started_at","sale.status.current","sale.status.after_attempt","sale.remaining.current","sale.remaining.after_attempt","sale.payment.copper","sale.goods.quantity","sale.goods.id","sale.payment.at","sale.total_received.current"};
                case CommandKind.PurchaseHavenMeal:return new[]{"meal.id","meal.started_at","meal.ended_at","meal.payment.copper","meal.serving.id","meal.serving.pounds","meal.serving.fresh_until","meal.prior_sale.id","meal.prior_sale.payment_revision","meal.stock.available.current"};
                case CommandKind.StartExpeditionBill:return new[]{"bill.id","bill.started_at","bill.status.current","bill.status.after_attempt","bill.remaining.current","bill.remaining.after_attempt","bill.gross.copper","bill.meal_expense.copper","bill.direct_tax.copper","bill.mandatory.copper","bill.sponsor_base.copper","bill.sponsor_share.copper","bill.net_expedition.copper","bill.accounted_cash_change.copper","bill.cutoff.at","bill.profit.knowledge","bill.report.tender_count","bill.report.tender_owner"};
                default:throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }
    }
}
#endif
