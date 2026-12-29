#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Linq;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        // Use the actual approach, clock, initiative, Mercy and stance choices. In this
        // formation the Cleric can answer the same Heavy Blow before either kind of roll.
        private static Simulation BulwarkOpening(TestOnlySharedWorldPolicy policy)
        {
            var sim = new Simulation(policy, policy.Initial(), ExecutionProfile.Laboratory, CommandVerification.VerifiedPrefix);
            Command Find(string actor, CommandKind kind, Func<Command, bool> match = null)
                => WardOption(policy, sim, actor, kind, match);
            void Walk(string actor, string path)
            {
                foreach (char d in path) {
                    int dx = d == 'W' ? -1 : d == 'E' ? 1 : 0, dy = d == 'N' ? 1 : 0;
                    EntryCommit(sim, Find(actor, CommandKind.BeginWorldStep, c => c.Target == "walk" && c.X == dx && c.Y == dy));
                    while (sim.Capture().WorldTraversals.Length != 0) EntryCommit(sim, Find(actor, CommandKind.AdvanceClock));
                }
            }
            EntryBegin(policy, sim, WardAlly);
            Walk(WardAlly, "WWNNNNEEEEEENNN");
            EntryCommit(sim, Find(WardAlly, CommandKind.AdvanceClock));
            Walk(WardOwner, "EEEEENNNN");
            EntryCommit(sim, Find(WardAlly, CommandKind.DeclareCampfireOpening, c => c.Target == CampfireSourceScenario.Enemies[2]
                && c.CampfireOpening.Intent.Kind == CommandKind.AttackMeleeWeapon));
            if (sim.Capture().SourceApproach.Phase == CampfireApproachPhase.InitiativeChoice)
                EntryCommit(sim, Find(WardAlly, CommandKind.ResolveCampfireInitiativeTie));
            WardUntil(policy, sim, WardAlly, 2);
            return sim;
        }

        private static void CheckCampfireBulwarkNative()
        {
            const uint seed = 3;
            const string p = WardAlly;
            const CommandKind guard = CommandKind.TakeGuard;
            var policy = CampfireSourceScenario.CreateBulwarkPolicy(seed);
            var sim = BulwarkOpening(policy);
            var player = CampfireSourceScenario.PlayerAuthority();
            Command Find(string actor, CommandKind kind, Func<Command, bool> test = null)
                => WardOption(policy, sim, actor, kind, test);
            Simulation Fork(byte[] bytes) => new Simulation(policy, new SnapshotCodec().Decode(bytes),
                ExecutionProfile.Laboratory, CommandVerification.VerifiedPrefix);
            long Hp(Snapshot s) => s.Lives.Single(l => l.ActorId == p).Hp;
            bool Reaction(Snapshot s) => s.TacticalActors.Single(t => t.ActorId == p).ReactionAvailable;
            void Retry(Command c)
            {
                var prior = Bytes(sim);
                Require(sim.Execute(EntryGrant(c), c).Outcome == Outcome.Duplicate && prior.SequenceEqual(Bytes(sim)),
                    "Retry changed a paid action, offer, roll or damage at " + c.Kind);
            }

            var before = sim.Capture();
            var original = Bytes(sim);
            var pay = Find(p, guard);
            Require(CampfireBulwarkProfile.IsSelected(before) && !SourceGuardRules.Active(before)
                && SourceProtectiveRules.ShieldBonus(before) == 2 && SourceProtectiveRules.ArmorClass(before) == 20
                && pay != null, "Expected a Guarded shield bearer with an available Action.");
            var quote = sim.QueryCommand(player, pay);
            Require(quote.Admissible && quote.Costs.Count() == 1 && quote.Costs.Single().Kind == "action"
                && quote.Costs.Single().Amount == 1 && original.SequenceEqual(Bytes(sim)), "Incorrect or mutating Guard preview.");
            WardReject(sim, pay, CampfireSourceScenario.EnemyAuthority());
            WardReject(sim, new Command("guard.owner", WardOwner, before.Revision, guard));
            WardReject(sim, new Command("guard.payload", p, before.Revision, guard, p));
            WardReject(sim, new Command("guard.stale", p, before.Revision - 1, guard));
            EntryCommit(sim, pay);
            Retry(pay);
            var paid = sim.Capture();
            Require(SourceGuardRules.Ready(paid) && SourceGuardRules.Bonus(paid) == 2 && SourceProtectiveRules.ArmorClass(paid) == 22
                && paid.SourceGuard.Revision == paid.Revision && paid.SourceGuard.TurnOrdinal == paid.Encounter.TurnOrdinal
                && paid.WorldIntervals.Single(x => x.ActorId == p).ActionSpent && Reaction(paid) == Reaction(before)
                && paid.BonusActions.Single(x => x.ActorId == p).Available == before.BonusActions.Single(x => x.ActorId == p).Available
                && paid.RandomState == before.RandomState && paid.RuleClock == before.RuleClock
                && !SourceProtectiveRules.Active(paid), "Guard changed another resource, stance, clock or RNG.");
            WardReject(sim, new Command("guard.repeat", p, paid.Revision, guard));
            var saved = Bytes(sim);
            Require(saved.SequenceEqual(CampfireSourceSession.LoadPlayerSnapshot(paid).Save()), "Ready Guard did not restore.");
            WardReplay(sim, seed);
            var erased = paid.Copy();
            erased.SourceGuard = null;
            Throws<ArgumentException>(() => Validation.Snapshot(erased));

            // Guard expires even if the Paladin was never attacked.
            WardUntil(policy, sim, p, 3);
            var expired = sim.Capture();
            Require(!SourceGuardRules.Active(expired) && !SourceGuardRules.Ready(expired)
                && SourceProtectiveRules.ArmorClass(expired) == 20 && Find(p, guard) != null, "Guard survived a new regular Start.");
            WardReplay(sim, seed);

            MeleeAttackRecord Blow(string enemy, bool opportunity, bool cast, bool ready, uint fixture)
            {
                Command Attack() => opportunity
                    ? Find(enemy, CommandKind.RespondOpportunityAttack, c => c.Combat.Choice)
                    : Find(enemy, CommandKind.AttackCreatureFeature, c => c.Target == p && c.Combat.Knockout == AttackKnockoutMode.OrdinaryOutcome);
                var start = sim.Capture();
                var declaration = Attack();
                EntryCommit(sim, declaration);
                Retry(declaration);
                var held = sim.Capture();
                var preview = CampfirePartyGuide.PendingShieldArmor(held);
                int ac = ready ? 22 : 20;
                Require(held.SourceWard.ShieldPending && held.SourceWard.PendingTarget == p
                    && SourceGuardRules.Ready(held) == ready && held.MeleeAttacks.Length == start.MeleeAttacks.Length
                    && held.RandomState == start.RandomState && preview?.Before == ac && preview?.After == 24,
                    "A pending defense rolled early, spent Guard or misquoted Shield.");
                WardReject(sim, new Command("guard.pending", p, held.Revision, guard));
                if (ready) WardReplay(sim, fixture);
                EntryCommit(sim, Find(WardOwner, cast ? CommandKind.CastShield : CommandKind.DeclineShield));
                var answered = sim.Capture();
                Require(SourceGuardRules.Ready(answered) == ready && answered.RandomState == start.RandomState
                    && SourceGuardRules.Bonus(answered) == (ready && !cast ? 2 : 0)
                    && SourceProtectiveRules.ArmorClass(answered) == (cast ? 24 : ac), "Reaction spent Guard or stacked temporary AC.");
                var resume = Attack();
                EntryCommit(sim, resume);
                Retry(resume);
                var after = sim.Capture();
                var blow = after.MeleeAttacks.Last();
                Require(blow.Opportunity == opportunity && blow.TargetId == p && blow.Attack.ArmorClass == (cast ? 24 : ac)
                    && blow.Attack.RandomBefore == start.RandomState && !SourceGuardRules.Ready(after)
                    && (ready ? after.SourceGuard.SpentRevision == blow.Revision && SourceGuardRules.Active(after)
                        : after.SourceGuard?.SpentRevision == start.SourceGuard?.SpentRevision),
                    "First resolved attack did not consume exactly one Guard.");
                Require(SourceProtectiveRules.TryShieldDefense(answered, after, blow, out var info)
                    && info.GuardApplied == ready && info.GuardBonus == (ready && !cast ? 2 : 0)
                    && info.GuardPrevented == (ready && !cast && fixture == seed) && !(info.GuardPrevented && info.Blocked)
                    && !SourceProtectiveRules.TryShieldDefense(after, after, blow, out _), "Wrong Guard or shield attribution.");
                WardReplay(sim, fixture);
                return blow;
            }

            string first = CampfireSourceScenario.Enemies[0];
            sim = Fork(original);
            WardUntil(policy, sim, first, 2);
            var baseline = Blow(first, false, false, false, seed);
            Require(baseline.Attack.Hit && baseline.Attack.Selected == 13 && baseline.Attack.Modifier == 7
                && Hp(sim.Capture()) < Hp(before), "Expected the same 20 vs AC 20 to hit without Guard.");

            sim = Fork(saved);
            WardUntil(policy, sim, first, 2);
            var stopped = Blow(first, false, false, true, seed);
            var spent = sim.Capture();
            Require(!stopped.Attack.Hit && stopped.Attack.Selected == baseline.Attack.Selected
                && stopped.Attack.RandomBefore == baseline.Attack.RandomBefore && stopped.Attack.RandomAfter == baseline.Attack.RandomAfter
                && spent.RandomState == stopped.Attack.RandomAfter && stopped.Damage.Total == 0 && Hp(spent) == Hp(before)
                && SourceProtectiveRules.ArmorClass(spent) == 20, "Guard rerolled, failed to prevent damage or persisted after the roll.");
            var forged = spent.Copy();
            forged.SourceGuard = new SourceGuardUse(paid.Revision, paid.Encounter.TurnOrdinal);
            Throws<ArgumentException>(() => new CampfireSourceSession(seed:seed, saved:new SnapshotCodec().Encode(forged), fullReplay:true));
            string next = CampfireSourceScenario.Enemies[2];
            WardUntil(policy, sim, next, 2);
            Blow(next, false, false, false, seed);
            Require(sim.Capture().SourceGuard.SpentRevision == stopped.Revision, "Second attack replaced the first Guard receipt.");

            sim = Fork(saved);
            WardUntil(policy, sim, first, 2);
            Blow(first, false, true, true, seed);

            sim = Fork(saved);
            EntryCommit(sim, Find(p, CommandKind.TacticalStep, c => c.X == 7 && c.Y == 7));
            var opportunity = Blow(CampfireSourceScenario.Enemies[3], true, false, true, seed);
            Require(!opportunity.Attack.Hit && TestOnlyClubAttackPolicy.PendingMove(sim.Capture()) == null
                && sim.Capture().Actors.Single(a => a.Id == p).Y == 7, "Guard prevented movement settlement.");

            const uint critSeed = 210;
            policy = CampfireSourceScenario.CreateBulwarkPolicy(critSeed);
            sim = BulwarkOpening(policy);
            EntryCommit(sim, Find(p, guard));
            WardUntil(policy, sim, next, 2);
            var critical = Blow(next, false, false, true, critSeed);
            Require(critical.Attack.Critical && critical.Attack.Hit && critical.Damage.Total > 0, "Guard negated a natural 20.");
        }

        private static void CheckCampfireBulwarkControls()
        {
            const uint seed = 3;
            var medic = new CampfireSourceSession(seed:seed, medic:true);
            var loaded = new CampfireSourceSession(seed:seed, saved:medic.Save(), bulwark:true, fullReplay:true);
            var legacy = loaded.Capture();
            Require(CampfireMedicProfile.IsSelected(legacy) && !CampfireBulwarkProfile.IsSelected(legacy)
                && legacy.SourceGuard == null && medic.Save().SequenceEqual(loaded.Save()), "An old save silently acquired Guard.");
            var previous = CampfireSourceScenario.CreateMedicPolicy(seed);
            var old = new Simulation(previous, previous.Initial(), ExecutionProfile.Laboratory, CommandVerification.VerifiedPrefix);
            WardReject(old, new Command("guard.legacy", WardAlly, 0, CommandKind.TakeGuard));
            var fresh = new CampfireSourceSession(seed:seed, bulwark:true);
            var map = fresh.Capture();
            Require(CampfireBulwarkProfile.IsSelected(map) && CampfireMedicProfile.IsSelected(map)
                && !SourceGuardRules.Ready(map) && fresh.Save().SequenceEqual(CampfireSourceSession.LoadPlayerSnapshot(map).Save()),
                "Incorrect fresh shield profile.");

            // Projection control only. Staggered has no journal producer in this encounter.
            Require(SourceGuardRules.Cancelled(new ConditionClauses(ConditionClause.Staggered))
                && SourceGuardRules.Cancelled(new ConditionClauses(ConditionClause.Staggered, ConditionClause.Dazed))
                && !SourceGuardRules.Cancelled(new ConditionClauses(ConditionClause.Dazed)), "Incorrect Guard cancellation clause.");
            Throws<ArgumentException>(() => CampHealingMechanicalCondition(map, WardAlly, "Staggered", "guard.staggered"));

            // Cover geometry and attack math are isolated from reach. Never manufacture a long-range Heavy Blow.
            Require(CampfireTacticalProfile.Cover(map, 9, 4, 8, 7) == CombatCover.Half
                && CampfireTacticalProfile.Cover(map, 9, 4, 6, 8) == CombatCover.ThreeQuarters
                && CampfireTacticalProfile.Cover(map, 9, 3, 6, 8) == CombatCover.Total, "Tactical cover changed.");
            foreach (int cover in new[] { 0, 2, 5 })
            foreach (var mode in new[] { D20Selection.Normal, D20Selection.Advantage, D20Selection.Disadvantage }) {
                bool normal = mode == D20Selection.Normal, high = mode == D20Selection.Advantage;
                int ac = 22 + cover, prevented = 0;
                decimal? chance = null;
                for (int first = 1; first <= 20; first++) for (int second = normal ? 0 : 1; second <= (normal ? 0 : 20); second++) {
                    int die = normal ? first : high ? Math.Max(first, second) : Math.Min(first, second);
                    bool hit = die == 20 || (die != 1 && die + 7 >= ac);
                    var roll = new CombatAttackRoll(first, second, die, 7, ac, hit, die == 20, 1, 2, normal ? 1 : 2);
                    var info = SourceProtectiveRules.EvaluateShieldDefense(roll, ac - 2, true);
                    bool decisive = !hit && die + 7 >= ac - 2;
                    Require(info.GuardApplied && info.GuardPrevented == decisive && !info.Blocked && info.ShieldBonus == 2,
                        "Paid Guard was double-counted, or cover was attributed to it.");
                    if (decisive) prevented++;
                    if (first == second) Require(info.ChancePercent == null && info.RollMode == "Unknown", "Equal dice disclosed selection.");
                    else {
                        chance = chance ?? info.ChancePercent;
                        Require(info.RollMode == mode.ToString() && chance.HasValue && info.ChancePercent == chance, "Wrong roll mode or odds.");
                    }
                }
                Require(chance == 100m * prevented / (normal ? 20 : 400), "Incorrect marginal probability under cover.");
            }
            var marginal = new CombatAttackRoll(13, 0, 13, 7, 22, false, false, 1, 2, 1);
            var alone = SourceProtectiveRules.EvaluateShieldDefense(marginal, 22, true);
            var physical = SourceProtectiveRules.EvaluateShieldDefense(marginal, 20);
            Require(alone.GuardPrevented && !alone.Blocked && alone.ShieldBonus == 0
                && physical.Blocked && !physical.GuardApplied && !physical.GuardPrevented, "Shield and paid Guard conflated.");
        }
    }
}
#endif
