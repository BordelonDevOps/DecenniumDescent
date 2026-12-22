#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        private bool sourceCampfireOverwatch;
        internal TestOnlySharedWorldPolicy EnableSourceCampfireOverwatch()
        {
            if(initializationStarted||!sourceCampfirePoison||sourceCampfireOverwatch||periodicRider!=null
                ||overwatchRuntime!=null||overwatchExecution!=null)
                throw new InvalidOperationException("Source Overwatch requires a fresh source poison policy.");
            sourceCampfireOverwatch=true;
            periodicRider=PeriodicRiderFixture.ForSourceProducedOverwatch();
            ContentFingerprint=CampfireOverwatchProfile.Prefix+TestOnlyContentManifest.Hash(ContentFingerprint+"|"+periodicRider.Key
                +"|source-overwatch-v1|actual-soldier-crossbow-ammunition|movement-entry-and-inside-only"
                +"|open-calibration-5x5-supported-ground|all-nine-zone-cells|no-attack-or-reveal-trigger"
                +"|sign-vector-push-no-two-blocked-corners|scope-1fe271db-c95f-505f-9a1f-857278851029|wire126");
            return this;
        }
        private static NativeCommandConstraintV1 SourceOverwatchConstraint(string code,[CallerLineNumber]int line=0)
            =>new NativeCommandConstraintV1(code,"engine/com.decennium.foundation/Laboratory/Model/SourceCampfireOverwatch.cs",line);
        private static bool SourceOverwatchCommand(CommandKind kind)=>kind==CommandKind.DesignateOverwatch
            ||kind==CommandKind.RespondOverwatch||kind==CommandKind.ResolveOverwatchRider;
        private static void InitializeSourceOverwatch(Snapshot s)
        {
            if(!CampfireOverwatchProfile.IsSelected(s))return;
            long start=s.WorldIntervals.Single(x=>x.ActorId==CampfireOverwatchProfile.OwnerId).LastStart;
            if(start>=0)s.OverwatchIntervals=new[]{new OverwatchIntervalRecord(CampfireOverwatchProfile.OwnerId,checked((int)start))};
        }
        private static RepeatingCrossbowRecord SourceOverwatchWeapon(Snapshot s,string owner)
            =>s.RepeatingCrossbows.SingleOrDefault(x=>x.Id==CampfireOverwatchProfile.WeaponId&&x.OwnerId==owner
                &&x.CustodianId==owner&&x.HeldBy==owner&&s.Lives.Single(l=>l.ActorId==owner).HeldItems.Contains(x.Id));
        private static bool SourceOverwatchShotSubject(Snapshot s,string owner,string target)
            =>CampfireOverwatchProfile.Owns(s,owner)&&CampfireSourceScenario.Enemies.Contains(target)
                &&CampfirePoisonProfile.IsLocal(s,owner)&&CampfirePoisonProfile.IsLocal(s,target)
                &&!SoldierTacticalFeatures.IsAlly(s,owner,target);
        private static bool SourceOverwatchZoneSupported(Snapshot s,int x0,int y0)
        {
            if(x0<0||y0<0||x0>(CampfireApproachProfile.IsSelected(s)?CampfireApproachProfile.Width-3:2)
                ||y0>(CampfireApproachProfile.IsSelected(s)?CampfireApproachProfile.Height-3:2))return false;
            for(int x=0;x<3;x++)for(int y=0;y<3;y++)
                if(!SharedDeclaredGeometry.SupportsAnchorAt(s,x0+x,y0+y,ObservationRules.Enabled(s)))return false;
            return true;
        }
        private static bool SourceOverwatchZoneVisible(Snapshot s,string actor,int x0,int y0)
        {
            if(!CampfirePoisonProfile.IsLocal(s,actor)||!TestOnlyClubAttackPolicy.Aware(s,actor)
                ||TestOnlyClubAttackPolicy.ConditionsFor(s,actor).View().BlocksSight
                ||!CampfireCompletionProfile.IsSelected(s)&&(!SourceOverwatchZoneSupported(s,x0,y0)||!ZoneWithinWeaponRange(s,actor,x0,y0)))return false;
            // Older profiles retain the exposed calibration arena. Source133 binds
            // every footprint cell to the actual normal-light sight geometry.
            if(CampfireApproachProfile.IsSelected(s)
                &&!ObservationGeometry.EntireThreeCellFootprintVisible(s,actor,x0,y0))return false;
            return true;
        }
        internal static bool SourceOverwatchAttackTriggerUnavailable(Snapshot s,string attacker,string victim)
        {
            if(!CampfireOverwatchProfile.IsSelected(s)||CampfireCoordinatedProfile.IsSelected(s))return false;
            var body=s.Actors.SingleOrDefault(x=>x.Id==attacker);if(body==null)return false;
            return s.OverwatchDesignations.Any(z=>z.Status==OverwatchDesignationStatus.Active
                &&CurrentOverwatchInterval(s,z.OwnerId)?.LastRegularStart==z.LastRegularStart
                &&SourceOverwatchShotSubject(s,z.OwnerId,attacker)&&SoldierTacticalFeatures.IsAlly(s,z.OwnerId,victim)
                &&SourceApproachSpatial.Contains(s,z,attacker)&&SourceOverwatchPotentialShot(s,z,attacker));
        }
        private static bool SourceOverwatchShotCapacity(Snapshot s,string owner,string target)
            =>s.RangedAttacks.Length<128
                &&(s.SchemaVersion<Snapshot.SoldierTacticalTechniquesSchema||s.TacticalAttackAudits.Length<CampfireContinuationProfile.Limit(s,SoldierTacticalFeatureValidation.MaxAttackAudits))
                &&s.OverwatchRiderChoices.Length<OverwatchExecutionValidation.MaxRiderChoices
                &&TestOnlyClubAttackPolicy.DamageConditionCapacity(s,target)
                &&s.SourceAuraSaves.Length<=CampfireContinuationProfile.Limit(s,CampfireMeleeProfile.MaxAuraSaves)-2
                &&s.SourcePoison.Consumptions.Count<=CampfirePoisonProfile.MaxConsumptions-2
                &&SourcePoisonRules.AssessAttackCapacity(s,owner,target,"")==null;
        private static bool SourceOverwatchPotentialShot(Snapshot s,OverwatchDesignationRecord zone,string target)
        {
            string owner=zone.OwnerId;
            var interval=CurrentOverwatchInterval(s,owner);
            var weapon=SourceOverwatchWeapon(s,owner);
            var targetLife=s.Lives.SingleOrDefault(x=>x.ActorId==target);
            if(!SourceOverwatchShotSubject(s,owner,target)||interval?.ShotStatus!=OverwatchShotStatus.Available
                ||interval.LastRegularStart!=zone.LastRegularStart||!s.TacticalActors.Any(x=>x.ActorId==owner&&x.ReactionAvailable)
                ||!s.WorldIntervals.Any(x=>x.ActorId==owner&&x.ReactionAvailable)||!Permissions(s,owner).Reaction
                ||!ActorLifeRules.CanAct(s,owner)||TestOnlyClubAttackPolicy.ActiveStance(s,owner)?.Kind==CombatStance.Focused
                ||TestOnlyClubAttackPolicy.PhysicalAttackFailure(s,owner)!=null
                ||weapon==null||weapon.LoadedBoltLots.Count==0||RepeatingCrossbowAttackHands(s,owner,weapon)<2
                ||targetLife==null||targetLife.Dead||!TestOnlyClubAttackPolicy.CanSee(s,owner,target))return false;
            var lot=s.AmmunitionLots.SingleOrDefault(x=>x.Id==weapon.LoadedBoltLots[0]);
            // Source126 admits only this finite Standard lot, so the separate Bleed-tip
            // projectile application capacity predicate cannot apply in this profile.
            if(lot==null||lot.Id!=CampfireOverwatchProfile.AmmoLotId||lot.ProfileId!=SoldierSniperShotRules.Standard
                ||lot.OwnerId!=owner||lot.CustodianId!=owner||!s.RangedCombatants.Any(x=>x.ActorId==owner)
                ||!SourceOverwatchShotCapacity(s,owner,target))return false;
            var a=s.Actors.Single(x=>x.Id==owner);var b=s.Actors.Single(x=>x.Id==target);
            return SourceApproachSpatial.Within(s,a,b,RepeatingCrossbowShotRules.MaximumRangeFeet)
                &&(!ObservationRules.Enabled(s)||ObservationRules.LocationKnown(s,owner,target)&&ObservationGeometry.LineOfEffectClear(s,owner,target))
                &&CampfireTacticalProfile.Cover(s,owner,target)!=CombatCover.Total;
        }
        private static bool SourceOverwatchPushDestinationClear(Snapshot s,string target,int x,int y,int dx,int dy)
        {
            if(dx==0&&dy==0)return false;
            bool Supported(int cx,int cy)=>SharedDeclaredGeometry.SupportsAnchorAt(s,cx,cy,ObservationRules.Enabled(s));
            if(WorldSpatialQueries.Step(s,target,x,y,x+dx,y+dy,true,true,Supported)!=SpatialStepFailure.None)return false;
            // Use the exact source-built body facts. The bounded roster has Small/Medium
            // bodies, and no express feature admitting passage through a hostile body.
            int SizeRank(string actor) {
                switch(CampfireSourceRosterContent.Size(actor)) {
                    case "Small":return 0;
                    case "Medium":return 1;
                    default:throw new InvalidOperationException("Source Overwatch body size is unsupported.");
                }
            }
            int targetSize=SizeRank(target);
            bool SideBlocked(int cx,int cy)=>!Supported(cx,cy)||s.Actors.Any(a=>a.Id!=target&&a.X==cx&&a.Y==cy
                &&CampfirePoisonProfile.IsLocal(s,a.Id)&&!SoldierTacticalFeatures.IsAlly(s,target,a.Id)
                &&Math.Abs(SizeRank(a.Id)-targetSize)<2);
            return PlanarCombatGeometry.NeighborPassesCornerRule(new CombatCell(x,y),new CombatCell(x+dx,y+dy),
                SideBlocked(x+dx,y),SideBlocked(x,y+dy));
        }
        private static bool SourceOverwatchUnexpectedPayload(Command c)
            =>c.Inventory!=null||c.Advancement!=null||c.Ranged!=null||c.SuppressionFire!=null||c.DefensiveFormation!=null
                ||c.ExpeditionAssignment!=null||c.HarvestSelection!=null||c.MiningSelection!=null||c.ProspectingExposure!=null
                ||c.RouteMappingWork!=null||c.IntimidatingPresence!=null||c.HealingRite!=null||c.MercySelection!=null
                ||c.SpellCast!=null||c.Guidance!=null||c.SanctuaryResponse!=null||c.DivineInvocation!=null
                ||c.LayOnHands!=null||c.MercifulSmite!=null||c.SmiteHealing!=null||c.PoisonApply!=null||c.GetConsecrateRequest()!=null;
        private NativeCommandConstraintV1 SourceOverwatchCommandConstraintV1(Snapshot s,Command c)
        {
            if(!CampfireOverwatchProfile.IsSelected(s)||!sourceCampfireOverwatch)return SourceOverwatchConstraint("SourceOverwatchUnavailable");
            if(!SourceOverwatchCommand(c.Kind)||SourceOverwatchUnexpectedPayload(c))return SourceOverwatchConstraint("InvalidOverwatchPayload");
            if(!CampfireOverwatchProfile.Owns(s,c.Actor))return SourceOverwatchConstraint("FeatureNotOwned");
            if(!s.InventoryCombat||s.Encounter==null)return SourceOverwatchConstraint("OverwatchRequiresTacticalCombat");
            if(c.Kind==CommandKind.DesignateOverwatch) {
                if(c.Combat!=null||c.OverwatchRider!=OverwatchRider.None)return SourceOverwatchConstraint("InvalidOverwatchDesignation");
                return AssessOverwatchDesignationConstraintV1(s,c,out _);
            }
            if(c.Kind==CommandKind.RespondOverwatch) {
                var offer=PendingOverwatchOffer(s);var request=c.Combat;
                if(offer==null)return SourceOverwatchConstraint("NoPendingOverwatchChoice");
                if(TestOnlyClubAttackPolicy.PendingMove(s)!=null||NextPostStepChoice(s)!=PostStepChoiceKind.Overwatch
                    ||s.OverwatchRiderChoices.Any(x=>x.Status==OverwatchRiderChoiceStatus.Pending))return SourceOverwatchConstraint("EarlierPostStepChoicePending");
                if(request==null||c.Actor!=offer.OwnerId||c.Target!=offer.Id||request.TurnId!=s.Encounter.CurrentTurnId
                    ||request.WeaponId!=""||request.FeatureId!=""||request.WeaponAbility.HasValue||request.WeaponGripHands!=0
                    ||request.Stance!=0||request.Knockout!=AttackKnockoutMode.OrdinaryOutcome
                    ||request.PressInstruction!=PressHitInstruction.ArmOrReplace||c.X!=0||c.Y!=0||c.OverwatchRider!=OverwatchRider.None)
                    return SourceOverwatchConstraint("InvalidOverwatchResponse");
                return TryBuildOverwatchShot(s,offer,out _)?null:SourceOverwatchConstraint("OverwatchNoLongerEligible");
            }
            var pending=s.OverwatchRiderChoices.SingleOrDefault(x=>x.Status==OverwatchRiderChoiceStatus.Pending);
            if(pending==null)return SourceOverwatchConstraint("NoPendingOverwatchRiderChoice");
            if(c.Actor!=pending.OwnerId||c.Target!=pending.Id||c.X!=0||c.Y!=0||c.Combat!=null
                ||c.OverwatchRider==OverwatchRider.None||!Enum.IsDefined(typeof(OverwatchRider),c.OverwatchRider))
                return SourceOverwatchConstraint("InvalidOverwatchRiderChoice");
            if(c.OverwatchRider==OverwatchRider.Bleed&&(s.PeriodicRiders.Length>=PeriodicRiderValidation.MaxRiders
                ||s.PeriodicRiderEvents.Length>=PeriodicRiderValidation.MaxEvents))return SourceOverwatchConstraint("PeriodicRiderCapacityReached");
            if(c.OverwatchRider==OverwatchRider.Push&&TestOnlyClubAttackPolicy.ConditionsFor(s,pending.TargetId).View().Clauses.Has(ConditionClause.Staggered))
                return SourceOverwatchConstraint("UnsupportedStaggeredPush");
            if(c.OverwatchRider==OverwatchRider.Push&&(s.SourceAuraSaves.Length>=CampfireContinuationProfile.Limit(s,CampfireMeleeProfile.MaxAuraSaves)
                ||s.SourcePoison.Consumptions.Count>=CampfirePoisonProfile.MaxConsumptions))return SourceOverwatchConstraint("SourcePushHistoryCapacityReached");
            if(c.OverwatchRider==OverwatchRider.Push)return SourceHazardPushConstraint(s,pending);
            return null;
        }
        private IEnumerable<CommandCost> SourceOverwatchCosts(Snapshot s,Command c)
        {
            if(c.Kind==CommandKind.DesignateOverwatch)yield return new CommandCost("bonus-action","",1);
            if(c.Kind==CommandKind.RespondOverwatch&&c.Combat?.Choice==true) {
                yield return new CommandCost("reaction","",1);
                var weapon=SourceOverwatchWeapon(s,c.Actor);
                yield return new CommandCost("ammunition",weapon.LoadedBoltLots[0],1);
            }
        }
        private IEnumerable<Command> DiscoverSourceOverwatch(Snapshot s,string actor)
        {
            if(!CampfireOverwatchProfile.Owns(s,actor)||s.Encounter==null)return Enumerable.Empty<Command>();
            var result=new List<Command>();int index=0;
            void Add(CommandKind kind,string target,int x=0,int y=0,CombatRequest combat=null,OverwatchRider rider=OverwatchRider.None) {
                var c=new Command("overwatch.option."+s.Revision.ToString(CultureInfo.InvariantCulture)+"."+(index++).ToString(CultureInfo.InvariantCulture),
                    actor,s.Revision,kind,target,x,y,combat:combat,overwatchRider:rider);
                if(SourceOverwatchCommandConstraintV1(s,c)==null)result.Add(c);
            }
            var pending=s.OverwatchRiderChoices.SingleOrDefault(x=>x.Status==OverwatchRiderChoiceStatus.Pending);
            if(pending!=null) {
                foreach(var rider in new[]{OverwatchRider.Snare,OverwatchRider.Bleed,OverwatchRider.Push})Add(CommandKind.ResolveOverwatchRider,pending.Id,rider:rider);
                return result;
            }
            var offer=PendingOverwatchOffer(s);
            if(offer!=null) {
                foreach(bool choice in new[]{false,true})Add(CommandKind.RespondOverwatch,offer.Id,combat:new CombatRequest(s.Encounter.CurrentTurnId,choice:choice));
                return result;
            }
            // Every designation fails the same native bonus-action check when spent.
            // Responses and riders above remain discoverable independently.
            if(s.Encounter.CurrentActor==actor&&!PendingCalendarChoice(s)
                &&(!CampfireCompletionProfile.IsSelected(s)||CharacterAdvancementRules.BonusActionAvailable(s,actor)))
                for(int x=0;x<=(CampfireApproachProfile.IsSelected(s)?CampfireApproachProfile.Width-3:2);x++)
                    for(int y=0;y<=(CampfireApproachProfile.IsSelected(s)?CampfireApproachProfile.Height-3:2);y++)
                        Add(CommandKind.DesignateOverwatch,s.Encounter.CurrentTurnId,x,y);
            return result;
        }
    }
}
#endif
