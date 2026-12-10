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
        private static void AddCampfireTechniquesMechanicalCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_techniques_labeled_replacement_combined_and_zero_damage_controls",()=>{
                uint seed=SeedForNatural(18);string soldier=CampfireSourceRosterContent.Soldier,enemy=CampfireSourceScenario.Enemies[0],cleric=CampfireSourceRosterContent.Cleric;
                var s=CampTechLoaded(seed);var original=Bytes(s);var policy=CampfireSourceScenario.CreateTechniquesPolicy(seed);
                // MECHANICAL ONLY: change a detached creature defense, never its source-built campaign or save.
                var immune=s.Capture();var creature=immune.Creatures.Single(x=>x.ActorId==enemy);
                immune.Creatures=immune.Creatures.Select(x=>x.ActorId==enemy?new CreatureActorRecord(x.ActorId,x.SourceId,x.SourceRevision,x.SourcePath,x.SourceSha256,
                    x.Abilities,x.ArmorClass,x.MaximumHp,x.WalkingSpeed,x.ClassificationKnown,x.Types,x.LivingRecipient,x.DamageResistances,
                    new[]{"piercing"},x.ConditionImmunities):x).ToArray();
                long hp=immune.Lives.Single(x=>x.ActorId==enemy).Hp;var c=CampSourceRanged(s,CommandKind.CoveringFire,enemy);
                Require(policy.QueryCommand(immune,CampfireSourceScenario.PlayerAuthority(),c).Admissible&&policy.Resolve(immune,c)==null,
                    "Detached immune-target actual native attack resolver rejected its legal component control.");
                var hit=immune.RangedAttacks.Single();Require(hit.Attack.Hit&&hit.Damage.Total>0&&hit.Damage.AfterDefense==0
                    &&immune.Lives.Single(x=>x.ActorId==enemy).Hp==hp&&immune.SoldierTacticalEffects.Single().OriginAttackId==hit.Id
                    &&immune.SoldierTacticalEffects.Single().Status==SoldierTacticalEffectStatus.Active
                    &&immune.RepeatingCrossbows.Single().LoadedBoltLots.Count==4&&immune.WorldIntervals.Single(x=>x.ActorId==soldier).ActionSpent,
                    "A hit reduced to zero omitted its paid technique effect or changed HP.");
                Require(original.SequenceEqual(Bytes(s)),"Detached immunity control mutated genuine campaign bytes.");
                CampTechCommit(s,c);var genuine=Bytes(s);var arranged=s.Capture();var old=arranged.SoldierTacticalEffects.Single();
                // The single Soldier's Action/Recharge/expiry makes simultaneous/replacement production unreachable.
                // Reflect only the existing internal effect component; no new production mutator or valid-history claim.
                var type=typeof(TestOnlySharedWorldPolicy).Assembly.GetType("Decennium.Foundation.Laboratory.SoldierTacticalFeatures",true);
                var apply=type.GetMethod("ApplyHit",BindingFlags.Static|BindingFlags.Public);
                var forAttack=type.GetMethod("ForAttack",BindingFlags.Static|BindingFlags.Public);
                var consume=type.GetMethod("CaptureAndConsume",BindingFlags.Static|BindingFlags.Public);
                Require(apply!=null&&forAttack!=null&&consume!=null,"Existing bounded Soldier effect component was not found.");
                arranged.Revision++;
                apply.Invoke(null,new object[]{arranged,"component.covering.second-hit",soldier,enemy,CommandKind.CoveringFire});
                var replacement=arranged.SoldierTacticalEffects.Last();
                Require(arranged.SoldierTacticalEffects.Single(x=>x.Id==old.Id).Status==SoldierTacticalEffectStatus.Replaced
                    &&arranged.SoldierTacticalEffects.Single(x=>x.Id==old.Id).ResolutionId==replacement.Id
                    &&arranged.SoldierTacticalEffects.Count(x=>x.Kind==SoldierTacticalEffectKind.CoveringFire&&x.Status==SoldierTacticalEffectStatus.Active)==1,
                    "Component replacement stacked Covering or lost the actual replacement identity.");
                arranged.Revision++;apply.Invoke(null,new object[]{arranged,"component.warning.first-hit",soldier,enemy,CommandKind.WarningShot});
                arranged.Revision++;apply.Invoke(null,new object[]{arranged,"component.warning.second-hit",soldier,enemy,CommandKind.WarningShot});
                var own=forAttack.Invoke(null,new object[]{arranged,enemy,soldier});var ally=forAttack.Invoke(null,new object[]{arranged,enemy,cleric});
                int Penalty(object x)=>(int)x.GetType().GetProperty("CoveringFirePenalty").GetValue(x);
                bool Warning(object x)=>(bool)x.GetType().GetProperty("WarningShot").GetValue(x);
                Require(Penalty(own)==0&&Warning(own)&&Penalty(ally)==2&&Warning(ally),"Combined component changed Covering victim distinction or stacked its penalty.");
                var activeIds=arranged.SoldierTacticalEffects.Where(x=>x.Status==SoldierTacticalEffectStatus.Active).Select(x=>x.Id).OrderBy(x=>x,StringComparer.Ordinal).ToArray();
                object[] args={arranged,"component.actual-roll-checkpoint",enemy,cleric,"",null};
                Require(consume.Invoke(null,args)==null&&arranged.TacticalAttackAudits.Last().ConsumedEffectIds.SequenceEqual(activeIds)
                    &&arranged.SoldierTacticalEffects.Where(x=>activeIds.Contains(x.Id)).All(x=>x.Status==SoldierTacticalEffectStatus.Consumed),
                    "One component attack checkpoint failed to consume both Warning sources and the qualifying Covering together.");
                var runtime=s.Capture().CharacterFeatureRuntime.Single(x=>x.ActorId==soldier).UseWarningShot();
                var skipped=runtime.RegularStart(runtime.LastRegularStart+20,2);
                Require(skipped.WarningShotRechargeRemaining==0&&skipped.CoveringFireRechargeRemaining==0&&genuine.SequenceEqual(Bytes(s)),
                    "Pure skipped-start recharge control failed or changed the genuine campaign.");
                File.WriteAllLines(Path.Combine(directory,"campfire-techniques-component-limits.txt"),new[]{
                    "MECHANICAL ONLY: detached piercing immunity passes the actual paid native attack resolver; a positive raw hit reduced to0 still produces Covering. Original source-built bytes remain unchanged. No changed-defense campaign is restored.",
                    "MECHANICAL ONLY: existing internal effect component receives explicitly arranged successive hit checkpoints to qualify same-target replacement and simultaneous two-Warning/one-Covering consumption. These are not earned source127 histories and are never saved/restored as such.",
                    "MECHANICAL ONLY: pure existing RegularStart arithmetic advances two elapsed starts; no unavailable post-preparation rest, free Action or new Soldier is granted.",
                    "GENUINE separately: Heavy Blow and OA consumers, declined/rejected preservation, natural-one consumption and actual Prone advantage cancellation. Enemy ranged/Overwatch consumers require absent grants and remain prior shared-component coverage."});
            });
        }
    }
}
#endif
