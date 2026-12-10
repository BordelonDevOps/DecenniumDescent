#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void CalendarCapacityReady(Simulation simulation, Authority authority)
        {
            var state = simulation.Capture();
            string actor = state.Encounter.CurrentActor;
            if (ActorLifeRules.CanAct(state, actor)
                && !TestOnlyClubAttackPolicy.ConditionsFor(state, actor).View().Unaware
                && !state.Stances.Any(x => x.TurnOrdinal == state.Encounter.TurnOrdinal && EncounterHistory.InCurrent(state, x.Revision)))
            {
                var result = simulation.Execute(authority, Tac(simulation, CommandKind.SelectCombatStance, stance: (int)CombatStance.Aggressive));
                Require(result.Outcome == Outcome.Committed, "Capacity witness stance rejected: " + result.Code);
            }
        }

        private static void CalendarCapacityReach(Simulation simulation, Authority authority, int starts)
        {
            while (simulation.Capture().Encounter.StartRevisions.Count < starts)
            {
                CalendarCapacityReady(simulation, authority);
                var result = simulation.Execute(authority, Tac(simulation, CommandKind.EndRegularTurn));
                Require(result.Outcome == Outcome.Committed, "Supported calendar continuation rejected: " + result.Code);
            }
            CalendarCapacityReady(simulation, authority);
        }

        private static void CalendarCapacityRead(Simulation simulation, Authority authority, Command command, bool allowed)
        {
            var bytes = Bytes(simulation);
            var query = simulation.QueryCommand(authority, command);
            var assessment = simulation.AssessCommandFactsV1(authority, command, simulation.Capture().Revision);
            Require(query.Supported && query.Admissible == allowed && assessment.Supported && assessment.Admissible == allowed
                && assessment.ProhibitedCallAttempts.All(x => x == 0) && bytes.SequenceEqual(Bytes(simulation)),
                "Calendar query/assessment disagreed or mutated state: " + query.Code + "/" + assessment.Constraint?.NativeCode);
            if (!allowed)
                Require(query.Code == "EncounterHistoryCapacityReached" && assessment.Constraint?.NativeCode == query.Code,
                    "Calendar capacity did not expose the existing exact native constraint.");
        }

        private static Simulation CalendarCapacityRestore(Simulation simulation, TestOnlySharedWorldPolicy policy)
        {
            var bytes = Bytes(simulation);
            var restored = new Simulation(policy, new SnapshotCodec().Decode(bytes), ExecutionProfile.Laboratory);
            Require(bytes.SequenceEqual(Bytes(restored)), "Supported older calendar save changed on strict restore.");
            return restored;
        }

        private static void AddSharedCalendarCapacityCases(Dictionary<string, Action> cases, string directory)
        {
            cases.Add("shared_calendar_127_to_128_then_clean_capacity_refusal_and_restore", () =>
            {
                var policy = ConnectedPolicy(); var host = TestOnlySharedWorldPolicy.Host(); var simulation = ConnectedArena(policy);
                CalendarCapacityReach(simulation, host, 127);
                var before = simulation.Capture(); var last = Tac(simulation, CommandKind.EndRegularTurn);
                CalendarCapacityRead(simulation, host, last, true);
                var restored = CalendarCapacityRestore(simulation, policy);
                foreach (var run in new[] { simulation, restored })
                {
                    Require(run.Execute(host, last).Outcome == Outcome.Committed, "The 128th recorded start was refused.");
                    Require(run.Capture().Encounter.StartRevisions.Count == 128
                        && run.Capture().Encounter.StartRevisions.Take(127).SequenceEqual(before.Encounter.StartRevisions),
                        "The last supported continuation removed or rewrote history.");
                    var committed = Bytes(run);
                    Require(run.Execute(host, last).Outcome == Outcome.Duplicate && committed.SequenceEqual(Bytes(run)),
                        "Exact retry attempted another calendar append.");
                    var revoked = new Authority(host.Principal, new[] { "not-current-actor" }, true, true);
                    RejectUnchanged(run, revoked, last, "NotAuthorized");
                    CalendarCapacityReady(run, host);
                    var denied = Tac(run, CommandKind.EndRegularTurn);
                    CalendarCapacityRead(run, host, denied, false);
                    RejectUnchanged(run, host, denied, "EncounterHistoryCapacityReached");
                    RejectUnchanged(run, host, denied, "EncounterHistoryCapacityReached");
                    RejectUnchanged(run, revoked, denied, "NotAuthorized");
                }
                Require(Bytes(simulation).SequenceEqual(Bytes(restored)), "Boundary restore/replay diverged.");
                File.WriteAllBytes(Path.Combine(directory, "shared-calendar-capacity-128.ddsave"), Bytes(simulation));
                var afterRestore = CalendarCapacityRestore(simulation, policy);
                CalendarCapacityRead(afterRestore, host, Tac(afterRestore, CommandKind.EndRegularTurn), false);
                RejectUnchanged(afterRestore, host, Tac(afterRestore, CommandKind.EndRegularTurn), "EncounterHistoryCapacityReached");
            });

            cases.Add("shared_calendar_capacity_resolved_legacy_exit_refuses_before_append", () =>
            {
                var policy = ConnectedPolicy(1); var host = TestOnlySharedWorldPolicy.Host(); var simulation = ConnectedArena(policy);
                DefeatConnectedEnemy(simulation);
                Require(simulation.Capture().Lives.Single(x => x.ActorId == AdditionalTacticalActor.Id).Dead,
                    "Exit witness did not genuinely resolve the conflict.");
                CalendarCapacityReach(simulation, host, 127);
                var exitBeforeCapacity = CalendarCapacityRestore(simulation, policy);
                var allowedExit = Tac(exitBeforeCapacity, CommandKind.EndFixedEncounter);
                CalendarCapacityRead(exitBeforeCapacity, host, allowedExit, true);
                Require(exitBeforeCapacity.Execute(host, allowedExit).Outcome == Outcome.Committed
                    && !exitBeforeCapacity.Capture().InventoryCombat && exitBeforeCapacity.Capture().Encounter.StartRevisions.Count == 128,
                    "Legacy exit lost its existing final observation or was refused one start too early.");
                CalendarCapacityRestore(exitBeforeCapacity, policy);
                CalendarCapacityReach(simulation, host, 128);
                var deniedExit = Tac(simulation, CommandKind.EndFixedEncounter);
                CalendarCapacityRead(simulation, host, deniedExit, false);
                RejectUnchanged(simulation, host, deniedExit, "EncounterHistoryCapacityReached");
                CalendarCapacityRestore(simulation, policy);
            });

            cases.Add("shared_calendar_capacity_resolved_later_exit_preserves_no_append", () =>
            {
                var policy = LaterPolicy(); var host = LaterHost(); var simulation = LaterPrepared(policy);
                EnterLater(simulation);
                // The actual earlier expedition, approach and ordinary attacks remain in history.
                // Delay closure after the real defender death; do not manufacture start receipts.
                for (int turns = 0; !simulation.Capture().Lives.Single(x => x.ActorId == LaterDefender).Dead; turns++)
                {
                    Require(turns < 38, "Native later defender was not resolved within the existing finite witness.");
                    CalendarCapacityReady(simulation, host);
                    if (simulation.Capture().Encounter.CurrentActor == PlanHero)
                        LaterCommit(simulation, Tac(simulation, CommandKind.AttackClub, LaterDefender, weapon: TestOnlyClubAttackPolicy.ActorClub));
                    if (!simulation.Capture().Lives.Single(x => x.ActorId == LaterDefender).Dead)
                        LaterCommit(simulation, Tac(simulation, CommandKind.EndRegularTurn));
                }
                CalendarCapacityReach(simulation, host, 128);
                var before = simulation.Capture(); var exit = Tac(simulation, CommandKind.EndFixedEncounter);
                CalendarCapacityRead(simulation, host, exit, true);
                var restored = CalendarCapacityRestore(simulation, policy);
                foreach (var run in new[] { simulation, restored })
                {
                    Require(run.Execute(host, exit).Outcome == Outcome.Committed, "Supported no-append exit was blocked at capacity.");
                    var after = run.Capture(); var closed = after.ClosedEncounters.Single(x => x.Encounter.Id == before.Encounter.Id);
                    Require(!after.InventoryCombat && after.Encounter == null && closed.Encounter.StartRevisions.Count == 128
                        && closed.Encounter.StartRevisions.SequenceEqual(before.Encounter.StartRevisions),
                        "Later exit appended, discarded or changed the genuine retained starts.");
                    var bytes = Bytes(run);
                    Require(run.Execute(host, exit).Outcome == Outcome.Duplicate && bytes.SequenceEqual(Bytes(run)), "Exit retry changed the archive.");
                    CalendarCapacityRestore(run, policy);
                }
                Require(Bytes(simulation).SequenceEqual(Bytes(restored)), "No-append exit diverged after restoration.");
                File.WriteAllBytes(Path.Combine(directory, "shared-calendar-capacity-closed.ddsave"), Bytes(simulation));
            });
        }
    }
}
#endif
