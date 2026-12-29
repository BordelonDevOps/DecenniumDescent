#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        internal static string SpellDamageCapacityFailure(Snapshot s,string target,int otherPossibleSaves=0)
            => SpellDamageCapacityFailureFailureV1(s,target,otherPossibleSaves)?.Code;

        private static NativeResolutionFailureV1 SpellDamageCapacityFailureFailureV1(Snapshot s,string target,int otherPossibleSaves=0)
            =>SpellDamageCapacityConstraintV1(s,target,otherPossibleSaves);
        internal static NativeCommandConstraintV1 SpellDamageCapacityConstraintV1(Snapshot s,string target,int otherPossibleSaves=0)
        {
            if(!s.ConnectedClericCasting)return null;
            int needed=otherPossibleSaves+(s.SpellEffects.Any(x=>x.Present&&x.RequiresConcentration&&x.CasterId==target)?1:0);
            return needed>SpellCastingProfile.MaxSaves-s.SpellSaves.Length?new NativeCommandConstraintV1("CastingHistoryFull", "engine/com.decennium.foundation/Laboratory/Model/SharedSpellEffects.cs", 14):null;
        }
        internal static int EffectiveArmorClass(Snapshot s,string target,int dexterity)
            =>ProjectedEffectiveArmorClass(s,target,dexterity,true);
        // A display comparison may omit only the worn shield's AC. Keep every
        // effective modifier, including the Shield spell, on the same path.
        internal static int ProjectedEffectiveArmorClass(Snapshot s,string target,int dexterity,bool includePhysicalShield,bool includeGuard=true)
        {
            var stance=TestOnlyClubAttackPolicy.ActiveStance(s,target);
            int baseAc=CharacterAdvancementRules.ProjectedArmorClass(s,target,dexterity,includePhysicalShield);
            int penalty=stance?.Kind==CombatStance.Aggressive?-2:0,guarded=stance?.Kind==CombatStance.Guarded?1:0;
            int positioning=CharacterAdvancementRules.DefensivePositioningBonus(s,target);
            if(CampfireBlessingProfile.IsSelected(s))return checked(baseAc+penalty+Math.Max(
                s.SourceWard?.ShieldTarget==target?5:s.SourceWard?.WardTarget==target?1:0,
                (includeGuard&&target==CampfireBulwarkProfile.OwnerId&&SourceGuardRules.Ready(s)?2:0)
                +SourceProtectiveRules.ArmorBonus(guarded,positioning,CampfireBlessingProfile.ArmorBonus(s,target),
                    target==CampfireProtectiveProfile.OwnerId&&SourceProtectiveRules.Active(s),CampfireProtectiveProfile.IsSelected(s))));
            if(!s.ConnectedClericCasting)return checked(baseAc+penalty+guarded+positioning);
            int ward=s.SpellEffects.Any(x=>x.Present&&x.SpellId=="arcane-ward"&&x.TargetId==target&&x.ExpiresAt>s.RuleClock)?1:0;
            return checked(baseAc+penalty+SpellCastingProfile.CombineFlatArmorBonuses(ward,guarded,0,positioning));
        }
        internal static void EndCastingConcentration(Snapshot s,string actor,string cause,RuleTime at,SpellEffectEndReason reason)
        {
            if(s.SourceWard!=null&&actor==WardCaster)s.SourceWard.EndSanctuary();
            if(SourceChantRules.ActiveFor(s,actor))SourceChantRules.End(s);
            if(!s.ConnectedClericCasting)return;
            foreach(var effect in s.SpellEffects.Where(x=>x.Present&&x.RequiresConcentration&&x.CasterId==actor).ToArray())
                EndSpellEffect(s,effect,cause,s.Revision+1,at,reason);
        }

        internal static void EndCastingForLife(Snapshot s,ActorLifeRecord before,LifeState after)
        {
            if(!after.Dead&&after.Hp>0||!s.ConnectedClericCasting&&!SourceChantRules.ActiveFor(s,before.ActorId)
                &&!(s.SourceWard!=null&&before.ActorId==WardCaster&&s.SourceWard.SanctuaryTarget!=""))return;
            EndCastingConcentration(s,before.ActorId,SpellCastingProfile.LifeEndingCause(s.Revision+1,before.ActorId),s.RuleClock,
                after.Dead?SpellEffectEndReason.Dead:SpellEffectEndReason.Incapacitated);
        }

        internal static void BreakSanctuaryForHostileSave(Snapshot s,string actor,string cause)
        {
            if(s.SourceWard!=null&&s.SourceWard.SanctuaryTarget==actor)s.SourceWard.EndSanctuary();
            if(!s.ConnectedClericCasting)return;
            foreach(var effect in s.SpellEffects.Where(x=>x.Present&&x.SpellId=="sanctuary"&&x.TargetId==actor).ToArray())
                EndSpellEffect(s,effect,cause,s.Revision+1,s.RuleClock,SpellEffectEndReason.SanctuaryHostileSave);
        }

        /// <summary>Called once after an actual positive post-mitigation packet's complete life settlement.
        /// Damage includes temporary-HP absorption. Healing and deferred knockout work never call this hook.</summary>
        internal static void SettleSpellDamage(Snapshot s,string target,string attacker,string cause,long damage,bool intentional=true)
        {
            if(damage>0&&intentional&&attacker!=""&&s.SourceWard?.SanctuaryTarget==attacker)s.SourceWard.EndSanctuary();
            bool sanctuary=s.SourceWard!=null&&target==WardCaster&&s.SourceWard.SanctuaryTarget!="";
            bool chant=SourceChantRules.ActiveFor(s,target)||sanctuary;
            if(damage<=0||!s.ConnectedClericCasting&&!chant)return;
            if(!Validation.ValidId(cause))throw new ArgumentException("Spell damage requires the actual resolving command.");
            if(s.ConnectedClericCasting)InterruptClericLongRestForDamage(s,target,damage,cause,cause);
            if(intentional && attacker!="")foreach(var ward in s.SpellEffects.Where(x=>x.Present&&x.SpellId=="sanctuary"&&x.TargetId==attacker).ToArray())
                EndSpellEffect(s,ward,cause,s.Revision+1,s.RuleClock,SpellEffectEndReason.SanctuaryDamage);
            var concentration=s.SpellEffects.SingleOrDefault(x=>x.Present&&x.RequiresConcentration&&x.CasterId==target);
            if(concentration==null&&!chant)return;
            if(concentration!=null&&chant)throw new InvalidOperationException("Overlapping concentration effects.");
            var life=s.Lives.Single(x=>x.ActorId==target);
            if(life.Dead || life.Hp==0 || !Permissions(s,target).ConcentrationMayContinue) {
                EndCastingConcentration(s,target,cause,s.RuleClock,life.Dead?SpellEffectEndReason.Dead:SpellEffectEndReason.Incapacitated);
                return;
            }
            if(!chant&&s.SpellSaves.Length>=SpellCastingProfile.MaxSaves)throw new ArgumentException("CastingHistoryFull");
            int dc=checked((int)Math.Max(10,damage/2));
            int modifier=checked(ActorNumericFacts.ForActor(s,target).AbilityModifier(CharacterAbility.Constitution)
                +CharacterAdvancementRules.SaveProficiencyBonus(s,target,"CON")+ExpeditionStrainRules.Current(s,target).SavingThrowModifier);
            int basis=modifier;var aura=chant?null:AuraOfFaithRules.Qualify(s,target);
            modifier=chant?SourceMeleeClassRules.AuraModifier(SourceMeleeClassRules.QualifyAura(s,target),basis)
                :AuraOfFaithRules.Modifier(aura,basis);
            uint random=s.RandomState;
            // This cohort has no CON-save advantage/disadvantage source. Incapacitation has already
            // ended the slot; Poisoned and Frightened check penalties are not save penalties.
            var roll=PlaytestDice.RollD20(random); bool success=(long)roll.Natural+modifier>=dc;
            if(chant){
                if(sanctuary){
                    RecordWardRoll(s,target,damage,dc,modifier,roll.Natural,success);
                    s.RandomState=roll.NextRandomState;
                    if(!success)s.SourceWard.EndSanctuary();
                    return;
                }
                var state=s.SourceChant;
                state.SaveRevision=s.Revision+1;
                state.SaveDamage=damage;
                state.SaveDc=dc;
                state.SaveModifier=modifier;
                state.SaveRoll=roll.Natural;
                state.SavePassed=success;
                s.RandomState=roll.NextRandomState;
                if(!success)SourceChantRules.End(s);
                return;
            }
            string id="spell.save."+(s.Revision+1).ToString(CultureInfo.InvariantCulture)+"."+s.SpellSaves.Length.ToString(CultureInfo.InvariantCulture);
            AuraOfFaithRules.RecordSave(s,aura,AuraSaveConsumer.Concentration,id,basis,dc,roll.Natural,false,success,random,roll.NextRandomState,roll.WordsConsumed);
            var save=new SpellSaveRecord(id,SpellSaveKind.ConcentrationConstitution,concentration.Id,target,cause,s.Revision+1,s.RuleClock,
                null,damage,dc,modifier,roll.First,roll.Second??0,roll.Natural,success,random,roll.NextRandomState,roll.WordsConsumed);
            s.RandomState=roll.NextRandomState; s.SpellSaves=s.SpellSaves.Append(save).ToArray();
            if(!success)EndSpellEffect(s,concentration,cause,s.Revision+1,s.RuleClock,SpellEffectEndReason.DamageSaveFailed);
        }
    }
}
#endif
