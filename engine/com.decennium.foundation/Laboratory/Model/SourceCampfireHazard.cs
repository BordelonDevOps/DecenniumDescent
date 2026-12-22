#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        private bool sourceCampfireHazard;
        private static NativeCommandConstraintV1 SourceHazardPushConstraint(Snapshot s,OverwatchRiderChoiceRecord pending)
        {
            if(!CampfireHazardProfile.IsSelected(s))return null;
            var target=s.Actors.Single(x=>x.Id==pending.TargetId);var owner=s.Actors.Single(x=>x.Id==pending.OwnerId);
            var direction=CampfireApproachProfile.IsSelected(s)?SourceApproachSpatial.DirectionAway(s,owner.Id,target.Id)
                :(Math.Sign(target.X-owner.X),Math.Sign(target.Y-owner.Y));
            int dx=direction.Item1,dy=direction.Item2;
            if(!SourceOverwatchPushDestinationClear(s,target.Id,target.X,target.Y,dx,dy))return null;
            return SourceCampfireHazardRules.EntryCapacity(s,target.Id,target.X+dx,target.Y+dy,1);
        }
        internal TestOnlySharedWorldPolicy EnableSourceCampfireHazard()
        {
            if(initializationStarted||!sourceCampfireReposition||sourceCampfireHazard)throw new InvalidOperationException("Campfire hazard requires fresh source128 predecessor.");
            sourceCampfireHazard=true;
            ContentFingerprint=CampfireHazardProfile.Prefix+TestOnlyContentManifest.Hash(ContentFingerprint
                +"|source131|campfire-native-fire-3-3|gpt93c0e62a-e2d1-5e88-a3a4-9ec0149f17c2|1d4-fire"
                +"|living-includes-zero-hp-excludes-dead|committed-arrival-and-own-start|once-per-actor-current-encounter-turn"
                +"|native-defenses-life-wound|no-save-no-burning|after-physical-arrival-before-optional-poststep|max128occurrences");
            return this;
        }
    }
    internal static class SourceCampfireHazardRules
    {
        internal static NativeCommandConstraintV1 Capacity(Snapshot s,string actor,int turn,int priorSaveAllowance=0)
        {
            if(!CampfireHazardProfile.IsSelected(s)||s.Encounter==null||s.Lives.Single(x=>x.ActorId==actor).Dead
                ||s.SourceHazard.Occurrences.Any(x=>x.ActorId==actor&&x.CalendarId==s.WorldSchedule.Id&&x.TurnOrdinal==turn))return null;
            if(s.SourceHazard.Occurrences.Count>=CampfireContinuationProfile.Limit(s,CampfireHazardProfile.MaxOccurrences))
                return new NativeCommandConstraintV1("CampfireHazardHistoryCapacityReached","engine/com.decennium.foundation/Laboratory/Model/SourceCampfireHazard.cs",25);
            if(!TestOnlyClubAttackPolicy.DamageConditionCapacity(s,actor)||!SourceMeleeClassRules.HasDamageEvidenceCapacity(s)
                ||s.SourceAuraSaves.Length>=CampfireContinuationProfile.Limit(s,CampfireMeleeProfile.MaxAuraSaves)-priorSaveAllowance
                ||s.SourcePoison.Consumptions.Count>=CampfirePoisonProfile.MaxConsumptions-priorSaveAllowance)
                return new NativeCommandConstraintV1("CampfireHazardConsequenceCapacityReached","engine/com.decennium.foundation/Laboratory/Model/SourceCampfireHazard.cs",28);
            return null;
        }
        internal static NativeCommandConstraintV1 EntryCapacity(Snapshot s,string actor,int x,int y,int priorSaveAllowance=0)
            =>CampfireHazardProfile.IsSelected(s)&&s.Encounter!=null&&CampfireHazardProfile.IsCell(s,x,y)?Capacity(s,actor,s.Encounter.TurnOrdinal,priorSaveAllowance):null;
        internal static NativeCommandConstraintV1 NextStartCapacity(Snapshot s)
        {
            if(!CampfireHazardProfile.IsSelected(s)||s.Encounter==null)return null;
            int turn=checked(s.Encounter.TurnOrdinal+1);string id=s.Encounter.Order[turn%s.Encounter.Order.Count];var actor=s.Actors.Single(x=>x.Id==id);
            return CampfireHazardProfile.IsCell(s,actor.X,actor.Y)?Capacity(s,id,turn,1):null;
        }
        internal static void OwnStart(Snapshot s)
        {
            if(!CampfireHazardProfile.IsSelected(s)||!s.InventoryCombat||s.Encounter==null)return;
            Apply(s,s.Encounter.CurrentActor,SourceCampfireHazardTrigger.RegularStart,s.Encounter.CurrentTurnId);
        }
        internal static void Apply(Snapshot s,string actor,SourceCampfireHazardTrigger trigger,string cause)
        {
            if(!CampfireHazardProfile.IsSelected(s)||!s.InventoryCombat||s.Encounter==null)return;
            var position=s.Actors.Single(x=>x.Id==actor);var before=s.Lives.Single(x=>x.ActorId==actor);
            int turn=s.Encounter.TurnOrdinal;
            if(!CampfireHazardProfile.IsCell(s,position.X,position.Y)||before.Dead
                ||s.SourceHazard.Occurrences.Any(x=>x.ActorId==actor&&x.CalendarId==s.WorldSchedule.Id&&x.TurnOrdinal==turn))return;
            var unavailable=Capacity(s,actor,turn);if(unavailable!=null)throw new InvalidOperationException(unavailable.NativeCode);
            string id="campfire.fire."+(s.Revision+1).ToString(CultureInfo.InvariantCulture)+"."+s.SourceHazard.Occurrences.Count.ToString(CultureInfo.InvariantCulture);
            uint initial=s.RandomState;var die=DiceStream.Draw(initial,4);s.RandomState=die.NextState;
            var defense=SharedTypedDamage.Resolve(s,id,actor,"fire",die.Value+1);
            var numeric=ActorNumericFacts.ForActor(s,actor);
            int constitution=checked(numeric.AbilityModifier(CharacterAbility.Constitution)+CharacterAdvancementRules.SaveProficiencyBonus(s,actor,"CON")
                +ExpeditionStrainRules.Current(s,actor).SavingThrowModifier);
            var result=AuraOfFaithRules.Damage(s,before,id,defense.Effective,s.RuleClock,die.NextState,constitutionSaveModifier:constitution,
                critical:false,melee:false,knockout:KnockoutInstruction.OrdinaryOutcome);
            if(result.Pending!=null||result.Outcome==null)throw new InvalidOperationException("Ordinary environmental fire cannot elect knockout.");
            s.RandomState=result.NextRandomState;TestOnlyClubAttackPolicy.ApplyLife(s,before,result.Outcome.State);
            var after=s.Lives.Single(x=>x.ActorId==actor);
            var damage=new CombatDamageRoll(new[]{die.Value+1},defense.Effective,die.WordsConsumed,die.NextState,result.NextRandomState,
                result.WordsConsumed,result.WoundRoll?.Natural??0,result.InjuryD6??0,result.StableD4??0);
            var occurrence=new SourceCampfireHazardOccurrence(id,s.Revision+1,s.RuleClock,actor,s.WorldSchedule.Id,turn,trigger,cause,initial,defense,damage,before,after);
            s.SourceHazard=s.SourceHazard.WithOccurrences(s.SourceHazard.Occurrences.Append(occurrence),s);
            TestOnlySharedWorldPolicy.SettleSpellDamage(s,actor,"",id,defense.Effective,false);
        }
    }
}
#endif
