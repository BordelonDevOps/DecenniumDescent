#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using static Decennium.Foundation.CampfireProtectiveProfile;

namespace Decennium.Foundation.Laboratory
{
    public static partial class SourceProtectiveRules
    {
        public static bool Active(Snapshot s) => s?.SourceProtective != null && IsSelected(s)
            && s.SourceProtective.EndedRevision == 0 && s.InventoryCombat && s.Encounter != null
            && ActorLifeRules.CanAct(s, OwnerId)
            && !TestOnlyClubAttackPolicy.ConditionsFor(s, OwnerId).View().Has(ConditionKind.Unconscious)
            && !s.Encounter.ObservedOrdinals.Any(i => i > s.SourceProtective.TurnOrdinal && s.Encounter.ActorAt(i) == OwnerId);

        public static bool Available(Snapshot s) => Active(s) && s.SourceProtective.Last?.Accepted != true
            && TestOnlySharedWorldPolicy.CanSpendInterpose(s);

        public static int ArmorClass(Snapshot s) => TestOnlySharedWorldPolicy.EffectiveArmorClass(s, OwnerId,
            ActorNumericFacts.ForActor(s, OwnerId).AbilityScore(CharacterAbility.Dexterity));

        internal static int ArmorBonus(int guarded, int positioning, int blessing, bool active, bool protectiveProfile) =>
            protectiveProfile ? checked(Math.Max(guarded, positioning) + Math.Max(active ? 1 : 0, blessing))
                   : Math.Max(blessing, Math.Max(guarded, positioning));

        internal static bool CanProtect(Snapshot s, string attacker, string target)
        {
            if (s.SourceProtective == null || target == OwnerId || !CampfireApproachProfile.Party.Contains(target)
                || !CampfireApproachProfile.Enemies.Contains(attacker) || !Available(s)
                || s.Lives.Single(x => x.ActorId == target).Dead) return false;
            return SourceApproachSpatial.Within(s, s.Actors.Single(x => x.Id == OwnerId), s.Actors.Single(x => x.Id == target), 5)
                && ObservationGeometry.LineOfEffectClear(s, OwnerId, target)
                && ObservationRules.CanSee(s, OwnerId, target) && ObservationRules.CanSee(s, OwnerId, attacker);
        }

        internal static int Redirect(Snapshot s, long damage)
        {
            int level = CampfireGenesisProfile.Character(s, OwnerId).Levels.Where(l => l.ClassName == "Paladin").Max(l => l.ClassLevel);
            int scale = level >= 17 ? 4 : level >= 11 ? 3 : level >= 5 ? 2 : 1;
            int m = Math.Max(1, CharacterRuleFacts.ForActor(s, OwnerId).AbilityModifier(CharacterAbility.Charisma));
            return (int)Math.Min(damage, scale + m);
        }

        internal static void CheckEnd(Snapshot s)
        {
            var use = s.SourceProtective;
            if (use != null && use.EndedRevision == 0 && !Active(s))
                s.SourceProtective = use.End(s.Revision + 1);
        }
    }

    public sealed partial class TestOnlySharedWorldPolicy
    {
        private bool sourceCampfireProtective;

        internal TestOnlySharedWorldPolicy EnableCampfireProtective()
        {
            if (initializationStarted || !sourceCampfireGuardian || sourceCampfireProtective
                || !ContentFingerprint.StartsWith(CampfireGuardianProfile.Prefix, StringComparison.Ordinal))
                throw new InvalidOperationException("Protective Stance requires fresh guardian content.");
            sourceCampfireProtective = true;
            ContentFingerprint = CampfireProtectiveProfile.Prefix + TestOnlyContentManifest.Hash(ContentFingerprint + "|" + CampfireProtectiveProfile.Binding);
            return this;
        }

        private static NativeCommandConstraintV1 ProtectiveFailure(string code, [CallerLineNumber] int line = 0)
            => new NativeCommandConstraintV1(code, "engine/com.decennium.foundation/Laboratory/Model/SourceCampfireProtective.cs", line);

