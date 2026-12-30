#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        internal TestOnlySharedWorldPolicy EnableCampfireShade()
        {
            if (initializationStarted || !ContentFingerprint.StartsWith(CampfireSentinelProfile.Prefix, StringComparison.Ordinal))
                throw new InvalidOperationException("Thief tactics require the complete Sentinel fixture.");
            ContentFingerprint = CampfireShadeProfile.Prefix
                + TestOnlyContentManifest.Hash(ContentFingerprint + "|" + CampfireShadeProfile.Binding);
            return this;
        }
    }

    public static partial class CampfirePartyGuide
    {
        // Use only the Thief's own currently visible opponents and admitted commands.
        // A Hide attempt is a reason to preserve an approach, never a guarantee.
        private static Command ShadeAction(Snapshot s, Command[] choices, HashSet<string> seen)
        {
            const string thief = CampfireSourceRosterContent.Thief;
            if (s.Encounter.CurrentActor != thief) return null;
            Command Find(CommandKind kind) => choices.FirstOrDefault(c => c.Kind == kind);
            var plan = choices.FirstOrDefault(c => CampfireCoordination.IsPlannedStrike(s, c));
            if (plan != null) return plan;
            var self = s.Actors.Single(a => a.Id == thief);
            long Hp(string id) => s.Lives.Single(l => l.ActorId == id).Hp;
            var foes = s.Actors.Where(a => seen.Contains(a.Id) && Hp(a.Id) > 0).ToArray();
            var spent = s.WorldIntervals.Single(i => i.ActorId == thief).ActionSpent;
            var hidden = SourceThiefRules.AttemptedHide(s);
            var vanished = SourceThiefRules.Vanished(s);
            var wounded = s.Lives.Any(l => l.ActorId == thief && l.Hp * 2 <= l.MaximumHp);
            bool Near(ActorState a, int x, int y) => SourceApproachSpatial.WithinCell(s,a,x,y,5);
            long Gap(ActorState a, int x, int y) => WorldSpatialQueries.DistanceInCells(x,y,a.X,a.Y);
            int Risk(int x, int y) => foes.Count(e => Near(e,x,y));
            var adjacent = Risk(self.X,self.Y);
            var paladin = s.Actors.FirstOrDefault(a => a.Id == CampfireSourceRosterContent.Paladin && ActorLifeRules.CanAct(s,a.Id));
            bool Rear(ActorState a) => paladin != null && !Near(paladin,a.X,a.Y);
            bool Assisted(ActorState a) => ThreatensCompanion(s,thief,a.Id);
            bool Safe(Command c) => !CampfireHazardProfile.IsCell(s,c.X,c.Y) && !ReturningToCell(s,thief,c);
            bool shelter = CampfireShelterProfile.IsSelected(s);
            bool hurt = shelter && s.Lives.Any(l => l.ActorId == thief && l.Hp < l.MaximumHp);
            bool raid = hurt && CampfireRampartProfile.IsSelected(s);
            bool Supported(int x,int y) => s.Actors.Any(a => a.Id != thief && CampfireSourceScenario.Party.Contains(a.Id)
                && ActorLifeRules.CanAct(s,a.Id) && Gap(a,x,y) <= 2);
            bool InSupport(Command c) => Supported(c.X,c.Y);
            var slips = choices.Where(c => c.Kind == CommandKind.UseCunningMovement && Safe(c)).ToArray();
            var strikes = choices.Where(c => c.Kind == CommandKind.AttackMeleeWeapon
                    && c.Combat.WeaponAbility == CharacterAbility.Dexterity
                    && c.Combat.Knockout == AttackKnockoutMode.OrdinaryOutcome).ToArray();
            // The Team guide recalled the Thief on the second contact.
            // Flank keeps his independent approach and escape priorities
            // until the Paladin is wounded or no longer standing.
            var team = CampfireTeamProfile.IsSelected(s) && !CampfireFlankProfile.IsSelected(s);
            // Read only visible contacts. Do not wait for the second wave
            // to damage the Paladin before helping to split it.
            var surrounded = team && paladin != null && foes.Count(e => Near(paladin,e.X,e.Y)) >= 2;
            var pressured = surrounded || paladin == null || s.Lives.Any(l => l.ActorId == paladin.Id && l.Hp * 2 <= l.MaximumHp);
            bool screen = paladin != null && pressured && CampfireBastionProfile.IsSelected(s);
            // Vanish by itself cannot shake a known location. Pair it with
            // a paid Hide while crossing to a new flank, unless a companion
            // is close enough for an immediate supported strike.
            if (!spent && !hidden && adjacent == 0 && strikes.Length == 0 && foes.Length > 0
                && (wounded || !foes.Any(a => Gap(a,self.X,self.Y) <= 3 && Assisted(a))))
            {
                if (!vanished && (wounded || foes.Any(Rear)) && Find(CommandKind.UseVanish) is Command veil) return veil;
                if ((vanished || !foes.Any(a => Gap(a,self.X,self.Y) <= 3))
                    && Find(CommandKind.Hide) is Command hide) return hide;
            }
            if (foes.Length == 0)
                return spent ? null : strikes.FirstOrDefault() ?? NextStep(s,thief,choices,seen);

            if (spent)
            {
                if (adjacent == 0 || vanished || hidden) return null;
                // Break contact to an outside lane, close enough to come back.
                // Prefer real sight breaks to withdrawing into an open crowd.
                var exit = slips.Where(c => Risk(c.X,c.Y) == 0)
                    .OrderByDescending(c => foes.Any(e => CampfireTacticalProfile.Cover(s,c.X,c.Y,e.X,e.Y) == CombatCover.Total))
                    .ThenByDescending(c => team && (wounded || pressured || adjacent > 1) && InSupport(c))
                    .ThenByDescending(c => foes.Any(e => Rear(e) && Gap(e,c.X,c.Y) == 2))
                    .ThenBy(c => Math.Abs(foes.Min(e => Gap(e,c.X,c.Y)) - (wounded ? 3 : 2)))
                    .ThenBy(c => c.X).ThenBy(c => c.Y).FirstOrDefault();
                if (exit != null) return exit;
                // After a flank, a normal step can restore support without
                // breaking contact or entering another opponent's reach.
                // The Thief may be unhurt while the Paladin needs support.
                if ((raid || screen) && adjacent == 1 && !Supported(self.X,self.Y))
                {
                    var regroup = choices.Where(c => c.Kind == CommandKind.TacticalStep && Safe(c)
                        && InSupport(c) && Risk(c.X,c.Y) == 1
                        && foes.Any(e => Near(e,self.X,self.Y) && Near(e,c.X,c.Y)))
                        .OrderBy(c => c.X).ThenBy(c => c.Y).FirstOrDefault();
                    if (regroup != null) return regroup;
                }
                // A delayed wound can break Vanish before the next attack.
                // Keep it for the approach unless we need immediate protection.
                return adjacent > 1 || wounded ? Find(CommandKind.UseVanish) : null;
            }

            var feinted = s.SourceFeints.LastOrDefault(f => f.TurnOrdinal == s.Encounter.TurnOrdinal);
            var promised = strikes.FirstOrDefault(c => c.Target == feinted?.TargetId);
            if (promised != null) return promised;
            var ranked = foes.OrderByDescending(e => pressured && Assisted(e)).ThenByDescending(e => Hp(e.Id) <= 10)
                .ThenByDescending(Rear).ThenByDescending(Assisted)
                .ThenBy(e => Hp(e.Id)).ThenBy(e => e.Id,StringComparer.Ordinal).ToArray();
            var target = ranked.FirstOrDefault(e => strikes.Any(c => c.Target == e.Id));
            // Stay on a weakened threat already in reach before switching
            // to a fresh isolated victim. Never override the plan or a Feint.
            if (shelter && target != null && !Assisted(target) && Hp(target.Id) > 10)
                target = ranked.FirstOrDefault(e => Assisted(e) && strikes.Any(c => c.Target == e.Id)
                    && s.Lives.Any(l => l.ActorId == e.Id && l.Hp * 3 <= l.MaximumHp)) ?? target;
            if (target != null)
            {
                var strike = strikes.First(c => c.Target == target.Id);
                // At full health, help a pressured front line by circling the
                // same foe for a pincer. Budget both steps and require a
                // nearby return option. Recheck all offers after each action.
                if (screen && !hurt && adjacent == 1 && !Supported(self.X,self.Y)
                    && !CampfirePositionRules.Pincer(s,thief,target.Id,false)
                    && TestOnlyClubAttackPolicy.RemainingMovement(s,thief) >= new RuleQuantity(10))
                {
                    var safe = choices.Where(c => c.Kind == CommandKind.TacticalStep && Safe(c)
                        && Near(target,c.X,c.Y) && Risk(c.X,c.Y) == 1).ToArray();
                    var pivot = safe.Where(c => CampfirePositionRules.Potential(s,thief,target.Id,false,c.X,c.Y)
                            && safe.Any(o => InSupport(o) && WorldSpatialQueries.DistanceInCells(c.X,c.Y,o.X,o.Y) == 1))
                        .OrderBy(c => c.X).ThenBy(c => c.Y).FirstOrDefault();
                    if (pivot != null) return pivot;
                }
                // Circle one visible opponent when Cunning Movement is
                // available. Recheck the strike and exit after the step.
                if (raid && adjacent == 1 && Supported(self.X,self.Y)
                    && !CampfirePositionRules.Pincer(s,thief,target.Id,false)
                    && slips.Any(c => Risk(c.X,c.Y) == 0)
                    && !s.TacticalMoves.Any(x => x.ActorId == thief && x.TurnOrdinal == s.Encounter.TurnOrdinal))
                {
                    var circle = choices.Where(c => c.Kind == CommandKind.TacticalStep && Safe(c)
                        && Near(target,c.X,c.Y) && Risk(c.X,c.Y) == 1
                        && CampfirePositionRules.Potential(s,thief,target.Id,false,c.X,c.Y))
                        .OrderByDescending(InSupport).ThenBy(c => c.X).ThenBy(c => c.Y).FirstOrDefault();
                    if (circle != null) return circle;
                }
                // Coat only a weapon ready for this attack. Respect an existing
                // coating, a withheld Bonus Action and every native dose check.
                var coat = choices.Where(c => c.Kind == CommandKind.ApplyPreparedPoison && c.Target == strike.Combat.WeaponId)
                    .OrderByDescending(c => s.SourcePoison.Doses.Any(d => d.Id == c.PoisonApply.DoseId && d.RecipeId == "poison.venombite"))
                    .ThenBy(c => c.PoisonApply.DoseId,StringComparer.Ordinal).FirstOrDefault();
                // A second coating or a Feint can pin us in melee for a full
                // enemy turn. Keep a clear escape when alone and exposed.
                if (!vanished && (wounded || !Assisted(target)) && slips.Any(c => Risk(c.X,c.Y) == 0))
                    return strike;
                if (coat != null && Hp(target.Id) > 10 && adjacent == 1 && (!wounded || vanished)) return coat;
                if (!(vanished && hidden) && !Assisted(target) && adjacent == 1 && !wounded)
                {
                    var feint = choices.FirstOrDefault(c => c.Kind == CommandKind.UseFeint && c.Target == target.Id
                        && c.X == (int)CharacterAbility.Dexterity);
                    if (feint != null) return feint;
                }
                return strike;
            }

            if (strikes.Length > 0) return strikes.First();
            if (adjacent > 0) return !vanished && wounded ? Find(CommandKind.UseVanish) : null;
            // Approach the exposed edge, one legal step at a time. Reassess
            // after each move. No path may assume a future enemy position.
            // While Cunning Movement recharges, favor a nearby joint attack
            // under active Covering Fire. The Soldier's effect is not a bonus
            // to this strike. Normal visibility and approach rules still apply.
            var covered = shelter && SourceThiefRules.CunningRecharge(s) > 0
                ? ranked.FirstOrDefault(e => Gap(e,self.X,self.Y) <= 3 && Assisted(e)
                    && s.SoldierTacticalEffects.Any(x => x.SourceActorId == CampfireSourceRosterContent.Soldier
                        && x.TargetActorId == e.Id && x.Status == SoldierTacticalEffectStatus.Active
                        && x.Kind == SoldierTacticalEffectKind.CoveringFire))
                : null;
            var mark = covered ?? ranked.Where(a => Gap(a,self.X,self.Y) <= 4)
                .OrderByDescending(e => pressured && Assisted(e)).ThenByDescending(Rear)
                .ThenBy(e => Gap(e,self.X,self.Y)).FirstOrDefault() ?? ranked[0];
            var steps = choices.Where(c => c.Kind == CommandKind.TacticalStep && Safe(c)
                && Gap(mark,c.X,c.Y) < Gap(mark,self.X,self.Y)
                && (Risk(c.X,c.Y) == 0 || Near(mark,c.X,c.Y))).ToArray();
            // Favor a pincer with support, or with another offered square
            // one step away that preserves contact and restores support.
            // The second step still needs fresh admission after the strike.
            bool CanReturn(Command c) => TestOnlyClubAttackPolicy.RemainingMovement(s,thief) >= new RuleQuantity(10)
                && steps.Any(o => InSupport(o) && Near(mark,o.X,o.Y) && Risk(o.X,o.Y) == 1
                    && WorldSpatialQueries.DistanceInCells(c.X,c.Y,o.X,o.Y) == 1);
            bool Pincer(Command c) => Near(mark,c.X,c.Y)
                && CampfirePositionRules.Potential(s,thief,mark.Id,false,c.X,c.Y);
            var flank = steps.OrderBy(c => Risk(c.X,c.Y))
                .ThenByDescending(c => raid && Pincer(c) && (InSupport(c) || CanReturn(c)))
                .ThenByDescending(c => hurt && Near(mark,c.X,c.Y) && InSupport(c))
                .ThenByDescending(Pincer)
                .ThenBy(c => c.X).ThenBy(c => c.Y).FirstOrDefault();
            if (flank != null && Risk(flank.X,flank.Y) <= 1) return flank;
            var cross = slips.Where(c => Near(mark,c.X,c.Y) && Risk(c.X,c.Y) == 1)
                .OrderByDescending(c => CampfirePositionRules.Potential(s,thief,mark.Id,false,c.X,c.Y))
                .ThenBy(c => c.X).ThenBy(c => c.Y).FirstOrDefault();
            if (cross != null) return cross;
            if (flank != null && !vanished && Find(CommandKind.UseVanish) is Command vanish) return vanish;
            return flank ?? NextStep(s,thief,choices,seen) ?? (!hidden && !vanished ? Find(CommandKind.Hide) : null);
        }
    }
}
#endif
