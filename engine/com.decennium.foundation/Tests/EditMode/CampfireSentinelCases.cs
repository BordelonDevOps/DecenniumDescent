#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System.Linq;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private const string SentinelActor = CampfireSourceRosterContent.Soldier;

        // The existing party-support staging, now built independently under each
        // version. Both approaches use the real clock, tie resolution and stance.
        private static Simulation SentinelOpening(TestOnlySharedWorldPolicy policy, bool exposed)
        {
            const string thief = CampfireSourceRosterContent.Thief;
            var sim = new Simulation(policy, policy.Initial(), ExecutionProfile.Laboratory, CommandVerification.VerifiedPrefix);
            EntryBegin(policy, sim, thief);
            void Walk(string actor, int x, int y)
            {
                EntryCommit(sim, WardOption(policy, sim, actor, CommandKind.BeginWorldStep,
                    c => c.Target == "walk" && c.X == x && c.Y == y));
                while (sim.Capture().WorldTraversals.Length != 0)
                    EntryCommit(sim, WardOption(policy, sim, actor, CommandKind.AdvanceClock));
            }
            if (exposed) {
                Walk(thief, 0, 1);
                for (int i = 0; i < 6; i++) Walk(SentinelActor, 1, 0);
                for (int i = 0; i < 4; i++) Walk(SentinelActor, 0, 1);
            }
            EntryCommit(sim, WardOption(policy, sim, SentinelActor, CommandKind.DeclareCampfireOpening,
                c => c.Target == "" && c.CampfireOpening.Intent.Kind == CommandKind.AttackRepeatingCrossbow));
            if (sim.Capture().SourceApproach.Phase == CampfireApproachPhase.InitiativeChoice)
                EntryCommit(sim, WardOption(policy, sim, WardAlly, CommandKind.ResolveCampfireInitiativeTie));
            while (sim.Capture().Encounter.CurrentActor != SentinelActor) {
                Require(sim.Capture().Encounter.Round == 1, "Expected an opening Soldier turn.");
                EntryAdvanceTurn(policy, sim);
            }
            EntryReady(policy, sim);
            var opening = EntryOptions(policy, sim, SentinelActor);
            Require(CampfirePartyGuide.CombatAction(sim.Capture(), SentinelActor, opening) == null,
                "Guide replaced the manual Soldier opening.");
            EntryCommit(sim, opening.Single(c => c.Kind == CommandKind.DiscardCampfireOpening));
            return sim;
        }

        private static void CheckCampfireSentinelNative()
        {
            const string id = SentinelActor;
            foreach (bool fresh in new[] { false, true }) {
                var policy = fresh ? CampfireSourceScenario.CreateSentinelPolicy(210) : CampfireSourceScenario.CreateBulwarkPolicy(210);
                var initial = policy.Initial();
                var bow = ApproachCrossbow(initial);
                Require(initial.TestOnly && CampfireSentinelProfile.IsSelected(initial) == fresh
                    && CampfireBulwarkProfile.IsSelected(initial) && CampfirePartyGuide.SoldierArmorClass(initial) == 16
                    && initial.PortableEquipment.Any(x => x.CustodianId == id && x.ProfileId == "armor-and-shields.chain-mail"
                        && x.Placement == PortablePlacement.Worn)
                    && !initial.PortableEquipment.Any(x => x.OwnerId == id && x.ProfileId == "armor-and-shields.shield")
                    && bow.HeldBy == id && bow.GripHands == 2 && bow.LoadedBoltLots.Count == 10
                    && ApproachReserve(initial) == 20, "Unexpected starting Soldier defenses or ammunition.");
                var sim = SentinelOpening(policy, true);
                var state = sim.Capture();
                var bytes = Bytes(sim);
                var restored = new CampfireSourceSession(seed:210, saved:bytes, sentinel:!fresh, fullReplay:true);
                Require(bytes.SequenceEqual(restored.Save()) && CampfireSentinelProfile.IsSelected(restored.Capture()) == fresh
                    && CampfirePartyGuide.SoldierArmorClass(state) == 17
                    && CampfirePartyGuide.SoldierHasVisibleNeighbor(state) == fresh, "Save profile or Guarded AC drift.");
                var menu = EntryOptions(policy, sim, id);
                var shot = menu.First(c => c.Kind == CommandKind.AttackRepeatingCrossbow);
                var volley = menu.First(c => c.Kind == CommandKind.SuppressionFire && c.SuppressionFire.TargetIds.Length >= 2);
                var offer = menu.Where(c => c == shot || c == volley || c.Kind == CommandKind.ActivateTacticalReposition
                    || c.Kind == CommandKind.TacticalStep).ToArray();
                var pick = CampfirePartyGuide.CombatAction(state, id, offer);
                Require(pick != null && offer.Contains(pick) && pick.Kind == (fresh ? CommandKind.ActivateTacticalReposition : CommandKind.SuppressionFire)
                    && CampfirePartyGuide.CombatAction(state, id, offer.Reverse().ToArray()) == pick
                    && CampfirePartyGuide.CombatAction(state, WardOwner, offer) == null
                    && bytes.SequenceEqual(Bytes(sim)) && bytes.SequenceEqual(new SnapshotCodec().Encode(state)),
                    "Pinned Soldier choice lost version, admission, determinism or read purity.");
                if (!fresh) continue;
                Require(restored.SubmitPlayer(shot).Outcome == Outcome.Committed
                    && ApproachCrossbow(restored.Capture()).LoadedBoltLots.Count == 9, "Manual shot was overridden.");
                var fire = new CampfireSourceSession(seed:210, saved:bytes);
                Require(CampfirePartyGuide.CombatAction(state, id, new[] { shot, volley }) == volley
                    && fire.SubmitPlayer(volley).Outcome == Outcome.Committed, "Pinned group volley unavailable.");
                var fired = fire.Capture();
                Require(fired.SuppressionFireVolleys.Single().AmmunitionLotIds.Length == 3
                    && ApproachCrossbow(fired).LoadedBoltLots.Count == 7
                    && fired.CharacterFeatureRuntime.Single(x => x.ActorId == id).SuppressionFireRechargeRemaining > 0
                    && !fire.Options(id).Any(c => c.Kind == CommandKind.SuppressionFire)
                    && fire.Save().SequenceEqual(new CampfireSourceSession(seed:210, saved:fire.Save(), fullReplay:true).Save()),
                    "Suppression stock, recharge or replay drift.");

                EntryCommit(sim, pick);
                var paid = sim.Capture();
                var options = EntryOptions(policy, sim, id);
                var step = CampfirePartyGuide.CombatAction(paid, id, options);
                Require(paid.RandomState == state.RandomState && !paid.WorldIntervals.Single(i => i.ActorId == id).ActionSpent
                    && paid.CharacterFeatureRuntime.Single(x => x.ActorId == id).RepositionRechargeRemaining > 0
                    && !paid.BonusActions.Single(x => x.ActorId == id).Available
                    && CampfirePartyGuide.CombatAction(paid, id, offer) == null
                    && step != null && options.Contains(step) && step.Kind == CommandKind.TacticalRepositionStep
                    && !CampfireHazardProfile.IsCell(paid, step.X, step.Y), "Unsafe or unpaid escape.");
                EntryCommit(sim, step);
                var moved = sim.Capture();
                Require(!CampfirePartyGuide.SoldierHasVisibleNeighbor(moved) && moved.MeleeAttacks.Length == state.MeleeAttacks.Length
                    && moved.TacticalMoves.Last().Kind == TacticalMoveKind.TacticalReposition
                    && moved.TacticalMoves.Last().CostPaid > 0 && !moved.WorldIntervals.Single(i => i.ActorId == id).ActionSpent,
                    "Reposition left the Soldier pinned, provoked or spent the shot.");
                EntryCommit(sim, WardOption(policy, sim, id, CommandKind.AttackRepeatingCrossbow));
                Require(ApproachCrossbow(sim.Capture()).LoadedBoltLots.Count == 9, "Reposition did not retain a shot.");
                WardReplay(sim, 210);
            }
        }

        private static void CheckCampfireSentinelControls()
        {
            const string id = SentinelActor;
            var policy = CampfireSourceScenario.CreateSentinelPolicy(210);
            var screened = SentinelOpening(policy, false);
            var state = screened.Capture();
            var hidden = CampfireSourceScenario.Enemies.First(e => !ObservationRules.CanSee(state, id, e));
            var unseen = new Command("test.sentinel.unseen", id, state.Revision, CommandKind.AttackRepeatingCrossbow,
                hidden, ranged:new RangedRequest(state.Encounter.CurrentTurnId, CampfireSourceRosterContent.SoldierWeaponId));
            Require(CampfirePartyGuide.CombatAction(state, id, new[] { unseen }) == null, "Guide targeted an unseen dwarf.");
            WardReject(screened, unseen);

            var tank = CampfireSourceScenario.CreateSentinelPolicy(3);
            var guard = BulwarkOpening(tank);
            EntryCommit(guard, WardOption(tank, guard, WardAlly, CommandKind.TakeGuard));
            Require(SourceGuardRules.Ready(guard.Capture()) && SourceProtectiveRules.ArmorClass(guard.Capture()) == 22,
                "Soldier profile lost the Paladin's paid Guard.");
            WardReplay(guard, 3);

            // Hold the actual square instead of taking the escape. Decline
            // magical Shield and compare the first landed Heavy Blow to HP.
            policy = CampfireSourceScenario.CreateSentinelPolicy(210);
            var sim = SentinelOpening(policy, true);
            for (int turn = 0; turn < 40; turn++) {
                var actor = sim.Capture().Encounter.CurrentActor;
                EntryReady(policy, sim);
                Command Blow() => WardOption(policy, sim, actor, CommandKind.AttackCreatureFeature,
                    c => c.Target == id && c.Combat.Knockout == AttackKnockoutMode.OrdinaryOutcome);
                var attack = CampfireSourceScenario.Enemies.Contains(actor) ? Blow() : null;
                if (attack != null) {
                    var before = sim.Capture();
                    EntryCommit(sim, attack);
                    if (sim.Capture().SourceWard.ShieldPending) {
                        EntryCommit(sim, WardOption(policy, sim, WardOwner, CommandKind.DeclineShield));
                        EntryCommit(sim, Blow());
                    }
                    var after = sim.Capture();
                    var hit = after.MeleeAttacks.Last();
                    if (hit.Attack.Hit) {
                        Require(hit.TargetId == id && hit.Attack.ArmorClass == 17 && hit.Damage.Total > 0
                            && hit.Damage.Total == hit.Damage.Provenance.RawDamage
                            && before.Lives.Single(l => l.ActorId == id).Hp - after.Lives.Single(l => l.ActorId == id).Hp == hit.Damage.Total,
                            "Unexplained protection on a landed attack against a Guarded Soldier.");
                        WardReplay(sim, 210);
                        return;
                    }
                }
                EntryCommit(sim, WardOption(policy, sim, actor, CommandKind.EndRegularTurn));
            }
            Require(false, "No landed Heavy Blow in the exposed control.");
        }
    }
}
#endif
