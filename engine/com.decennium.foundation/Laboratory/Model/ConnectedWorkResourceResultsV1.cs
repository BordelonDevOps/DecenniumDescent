#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Globalization;
using System.Linq;
namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        // The owning family has already checked field-specific disclosure. Only the
        // captured transaction supplies an interval; receipts never reconstruct one.
        private static ExpeditionFactV1 ProjectWorkResourceResultV1(Snapshot current,Command c,CommandReceipt receipt,
            SubmissionAttemptV1 attempt,bool explain,ExpeditionFactDefinitionV1 definition,ExpeditionFactV1 authorized)
        {
            string key=definition.Key;
            bool work=key=="work.status.before_attempt"||key=="work.status.after_attempt"
                ||key=="work.labor.before_attempt"||key=="work.labor.after_attempt"
                ||key=="work.retained.before_attempt"||key=="work.retained.after_attempt"
                ||key=="work.remaining.before_attempt"||key=="work.remaining.after_attempt";
            bool economy=key=="appraisal.status.after_attempt"||key=="appraisal.remaining.after_attempt"
                ||key=="sale.status.after_attempt"||key=="sale.remaining.after_attempt"
                ||key=="bill.status.after_attempt"||key=="bill.remaining.after_attempt"
                ||key=="plan.status.after_attempt"||key=="plan.remaining.after_attempt";
            bool clock=key=="manufacture.continuation.clock.before"||key=="manufacture.continuation.clock.after";
            bool hp=key=="actor.hp.before_attempt"||key=="actor.hp.after_attempt"
                ||key=="rite.interval.hp-before"||key=="rite.interval.hp-after"
                ||key=="cast.spare.hp-before"||key=="cast.spare.hp-after";
            bool magic=key=="cast.spare.stable-after"||key=="cast.purify.batch-amount"
                ||key=="aura.focus.cell-at-attempt"||key=="invocation.recharge.assigned"||key=="consecrate.recharge.assigned"
                ||key=="milestone.awarded-at"||key=="advancement.at"||key=="advancement.hit-die.initial-spent";
            if(!work&&!economy&&!clock&&!hp&&!magic)return null;
            // Preserve the family's inapplicable branch and every disclosure denial.
            if(authorized.Availability!=ExpeditionFactAvailabilityV1.NotRetained)return authorized;
            ExpeditionFactV1 Absent()=>new ExpeditionFactV1(definition,ExpeditionFactAvailabilityV1.NotApplicable);
            ExpeditionFactV1 Present(ExpeditionValueV1 value)=>new ExpeditionFactV1(definition,ExpeditionFactAvailabilityV1.Immediate,value,
                causes:new[]{new ExpeditionFactCauseV1(receipt.Id,receipt.Revision)});
            if(clock&&c.Kind!=CommandKind.ResolveManufacturingQuality)return Absent();
            if(explain)return authorized;
            var before=attempt.Before;var after=attempt.After;
            bool pre=key.EndsWith(".before_attempt",StringComparison.Ordinal)||key.EndsWith(".before",StringComparison.Ordinal)
                ||key.EndsWith("hp-before",StringComparison.Ordinal);
            var selected=pre?before:after;
            if(work) {
                string revision=receipt.Revision.ToString(CultureInfo.InvariantCulture);
                string id=c.Kind==CommandKind.StartWaterFill?"inventory."+revision+".fill"
                    :c.Kind==CommandKind.StartMining?"mining.extraction."+revision
                    :c.Kind==CommandKind.StartFormulaResearch?"formula."+revision
                    :c.Kind==CommandKind.StartManufacturing?"manufacture.order."+revision:c.Target;
                var fill=selected.WaterFills.SingleOrDefault(x=>x.Id==id);
                var mining=selected.MiningAttempts.SingleOrDefault(x=>x.Id==id);
                var formula=selected.FormulaWork.SingleOrDefault(x=>x.Id==id);
                var order=selected.ManufacturingOrders.SingleOrDefault(x=>x.Id==id);
                if(fill==null&&mining==null&&formula==null&&order==null) {
                    if(pre&&(c.Kind==CommandKind.StartWaterFill||c.Kind==CommandKind.StartMining
                        ||c.Kind==CommandKind.StartFormulaResearch||c.Kind==CommandKind.StartManufacturing))return Absent();
                    throw new InvalidOperationException("Authorized actual work record is missing.");
                }
                if((fill?.WorkerId??mining?.WorkerId??formula?.WorkerId??order.WorkerId)!=c.Actor)
                    throw new InvalidOperationException("Actual work record has a different worker.");
                if(key.StartsWith("work.status.",StringComparison.Ordinal))return Present(fill!=null?ExpeditionValueV1.OfWaterFillStatus(fill.Status)
                    :mining!=null?ExpeditionValueV1.OfMiningAttemptStatus(mining.Status)
                    :formula!=null?ExpeditionValueV1.OfFormulaWorkStatus(formula.Status):ExpeditionValueV1.OfManufacturingStatus(order.Status));
                var progress=formula?.Work??order?.Work;
                RuleTime labor=fill?.Progress??mining?.WorkDone??progress.Labor;
                RuleTime retained=fill!=null||mining!=null?labor:progress.Retained;
                RuleTime remaining=fill!=null?CampGreens.Subtract(new RuleTime(60),fill.Progress)
                    :mining!=null?CampGreens.Subtract(new RuleTime(mining.DurationSeconds),mining.WorkDone):progress.Remaining;
                return Present(ExpeditionValueV1.OfTime(key.StartsWith("work.labor.",StringComparison.Ordinal)?labor
                    :key.StartsWith("work.retained.",StringComparison.Ordinal)?retained:remaining));
            }
            if(economy) {
                var appraisal=c.Kind==CommandKind.StartHavenAppraisal?after.HavenAppraisals.Single(x=>x.StartRevision==receipt.Revision):null;
                var sale=c.Kind==CommandKind.StartHavenSale?after.HavenSales.Single(x=>x.StartRevision==receipt.Revision):null;
                var bill=c.Kind==CommandKind.StartExpeditionBill?after.ExpeditionBills.Single(x=>x.StartRevision==receipt.Revision):null;
                var plan=c.Kind==CommandKind.StartNextCharterPlan?after.NextCharterPlans.Single(x=>x.StartRevision==receipt.Revision):null;
                if(key.Contains(".remaining."))return Present(ExpeditionValueV1.OfTime((appraisal?.Work??sale?.Work??bill?.Work??plan.Work).Remaining));
                return Present(appraisal!=null?ExpeditionValueV1.OfHavenAppraisalStatus(appraisal.Status)
                    :sale!=null?ExpeditionValueV1.OfHavenSaleStatus(sale.Status)
                    :bill!=null?ExpeditionValueV1.OfExpeditionBillStatus(bill.Status):ExpeditionValueV1.OfNextCharterPlanStatus(plan.Status));
            }
            if(clock)return Present(ExpeditionValueV1.OfTime(selected.RuleClock));
            if(hp)return Present(ExpeditionValueV1.OfInteger(selected.Lives.Single(x=>x.ActorId==(key.StartsWith("actor.",StringComparison.Ordinal)?c.Actor:c.Target)).Hp));
            switch(key) {
                case "cast.spare.stable-after":return Present(ExpeditionValueV1.OfBoolean(after.Lives.Single(x=>x.ActorId==c.Target).Stable));
                case "cast.purify.batch-amount":
                    var lot=before.Work.Lots.Single(x=>x.Id==c.Target);
                    return Present(ExpeditionValueV1.OfQuantity(lot.Amount,lot.UnitId));
                case "aura.focus.cell-at-attempt":
                    var aura=TestOnlySharedWorldPolicy.ObserveCasting(current,c.Actor).Auras.Single(x=>x.ObservationId==c.Target);
                    return Present(ExpeditionValueV1.OfGridCell(new CombatCell(aura.X,aura.Y)));
                case "invocation.recharge.assigned":case "consecrate.recharge.assigned":
                    string ability=key=="invocation.recharge.assigned"?BishopProfile.Invocation:ConsecrationProfile.Consecrate;
                    return Present(ExpeditionValueV1.OfInteger(after.AbilityRecharges.Single(x=>x.ActorId==c.Actor&&x.AbilityId==ability).Remaining));
                case "milestone.awarded-at":
                    if(!after.CharacterMilestones.Any(x=>x.ActorId==c.Actor&&x.MilestoneId==c.Target&&x.AwardedRevision==receipt.Revision))
                        throw new InvalidOperationException("Award is not bound to this transaction.");
                    return Present(ExpeditionValueV1.OfTime(after.RuleClock));
                case "advancement.at":case "advancement.hit-die.initial-spent":
                    var advance=after.CharacterAdvancements.Single(x=>x.ActorId==c.Actor&&x.MilestoneId==c.Target&&x.Revision==receipt.Revision);
                    if(key=="advancement.at")return Present(ExpeditionValueV1.OfTime(after.RuleClock));
                    var die=after.CharacterHitDice.Single(x=>x.ActorId==c.Actor&&x.ClassName==advance.ClassName&&x.LevelOrdinal==advance.NewTotalLevel);
                    if(before.CharacterHitDice.Any(x=>x.ActorId==die.ActorId&&x.ClassName==die.ClassName&&x.LevelOrdinal==die.LevelOrdinal))
                        throw new InvalidOperationException("Earned die was not newly appended.");
                    return Present(ExpeditionValueV1.OfBoolean(die.Spent));
                default:throw new InvalidOperationException("Unmapped actual work/resource field.");
            }
        }
    }
}
#endif
