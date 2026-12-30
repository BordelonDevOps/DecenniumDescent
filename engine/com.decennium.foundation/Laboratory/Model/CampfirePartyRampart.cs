#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        internal TestOnlySharedWorldPolicy EnableCampfireRampart()
        {
            if (initializationStarted || !ContentFingerprint.StartsWith(CampfireShelterProfile.Prefix, StringComparison.Ordinal))
                throw new InvalidOperationException("Pincer positioning requires the complete Shelter fixture.");
            ContentFingerprint = CampfireRampartProfile.Prefix
                + TestOnlyContentManifest.Hash(ContentFingerprint + "|" + CampfireRampartProfile.Binding);
            return this;
        }
    }

    public static partial class CampfirePartyGuide
    {
        // Conserve a self-heal while screening an exhausted Cleric against
        // one healthy opponent. Keep emergency recovery and ally aid first.
        private static bool HoldShieldLine(Snapshot s, HashSet<string> seen)
        {
            const string owner = CampfireSourceRosterContent.Paladin;
            const string cleric = CampfireSourceRosterContent.Cleric;
            if (s.Lives.Single(l => l.ActorId == owner).Hp <= 5 || SourceProtectiveRules.ShieldBonus(s) <= 0
                || !ActorLifeRules.CanAct(s,cleric) || SourceApproachSpatial.DistanceFeet(s,owner,cleric) > new RuleQuantity(5)
                || !ObservationGeometry.LineOfEffectClear(s,owner,cleric)
                || !s.ResonancePools.Any(r => r.ActorId == cleric && r.Current < 2)) return false;
            if (s.SourceGuard != null && !s.Encounter.ObservedOrdinals.Any(i => i > s.SourceGuard.TurnOrdinal
                && i < s.Encounter.TurnOrdinal && s.Encounter.ActorAt(i) == owner)) return false;
            var contacts = s.Lives.Where(l => seen.Contains(l.ActorId) && ActorLifeRules.CanAct(s,l.ActorId)
                && SourceApproachSpatial.DistanceFeet(s,owner,l.ActorId) <= new RuleQuantity(5)).ToArray();
            return contacts.Length == 1 && contacts[0].Hp * 2 >= contacts[0].MaximumHp;
        }
    }
}
#endif
