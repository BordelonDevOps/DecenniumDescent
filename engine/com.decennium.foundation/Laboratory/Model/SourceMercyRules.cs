#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Current source-aura eligibility and two independent allowances per actual
    /// calendar round. Selection changes and aura exits never clear either history.</summary>
    internal static class SourceMercyRules
    {
        internal static bool OwnerConscious(Snapshot s,string owner)
        {
            if(!CampfireHealingProfile.IsSelected(s)||!SourceMeleeClassRules.Owns(s,owner,CampfireHealingProfile.MercyFeature))return false;
            var life=s.Lives.SingleOrDefault(x=>x.ActorId==owner);
            return life!=null&&!life.Dead&&life.Hp>0&&!TestOnlyClubAttackPolicy.ConditionsFor(s,owner).View().Unaware;
        }

        private sealed class EligibilityFacts
        {
            internal readonly bool Conscious,Allied,Living,Perceived,LineOfEffect;
            internal readonly RuleQuantity OwnerX,OwnerY,TargetX,TargetY;
            internal EligibilityFacts(Snapshot s,string owner,string target)
            {
                Conscious=OwnerConscious(s,owner);
                Allied=SoldierTacticalFeatures.IsAlly(s,owner,target);
                var life=s.Lives.Single(x=>x.ActorId==target);
                var creature=s.Creatures.SingleOrDefault(x=>x.ActorId==target);
                Living=!life.Dead&&(creature==null||creature.LivingRecipient==LivingRecipientQualification.Living);
                // Mercy uses the owner's perception. An unconscious recipient does not
                // borrow Faith's separate recipient-perception restriction.
                Perceived=owner==target||TestOnlyClubAttackPolicy.CanSee(s,owner,target);
                LineOfEffect=!ObservationRules.Enabled(s)||ObservationGeometry.LineOfEffectClear(s,owner,target);
                var a=ObservationGeometry.Position(s,owner);var b=ObservationGeometry.Position(s,target);
                OwnerX=a.X;OwnerY=a.Y;TargetX=b.X;TargetY=b.Y;
            }
            internal bool Eligible {
                get {
                    var dx=OwnerX>=TargetX?OwnerX-TargetX:TargetX-OwnerX;
                    var dy=OwnerY>=TargetY?OwnerY-TargetY:TargetY-OwnerY;
                    return Conscious&&Allied&&Living&&Perceived&&LineOfEffect
                        &&(dx>=dy?dx:dy).Scale(5)<=new RuleQuantity(10);
                }
            }
        }

        internal static bool EligibleBeneficiary(Snapshot s,string owner,string target)
            =>CampfireHealingProfile.IsSelected(s)&&s.Actors.Any(x=>x.Id==owner)&&s.Actors.Any(x=>x.Id==target)
                &&new EligibilityFacts(s,owner,target).Eligible;

        internal static SourceMercyQualification QualifySelection(Snapshot s,string owner,string target,string selectionCommandId)
        {
            if(!CampfireHealingProfile.IsSelected(s)||s.WorldSchedule==null||s.Encounter==null
                ||!SourceMeleeClassRules.Owns(s,owner,CampfireHealingProfile.MercyFeature))
                throw new ArgumentException("Mercy qualification requires its source owner and actual calendar.");
            var facts=new EligibilityFacts(s,owner,target);
            return new SourceMercyQualification(owner,target,"paladin-oaths",selectionCommandId,s.WorldSchedule.Id,s.Encounter.Round,
                facts.Conscious,facts.Allied,facts.Living,facts.Perceived,facts.LineOfEffect,
                facts.OwnerX,facts.OwnerY,facts.TargetX,facts.TargetY);
        }

        internal static SourceMercyQualification QualifyCurrent(Snapshot s,string target)
        {
            if(!CampfireHealingProfile.IsSelected(s)||s.Encounter==null||s.WorldSchedule==null
                ||!s.Actors.Any(x=>x.Id==target))return null;
            var grant=s.CharacterFeatureGrants.SingleOrDefault(x=>x.FeatureId==CampfireHealingProfile.MercyFeature
                &&CampfireGenesisProfile.ValidGrant(s,x));
            if(grant==null)return null;
            var selection=s.MercySelections.Where(x=>x.Offer.SourceActorId==grant.ActorId&&x.Offer.CalendarId==s.WorldSchedule.Id)
                .OrderByDescending(x=>x.Revision).FirstOrDefault();
            if(selection==null||!selection.BeneficiaryIds.Contains(target,StringComparer.Ordinal))return null;
            return QualifySelection(s,grant.ActorId,target,selection.CommandId);
        }

        private static bool SameAllowance(SourceMercyQualification a,SourceMercyQualification b)
            =>a.OwnerId==b.OwnerId&&a.SourceId==b.SourceId&&a.SourceBindingId==b.SourceBindingId&&a.TargetId==b.TargetId
                &&a.CalendarId==b.CalendarId&&a.Round==b.Round;

        internal static bool HealingUsed(Snapshot s,SourceMercyQualification qualification)
            =>s.MercyHealing.Any(x=>SameAllowance(x.Qualification,qualification));

        private static bool NecroticUsed(Snapshot s,SourceMercyQualification qualification)
            =>s.MercyNecrotic.Any(x=>SameAllowance(x.Qualification,qualification));

        internal static void HealAfterRite(Snapshot s,Command c,HealingRiteRecord rite)
        {
            if(!CampfireHealingProfile.IsSelected(s)||rite.ActualGain<=0)return;
            HealFromProducer(s,c,rite.TargetId,rite.ActualGain,SourceHealingProducerKind.HealingRite);
        }

        internal static void HealAfterInvocation(Snapshot s,Command c,SourceDivineInvocationUse use,InvocationHealingRecord recipient)
        {
            if(!CampfireInvocationProfile.IsSelected(s)||use==null||recipient==null||s.SourceInvocation==null
                ||!s.SourceInvocation.Uses.Contains(use)||!use.Recipients.Contains(recipient)
                ||c.Kind!=CommandKind.UseDivineInvocation||use.CommandId!=c.Id||use.ActorId!=c.Actor
                ||c.ExpectedRevision!=s.Revision||use.Revision!=s.Revision+1||use.At!=s.RuleClock
                ||s.Lives.Single(x=>x.ActorId==recipient.TargetId).Hp!=recipient.HpAfter)
                throw new ArgumentException("Invocation Mercy requires the actual paid producer and its recipient checkpoint.");
            if(recipient.ActualGain<=0)return;
            HealFromProducer(s,c,recipient.TargetId,recipient.ActualGain,SourceHealingProducerKind.DivineInvocation);
        }

        internal static void HealAfterLayOnHands(Snapshot s,Command c,SourceLayOnHandsUse use)
        {
            SourceLayOnHandsRules.ValidateHealingTrigger(s,c,use);
            if(use.ActualGain<=0)return;
            HealFromProducer(s,c,use.TargetId,use.ActualGain,SourceHealingProducerKind.LayOnHands);
        }

        internal static void HealAfterMercifulSmite(Snapshot s,Command c,SourceSmiteHealingRecord use,InvocationHealingRecord recipient)
        {
            SourceSmiteHealingRules.ValidateHealingTrigger(s,c,use,recipient);
            if(recipient.ActualGain<=0)return;
            HealFromProducer(s,c,recipient.TargetId,recipient.ActualGain,SourceHealingProducerKind.MercifulSmite);
        }

        internal static void HealAfterBlessing(Snapshot s,Command c,SourceBlessingUse use)
        {
            SourceBlessingRules.ValidateHealingTrigger(s,c,use);
            if(use.ActualGain<=0)return;
            HealFromProducer(s,c,use.TargetId,use.ActualGain,SourceHealingProducerKind.Blessing);
        }

        internal static void HealAfterBloodleech(Snapshot s,Command c,SourcePoisonCriticalHealingRecord use)
        {
            SourcePoisonRules.ValidateBloodleechHealingTrigger(s,c,use);
            if(use.ActualGain>0)HealFromProducer(s,c,use.ActorId,use.ActualGain,SourceHealingProducerKind.Bloodleech);
        }

        private static void HealFromProducer(Snapshot s,Command c,string target,long originalGain,SourceHealingProducerKind kind)
        {
            var qualification=QualifyCurrent(s,target);
            if(qualification?.Eligible!=true||HealingUsed(s,qualification))return;
            if(s.MercyHealing.Length>=CampfireHealingProfile.MaxMercyUses)
                throw new InvalidOperationException("Mercy healing history is full.");
            var before=s.Lives.Single(x=>x.ActorId==target);
            long potential=TestOnlyClubAttackPolicy.ConditionsFor(s,target).View().HealingPotential(1);
            var healed=PlaytestLife.Heal(ActorLifeRules.ReadForResolution(s,before),potential);
            TestOnlyClubAttackPolicy.ApplyLife(s,before,healed);
            // Record consumption even if the independently adjusted/capped bonus is zero.
            s.MercyHealing=s.MercyHealing.Append(new SourceMercyHealingRecord(c.Id,s.Revision+1,s.RuleClock,
                qualification,originalGain,before.Hp,potential,healed.Hp,producerKind:kind)).ToArray();
            SourcePoisonRules.CureBloodleechFromMagicalHealing(s,c,target,1,healed.Hp-before.Hp,"mercy");
            SourceOverwatchRules.CureFromMagicalHealing(s,c,target,1,potential,healed.Hp-before.Hp,"mercy");
        }

        internal static TypedDamageRecord SettleNecrotic(Snapshot s,TypedDamageRecord withoutMercy)
        {
            if(!CampfireHealingProfile.IsSelected(s)||withoutMercy.DamageType!="necrotic"||withoutMercy.Effective<=0)return withoutMercy;
            var qualification=QualifyCurrent(s,withoutMercy.TargetId);
            if(qualification?.Eligible!=true||NecroticUsed(s,qualification))return withoutMercy;
            if(s.MercyNecrotic.Length>=CampfireHealingProfile.MaxMercyUses)
                throw new InvalidOperationException("Mercy necrotic history is full.");
            // This is the same packet, after its independent save adjustment and all
            // other defenses, before temporary HP. Flat reductions compete; they do not add.
            long raw=withoutMercy.AfterSave,other=raw-withoutMercy.AfterFlatReduction;
            long reduction=Math.Max(1,other),remaining=raw<=reduction?0:raw-reduction;
            var settled=new TypedDamageRecord(s,withoutMercy.EventId,withoutMercy.Revision,withoutMercy.At,
                withoutMercy.TargetId,withoutMercy.DamageType,withoutMercy.Raw,remaining,withoutMercy.SuccessfulSaveHalf,
                withoutMercy.InnateResistanceSource,withoutMercy.ImmunitySource,withoutMercy.Petrified,
                withoutMercy.ConditionOperationCount,withoutMercy.PetrifiedApplicationIds,withoutMercy.ConditionPolicyId,
                withoutMercy.ConditionOrigin,withoutMercy.ConditionEvaluation);
            s.MercyNecrotic=s.MercyNecrotic.Append(new SourceMercyNecroticRecord(withoutMercy.EventId,s.Revision+1,s.RuleClock,
                qualification,raw,other,withoutMercy.ResistanceApplies,withoutMercy.Effective,settled.Effective)).ToArray();
            return settled;
        }
    }
}
#endif
