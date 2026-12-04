#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        // Select random inputs only. Every change to HP, ammunition and equipment is earned below by public commands.
        private static uint CampfireRangedWoundSeed(out int[] expectedDamage)
        {
            for(uint seed=1;seed<1000000;seed++) {
                uint random=seed;var damage=new List<int>();
                for(int shot=0;shot<3;shot++) {
                    var attack=PlaytestDice.RollD20(random);
                    if(attack.Natural<12)break;
                    random=attack.NextRandomState;
                    int total=7; // Actual DEX3 + standard bolt2 + Aggressive stance2.
                    for(int die=0;die<(attack.Natural==20?2:1);die++) {
                        var draw=DiceStream.Draw(random,12);total+=draw.Value+1;random=draw.NextState;
                    }
                    damage.Add(total);
                }
                if(damage.Count!=3||damage.Sum()<68)continue;
                // The enemy has CON+1. A successful save avoids unrelated injury draws in this cause-identity case.
                if(PlaytestDice.RollD20(random).Natural+1<Math.Max(10,damage[2]/2))continue;
                expectedDamage=damage.ToArray();return seed;
            }
            throw new InvalidOperationException("No bounded three-hit native Sniper Wound sequence.");
        }

        private static void AddCampfireMeleeRangedCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_melee_ranged_wound_retains_actual_attack_cause_with_zero_aura_bonus",()=> {
                uint seed=CampfireRangedWoundSeed(out var damage);
                var policy=CampfireSourceScenario.CreateMeleePolicy(seed);var simulation=World(policy);var codec=new SnapshotCodec();
                string soldier=CampfireSourceScenario.Party[2],target=CampfireSourceScenario.Enemies[0];
                string shield=simulation.Capture().PortableEquipment.Single(x=>x.OwnerId==soldier&&x.ProfileId=="armor-and-shields.shield").Id;
                string weapon=simulation.Capture().RepeatingCrossbows.Single().Id,ammo=simulation.Capture().AmmunitionLots.Single().Id;
                CampSourceBegin(simulation);
                Action stance=()=> {
                    var s=simulation.Capture();
                    if(!s.Stances.Any(x=>x.ActorId==s.Encounter.CurrentActor&&x.TurnOrdinal==s.Encounter.TurnOrdinal))
                        CampSourceCommit(simulation,Tac(simulation,CommandKind.SelectCombatStance,stance:(int)CombatStance.Aggressive));
                };
                Action end=()=> {stance();CampSourceCommit(simulation,Tac(simulation,CommandKind.EndRegularTurn));};
                Action nextSoldier=()=> {
                    int count=0;
                    do {end();Require(++count<=10,"Ranged Wound route exceeded one source roster cycle.");}
                    while(simulation.Capture().Encounter.CurrentActor!=soldier);
                    stance();
                };
                while(simulation.Capture().Encounter.CurrentActor!=soldier)end();
                stance();
                CampSourceCommit(simulation,Portable(simulation,CommandKind.DoffPortableShield,shield,actor:soldier));
                CampSourceCommit(simulation,Portable(simulation,CommandKind.HandlePortableEquipment,shield,handling:HandlingKind.Drop,actor:soldier));
                var prepared=simulation.Capture();
                Require(prepared.WorldIntervals.Single(x=>x.ActorId==soldier).ActionSpent
                    &&prepared.WorldIntervals.Single(x=>x.ActorId==soldier).Interactions==1
                    &&prepared.PortableEquipment.Single(x=>x.Id==shield).Placement==PortablePlacement.Ground,
                    "Ranged Wound setup bypassed actual shield preparation costs.");
                nextSoldier();CampSourceCommit(simulation,CampSourceRanged(simulation,CommandKind.ReloadRepeatingCrossbow,amount:3));
                Require(simulation.Capture().RepeatingCrossbows.Single().LoadedBoltLots.Count==3
                    &&simulation.Capture().AmmunitionLots.Single().AvailableQuantity==27
                    &&simulation.Capture().WorldIntervals.Single(x=>x.ActorId==soldier).ActionSpent,
                    "Ranged Wound setup did not pay for the three actual loaded bolts.");

                Simulation restored=null;Command finalCommand=null;
                for(int shot=0;shot<3;shot++) {
                    nextSoldier();var command=CampSourceRanged(simulation,CommandKind.SniperShot,target);var frozen=Bytes(simulation);
                    var query=simulation.QueryCommand(CampfireSourceScenario.PlayerAuthority(),command);
                    var assessment=simulation.AssessCommandFactsV1(CampfireSourceScenario.PlayerAuthority(),command,simulation.Capture().Revision);
                    Require(query.Admissible&&assessment.Admissible&&query.Costs.Count==3
                        &&query.Costs.Any(x=>x.Kind=="action"&&x.Amount==1)
                        &&query.Costs.Any(x=>x.Kind=="bonus-action"&&x.Amount==1)
                        &&query.Costs.Any(x=>x.Kind=="ammunition"&&x.ResourceId==ammo&&x.Amount==1)
                        &&frozen.SequenceEqual(Bytes(simulation)),"Native Sniper read lost its real costs or mutated the Wound setup.");
                    if(shot==2) {restored=new Simulation(policy,codec.Decode(frozen),ExecutionProfile.Laboratory);finalCommand=command;}
                    CampSourceCommit(simulation,command);
                    if(shot==2)CampSourceCommit(restored,command);
                    var s=simulation.Capture();var attack=s.RangedAttacks.Last();
                    Require(attack.AttackerId==soldier&&attack.TargetId==target&&attack.WeaponId==weapon
                        &&attack.Attack.Hit&&attack.Damage.AfterDefense==damage[shot]&&attack.Damage.Amendment.BaseDieSides==12
                        &&attack.Damage.Amendment.DexterityModifier==3&&attack.Damage.Amendment.AmmunitionModifier==2
                        &&attack.Damage.Amendment.OtherModifier==2&&!attack.Damage.Amendment.Concealed
                        &&s.WorldIntervals.Single(x=>x.ActorId==soldier).ActionSpent
                        &&!s.BonusActions.Single(x=>x.ActorId==soldier).Available
                        &&s.RepeatingCrossbows.Single().LoadedBoltLots.Count==2-shot,
                        "Actual source Sniper execution differed from its dice plan, physical weapon, costs or ammunition.");
                    if(shot<2)Require(s.SourceAuraSaves.Length==0&&s.Lives.Single(x=>x.ActorId==target).Hp>0,
                        "An earlier sub-threshold Sniper hit fabricated an Aura Wound save or zero HP.");
                }
                var final=simulation.Capture();var last=final.RangedAttacks.Last();var save=final.SourceAuraSaves.Single();
                Require(save.CauseId==last.Id&&save.CauseId!=finalCommand.Id&&save.Revision==last.Revision&&save.At==last.At
                    &&save.Consumer==AuraSaveConsumer.Wound&&save.Qualification.OwnerId==CampfireSourceScenario.Party[1]
                    &&save.Qualification.TargetId==target&&save.Qualification.SourceBindingId=="cleric"
                    &&save.Qualification.AcquiredRevision==0&&save.Qualification.OwnerConscious&&!save.Qualification.Allied
                    &&!save.Qualification.Qualified&&save.Qualification.Bonus==0&&save.AuraContribution==0
                    &&save.BaseModifier==1&&save.Modifier==1&&save.Success&&!save.OutcomeChangedByAura
                    &&save.Natural==last.Damage.WoundNatural&&save.RandomBefore==last.Damage.EffectsSeed
                    &&save.RandomAfter==last.Damage.FinalRandom&&save.WordsConsumed==last.Damage.EffectsWords
                    &&final.Lives.Single(x=>x.ActorId==target).Hp==0&&final.BishopEntry==null
                    &&final.CharacterAdvancements.Length==0&&final.AmmunitionLots.Single().AvailableQuantity==27
                    &&Bytes(simulation).SequenceEqual(Bytes(restored)),
                    "Ranged Wound lost its actual attack cause, invented an allied Aura bonus/Bishop history, or diverged across restore.");
                var endpoint=Bytes(simulation);
                Require(endpoint.SequenceEqual(Bytes(new Simulation(policy,codec.Decode(endpoint),ExecutionProfile.Laboratory))),
                    "Ranged Wound source-cause evidence did not strictly restore.");
                var noInventory=new Authority("camp.player",CampfireSourceScenario.Party,false,true,Array.Empty<string>(),CampfireSourceScenario.Party);
                RejectUnchanged(simulation,noInventory,finalCommand,"InventoryNotAuthorized");
                Require(simulation.Execute(CampfireSourceScenario.PlayerAuthority(),finalCommand).Outcome==Outcome.Duplicate
                    &&endpoint.SequenceEqual(Bytes(simulation)),"Exact ranged Wound retry duplicated its save or spent ammunition.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-melee-ranged-wound-cause.ddsave"),final);
            });
        }
    }
}
#endif
