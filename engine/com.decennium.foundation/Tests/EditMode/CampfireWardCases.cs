#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Linq;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private const string WardOwner = CampfireSourceRosterContent.Cleric;
        private const string WardAlly = CampfireSourceRosterContent.Paladin;

        private static int WardBalance(Snapshot s) => s.ResonancePools.Single(x => x.ActorId == WardOwner).Current;

        private static Command WardOption(TestOnlySharedWorldPolicy policy, Simulation sim, string id, CommandKind kind,
            Func<Command, bool> where = null)
        {
            var grant = kind == CommandKind.AdvanceClock ? CampfireSourceScenario.ApproachClockAuthority()
                : CampfireSourceScenario.Enemies.Contains(id) ? CampfireSourceScenario.EnemyAuthority() : CampfireSourceScenario.PlayerAuthority();
            return policy.DiscoverCommands(sim.Capture(), grant, id)
                .FirstOrDefault(c => c.Kind == kind && (where == null || where(c)) && sim.QueryCommand(grant, c).Admissible);
        }

        private static void WardUntil(TestOnlySharedWorldPolicy policy, Simulation sim, string id, int round,
            CombatStance stance = CombatStance.Guarded)
        {
            for (int i = 0; i < 24; i++) {
                var s = sim.Capture();
                string actor = s.Encounter.CurrentActor;
                if (s.MercyPending != null) EntryCommit(sim, WardOption(policy, sim, WardAlly,
                    CommandKind.SelectMercyBeneficiaries, c => c.MercySelection.BeneficiaryIds.Count == 0));
                var discard = WardOption(policy, sim, actor, CommandKind.DiscardCampfireOpening);
                if (discard != null) EntryCommit(sim, discard);
                bool arrived = id == actor && s.Encounter.Round == round;
                var select = WardOption(policy, sim, actor, CommandKind.SelectCombatStance,
                    c => c.Combat.Stance == (int)(arrived ? stance : CombatStance.Guarded));
                if (select != null) EntryCommit(sim, select);
                if (arrived) return;
                EntryCommit(sim, WardOption(policy, sim, actor, CommandKind.EndRegularTurn));
            }
            throw new Exception("Ward test did not reach " + id + " round " + round);
        }

        private static void WardReplay(Simulation sim, uint seed)
        {
            var save = Bytes(sim);
            var replay = new CampfireSourceSession(seed:seed, saved:save, fullReplay:true);
            Require(save.SequenceEqual(replay.Save()), "Ward replay divergence at " + sim.Capture().Revision);
        }

        private static void WardReject(Simulation sim, Command c, Authority grant = null)
        {
            grant = grant ?? CampfireSourceScenario.PlayerAuthority();
            var bytes = Bytes(sim);
            Require(!sim.QueryCommand(grant, c).Admissible && sim.Execute(grant, c).Outcome != Outcome.Committed
                && bytes.SequenceEqual(Bytes(sim)), "Rejected ward request changed state: " + c.Kind);
        }

        private static void CheckCampfirePlayerSeeds()
        {
            Require(CampfireSourceSession.PlayerSeeds.SequenceEqual(new uint[]{1,2,3,4,9,14,19,816}),
                "The player seed set changed.");
            foreach(uint seed in CampfireSourceSession.PlayerSeeds){
                var policy = CampfireSourceScenario.CreateWardPolicy(seed);
                var sim = new Simulation(policy, policy.Initial(), ExecutionProfile.Laboratory, CommandVerification.VerifiedPrefix);
                var initial = Bytes(sim);
                var fresh = CampfireSourceSession.LoadPlayerSnapshot(sim.Capture());
                Require(fresh.SourceSeed == seed && initial.SequenceEqual(fresh.Save()), "Changed player seed at preparation.");
                const string soldier = CampfireSourceRosterContent.Soldier;
                EntryBegin(policy, sim, soldier);
                EntryCommit(sim, WardOption(policy, sim, soldier, CommandKind.DeclareCampfireOpening,
                    c => c.Target == "" && c.CampfireOpening.Intent.Kind == CommandKind.AttackRepeatingCrossbow));
                var snapshot = sim.Capture();
                var loaded = CampfireSourceSession.LoadPlayerSnapshot(snapshot);
                Require(snapshot.RandomState != seed && loaded.SourceSeed == seed && Bytes(sim).SequenceEqual(loaded.Save()),
                    "Player restore lost seed or redrew initiative for " + seed);
                Require(initial.SequenceEqual(new CampfireSourceSession(seed:loaded.SourceSeed, ward:true).Save()),
                    "Repeat did not reproduce initial preparation for " + seed);
            }
            var chant = new CampfireSourceSession(chant:true);
            Require(chant.Save().SequenceEqual(CampfireSourceSession.LoadPlayerSnapshot(chant.Capture()).Save()),
                "Player load changed an earlier seed-one profile.");
            var other = new CampfireSourceSession(seed:210, ward:true).Capture();
            Throws<System.IO.InvalidDataException>(()=>CampfireSourceSession.LoadPlayerSnapshot(other));
        }

        private static void CheckCampfireWardNative()
        {
            CheckCampfirePlayerSeeds();
            const uint seed = 210;
            const string soldier = CampfireSourceRosterContent.Soldier;
            var pincer = new CampfireSourceSession(seed:seed, pincer:true);
            var w1 = pincer.Save();
            var legacy = new CampfireSourceSession(seed:seed, saved:w1, ward:true, fullReplay:true);
            var earlier = legacy.Capture();
            var defense = new CampfireSourceSession(seed:seed, ward:true).Capture();
            Require(earlier.ContentFingerprint.StartsWith(CampfireCompletionProfile.Prefix + "w1-", StringComparison.Ordinal)
                && CampfirePincerProfile.IsSelected(earlier) && !CampfireWardProfile.IsSelected(earlier)
                && earlier.SourceWard == null && w1.SequenceEqual(legacy.Save())
                && defense.ContentFingerprint.StartsWith(CampfireCompletionProfile.Prefix + "d1-", StringComparison.Ordinal)
                && CampfireWardProfile.IsSelected(defense) && defense.SourceWard != null,
                "Pincer and Cleric defense profiles collided or legacy Pincer was promoted.");
            var old = new CampfireSourceSession(seed:seed, chant:true);
            var k2 = old.Save();
            var prior = new CampfireSourceSession(seed:seed, saved:k2, ward:true, fullReplay:true);
            Require(prior.Capture().SourceWard == null && k2.SequenceEqual(prior.Save()), "Restore promoted an old k2 journal.");
            Throws<ArgumentException>(() => prior.SubmitPlayer(new Command("k2.ward", WardOwner, prior.Capture().Revision,
                CommandKind.CastArcaneWard, WardOwner)));
            Require(k2.SequenceEqual(prior.Save()), "Unsupported request changed k2.");

            var policy = CampfireSourceScenario.CreateWardPolicy(seed);
            var sim = new Simulation(policy, policy.Initial(), ExecutionProfile.Laboratory, CommandVerification.VerifiedPrefix);
            var player = CampfireSourceScenario.PlayerAuthority();
            Command Ask(CommandKind kind, string target, int x = 0)
                => new Command("ward.request." + sim.Capture().Revision, WardOwner, sim.Capture().Revision, kind, target, x);
            Command Find(CommandKind kind, string target = null, int x = 0)
                => WardOption(policy, sim, WardOwner, kind, c => (target == null || c.Target == target) && c.X == x);
            Require(Bytes(sim).SequenceEqual(new CampfireSourceSession(seed:seed, ward:true).Save()), "Ward policy and host differ.");
            EntryBegin(policy, sim, soldier);
            Require(Find(CommandKind.CastArcaneWard) == null, "Preparation granted a spell turn.");
            EntryCommit(sim, WardOption(policy, sim, soldier, CommandKind.DeclareCampfireOpening,
                c => c.Target == "" && c.CampfireOpening.Intent.Kind == CommandKind.AttackRepeatingCrossbow));
            if (sim.Capture().SourceApproach.Phase == CampfireApproachPhase.InitiativeChoice)
                EntryCommit(sim, WardOption(policy, sim, WardAlly, CommandKind.ResolveCampfireInitiativeTie));
            WardUntil(policy, sim, WardOwner, 1);
            var before = sim.Capture();
            var saved = Bytes(sim);
            var ward = Find(CommandKind.CastArcaneWard, WardAlly);
            Require(ward != null && TestOnlySharedWorldPolicy.WardHandsAvailable(before)
                && TestOnlySharedWorldPolicy.WardFocusAvailable(before), "Missing initial free hand, amulet or Ward.");
            WardReject(sim, ward, CampfireSourceScenario.EnemyAuthority());
            WardReject(sim, Ask(CommandKind.CastArcaneWard, CampfireSourceScenario.Enemies[0]));
            WardReject(sim, Ask(CommandKind.CastSanctuary, WardAlly, 1));
            WardReject(sim, Ask(CommandKind.CastSpareTheDying, WardAlly));
            WardReject(sim, Ask(CommandKind.CastShield, WardAlly));
            CheckWardControls(policy, before, ward, Ask(CommandKind.CastSanctuary, WardAlly), Ask(CommandKind.CastSpareTheDying, WardAlly));

            EntryCommit(sim, CampMeleeHandle(sim, WardOwner, WardOwner + ".mace.1", HandlingKind.Retrieve));
            Require(!TestOnlySharedWorldPolicy.WardHandsAvailable(sim.Capture()), "Shield and mace left a somatic hand.");
            WardReject(sim, Ask(CommandKind.CastArcaneWard, WardAlly));
            sim = new Simulation(policy, new SnapshotCodec().Decode(saved), ExecutionProfile.Laboratory, CommandVerification.VerifiedPrefix);

            var quote = sim.QueryCommand(player, ward);
            Require(quote.Costs.Count() == 1 && quote.Costs.Any(x => x.Kind == "action" && x.Amount == 1), "Ward must pay one Action.");
            EntryCommit(sim, ward);
            var cast = sim.Capture();
            Require(cast.SourceWard.WardTarget == WardAlly && WardBalance(cast) == WardBalance(before)
                && cast.SourceWard.Strain.Dissonance == 0 && cast.RandomState == before.RandomState, "Incorrect Ward cost or target.");
            WardReject(sim, Ask(CommandKind.CastSanctuary, WardOwner));
            WardReplay(sim, seed);
            WardUntil(policy, sim, WardOwner, 2);
            Require(sim.Capture().SourceWard.WardTarget == "", "Ward survived the Cleric's next start.");
            EntryCommit(sim, Find(CommandKind.CastArcaneWard, WardOwner));
            Require(sim.Capture().SourceWard.Strain.Refrain == 1 && sim.Capture().SourceWard.Strain.Dissonance == 1,
                "Consecutive cantrips lost Refrain.");

            WardUntil(policy, sim, WardOwner, 3, CombatStance.Focused);
            var sanctuary = Find(CommandKind.CastSanctuary, WardOwner, 1);
            Require(sanctuary != null && sim.QueryCommand(player, sanctuary).Costs.Any(x => x.Kind == "rp" && x.Amount == 2),
                "Focused Sanctuary absent or incorrect quote.");
            EntryCommit(sim, sanctuary);
            var active = sim.Capture();
            Require(active.SourceWard.SanctuaryTarget == WardOwner && active.SourceWard.SanctuaryDc == 15
                && active.SourceWard.SanctuaryUntil == active.RuleClock.AddSeconds(60) && active.SourceWard.Strain.Refrain == 0
                && active.SourceWard.Strain.Dissonance == 2 && WardBalance(active) == WardBalance(before) - 2,
                "Wrong Sanctuary DC, duration or strain.");
            WardReplay(sim, seed);
            var invalid = active.Copy();
            invalid.SourceWard.Paid.Clear();
            Throws<ArgumentException>(() => Validation.Snapshot(invalid));
            var canEnd = Find(CommandKind.EndSanctuary);
            Require(canEnd != null && !sim.QueryCommand(player, canEnd).Costs.Any(), "Voluntary release charged a second Action.");
            EntryCommit(sim, canEnd);
            Require(sim.Capture().SourceWard.SanctuaryTarget == "", "Voluntary release failed.");
            sim = new Simulation(policy, active.Copy(), ExecutionProfile.Laboratory, CommandVerification.VerifiedPrefix);
            WardUntil(policy, sim, WardOwner, 4);
            EntryCommit(sim, Find(CommandKind.StartSacredChant));
            Require(sim.Capture().SourceChant.Active && sim.Capture().SourceWard.SanctuaryTarget == "", "Chant did not displace Sanctuary.");
            WardUntil(policy, sim, WardOwner, 5);
            EntryCommit(sim, Find(CommandKind.CastSanctuary, WardAlly));
            var replaced = sim.Capture();
            Require(!replaced.SourceChant.Active && replaced.SourceWard.SanctuaryTarget == WardAlly && replaced.SourceWard.SanctuaryDc == 14,
                "Sanctuary did not displace Chant or used an unearned DC.");
            WardUntil(policy, sim, WardOwner, 7);
            var quiet = sim.Capture().SourceWard;
            Require(quiet.Strain.Dissonance == replaced.SourceWard.Strain.Dissonance - 1 && quiet.Strain.LastSpellId == "sanctuary",
                "A quiet turn did not vent exactly one Dissonance or reset spell identity.");
            WardReplay(sim, seed);
        }

        // Isolated component inputs never enter the campaign or its replay journal.
        private static void CheckWardControls(TestOnlySharedWorldPolicy policy, Snapshot before, Command ward, Command sanctuary, Command spare)
        {
            Snapshot Position(int x, int y)
            {
                var copy = before.Copy();
                var patient = copy.Actors.Single(a => a.Id == WardAlly);
                patient.X = x;
                patient.Y = y;
                return copy;
            }
            var edge = Position(10, 1);
            Require(policy.Resolve(edge, ward) == null, "Thirty-foot Ward rejected.");
            Require(policy.Resolve(Position(11, 1), ward) != null, "Thirty-five-foot Ward accepted.");
            var wall = Position(5, 5);
            Require(!ObservationGeometry.LineOfEffectClear(wall, WardOwner, WardAlly) && policy.Resolve(wall, ward) != null,
                "Ward crossed solid rock.");
            foreach (var condition in new[] { "Silenced", "Blinded" }) {
                var copy = CampHealingMechanicalCondition(before, WardOwner, condition, "ward." + condition);
                Require(policy.Resolve(copy, ward) != null && copy.SourceWard.WardTarget == "", "Failed component " + condition);
            }
            foreach (int strain in new[] { 7, 8, 11, 14 }) {
                var copy = before.Copy();
                copy.SourceWard.Strain = new CastingStrainRecord(WardOwner, strain, "arcane-ward", 0, 1);
                int fee = strain >= 14 ? 5 : strain >= 11 ? 4 : strain >= 8 ? 3 : 2;
                Require(TestOnlySharedWorldPolicy.WardCost(copy, sanctuary.Kind) == fee
                    && TestOnlySharedWorldPolicy.WardCost(copy, ward.Kind) == 0, "Incorrect strain surcharge.");
                var outcome = policy.Resolve(copy, sanctuary);
                Require(strain == 14 ? outcome != null && WardBalance(copy) == WardBalance(before)
                    : outcome == null && WardBalance(copy) == WardBalance(before) - fee && copy.SourceWard.Paid.Count == fee,
                    "Incorrect ranked gate or payment at " + strain);
            }
            var dying = before.Copy();
            dying.Lives = dying.Lives.Select(l => l.ActorId != WardAlly ? l : new ActorLifeRecord(l.ActorId, l.MaximumHp, 0, 0,
                l.LinkedInjuries, false, false, true, 1, 1, null, l.LastDeathTurn, true, Array.Empty<string>())).ToArray();
            var draw = DiceStream.Draw(dying.RandomState, 4);
            Require(policy.Resolve(dying, spare) == null, "Dying ally could not be stabilized.");
            var stable = dying.Lives.Single(l => l.ActorId == WardAlly);
            Require(stable.Stable && !stable.Dead && stable.Hp == 0 && stable.DeathSuccesses == 0 && stable.DeathFailures == 0
                && dying.SourceWard.StableD4 == draw.Value + 1 && stable.StableUntil == dying.RuleClock.AddSeconds((draw.Value + 1) * 3600L)
                && dying.RandomState == draw.NextState && WardBalance(dying) == WardBalance(before)
                && dying.WorldIntervals.Single(x => x.ActorId == WardOwner).ActionSpent, "Spare changed HP, payment or recovery timing.");
        }

        private static Simulation WardApproachSentry(TestOnlySharedWorldPolicy policy)
        {
            var sim = new Simulation(policy, policy.Initial(), ExecutionProfile.Laboratory, CommandVerification.VerifiedPrefix);
            Command Find(string actor, CommandKind kind, Func<Command, bool> match = null) => WardOption(policy, sim, actor, kind, match);
            EntryBegin(policy, sim, WardOwner);
            foreach (char d in "EEEEEENNNNN") {
                EntryCommit(sim, Find(WardOwner, CommandKind.BeginWorldStep, c => c.Target == "walk"
                    && c.X == (d == 'E' ? 1 : 0) && c.Y == (d == 'N' ? 1 : 0)));
                while (sim.Capture().WorldTraversals.Length != 0) EntryCommit(sim, Find(WardOwner, CommandKind.AdvanceClock));
            }
            EntryCommit(sim, Find(WardOwner, CommandKind.DeclareCampfireOpening, c => c.Target == ""
                && c.CampfireOpening.Intent.Kind == CommandKind.UseDivineSmite));
            if (sim.Capture().SourceApproach.Phase == CampfireApproachPhase.InitiativeChoice)
                EntryCommit(sim, Find(WardAlly, CommandKind.ResolveCampfireInitiativeTie));
            return sim;
        }

        private static void CheckCampfireWardSanctuary()
        {
            string sentry = CampfireSourceScenario.Enemies[1];
            foreach (uint seed in new uint[] { 9, 12, 74 }) {
                var policy = CampfireSourceScenario.CreateWardPolicy(seed);
                var sim = WardApproachSentry(policy);
                Command Find(string actor, CommandKind kind, Func<Command, bool> match = null) => WardOption(policy, sim, actor, kind, match);
                Command Attack() => Find(sentry, CommandKind.AttackCreatureFeature, c => c.Target == WardOwner);
                Command Opportunity(bool accept) => Find(sentry, CommandKind.RespondOpportunityAttack, c => c.Combat.Choice == accept);
                void Depart() => EntryCommit(sim, Find(WardOwner, CommandKind.TacticalStep, c => c.X == 10 && c.Y == 5));
                Simulation Fork(Snapshot state) => new Simulation(policy, state.Copy(), ExecutionProfile.Laboratory, CommandVerification.VerifiedPrefix);
                if (seed == 12) {
                    // The Cleric holds a genuinely available Reaction, but Focused forbids using it.
                    var opening = sim.Capture();
                    WardUntil(policy, sim, WardOwner, 1, CombatStance.Focused);
                    WardUntil(policy, sim, sentry, 2);
                    var focused = sim.Capture();
                    Require(TestOnlyClubAttackPolicy.ActiveStance(focused, WardOwner)?.Kind == CombatStance.Focused
                        && focused.WorldIntervals.Single(x => x.ActorId == WardOwner).ReactionAvailable, "Missing Focused reaction control.");
                    EntryCommit(sim, Attack());
                    var hit = sim.Capture();
                    Require(!hit.SourceWard.ShieldPending && hit.MeleeAttacks.Length == 1 && WardBalance(hit) == WardBalance(focused),
                        "Focused allowed a Shield Reaction.");
                    WardReplay(sim, seed);
                    sim = Fork(opening);
                }

                WardUntil(policy, sim, WardOwner, 1);
                EntryCommit(sim, Find(WardOwner, CommandKind.CastSanctuary, c => c.Target == WardOwner && c.X == 0));
                var active = sim.Capture();
                WardUntil(policy, sim, sentry, 2);
                var before = sim.Capture();
                var expected = PlaytestDice.RollD20(before.RandomState);
                var attack = Attack();
                EntryCommit(sim, attack);
                var checkedState = sim.Capture();
                var w = checkedState.SourceWard;
                Require(w.SaveRevision == checkedState.Revision && w.SaveActor == sentry && w.SaveRoll == expected.Natural
                    && w.SaveModifier == 1 && w.SaveDc == 14 && w.SaveDamage == 0 && w.SavePassed == (seed != 9)
                    && checkedState.RandomState == expected.NextRandomState && checkedState.MeleeAttacks.Length == 0
                    && w.ShieldPending == w.SavePassed && w.Intervals[sentry] == before.WorldIntervals.Single(x => x.ActorId == sentry).LastStart,
                    "Sanctuary did not make a single WIS save before Shield.");
                WardReplay(sim, seed);

                if (seed == 9) {
                    Require(w.Blocked.Contains(sentry) && Attack() == null && Find(sentry, CommandKind.Disengage) != null
                        && !checkedState.WorldIntervals.Single(x => x.ActorId == sentry).ActionSpent, "Failed WIS consumed Action or allowed retry.");
                    WardReject(sim, new Command("ward.retry", sentry, checkedState.Revision, attack.Kind, attack.Target, combat:attack.Combat),
                        CampfireSourceScenario.EnemyAuthority());
                    WardUntil(policy, sim, sentry, 3);
                    EntryCommit(sim, Attack());
                    var next = sim.Capture().SourceWard;
                    Require(next.SaveRevision > w.SaveRevision && next.SaveRoll == 4 && next.Intervals[sentry] > w.Intervals[sentry],
                        "Next attacker interval reused stale WIS.");
                    WardReplay(sim, seed);

                    sim = Fork(active);
                    WardUntil(policy, sim, WardOwner, 2);
                    Depart();
                    EntryCommit(sim, Opportunity(true));
                    var stopped = sim.Capture();
                    Require(stopped.SourceWard.Blocked.Contains(sentry) && !stopped.SourceWard.ShieldPending && Opportunity(true) == null,
                        "Failed opportunity WIS allowed the same strike.");
                    WardReplay(sim, seed);
                    EntryCommit(sim, Opportunity(false));
                    var gone = sim.Capture();
                    Require(gone.MeleeAttacks.Length == 0 && TestOnlyClubAttackPolicy.PendingMove(gone) == null
                        && gone.Actors.Single(x => x.Id == WardOwner).Y == 5, "Failed opportunity stranded movement.");
                    WardReplay(sim, seed);
                    continue;
                }

                EntryCommit(sim, Find(WardOwner, CommandKind.DeclineShield));
                EntryCommit(sim, Attack());
                var outcome = sim.Capture();
                var roll = outcome.MeleeAttacks.Single().Attack;
                Require(roll.RandomBefore == expected.NextRandomState, "Attack resumed with another WIS roll.");
                if (seed == 74) {
                    var save = outcome.SourceWard;
                    Require(roll.Hit && save.SaveDamage == 6 && save.SaveActor == WardOwner && save.SaveRoll == 2
                        && save.SaveModifier == 4 && save.SaveDc == 10 && !save.SavePassed && save.SanctuaryTarget == ""
                        && save.Intervals.Count == 0, "Failed concentration save did not terminate Sanctuary.");
                    WardReplay(sim, seed);
                    continue;
                }
                Require(!roll.Hit && outcome.SourceWard.SaveRevision == w.SaveRevision, "Miss retriggered concentration.");
                WardUntil(policy, sim, WardOwner, 2);
                Depart();
                uint beforeOffer = sim.Capture().RandomState;
                EntryCommit(sim, Opportunity(true));
                var offer = sim.Capture();
                Require(offer.SourceWard.ShieldPending && offer.SourceWard.SaveRevision == w.SaveRevision
                    && offer.RandomState == beforeOffer, "Repeated WIS within a single attacker interval.");
                EntryCommit(sim, Find(WardOwner, CommandKind.CastShield));
                EntryCommit(sim, Opportunity(true));
                var departed = sim.Capture();
                Require(departed.SourceWard.MagicThisTurn && departed.MeleeAttacks.Length == 2
                    && departed.MeleeAttacks.Last().Opportunity && departed.Actors.Single(x => x.Id == WardOwner).Y == 5,
                    "Own-turn Shield failed to resolve a held opportunity or mark magical activity.");
                WardReplay(sim, seed);
                WardUntil(policy, sim, WardOwner, 3);
                var expiry = sim.Capture().SourceWard;
                Require(expiry.ShieldTarget == "" && expiry.Strain.Dissonance == departed.SourceWard.Strain.Dissonance,
                    "Own-turn Shield expired incorrectly or allowed a quiet vent.");
                WardReplay(sim, seed);
            }
        }

        private static void CheckCampfireWardResponse()
        {
            const uint seed = 12;
            string sentry = CampfireSourceScenario.Enemies[1];
            var policy = CampfireSourceScenario.CreateWardPolicy(seed);
            var sim = WardApproachSentry(policy);
            Command Find(string actor, CommandKind kind, Func<Command, bool> match = null) => WardOption(policy, sim, actor, kind, match);
            WardUntil(policy, sim, sentry, 2);
            var before = sim.Capture();
            var declaration = Find(sentry, CommandKind.AttackCreatureFeature, c => c.Target == WardOwner);
            EntryCommit(sim, declaration);
            var held = sim.Capture();
            Require(held.SourceWard.ShieldPending && held.SourceWard.PendingAttacker == sentry && held.SourceWard.PendingTarget == WardOwner
                && held.RandomState == before.RandomState && held.MeleeAttacks.Length == before.MeleeAttacks.Length,
                "Attack rolled before Shield choice.");
            var shield = Find(WardOwner, CommandKind.CastShield);
            var decline = Find(WardOwner, CommandKind.DeclineShield);
            Require(shield != null && decline != null, "Missing pre-roll Shield choices.");
            var quote = CampfirePartyGuide.PendingShieldArmor(held);
            Require(quote.HasValue && quote.Value.Before == 19 && quote.Value.After == 23,
                "Shield preview must replace Guarded rather than add to it.");
            var responses = new[] { decline, shield };
            Require(CampfirePartyGuide.CombatAction(held, WardOwner, responses) == decline,
                "Auto Party spent Shield on a healthy Cleric.");

            // Reuse the actual offer for selector-only boundaries. These copies never enter the simulation.
            void CheckReserve(int hp, int rp, int conviction, Command expected, int strain = 0, bool shielded = false)
            {
                var view = held.Copy();
                view.Lives = view.Lives.Select(l => l.ActorId != WardOwner ? l : new ActorLifeRecord(l.ActorId,
                    l.MaximumHp, hp, l.TemporaryHp, l.LinkedInjuries, l.Stable, l.Dead, l.UsesDeathSaves,
                    l.DeathSuccesses, l.DeathFailures, l.StableUntil, l.LastDeathTurn, l.Prone, l.HeldItems)).ToArray();
                view.ResonancePools = view.ResonancePools.Select(p => p.ActorId != WardOwner ? p :
                    new ResonancePoolRecord(p.ActorId, p.Maximum, rp, p.InitialFunding)).ToArray();
                view.CampfireResources = view.CampfireResources.Select(p => p.ActorId == WardOwner
                    && p.ResourceId == "cleric.conviction" ? p.Pay(p.Current - conviction) : p).ToArray();
                if (strain != 0) view.SourceWard.Strain = new CastingStrainRecord(WardOwner, strain, "arcane-ward", 0, 1);
                if (shielded) view.SourceWard.ShieldTarget = WardOwner;
                Require(CampfirePartyGuide.CombatAction(view, WardOwner, responses) == expected
                    && view.RandomState == held.RandomState && WardBalance(view) == rp && view.SourceWard.ShieldPending,
                    $"Shield reserve failed at {hp} HP, {rp} RP, {conviction} Conviction, strain {strain}.");
            }
            CheckReserve(8, 6, 2, decline); // Save enough for Invocation and a Rite.
            CheckReserve(8, 7, 2, shield);
            CheckReserve(8, 7, 2, decline, 8); // Ranked surcharge consumes the margin.
            CheckReserve(8, 5, 1, decline); // Without Invocation, protect two Rites.
            CheckReserve(8, 6, 1, shield);
            CheckReserve(5, 2, 2, shield); // Imminent collapse overrides the reserve.
            CheckReserve(5, 3, 2, shield, 8);
            CheckReserve(5, 2, 2, decline, 8); // Not enough RP to cover the surcharge.
            CheckReserve(5, 7, 2, decline, shielded:true); // No further protection.
            WardReplay(sim, seed);
            WardReject(sim, new Command("wrong.shield", WardOwner, held.Revision, CommandKind.CastShield, WardAlly));
            WardReject(sim, new Command("wrong.ward", WardOwner, held.Revision, CommandKind.CastArcaneWard, WardOwner));
            CombatAttackRoll baseline = null;
            foreach (bool protect in new[] { false, true }) {
                sim = new Simulation(policy, held.Copy(), ExecutionProfile.Laboratory, CommandVerification.VerifiedPrefix);
                var answer = Find(WardOwner, protect ? CommandKind.CastShield : CommandKind.DeclineShield);
                Require(answer != null && answer.Target == WardOwner, "Missing response.");
                WardReject(sim, answer, CampfireSourceScenario.EnemyAuthority());
                EntryCommit(sim, answer);
                var answered = sim.Capture();
                Require(!answered.SourceWard.ShieldPending && answered.SourceWard.PendingRevision == held.Revision
                    && answered.RandomState == held.RandomState && answered.SourceWard.ShieldTarget == (protect ? WardOwner : "")
                    && WardBalance(answered) == WardBalance(held) - (protect ? 2 : 0)
                    && answered.WorldIntervals.Single(x => x.ActorId == WardOwner).ReactionAvailable == !protect
                    && answered.TacticalActors.Single(x => x.ActorId == WardOwner).ReactionAvailable == !protect,
                    "Shield answer prematurely rolled or spent the wrong resources.");
                byte[] committed = Bytes(sim);
                Require(sim.Execute(EntryGrant(answer), answer).Outcome == Outcome.Duplicate && committed.SequenceEqual(Bytes(sim)),
                    "Retried Shield response spent twice.");
                WardReplay(sim, seed);
                EntryCommit(sim, Find(sentry, CommandKind.AttackCreatureFeature, c => c.Target == WardOwner));
                var resolved = sim.Capture();
                Require(resolved.SourceWard.PendingRevision == 0 && resolved.MeleeAttacks.Length == before.MeleeAttacks.Length + 1,
                    "Attack failed to resume exactly once.");
                var roll = resolved.MeleeAttacks.Last().Attack;
                Require(roll.ArmorClass == (protect ? quote.Value.After : quote.Value.Before)
                    && CampfirePartyGuide.PendingShieldArmor(resolved) == null, "Shield preview disagrees with attack or outlived the offer.");
                if (!protect) {
                    baseline = roll;
                    Require(roll.Selected == 16 && roll.Modifier == 5 && roll.ArmorClass == 19 && roll.Hit,
                        "Declining should leave a real 21 vs 19 hit.");
                }
                else Require(roll.RandomBefore == baseline.RandomBefore && roll.Selected == baseline.Selected
                    && !roll.Hit && roll.ArmorClass == baseline.ArmorClass + 4, "Shield must replace Guarded +1 with +5 on the same roll.");
                WardReplay(sim, seed);
            }
        }
    }
}
#endif
