#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Linq;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void CheckCampfireTeamProfiles()
        {
            const uint seed = 14;
            var prior = new CampfireSourceSession(seed:seed, shade:true);
            var team = new CampfireSourceSession(seed:seed, team:true);
            var fresh = team.Capture();
            Require(fresh.TestOnly && CampfireTeamProfile.IsSelected(fresh)
                && CampfireShadeProfile.IsSelected(fresh) && CampfireSentinelProfile.IsSelected(fresh)
                && !CampfireTeamProfile.IsSelected(prior.Capture())
                && !team.Save().SequenceEqual(prior.Save()), "Party tactics lost their save boundary.");
            foreach (var game in new[] { prior, team })
            {
                var bytes = game.Save();
                var restored = CampfireSourceSession.LoadPlayerSnapshot(new SnapshotCodec().Decode(bytes));
                var replay = new CampfireSourceSession(seed:seed, saved:bytes, team:true, fullReplay:true);
                Require(bytes.SequenceEqual(restored.Save()) && bytes.SequenceEqual(replay.Save())
                    && CampfireTeamProfile.IsSelected(replay.Capture()) == (game == team),
                    "Loading or replay changed the selected party tactics.");
            }
        }

        private static void CheckCampfireTeamSidearm()
        {
            // Pure choice controls on detached projections of a native Soldier turn.
            // The full seed 14 continuation separately pays each command in play.
            const string id = SentinelActor;
            foreach (var team in new[] { false, true })
            {
                var policy = team ? CampfireSourceScenario.CreateTeamPolicy(210) : CampfireSourceScenario.CreateShadePolicy(210);
                var sim = SentinelOpening(policy, true);
                var prior = Bytes(sim);
                var choices = EntryOptions(policy,sim,id);
                var release = choices.First(c => c.Kind == CommandKind.HandleMeleeWeapon
                    && c.Target == CampfireSourceRosterContent.SoldierWeaponId && c.Inventory.Handling == HandlingKind.Drop);
                var end = choices.Single(c => c.Kind == CommandKind.EndRegularTurn);
                var menu = new[] { end, release };
                foreach (bool loaded in new[] { false, true })
                foreach (bool reserve in new[] { false, true })
                {
                    var s = sim.Capture();
                    if (!loaded)
                        s.RepeatingCrossbows = s.RepeatingCrossbows.Select(b => b.OwnerId == id
                            ? b.WithMagazine(Array.Empty<string>()) : b).ToArray();
                    if (!reserve)
                        s.AmmunitionLots = s.AmmunitionLots.Select(l => l.OwnerId == id ? l.WithAvailable(0) : l).ToArray();
                    var expected = team && !loaded && !reserve ? release : end;
                    Require(CampfirePartyGuide.CombatAction(s,id,menu) == expected
                        && CampfirePartyGuide.CombatAction(s,id,menu.Reverse().ToArray()) == expected
                        && CampfirePartyGuide.CombatAction(s,id,new[] { end }) == end,
                        "Bow release must require the new guide, actual exhaustion and an available command.");
                    if (!team || loaded || reserve) continue;
                    var step = choices.First(c => c.Kind == CommandKind.TacticalStep);
                    var stranded = new[] { release, step, end };
                    s.PortableEquipment = s.PortableEquipment.Select(i => i.OwnerId == id
                        && i.ProfileId == "simple-melee-weapons.dagger"
                        ? i.With(placement:PortablePlacement.Ground,groundX:0,groundY:0) : i).ToArray();
                    Require(CampfirePartyGuide.CombatAction(s,id,stranded) == end,
                        "An inaccessible dagger must not trigger a bow drop or unarmed advance.");
                }
                Require(prior.SequenceEqual(Bytes(sim)), "Selecting a sidearm mutated the live turn.");
            }
        }
    }
}
#endif
