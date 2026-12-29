#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Linq;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private const string MedicPatient = CampfireSourceRosterContent.Thief;
        private const CommandKind Trauma = CommandKind.UseTraumaResponse;
        private static ActorLifeRecord MedicLife(Snapshot s) => s.Lives.Single(l => l.ActorId == MedicPatient);

        // Reach a real rescue opportunity via legal commands. Neither HP nor the random stream is staged.
        private static Simulation MedicRescue(TestOnlySharedWorldPolicy policy)
        {
            var sim = new Simulation(policy, policy.Initial(), ExecutionProfile.Laboratory, CommandVerification.VerifiedPrefix);
            Command Find(string actor, CommandKind kind, Func<Command, bool> match = null)
                => WardOption(policy, sim, actor, kind, match);
            void Commit(Command c)
            {
                Require(c != null, "Missing medic setup command at " + sim.Capture().Revision);
                var result = sim.Execute(EntryGrant(c), c);
                Require(result.Outcome == Outcome.Committed, "Medic setup failed " + c.Id + " / " + result.Code);
            }
            Commit(Find(MedicPatient, CommandKind.BeginCampfireApproach));
            WardReject(sim, new Command("medic.early", WardOwner, sim.Capture().Revision, Trauma, MedicPatient));
            foreach (string actor in new[] { MedicPatient, WardOwner })
                foreach (char d in "EEEEENNNN") {
                    Commit(Find(actor, CommandKind.BeginWorldStep, c => c.Target == "walk"
                        && c.X == (d == 'E' ? 1 : 0) && c.Y == (d == 'N' ? 1 : 0)));
                    while (sim.Capture().WorldTraversals.Length != 0) Commit(Find(actor, CommandKind.AdvanceClock));
                }
            Commit(Find(WardOwner, CommandKind.DeclareCampfireOpening,
                c => c.Target == "" && c.CampfireOpening.Intent.Kind == CommandKind.UseDivineSmite));
            if (sim.Capture().SourceApproach.Phase == CampfireApproachPhase.InitiativeChoice)
                Commit(Find(WardAlly, CommandKind.ResolveCampfireInitiativeTie));
            for (int turn = 0; turn < 80; turn++) {
                var s = sim.Capture();
                string actor = s.Encounter.CurrentActor;
                if (s.MercyPending != null) Commit(Find(WardAlly, CommandKind.SelectMercyBeneficiaries,
                    c => c.MercySelection.BeneficiaryIds.Count == 0));
                var discard = Find(actor, CommandKind.DiscardCampfireOpening);
                if (discard != null) Commit(discard);
                var stance = Find(actor, CommandKind.SelectCombatStance, c => c.Combat.Stance == (int)CombatStance.Aggressive);
                if (stance != null) Commit(stance);
                if (MedicLife(sim.Capture()).Hp == 0) {
                    if (actor == WardOwner) return sim;
                } else if (CampfireSourceScenario.Enemies.Contains(actor)) {
                    Command Attack() => Find(actor, CommandKind.AttackCreatureFeature,
                        c => c.Target == MedicPatient && c.Combat.Knockout == AttackKnockoutMode.OrdinaryOutcome);
                    var attack = Attack();
                    if (attack != null) {
                        Commit(attack);
                        if (sim.Capture().SourceWard.ShieldPending) {
                            Commit(Find(WardOwner, CommandKind.DeclineShield));
                            Commit(Attack());
                        }
                    }
                }
                Commit(Find(actor, CommandKind.EndRegularTurn));
            }
            throw new Exception("No genuine Trauma Response opportunity.");
        }

        private static void CheckCampfireMedicNative()
        {
            const uint seed = 14;
            var policy = CampfireSourceScenario.CreateMedicPolicy(seed);
            var sim = MedicRescue(policy);
            var before = sim.Capture();
            var patient = MedicLife(before);
            var save = Bytes(sim);
            Simulation Fork() => new Simulation(policy, new SnapshotCodec().Decode(save), ExecutionProfile.Laboratory,
                CommandVerification.VerifiedPrefix);
            var player = CampfireSourceScenario.PlayerAuthority();
            var trauma = WardOption(policy, sim, WardOwner, Trauma, c => c.Target == MedicPatient);
            Require(trauma != null && !patient.Dead && !patient.Stable && patient.Hp == 0 && patient.Prone
                && patient.LinkedInjuries.Count == 2 && CampfireMedicProfile.Remaining(before) == 10,
                "Expected adjacent, wounded, dying Thief and a fresh healer's kit.");
            var quote = sim.QueryCommand(player, trauma);
            Require(quote.Admissible && quote.Costs.Count() == 2
                && quote.Costs.Any(x => x.Kind == "action" && x.Amount == 1)
                && quote.Costs.Any(x => x.Kind == "healer-kit-charge" && x.Amount == 1)
                && save.SequenceEqual(Bytes(sim)), "Incorrect or mutating Trauma Response quote.");
            WardReject(sim, trauma, CampfireSourceScenario.EnemyAuthority());
            WardReject(sim, trauma, new Authority("camp.player", CampfireSourceScenario.Party, canModifyWorld:true));
            WardReject(sim, trauma, new Authority("camp.player", new[] { WardOwner }, canModifyWorld:true,
                inventoryOwners:new[] { WardOwner }));
            WardReject(sim, new Command("medic.actor", WardAlly, before.Revision, Trauma, MedicPatient));
            WardReject(sim, new Command("medic.self", WardOwner, before.Revision, Trauma, WardOwner));
            WardReject(sim, new Command("medic.healthy", WardOwner, before.Revision, Trauma, WardAlly));
            WardReject(sim, new Command("medic.enemy", WardOwner, before.Revision, Trauma, CampfireSourceScenario.Enemies[0]));
            WardReject(sim, new Command("medic.payload", WardOwner, before.Revision, Trauma, MedicPatient, 1));
            WardReject(sim, new Command("medic.stale", WardOwner, before.Revision - 1, Trauma, MedicPatient));

            var busy = Fork();
            EntryCommit(busy, CampMeleeHandle(busy, WardOwner, WardOwner + ".mace.1", HandlingKind.Retrieve));
            var blocked = new Command("medic.hands", WardOwner, busy.Capture().Revision, Trauma, MedicPatient);
            Require(busy.QueryCommand(player, blocked).Code == "TraumaFreeHandRequired", "Missing free-hand gate.");
            WardReject(busy, blocked);

            var draw = DiceStream.Draw(before.RandomState, 4);
            var alternate = Fork();
            EntryCommit(alternate, WardOption(policy, alternate, WardOwner, CommandKind.CastSpareTheDying, c => c.Target == MedicPatient));
            var spell = alternate.Capture();
            var stable = MedicLife(spell);
            Require(stable.Stable && stable.Hp == 0 && stable.StableUntil == before.RuleClock.AddSeconds((draw.Value + 1) * 3600L)
                && spell.RandomState == draw.NextState && spell.SourceTrauma.Length == 0 && CampfireMedicProfile.Remaining(spell) == 10,
                "Spare the Dying inherited Trauma Response benefits or costs.");
            CheckMedicComponents(policy, before, trauma, stable);

            EntryCommit(sim, trauma);
            var after = sim.Capture();
            var awake = MedicLife(after);
            var use = after.SourceTrauma.Single();
            var debit = after.Work.Reservations.Single(x => x.LotId == CampfireMedicProfile.LotId);
            Require(awake.Hp == 1 && !awake.Stable && !awake.Dead && awake.StableUntil == null && awake.Prone
                && awake.LinkedInjuries.SequenceEqual(patient.LinkedInjuries) && awake.HeldItems.SequenceEqual(patient.HeldItems)
                && awake.DeathFailures == 0 && awake.DeathSuccesses == 0, "Trauma Response changed wounds, posture or recovery.");
            Require(use.CommandId == trauma.Id && use.TargetId == MedicPatient && use.Revision == after.Revision
                && use.RandomBefore == before.RandomState && use.RandomAfter == draw.NextState && after.RandomState == draw.NextState
                && use.StableD4 == draw.Value + 1 && use.ActualGain == 1 && after.RuleClock == before.RuleClock
                && after.WorldIntervals.Single(x => x.ActorId == WardOwner).ActionSpent && CampfireMedicProfile.Remaining(after) == 9
                && debit.Amount == new RuleQuantity(1) && debit.JobId == trauma.Id && debit.Status == ReservationStatus.Consumed,
                "Wrong stabilization draw, clock, action or charge.");
            Require(WardBalance(after) == WardBalance(before) && CampDivineConviction(after) == CampDivineConviction(before)
                && after.SourceWard.Strain.Dissonance == before.SourceWard.Strain.Dissonance
                && after.SourceWard.MagicThisTurn == before.SourceWard.MagicThisTurn
                && after.HealingRites.Length == before.HealingRites.Length && after.MercyHealing.Length == before.MercyHealing.Length
                && after.SourceAuraHealing.Length == before.SourceAuraHealing.Length && after.SourceRadianceUses.Length == before.SourceRadianceUses.Length,
                "Mundane treatment triggered a spell, healing rider or resource change.");
            var paid = Bytes(sim);
            WardReject(sim, trauma, new Authority("camp.player", CampfireSourceScenario.Party, canModifyWorld:true));
            Require(sim.Execute(player, trauma).Outcome == Outcome.Duplicate && paid.SequenceEqual(Bytes(sim)),
                "Retry spent the charge, action or draw again.");
            WardReject(sim, new Command("medic.repeat", WardOwner, after.Revision, Trauma, MedicPatient));
            var erased = after.Copy();
            erased.SourceTrauma = Array.Empty<SourceTraumaUse>();
            Throws<ArgumentException>(() => Validation.Snapshot(erased));
            var forged = after.Copy();
            forged.SourceTrauma = new[] { new SourceTraumaUse(use.CommandId, use.Revision, use.TargetId,
                use.RandomBefore, use.RandomAfter, use.StableD4 % 4 + 1, use.ActualGain) };
            Throws<ArgumentException>(() => Validation.Snapshot(forged));
            // A plausible gain flag must agree with the original command replay.
            forged.SourceTrauma = new[] { new SourceTraumaUse(use.CommandId, use.Revision, use.TargetId,
                use.RandomBefore, use.RandomAfter, use.StableD4, 0) };
            Throws<ArgumentException>(() => new CampfireSourceSession(seed:seed,
                saved:new SnapshotCodec().Encode(forged), fullReplay:true));
            var resumed = Fork();
            EntryCommit(resumed, trauma);
            Require(paid.SequenceEqual(Bytes(resumed)) && paid.SequenceEqual(CampfireSourceSession.LoadPlayerSnapshot(after).Save()),
                "Restoring before or after treatment changed the result.");
            EntryCommit(sim, WardOption(policy, sim, WardOwner, CommandKind.EndRegularTurn));
            Require(CampfireMedicProfile.Remaining(sim.Capture()) == 9, "Turn end reset the kit.");
            WardReplay(sim, seed);
        }

        // Deliberately arranged component controls only. These copies never enter a campaign or save.
        private static void CheckMedicComponents(TestOnlySharedWorldPolicy policy, Snapshot before, Command trauma, ActorLifeRecord stable)
        {
            void Reject(Snapshot s, string code)
            {
                var expected = MedicLife(s);
                var work = s.Work;
                var reason = policy.Resolve(s, trauma);
                Require(reason == code && MedicLife(s).SameAs(expected) && s.Work == work && s.RandomState == before.RandomState
                    && !s.WorldIntervals.Single(x => x.ActorId == WardOwner).ActionSpent && s.SourceTrauma.Length == 0,
                    "Expected " + code + " without payment; got " + reason);
            }
            var safe = before.Copy();
            safe.Lives = safe.Lives.Select(l => l.ActorId == MedicPatient ? stable : l).ToArray();
            Reject(safe, "TraumaTargetNotDying");
            var dead = before.Copy();
            dead.Lives = dead.Lives.Select(l => l.ActorId != MedicPatient ? l : new ActorLifeRecord(l.ActorId, l.MaximumHp,
                0, 0, l.LinkedInjuries, false, true, true, 0, 3, null, l.LastDeathTurn, true, Array.Empty<string>())).ToArray();
            Reject(dead, "TraumaTargetNotDying");
            var far = before.Copy();
            far.Actors.Single(x => x.Id == MedicPatient).X = 0;
            Reject(far, "TraumaTargetOutOfReach");
            var transferred = before.Copy();
            transferred.PortableEquipment = transferred.PortableEquipment.Select(x => x.Id == CampfireMedicProfile.KitId
                ? x.With(custodianId:MedicPatient) : x).ToArray();
            Reject(transferred, "TraumaKitInaccessible");
            var stowed = before.Copy();
            stowed.InventoryLots = stowed.InventoryLots.Select(x => x.LotId != CampfireMedicProfile.LotId ? x
                : new InventoryLotRecord(x.LotId, x.ParentId, x.OwnerId, x.CreatedAmount, x.CreatedAt, x.Nutrition,
                    x.FreshUntil, InventoryAccess.Stowed)).ToArray();
            Reject(stowed, "TraumaKitInaccessible");
            // Isolate stock depletion. Consume nine genuine ledger charges, then exercise
            // the final charge through the ability. These detached copies are never saved.
            var last = before.Copy();
            for (int i = 0; i < 9; i++) {
                string job = "control.medic." + i;
                var charge = new ResourceReservation(job + ".use", job, CampfireMedicProfile.LotId, 1);
                last.Work = last.Work.Reserve(job, Array.Empty<WorkerInterval>(), new[] { charge }).Consume(job, charge.Id);
                Require(CampfireMedicProfile.Remaining(last) == 9 - i, "Kit stock mismatch.");
            }
            Require(policy.Resolve(last, trauma) == null && MedicLife(last).Hp == 1
                && CampfireMedicProfile.Remaining(last) == 0, "Last charge unavailable.");
            var empty = before.Copy();
            empty.Work = last.Work;
            Reject(empty, "TraumaKitExhausted");
            var corrupted = CampHealingMechanicalCondition(before, MedicPatient, "Corrupted", "medic.control.corrupted");
            Require(policy.Resolve(corrupted, trauma) == null && MedicLife(corrupted).Hp == 1,
                "Corrupted incorrectly reduced the direct point of recovery.");
        }

        private static void CheckCampfireMedicControls()
        {
            // No blanket HP-recovery prohibition is active at the camp. Exercise that branch in isolation.
            var now = new RuleTime(17, 3);
            var dying = new LifeState(35, 0, wounds:new[] { Injury.Concussion }, deathSuccesses:1, deathFailures:2);
            var blocked = TestOnlySharedWorldPolicy.TraumaLife(dying, 3, now, hpRecoveryProhibited:true);
            Require(blocked.Hp == 0 && !blocked.Dead && blocked.Stable && blocked.StableUntil == now.AddSeconds(10800)
                && blocked.DeathSuccesses == 0 && blocked.DeathFailures == 0 && blocked.Wounds.SequenceEqual(dying.Wounds),
                "Recovery prohibition bypassed stabilization or lost the d4 deadline.");
            Require(PlaytestLife.StableRecoveryAt(blocked, now.AddSeconds(10799)).Hp == 0
                && PlaytestLife.StableRecoveryAt(blocked, now.AddSeconds(10800), hpRecoveryProhibited:true).Hp == 0
                && PlaytestLife.StableRecoveryAt(blocked, now.AddSeconds(10800)).Hp == 1,
                "Stable recovery occurred early or bypassed an active prohibition.");
            var healed = TestOnlySharedWorldPolicy.TraumaLife(dying, 3, now, hpRecoveryProhibited:false);
            Require(healed.Hp == 1 && !healed.Stable && healed.StableUntil == null && healed.Wounds.SequenceEqual(dying.Wounds)
                && healed.DeathSuccesses == 0 && healed.DeathFailures == 0, "Incorrect direct recovery lifecycle.");

            const uint seed = 14;
            var policy = CampfireSourceScenario.CreateWardPolicy(seed);
            var previous = new Simulation(policy, policy.Initial(), ExecutionProfile.Laboratory, CommandVerification.VerifiedPrefix);
            EntryBegin(policy, previous, MedicPatient);
            var d1 = Bytes(previous);
            var restored = new CampfireSourceSession(seed:seed, saved:d1, fullReplay:true, medic:true);
            var legacy = restored.Capture();
            Require(CampfireWardProfile.IsSelected(legacy) && !CampfireMedicProfile.IsSelected(legacy)
                && legacy.SourceTrauma.Length == 0 && legacy.Work.Lots.Single(x => x.Id == CampfireMedicProfile.LotId).Quantity == 10
                && d1.SequenceEqual(restored.Save()) && d1.SequenceEqual(CampfireSourceSession.LoadPlayerSnapshot(legacy).Save()),
                "Legacy d1 restore changed its profile, existing kit or bytes.");
            var request = new Command("medic.legacy", WardOwner, legacy.Revision, Trauma, MedicPatient);
            var player = CampfireSourceScenario.PlayerAuthority();
            var rejected = previous.QueryCommand(player, request);
            var attempt = previous.Execute(player, request);
            Require(!rejected.Admissible && rejected.Code == "UnsupportedOperation" && attempt.Outcome == Outcome.Rejected
                && attempt.Code == "TraumaResponseUnavailable" && d1.SequenceEqual(Bytes(previous)),
                "d1 admitted an m1 command or changed on rejection.");
            var fresh = new CampfireSourceSession(seed:seed, medic:true);
            var current = fresh.Capture();
            Require(CampfireMedicProfile.IsSelected(current) && CampfireWardProfile.IsSelected(current)
                && CampfireMedicProfile.Remaining(current) == 10 && current.SourceTrauma.Length == 0
                && fresh.Save().SequenceEqual(CampfireSourceSession.LoadPlayerSnapshot(current).Save()),
                "Missing or unstable fresh m1 kit.");
        }
    }
}
#endif
