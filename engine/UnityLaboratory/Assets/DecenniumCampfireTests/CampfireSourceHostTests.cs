#if DECENNIUM_TEST_ONLY && UNITY_EDITOR
using System;
using System.Linq;
using NUnit.Framework;

namespace Decennium.Foundation.Laboratory.Tests
{
    /// <summary>A focused Unity host integration check, not the native qualification suite.</summary>
    public sealed class CampfireSourceHostTests
    {
        [Test]
        public void SourceHostRunsAndRestoresUnderUnity()
        {
            var session = new CampfireSourceSession(seed: 1);
            var initial = session.Capture();
            Assert.That(initial.WireSchemaVersion, Is.EqualTo(128), "The visible host uses accepted source128.");
            Assert.That(initial.Characters.Length, Is.EqualTo(4));
            Assert.That(initial.Creatures.Length, Is.EqualTo(6));
            Assert.That(initial.Actors.Select(actor => actor.Id),
                Is.EquivalentTo(CampfireSourceScenario.Party.Concat(CampfireSourceScenario.Enemies)));
            Assert.That(initial.MercyPending, Is.Not.Null, "Native entry creates the actual Paladin start choice.");

            byte[] beforeReads = session.Save();
            foreach (string actor in CampfireSourceScenario.Party)
                session.Options(actor);
            var options = session.Options(CampfireSourceScenario.Party[0]);
            var mercy = options.FirstOrDefault(command => command.Kind == CommandKind.SelectMercyBeneficiaries);
            Assert.That(mercy, Is.Not.Null, "The public host exposes an admitted actual choice.");
            Assert.That(session.Save(), Is.EqualTo(beforeReads), "Reading options preserves all state, history and RNG bytes.");

            var committed = session.SubmitPlayer(mercy);
            Assert.That(committed.Outcome, Is.EqualTo(Outcome.Committed), committed.Code);
            var after = session.Capture();
            Assert.That(after.Revision, Is.EqualTo(initial.Revision + 1));
            Assert.That(after.MercyPending, Is.Null);
            Assert.That(after.RandomState, Is.EqualTo(initial.RandomState), "A beneficiary choice consumes no random draw.");

            byte[] saved = session.Save();
            var restored = new CampfireSourceSession(saved: saved);
            Assert.That(restored.Save(), Is.EqualTo(saved), "The public host restores the exact supported snapshot bytes.");
            Assert.That(restored.Capture().Revision, Is.EqualTo(after.Revision));
            Assert.That(restored.Options(CampfireSourceScenario.Party[0])
                .Any(command => command.Kind == CommandKind.SelectCombatStance), Is.True,
                "The restored host offers the next real native action.");
            Assert.That(restored.Save(), Is.EqualTo(saved), "The restored owning query remains pure.");
        }

        [Test]
        public void DownedDisplayClassifierDoesNotInventTerminalLifeState()
        {
            // Deliberately detached presentation inputs, not a native snapshot, saved
            // campaign, admissible damage event or claim of a genuine all-down fight.
            ActorLifeRecord Life(string actor, long hp, bool dead = false, bool stable = false)
                => new ActorLifeRecord(actor, 10, hp, 0, Array.Empty<int>(), stable, dead,
                    true, 0, dead ? 3 : 0, null, 0, hp == 0, Array.Empty<string>());
            var standingParty = new[] { Life("display.party", 10) };
            var standingEnemies = new[] { Life("display.enemy", 10) };
            var dyingParty = new[] { Life("display.party", 0) };
            var stableEnemies = new[] { Life("display.enemy", 0, stable: true) };
            Assert.That(CampfireSourceSession.DescribeBattleState(dyingParty, standingEnemies),
                Is.EqualTo("Party downed · encounter active"));
            Assert.That(CampfireSourceSession.DescribeBattleState(standingParty, stableEnemies),
                Is.EqualTo("Enemies downed · encounter active"));
            Assert.That(CampfireSourceSession.DescribeBattleState(dyingParty, stableEnemies),
                Is.EqualTo("Both sides downed · encounter active"));
            Assert.That(CampfireSourceSession.DescribeBattleState(
                new[] { Life("display.party.one", 0, dead: true), Life("display.party.two", 0) }, standingEnemies),
                Is.EqualTo("Party downed · encounter active"), "A dead ally does not turn a living downed ally into a terminal result.");
            Assert.That(CampfireSourceSession.DescribeBattleState(standingParty,
                new[] { Life("display.enemy", 0, dead: true) }), Is.EqualTo("All enemies dead · encounter active"));
            Assert.That(CampfireSourceSession.DescribeBattleState(
                new[] { Life("display.party", 0, dead: true) }, standingEnemies), Is.EqualTo("Party dead · encounter active"));
            Assert.That(CampfireSourceSession.DescribeBattleState(
                new[] { Life("display.party", 0, dead: true) },
                new[] { Life("display.enemy", 0, dead: true) }), Is.EqualTo("Both sides dead · encounter active"));
            Assert.That(CampfireSourceSession.DescribeBattleState(standingParty, standingEnemies),
                Is.EqualTo("In progress"));
        }

