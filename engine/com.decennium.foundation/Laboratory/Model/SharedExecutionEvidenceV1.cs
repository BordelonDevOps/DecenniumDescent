#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        // Keep the existing native payment and its guards at their original site.
        // Shared/mirrored ledger setters deliberately do not emit payment events.
        private static WorldIntervalRecord PayActionWithEvidenceV1(Snapshot state,WorldIntervalRecord interval)
        {
            var paid=interval.PayAction();
            NativeExecutionCaptureV1.Record(state,interval.ActorId,NativeExecutionEventKindV1.Action,new RuleQuantity(1));
            return paid;
        }
    }
}
#endif
