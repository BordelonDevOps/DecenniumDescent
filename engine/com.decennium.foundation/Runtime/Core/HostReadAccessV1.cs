#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Decennium.Foundation.LabModel")]

namespace Decennium.Foundation
{
    public sealed partial class Simulation
    {
        // Trusted host projection only. Neither this entry point nor its owning read context
        // is available through the player-facing session or a production assembly.
        internal bool TryReadCurrentV1<T>(Func<Snapshot, NativeReadContextV1,
            Func<Authority, Command, NativeCommandAssessmentV1>, T> project, out T result)
        {
            RequireOwnerEntryV1();
            result = default;
            if (project == null) return false;
            using var inspection = NativeReadInspectionV1.Enter();
            bool active = true;
            try {
                var captured = state.Copy();
                var context = CurrentReadContextV1(captured);
                if (context == null) return false;
                NativeCommandAssessmentV1 Assess(Authority authority, Command command)
                {
                    if (!active || !context.IsBoundTo(captured))
                        throw new InvalidOperationException("The owning host read has ended.");
                    return AssessCurrentCommandFactsV1(authority, command, captured.Revision, captured, context, inspection);
                }
                var proposed = project(captured, context, Assess);
                if (inspection.HasViolation || !context.IsBoundTo(captured)) return false;
                result = proposed;
                return true;
            }
            catch (Exception) { return false; }
            finally { active = false; }
        }
    }
}
#endif
