#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Blessing's actual paid primary healing and independent armor rider precede
    /// eligible Mercy. This spell never borrows Ground or a Rite-only healing rider.</summary>
    internal static class SourceBlessingRules
    {
        internal static void ValidateHealingTrigger(Snapshot s,Command c,SourceBlessingUse use)
        {
            if(!CampfireBlessingProfile.IsSelected(s)||s.SourceBlessing==null||use==null
                ||c.Kind!=CommandKind.CastKnownSpell||c.SpellCast==null||!s.SourceBlessing.Uses.Contains(use)
                ||use.CommandId!=c.Id||use.Revision!=s.Revision+1||c.ExpectedRevision!=s.Revision
                ||use.ActorId!=c.Actor||use.TargetId!=c.Target||use.SpellId!=c.SpellCast.SpellId
                ||s.SourceBlessing.OwnerId!=c.Actor||!CampfireBlessingProfile.Owns(s,c.Actor)
                ||use.SourceBindingId!="paladin-oaths"
                ||use.SourceRevision!=s.CampfireGenesis.Sources.Single(x=>x.Id=="paladin-oaths").Revision
                ||use.At!=s.RuleClock||!s.InventoryCombat||s.Encounter?.CurrentActor!=c.Actor
                ||s.InventoryTurnActor!=c.Actor||s.WorldSchedule==null||use.Turn.IsCarried
                ||use.Turn.ActorId!=c.Actor||use.Turn.EpochId!=s.WorldSchedule.Id
                ||use.Turn.LocalStart!=s.Encounter.TurnOrdinal
                ||use.Turn.GlobalStart!=WorldTiming.TurnOrdinal(s,use.Turn.EpochId,use.Turn.LocalStart)
                ||s.WorldSchedule.ProcessedSlot!=s.WorldSchedule.SlotAt(s.RuleClock)
                ||s.WorldSchedule.LatestStart(c.Actor,s.WorldSchedule.ProcessedSlot)!=use.Turn.LocalStart
                ||s.WorldIntervals.Single(x=>x.ActorId==c.Actor).LastStart!=use.Turn.LocalStart
                ||use.ActionPaid!=1||!s.WorldIntervals.Single(x=>x.ActorId==c.Actor).ActionSpent
                ||s.ResonancePools.Single(x=>x.ActorId==c.Actor).Current!=use.RpAfter
                ||s.RandomState!=use.RandomAfter
                ||s.MercyHealing.Any(x=>x.ProducerKind==SourceHealingProducerKind.Blessing&&x.ProducerCommandId==c.Id))
                throw new ArgumentException("Blessing Mercy requires its actual staged paid source spell.");
            var activity=s.SourceBlessing.Activities.SingleOrDefault(x=>x.CommandId==c.Id);
            var strain=s.SourceBlessing.Strain;
            if(activity==null||activity.Kind!=CastingActivityKind.Spell||activity.Revision!=use.Revision
                ||activity.At!=use.At||!activity.Turn.SameAs(use.Turn)
                ||strain.Dissonance!=use.DissonanceAfter||strain.LastCastRevision!=use.Revision
                ||strain.LastSpellId!=use.SpellId||strain.Refrain!=use.AppliedRefrain)
                throw new ArgumentException("Blessing lost its actual cast activity and chronological strain.");
            var entitlement=CampfireBlessingProfile.CurrentOathEntitlement(s,c.Actor,use.Revision);
            if(use.PrimingAttackId!=(entitlement?.AttackId??"")||use.PrimingExpiresAt!=entitlement?.ExpiresAt)
                throw new ArgumentException("Blessing lost its consumed direct-hit entitlement.");
            var life=s.Lives.Single(x=>x.ActorId==use.TargetId);
            if(life.Dead||life.Hp!=use.HpAfter||ActorLifeRules.ReadForResolution(s,life).MaximumHp!=use.EffectiveMax
                ||use.CastingModifier!=CharacterRuleFacts.ForActor(s,c.Actor).AbilityModifier(CharacterAbility.Charisma)
                ||use.Potential!=TestOnlyClubAttackPolicy.ConditionsFor(s,use.TargetId).View().HealingPotential(use.RequestedHealing)
                ||use.ArmorEligible!=(use.ArmorEffect!=null))
                throw new ArgumentException("Blessing lost its original recipient recovery or independent armor checkpoint.");
            uint random=use.RandomBefore;long words=0;
            foreach(int natural in use.Dice) {
                var draw=DiceStream.Draw(random,6);
                if(draw.Value+1!=natural)throw new ArgumentException("Blessing healing dice differ from the actual cast stream.");
                random=draw.NextState;words=checked(words+draw.WordsConsumed);
            }
            if(use.Dice.Count!=2||random!=use.RandomAfter||words!=use.WordsConsumed)
                throw new ArgumentException("Blessing lost its two-die RNG boundary.");
        }

        internal static void SettleAfterBaseEffect(Snapshot s,Command c,SourceBlessingUse use)
        {
            SourceMercyRules.HealAfterBlessing(s,c,use);
        }
    }
}
#endif
