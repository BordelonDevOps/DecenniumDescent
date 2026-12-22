#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;
using System.Globalization;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        // The plan is revocable intent in command history. There is no active
        // zone, second shot budget, ammunition escrow or reaction in staging.
        internal static string PreparedOverwatchFailure(Snapshot s,string actor,int x,int y)
        {
            if(!CampfireCoordinatedProfile.IsSelected(s)||!CampfireOverwatchProfile.Owns(s,actor))
                return "FeatureNotOwned";
            if(!SourceOverwatchZoneSupported(s,x,y))return "UnsupportedOverwatchPlacement";
            if(!ZoneWithinWeaponRange(s,actor,x,y))return "OverwatchZoneOutOfRange";
            if(!SourceOverwatchZoneVisible(s,actor,x,y))return "OverwatchZoneNotVisible";
            if(!ActorLifeRules.CanAct(s,actor)||!Permissions(s,actor).BonusAction
                ||TestOnlyClubAttackPolicy.PhysicalAttackFailure(s,actor)!=null)return "ActorCannotAct";
            if(!HasTacticalCrossbow(s,actor))return "OverwatchRequiresLoadedWeapon";
            if(!CharacterAdvancementRules.BonusActionAvailable(s,actor))return "BonusActionUnavailable";
            return null;
        }

        private static NativeCommandConstraintV1 PreparedWatchEntryFailure(Snapshot s,Command c)
        {
            if(!CampfireCoordinatedProfile.IsSelected(s))return null;
            var plan=CampfireCoordination.OverwatchPlan(s);
            if(plan==null)return null;
            var failure=PreparedOverwatchFailure(s,plan.Actor,plan.X,plan.Y);
            if(failure!=null)return SourceOverwatchConstraint(failure);
            return c.Actor==plan.Actor&&c.CampfireOpening?.Intent.Kind==CommandKind.SniperShot
                ?SourceOverwatchConstraint("BonusActionReservedForOverwatch"):null;
        }

        private static Command PayPreparedWatch(Snapshot s)
        {
            if(!CampfireCoordinatedProfile.IsSelected(s))return null;
            var plan=CampfireCoordination.OverwatchPlan(s);
            // Spend BEFORE recording the carry. Start one restores the paid
            // carry even if the initiative tie was settled by another actor.
            if(plan!=null&&!CharacterAdvancementRules.SpendBonusAction(s,plan.Actor))
                throw new InvalidOperationException("Prepared Overwatch lost its reserved Bonus Action.");
            return plan;
        }

        private static void ActivatePreparedWatch(Snapshot s,Command plan)
        {
            if(plan==null)return;
            int first=s.SourceApproach.Entry.Actors.Single(x=>x.ActorId==plan.Actor).FirstTurnOrdinal;
            // Assign the first ordinary interval now. OverwatchRegularStart is
            // idempotent at this ordinal, including after firing or holding.
            s.OverwatchIntervals=new[]{new OverwatchIntervalRecord(plan.Actor,first)};
            s.OverwatchDesignations=new[]{new OverwatchDesignationRecord(
                "overwatch.prepared."+(plan.ExpectedRevision+1).ToString(CultureInfo.InvariantCulture),plan.Actor,first,
                plan.X,plan.Y,s.SourceApproach.Entry.Revision)};
        }

        // Only the hostile actor's own action can generate a reveal. Moving
        // the viewer, refreshing a marker or entering combat is insufficient.
        private static bool UnseenBeforeWatchEvent(Snapshot s,Command c)
            =>CampfireCoordinatedProfile.IsSelected(s)&&s.InventoryCombat&&s.Encounter!=null
                &&c.Kind!=CommandKind.EndRegularTurn&&c.Kind!=CommandKind.SelectCombatStance
                &&CampfireSourceScenario.Enemies.Contains(c.Actor)
                &&s.OverwatchDesignations.Any(z=>z.Status==OverwatchDesignationStatus.Active)
                &&!ObservationRules.CanSee(s,CampfireOverwatchProfile.OwnerId,c.Actor);

        private void CompleteWatchEvent(Snapshot s,Command c,bool unseen)
        {
            if(!CampfireCoordinatedProfile.IsSelected(s)||!s.InventoryCombat||s.Encounter==null
                ||s.SourceProtective?.Pending!=null||s.MeleeAttacks.Any(a=>a.Pending)
                ||PendingOverwatchOffer(s)!=null)return;
            var zone=s.OverwatchDesignations.SingleOrDefault(x=>x.Status==OverwatchDesignationStatus.Active);
            long revision=s.Revision+1;
            if(zone==null||zone.CreatedRevision>=revision||
                CurrentOverwatchInterval(s,zone.OwnerId)?.ShotStatus!=OverwatchShotStatus.Available)return;

            // The resolution revision (which may be an Interpose or knockout
            // continuation) is the first point at which this attack is final.
            var melee=s.MeleeAttacks.LastOrDefault(a=>a.ResolvedRevision==revision);
            var shot=s.RangedAttacks.LastOrDefault(a=>a.Revision==revision);
            string attacker=melee?.AttackerId??shot?.AttackerId;
            string victim=melee?.TargetId??shot?.TargetId;
            bool attack=attacker!=null&&SoldierTacticalFeatures.IsAlly(s,zone.OwnerId,victim);
            string target=attack?attacker:unseen?c.Actor:null;
            if(target==null||!SourceOverwatchShotSubject(s,zone.OwnerId,target)
                ||!SourceApproachSpatial.Contains(s,zone,target)||!SourceOverwatchPotentialShot(s,zone,target)
                ||s.OverwatchOffers.Any(o=>o.DesignationId==zone.Id&&o.CreatedRevision==revision)
                ||s.OverwatchOffers.Length>=OverwatchExecutionValidation.MaxOffers)return;

            // Movement offers already added by the tactical continuation win
            // when a single step both reveals its mover and enters the zone.
            string origin=CampfireOverwatchProfile.EventReference(attack,revision);
            var offer=new OverwatchOfferRecord(OverwatchIdentity("offer|"+origin+"|"+zone.Id),
                origin,zone.OwnerId,target,zone.Id,revision,zone.CreatedRevision);
            if(TryBuildOverwatchShot(s,offer,out _))s.OverwatchOffers=s.OverwatchOffers.Append(offer).ToArray();
        }
    }
}
#endif
