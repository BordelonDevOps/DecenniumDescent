#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    // Internal transaction evidence, never a serialized/public result or a new gameplay ledger.
    // Rich projection is a subsequent consumer; legacy wrappers only return Legacy/Status.
    internal enum SubmissionRouteV1 { Seat, Session, DefenderPresence, DefenderSanctuary, LaterAutomatic, FerryAutomatic }
    internal enum HostSubmissionFailureV1 { Authority, Operation, Payload, ReceiptConflict, Revision, Target }

    internal sealed class DefenderAdmissionAttemptV1
    {
        public Command Command { get; }
        public CommandAdmission Admission { get; }
        internal DefenderAdmissionAttemptV1(Command command,CommandAdmission admission)
        { Command=command;Admission=admission; }
    }

    internal sealed class DefenderDispatchAttemptV1
    {
        public DefenderDispatchStatus Status { get; }
        public Authority Grant { get; }
        public IReadOnlyList<DefenderAdmissionAttemptV1> Admissions { get; }
        public Command TerminalCandidate { get; }
        public Command ExecutedCommand { get; }
        public CommandResult NativeResult { get; }
        internal DefenderDispatchAttemptV1(DefenderDispatchStatus status,Authority grant,
            IEnumerable<DefenderAdmissionAttemptV1> admissions=null,Command terminalCandidate=null,
            Command executedCommand=null,CommandResult nativeResult=null)
        {
            Status=status;Grant=grant;
            Admissions=Array.AsReadOnly((admissions??Array.Empty<DefenderAdmissionAttemptV1>()).ToArray());
            TerminalCandidate=terminalCandidate;ExecutedCommand=executedCommand;NativeResult=nativeResult;
        }
    }

    internal sealed class SubmissionAttemptV1
    {
        public ExpeditionActionResult Legacy { get; }
        public CommandResult NativeResult { get; }
        public Command Command { get; }
        public Authority Grant { get; }
        public SubmissionRouteV1 Route { get; }
        public HostSubmissionFailureV1? HostFailure { get; }
        // Detached transaction snapshots stay internal. Public projections must apply
        // their own current observation authority to each fact; Grant is not that authority.
        public Snapshot Before { get; }
        public Snapshot After { get; }
        public DefenderDispatchAttemptV1 Automatic { get; }
        internal SubmissionAttemptV1(ExpeditionActionResult legacy,Snapshot before,Snapshot after,
            SubmissionRouteV1 route,Authority grant,Command command,CommandResult nativeResult=null,
            HostSubmissionFailureV1? hostFailure=null,DefenderDispatchAttemptV1 automatic=null)
        {
            Legacy=legacy;Before=before;After=after;Route=route;Grant=grant;Command=command;
            NativeResult=nativeResult;HostFailure=hostFailure;Automatic=automatic;
        }
    }
}
#endif
