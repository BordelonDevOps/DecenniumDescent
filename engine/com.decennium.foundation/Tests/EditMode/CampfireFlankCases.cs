#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Linq;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void CheckCampfireFlankProfiles()
        {
            const uint seed = 14;
            var prior = new CampfireSourceSession(seed:seed, team:true);
            var flank = new CampfireSourceSession(seed:seed, flank:true);
            var fresh = flank.Capture();
            Require(fresh.TestOnly && CampfireFlankProfile.IsSelected(fresh)
                && CampfireTeamProfile.IsSelected(fresh) && CampfireSentinelProfile.IsSelected(fresh)
                && !CampfireFlankProfile.IsSelected(prior.Capture())
                && !flank.Save().SequenceEqual(prior.Save()), "Party tactics lost their save boundary.");
            foreach (var game in new[] { prior, flank })
            {
                var bytes = game.Save();
                var restored = CampfireSourceSession.LoadPlayerSnapshot(new SnapshotCodec().Decode(bytes));
                var replay = new CampfireSourceSession(seed:seed, saved:bytes, flank:true, fullReplay:true);
                Require(bytes.SequenceEqual(restored.Save()) && bytes.SequenceEqual(replay.Save())
                    && CampfireFlankProfile.IsSelected(replay.Capture()) == (game == flank),
                    "Loading or replay changed the selected party tactics.");
            }
        }

        // Model a refusal on a detached projection. The guide does not own
        // admission or the ally's answer. It should use the recorded answer.
        private static void CheckCampfireFlankRefusal()
        {
            const string soldier = SentinelActor, ally = CampfireSourceRosterContent.Cleric;
            foreach (bool flank in new[] { false, true })
            {
                var policy = flank ? CampfireSourceScenario.CreateFlankPolicy(210) : CampfireSourceScenario.CreateTeamPolicy(210);
                var sim = SentinelOpening(policy, true);
                var original = Bytes(sim);
                var s = sim.Capture();
                var self = s.Actors.Single(a => a.Id == soldier);
                var cleric = s.Actors.Single(a => a.Id == ally);
                var foe = s.Actors.First(a => CampfireSourceScenario.Enemies.Contains(a.Id)
                    && Math.Abs(self.X - a.X) <= 1 && Math.Abs(self.Y - a.Y) <= 1);
                cleric.X = foe.X == self.X ? self.X - 1 : foe.X;
                cleric.Y = foe.X == self.X ? self.Y : foe.Y == self.Y ? self.Y - 1 : self.Y;
                s.WorldIntervals = s.WorldIntervals.Select(x => x.ActorId == soldier ? x.PayAction() : x).ToArray();
                var turn = s.Encounter.CurrentTurnId;
                var offer = new Command("test.flank.step", soldier, s.Revision, CommandKind.OfferCommandStep,
                    ally, combat:new CombatRequest(turn,"test.action"));
                var end = EntryOptions(policy,sim,soldier).Single(c => c.Kind == CommandKind.EndRegularTurn);
                var choices = new[] { offer, end };
                Command Pick() => CampfirePartyGuide.CombatAction(s,soldier,choices);
                Require(Pick() == offer, "A first support offer was suppressed.");
                CommandStepOfferRecord Decline(string recipient) => new CommandStepOfferRecord(
                    "test.prior", "test.action", turn, soldier, recipient, s.Encounter.TurnOrdinal,
                    (int)s.Encounter.Round-1, s.Revision-1, CommandStepOfferStatus.Declined, s.Revision, "test.no");
                s.CommandStepOffers = new[] { Decline(CampfireSourceRosterContent.Thief) };
                Require(Pick() == offer, "A different ally's refusal suppressed support.");
                s.CommandStepOffers = new[] { Decline(ally) };
                Require(Pick() == (flank ? end : offer) && Pick() == (flank ? end : offer)
                    && original.SequenceEqual(Bytes(sim)), "Refused Command Step loop or historical guide drift.");
            }
        }

        // A detached menu isolates the tactical choice. The Unity trials pay
        // the real Disengage and rediscover the actual movement options.
        private static void CheckCampfireFlankScreen()
        {
            const string actor = CampfireSourceRosterContent.Paladin;
            foreach (bool flank in new[] { false, true })
            {
                var policy = flank ? CampfireSourceScenario.CreateFlankPolicy(3) : CampfireSourceScenario.CreateTeamPolicy(3);
                var sim = BulwarkOpening(policy);
                var original = Bytes(sim);
                var s = sim.Capture();
                void At(string id, int x, int y)
                {
                    var token = s.Actors.Single(a => a.Id == id);
                    token.X = x;
                    token.Y = y;
                }
                At(actor,7,7);
                At(CampfireSourceRosterContent.Cleric,7,5);
                At(CampfireSourceRosterContent.Soldier,9,4);
                At(CampfireSourceRosterContent.Thief,5,11);
                var enemies = CampfireSourceScenario.Enemies;
                At(enemies[0],8,7);
                At(enemies[1],8,6);
                At(enemies[2],6,8);
                At(enemies[3],7,8);
                At(enemies[4],9,9);
                At(enemies[5],10,9);
                string turn = s.Encounter.CurrentTurnId;
                var pay = new Command("flank.pay",actor,s.Revision,CommandKind.Disengage,turn);
                var step = new Command("flank.move",actor,s.Revision,CommandKind.TacticalStep,turn,x:7,y:6);
                var end = new Command("flank.end",actor,s.Revision,CommandKind.EndRegularTurn,turn);
                Command Pick(params Command[] menu) => CampfirePartyGuide.CombatAction(s,actor,menu);
                Require(Pick(pay,step,end) == end, "Healthy Paladin paid for an unnecessary retreat.");
                s.Lives = s.Lives.Select(l => l.ActorId != actor ? l : new ActorLifeRecord(
                    actor,l.MaximumHp,l.MaximumHp/2,l.TemporaryHp,l.LinkedInjuries,false,false,l.UsesDeathSaves,
                    0,0,null,l.LastDeathTurn,false,l.HeldItems)).ToArray();
                Require(Pick(step,end) == end && Pick(pay,end) == end, "Shift requires both cost and viable destination.");
                Require(Pick(pay,step,end) == (flank ? pay : end) && Pick(end,step,pay) == (flank ? pay : end),
                    "Pincer relief ignored the guide, depended on option order or moved before payment.");
                const string cleric = CampfireSourceRosterContent.Cleric;
                void Reserve(int rp) => s.ResonancePools = s.ResonancePools.Select(r => r.ActorId != cleric ? r :
                    new ResonancePoolRecord(cleric,r.Maximum,rp,r.InitialFunding)).ToArray();
                Reserve(1);
                Require(Pick(pay,step,end) == end, "Paid to regroup without enough RP for a Healing Rite.");
                Reserve(2);
                Require(Pick(pay,step,end) == (flank ? pay : end), "Exact Rite cost failed to support regrouping.");
                At(enemies[3],10,10);
                Require(Pick(step,pay,end) == end && original.SequenceEqual(Bytes(sim)),
                    "Abandoned a smaller engagement or modified the live simulation.");
            }
        }
    }
}
#endif
