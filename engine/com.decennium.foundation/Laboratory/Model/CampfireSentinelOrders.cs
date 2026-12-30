#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        internal TestOnlySharedWorldPolicy EnableCampfireSentinel()
        {
            if (initializationStarted || !bulwarkCampfire
                || !ContentFingerprint.StartsWith(CampfireBulwarkProfile.Prefix, StringComparison.Ordinal))
                throw new InvalidOperationException("Soldier tactics require the complete Bulwark fixture.");
            ContentFingerprint = CampfireSentinelProfile.Prefix
                + TestOnlyContentManifest.Hash(ContentFingerprint + "|" + CampfireSentinelProfile.Binding);
            return this;
        }
    }

    public static partial class CampfirePartyGuide
    {
        private const string Sentinel = CampfireSourceRosterContent.Soldier;

        public static int SoldierArmorClass(Snapshot s)
            => TestOnlySharedWorldPolicy.EffectiveArmorClass(s, Sentinel,
                ActorNumericFacts.ForActor(s, Sentinel).AbilityScore(CharacterAbility.Dexterity));

        public static bool SoldierHasVisibleNeighbor(Snapshot s)
            => CampfireSentinelProfile.IsSelected(s) && s.InventoryCombat && s.Encounter != null
                && CampfireSourceScenario.Enemies.Any(id => CampfireApproachProfile.IsLocal(s, id)
                    && ObservationRules.CanSee(s, Sentinel, id) && s.Lives.Any(l => l.ActorId == id && !l.Dead && l.Hp > 0)
                    && SourceApproachSpatial.DistanceFeet(s, Sentinel, id) <= new RuleQuantity(5));

        // The offer does not move a companion. The recipient makes an independent
        // decision from its own visible contacts and currently admitted destinations.
        private static Command SentinelStepResponse(Snapshot s, string actor, Command[] answers, HashSet<string> seen)
        {
            if (!answers.Any(c => c.Kind == CommandKind.RespondCommandStep)) return null;
            var near = s.Actors.Where(a => seen.Contains(a.Id) && ActorLifeRules.CanAct(s, a.Id)).ToArray();
            var ally = s.Actors.Single(a => a.Id == actor);
            int Exposure(int x, int y) => near.Count(a => SourceApproachSpatial.WithinCell(s, a, x, y, 5));
            int risk = Exposure(ally.X, ally.Y);
            if (risk == 0) return null;
            var front = s.Actors.Single(a => a.Id == CampfireSourceRosterContent.Paladin);
            bool inReach = ActorLifeRules.CanAct(s, front.Id) && SourceApproachSpatial.Within(s, front, ally, 15)
                && ObservationGeometry.LineOfEffectClear(s, actor, front.Id);
            return answers.Where(c => c.Kind == CommandKind.RespondCommandStep && c.Combat.Choice
                    && !CampfireHazardProfile.IsCell(s, c.X, c.Y) && Exposure(c.X, c.Y) < risk
                    && (!inReach || SourceApproachSpatial.WithinCell(s, front, c.X, c.Y, 15)
                        && ObservationGeometry.LineOfEffectClearFromCell(s, c.X, c.Y, front.Id)))
                .OrderBy(c => Exposure(c.X, c.Y)).ThenBy(c => c.X).ThenBy(c => c.Y).FirstOrDefault();
        }

        // Re-rank the available choices without rolling, calling the resolver,
        // inferring an unseen opponent or assigning an enemy a future target.
        private static Command SentinelSupport(Snapshot s, Command[] choices, HashSet<string> seen)
        {
            var interval = s.WorldIntervals.Single(i => i.ActorId == Sentinel);
            var contacts = s.Actors.Where(a => seen.Contains(a.Id) && ActorLifeRules.CanAct(s, a.Id)).ToArray();
            if (contacts.Length == 0) return null;
            var allies = s.Actors.Where(a => a.Id != Sentinel && CampfireSourceScenario.Party.Contains(a.Id)
                && ActorLifeRules.CanAct(s, a.Id)).ToArray();
            long Health(string id) => s.Lives.Single(x => x.ActorId == id).Hp;
            bool Hurt(string id) => s.Lives.Any(l => l.ActorId == id && l.Hp * 2 <= l.MaximumHp);
            bool Close(ActorState a, ActorState b) => SourceApproachSpatial.Within(s, a, b, 5)
                && ObservationGeometry.LineOfEffectClear(s, a.Id, b.Id);
            bool Exposed(ActorState a) => a.Id == CampfireSourceRosterContent.Cleric || Hurt(a.Id);
            int Threat(ActorState e) => allies.Where(a => Close(e, a)).Select(a => Exposed(a) ? 2 : 1).DefaultIfEmpty(0).Max();
            if (interval.ActionSpent)
            {
                // An ally who declined may see a different set of threats.
                // Do not offer that ally the same move repeatedly this turn.
                var offer = choices.Where(c => c.Kind == CommandKind.OfferCommandStep
                        && (!CampfireFlankProfile.IsSelected(s) || !s.CommandStepOffers.Any(o =>
                            o.SoldierActorId == Sentinel && o.AllyActorId == c.Target
                            && o.TurnOrdinal == s.Encounter.TurnOrdinal))
                        && allies.Any(a => a.Id == c.Target && a.Id != CampfireSourceRosterContent.Paladin
                            && Exposed(a) && contacts.Any(e => Close(e, a))))
                    .OrderBy(c => Health(c.Target)).ThenBy(c => c.Target, StringComparer.Ordinal).FirstOrDefault();
                if (offer != null) return offer;
            }
            var bow = s.RepeatingCrossbows.SingleOrDefault(w => w.Id == CampfireSourceRosterContent.SoldierWeaponId
                && w.CustodianId == Sentinel && w.HeldBy == Sentinel);
            if (bow == null || bow.LoadedBoltLots.Count == 0) return null;
            var ranks = contacts.ToDictionary(e => e.Id, Threat, StringComparer.Ordinal);
            if (interval.ActionSpent)
            {
                // Prefer zones containing a direct threat and covering the approach
                // toward the protected line. Occupation alone never triggers a shot.
                if (!interval.ReactionAvailable || !choices.Any(c => c.Kind == CommandKind.DesignateOverwatch)) return null;
                return choices.Where(c => c.Kind == CommandKind.DesignateOverwatch)
                    .Select(c => new { Zone = c, InZone = contacts.Where(e =>
                        WorldSpatialQueries.DistanceInCells(c.X + 1, c.Y + 1, e.X, e.Y) <= 1).ToArray() })
                    .Where(x => x.InZone.Length > 0)
                    .OrderByDescending(x => x.InZone.Max(e => ranks[e.Id]))
                    .ThenByDescending(x => x.InZone.Length)
                    .ThenByDescending(x => x.InZone.Sum(e => ranks[e.Id]))
                    .ThenByDescending(x => x.InZone.Any(e => e.X == x.Zone.X + 1 && e.Y == x.Zone.Y + 1))
                    .ThenBy(x => x.Zone.X).ThenBy(x => x.Zone.Y).Select(x => x.Zone).FirstOrDefault();
            }
            // Keep a finishing attack in the existing priority order. Prefer
            // suppressing several live threats to attempting a compromised shot.
            if (contacts.Any(e => Health(e.Id) <= 10 && choices.Any(c => c.Target == e.Id
                && CampfireShotPreview.IsShot(c)))) return null;
            var volley = choices.Where(c => c.Kind == CommandKind.SuppressionFire
                    && c.SuppressionFire.TargetIds.Length >= 2
                    && c.SuppressionFire.TargetIds.All(id => ranks.ContainsKey(id)))
                .OrderByDescending(c => c.SuppressionFire.TargetIds.Count(id => ranks[id] > 0))
                .ThenByDescending(c => c.SuppressionFire.TargetIds.Length)
                .ThenBy(c => c.X).ThenBy(c => c.Y).FirstOrDefault();
            if (volley != null && (SoldierHasVisibleNeighbor(s) || volley.SuppressionFire.TargetIds.Length == 3
                && volley.SuppressionFire.TargetIds.Count(id => ranks[id] > 0) >= 2)) return volley;
            foreach (var foe in contacts.Where(e => ranks[e.Id] > 0)
                .OrderByDescending(e => ranks[e.Id]).ThenBy(e => Health(e.Id)).ThenBy(e => e.Id, StringComparer.Ordinal))
            {
                if (s.SoldierTacticalEffects.Any(e => e.SourceActorId == Sentinel && e.TargetActorId == foe.Id
                    && e.Status == SoldierTacticalEffectStatus.Active)) continue;
                Command Shot(CommandKind kind) => choices.FirstOrDefault(c => c.Kind == kind && c.Target == foe.Id);
                var control = Shot(CommandKind.CoveringFire) ?? (ranks[foe.Id] == 2 ? Shot(CommandKind.WarningShot) : null);
                if (control != null) return control;
            }
            return null;
        }
    }
}
#endif
