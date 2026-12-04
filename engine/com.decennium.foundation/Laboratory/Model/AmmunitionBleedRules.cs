#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Owner amendment SOLDIER_SNIPER_SHOT_V1. This registered ammunition effect
    /// is separate from the Soldier's Overwatch d4 rider and from generic conditions.</summary>
    public static class AmmunitionBleedRules
    {
        public const string ProfileId="ammunition.bleed.v1";
        public const string SourceId="ammunition.bleed.v1";
        public const string FamilyId="family.bleeding";
        public const string DamageType="piercing";
        public const int MedicineDc=10;
        public const int TickCount=2;
        public const int TickDamage=1;

        public static bool IsProfile(PeriodicRiderRecord rider)=>rider!=null&&rider.ProfileId==ProfileId;
        public static bool IsValidProfile(PeriodicRiderRecord rider)=>IsProfile(rider)
            &&rider.SourceId==SourceId&&rider.FamilyId==FamilyId&&rider.DamageType==DamageType
            &&rider.ApplyingDc==MedicineDc&&rider.RemainingTicks<=TickCount;

        // Twice the expectation is integral for both registered profiles (d4 = 5/2).
        public static int ExpectedDamageTimesTwo(PeriodicRiderRecord rider)
        {
            if(IsValidProfile(rider))return 2*TickDamage;
            if(SourcePoisonRules.IsBloodleech(rider))return 5;
            if(rider!=null&&rider.ProfileId==PeriodicRiderFixture.ProfileId
                &&rider.SourceId==PeriodicRiderFixture.SourceId&&rider.FamilyId==PeriodicRiderFixture.FamilyId)return 5;
            throw new ArgumentException("Unregistered periodic damage profile.",nameof(rider));
        }

        /// <summary>Called only after a lawful magical-healing event establishes its actual
        /// positive potential. Actual HP gain is deliberately not the cure predicate.</summary>
        public static int CureFromPositiveMagicalHealing(Snapshot s,string targetId,long potential)
        {
            if(s==null)throw new ArgumentNullException(nameof(s));
            if(potential<=0||!SoldierSniperContent.IsEnabled(s))return 0;
            var life=s.Lives.SingleOrDefault(x=>x.ActorId==targetId);
            if(life==null||life.Dead)return 0;
            var ids=s.PeriodicRiders.Where(x=>x.TargetId==targetId&&x.Present&&IsValidProfile(x))
                .Select(x=>x.Id).ToArray();
            if(ids.Length==0)return 0;
            s.PeriodicRiders=s.PeriodicRiders.Select(x=>ids.Contains(x.Id)?x.End(s.RuleClock,"healing"):x).ToArray();
            return ids.Length;
        }
    }

    public sealed partial class TestOnlySharedWorldPolicy
    {
        // Set only by the new, fingerprint-bound content profile. It does not alter legacy profiles.
        private bool ammunitionBleedEnabled;

        private string AssessAmmunitionBleedApplication(Snapshot s,string targetId)
        {
            if(!ammunitionBleedEnabled||!SoldierSniperContent.IsEnabled(s)
                ||s.SchemaVersion<Snapshot.PeriodicRiderSchema||s.WorldSchedule==null)
                return "AmmunitionBleedNotImplemented";
            if(!s.WorldSchedule.Order.Contains(targetId)||!s.Lives.Any(x=>x.ActorId==targetId))
                return "AmmunitionBleedTargetUnavailable";
            if(s.PeriodicRiderEvents.Length>=PeriodicRiderValidation.MaxEvents)return "PeriodicRiderCapacityReached";
            bool immune=ImmuneToPeriodicFamily(s,targetId,AmmunitionBleedRules.FamilyId);
            bool existing=s.PeriodicRiders.Any(x=>x.Present&&x.TargetId==targetId&&AmmunitionBleedRules.IsProfile(x));
            if(!immune&&!existing&&s.PeriodicRiders.Length>=PeriodicRiderValidation.MaxRiders)
                return "PeriodicRiderCapacityReached";
            return null;
        }

        /// <summary>The caller has committed a genuine compatible-projectile hit on its
        /// detached command candidate. A miss never invokes this endpoint.</summary>
        private void ApplyAmmunitionBleedAfterHit(Snapshot s,Command cause,string targetId,string hitId)
        {
            if(cause==null||!Validation.ValidId(hitId))throw new ArgumentException("An actual projectile hit cause is required.");
            var failure=AssessAmmunitionBleedApplication(s,targetId);
            if(failure!=null)throw new InvalidOperationException(failure);
            if(s.Lives.Single(x=>x.ActorId==targetId).Dead)return;
            string eventId=EventIdentity("ammunition-bleed",hitId);
            if(s.PeriodicRiderEvents.Any(x=>x.EventId==eventId))throw new InvalidOperationException("Ammunition hit already applied.");
            uint random=s.RandomState;
            if(ImmuneToPeriodicFamily(s,targetId,AmmunitionBleedRules.FamilyId)) {
                AppendPeriodicEvent(s,new PeriodicRiderEventRecord(eventId,PeriodicRiderEventKind.Prevented,PeriodicRiderOutcome.Immune,
                    s.Revision+1,s.RuleClock,-1,cause.Actor,targetId,"",AmmunitionBleedRules.SourceId,true,
                    0,0,AmmunitionBleedRules.MedicineDc,0,0,0,random,random,0));
                return;
            }
            long marker=NextStartSlot(s,targetId);
            // One ammunition record per target, including hits from different shooters.
            var prior=s.PeriodicRiders.SingleOrDefault(x=>x.Present&&x.TargetId==targetId&&AmmunitionBleedRules.IsProfile(x));
            string riderId;
            if(prior!=null) {
                riderId=prior.Id;
                s.PeriodicRiders=s.PeriodicRiders.Select(x=>x.Id==prior.Id
                    ?x.Refresh(marker,AmmunitionBleedRules.TickCount):x).ToArray();
            } else {
                riderId=EventIdentity("ammunition-bleed-rider",hitId);
                var rider=new PeriodicRiderRecord(riderId,AmmunitionBleedRules.ProfileId,AmmunitionBleedRules.FamilyId,cause.Actor,
                    AmmunitionBleedRules.SourceId,targetId,hitId,AmmunitionBleedRules.DamageType,AmmunitionBleedRules.MedicineDc,
                    s.Revision+1,s.RuleClock,marker,AmmunitionBleedRules.TickCount);
                s.PeriodicRiders=s.PeriodicRiders.Concat(new[]{rider}).ToArray();
            }
            AppendPeriodicEvent(s,new PeriodicRiderEventRecord(eventId,prior==null?PeriodicRiderEventKind.Applied:PeriodicRiderEventKind.Refreshed,
                PeriodicRiderOutcome.None,s.Revision+1,s.RuleClock,-1,cause.Actor,targetId,riderId,AmmunitionBleedRules.SourceId,false,
                0,0,AmmunitionBleedRules.MedicineDc,0,0,0,random,random,0));
        }
    }
}
#endif
