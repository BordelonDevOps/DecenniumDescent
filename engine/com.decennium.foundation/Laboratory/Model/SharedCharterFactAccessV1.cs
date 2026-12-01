#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        internal string[] PlanFactSupplyRootsV1()
            =>nextCharterPlanProfile==null?System.Array.Empty<string>()
                :new[]{nextCharterPlanProfile.Terms.RationRoot,nextCharterPlanProfile.Terms.WaterRoot,nextCharterPlanProfile.Terms.ReserveWaterRoot};

        internal bool PlanReportAccessV1(Snapshot s,NextCharterPlanRecord job)
        {
            if(nextCharterPlanProfile==null||!nextCharterPlanProfile.MandateAuthorized||!nextCharterPlanProfile.EvidenceAccessible)return false;
            var terms=nextCharterPlanProfile.Terms;
            if(!terms.DistinctWaterSources)return false;
            if(job==null)return true;
            var close=s.ExpeditionEpisodeClose;
            if(!terms.DistinctWaterSources||close==null||close.EpisodeId!=terms.EpisodeId||close.CharterVersionId!=terms.CharterVersionId
                ||!close.Members.Any(x=>x.ActorId==terms.PassageWitnessId))return false;
            // The native null-previous branch replays traversal history. A retained record never does.
            return job==null||NextCharterPlanBasisFailure(s,job,out _) == null;
        }

        internal bool AgreementReportAccessV1(Snapshot s,NextCharterAgreementRecord agreement)
        {
            if(nextCharterAgreementProfile==null||nextCharterAgreementTerms==null||NextCharterAgreementAuthorityFailure()!=null)return false;
            if(agreement==null)return true;
            var plan=s.NextCharterPlans.SingleOrDefault(x=>x.Id==agreement.PlanId);var close=s.ExpeditionEpisodeClose;
            return agreement.Terms.BindingKey==nextCharterAgreementTerms.BindingKey&&plan?.Report!=null&&close!=null
                &&close.CloseRevision==agreement.PriorCloseRevision&&plan.PriorCloseRevision==close.CloseRevision
                &&plan.Report.Revision==agreement.PlanReportRevision&&plan.Terms.BindingKey==agreement.Terms.PlanTerms.BindingKey
                &&plan.Report.At<=agreement.AcceptedAt;
        }

        internal bool CharterReportAccessV1(Snapshot s,CharterAttemptRecord attempt)
        {
            if(charterAttemptProfile==null||charterAttemptAuthority==null||!AgreementReportAccessV1(s,null))return false;
            if(attempt==null)return true;
            var agreement=s.NextCharterAgreement;
            // Historical report authority does not re-run today's departure, expiry, fatigue or route checks.
            return agreement!=null&&AgreementReportAccessV1(s,agreement)&&attempt.Authority.BindingKey==charterAttemptAuthority.BindingKey
                &&attempt.Authority.Matches(agreement.Terms)&&attempt.CharterId==agreement.Terms.CharterId
                &&attempt.AgreementRevision==agreement.AcceptedRevision&&attempt.PlanId==agreement.PlanId
                &&attempt.CloseRevision==agreement.PriorCloseRevision;
        }
    }
}
#endif
