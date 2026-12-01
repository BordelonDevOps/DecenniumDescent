#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        internal bool CloseReportAccessV1(Snapshot s,ExpeditionEpisodeCloseRecord report=null)
        {
            if(expeditionCloseProfile==null||expeditionBillProfile==null||s.SchemaVersion<Snapshot.ExpeditionEpisodeCloseSchema
                ||!expeditionCloseProfile.MandateAuthorized||!expeditionCloseProfile.EvidenceAccessible)return false;
            var charter=s.ExpeditionBillCharter;
            if(charter==null||charter.EpisodeId!=TestOnlyExpeditionBillProfile.EpisodeId||charter.BindingKey!=expeditionBillProfile.Charter.BindingKey)return false;
            return report==null||report.EpisodeId==charter.EpisodeId&&report.CharterVersionId==charter.VersionId
                &&report.CloserId==TestOnlyExpeditionCloseProfile.LeaderId&&report.MandateId==TestOnlyExpeditionCloseProfile.MandateId
                &&report.EvidenceAuthorityId==TestOnlyExpeditionCloseProfile.EvidenceId;
        }
    }
}
#endif
