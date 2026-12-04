#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void AddCampfireConsecrationMechanicalCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_ground_mechanical_active_replacement_and_undead_are_not_native_histories",()=>{
                uint seed=CampHealingInjurySeed();string cleric=CampfireSourceRosterContent.Cleric,paladin=CampfireSourceRosterContent.Paladin;
                var simulation=CampGroundInjured(seed);var genuine=simulation.Capture();var staged=genuine.Copy();
                // Explicitly allocated mechanical recharge override. No current120 turn cadence produces active replacement.
                staged.AbilityRecharges=staged.AbilityRecharges.Select(x=>x.ActorId==cleric&&x.AbilityId==ConsecrationProfile.Consecrate
                    ?new CharacterAbilityRechargeRecord(x.ActorId,x.AbilityId,x.EpochId,x.LastLocalStart,x.LastStartAt,0):x).ToArray();
                var replacement=CampConsecrate(simulation,4,4);var original=genuine.SourceConsecration.Zones.Single();var random=staged.RandomState;
                Require(CampfireSourceScenario.CreateConsecrationPolicy(seed).Resolve(staged,replacement)==null,
                    "Allocated active-replacement component control failed the real paid resolver.");
                Require(staged.SourceConsecration.Zones.Count==2&&staged.SourceConsecration.Zones[0].End==ConsecrationEnd.Replacement
                    &&staged.SourceConsecration.Zones[0].ExpiresAt==original.ExpiresAt&&staged.SourceConsecration.Zones[0].EndAt==genuine.RuleClock
                    &&staged.SourceConsecration.Zones[1].ExpiresAt==genuine.WorldSchedule.Start(41)
                    &&staged.ResonancePools.Single(x=>x.ActorId==cleric).Current==5&&staged.RandomState==random,
                    "Mechanical paid replacement changed the original deadline, skipped2RP or drew RNG.");
                var attackSimulation=CampGroundAtCleric(seed);CampGroundCommit(attackSimulation,CampConsecrate(attackSimulation));
                string enemy=CampfireSourceScenario.Enemies[5];CampHealingAdvance(attackSimulation,enemy);
                CampHealingCommit(attackSimulation,Tac(attackSimulation,CommandKind.TacticalStep,x:1,y:1));
                var attackReady=attackSimulation.Capture();var creature=attackReady.Creatures.Single(x=>x.ActorId==enemy);
                var undead=attackReady.Copy();
                // A disclosed type substitution exercises the consumer; Deep Dwarves remain actual Humanoids in all genuine paths.
                undead.Creatures=undead.Creatures.Select(x=>x.ActorId==enemy?new CreatureActorRecord(x.ActorId,x.SourceId,x.SourceRevision,x.SourcePath,x.SourceSha256,
                    x.Abilities,x.ArmorClass,x.MaximumHp,x.WalkingSpeed,true,new[]{"Undead"},LivingRecipientQualification.NotLiving,
                    x.DamageResistances,x.DamageImmunities,x.ConditionImmunities):x).ToArray();
                var attack=CampMeleeAttack(attackSimulation,enemy,paladin);
                Require(CampfireSourceScenario.CreateConsecrationPolicy(seed).Resolve(undead,attack)==null
                    &&undead.MeleeAttacks.Last().Attack.Modifier==4&&undead.MeleeAttacks.Last().Damage.Provenance.Source.BaseAttackModifier==5,
                    "Allocated Undead control did not add exactly one terrain penalty to the actual attack resolver.");
                var rules=typeof(TestOnlySharedWorldPolicy).Assembly.GetType("Decennium.Foundation.Laboratory.SourceConsecrationRules");
                var modifier=rules.GetMethod("AttackModifier",BindingFlags.Static|BindingFlags.NonPublic);
                var owns=rules.GetMethod("Owns",BindingFlags.Static|BindingFlags.NonPublic);
                foreach(bool dead in new[]{false,true}) {
                    var ownerDown=undead.Copy();
                    ownerDown.Lives=ownerDown.Lives.Select(x=>x.ActorId==cleric?new ActorLifeRecord(x.ActorId,x.MaximumHp,0,x.TemporaryHp,x.LinkedInjuries,
                        false,dead,x.UsesDeathSaves,0,dead?3:1,null,x.LastDeathTurn,true,x.HeldItems):x).ToArray();
                    Require((int)modifier.Invoke(null,new object[]{ownerDown,enemy})==-1
                        &&(bool)owns.Invoke(null,new object[]{ownerDown,cleric,ConsecrationProfile.Ground})
                        &&ownerDown.SourceConsecration.Zones.Single().Present(ownerDown.RuleClock),
                        "Placed terrain or its source entitlement was disabled by creator incapacity/death.");
                }
                Require(genuine.SourceConsecration.Zones.Single().End==ConsecrationEnd.Active
                    &&creature.Types.SequenceEqual(attackSimulation.Capture().Creatures.Single(x=>x.ActorId==enemy).Types),
                    "Mechanical controls modified genuine source history.");
                File.WriteAllText(Path.Combine(directory,"campfire-ground-mechanical-replacement-undead.txt"),
                    "MECHANICAL ONLY: unearned recharge reset enables active replacement; substituted Undead type exercises native attack penalty; copied creator life demonstrates persistent terrain/source entitlement. No120 producer, supported campaign/save, dead-caster Rite or genuine replacement/Undead history claimed. Accepted115/116 witnesses remain separate.");
            });
            cases.Add("campfire_ground_mechanical_named_cure_and_corrupted_preserve_full_predecessor_chain",()=>{
                string target=CampfireSourceRosterContent.Paladin,cleric=CampfireSourceRosterContent.Cleric;var rows=new List<object>();
                foreach(var preference in new[]{RadianceCurePreference.Frightened,RadianceCurePreference.Poisoned}) {
                    uint seed=CampHealingInjurySeed(true);var simulation=CampGroundInjured(seed);var candidate=simulation.Capture();
                    candidate=CampHealingMechanicalCondition(candidate,target,preference.ToString(),"ground.mechanical.eligible");
                    candidate=CampHealingMechanicalCondition(candidate,target,preference.ToString(),"ground.mechanical.suppressed",suppressed:true);
                    candidate=CampHealingMechanicalCondition(candidate,target,preference.ToString(),"ground.mechanical.protected",curable:false);
                    var command=new Command("ground.mechanical.cure",cleric,candidate.Revision,CommandKind.UseHealingRite,target,healingRite:new HealingRiteRequest(preference));
                    string original=ClericRaw(candidate);var staged=candidate.Copy();
                    Require(CampfireSourceScenario.CreateConsecrationPolicy(seed).Resolve(staged,command)==null,"Allocated Ground/cap/cure control failed paid source Rite.");
                    var rite=staged.HealingRites.Single();var ground=staged.SourceConsecration.Healing.Single();var radiance=staged.SourceRadianceUses.Single();
                    var journal=ConditionHistory.Restore(staged.Conditions.Single(x=>x.Target==target));
                    Require(rite.ActualGain>0&&ground.ActualGain==1&&radiance.HpBefore==ground.HpAfter&&radiance.AdditionalGain==0
                        &&radiance.EndedApplicationIds.OrderBy(x=>x,StringComparer.Ordinal).SequenceEqual(new[]{"ground.mechanical.eligible","ground.mechanical.suppressed"})
                        &&journal.Ledger.Applications.Single(x=>x.Id=="ground.mechanical.protected").Present(journal.Ledger.Now)
                        &&staged.SourceAuraHealing.Single().HpBefore==radiance.HpAfter
                        &&staged.MercyHealing.Single().HpBefore==staged.SourceAuraHealing.Single().HpAfter&&ClericRaw(candidate)==original,
                        "Ground-filled final HP prevented a legal positive-base cure or rewrote later predecessor/protected effects.");
                    rows.Add(new{scope="MECHANICAL_ONLY_UNEARNED_CONDITIONS",kind=preference.ToString(),baseGain=rite.ActualGain,groundGain=ground.ActualGain,
                        radianceGain=radiance.AdditionalGain,ended=radiance.EndedApplicationIds,genuineConditionProducer=false});
                }
                uint corruptedSeed=CampHealingInjurySeed();var corruptedSimulation=CampGroundInjured(corruptedSeed);
                var corrupted=CampHealingMechanicalCondition(corruptedSimulation.Capture(),target,"Corrupted","ground.mechanical.corrupted");
                var use=new Command("ground.corrupted.rite",cleric,corrupted.Revision,CommandKind.UseHealingRite,target);
                Require(CampfireSourceScenario.CreateConsecrationPolicy(corruptedSeed).Resolve(corrupted,use)==null,
                    "Allocated Corrupted Ground control failed paid source Rite.");
                Require(corrupted.HealingRites.Single().ActualGain>0&&corrupted.SourceConsecration.Healing.Single().Potential==0
                    &&corrupted.SourceConsecration.Healing.Single().ActualGain==0&&corrupted.SourceRadianceUses.Single().AdditionalPotential==0
                    &&corrupted.SourceAuraHealing.Single().Potential==0&&corrupted.MercyHealing.Single().Potential==0&&corrupted.MercyHealing.Single().AllowanceConsumed,
                    "Each normal recovery was not independently Corrupted-adjusted or consumed zero Mercy was lost.");
                File.WriteAllText(Path.Combine(directory,"campfire-ground-mechanical-cure-controls.json"),System.Text.Json.JsonSerializer.Serialize(rows,
                    new System.Text.Json.JsonSerializerOptions{WriteIndented=true}));
            });
        }
    }
}
#endif
