#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Linq;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private const string ShadeActor = CampfireSourceRosterContent.Thief;

        private static void ShadeWalk(TestOnlySharedWorldPolicy policy, Simulation sim, string actor, string route)
        {
            foreach (char d in route) {
                int x = d == 'E' ? 1 : d == 'W' ? -1 : 0;
                int y = d == 'N' ? 1 : d == 'S' ? -1 : 0;
                EntryCommit(sim, WardOption(policy, sim, actor, CommandKind.BeginWorldStep,
                    c => c.Target == "walk" && c.X == x && c.Y == y));
                while (sim.Capture().WorldTraversals.Length > 0)
                    EntryCommit(sim, WardOption(policy, sim, actor, CommandKind.AdvanceClock));
            }
        }

        private static void CheckCampfireShadeNative()
        {
            const string thief = ShadeActor, soldier = CampfireSourceRosterContent.Soldier;
            var enemies = CampfireSourceScenario.Enemies;
            // The same two native Hide fixtures used for the independent strike.
            // Both offer the same plan, including when its private check fails.
            foreach (uint seed in new uint[] { 14, 9 }) {
                var old = new CampfireSourceSession(seed:seed, sentinel:true);
                var oldBytes = old.Save();
                var prior = new CampfireSourceSession(seed:seed, saved:oldBytes, shade:true, fullReplay:true);
                var policy = CampfireSourceScenario.CreateShadePolicy(seed);
                var sim = new Simulation(policy, policy.Initial(), ExecutionProfile.Laboratory, CommandVerification.VerifiedPrefix);
                var initial = sim.Capture();
                Require(initial.TestOnly && CampfireShadeProfile.IsSelected(initial) && CampfireSentinelProfile.IsSelected(initial)
                    && !CampfireShadeProfile.IsSelected(prior.Capture()) && CampfireSentinelProfile.IsSelected(prior.Capture())
                    && oldBytes.SequenceEqual(prior.Save()) && !oldBytes.SequenceEqual(Bytes(sim))
                    && Bytes(sim).SequenceEqual(new CampfireSourceSession(seed:seed, shade:true).Save()),
                    "Shade and Sentinel failed to retain distinct source identities.");
                EntryBegin(policy, sim, thief);
                void Use(string who, CommandKind kind, Func<Command, bool> predicate = null)
                    => EntryCommit(sim, WardOption(policy, sim, who, kind, predicate));
                Use(thief, CommandKind.AdvanceClock);
                Use(thief, CommandKind.Hide);
                Use(thief, CommandKind.AdvanceClock);
                ShadeWalk(policy, sim, thief, "NWWWNNNNNNEEEES");
                ShadeWalk(policy, sim, soldier, "EEEEEENNN");
                Use(thief, CommandKind.PrepareBackstab, c => c.Target == enemies[2]
                    && c.CampfireOpening.Intent.Combat.WeaponAbility == CharacterAbility.Dexterity
                    && c.CampfireOpening.Intent.Combat.Knockout == AttackKnockoutMode.OrdinaryOutcome
                    && c.CampfireOpening.Intent.Combat.PressInstruction == PressHitInstruction.KeepExisting);
                Use(soldier, CommandKind.DeclareCampfireOpening, c => c.Target == enemies[0]
                    && c.CampfireOpening.Intent.Kind == CommandKind.AttackRepeatingCrossbow);
                if (seed == 14) {
                    Use(soldier, CommandKind.SelectCombatStance, c => c.Combat.Stance == (int)CombatStance.Guarded);
                    Use(soldier, CommandKind.AttackRepeatingCrossbow);
                    Use(soldier, CommandKind.EndRegularTurn);
                }
                Use(thief, CommandKind.SelectCombatStance, c => c.Combat.Stance == (int)CombatStance.Guarded);
                var before = sim.Capture();
                var bytes = Bytes(sim);
                var restored = CampfireSourceSession.LoadPlayerSnapshot(before);
                var menu = restored.Options(thief);
                var pick = CampfirePartyGuide.CombatAction(before, thief, menu);
                Require(CampfireCoordination.IsPlannedStrike(before, pick)
                    && CampfirePartyGuide.CombatAction(before, thief, menu.Reverse().ToArray()) == pick
                    && restored.PreviewAttack(pick)?.Exact == false && restored.Save().SequenceEqual(bytes)
                    && bytes.SequenceEqual(new SnapshotCodec().Encode(before)),
                    "The prepared strike was replaced, exposed the check, or mutated a read.");
                EntryCommit(sim, pick);
                var after = sim.Capture();
                var attack = after.MeleeAttacks.Single(x => x.AttackerId == thief);
                Require((attack.Attack.Second != 0) == (seed == 14)
                    && SourceMeleeClassRules.ResolvedBackstab(before, after) == (seed == 14 && attack.Attack.Hit)
                    && CampfireCoordination.BackstabPlan(after) == null
                    && CampfirePartyGuide.CombatAction(after, thief, menu) == null
                    && restored.SubmitPlayer(pick).Outcome == Outcome.Committed && restored.Save().SequenceEqual(Bytes(sim)),
                    "Backstab entitlement, target, stale choices or restored action diverged.");
                WardReplay(sim, seed);
            }
        }

        private static void CheckCampfireShadeControls()
        {
            const string thief = ShadeActor;
            const uint seed = 1;
            var policy = CampfireSourceScenario.CreateShadePolicy(seed);
            var sim = new Simulation(policy, policy.Initial(), ExecutionProfile.Laboratory, CommandVerification.VerifiedPrefix);
            Command Find(CommandKind kind, Func<Command, bool> predicate = null)
                => WardOption(policy, sim, thief, kind, predicate);
            EntryCommit(sim, Find(CommandKind.BeginPoisonPreparation));
            Require(sim.Capture().SourcePoison.Doses.Count == 0, "Watch issued premature doses.");
            EntryCommit(sim, Find(CommandKind.AdvanceClock));
            var doses = sim.Capture().SourcePoison.Doses;
            Require(doses.Count == 3 && doses.Select(d => d.RecipeId).Distinct().Count() == 3,
                "Watch did not prepare three distinct doses.");
            EntryBegin(policy, sim, thief);
            var origin = sim.Capture().Actors.Single(a => a.Id == thief);
            ShadeWalk(policy, sim, thief, new string('E', 9 - origin.X) + new string('N', 7 - origin.Y));
            EntryCommit(sim, Find(CommandKind.DeclareCampfireOpening,
                c => c.CampfireOpening.Intent.Kind == CommandKind.AttackMeleeWeapon && c.CampfireOpening.Intent.Target == ""));
            WardUntil(policy, sim, thief, 1);
            var ready = Bytes(sim);
            var vanish = Find(CommandKind.UseVanish);
            EntryCommit(sim, vanish);
            var invisible = sim.Capture();
            Require(SourceThiefRules.Vanished(invisible) && !SourceThiefRules.AttemptedHide(invisible)
                && !SourceThiefRules.VanishAvailable(invisible) && Find(CommandKind.ApplyPreparedPoison) == null
                && Find(CommandKind.UseFeint) == null && Find(CommandKind.UseCunningMovement) == null,
                "Vanish granted Hide or a second Bonus Action.");
            EntryCommit(sim, Find(CommandKind.Hide));
            Require(SourceThiefRules.AttemptedHide(sim.Capture())
                && sim.Capture().WorldIntervals.Single(i => i.ActorId == thief).ActionSpent,
                "Hide did not pay its own Action.");
            WardReplay(sim, seed);

            // Branch from the same admitted turn, without Vanish. A single dose
            // gives two paid attack attempts. Recoat only once both are spent.
            sim = new Simulation(policy, new SnapshotCodec().Decode(ready), ExecutionProfile.Laboratory, CommandVerification.VerifiedPrefix);
            var mark = CampfireSourceScenario.Enemies[0];
            Command Strike() => Find(CommandKind.AttackMeleeWeapon, c => c.Target == mark
                && c.Combat.WeaponAbility == CharacterAbility.Dexterity && c.Combat.Knockout == AttackKnockoutMode.OrdinaryOutcome
                && c.Combat.PressInstruction == PressHitInstruction.KeepExisting);
            var blade = Strike().Combat.WeaponId;
            Command Coat(string recipe) => Find(CommandKind.ApplyPreparedPoison,
                c => c.Target == blade && c.PoisonApply.DoseId == doses.Single(d => d.RecipeId == recipe).Id);
            var initial = Coat("poison.bloodleech");
            EntryCommit(sim, initial);
            ApproachDuplicate(sim, initial);
            Require(!sim.Capture().WorldIntervals.Single(i => i.ActorId == thief).ActionSpent
                && !sim.Capture().BonusActions.Single(b => b.ActorId == thief).Available, "Wrong coating payment.");
            for (int n = 1; n <= 2; n++) {
                EntryCommit(sim, Strike());
                var journal = sim.Capture().SourcePoison;
                Require(journal.Coatings.Single().Present == (n == 1) && journal.AttackAttempts.Count == n,
                    "Coated blade did not spend exactly one attempt.");
                EntryCommit(sim, Find(CommandKind.EndRegularTurn));
                WardUntil(policy, sim, thief, n + 1);
                if (n == 1) Require(Coat("poison.venombite") == null, "Replaced a live coating.");
            }
            Require(Coat("poison.bloodleech") == null, "Spent dose was restored.");
            var next = Coat("poison.venombite");
            EntryCommit(sim, next);
            var recoated = sim.Capture();
            Require(recoated.SourcePoison.Coatings.Count == 2
                && recoated.SourcePoison.Coatings.Single(x => x.Present).DoseId == next.PoisonApply.DoseId
                && !recoated.WorldIntervals.Single(i => i.ActorId == thief).ActionSpent,
                "Recoat lost the paid dose or the follow-up attack.");
            WardReplay(sim, seed);
        }
    }
}
#endif
