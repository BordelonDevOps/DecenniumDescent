#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        internal TestOnlySharedWorldPolicy EnableCampfireFlank()
        {
            if (initializationStarted || !ContentFingerprint.StartsWith(CampfireTeamProfile.Prefix, StringComparison.Ordinal))
                throw new InvalidOperationException("Flanking tactics require the complete Team fixture.");
            ContentFingerprint = CampfireFlankProfile.Prefix
                + TestOnlyContentManifest.Hash(ContentFingerprint + "|" + CampfireFlankProfile.Binding);
            return this;
        }
    }

    public static partial class CampfirePartyGuide
    {
        // Ally protection still takes precedence. Use the solo armor window
        // after a committed defense or swing once the Cleric cannot fund a Rite.
        private static bool ReserveStanceForBearer(Snapshot s)
        {
            const string cleric = CampfireSourceRosterContent.Cleric;
            const string paladin = CampfireSourceRosterContent.Paladin;
            bool depleted = !ActorLifeRules.CanAct(s, cleric)
                || s.ResonancePools.Any(r => r.ActorId == cleric && r.Current < 2);
            if (!depleted) return false;
            var turn = s.Encounter.TurnOrdinal;
            return s.SourceGuard?.TurnOrdinal == turn
                || s.MeleeAttacks.Any(a => a.AttackerId == paladin && a.TurnOrdinal == turn
                    && !a.Opportunity && EncounterHistory.InCurrent(s, a.Revision));
        }
    }
}
#endif
