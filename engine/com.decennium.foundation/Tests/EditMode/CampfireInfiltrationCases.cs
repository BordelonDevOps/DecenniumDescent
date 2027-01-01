#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private const string Infiltrator = CampfireSourceRosterContent.Thief;

        private static Command InfiltrationPlay(CampfireSourceSession session, CommandKind kind,
            Func<Command, bool> select = null)
        {
            var choice = session.Options(Infiltrator).FirstOrDefault(c => c.Kind == kind && (select == null || select(c)));
            Require(choice != null, "Missing admitted Thief command " + kind + " at revision " + session.Capture().Revision);
            var result = session.SubmitPlayer(choice);
            Require(result.Outcome == Outcome.Committed, kind + " failed with " + result.Code);
            return choice;
        }

        private static void InfiltrationEnter(CampfireSourceSession session)
        {
            InfiltrationPlay(session, CommandKind.BeginCampfireApproach);
            var entry = session.Capture();
            Require(entry.Revision == 1 && entry.RuleClock == default && entry.Encounter == null
                && entry.SourceApproach.Phase == CampfireApproachPhase.Approach
                && entry.WorldIntervals.Single(x => x.ActorId == Infiltrator).LastStart == -1
                && !session.Options(Infiltrator).Any(c => c.Kind == CommandKind.Hide || c.Kind == CommandKind.ApplyPreparedPoison),
                "Entry advanced the clock, opened combat or skipped the first scheduled Start.");
            InfiltrationPlay(session, CommandKind.AdvanceClock, c => c.X == 9 && c.Y == 5);
            var ready = session.Capture();
            Require(ready.Revision == 2 && ready.RuleClock == new RuleTime(9, 5)
                && ready.WorldIntervals.Single(x => x.ActorId == Infiltrator).LastStart == 3
                && ready.ObservationHideResults.Length == 0
                && CampfireSourceScenario.Enemies.All(id => !ObservationRules.HiddenTo(ready, id, Infiltrator))
                && session.Options(Infiltrator).Any(c => c.Kind == CommandKind.Hide),
                "The Thief did not get an ordinary Hide choice at the first Start.");
        }

        private static void CheckCampfireInfiltrationProfiles()
        {
            const uint seed = 14;
            var prior = new CampfireSourceSession(seed:seed, bastion:true);
            var fresh = new CampfireSourceSession(seed:seed, infiltration:true);
            var baseline = fresh.Save();
            var s = fresh.Capture();
            var stock = s.SourcePoison;
            Require(s.TestOnly && CampfireInfiltrationProfile.IsSelected(s) && CampfireBastionProfile.IsSelected(s)
                && CampfireScoutedProfile.Staging(s) && s.SourceApproach.Phase == CampfireApproachPhase.SecuredPreparation
                && s.RuleClock == default && s.Revision == 0 && s.Receipts.Length == 0 && s.RandomState == prior.Capture().RandomState
                && stock.Attempts.Count == 0 && !stock.SuppliesConsumed && !stock.PreparationOpen && stock.Coatings.Count == 0
                && stock.Doses.Select(d => d.RecipeId).SequenceEqual(new[]{"poison.bloodleech","poison.crippler","poison.venombite"}),
                "Starting issue changed the clock, RNG, Watch history or selected recipes.");
            for (int i = 0; i < stock.Doses.Count; i++)
            {
                var d = stock.Doses[i];
                Require(d.IsIssued && d.At == default && d.ActorId == Infiltrator && d.Revision == 0
                    && d.CreatedCommandId == "" && d.AttemptId == "" && d.KitId == "" && d.SuppliesFactId == ""
                    && d.VialId == Infiltrator + ".glass-vial." + (i + 1)
                    && s.PortableEquipment.Count(x => x.Id == d.VialId && x.OwnerId == d.ActorId) == 1
                    && CampfirePoisonProfile.ContentMass(s, d.VialId) == new RuleQuantity(1, 50),
                    "An issued dose is missing its physical vial, mass or exact provenance.");
            }
            Require(!CampfireInfiltrationProfile.IsSelected(prior.Capture()) && prior.Capture().SourcePoison.Doses.Count == 0
                && prior.Capture().SourcePoison.PreparationOpen, "Bastion was implicitly upgraded.");
            var watch = prior.Options(Infiltrator).Single(c => c.Kind == CommandKind.BeginPoisonPreparation);
            Require(!fresh.Options(Infiltrator).Any(c => c.Kind == CommandKind.BeginPoisonPreparation)
                && fresh.SubmitPlayer(watch).Outcome == Outcome.Rejected && baseline.SequenceEqual(fresh.Save()),
                "The issue admitted a second batch or rejected Watch changed state.");
            foreach (var game in new[]{prior, fresh})
            {
                var bytes = game.Save();
                var restored = CampfireSourceSession.LoadPlayerSnapshot(new SnapshotCodec().Decode(bytes));
                var replay = new CampfireSourceSession(seed:seed, saved:bytes, infiltration:game == prior, fullReplay:true);
                Require(restored.SourceSeed == seed && bytes.SequenceEqual(restored.Save()) && bytes.SequenceEqual(replay.Save())
                    && CampfireInfiltrationProfile.IsSelected(replay.Capture()) == (game == fresh),
                    "The saved content identity did not govern restore and replay.");
            }
            InfiltrationPlay(prior, CommandKind.BeginPoisonPreparation);
            InfiltrationPlay(prior, CommandKind.AdvanceClock);
            var prepared = prior.Capture();
            Require(prepared.RuleClock == new RuleTime(28800) && prepared.SourcePoison.SuppliesConsumed
                && prepared.SourcePoison.Doses.Count == 3 && prepared.SourcePoison.Doses.All(d => !d.IsIssued)
                && prior.Save().SequenceEqual(new CampfireSourceSession(seed:seed, saved:prior.Save(), infiltration:true, fullReplay:true).Save()),
                "Historical Watch timing, physical output or restore changed.");
        }

        private static void CheckCampfireInfiltrationIntegrity()
        {
            var fresh = new CampfireSourceSession(infiltration:true);
            var prior = new CampfireSourceSession(bastion:true);
            var original = fresh.Save();
            var codec = new SnapshotCodec();
            var stock = fresh.Capture().SourcePoison;
            var d = stock.Doses.First();
            Throws<ArgumentException>(() => new Simulation(CampfireSourceScenario.CreateBastionPolicy(),
                fresh.Capture(), ExecutionProfile.Laboratory));
            Throws<ArgumentException>(() => new Simulation(CampfireSourceScenario.CreateInfiltrationPolicy(),
                prior.Capture(), ExecutionProfile.Laboratory));
            // Forge a correctly framed, checksummed payload after the public encoder refuses the
            // detached record. Decode must independently enforce the same profile boundary.
            var uncheckedWriter = typeof(SnapshotCodec).GetMethod("EncodeCanonical", BindingFlags.Instance | BindingFlags.NonPublic);
            void Invalid(Snapshot detached, SourcePoisonRecord forged)
            {
                detached.SourcePoison = forged;
                Throws<ArgumentException>(() => codec.Encode(detached));
                var bytes = (byte[])uncheckedWriter.Invoke(codec, new object[]{detached});
                Throws<InvalidDataException>(() => codec.Decode(bytes));
            }
            Invalid(prior.Capture(), stock);
            Invalid(fresh.Capture(), prior.Capture().SourcePoison);
            Invalid(fresh.Capture(), stock.WithDoses(stock.Doses.Skip(1)));
            Invalid(fresh.Capture(), stock.WithDoses(stock.Doses.Reverse()));
            var fake = new SourcePreparedPoisonDose(d.Id, d.ActorId, d.RecipeId, d.VialId, CampfirePoisonProfile.KitId,
                "attempt", CampfirePoisonProfile.SuppliesFactId, "fake.award", 1, new RuleTime(28800));
            Invalid(fresh.Capture(), stock.WithDoses(stock.Doses.Select(x => x.Id == d.Id ? fake : x)));
            Throws<ArgumentException>(() => stock.WithDoses(stock.Doses.Append(d)));
            Throws<ArgumentException>(() => new SourcePreparedPoisonDose(d.Id, d.ActorId, d.RecipeId,
                stock.Doses[1].VialId, "", "", "", "", 0, default));
            Throws<ArgumentException>(() => new SourcePreparedPoisonDose(d.Id, CampfireSourceRosterContent.Paladin,
                d.RecipeId, d.VialId, "", "", "", "", 0, default));
            Throws<ArgumentException>(() => new SourcePreparedPoisonDose(d.Id, d.ActorId, d.RecipeId,
                d.VialId, "", "", "", "fake.command", 0, default));
            Throws<ArgumentException>(() => new SourcePreparedPoisonDose(d.Id, d.ActorId, d.RecipeId,
                d.VialId, "", "", "", "", 0, new RuleTime(1)));
            Require(original.SequenceEqual(fresh.Save()), "An invalid dose changed live state.");
        }

        private static void CheckCampfireInfiltrationCoating()
        {
            var fresh = new CampfireSourceSession(infiltration:true);
            InfiltrationEnter(fresh);
            var ready = fresh.Save();
            var doses = fresh.Capture().SourcePoison.Doses;
            var options = fresh.Options(Infiltrator).Where(c => c.Kind == CommandKind.ApplyPreparedPoison).ToArray();
            Require(options.Select(c => c.PoisonApply.DoseId).SequenceEqual(doses.Select(d => d.Id))
                && ready.SequenceEqual(fresh.Save()), "The exact three issued coating choices were not discoverable.");
            foreach (var d in doses)
            {
                var session = new CampfireSourceSession(saved:ready);
                var apply = InfiltrationPlay(session, CommandKind.ApplyPreparedPoison, c => c.PoisonApply.DoseId == d.Id);
                var pending = session.Capture();
                var work = pending.SourceApproach.PendingActivity;
                Require(work != null && work.BonusActionPaid && !work.ActionPaid && work.DueAt == pending.RuleClock.AddSeconds(6)
                    && pending.SourcePoison.Coatings.Count == 0 && CampfirePoisonProfile.ContentMass(pending, d.VialId) == d.MassPounds,
                    "Ordinary coating skipped its time, resource cost or completion boundary.");
                var resume = new CampfireSourceSession(saved:session.Save(), fullReplay:true);
                var cancelled = new CampfireSourceSession(saved:session.Save());
                InfiltrationPlay(cancelled, CommandKind.CancelCampfireActivity);
                var stop = cancelled.Capture();
                Require(stop.RuleClock == pending.RuleClock && stop.SourceApproach.PendingActivity == null
                    && stop.SourcePoison.Coatings.Count == 0 && CampfirePoisonProfile.ContentMass(stop, d.VialId) == d.MassPounds
                    && !cancelled.Options(Infiltrator).Any(c => c.Kind == CommandKind.ApplyPreparedPoison),
                    "Cancellation refunded the Bonus Action, consumed the dose or created a coating.");
                var tick = InfiltrationPlay(session, CommandKind.AdvanceClock);
                Require(resume.SubmitPlayer(tick).Outcome == Outcome.Committed && session.Save().SequenceEqual(resume.Save()),
                    "Pending coating restored to a different result.");
                var done = session.Capture();
                var coat = done.SourcePoison.Coatings.Single();
                var bytes = session.Save();
                Require(coat.Present && coat.DoseId == d.Id && coat.At == work.DueAt && coat.ExpiresAt == work.DueAt.AddSeconds(60)
                    && CampfirePoisonProfile.ContentMass(done, d.VialId) == default
                    && doses.Where(x => x.Id != d.Id).All(x => CampfirePoisonProfile.ContentMass(done, x.VialId) == x.MassPounds)
                    && !session.Options(Infiltrator).Any(c => c.Kind == CommandKind.ApplyPreparedPoison)
                    && session.SubmitPlayer(apply).Outcome == Outcome.Duplicate && bytes.SequenceEqual(session.Save()),
                    "Incorrect dose debit, stacking, duplicate payment or coating duration.");
                for (int i = 0; i < 10; i++) InfiltrationPlay(session, CommandKind.AdvanceClock);
                var expired = session.Capture();
                var end = expired.SourcePoison.Coatings.Single();
                Require(!end.Present && end.EndReason == SourcePoisonCoatingEndReason.Expired && end.EndedAt == coat.ExpiresAt
                    && CampfirePoisonProfile.ContentMass(expired, d.VialId) == default
                    && session.Options(Infiltrator).Where(c => c.Kind == CommandKind.ApplyPreparedPoison)
                        .Select(c => c.PoisonApply.DoseId).SequenceEqual(doses.Where(x => x.Id != d.Id).Select(x => x.Id))
                    && session.Save().SequenceEqual(new CampfireSourceSession(saved:session.Save(), fullReplay:true).Save()),
                    "Expiry replenished a consumed dose, hid the remaining two, or changed replay.");
            }
        }

        private static void CheckCampfireInfiltrationStealth()
        {
            foreach (uint seed in new uint[]{1, 9})
            {
                var game = new CampfireSourceSession(seed:seed, infiltration:true);
                var prior = new CampfireSourceSession(seed:seed, bastion:true);
                foreach (var session in new[]{game, prior})
                {
                    InfiltrationEnter(session);
                    InfiltrationPlay(session, CommandKind.Hide);
                    var pending = session.Capture();
                    var work = pending.SourceApproach.PendingActivity;
                    Require(work != null && work.ActionPaid && !work.BonusActionPaid && work.DueAt == pending.RuleClock.AddSeconds(6)
                        && pending.ObservationHideResults.Length == 0, "Hide skipped the normal Action or resolved early.");
                    InfiltrationPlay(session, CommandKind.AdvanceClock);
                    var state = session.Capture();
                    bool hidden = seed == 1;
                    Require(state.RuleClock == work.DueAt && state.ObservationHideResults.Length == 6
                        && state.ObservationHideResults.All(x => x.HiddenEstablished == hidden)
                        && CampfireSourceScenario.Enemies.All(id => ObservationRules.HiddenTo(state, id, Infiltrator) == hidden)
                        && CampfireScoutedProfile.Staging(state) && state.Encounter == null && state.SourceApproach.Initiative == null,
                        "Hide success, failure or the scouted staging boundary changed.");
                    InfiltrationPlay(session, CommandKind.BeginWorldStep, c => c.X == 0 && c.Y == 1 && c.Target == "walk");
                    for (int i = 0; i < 8 && session.Capture().WorldTraversals.Length != 0; i++)
                        InfiltrationPlay(session, CommandKind.AdvanceClock);
                    var moved = session.Capture();
                    Require(moved.WorldTraversals.Length == 0 && moved.Actors.Single(x => x.Id == Infiltrator).Y
                        == state.Actors.Single(x => x.Id == Infiltrator).Y + 1 && moved.Encounter == null
                        && !moved.SourceApproach.Awareness.Any(x => CampfireSourceScenario.Enemies.Contains(x.ObserverId))
                        && session.Save().SequenceEqual(new CampfireSourceSession(seed:seed, saved:session.Save(), fullReplay:true).Save()),
                        "A legal approach step exposed the party or changed replay.");
                }
                Require(game.Capture().RandomState == prior.Capture().RandomState,
                    "Issuing the loadout changed the Hide or approach random stream.");
            }
        }

        private static void CheckCampfireInfiltrationDeclaration()
        {
            // Repeat the established west-flank route. Seed 53 fails Hide and
            // naturally reaches an initiative tie, before any attack can resolve.
            const uint seed = 53;
            var game = new CampfireSourceSession(seed:seed, infiltration:true);
            InfiltrationEnter(game);
            InfiltrationPlay(game, CommandKind.Hide);
            InfiltrationPlay(game, CommandKind.AdvanceClock);
            var observer = CampfireSourceScenario.Enemies[2];
            foreach (char direction in "NWWWNNNNNNEEEES")
            {
                int dx = direction == 'E' ? 1 : direction == 'W' ? -1 : 0;
                int dy = direction == 'N' ? 1 : direction == 'S' ? -1 : 0;
                InfiltrationPlay(game, CommandKind.BeginWorldStep, c => c.X == dx && c.Y == dy && c.Target == "walk");
                for (int i = 0; i < 8 && game.Capture().WorldTraversals.Length != 0; i++)
                    InfiltrationPlay(game, CommandKind.AdvanceClock);
                var step = game.Capture();
                Require(step.WorldTraversals.Length == 0 && CampfireScoutedProfile.Staging(step)
                    && !ObservationRules.HiddenTo(step, observer, Infiltrator)
                    && !ObservationRules.CanSee(step, observer, Infiltrator),
                    "Staging granted Hide after failure or exposed the Thief before the declared attack.");
            }
            InfiltrationPlay(game, CommandKind.DeclareCampfireOpening, c =>
                c.CampfireOpening.Intent.Kind == CommandKind.AttackMeleeWeapon && c.CampfireOpening.Intent.Target == observer);
            var opening = game.Capture();
            Require(!CampfireScoutedProfile.Staging(opening) && ObservationRules.CanSee(opening, observer, Infiltrator)
                && opening.SourceApproach.Phase == CampfireApproachPhase.InitiativeChoice
                && opening.SourceApproach.SurprisedActors.Count == 6 && opening.MeleeAttacks.Length == 0
                && game.Save().SequenceEqual(new CampfireSourceSession(seed:seed, saved:game.Save(), fullReplay:true).Save()),
                "Declaration did not restore real visibility, surprise, choice and replay.");
        }
    }
}
#endif
