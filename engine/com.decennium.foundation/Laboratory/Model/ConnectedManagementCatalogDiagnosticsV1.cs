#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;
namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private bool TryProjectManagementCatalogConstraintV1(Snapshot s,Authority observation,Command c,
            NativeCommandConstraintV1 origin,out ExpeditionConstraintCodeV1 code)
        {
            code=ExpeditionConstraintCodeV1.RequestUnavailable;
            if(origin==null||!ManagementCatalogKindsV1.Contains(c.Kind))return false;
            bool own=OwnPhysicalActorV1(s,observation,c.Actor);
            bool Bound(string file,int line,string token,CommandKind kind)=>c.Kind==kind&&origin.SourceLine==line
                &&origin.NativeCode==token&&origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/"+file+".cs";
            bool Receipt(long revision,CommandKind kind,string actor,string target,string id=null) {
                if(!OwnPhysicalActorV1(s,observation,actor))return false;
                var receipt=OwnFactReceiptV1(s,observation,revision);if(receipt==null||id!=null&&receipt.Id!=id)return false;
                var command=CommandHistory.Read(receipt);
                return command.Kind==kind&&command.Actor==actor&&command.Target==target;
            }
            bool Appraisal(HavenAppraisalRecord j)=>j!=null&&policy.AppraisalReportAccessV1(j)
                &&Receipt(j.StartRevision,CommandKind.StartHavenAppraisal,j.WorkerId,TestOnlyHavenAppraisalProfile.DeskId);
            bool Sale(HavenSaleRecord j)=>j!=null&&policy.SaleReportAccessV1(s,j)
                &&Receipt(j.StartRevision,CommandKind.StartHavenSale,j.Basis.SellerId,TestOnlyHavenSaleProfile.OfferVersionId);
            bool Meal(HavenMealPurchaseRecord j)=>j!=null&&policy.MealReportAccessV1(s,j)
                &&Receipt(j.Revision,CommandKind.PurchaseHavenMeal,j.Offer.CustomerId,TestOnlyHavenMealProfile.OfferVersionId);
            bool Close() {var j=s.ExpeditionEpisodeClose;return j!=null&&policy.CloseReportAccessV1(s,j)
                &&Receipt(j.CloseRevision,CommandKind.CloseExpeditionEpisode,j.CloserId,TestOnlyExpeditionBillProfile.EpisodeId,j.CommandId);}
            bool Plan(NextCharterPlanRecord j)=>j!=null&&policy.PlanReportAccessV1(s,j)
                &&Receipt(j.StartRevision,CommandKind.StartNextCharterPlan,j.WorkerId,TestOnlyNextCharterPlanProfile.VersionId);
            bool Agreement() {var j=s.NextCharterAgreement;return j!=null&&policy.AgreementReportAccessV1(s,j)
                &&Receipt(j.AcceptedRevision,CommandKind.AcceptNextCharter,j.ActorId,TestOnlyNextCharterAgreementProfile.OfferId,j.CommandId);}
            bool Charter() {var j=s.CharterAttempt;return j!=null&&Agreement()&&policy.CharterReportAccessV1(s,j)
                &&Receipt(j.Admitted.Revision,CommandKind.StartCharterAttempt,Hero,j.CharterId,j.Admitted.CommandId)
                &&j.Events.All(e=>OwnFactReceiptV1(s,observation,e.Revision)?.Id==e.CommandId)
                &&ProjectWork(s,observation).Any(w=>w.Id==j.Id&&w.ActorId==Hero);}
            bool PublicStock(string id) {
                var item=PhysicalItemV1(s,observation,id);if(item==null||!item.Available.HasValue)return false;
                return OwnedPhysicalLotUnitV1(s,observation,s.InventoryLots.SingleOrDefault(l=>l.LotId==id),s.Work.Lots.SingleOrDefault(l=>l.Id==id));
            }
            bool PublicSupplies() {
                if(!own||c.Actor!=Hero||!policy.AgreementReportAccessV1(s,null))return false;
                var roots=policy.PlanFactSupplyRootsV1();if(roots.Length!=3)return false;
                foreach(var root in roots) {
                    var family=InventoryValidation.FamilyAt(s,root,s.RuleClock).Append(root).Distinct().ToArray();
                    if(!family.All(PublicStock))return false;
                }
                // A public quantity shortage is sufficient; hidden vessel openings or other
                // readiness causes are not reconstructed from this compound native guard.
                return roots.Any(root=>RuleQuantity.Sum(InventoryValidation.FamilyAt(s,root,s.RuleClock)
                    .Select(id=>s.Work.AvailableAmount(id)))<new RuleQuantity(4));
            }
            bool PublicBooking() {
                if(!own)return false;
                var jobs=ProjectWork(s,observation).Where(j=>j.ActorId==c.Actor).Select(j=>j.Id).ToArray();
                return s.WorldTraversals.Any(t=>t.ActorId==c.Actor)
                    ||s.Work.WorkerIntervals.Any(b=>b.WorkerId==c.Actor&&jobs.Contains(b.JobId)&&b.Start<=s.RuleClock&&b.End>s.RuleClock);
            }
            if(Bound("SharedHavenAppraisal",91,"AppraisalSubjectUnsupported",CommandKind.StartHavenAppraisal)) {
                if(own)code=ExpeditionConstraintCodeV1.TargetUnavailable;return true;
            }
            if(Bound("SharedHavenAppraisal",110,"AppraisalWholeSubjectNotAtDesk",CommandKind.StartHavenAppraisal)) {
                // Known service identity alone does not publish the station's coordinates.
                return true;
            }
            if(Bound("SharedHavenAppraisal",166,"AppraisalBasisAlreadyReported",CommandKind.StartHavenAppraisal)) {
                if(own&&s.HavenAppraisals.Any(j=>j.Status==HavenAppraisalStatus.Completed&&Appraisal(j)))code=ExpeditionConstraintCodeV1.PrerequisiteRequired;return true;
            }
            if(Bound("SharedHavenSale",207,"HavenSaleAppraisedIronUnavailable",CommandKind.StartHavenSale)) {
                if(own&&c.Actor==Companion&&policy.SaleReportAccessV1(s,null)&&policy.AppraisalReportAccessV1(null)
                    &&s.HavenAppraisals.All(Appraisal)&&!s.HavenAppraisals.Any(j=>j.Status==HavenAppraisalStatus.Completed))code=ExpeditionConstraintCodeV1.PrerequisiteRequired;return true;
            }
            if(Bound("SharedHavenSale",306,"HavenSaleAlreadyPaid",CommandKind.StartHavenSale)) {
                if(own&&s.HavenSales.Any(j=>j.Status==HavenSaleStatus.Paid&&Sale(j)))code=ExpeditionConstraintCodeV1.PrerequisiteRequired;return true;
            }
            if(Bound("SharedHavenMeal",141,"HavenMealPriorPaidTenderRequired",CommandKind.PurchaseHavenMeal)) {
                if(own&&c.Actor==Companion&&policy.MealReportAccessV1(s,null)&&policy.SaleReportAccessV1(s,null)&&s.HavenSales.All(Sale))code=ExpeditionConstraintCodeV1.PrerequisiteRequired;return true;
            }
            if(Bound("SharedHavenMeal",181,"HavenMealAlreadyPurchased",CommandKind.PurchaseHavenMeal)) {
                if(own&&s.HavenMealPurchases.Any(Meal))code=ExpeditionConstraintCodeV1.PrerequisiteRequired;return true;
            }
            if(Bound("SharedExpeditionBill",120,"ExpeditionBillPaidRecordsMissing",CommandKind.StartExpeditionBill)) {
                if(own&&policy.BillReportAccessV1(s,null)&&policy.SaleReportAccessV1(s,null)&&policy.MealReportAccessV1(s,null)
                    &&s.HavenSales.All(Sale)&&s.HavenMealPurchases.All(Meal))code=ExpeditionConstraintCodeV1.PrerequisiteRequired;return true;
            }
            if(Bound("SharedExpeditionBill",154,"ExpeditionBillWorkerNotAtDesk",CommandKind.StartExpeditionBill)
                ||Bound("SharedNextCharterPlan",154,"NextCharterPlanningWorkerNotAtDesk",CommandKind.StartNextCharterPlan)
                ||Bound("SharedExpeditionBill",195,"OffCalendarActionAlreadySpent",CommandKind.StartExpeditionBill))return true;
            if(Bound("SharedExpeditionBill",197,"ExpeditionBillWorkerBusy",CommandKind.StartExpeditionBill)) {
                if(PublicBooking())code=ExpeditionConstraintCodeV1.ActorBusy;return true;
            }
            if(Bound("SharedExpeditionBill",174,"ExpeditionBillAlreadyReconciled",CommandKind.StartExpeditionBill)) {
                if(own&&s.ExpeditionBills.Any(j=>j.Report!=null&&policy.BillReportAccessV1(s,j)
                    &&Receipt(j.StartRevision,CommandKind.StartExpeditionBill,j.WorkerId,TestOnlyExpeditionBillProfile.BillVersionId)))code=ExpeditionConstraintCodeV1.PrerequisiteRequired;return true;
            }
            if(Bound("SharedExpeditionBill",163,"ExpeditionEpisodeAlreadyClosed",CommandKind.StartExpeditionBill)
                ||Bound("SharedExpeditionEpisodeClose",76,"ExpeditionEpisodeAlreadyClosed",CommandKind.CloseExpeditionEpisode)) {
                if(own&&Close())code=ExpeditionConstraintCodeV1.PrerequisiteRequired;return true;
            }
            if(Bound("SharedNextCharterPlan",105,"NextCharterPlanningCloseRequired",CommandKind.StartNextCharterPlan)) {
                if(own&&policy.PlanReportAccessV1(s,null)&&policy.CloseReportAccessV1(s)&&(s.ExpeditionEpisodeClose==null||Close()))code=ExpeditionConstraintCodeV1.PrerequisiteRequired;return true;
            }
            if(Bound("SharedNextCharterPlan",185,"NextCharterPlanningAlreadyCompleted",CommandKind.StartNextCharterPlan)) {
                if(own&&s.NextCharterPlans.Any(j=>j.Report!=null&&Plan(j)))code=ExpeditionConstraintCodeV1.PrerequisiteRequired;return true;
            }
            if(Bound("SharedNextCharterAgreement",175,"NextCharterAssentOfferOutsideWindow",CommandKind.AcceptNextCharter)) {
                if(own&&c.Actor==Hero&&policy.AgreementReportAccessV1(s,null))code=ExpeditionConstraintCodeV1.WindowUnavailable;return true;
            }
            if(Bound("SharedNextCharterAgreement",172,"NextCharterOfferAlreadyAccepted",CommandKind.AcceptNextCharter)) {
                if(own&&Agreement())code=ExpeditionConstraintCodeV1.PrerequisiteRequired;return true;
            }
            if(Bound("SharedNextCharterAgreement",142,"NextCharterAssentReadyReservesInsufficient",CommandKind.AcceptNextCharter)) {
                if(PublicSupplies())code=ExpeditionConstraintCodeV1.OwnedResourceUnavailable;return true;
            }
            if(Bound("SharedNextCharterAgreement",137,"NextCharterAssentStationaryStagingRequired",CommandKind.AcceptNextCharter)
                ||Bound("SharedCharterAttempt",159,"CharterStationaryStagingRequired",CommandKind.StartCharterAttempt)) {
                // Report booleans do not publish staging coordinates.
                return true;
            }
            if(Bound("SharedCharterAttempt",200,"CharterAcceptedAgreementRequired",CommandKind.StartCharterAttempt)) {
                if(own&&c.Actor==Hero&&policy.AgreementReportAccessV1(s,null)&&(s.NextCharterAgreement==null||Agreement()))code=ExpeditionConstraintCodeV1.PrerequisiteRequired;return true;
            }
            if(Bound("SharedCharterAttempt",202,"CharterAttemptAlreadyAdmitted",CommandKind.StartCharterAttempt)
                ||Bound("SharedCharterAttempt",222,"CharterObjectiveEnded",CommandKind.ObserveCharterApproach)
                ||Bound("SharedCharterAttempt",225,"CharterApproachAlreadyObserved",CommandKind.ObserveCharterApproach)) {
                if(own&&Charter())code=ExpeditionConstraintCodeV1.WorkStateRequired;return true;
            }
            if(Bound("SharedCharterAttempt",228,"CharterObservationRequiresStationaryArrival",CommandKind.ObserveCharterApproach)) {
                // No independent publication of the required arrival coordinates.
                return true;
            }
            return false;
        }
    }
}
#endif
