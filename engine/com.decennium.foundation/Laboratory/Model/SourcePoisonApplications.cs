#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    internal static partial class SourcePoisonRules
    {
        internal static void ResolveAfterMelee(Snapshot s,Command settlement,MeleeAttackRecord attack)
        {
            if(!Enabled(s))return;
            var attempt=s.SourcePoison.AttackAttempts.SingleOrDefault(x=>x.AttackId==attack.Id);
            if(attempt==null)return;
            if(attempt.Status!=SourcePoisonAttemptStatus.Pending||attack.Pending||!s.MeleeAttacks.Contains(attack)
                ||attack.AttackerId!=attempt.WielderId||attack.TargetId!=attempt.TargetId||attack.WeaponId!=attempt.WeaponId
                ||attack.Attack.Hit!=attempt.Hit||attack.Attack.Critical!=attempt.Critical)
                throw new InvalidOperationException("Poison continuation lost its original completed attack.");
            var status=!attempt.Hit?SourcePoisonAttemptStatus.Missed:s.Lives.Single(x=>x.ActorId==attempt.TargetId).Dead
                ?SourcePoisonAttemptStatus.TargetDead:SourcePoisonAttemptStatus.Pending;
            string saveId="";
            if(status==SourcePoisonAttemptStatus.Pending) {
                var dose=s.SourcePoison.Doses.Single(x=>x.Id==attempt.DoseId);
                var life=s.Lives.Single(x=>x.ActorId==attempt.TargetId);
                var numeric=ActorNumericFacts.ForActor(s,attempt.TargetId);
                var owner=CharacterRuleFacts.ForActor(s,attempt.SourceOwnerId);
                int dc=checked(8+owner.ProficiencyBonus+owner.AbilityModifier(CharacterAbility.Dexterity));
                bool advantage=s.CampfireGenesis.Allocations.Any(x=>x.ActorId==attempt.TargetId&&x.Kind=="AncestryCapability"
                    &&x.ProfileId=="dwarven-resilience-poison-save-advantage-and-poison-damage-resistance"
                    &&x.SourceBindingId=="ancestry-source-bindings");
                saveId=Identity("save",attack.Id);
                int penalty=SavePenalty(s,attempt.TargetId,saveId);
                uint before=s.RandomState;var roll=PlaytestDice.RollD20(before,advantage?1:0,0);
                var aura=SourceMeleeClassRules.QualifyAura(s,attempt.TargetId);
                var save=new SourcePoisonSaveRecord(saveId,attack.Id,settlement.Id,s.Revision+1,s.RuleClock,
                    attempt.SourceOwnerId,attempt.TargetId,dose.RecipeId,dc,numeric.AbilityModifier(CharacterAbility.Constitution),
                    CharacterAdvancementRules.SaveProficiencyBonus(s,attempt.TargetId,"CON"),life.LinkedInjuries.Count,
                    ExpeditionStrainRules.Current(s,attempt.TargetId).SavingThrowModifier,penalty,0,advantage,false,
                    roll.First,roll.Second??0,roll.Natural,aura,before,roll.NextRandomState,roll.WordsConsumed);
                ConsumeSavePenalty(s,attempt.TargetId,saveId);
                s.RandomState=roll.NextRandomState;
                s.SourcePoison=s.SourcePoison.WithSaves(s.SourcePoison.Saves.Append(save));
                SourceThiefRules.BreakVanish(s,attempt.SourceOwnerId,"owner-forced-save");
                int basis=checked(numeric.AbilityModifier(CharacterAbility.Constitution)
                    +CharacterAdvancementRules.SaveProficiencyBonus(s,attempt.TargetId,"CON")-life.LinkedInjuries.Count
                    +ExpeditionStrainRules.Current(s,attempt.TargetId).SavingThrowModifier+penalty);
                s.SourceAuraSaves=s.SourceAuraSaves.Append(new SourceAuraOfFaithSaveRecord(Identity("aura",saveId),saveId,
                    s.Revision+1,s.RuleClock,AuraSaveConsumer.Poison,aura,basis,0,dc,roll.Natural,false,save.Success,
                    before,roll.NextRandomState,roll.WordsConsumed)).ToArray();
                status=save.Success?SourcePoisonAttemptStatus.Saved:SourcePoisonAttemptStatus.Failed;
                if(!save.Success) {
                    ApplyRecipe(s,attempt,save,attack.Damage.Provenance?.Source.DamageType??"slashing");
                    if(dose.RecipeId==Bloodleech&&attempt.Critical)HealBloodleech(s,settlement,attempt);
                }
            }
            s.SourcePoison=s.SourcePoison.WithAttackAttempts(s.SourcePoison.AttackAttempts.Select(x=>x==attempt
                ?x.WithResolution(status,settlement.Id,s.Revision+1,saveId):x));
        }
        private static bool Occupied(Snapshot s,string owner,string target,string recipe)
            =>Latest(s,target,recipe,SourcePoisonComponentKind.Normal).Any(x=>x.OwnerId==owner&&Present(s,x,SourcePoisonComponentKind.Normal))
                ||Latest(s,target,recipe,SourcePoisonComponentKind.Critical).Any(x=>x.OwnerId==owner&&Present(s,x,SourcePoisonComponentKind.Critical));
        private static void ApplyRecipe(Snapshot s,SourcePoisonAttackAttempt attempt,SourcePoisonSaveRecord save,string physicalType)
        {
            string owner=attempt.SourceOwnerId,target=attempt.TargetId,recipe=save.RecipeId;
            bool capacity=!Occupied(s,owner,target,recipe)&&new[]{Bloodleech,Crippler,Venombite}.Count(x=>Occupied(s,owner,target,x))>=2;
            long next=NextStart(s,target);var end=s.WorldSchedule.Start(checked(next+1));
            if(recipe==Bloodleech)end=s.WorldSchedule.Start(checked(next+s.WorldSchedule.Order.Count));
            string id=Identity("apply",save.Id),normal="",critical="",normalPrevention=capacity?"recipe-cap":"",criticalPrevention="";
            RuleTime? criticalEnd=attempt.Critical&&recipe!=Bloodleech?(RuleTime?)s.WorldSchedule.Start(checked(next+1)):null;
            if(!capacity) {
                if(recipe==Bloodleech) {
                    if(s.PeriodicImmunities.Any(x=>x.TargetId==target&&x.FamilyId==BleedFamily&&x.Present))normalPrevention="family-immunity";
                    else {
                        var prior=s.PeriodicRiders.SingleOrDefault(x=>x.ProfileId==BleedProfile&&x.OwnerId==owner&&x.TargetId==target&&x.Present);
                        normal=prior?.Id??Identity("bleed",save.Id);
                        if(prior!=null)s.PeriodicRiders=s.PeriodicRiders.Select(x=>x==prior?x.Refresh(next,Math.Max(2,x.RemainingTicks)):x).ToArray();
                        else s.PeriodicRiders=s.PeriodicRiders.Append(new PeriodicRiderRecord(normal,BleedProfile,BleedFamily,owner,BleedProfile,
                            target,save.Id,new[]{"piercing","slashing","bludgeoning"}.Contains(physicalType)?physicalType:"slashing",
                            save.Dc,s.Revision+1,s.RuleClock,next,2)).ToArray();
                        s.PeriodicRiderEvents=s.PeriodicRiderEvents.Append(new PeriodicRiderEventRecord(id,
                            prior==null?PeriodicRiderEventKind.Applied:PeriodicRiderEventKind.Refreshed,PeriodicRiderOutcome.None,
                            s.Revision+1,s.RuleClock,-1,owner,target,normal,BleedProfile,false,0,0,save.Dc,0,0,0,s.RandomState,s.RandomState,0)).ToArray();
                    }
                } else if(recipe==Crippler)normal=id+".attack";
                else {
                    var ledger=TestOnlyClubAttackPolicy.ConditionsFor(s,target);
                    if(ledger.ImmuneTo(ConditionKind.Poisoned))normalPrevention="condition-immunity";
                    else {
                        var old=Latest(s,target,recipe,SourcePoisonComponentKind.Normal).SingleOrDefault(x=>x.OwnerId==owner);
                        var existing=old==null?null:ledger.Applications.SingleOrDefault(x=>x.Id==old.NormalComponentId&&x.Present(ledger.Now));
                        if(existing!=null&&old.NormalExpiresAt>end)end=old.NormalExpiresAt;
                        var at=RadianceRules.TargetStamp(s,target);
                        if(!s.Conditions.Single(x=>x.Target==target).Now.Equals(at))
                            TestOnlyClubAttackPolicy.AppendCondition(s,target,ConditionOperation.Advance(id+".sync",at));
                        if(existing!=null)TestOnlyClubAttackPolicy.AppendCondition(s,target,ConditionOperation.End(id+".refresh",at,existing.Id,"source-refresh"));
                        normal=id+".poisoned";
                        TestOnlyClubAttackPolicy.AppendCondition(s,target,ConditionOperation.Apply(normal,at,
                            new ConditionApplicationData(normal,owner,Venombite,"Poisoned",new ConditionStamp(end),"source-expiry",true,save.Dc)));
                        if(existing?.Suppressed==true)TestOnlyClubAttackPolicy.AppendCondition(s,target,ConditionOperation.Suppress(id+".suppressed",at,normal,true));
                    }
                }
                if(criticalEnd.HasValue)critical=id+".critical";
            } else if(criticalEnd.HasValue)criticalPrevention="recipe-cap";
            var previousNormal=Latest(s,target,recipe,SourcePoisonComponentKind.Normal).SingleOrDefault(x=>x.OwnerId==owner);
            if(normal!=""&&previousNormal!=null&&Present(s,previousNormal,SourcePoisonComponentKind.Normal)&&previousNormal.NormalExpiresAt>end)
                end=previousNormal.NormalExpiresAt;
            var previousCritical=Latest(s,target,recipe,SourcePoisonComponentKind.Critical).SingleOrDefault(x=>x.OwnerId==owner);
            if(critical!=""&&previousCritical!=null&&Present(s,previousCritical,SourcePoisonComponentKind.Critical)
                &&previousCritical.CriticalExpiresAt>criticalEnd)criticalEnd=previousCritical.CriticalExpiresAt;
            s.SourcePoison=s.SourcePoison.WithApplications(s.SourcePoison.Applications.Append(new SourcePoisonApplicationRecord(id,save.Id,
                s.Revision+1,s.RuleClock,owner,target,recipe,s.WorldSchedule.Id,checked((int)next),end,criticalEnd,normal,critical,capacity,
                normalPrevention,criticalPrevention)));
        }
    }
}
#endif
