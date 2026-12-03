#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Authored melee bootstrap, not complete class or bestiary content. The campfire
    /// is presentation only. Uses the existing numerical character, club, floor and life rules.
    /// The order is an explicitly supplied resolved fixture order, not an initiative procedure.</summary>
    public static class CampfireAmbushScenario
    {
        public const string Id = "TEST_ONLY.campfire-ambush-v1";
        public static IReadOnlyList<string> Party { get; } = Array.AsReadOnly(new[] {
            TestOnlyPolicy.ActorId, TestOnlyPolicy.CompanionId, "TEST_ONLY.camp-party-3", "TEST_ONLY.camp-party-4" });
        public static IReadOnlyList<string> Enemies { get; } = Array.AsReadOnly(new[] {
            AdditionalTacticalActor.Id, "TEST_ONLY.camp-enemy-2", "TEST_ONLY.camp-enemy-3",
            "TEST_ONLY.camp-enemy-4", "TEST_ONLY.camp-enemy-5", "TEST_ONLY.camp-enemy-6" });
        public static TestOnlySharedWorldPolicy CreatePolicy(uint seed = 1)
            => new TestOnlySharedWorldPolicy(new SharedCombatFixture(seed: seed)).EnableCampfireAmbush();
        internal static string[] Order => Party.Concat(Enemies).ToArray();
        internal static readonly int[,] Starts = {
            {0,0}, {1,0}, {2,0}, {3,0}, {4,2}, {3,2}, {3,4}, {4,3}, {2,3}, {2,2}
        };
        public static Authority PlayerAuthority() => new Authority("TEST_ONLY.camp-player", Party, false, true, Party, Party);
        public static Authority EnemyAuthority() => new Authority("TEST_ONLY.camp-enemies", Enemies, false, true, Enemies, Enemies);
    }

    public sealed partial class TestOnlySharedWorldPolicy
    {
        private bool campfireAmbush;
        internal TestOnlySharedWorldPolicy EnableCampfireAmbush()
        {
            if (initializationStarted || campfireAmbush || SelectedSchema != Snapshot.CalendarCombatSchema)
                throw new InvalidOperationException("Campfire requires a fresh ordinary connected combat profile.");
            campfireAmbush = true;
            ContentFingerprint = "TEST_ONLY.campfire-v1-" + TestOnlyContentManifest.Hash(ContentFingerprint + "|" + CampfireAmbushScenario.Id);
            return this;
        }
        private void InitializeCampfireActors(Snapshot s)
        {
            if (!campfireAmbush) return;
            var character = s.Characters.Single(x => x.ActorId == TestOnlyPolicy.ActorId);
            var life = s.Lives.Single(x => x.ActorId == TestOnlyPolicy.ActorId);
            var ids = CampfireAmbushScenario.Order;
            for (int i = 0; i < ids.Length; i++)
            {
                string id = ids[i]; int x = CampfireAmbushScenario.Starts[i,0], y = CampfireAmbushScenario.Starts[i,1];
                var actor = s.Actors.SingleOrDefault(a => a.Id == id);
                if (actor == null)
                {
                    actor = new ActorState { Id = id };
                    s.Actors = s.Actors.Concat(new[] { actor }).ToArray();
                    s.Characters = s.Characters.Concat(new[] { new ActorCharacterRecord(id, character.ProfileId, character.Abilities, character.Levels) }).ToArray();
                    s.Lives = s.Lives.Concat(new[] { ActorLifeRules.Record(id, ActorLifeRules.Read(life), false) }).ToArray();
                    s.ActorMovement = s.ActorMovement.Concat(new[] { new ActorMovementRecord(id, 30) }).ToArray();
                    s.TacticalActors = s.TacticalActors.Concat(new[] { new ActorTacticalRecord(id) }).ToArray();
                    s.Conditions = s.Conditions.Concat(new[] { new ConditionJournal(ConditionHistory.PolicyId, id, new ConditionStamp(s.RuleClock)) }).ToArray();
                    s.Clubs = s.Clubs.Concat(new[] { new ClubInstance("camp.club." + id, TestOnlyClubAttackPolicy.ClubProfile, id, id, id, x, y) }).ToArray();
                }
                actor.X = x; actor.Y = y;
                var club = s.Clubs.Single(c => c.OwnerId == id);
                s.Clubs = s.Clubs.Select(c => c.Id == club.Id ? new ClubInstance(c.Id, c.ProfileId, id, id, id, x, y) : c).ToArray();
                s.Lives = s.Lives.Select(l => l.ActorId == id ? ActorLifeRules.Record(id, ActorLifeRules.Read(l), l.Prone, new[] { club.Id }) : l).ToArray();
            }
            var allies = new List<TacticalAllyRecord>();
            foreach (var side in new[] { CampfireAmbushScenario.Party, CampfireAmbushScenario.Enemies })
                for (int i = 0; i < side.Count; i++) for (int j = i + 1; j < side.Count; j++)
                    allies.Add(new TacticalAllyRecord(side[i], side[j]));
            s.TacticalAllies = allies.ToArray();
        }
    }
}
#endif
