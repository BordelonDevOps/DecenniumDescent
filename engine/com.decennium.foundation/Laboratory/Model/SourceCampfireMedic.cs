#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        private static NativeCommandConstraintV1 TraumaFailure(string code, [CallerLineNumber] int line = 0)
            => new NativeCommandConstraintV1(code, "engine/com.decennium.foundation/Laboratory/Model/SourceCampfireMedic.cs", line);

        private static IEnumerable<Command> DiscoverTrauma(Snapshot s, string actor)
        {
            if (actor != CampfireMedicProfile.OwnerId || s.Encounter?.CurrentActor != actor || PendingCalendarChoice(s)
                || !CampfireMedicProfile.IsSelected(s)) yield break;
            foreach (var target in CampfireSourceScenario.Party)
                if (target != actor)
                    yield return new Command("medic." + s.Revision.ToString(CultureInfo.InvariantCulture) + "." + target,
                        actor, s.Revision, CommandKind.UseTraumaResponse, target);
        }

        internal static bool TraumaKitAccessible(Snapshot s, string actor)
        {
            var kit = s.PortableEquipment.SingleOrDefault(x => x.Id == CampfireMedicProfile.KitId);
            var item = s.InventoryLots.SingleOrDefault(x => x.LotId == CampfireMedicProfile.LotId);
            var lot = s.Work.Lots.SingleOrDefault(x => x.Id == CampfireMedicProfile.LotId);
            return kit != null && kit.ProfileId == "adventuring-gear.healer-s-kit" && kit.CustodianId == actor
                && PortableEquipmentRules.Accessible(s, actor, kit) && !PortableEquipmentRules.HasPendingClaim(s, kit)
                && item != null && item.Access == InventoryAccess.Ready && lot != null && lot.UnitId == "healer-kit-charge"
                && TestOnlyInventoryPolicy.Accessible(s, actor, item, lot);
        }

        internal static NativeCommandConstraintV1 TraumaConstraint(Snapshot s, Command c)
        {
            if (s?.CampfireGenesis == null || !CampfireMedicProfile.IsSelected(s) || !CampfireMedicProfile.ValidShape(c)
                || c.Actor != CampfireMedicProfile.OwnerId || !s.CampfireGenesis.Characters.Any(x => x.ActorId == c.Actor && x.BackgroundId == "battlefield-medic")
                || !s.CampfireGenesis.Allocations.Any(x => x.ActorId == c.Actor && x.Kind == "BackgroundCapability"
                    && x.ProfileId == "trauma-response" && x.SourceBindingId == "ancestry-source-bindings"))
                return TraumaFailure("TraumaResponseUnavailable");
            if (!s.InventoryCombat || s.Encounter == null || s.WorldSchedule == null || ResolvedConflict(s))
                return TraumaFailure("TraumaRequiresCombat");
            if (PendingCalendarChoice(s) || ManufacturingChoicePending(s) || s.ExpeditionStrainRecoveryOffers.Any(x => x.Pending))
                return TraumaFailure("TacticalChoicePending");
            if (s.Encounter.CurrentActor != c.Actor || s.InventoryTurnActor != c.Actor
                || s.WorldSchedule.ProcessedSlot != s.WorldSchedule.SlotAt(s.RuleClock)
                || s.WorldSchedule.LatestStart(c.Actor, s.WorldSchedule.ProcessedSlot) != s.Encounter.TurnOrdinal
                || Interval(s, c.Actor).LastStart != s.Encounter.TurnOrdinal)
                return TraumaFailure("WrongRegularTurn");
            if (!TestOnlyClubAttackPolicy.HasStance(s)) return TraumaFailure("StanceRequired");
            if (Interval(s, c.Actor).ActionSpent) return TraumaFailure("ActionAlreadySpent");
            if (!Permissions(s, c.Actor).Action) return TraumaFailure("ConditionPreventsAction");
            if (TestOnlyClubAttackPolicy.HasUnprocessedConditionDeadline(s)) return TraumaFailure("ConditionBoundaryPending");
            if (!CapableWorker(s, c.Actor) || !TestOnlyClubAttackPolicy.Aware(s, c.Actor)) return TraumaFailure("ActorCannotAct");
            if (OrdinaryInventory.Busy(s, c.Actor) || CharacterAdvancementRules.Busy(s, c.Actor)
                || s.WorldTraversals.Any(x => (x.ActorId == c.Actor || x.ActorId == c.Target) && !SourceApproachSpatial.RetainedEntryPose(s, x)))
                return TraumaFailure("TraumaRequiresStationaryAccess");
            if (SourceMeleeFreeHands(s, c.Actor) < 1) return TraumaFailure("TraumaFreeHandRequired");
            if (!TraumaKitAccessible(s, c.Actor)) return TraumaFailure("TraumaKitInaccessible");
            if (s.Work.AvailableAmount(CampfireMedicProfile.LotId) < new RuleQuantity(1)) return TraumaFailure("TraumaKitExhausted");
            if (c.Target == c.Actor || !CampfireSourceScenario.Party.Contains(c.Target) || !s.Encounter.Order.Contains(c.Target)
                || !CampfirePoisonProfile.IsLocal(s, c.Target) || !SoldierTacticalFeatures.IsAlly(s, c.Actor, c.Target))
                return TraumaFailure("TraumaTargetUnavailable");
            var life = s.Lives.Single(x => x.ActorId == c.Target);
            if (life.Dead || life.Hp != 0 || life.Stable
                || s.Creatures.Any(x => x.ActorId == c.Target && x.LivingRecipient != LivingRecipientQualification.Living))
                return TraumaFailure("TraumaTargetNotDying");
            if (!SourceApproachSpatial.Within(s, s.Actors.Single(x => x.Id == c.Actor), s.Actors.Single(x => x.Id == c.Target), 5)
                || !ObservationGeometry.LineOfEffectClear(s, c.Actor, c.Target))
                return TraumaFailure("TraumaTargetOutOfReach");
            return null;
        }

        // Battlefield Medic grants one direct HP only after the kit has stabilized the patient.
        // A broad prohibition leaves the stable recovery deadline intact. Healing-effect modifiers do not apply.
        public static LifeState TraumaLife(LifeState before, int d4, RuleTime now, bool hpRecoveryProhibited)
            => PlaytestLife.Heal(PlaytestLife.StabilizeAt(before, d4, now), 1, hpRecoveryProhibited);

        private NativeResolutionFailureV1 ResolveTrauma(Snapshot s, Command c)
        {
            var failure = TraumaConstraint(s, c);
            if (failure != null) return failure;
            SetInterval(s, PayActionWithEvidenceV1(s, Interval(s, c.Actor)));
            var reservation = CampfireMedicProfile.ReservationId(s.Revision + 1);
            var claim = new ResourceReservation(reservation, c.Id, CampfireMedicProfile.LotId, 1);
            s.Work = s.Work.Reserve(c.Id, Array.Empty<WorkerInterval>(), new[] { claim }).Consume(c.Id, reservation);
            var before = s.Lives.Single(x => x.ActorId == c.Target);
            var randomBefore = s.RandomState;
            var draw = DiceStream.Draw(randomBefore, 4);
            s.RandomState = draw.NextState;
            // This encounter has no active source of a blanket HP-recovery prohibition.
            var after = TraumaLife(ActorLifeRules.ReadForResolution(s, before), draw.Value + 1, s.RuleClock, hpRecoveryProhibited: false);
            TestOnlyClubAttackPolicy.ApplyLife(s, before, after);
            ReconcileDyingCadences(s);
            PauseIncompatibleWork(s);
            var gained = s.Lives.Single(x => x.ActorId == c.Target).Hp - before.Hp;
            CampfireMedicProfile.Record(s, c, randomBefore, draw.Value + 1, gained);
            return null;
        }
    }
}
#endif