        internal static bool CanSpendInterpose(Snapshot s) => TestOnlyClubAttackPolicy.Aware(s, OwnerId) && Permissions(s, OwnerId).Reaction
            && s.TacticalActors.Single(x => x.ActorId == OwnerId).ReactionAvailable && Interval(s, OwnerId).ReactionAvailable;

        private NativeCommandConstraintV1 SourceProtectiveConstraintV1(Snapshot s, Command c)
        {
            if (!sourceCampfireProtective || !CampfireProtectiveProfile.Owns(s, c.Actor)) return ProtectiveFailure("ProtectiveStanceUnsupported");
            var shape = CampfireProtectiveProfile.PayloadConstraintV1(s, c);
            if (shape != null) return shape;
            if (!s.InventoryCombat || s.Encounter == null || s.WorldSchedule == null) return ProtectiveFailure("ProtectiveStanceRequiresCombat");
            if (c.Kind == CommandKind.RespondInterpose) {
                var offer = s.SourceProtective?.Pending;
                if (offer == null || c.Target != offer.AttackId || offer.Revision != s.Revision
                    || !s.MeleeAttacks.Any(x => x.Pending && x.Id == offer.AttackId && x.Damage.EffectsSeed == s.RandomState))
                    return ProtectiveFailure("NoMatchingInterpose");
                if (c.X == 1 && !SourceProtectiveRules.CanProtect(s, offer.AttackerId, offer.TargetId))
                    return ProtectiveFailure("InterposeUnavailable");
                return null;
            }
            if (PendingCalendarChoice(s) || ManufacturingChoicePending(s) || HasPendingRecoveryOffer(s))
                return ProtectiveFailure("TacticalChoicePending");
            if (s.Encounter.CurrentActor != c.Actor || s.InventoryTurnActor != c.Actor
                || s.WorldSchedule.ProcessedSlot != s.WorldSchedule.SlotAt(s.RuleClock)
                || s.WorldSchedule.LatestStart(c.Actor, s.WorldSchedule.ProcessedSlot) != s.Encounter.TurnOrdinal
                || Interval(s,c.Actor).LastStart != s.Encounter.TurnOrdinal) return ProtectiveFailure("WrongRegularTurn");
            if (TestOnlyClubAttackPolicy.HasUnprocessedConditionDeadline(s)) return ProtectiveFailure("ConditionBoundaryPending");
            if (!CapableWorker(s,c.Actor) || !Permissions(s,c.Actor).BonusAction || !TestOnlyClubAttackPolicy.Aware(s,c.Actor))
                return ProtectiveFailure("ConditionPreventsBonusAction");
            if (!TestOnlyClubAttackPolicy.HasStance(s)) return ProtectiveFailure("StanceRequired");
            if (!CharacterAdvancementRules.BonusActionAvailable(s,c.Actor)) return ProtectiveFailure("BonusActionUnavailable");
            if (s.SourceProtective != null || !s.CampfireResources.Any(x => x.ActorId == OwnerId && x.ResourceId == FeatureId && x.Current > 0))
                return ProtectiveFailure("ProtectiveStanceSpent");
            if (OrdinaryInventory.Busy(s,c.Actor) || CharacterAdvancementRules.Busy(s,c.Actor)
                || s.WorldTraversals.Any(x => x.ActorId == c.Actor && !SourceApproachSpatial.RetainedEntryPose(s,x)))
                return ProtectiveFailure("ProtectiveStanceRequiresStationaryAccess");
            return null;
        }

