#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Linq;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void CheckCampfireShelterProfiles()
        {
            const uint seed = 14;
            var prior = new CampfireSourceSession(seed:seed, flank:true);
            var shelter = new CampfireSourceSession(seed:seed, shelter:true);
            var fresh = shelter.Capture();
            Require(fresh.TestOnly && CampfireShelterProfile.IsSelected(fresh)
                && CampfireFlankProfile.IsSelected(fresh) && CampfireSentinelProfile.IsSelected(fresh)
                && !CampfireShelterProfile.IsSelected(prior.Capture())
                && !shelter.Save().SequenceEqual(prior.Save()), "Party tactics lost their save boundary.");
            foreach (var game in new[] { prior, shelter })
            {
                var bytes = game.Save();
                var restored = CampfireSourceSession.LoadPlayerSnapshot(new SnapshotCodec().Decode(bytes));
                var replay = new CampfireSourceSession(seed:seed, saved:bytes, shelter:true, fullReplay:true);
                Require(bytes.SequenceEqual(restored.Save()) && bytes.SequenceEqual(replay.Save())
                    && CampfireShelterProfile.IsSelected(replay.Capture()) == (game == shelter),
                    "Loading or replay changed the selected party tactics.");
            }
        }

        // Keep these ranking checks separate from native command admission.
        // Only the setup and the paid Cunning Movement touch the simulation.
        private static void CheckCampfireShelterChoices()
        {
            const string thief = ShadeActor, soldier = CampfireSourceRosterContent.Soldier;
            var foes = CampfireSourceScenario.Enemies;
            foreach (bool shelter in new[] { false, true })
            {
                var policy = shelter ? CampfireSourceScenario.CreateShelterPolicy(1) : CampfireSourceScenario.CreateFlankPolicy(1);
                var sim = new Simulation(policy, policy.Initial(), ExecutionProfile.Laboratory, CommandVerification.VerifiedPrefix);
                EntryBegin(policy, sim, thief);
                var origin = sim.Capture().Actors.Single(a => a.Id == thief);
                ShadeWalk(policy, sim, thief, new string('E',9-origin.X) + new string('N',7-origin.Y));
                EntryCommit(sim, WardOption(policy, sim, thief, CommandKind.DeclareCampfireOpening,
                    c => c.CampfireOpening.Intent.Kind == CommandKind.AttackMeleeWeapon && c.CampfireOpening.Intent.Target == ""));
                WardUntil(policy, sim, thief, 1);
                EntryCommit(sim, WardOption(policy, sim, thief, CommandKind.UseCunningMovement));
                var original = Bytes(sim);
                var s = sim.Capture();
                Require(SourceThiefRules.CunningRecharge(s)>0, "Cunning Movement did not enter recharge.");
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
                At(CampfireSourceRosterContent.Cleric,8,5);
                At(soldier,9,4);
                At(foes[0],8,7);
                At(foes[1],10,7);
                At(foes[2],6,8);
                At(foes[3],7,9);
                At(foes[4],9,9);
                At(foes[5],10,9);
                At(thief,5,10);
                var turn = s.Encounter.CurrentTurnId;
                Command Step(int x,int y) => new Command("shelter."+x+"."+y,thief,s.Revision,
                    CommandKind.TacticalStep,turn,x:x,y:y);
                Command Pick(params Command[] menu) => CampfirePartyGuide.CombatAction(s,thief,menu);
                var inside = Step(5,9);
                var outside = Step(6,10);
                Require(Pick(inside,outside)==outside, "Lost the unsupported rear approach without Covering Fire.");
                var cover = new SoldierTacticalEffectRecord("test.cover",SoldierTacticalEffectKind.CoveringFire,
                    soldier,foes[2],"test.shot",1,s.Revision,s.RuleClock,soldier,2,SoldierTacticalEffectPhase.Start);
                s.SoldierTacticalEffects = new[] { cover };
                Require(Pick(outside,inside)==(shelter?inside:outside) && Pick(inside,outside)==Pick(outside,inside),
                    "Recharging Thief did not distinguish the covered approach from the prior tactics.");
                s.TacticalMoves = Array.Empty<TacticalMoveRecord>();
                Require(Pick(inside,outside)==outside, "Ignored available withdrawal when selecting a mark.");
                At(thief,5,9);
                At(foes[3],6,10);
                Command Attack(int i) => new Command("shelter.attack."+i,thief,s.Revision,CommandKind.AttackMeleeWeapon,
                    foes[i],combat:new CombatRequest(turn,"camp.party.thief.shortsword.1",
                        weaponAbility:CharacterAbility.Dexterity,weaponGripHands:1));
                var front = Attack(2);
                var rear = Attack(3);
                Health(foes[2],23);
                Require(Pick(front,rear)==rear, "A healthy contact displaced a rear strike.");
                Health(foes[2],22);
                Require(Pick(rear,front)==(shelter?front:rear), "A weakened shared contact was overlooked.");
                Health(foes[3],10);
                Require(Pick(front,rear)==rear, "Abandoned a possible rear finish.");
                At(thief,8,10);
                At(foes[2],5,7);
                At(foes[3],4,9);
                At(foes[4],5,8);
                At(CampfireSourceRosterContent.Paladin,8,12);
                var close = Step(9,10);
                var far = Step(9,9);
                Require(Pick(close,far)==far, "A healthy Thief lost the normal approach.");
                Health(thief,30);
                Require(Pick(far,close)==(shelter?close:far), "Supported tie-break failed for shelter=" + shelter);
                Require(Pick(far)==far, "An unsupported approach must remain possible.");
                Require(original.SequenceEqual(Bytes(sim)), "Choice ranking changed the simulation.");
            }
        }
    }
}
#endif
