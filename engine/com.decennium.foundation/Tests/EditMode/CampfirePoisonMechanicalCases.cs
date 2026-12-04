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
        private static void AddCampfirePoisonMechanicalCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_poison_genuine_bloodleech_magic_cure_and_labeled_immunity_control",()=>{
                uint seed=CampPoisonClericSeed(medicine:true);var s=CampPoisonPrepared(seed);CampPoisonAdverseApproach(s);string cleric=CampfireSourceRosterContent.Cleric;
                CampPoisonCommit(s,CampPoisonCoat(s,"poison.bloodleech"));CampPoisonCommit(s,CampPoisonAttack(s,cleric));
                var rider=s.Capture().PeriodicRiders.Single();Require(rider.ProfileId=="thief.bloodleech.bleed"&&!CampPoisoned(s.Capture(),cleric),
                    "Genuine Bloodleech application was replaced by ammunition Bleed or Poisoned.");
                CampHealingAdvance(s,CampfireSourceRosterContent.Paladin,beneficiarySelection:CampSmiteBeneficiaries());
                // Explicit unearned Corrupted condition; actual paid one-point healing has raw potential1 but adjusted potential0.
                var corrupted=CampHealingMechanicalCondition(s.Capture(),cleric,"Corrupted","poison.mechanical.corrupted");var original=Bytes(s);
                Require(CampfireSourceScenario.CreatePoisonPolicy(seed).Resolve(corrupted,CampLayCommand(s,cleric,1))==null,
                    "Labeled Corrupted one-point magical-healing control refused the real Lay on Hands resolver.");
                var zero=corrupted.SourceLayOnHands.Uses.Single();var rawCure=corrupted.PeriodicRiderEvents.Single(x=>x.Kind==PeriodicRiderEventKind.MagicalHealing);
                Require(zero.Potential==0&&zero.ActualGain==0&&rawCure.Amount==1&&rawCure.HitPointGain==0
                    &&!corrupted.PeriodicRiders.Single().Present&&original.SequenceEqual(Bytes(s)),
                    "Bloodleech cure used Corrupted-adjusted gain instead of the positive raw magical potential, or mutated genuine history.");
                CampHealingAdvance(s,cleric,beneficiarySelection:CampSmiteBeneficiaries());var ticked=s.Capture();
                Require(ticked.SourcePoison.Ticks.Count==1&&ticked.PeriodicRiders.Single().RemainingTicks==1,
                    "Actual first Cleric Start did not consume the source Bloodleech tick before healing.");
                var medicine=new Simulation(CampfireSourceScenario.CreatePoisonPolicy(seed),new SnapshotCodec().Decode(Bytes(s)),ExecutionProfile.Laboratory);
                uint medicineRandom=medicine.Capture().RandomState;long medicineHp=medicine.Capture().Lives.Single(x=>x.ActorId==cleric).Hp;
                CampPoisonCommit(medicine,Tac(medicine,CommandKind.CurePeriodicRider,rider.Id,actor:cleric));var treated=medicine.Capture();
                var check=treated.PeriodicRiderEvents.Single(x=>x.Kind==PeriodicRiderEventKind.Medicine);
                Require(check.Dc==14&&check.Modifier==6&&check.Outcome==PeriodicRiderOutcome.MedicineSuccess&&check.RandomBefore==medicineRandom
                    &&check.RandomAfter==treated.RandomState&&check.WordsConsumed>0&&!treated.PeriodicRiders.Single().Present
                    &&treated.WorldIntervals.Single(x=>x.ActorId==cleric).ActionSpent&&treated.Lives.Single(x=>x.ActorId==cleric).Hp==medicineHp
                    &&treated.HealingRites.Length==0&&treated.ResonancePools.Single(x=>x.ActorId==cleric).Current==9,
                    "Actual source Medicine lost its WIS/training/DC14, Action, RNG, physical free hand or nonmagical cure boundary.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-poison-genuine-bloodleech-medicine-cure.ddsave"),treated);
                // Explicit unearned full-HP component input; it is not a gameplay restore witness.
                var capped=ticked.Copy();capped.Lives=capped.Lives.Select(x=>x.ActorId==cleric?new ActorLifeRecord(x.ActorId,x.MaximumHp,x.MaximumHp,x.TemporaryHp,
                    x.LinkedInjuries,x.Stable,x.Dead,x.UsesDeathSaves,x.DeathSuccesses,x.DeathFailures,x.StableUntil,x.LastDeathTurn,x.Prone,x.HeldItems):x).ToArray();
                Require(CampfireSourceScenario.CreatePoisonPolicy(seed).Resolve(capped,CampHealingRite(s,cleric))==null,
                    "Labeled capped raw-positive Rite control rejected the real healing resolver.");
                Require(capped.HealingRites.Single().ActualGain==0&&!capped.PeriodicRiders.Single().Present
                    &&capped.PeriodicRiderEvents.Single(x=>x.Kind==PeriodicRiderEventKind.MagicalHealing).Amount>0,
                    "Capped zero-HP-gain magic failed to retain its positive-potential Bloodleech cure.");
                CampHealingCommit(s,CampHealingRite(s,cleric,RadianceCurePreference.Poisoned));var cured=s.Capture();
                Require(cured.HealingRites.Single().ActualGain>0&&!cured.PeriodicRiders.Single().Present
                    &&cured.SourcePoison.Ticks.Count==1&&cured.SourceRadianceUses.Single().EndedApplicationIds.Count==0,
                    "Source-positive magical Bleed endpoint did not cure Bloodleech or was confused with the separately selected Poisoned cure.");
                CampHealingAdvance(s,cleric,true,beneficiarySelection:CampSmiteBeneficiaries());
                Require(s.Capture().SourcePoison.Ticks.Count==1&&!s.Capture().PeriodicRiders.Single().Present,
                    "Cured Bloodleech silently resumed on its otherwise due second Start.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-poison-genuine-bloodleech-rite-cure.ddsave"),s.Capture());
                // Explicit unearned owning-journal immunity input. It never restores as a source-built campaign.
                uint immuneSeed=CampPoisonCriticalSeed();var control=CampPoisonEnemyReady(immuneSeed);CampPoisonCommit(control,CampPoisonCoat(control));
                string enemy=CampfireSourceScenario.Enemies[1];var malformed=control.Capture();
                var history=ConditionHistory.Restore(malformed.Conditions.Single(x=>x.Target==enemy));var at=new ConditionStamp(malformed.RuleClock);
                if(!history.Journal.Now.Equals(at))history=history.Append(ConditionOperation.Advance("mechanical.immune.sync",at)).State;
                history=history.Append(ConditionOperation.Grant("mechanical.immune.grant",at,new ConditionImmunityData("mechanical.immune",
                    "TEST_ONLY.mechanical-owner","TEST_ONLY.mechanical-source",new[]{"Poisoned"},null,"mechanical-end"))).State;
                malformed.Conditions=malformed.Conditions.Select(x=>x.Target==enemy?history.Journal:x).ToArray();
                Require(TestOnlyClubAttackPolicy.ConditionsFor(malformed,enemy).ImmuneTo(ConditionKind.Poisoned),"Detached immunity control did not reach the owning condition projection.");
                var frozen=Bytes(control);Require(CampfireSourceScenario.CreatePoisonPolicy(immuneSeed).Resolve(malformed,CampPoisonAttack(control,enemy))==null,
                    "Labeled condition-immunity component control rejected the actual paid attack resolver.");
                var save=malformed.SourcePoison.Saves.Single();var application=malformed.SourcePoison.Applications.Single();
                Require(!save.Success&&save.WordsConsumed>0&&application.NormalComponentId==""&&application.NormalPrevention!=""
                    &&application.CriticalComponentId!=""&&!CampPoisoned(malformed,enemy)&&frozen.SequenceEqual(Bytes(control)),
                    "Condition immunity skipped the prescribed save, removed the independent critical rider or altered genuine history.");
                File.WriteAllLines(Path.Combine(directory,"campfire-poison-mechanical-limits.txt"),new[]{
                    "GENUINE: prepared Bloodleech -> actual Cleric injury/failed save -> real first tick -> paid positive Rite -> source magical-healing Bleed cure -> no later tick. Named Poisoned cure is a different empty endpoint in that route.",
                    "GENUINE SEPARATE BRANCH: the same earned first tick -> actual Cleric free-hand self Medicine Action, WIS4+trained2 versus applyingDC14 -> successful nonmagical cure without HP/RP healing.",
                    "MECHANICAL ONLY: an unearned Corrupted condition reduces actual one-point Lay on Hands potential to0, and a separately arranged full-HP recipient caps actual Rite gain at0. Both retain positive raw magical potential and cure genuine Bloodleech on detached component inputs; neither is a restored gameplay history.",
                    "MECHANICAL ONLY: the detached enemy condition-journal Poisoned-immunity grant is deliberately unearned; the real Deep Dwarf source has no such immunity. Prescribed failed save still occurs, ordinary weapon damage remains, and separate Venombite critical next-save rider is not condition immunity.",
                    "No executable general ability-check, item-destruction/confiscation, exotic recipe, projectile coating or ingestion producer is claimed. Selected melee bodies, finite stock and real turns do not manufacture a third simultaneous recipe or extra Action; source capacity validation remains distinct from an executed three-recipe campaign.",
                    "Actual pristine initial rest has no other resource recovery, pressure RNG, daily nutrition debit or quantified reagent conversion. Unsupported later rests remain unavailable."});
            });
        }
    }
}
#endif