        private NativeResolutionFailureV1 ResolveSourceProtectiveFailureV1(Snapshot s, Command c)
        {
            var failure = SourceProtectiveConstraintV1(s,c);
            if (failure != null) return failure;
            if (c.Kind == CommandKind.UseProtectiveStance) {
                if (!CharacterAdvancementRules.SpendBonusAction(s,c.Actor)) throw new InvalidOperationException("Lost Protective Stance payment.");
                s.CampfireResources = s.CampfireResources.Select(x => x.ActorId == OwnerId && x.ResourceId == FeatureId ? x.Pay(1) : x).ToArray();
                s.SourceProtective = new SourceProtectiveUse(s.Revision + 1, s.Encounter.TurnOrdinal);
                return null;
            }
            TestOnlyClubAttackPolicy.ResolveInterpose(s, c);
            if (!s.MeleeAttacks.Any(x => x.Pending)) {
                if (s.SourceProtective.Last.Offer.Opportunity) bodies.ContinueTacticalFlow(s);
                var queue = QueueCompletedMovementOverwatchFailureV1(s);
                if (queue != null) return queue.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
                NormalizePendingOverwatchOffers(s); NormalizePendingReadyOccurrences(s);
                FinishDefensiveFormationContinuation(s, c.Id);
            }
            PauseIncompatibleWork(s);
            return null;
        }

        private IEnumerable<Command> DiscoverSourceProtective(Snapshot s, string actor)
        {
            if (actor != OwnerId || !s.InventoryCombat || s.Encounter == null) yield break;
            string key = "camp.option.protect." + s.Revision.ToString(CultureInfo.InvariantCulture);
            if (s.SourceProtective?.Pending != null) {
                foreach (int accept in new[] { 1, 0 }) {
                    var response = new Command(key + (accept == 1 ? ".accept" : ".pass"), actor, s.Revision,
                        CommandKind.RespondInterpose, s.SourceProtective.Pending.AttackId, accept);
                    if (SourceProtectiveConstraintV1(s,response) == null) yield return response;
                }
            } else if (s.Encounter.CurrentActor == actor && s.SourceProtective == null) {
                var stance = new Command(key, actor, s.Revision, CommandKind.UseProtectiveStance);
                if (SourceProtectiveConstraintV1(s,stance) == null) yield return stance;
            }
        }
    }

    public readonly struct ShieldDefenseInfo
    {
        public int ArmorClass { get; }
        public int WithoutShield { get; }
        public int CoverBonus { get; }
        public int ShieldBonus => ArmorClass - WithoutShield;
        public bool Blocked { get; }
        public bool GuardApplied { get; }
        public bool GuardPrevented { get; }
        public int GuardBonus { get; }
        public decimal? ChancePercent { get; }
        public string RollMode { get; }

        internal ShieldDefenseInfo(int armorClass, int withoutShield, bool blocked, decimal? chance, string mode, int coverBonus,
            bool guardApplied, bool guardPrevented, int guardBonus)
        {
            ArmorClass = armorClass;
            WithoutShield = withoutShield;
            CoverBonus = coverBonus;
            Blocked = blocked;
            GuardApplied = guardApplied;
            GuardPrevented = guardPrevented;
            GuardBonus = guardBonus;
            ChancePercent = chance;
            RollMode = mode;
        }
    }

    public static partial class SourceProtectiveRules
    {
        public static int ShieldBonus(Snapshot s) => s != null && IsSelected(s)
            && CharacterAdvancementRules.ShieldOccupiesHand(s, OwnerId) ? CharacterAdvancementRules.PhysicalShieldBonus : 0;

        // Pure comparison of an already selected die. A tied pair does not record
        // which die was preferred, so the outcome is known but its odds are not.
        public static ShieldDefenseInfo EvaluateShieldDefense(CombatAttackRoll roll, int withoutShield, bool guardApplied = false)
            => CompareShieldDefense(roll, withoutShield, 0, guardApplied, guardApplied ? 2 : 0);

