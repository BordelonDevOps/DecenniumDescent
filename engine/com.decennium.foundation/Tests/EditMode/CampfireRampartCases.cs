#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Linq;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void CheckCampfireRampartProfiles()
        {
            const uint seed = 14;
            var prior = new CampfireSourceSession(seed:seed, shelter:true);
            var rampart = new CampfireSourceSession(seed:seed, rampart:true);
            var fresh = rampart.Capture();
            Require(fresh.TestOnly && CampfireRampartProfile.IsSelected(fresh)
                && CampfireShelterProfile.IsSelected(fresh) && CampfireSentinelProfile.IsSelected(fresh)
                && !CampfireRampartProfile.IsSelected(prior.Capture())
                && !rampart.Save().SequenceEqual(prior.Save()), "Party tactics lost their save boundary.");
            foreach (var game in new[] { prior, rampart })
            {
                var bytes = game.Save();
                var restored = CampfireSourceSession.LoadPlayerSnapshot(new SnapshotCodec().Decode(bytes));
                var replay = new CampfireSourceSession(seed:seed, saved:bytes, rampart:true, fullReplay:true);
                Require(bytes.SequenceEqual(restored.Save()) && bytes.SequenceEqual(replay.Save())
                    && CampfireRampartProfile.IsSelected(replay.Capture()) == (game == rampart),
                    "Loading or replay changed the selected party tactics.");
            }
        }

        // Rank detached command menus after genuine setup. The fresh combat
        // trials exercise admission, costs, consequences and replay separately.
        private static void CheckCampfireRampartChoices()
        {
            const string actor = CampfireSourceRosterContent.Paladin;
            foreach (bool rampart in new[] { false, true })
            {
                var policy = rampart ? CampfireSourceScenario.CreateRampartPolicy(3) : CampfireSourceScenario.CreateShelterPolicy(3);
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
                var pay = new Command("rampart.pay",actor,s.Revision,CommandKind.Disengage,turn);
                var step = new Command("rampart.move",actor,s.Revision,CommandKind.TacticalStep,turn,x:7,y:6);
                var end = new Command("rampart.end",actor,s.Revision,CommandKind.EndRegularTurn,turn);
                Command Pick(params Command[] menu) => CampfirePartyGuide.CombatAction(s,actor,menu);
                Require(Pick(pay,step,end) == end, "Healthy Paladin paid for an unnecessary retreat.");
                void Health(string id,int hp) => s.Lives = s.Lives.Select(l => l.ActorId != id ? l :
                    new ActorLifeRecord(id,l.MaximumHp,hp,l.TemporaryHp,l.LinkedInjuries,false,false,l.UsesDeathSaves,
                        0,0,null,l.LastDeathTurn,false,l.HeldItems)).ToArray();
                const string cleric = CampfireSourceRosterContent.Cleric;
                void Reserve(int rp) => s.ResonancePools = s.ResonancePools.Select(r => r.ActorId != cleric ? r :
                    new ResonancePoolRecord(cleric,r.Maximum,rp,r.InitialFunding)).ToArray();
                Health(actor,24);
                Require(Pick(step,end) == end && Pick(pay,end) == end, "Need both Disengage and a legal destination.");
                Require(Pick(step,pay,end) == (rampart ? pay : end) && Pick(pay,end,step) == Pick(step,pay,end),
                    "Early pincer relief must retain two contacts and pay first.");
                Reserve(1);
                Require(Pick(step,pay,end) == end, "Disengaged without Rite funding.");
                Reserve(2);
                At(enemies[0],6,7);
                var thin = new Command("rampart.thin",actor,s.Revision,CommandKind.TacticalStep,turn,x:6,y:6);
                Require(Pick(thin,pay,end) == end, "Left a second contact early.");
                Health(actor,20);
                Require(Pick(thin,pay,end) == pay, "Lost the original half-health retreat.");
                At(cleric,7,6);
                At(enemies[0],5,7);
                At(enemies[1],10,7);
                At(enemies[2],5,8);
                Health(actor,9);
                Reserve(1);
                var guard = new Command("rampart.guard",actor,s.Revision,CommandKind.TakeGuard,turn);
                var touch = new Command("rampart.touch",actor,s.Revision,CommandKind.UseLayOnHands,actor,
                    layOnHands:new LayOnHandsRequest(LayOnHandsMode.Heal,1));
                Require(Pick(guard,touch,end) == (rampart ? guard : touch), "Missed single-contact defense.");
                Health(actor,5);
                Require(Pick(guard,touch,end) == touch, "Guard displaced emergency recovery.");
                Health(actor,9);
                At(enemies[2],6,8);
                Require(Pick(touch,guard,end) == touch && original.SequenceEqual(Bytes(sim)),
                    "Guard displaced self-healing against a group or changed the simulation.");
            }
            CheckCampfireRampartPincers();
        }

        private static void CheckCampfireRampartPincers()
        {
            const string thief = ShadeActor, soldier = CampfireSourceRosterContent.Soldier;
            var foes = CampfireSourceScenario.Enemies;
            foreach (bool rampart in new[] { false, true })
            {
                var policy = rampart ? CampfireSourceScenario.CreateRampartPolicy(1) : CampfireSourceScenario.CreateShelterPolicy(1);
                var sim = new Simulation(policy, policy.Initial(), ExecutionProfile.Laboratory, CommandVerification.VerifiedPrefix);
                EntryBegin(policy, sim, thief);
                var origin = sim.Capture().Actors.Single(a => a.Id == thief);
                ShadeWalk(policy, sim, thief, new string('E',9-origin.X) + new string('N',7-origin.Y));
                EntryCommit(sim, WardOption(policy, sim, thief, CommandKind.DeclareCampfireOpening,
                    c => c.CampfireOpening.Intent.Kind == CommandKind.AttackMeleeWeapon && c.CampfireOpening.Intent.Target == ""));
                WardUntil(policy, sim, thief, 1);
                var original = Bytes(sim);
                var s = sim.Capture();
                void At(string id, int x, int y)
                {
                    var token = s.Actors.Single(a => a.Id == id);
                    token.X = x;
                    token.Y = y;
                }
                void Health(string id, int hp) => s.Lives = s.Lives.Select(l => l.ActorId != id ? l :
                    new ActorLifeRecord(id,l.MaximumHp,hp,l.TemporaryHp,l.LinkedInjuries,false,false,l.UsesDeathSaves,
                        0,0,null,l.LastDeathTurn,false,l.HeldItems)).ToArray();
                At(CampfireSourceRosterContent.Paladin,7,7);
                At(CampfireSourceRosterContent.Cleric,7,5);
                At(soldier,10,3);
                At(thief,8,10);
                At(foes[0],5,6);
                At(foes[1],8,6);
                At(foes[2],5,7);
                At(foes[3],4,9);
                At(foes[4],7,8);
                At(foes[5],10,9);
                Health(thief,30);
                string turn = s.Encounter.CurrentTurnId;
                Command Step(int y) => new Command("rampart.step."+y,thief,s.Revision,CommandKind.TacticalStep,turn,x:9,y:y);
                Command Pick(params Command[] menu) => CampfirePartyGuide.CombatAction(s,thief,menu);
                var supported = Step(9);
                var flank = Step(10);
                Require(Pick(supported,flank) == (rampart ? flank : supported)
                    && Pick(flank,supported) == Pick(supported,flank), "Lost a supported return or ignored the original guide.");
                At(soldier,9,3);
                Require(Pick(flank,supported) == supported && original.SequenceEqual(Bytes(sim)),
                    "Awarded an unsupported angle without a real pincer or mutated the simulation.");
            }
        }
    }
}
#endif
