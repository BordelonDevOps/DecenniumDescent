#if DECENNIUM_TEST_ONLY && UNITY_EDITOR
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
    }
}
#endif