        private static ShieldDefenseInfo CompareShieldDefense(CombatAttackRoll roll, int withoutShield, int coverBonus,
            bool guardApplied, int guardBonus)
        {
            if (roll == null || withoutShield < 0 || (roll.ArmorClass - withoutShield != CharacterAdvancementRules.PhysicalShieldBonus
                    && !(guardApplied && roll.ArmorClass == withoutShield))
                || (roll.Selected != roll.First && roll.Selected != roll.Second)
                || PlaytestRolls.AttackRoll(roll.Selected, roll.Modifier, roll.ArmorClass).Hit != roll.Hit)
                return default;
            // Removing each bonus in isolation can flip the same miss. Credit the paid Action
            // first. The shield probability is still its marginal effect with Guard in place.
            bool prevented = guardBonus > 0 && !roll.Hit
                && PlaytestRolls.AttackRoll(roll.Selected, roll.Modifier, roll.ArmorClass - guardBonus).Hit;
            bool blocked = !prevented && !roll.Hit && PlaytestRolls.AttackRoll(roll.Selected, roll.Modifier, withoutShield).Hit;
            if (roll.First == roll.Second)
                return new ShieldDefenseInfo(roll.ArmorClass, withoutShield, blocked, null, "Unknown", coverBonus, guardApplied, prevented, guardBonus);
            var mode = roll.Second == 0 ? D20Selection.Normal
                : roll.Selected == Math.Max(roll.First, roll.Second) ? D20Selection.Advantage : D20Selection.Disadvantage;
            int gained = RangedAttackRules.RollFacts.HitBasisPoints(roll.Modifier, withoutShield, mode)
                - RangedAttackRules.RollFacts.HitBasisPoints(roll.Modifier, roll.ArmorClass, mode);
            return new ShieldDefenseInfo(roll.ArmorClass, withoutShield, blocked, gained / 100m, mode.ToString(), coverBonus, guardApplied, prevented, guardBonus);
        }

        // Restrict attribution to a new, visible Heavy Blow. Declared attacks,
        // pending defenses, interposed damage and replayed records cannot qualify.
        public static bool TryShieldDefense(Snapshot before, Snapshot after, MeleeAttackRecord hit, out ShieldDefenseInfo info)
        {
            info = default;
            if (before == null || after == null || hit == null || hit.Pending || hit.TargetId != OwnerId
                || hit.WeaponId != SourceMeleeWeaponRules.HeavyBlow || !CampfireApproachProfile.Enemies.Contains(hit.AttackerId)
                || after.Revision != before.Revision + 1 || hit.Revision != after.Revision || hit.ResolvedRevision != after.Revision
                || before.ContentFingerprint != after.ContentFingerprint || !IsSelected(before) || !IsSelected(after)
                || !before.InventoryCombat || before.Encounter == null || (ShieldBonus(before) == 0 && !SourceGuardRules.Ready(before))
                || !ActorLifeRules.CanAct(before, OwnerId)
                || TestOnlyClubAttackPolicy.ConditionsFor(before, OwnerId).View().Has(ConditionKind.Unconscious)
                || before.MeleeAttacks.Any(x => x.Id == hit.Id) || !after.MeleeAttacks.Any(x => x.SameAs(hit))
                || !CampfireApproachProfile.IsLocal(after, OwnerId) || !CampfireApproachProfile.IsLocal(after, hit.AttackerId)
                || !CampfireApproachProfile.Party.Any(observer => CampfireApproachProfile.IsLocal(after, observer)
                    && ObservationRules.CanSee(after, observer, hit.AttackerId))) return false;

            var cover = new CoverResult(CampfireTacticalProfile.Cover(before, hit.AttackerId, OwnerId)).DefenseBonus;
            if (!cover.HasValue || ArmorClass(before) + cover.Value != hit.Attack.ArmorClass) return false;
            int dexterity = ActorNumericFacts.ForActor(before, OwnerId).AbilityScore(CharacterAbility.Dexterity);
            int withoutShield = TestOnlySharedWorldPolicy.ProjectedEffectiveArmorClass(before, OwnerId, dexterity, false) + cover.Value;
            bool guarded = SourceGuardRules.Ready(before);
            if (guarded && after.SourceGuard?.SpentRevision != hit.Revision) return false;
            info = CompareShieldDefense(hit.Attack, withoutShield, cover.Value, guarded, SourceGuardRules.Bonus(before));
            return info.ShieldBonus > 0 || info.GuardApplied;
        }
    }
}
#endif
