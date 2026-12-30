#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        internal TestOnlySharedWorldPolicy EnableCampfireTeam()
        {
            if (initializationStarted || !ContentFingerprint.StartsWith(CampfireShadeProfile.Prefix, StringComparison.Ordinal))
                throw new InvalidOperationException("Team tactics require the complete Shade fixture.");
            ContentFingerprint = CampfireTeamProfile.Prefix
                + TestOnlyContentManifest.Hash(ContentFingerprint + "|" + CampfireTeamProfile.Binding);
            return this;
        }
    }

    public static partial class CampfirePartyGuide
    {
        private static bool OutOfBolts(Snapshot s)
        {
            const string soldier = CampfireSourceRosterContent.Soldier;
            return s.RepeatingCrossbows.Any(b => b.Id == CampfireSourceRosterContent.SoldierWeaponId
                && b.OwnerId == soldier && b.LoadedBoltLots.Count == 0)
                && !s.AmmunitionLots.Any(a => a.OwnerId == soldier && a.AvailableQuantity > 0);
        }

        // This is the issued sidearm. Every change of grip, move and strike
        // needs its own offered command. Re-evaluate after each payment.
        private static Command SidearmAction(Snapshot s, Command[] choices, HashSet<string> seen)
        {
            const string soldier = CampfireSourceRosterContent.Soldier;
            var strike = choices.FirstOrDefault(c => c.Kind == CommandKind.AttackMeleeWeapon
                && c.Combat.Knockout == AttackKnockoutMode.OrdinaryOutcome
                && seen.Contains(c.Target) && ActorLifeRules.CanAct(s,c.Target));
            if (strike != null) return strike;
            if (SourceMeleeWeaponRules.HasReadySource(s,soldier))
                return NextStep(s,soldier,choices,seen);

            // Ownership alone is insufficient. Check the same physical access
            // and work claims as native handling before giving up the bow.
            var dagger = s.PortableEquipment.FirstOrDefault(i => i.OwnerId == soldier
                && i.CustodianId == soldier && i.ParentId == "" && i.ProfileId == "simple-melee-weapons.dagger");
            if (dagger == null || !PortableEquipmentRules.Accessible(s,soldier,dagger)
                || PortableEquipmentRules.HasPendingClaim(s,dagger)) return null;
            var ready = s.MeleeWeaponReadiness.FirstOrDefault(r => r.ItemId == dagger.Id);
            if (ready == null) return null;
            HandlingKind handling;
            if (ready.Kind == WeaponReadinessKind.BodyStowed && dagger.Placement == PortablePlacement.Carried)
                handling = HandlingKind.Retrieve;
            else if (ready.Kind == WeaponReadinessKind.Ground && dagger.Placement == PortablePlacement.Ground)
                handling = HandlingKind.Pickup;
            else return null;

            var take = choices.FirstOrDefault(c => c.Kind == CommandKind.HandleMeleeWeapon
                && c.Target == dagger.Id && c.Inventory.Handling == handling);
            if (take != null || TestOnlySharedWorldPolicy.SourceMeleeFreeHands(s,soldier) > 0) return take;
            return choices.FirstOrDefault(c => c.Kind == CommandKind.HandleMeleeWeapon
                && c.Target == CampfireSourceRosterContent.SoldierWeaponId && c.Inventory.Handling == HandlingKind.Drop);
        }
    }
}
#endif
