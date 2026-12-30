#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Linq;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void CheckCampfireBastionProfiles()
        {
            const uint seed = 14;
            var prior = new CampfireSourceSession(seed:seed, rampart:true);
            var bastion = new CampfireSourceSession(seed:seed, bastion:true);
            var fresh = bastion.Capture();
            Require(fresh.TestOnly && CampfireBastionProfile.IsSelected(fresh)
                && CampfireRampartProfile.IsSelected(fresh) && CampfireSentinelProfile.IsSelected(fresh)
                && !CampfireBastionProfile.IsSelected(prior.Capture())
                && !bastion.Save().SequenceEqual(prior.Save()), "Party tactics lost their save boundary.");
            foreach (var game in new[] { prior, bastion })
            {
                var bytes = game.Save();
                var restored = CampfireSourceSession.LoadPlayerSnapshot(new SnapshotCodec().Decode(bytes));
                var replay = new CampfireSourceSession(seed:seed, saved:bytes, bastion:true, fullReplay:true);
                Require(bytes.SequenceEqual(restored.Save()) && bytes.SequenceEqual(replay.Save())
                    && CampfireBastionProfile.IsSelected(replay.Capture()) == (game == bastion),
                    "Loading or replay changed the selected party tactics.");
            }
        }

        // Rank detached command menus after genuine setup. The fresh combat
        // trials exercise admission, costs, consequences and replay separately.
        private static void CheckCampfireBastionChoices()
        {
            const string actor = CampfireSourceRosterContent.Paladin;
            foreach (bool bastion in new[] { false, true })
            {
                var policy = bastion ? CampfireSourceScenario.CreateBastionPolicy(3) : CampfireSourceScenario.CreateRampartPolicy(3);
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
                var end = new Command("bastion.end",actor,s.Revision,CommandKind.EndRegularTurn,turn);
                Command Pick(params Command[] menu) => CampfirePartyGuide.CombatAction(s,actor,menu);
                void Health(string id,int hp) => s.Lives = s.Lives.Select(l => l.ActorId != id ? l :
                    new ActorLifeRecord(id,l.MaximumHp,hp,l.TemporaryHp,l.LinkedInjuries,false,false,l.UsesDeathSaves,
                        0,0,null,l.LastDeathTurn,false,l.HeldItems)).ToArray();

                const string thief = CampfireSourceRosterContent.Thief;
                const string cleric = CampfireSourceRosterContent.Cleric;
                Health(actor,18);
                Health(thief,29);
                Command Aid(string id,params SmiteHealingAllocation[] split) =>
                    new Command(id,actor,s.Revision,CommandKind.AllocateMercifulSmiteHealing,"pending",
                        smiteHealing:new SmiteHealingRequest(split));
                var shared=Aid("a",new SmiteHealingAllocation(actor,1),new SmiteHealingAllocation(thief,2));
                var bearer=Aid("b",new SmiteHealingAllocation(actor,3));
                Require(Pick(bearer,shared)==(bastion?bearer:shared) && Pick(shared,bearer)==Pick(bearer,shared),
                    "Smite allocation lost the injured bearer preference or the saved guide.");
                Health(actor,21);
                Require(Pick(shared,bearer)==shared,"Overrode a healthy front line.");
                Health(actor,18);
                Health(thief,0);
                Require(Pick(bearer,shared)==shared,"Self-care displaced aid to a fallen companion.");
                Health(thief,35);

                At(actor,7,7);
                At(cleric,7,6);
                At(thief,9,9);
                At(CampfireSourceRosterContent.Soldier,5,5);
                At(enemies[0],9,7);
                foreach(var foe in enemies.Skip(1)) Health(foe,0);
                var step = new Command("bastion.close",actor,s.Revision,CommandKind.TacticalStep,turn,x:8,y:7);
                Require(Pick(step,end)==step,"Refused to approach with an Action ready.");
                s.WorldIntervals=s.WorldIntervals.Select(i=>i.ActorId==actor?i.PayAction():i).ToArray();
                Require(Pick(step,end)==(bastion?end:step) && Pick(end,step)==Pick(step,end),
                    "Missed a supported stop or changed a historical approach.");
                At(thief,9,8);
                Require(Pick(end,step)==step,"Abandoned a companion already in melee.");
                At(thief,9,9);
                Health(thief,10);
                Require(Pick(end,step)==step && original.SequenceEqual(Bytes(sim)),
                    "Abandoned a wounded ally or changed the simulation.");
            }
            CheckCampfireBastionSupport();
        }

        private static void CheckCampfireBastionSupport()
        {
            const string thief = ShadeActor, soldier = CampfireSourceRosterContent.Soldier;
            var foes = CampfireSourceScenario.Enemies;
            foreach (bool bastion in new[] { false, true })
            {
                var policy = bastion ? CampfireSourceScenario.CreateBastionPolicy(1) : CampfireSourceScenario.CreateRampartPolicy(1);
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
                const string front = CampfireSourceRosterContent.Paladin;
                At(front,7,6);
                At(CampfireSourceRosterContent.Cleric,7,5);
                At(soldier,10,5);
                At(thief,9,9);
                At(foes[0],10,9);
                foreach(var foe in foes.Skip(1)) Health(foe,0);
                Health(front,11);

                string turn=s.Encounter.CurrentTurnId;
                Command Step(int x,int y) => new Command("bastion.step."+x+"."+y,thief,s.Revision,
                    CommandKind.TacticalStep,turn,x:x,y:y);
                Command Pick(params Command[] menu) => CampfirePartyGuide.CombatAction(s,thief,menu);
                var end=new Command("bastion.end",thief,s.Revision,CommandKind.EndRegularTurn,turn);
                At(front,10,7);
                At(soldier,9,6);
                At(thief,9,10);
                var attack=new Command("bastion.strike",thief,s.Revision,CommandKind.AttackMeleeWeapon,foes[0],
                    combat:new CombatRequest(turn,"camp.party.thief.dagger.1",weaponAbility:CharacterAbility.Dexterity,weaponGripHands:1,
                        knockout:AttackKnockoutMode.OrdinaryOutcome));
                var pivot=Step(10,10);
                var support=Step(9,9);
                Require(Pick(attack,pivot,support)==(bastion?pivot:attack)
                    && Pick(support,pivot,attack)==Pick(attack,pivot,support),
                    "Lost a supported pincer or changed a prior policy.");
                Require(Pick(attack,pivot)==attack,"Planned a pincer without a return option.");
                At(front,7,6);
                At(soldier,10,5);
                At(thief,9,9);
                s.WorldIntervals=s.WorldIntervals.Select(i=>i.ActorId==thief?i.PayAction():i).ToArray();
                var regroup=Step(9,8);
                var leave=Step(8,8);
                Require(Pick(regroup,end)==(bastion?regroup:end) && Pick(end,regroup)==Pick(regroup,end),
                    "Did not restore support or changed the historical choice.");
                Require(Pick(leave,end)==end,"Broke reach with a normal step.");
                Health(foes[1],30);
                At(foes[1],8,7);
                Require(Pick(regroup,end)==end,"Stepped into a second enemy.");
                Health(foes[1],0);
                Health(front,21);
                Require(Pick(regroup,end)==end && original.SequenceEqual(Bytes(sim)),
                    "An uninjured Thief regrouped without pressure or changed the simulation.");
            }
        }
    }
}
#endif
