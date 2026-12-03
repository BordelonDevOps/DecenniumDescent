using System;
using System.Linq;

namespace Decennium.Foundation
{
    public enum NativeReadOperationV1
    {
        OwnerReentry, RandomDraw, SnapshotValidation, PolicyValidation, Resolver,
        HistoryReplay, ConditionLifecycle, DeadlineAdvancement, ResourceReservation
    }

    /// <summary>Synchronous per-call instrumentation. It cannot grant read authority and
    /// contains no gameplay failure or last-result state.</summary>
    public sealed class NativeReadInspectionV1 : IDisposable
    {
        internal const int OperationCount = 9;
        [ThreadStatic] private static NativeReadInspectionV1 current;
        private readonly NativeReadInspectionV1 previous;
        private readonly int[] attempts = new int[OperationCount];
        private bool disposed;
        private NativeReadInspectionV1()
        {
            previous = current; current = this;
#if DECENNIUM_TEST_ONLY && HEADLESS_TESTS
            NativeReadAuditV1.Opened();
#endif
        }
        internal static NativeReadInspectionV1 Enter() => new NativeReadInspectionV1();
        internal static bool IsInspecting => current != null;
        internal int[] Attempts() => (int[])attempts.Clone();
        internal bool HasViolation => attempts.Any(x => x != 0);
        public static void RequireExecution(NativeReadOperationV1 operation)
        {
#if DECENNIUM_TEST_ONLY && HEADLESS_TESTS
            NativeReadAuditV1.Attempt(operation, current != null);
#endif
            if (current == null) return;
            for (var scope = current; scope != null; scope = scope.previous) scope.attempts[(int)operation]++;
            throw new InvalidOperationException("An execution-only operation was attempted during a V1 read.");
        }
        public void Dispose()
        {
            if (disposed) return;
            if (!ReferenceEquals(current, this)) throw new InvalidOperationException("Read inspections must unwind in nesting order.");
            disposed = true; current = previous;
        }
    }

#if DECENNIUM_TEST_ONLY && HEADLESS_TESTS
    // Qualification observer, separate from enforcement. It does not authorize reads,
    // alter return values, persist state, or replace the owning inspection. An outer
    // observer also records prohibited work before/after the inner inspection, so
    // swallowed errors and misplaced scope boundaries cannot manufacture a zero count.
    internal sealed class NativeReadAuditV1 : IDisposable
    {
        [ThreadStatic] private static NativeReadAuditV1 current;
        private readonly NativeReadAuditV1 previous;
        private readonly long[] attempts = new long[NativeReadInspectionV1.OperationCount];
        private bool disposed;
        internal long ScopeEntries { get; private set; }
        private NativeReadAuditV1() { previous = current; current = this; }
        internal static NativeReadAuditV1 Begin() => new NativeReadAuditV1();
        internal long[] Attempts() => (long[])attempts.Clone();
        internal static void Opened()
        { for (var audit = current; audit != null; audit = audit.previous) audit.ScopeEntries++; }
        internal static void Attempt(NativeReadOperationV1 operation, bool insideInspection)
        {
            // Ordinary entry/capture before the owning read starts is permitted. Reentry
            // inside its inspection is forbidden and remains counted by both mechanisms.
            if (!insideInspection && operation == NativeReadOperationV1.OwnerReentry) return;
            for (var audit = current; audit != null; audit = audit.previous) audit.attempts[(int)operation]++;
        }
        public void Dispose()
        {
            if (disposed) return;
            if (!ReferenceEquals(current, this)) throw new InvalidOperationException("Read audits must unwind in nesting order.");
            disposed = true; current = previous;
        }
    }
#endif
}
