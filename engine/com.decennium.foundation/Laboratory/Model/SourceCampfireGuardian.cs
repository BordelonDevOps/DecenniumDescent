#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using static Decennium.Foundation.CampfireGuardianProfile;

namespace Decennium.Foundation.Laboratory
{
    // Save purposes, not condition producers. No Deep Dwarf gains an additional action.
    public enum GuardianSavePurpose { Other, Frightened, Charmed }

    public static class SourceGuardianRules
    {
        public static bool Challenged(Snapshot s, string enemy)
        {
            var mark = s.SourceChallenge;
            if (mark == null || mark.Success || mark.TargetId != enemy || !IsSelected(s) || !s.InventoryCombat
                || s.Encounter == null || s.Lives.Single(x => x.ActorId == OwnerId).Dead) return false;
            // Every regular start is retained. The target's turn has ended exactly
            // when a subsequent slot has begun, whether or not the target acted.
            foreach (int turn in s.Encounter.ObservedOrdinals)
                if (turn > mark.TurnOrdinal && turn < s.Encounter.TurnOrdinal && s.Encounter.ActorAt(turn) == enemy)
                    return false;
            return true;
        }

        public static bool Disadvantage(Snapshot s, string attacker, string target) =>
            target != OwnerId && Challenged(s, attacker) && ObservationRules.CanSee(s, attacker, OwnerId);

        public static bool Bolstered(Snapshot s, string actor) => s.SourceBolstering != null && IsSelected(s)
            && (s.SourceBolstering.SaveMask & Mask(actor)) != 0;

        // Used by the actual save resolver, never by admission, previews or untyped WIS rolls.
        internal static int ConsumeSave(Snapshot s, string actor, GuardianSavePurpose purpose)
        {
            if ((purpose != GuardianSavePurpose.Frightened && purpose != GuardianSavePurpose.Charmed)
                || !Bolstered(s, actor)) return 0;
            s.SourceBolstering = s.SourceBolstering.Retain(-1, ~Mask(actor));
            return 2;
        }

        internal static void LoseTemporaryHp(Snapshot s, string actor)
        {
            if (s.SourceBolstering != null && (s.SourceBolstering.OwnedMask & Mask(actor)) != 0)
                s.SourceBolstering = s.SourceBolstering.Retain(~Mask(actor), -1);
        }
    }

    public sealed partial class TestOnlySharedWorldPolicy
    {
        private bool sourceCampfireGuardian;

        internal TestOnlySharedWorldPolicy EnableCampfireGuardian()
        {
            if (initializationStarted || !sourceCampfireFeint || sourceCampfireGuardian
                || !ContentFingerprint.StartsWith(CampfireFeintProfile.Prefix, StringComparison.Ordinal))
                throw new InvalidOperationException("Guardian requires fresh Feint content.");
            sourceCampfireGuardian = true;
            ContentFingerprint = CampfireGuardianProfile.Prefix + TestOnlyContentManifest.Hash(ContentFingerprint + "|" + CampfireGuardianProfile.ContentBinding);
            return this;
        }

        private static NativeCommandConstraintV1 GuardianFailure(string code, [CallerLineNumber] int line = 0)
            => new NativeCommandConstraintV1(code, "engine/com.decennium.foundation/Laboratory/Model/SourceCampfireGuardian.cs", line);

        private static bool GuardianTarget(Snapshot s, string id, bool challenge)
        {
            if (!s.Encounter.Order.Contains(id) || !CampfireApproachProfile.IsLocal(s, id)
                || !ActorLifeRules.CanAct(s, id) || (!challenge && !TestOnlyClubAttackPolicy.Aware(s, id))
                || s.WorldTraversals.Any(x => x.ActorId == id && !SourceApproachSpatial.RetainedEntryPose(s, x))) return false;
            if (id == OwnerId) return !challenge;
            var from = s.Actors.Single(x => x.Id == OwnerId);
            var to = s.Actors.Single(x => x.Id == id);
            return SourceApproachSpatial.Within(s, from, to, challenge ? 30 : 15)
                && ObservationGeometry.LineOfEffectClear(s, OwnerId, id)
                && ObservationRules.CanSee(s, OwnerId, id)
                && (challenge || ObservationRules.CanSee(s, id, OwnerId));
        }

