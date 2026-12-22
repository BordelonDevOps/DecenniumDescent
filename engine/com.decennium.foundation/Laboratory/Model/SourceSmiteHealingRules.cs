#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>One finite allocation from actual radiant damage. All primary recipients
    /// settle before independently eligible Mercy; no Rite healing rider is invoked.</summary>
    internal static class SourceSmiteHealingRules
    {
        internal static bool EligibleRecipient(Snapshot s,string owner,string target)
        {
            if(!CampfireSmiteProfile.IsSelected(s)||!s.Actors.Any(x=>x.Id==target))return false;
            if(!CampfireSmiteProfile.Owns(s,owner))
                throw new ArgumentException("Smite recipient evaluation requires the actual source owner.");
            var life=s.Lives.Single(x=>x.ActorId==target);
            var creature=s.Creatures.SingleOrDefault(x=>x.ActorId==target);
            if(creature==null&&!s.CampfireGenesis.Characters.Any(x=>x.ActorId==target)
                ||creature?.LivingRecipient==LivingRecipientQualification.Unknown)
                throw new ArgumentException("Smite recipient classification is unavailable.");
            if(life.Dead||creature!=null&&creature.LivingRecipient!=LivingRecipientQualification.Living
                ||!SoldierTacticalFeatures.IsAlly(s,owner,target))return false;
            var a=ObservationGeometry.Position(s,owner);var b=ObservationGeometry.Position(s,target);
            var dx=a.X>=b.X?a.X-b.X:b.X-a.X;var dy=a.Y>=b.Y?a.Y-b.Y:b.Y-a.Y;
            return (dx>=dy?dx:dy).Scale(5)<=new RuleQuantity(10)
                &&(!ObservationRules.Enabled(s)||ObservationGeometry.LineOfEffectClear(s,owner,target))
                &&(owner==target||TestOnlyClubAttackPolicy.CanSee(s,owner,target));
        }

        internal static SourceSmiteHealingRecord SettleAllocation(Snapshot s,Command c,SourceSmiteOfferRecord offer,
            SourceSmiteDamageRecord damage)
        {
            if(!CampfireSmiteProfile.IsSelected(s)||s.SourceSmite==null||offer==null||damage==null||!damage.Settled
                ||c.Kind!=CommandKind.AllocateMercifulSmiteHealing||c.SmiteHealing==null||c.ExpectedRevision!=s.Revision
                ||c.Target!=offer.AttackId||c.Actor!=offer.ActorId||offer.At!=s.RuleClock
                ||!s.SourceSmite.Offers.Contains(offer)||CampfireSmiteProfile.PendingAllocation(s)?.AttackId!=offer.AttackId
                ||c.SmiteHealing.Allocations.Count==0||c.SmiteHealing.TotalAllocated!=damage.HealingBudget
                ||s.SourceSmite.Healing.Any(x=>x.AttackId==offer.AttackId))
                throw new ArgumentException("Smite healing requires its completed hit and full actual allocation.");
            var attack=s.MeleeAttacks.Single(x=>x.Id==offer.AttackId);
            if(attack.Pending||!damage.SameAs(attack.Damage.Smite)
                ||c.SmiteHealing.Allocations.Any(x=>!EligibleRecipient(s,c.Actor,x.TargetId)))
                throw new ArgumentException("Smite healing lost its completed damage or eligible recipients.");
            var rows=new List<InvocationHealingRecord>();
            foreach(var allocation in c.SmiteHealing.Allocations) {
                var before=s.Lives.Single(x=>x.ActorId==allocation.TargetId);
                long potential=TestOnlyClubAttackPolicy.ConditionsFor(s,allocation.TargetId).View().HealingPotential(allocation.Points);
                var healed=PlaytestLife.Heal(ActorLifeRules.ReadForResolution(s,before),potential);
                TestOnlyClubAttackPolicy.ApplyLife(s,before,healed);
                rows.Add(new InvocationHealingRecord(allocation.TargetId,before.Hp,potential,healed.Hp));
                AmmunitionBleedRules.CureFromPositiveMagicalHealing(s,allocation.TargetId,potential);
                SourcePoisonRules.CureBloodleechFromMagicalHealing(s,c,allocation.TargetId,allocation.Points,healed.Hp-before.Hp);
                SourceOverwatchRules.CureFromMagicalHealing(s,c,allocation.TargetId,allocation.Points,potential,healed.Hp-before.Hp);
            }
            var use=new SourceSmiteHealingRecord(c.Id,s.Revision+1,offer.AttackId,s.RuleClock,c.SmiteHealing,rows);
            s.SourceSmite=s.SourceSmite.WithHealing(s.SourceSmite.Healing.Append(use),s);
            foreach(var recipient in use.Recipients)SourceMercyRules.HealAfterMercifulSmite(s,c,use,recipient);
            return use;
        }

        internal static void ValidateHealingTrigger(Snapshot s,Command c,SourceSmiteHealingRecord use,InvocationHealingRecord recipient)
        {
            if(!CampfireSmiteProfile.IsSelected(s)||s.SourceSmite==null||use==null||recipient==null
                ||!s.SourceSmite.Healing.Contains(use)||!use.Recipients.Contains(recipient)||use.NoLegalRecipients
                ||c.Kind!=CommandKind.AllocateMercifulSmiteHealing||c.SmiteHealing==null||use.CommandId!=c.Id
                ||use.AttackId!=c.Target||use.Revision!=s.Revision+1||c.ExpectedRevision!=s.Revision||use.At!=s.RuleClock
                ||s.SourceSmite.OwnerId!=c.Actor||!CampfireSmiteProfile.Owns(s,c.Actor)
                ||!use.Choice.Allocations.Select(x=>x.TargetId+":"+x.Points).SequenceEqual(c.SmiteHealing.Allocations.Select(x=>x.TargetId+":"+x.Points))
                ||s.Lives.Single(x=>x.ActorId==recipient.TargetId).Hp!=recipient.HpAfter)
                throw new ArgumentException("Smite Mercy requires the actual paid allocation and recipient checkpoint.");
            var attack=s.MeleeAttacks.Single(x=>x.Id==use.AttackId);
            var damage=attack.Damage.Smite;
            if(attack.Pending||damage==null||!damage.Settled||damage.HealingBudget!=use.Choice.TotalAllocated
                ||!s.SourceSmite.Elections.Any(x=>x.AttackId==use.AttackId&&x.RpPaid==damage.RpPaid))
                throw new ArgumentException("Smite Mercy lost its actual paid radiant damage producer.");
        }
    }
}
#endif