        [Test]
        public void LivingZeroHpActorContinuesNativeTurnsAndRestores()
        {
            var session = new CampfireSourceSession(seed: 1);
            Snapshot checkpoint = null;
            // Genuine fixed-seed encounter: party chooses to wait, enemies use their
            // actual admitted attacks. No HP, death flags, clock or history is arranged.
            for (int transition = 0; transition < 60; transition++) {
                var current = session.Capture();
                var party = current.Lives.Where(x => CampfireSourceScenario.Party.Contains(x.ActorId)).ToArray();
                if (party.Any(x => x.Hp == 0 && !x.Dead)) {
                    checkpoint = current;
                    break;
                }

                var enemy = session.StepEnemy();
                if (enemy != null) {
                    Assert.That(enemy.Outcome, Is.EqualTo(Outcome.Committed), enemy.Code
                        + " at revision " + current.Revision + ", current actor " + current.Encounter.CurrentActor);
                    continue;
                }

                Command choice = null;
                foreach (string actor in CampfireSourceScenario.Party) {
                    var options = session.Options(actor);
                    choice = options.FirstOrDefault(x => x.Kind == CommandKind.SelectMercyBeneficiaries
                            && x.MercySelection.BeneficiaryIds.Count == 0)
                        ?? options.FirstOrDefault(x => (x.Kind == CommandKind.RespondOpportunityAttack
                            || x.Kind == CommandKind.RespondPress) && !x.Combat.Choice)
                        ?? options.FirstOrDefault(x => x.Kind == CommandKind.EndRegularTurn)
                        ?? options.FirstOrDefault(x => x.Kind == CommandKind.SelectCombatStance
                            && x.Combat.Stance == (int)CombatStance.Aggressive);
                    if (choice != null) break;
                }
                Assert.That(choice, Is.Not.Null, "The genuine waiting route must retain a native choice; current actor: "
                    + current.Encounter.CurrentActor + ", revision: " + current.Revision);
                var result = session.SubmitPlayer(choice);
                Assert.That(result.Outcome, Is.EqualTo(Outcome.Committed), result.Code);
            }

            Assert.That(checkpoint, Is.Not.Null, "The bounded fixed route must reach an actual living zero-HP actor.");
            Assert.That(CampfireSourceScenario.Enemies.Contains(checkpoint.Encounter.CurrentActor), Is.True,
                "The last native enemy attack supplies this continuation checkpoint.");
            Assert.That(session.BattleOutcome, Is.EqualTo("In progress"), "One living downed actor is not terminal defeat.");
            byte[] before = session.Save();
            var restored = new CampfireSourceSession(saved: before);
            Assert.That(restored.Save(), Is.EqualTo(before), "The genuine first-downed checkpoint restores exactly.");
            Assert.That(restored.BattleOutcome, Is.EqualTo("In progress"));

            var continued = session.StepEnemy();
            var replayed = restored.StepEnemy();
            Assert.That(continued, Is.Not.Null, "The host must preserve native continuation with a living downed actor.");
            Assert.That(replayed, Is.Not.Null);
            Assert.That(continued.Outcome, Is.EqualTo(Outcome.Committed), continued.Code);
            Assert.That(replayed.Outcome, Is.EqualTo(Outcome.Committed), replayed.Code);
            Assert.That(session.Capture().Revision, Is.GreaterThan(checkpoint.Revision));
            Assert.That(session.Capture().RuleClock > checkpoint.RuleClock, Is.True,
                "The actual end/start path advances the calendar needed by living dying/stable actors.");
            Assert.That(restored.Save(), Is.EqualTo(session.Save()), "Restored continuation retains exact native history and RNG.");
        }
    }
}
#endif