        private NativeCommandConstraintV1 SourceGuardianConstraintV1(Snapshot s, Command c)
        {
            if (!sourceCampfireGuardian || !CampfireGuardianProfile.IsSelected(s)) return GuardianFailure("GuardianUnsupported");
            var shape = CampfireGuardianProfile.PayloadConstraintV1(s, c);
            if (shape != null) return shape;
            bool challenge = c.Kind == CommandKind.UseRighteousChallenge;
            if (!CampfireGuardianProfile.Owns(s, c.Actor, challenge ? Challenge : Bolstering)) return GuardianFailure("GuardianNotOwned");
            if (!s.InventoryCombat || s.Encounter == null || s.WorldSchedule == null) return GuardianFailure("GuardianRequiresCombat");
            if (PendingCalendarChoice(s) || s.MercyPending != null || ManufacturingChoicePending(s) || HasPendingRecoveryOffer(s))
                return GuardianFailure("TacticalChoicePending");
            if (s.Encounter.CurrentActor != c.Actor || s.InventoryTurnActor != c.Actor
                || s.WorldSchedule.ProcessedSlot != s.WorldSchedule.SlotAt(s.RuleClock)
                || s.WorldSchedule.LatestStart(c.Actor, s.WorldSchedule.ProcessedSlot) != s.Encounter.TurnOrdinal
                || Interval(s, c.Actor).LastStart != s.Encounter.TurnOrdinal) return GuardianFailure("WrongRegularTurn");
            if (TestOnlyClubAttackPolicy.HasUnprocessedConditionDeadline(s)) return GuardianFailure("ConditionBoundaryPending");
            if (!CapableWorker(s, c.Actor) || !Permissions(s, c.Actor).BonusAction || !TestOnlyClubAttackPolicy.Aware(s, c.Actor))
                return GuardianFailure("ConditionPreventsBonusAction");
            if (!TestOnlyClubAttackPolicy.HasStance(s)) return GuardianFailure("StanceRequired");
            if (!CharacterAdvancementRules.BonusActionAvailable(s, c.Actor)) return GuardianFailure("BonusActionUnavailable");
            if (OrdinaryInventory.Busy(s, c.Actor) || CharacterAdvancementRules.Busy(s, c.Actor)
                || s.WorldTraversals.Any(x => x.ActorId == c.Actor && !SourceApproachSpatial.RetainedEntryPose(s, x)))
                return GuardianFailure("GuardianRequiresStationaryAccess");
            if (challenge) {
                if (s.SourceChallenge != null) return GuardianFailure("ChallengeSpent");
                if (!GuardianTarget(s, c.Target, true)) return GuardianFailure("ChallengeTargetUnavailable");
            } else {
                if (s.SourceBolstering != null || !s.CampfireResources.Any(x => x.ActorId == OwnerId && x.ResourceId == Bolstering && x.Current > 0))
                    return GuardianFailure("BolsteringSpent");
                if (Recipients(c.X).Any(id => !GuardianTarget(s, id, false))) return GuardianFailure("BolsteringTargetUnavailable");
            }
            return null;
        }

        private NativeResolutionFailureV1 ResolveSourceGuardianFailureV1(Snapshot s, Command c)
        {
            var failure = SourceGuardianConstraintV1(s, c);
            if (failure != null) return failure;
            var facts = CharacterRuleFacts.ForActor(s, c.Actor);
            int charisma = facts.AbilityModifier(CharacterAbility.Charisma);
            if (!CharacterAdvancementRules.SpendBonusAction(s, c.Actor)) throw new InvalidOperationException("Guardian payment lost.");
            if (c.Kind == CommandKind.UseRighteousChallenge) {
                BreakSanctuaryForHostileSave(s, c.Actor, c.Id);
                int dc = checked(8 + facts.ProficiencyBonus + charisma);
                int modifier = checked(ActorNumericFacts.ForActor(s, c.Target).AbilityModifier(CharacterAbility.Wisdom)
                    + CharacterAdvancementRules.SaveProficiencyBonus(s, c.Target, "WIS")
                    + ExpeditionStrainRules.Current(s, c.Target).SavingThrowModifier);
                var roll = PlaytestDice.RollD20(s.RandomState);
                s.SourceChallenge = new SourceChallengeUse(s.Revision + 1, s.Encounter.TurnOrdinal, c.Target,
                    roll.Natural, modifier, dc, s.RandomState, roll.NextRandomState);
                s.RandomState = roll.NextRandomState;
            } else {
                s.CampfireResources = s.CampfireResources.Select(x => x.ActorId == OwnerId && x.ResourceId == Bolstering ? x.Pay(1) : x).ToArray();
                int owned = 0;
                foreach (var id in Recipients(c.X)) {
                    var life = s.Lives.Single(x => x.ActorId == id);
                    if (life.TemporaryHp >= charisma) continue;
                    ReplaceTemporaryHp(s, life, charisma);
                    owned |= Mask(id);
                }
                s.SourceBolstering = new SourceBolsteringUse(s.Revision + 1, s.Encounter.TurnOrdinal, charisma, c.X, owned, c.X);
            }
            return null;
        }

        private static void ExpireSourceBolstering(Snapshot s, string actor, int start)
        {
            var b = s.SourceBolstering;
            if (b == null || actor != OwnerId || start <= b.TurnOrdinal || (b.OwnedMask | b.SaveMask) == 0) return;
            foreach (string id in Recipients(b.OwnedMask)) ReplaceTemporaryHp(s, s.Lives.Single(x => x.ActorId == id), 0);
            s.SourceBolstering = b.Retain(0, 0);
        }

        private IEnumerable<Command> DiscoverSourceGuardian(Snapshot s, string actor)
        {
            if (actor != OwnerId || !s.InventoryCombat || s.Encounter?.CurrentActor != actor) yield break;
            string key = "camp.option.guardian." + s.Revision.ToString(CultureInfo.InvariantCulture) + ".";
            if (s.SourceChallenge == null)
                foreach (string id in CampfireSourceScenario.Enemies) {
                    var c = new Command(key + id, actor, s.Revision, CommandKind.UseRighteousChallenge, id);
                    if (SourceGuardianConstraintV1(s, c) == null) yield return c;
                }
            if (s.SourceBolstering == null)
                for (int mask = 1; ValidMask(mask); mask++) {
                    var c = new Command(key + mask.ToString(CultureInfo.InvariantCulture), actor, s.Revision, CommandKind.UseBolsteringPresence, x: mask);
                    if (SourceGuardianConstraintV1(s, c) == null) yield return c;
                }
        }
    }
}
#endif
