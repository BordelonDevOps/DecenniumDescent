#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>The paid radiant dice join the retained weapon hit. Generic flat reduction
    /// is spent weapon first; resistance and immunity never restore that budget.</summary>
    internal static class SourceSmiteDamageRules
    {
        internal static SourceSmiteDamageRecord RollAndResolve(Snapshot s,SourceSmiteOfferRecord offer,
            int rpPaid,long weaponRaw,uint randomBeforeSmite)
        {
            if(!CampfireSmiteProfile.IsSelected(s)||offer==null||s.SourceSmite==null
                ||!s.SourceSmite.Offers.Contains(offer)||!CampfireSmiteProfile.Owns(s,offer.ActorId)
                ||rpPaid<1||rpPaid>2||weaponRaw<0||randomBeforeSmite==0
                ||offer.At!=s.RuleClock||s.Encounter?.CurrentActor!=offer.ActorId
                ||s.Encounter.TurnOrdinal!=offer.TurnOrdinal||s.WorldSchedule?.Id!=offer.CalendarId)
                throw new ArgumentException("Smite damage requires its actual paid hit continuation.");
            var election=s.SourceSmite.Elections.SingleOrDefault(x=>x.AttackId==offer.AttackId);
            var target=s.Lives.Single(x=>x.ActorId==offer.TargetId);
            if(election==null||election.Revision!=s.Revision+1||election.RpPaid!=rpPaid
                ||s.ResonancePools.Single(x=>x.ActorId==offer.ActorId).Current!=election.RpAfter
                ||target.Hp!=offer.TargetBefore.Hp||target.TemporaryHp!=offer.TargetBefore.TemporaryHp)
                throw new ArgumentException("Smite lost its payment or pre-event life checkpoint.");
            int sides=rpPaid==1?6:8,count=(rpPaid==1?1:2)*(offer.Attack.Critical?2:1);
            var dice=new int[count];uint random=randomBeforeSmite;long words=0,radiantRaw=0;
            for(int i=0;i<count;i++) {
                var draw=DiceStream.Draw(random,sides);dice[i]=draw.Value+1;
                random=draw.NextState;words=checked(words+draw.WordsConsumed);radiantRaw+=dice[i];
            }
            long totalRaw=checked(weaponRaw+radiantRaw);
            long generic=totalRaw-CharacterAdvancementRules.ReduceIncomingDamage(s,offer.TargetId,totalRaw);
            // The admitted source roster has no physical/radiant type-specific flat DR.
            // Its actual generic Shield Trained/Formation reduction competes once per hit.
            long weaponReduction=Math.Min(weaponRaw,generic);
            long remaining=generic-Math.Min(generic,weaponReduction);
            long radiantReduction=Math.Min(radiantRaw,remaining);
            var weapon=SharedTypedDamage.ResolveSmiteComponentAfterFlat(s,offer.AttackId,offer.TargetId,
                offer.WeaponSource.DamageType,weaponRaw,weaponRaw-weaponReduction);
            var radiant=SharedTypedDamage.ResolveSmiteComponentAfterFlat(s,offer.AttackId,offer.TargetId,
                "radiant",radiantRaw,radiantRaw-radiantReduction);
            return new SourceSmiteDamageRecord(rpPaid,offer.Attack.Critical,dice,randomBeforeSmite,random,words,
                weapon,radiant,generic,0,0,target.Hp,target.TemporaryHp);
        }

        internal static SourceSmiteDamageRecord Complete(SourceSmiteDamageRecord damage,DamageResolution outcome)
        {
            if(damage==null||outcome==null||damage.Settled
                ||checked(outcome.PostTempDamage+outcome.TemporaryAbsorbed)!=damage.CombinedEffective)
                throw new ArgumentException("Smite attribution requires the single completed combined life event.");
            // Actual counters exclude overkill and fatal-Wound state assignment, and
            // include true knockout prevention. Never infer loss from final HP alone.
            return damage.WithSettlement(outcome.TemporaryAbsorbed,outcome.NormalHpLost);
        }
    }
}
#endif
