#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Decennium.Foundation.Laboratory
{
    public static class SourceGuardRules
    {
        private const string Owner = CampfireBulwarkProfile.OwnerId;
        public static bool Cancelled(ConditionClauses clauses) => clauses.Has(ConditionClause.Staggered);

        private static bool InInterval(Snapshot s) => s?.SourceGuard != null && CampfireBulwarkProfile.IsSelected(s)
            && s.SourceGuard.CancelledRevision == 0 && s.InventoryCombat && s.Encounter != null
            && !s.Encounter.ObservedOrdinals.Any(i => i > s.SourceGuard.TurnOrdinal && s.Encounter.ActorAt(i) == Owner);

        public static bool Active(Snapshot s) => InInterval(s)
            && !Cancelled(TestOnlyClubAttackPolicy.ConditionsFor(s, Owner).View().Clauses);
        public static bool Ready(Snapshot s) => Active(s) && s.SourceGuard.SpentRevision == 0;
        public static bool ReactionAvailable(Snapshot s) => CampfireBulwarkProfile.IsSelected(s)
            && s.InventoryCombat && s.Encounter != null && TestOnlySharedWorldPolicy.CanSpendInterpose(s);

        public static int Bonus(Snapshot s)
        {
            if (!Ready(s)) return 0;
            int dexterity = ActorNumericFacts.ForActor(s, Owner).AbilityScore(CharacterAbility.Dexterity);
            return SourceProtectiveRules.ArmorClass(s)
                - TestOnlySharedWorldPolicy.ProjectedEffectiveArmorClass(s, Owner, dexterity, true, false);
        }

        internal static void CheckCancellation(Snapshot s)
        {
            if (InInterval(s) && Cancelled(TestOnlyClubAttackPolicy.ConditionsFor(s, Owner).View().Clauses)) {
                var g = s.SourceGuard;
                s.SourceGuard = new SourceGuardUse(g.Revision, g.TurnOrdinal, g.SpentRevision, s.Revision + 1);
            }
        }

        // Attacks against this fixture are Heavy Blows (ordinary or opportunity).
        // The paid bonus is spent at the actual roll, even if magic eclipses it.
        internal static void OnRoll(Snapshot s, string target)
        {
            if (target != Owner || !Ready(s)) return;
            s.SourceGuard = new SourceGuardUse(s.SourceGuard.Revision, s.SourceGuard.TurnOrdinal, s.Revision + 1);
        }
    }

    public sealed partial class TestOnlySharedWorldPolicy
    {
        private bool bulwarkCampfire;
        internal TestOnlySharedWorldPolicy EnableCampfireBulwark()
        {
            if (initializationStarted || !medicCampfire || !ContentFingerprint.StartsWith(CampfireMedicProfile.Prefix, StringComparison.Ordinal))
                throw new InvalidOperationException("Guard requires the Campfire Medic profile.");
            bulwarkCampfire = true;
            ContentFingerprint = CampfireBulwarkProfile.Prefix + TestOnlyContentManifest.Hash(ContentFingerprint + "|" + CampfireBulwarkProfile.Binding);
            return this;
        }

        private static NativeCommandConstraintV1 GuardFailure(string code, [CallerLineNumber] int line = 0)
            => new NativeCommandConstraintV1(code, "engine/com.decennium.foundation/Laboratory/Model/SourceCampfireGuard.cs", line);

        private NativeCommandConstraintV1 GuardConstraint(Snapshot s, Command c)
        {
            if (!CampfireBulwarkProfile.IsSelected(s) || !CampfireBulwarkProfile.ValidShape(c))
                return GuardFailure("GuardUnavailable");
            if (!s.InventoryCombat || s.Encounter == null || s.WorldSchedule == null || ResolvedConflict(s))
                return GuardFailure("GuardRequiresCombat");
            if (PendingCalendarChoice(s) || ManufacturingChoicePending(s) || HasPendingRecoveryOffer(s))
                return GuardFailure("TacticalChoicePending");
            if (s.Encounter.CurrentActor != c.Actor || s.InventoryTurnActor != c.Actor
                || s.WorldSchedule.ProcessedSlot != s.WorldSchedule.SlotAt(s.RuleClock)
                || s.WorldSchedule.LatestStart(c.Actor, s.WorldSchedule.ProcessedSlot) != s.Encounter.TurnOrdinal
                || Interval(s, c.Actor).LastStart != s.Encounter.TurnOrdinal)
                return GuardFailure("WrongRegularTurn");
            if (!TestOnlyClubAttackPolicy.HasStance(s)) return GuardFailure("StanceRequired");
            if (Interval(s, c.Actor).ActionSpent) return GuardFailure("ActionAlreadySpent");
            if (TestOnlyClubAttackPolicy.HasUnprocessedConditionDeadline(s)) return GuardFailure("ConditionBoundaryPending");
            if (!CapableWorker(s, c.Actor) || !Permissions(s, c.Actor).Action || !TestOnlyClubAttackPolicy.Aware(s, c.Actor)
                || SourceGuardRules.Cancelled(TestOnlyClubAttackPolicy.ConditionsFor(s, c.Actor).View().Clauses))
                return GuardFailure("ConditionPreventsGuard");
            if (OrdinaryInventory.Busy(s, c.Actor) || CharacterAdvancementRules.Busy(s, c.Actor)
                || s.WorldTraversals.Any(x => x.ActorId == c.Actor && !SourceApproachSpatial.RetainedEntryPose(s, x)))
                return GuardFailure("GuardRequiresStationaryActor");
            return null;
        }

        private NativeResolutionFailureV1 ResolveGuard(Snapshot s, Command c)
        {
            var failure = GuardConstraint(s, c);
            if (failure != null) return failure;
            SetInterval(s, PayActionWithEvidenceV1(s, Interval(s, c.Actor)));
            s.SourceGuard = new SourceGuardUse(s.Revision + 1, s.Encounter.TurnOrdinal);
            return null;
        }
    }
}
#endif
