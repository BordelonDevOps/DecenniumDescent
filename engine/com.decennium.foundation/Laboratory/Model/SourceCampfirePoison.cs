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
        private bool sourceCampfirePoison;
        private static readonly string[] SourcePoisonVials={"camp.party.thief.glass-vial.1","camp.party.thief.glass-vial.2","camp.party.thief.glass-vial.3"};
        private static readonly string[] SourcePoisonRecipes={"poison.bloodleech","poison.crippler","poison.venombite"};
        private const string SourcePoisonFood="camp.party.thief.rations-1-day.1.food";
        private const string SourcePoisonWater="camp.party.thief.waterskin.1.water";

        internal TestOnlySharedWorldPolicy EnableSourceCampfirePoison()
        {
            if(initializationStarted||!sourceCampfireBlessing||sourceCampfirePoison)
                throw new InvalidOperationException("Source poison requires a fresh source Blessing policy.");
            sourceCampfirePoison=true;
            ContentFingerprint=CampfirePoisonProfile.Prefix+TestOnlyContentManifest.Hash(ContentFingerprint
                +"|source-poison-v1|initial-watch-0-28800|party-secured-site-access-5x5|enemies-nonlocal-until-entry"
                +"|authored-zero-pressure-exposure|actor-bound-single-supplies-fact|real-kit-vials-worker|no-nutrition-proration"
                +"|rest-114fc01d-f75d-5def-bb53-7c1446fd3ae5|effects-709837b8-e564-515e-8858-985735fae1b5|wire125");
            return this;
        }
        private static NativeCommandConstraintV1 SourcePoisonConstraint(string code,[CallerLineNumber]int line=0)
            =>new NativeCommandConstraintV1(code,"engine/com.decennium.foundation/Laboratory/Model/SourceCampfirePoison.cs",line);
        private static bool SourcePoisonCommand(CommandKind kind)=>kind==CommandKind.BeginPoisonPreparation
            ||kind==CommandKind.InterruptPoisonPreparation||kind==CommandKind.ApplyPreparedPoison;

        // This authored pre-encounter site is a bounded operational input, not a travel,
        // safety-acquisition, general provisioning or enemy-awareness procedure.
        private static NativeCommandConstraintV1 SourcePoisonPhaseConstraint(Snapshot s,Command c)
        {
            if(CampfireApproachProfile.IsSelected(s))return SourceApproachPhaseConstraint(s,c);
            if(!CampfirePoisonProfile.IsSelected(s))return null;
            if(!CampfirePoisonProfile.IsLocal(s,c.Actor))return SourcePoisonConstraint("ActorNotPresentAtPreparationSite");
            if(s.SourcePoison.EnemiesLocal)return c.Kind==CommandKind.AdvanceClock
                ||c.Kind==CommandKind.BeginPoisonPreparation||c.Kind==CommandKind.InterruptPoisonPreparation
                    ?SourcePoisonConstraint("PreparationWindowClosed"):null;
            if(c.Kind==CommandKind.BeginPoisonPreparation||c.Kind==CommandKind.InterruptPoisonPreparation||c.Kind==CommandKind.AdvanceClock)return null;
            if(c.Kind==CommandKind.BeginFixedEncounter)return s.SourcePoison.Active==null?null:SourcePoisonConstraint("PreparationRequiresInterruption");
            return SourcePoisonConstraint("PreparationStageCapabilityUnavailable");
        }
        private static bool SourcePoisonPristine(Snapshot s)
        {
            return !s.InventoryCombat&&s.Encounter==null&&s.WorldTraversals.Length==0
                &&s.Lives.All(x=>!x.Dead&&x.Hp==x.MaximumHp&&x.TemporaryHp==0&&x.LinkedInjuries.Count==0&&!x.Stable)
                &&s.ResonancePools.All(x=>x.Current==x.Maximum)
                &&s.CharacterHitDice.All(x=>!x.Spent)&&s.SourceBlessing.Uses.Count==0&&s.SourceBlessing.Activities.Count==0
                &&s.SourceLayOnHands.Uses.Count==0&&s.SourceSmite.Offers.Count==0&&s.SourceInvocation.Uses.Count==0
                &&s.HealingRites.Length==0&&s.SourceConsecration.Zones.Count==0&&s.MercySelections.Length==0&&s.MercyHealing.Length==0
                &&s.MeleeAttacks.Length==0&&s.PeriodicRiders.Length==0
                &&s.Lives.All(x=>!View(s,x.ActorId).Unaware&&ExpeditionStrainRules.Current(s,x.ActorId).Level==0)
                &&s.Lives.All(x=>TestOnlyClubAttackPolicy.ConditionsFor(s,x.ActorId).Applications.Count==0);
        }
        private static bool SourcePoisonSupplyAccess(Snapshot s,string id,NutritionKind nutrition,out RuleQuantity amount)
        {
            amount=default;
            var inventory=s.InventoryLots.SingleOrDefault(x=>x.LotId==id&&x.OwnerId==CampfirePoisonProfile.OwnerId&&x.Nutrition==nutrition);
            var lot=s.Work.Lots.SingleOrDefault(x=>x.Id==id&&x.CustodianId==CampfirePoisonProfile.OwnerId);
            if(inventory==null||lot==null||inventory.FreshUntil.HasValue&&inventory.FreshUntil.Value<=s.RuleClock)return false;
            // Access here means supplies available within the authored shared rest site.
            // No pickup, consumption, ration-to-reagent conversion or day settlement occurs.
            bool access=lot.LocationId=="ground.0.0"||lot.LocationId==CampfirePoisonProfile.OwnerId;
            var vessel=s.Vessels.SingleOrDefault(x=>x.Id==lot.LocationId);
            if(vessel!=null)access=vessel.OwnerId==CampfirePoisonProfile.OwnerId
                &&(vessel.LocationId=="ground.0.0"||vessel.LocationId==CampfirePoisonProfile.OwnerId)
                &&s.VesselContents.Any(x=>x.LotId==id&&x.VesselId==vessel.Id);
            if(!access)return false;
            amount=s.Work.AvailableAmount(id);return amount>default(RuleQuantity);
        }
        private static NativeCommandConstraintV1 SourcePoisonRestAccess(Snapshot s,SourcePoisonRestAttempt active)
        {
            if(s.SourcePoison.EnemiesLocal||!SourcePoisonPristine(s))return SourcePoisonConstraint("PreparationRequiresPristineSecuredStage");
            if(s.Actors.Where(x=>CampfireSourceScenario.Party.Contains(x.Id)).Any(x=>x.X<0||x.X>4||x.Y<0||x.Y>4))
                return SourcePoisonConstraint("PreparationSiteAccessUnavailable");
            foreach(string id in SourcePoisonVials.Prepend(CampfirePoisonProfile.KitId)) {
                var item=s.PortableEquipment.SingleOrDefault(x=>x.Id==id);
                if(item==null||item.OwnerId!=CampfirePoisonProfile.OwnerId||item.CustodianId!=CampfirePoisonProfile.OwnerId
                    ||!PortableEquipmentRules.Accessible(s,CampfirePoisonProfile.OwnerId,item)
                    ||active==null&&PortableEquipmentRules.HasPendingClaim(s,item))return SourcePoisonConstraint("PreparationEquipmentUnavailable");
            }
            if(!SourcePoisonSupplyAccess(s,SourcePoisonFood,NutritionKind.FoodPounds,out _)
                ||!SourcePoisonSupplyAccess(s,SourcePoisonWater,NutritionKind.WaterPints,out _))return SourcePoisonConstraint("PreparationSuppliesUnavailable");
            if(s.Work.WorkerIntervals.Any(x=>x.WorkerId==CampfirePoisonProfile.OwnerId&&x.JobId!=active?.Id
                &&x.Start<new RuleTime(CampfirePoisonProfile.WatchSeconds)&&x.End>s.RuleClock))return SourcePoisonConstraint("PreparationWorkerOccupied");
            return null;
        }
        private NativeCommandConstraintV1 SourcePoisonCommandConstraintV1(Snapshot s,Command c)
        {
            if(!CampfirePoisonProfile.IsSelected(s))return SourcePoisonConstraint("SourcePoisonUnavailable");
            var shape=CampfirePoisonProfile.PayloadConstraintV1(s,c);if(shape!=null)return shape;
            if(c.Actor!=CampfirePoisonProfile.OwnerId)return SourcePoisonConstraint("PreparationNotOwned");
            if(c.Kind==CommandKind.InterruptPoisonPreparation)return s.SourcePoison.Active?.Id==c.Target?null:SourcePoisonConstraint("NoMatchingPoisonPreparation");
            if(c.Kind==CommandKind.ApplyPreparedPoison)return SourcePoisonCoatingConstraintV1(s,c);
            if(c.Kind!=CommandKind.BeginPoisonPreparation||c.Target!=CampfirePoisonProfile.SiteId)return SourcePoisonConstraint("PreparationSiteUnavailable");
            if(!s.SourcePoison.PreparationOpen||s.RuleClock!=default(RuleTime))return SourcePoisonConstraint("InitialPreparationWatchUnavailable");
            if(s.SourcePoison.Active!=null)return SourcePoisonConstraint("PreparationAlreadyActive");
            if(s.SourcePoison.Attempts.Count>=CampfirePoisonProfile.MaxAttempts)return SourcePoisonConstraint("PreparationHistoryFull");
            if(!Validation.ValidId(c.Id+".dose.bloodleech")||!Validation.ValidId(c.Id+".occupancy"))return SourcePoisonConstraint("PreparationIdentityCapacityReached");
            if(PendingCalendarChoice(s)||ManufacturingChoicePending(s)||HasPendingRecoveryOffer(s))return SourcePoisonConstraint("PreparationChoicePending");
            return SourcePoisonRestAccess(s,null);
        }
        private NativeCommandConstraintV1 SourcePoisonClockConstraintV1(Snapshot s,Command c)
        {
            var payload=WorldAdvancePayloadConstraintV1(c);if(payload!=null)return payload;
            if(c.Actor!=CampfirePoisonProfile.OwnerId||s.SourcePoison.Active==null||s.SourcePoison.EnemiesLocal)
                return SourcePoisonConstraint("PreparationClockUnavailable");
            if(c.Combat!=null||c.Advancement!=null||c.Ranged!=null||c.PoisonApply!=null)return SourcePoisonConstraint("UnexpectedPreparationClockPayload");
            var endpoint=CampGreens.Add(s.RuleClock,new RuleTime(c.X,c.Y));
            if(endpoint>new RuleTime(CampfirePoisonProfile.WatchSeconds))return SourcePoisonConstraint("PreparationClockBeyondInitialWatch");
            return SourcePoisonRestAccess(s,s.SourcePoison.Active);
        }
        private NativeCommandConstraintV1 SourcePoisonCoatingConstraintV1(Snapshot s,Command c,bool ordinary=false)
        {
            if(ordinary&&(!CampfireApproachProfile.IsSelected(s)||s.Encounter!=null))return SourcePoisonConstraint("OrdinaryPoisonCoatingUnavailable");
            if(!ordinary&&(!s.InventoryCombat||s.Encounter==null||!s.SourcePoison.EnemiesLocal))return SourcePoisonConstraint("PoisonCoatingRequiresEncounter");
            if(PendingCalendarChoice(s)||ManufacturingChoicePending(s)||HasPendingRecoveryOffer(s))return SourcePoisonConstraint("TacticalChoicePending");
            if(!ordinary&&(s.Encounter.CurrentActor!=c.Actor||s.InventoryTurnActor!=c.Actor
                ||s.WorldSchedule.ProcessedSlot!=s.WorldSchedule.SlotAt(s.RuleClock)
                ||s.WorldSchedule.LatestStart(c.Actor,s.WorldSchedule.ProcessedSlot)!=s.Encounter.TurnOrdinal
                ||Interval(s,c.Actor).LastStart!=s.Encounter.TurnOrdinal))return SourcePoisonConstraint("WrongRegularTurn");
            if(TestOnlyClubAttackPolicy.HasUnprocessedConditionDeadline(s))return SourcePoisonConstraint("ConditionBoundaryPending");
            if(!CapableWorker(s,c.Actor)||!Permissions(s,c.Actor).BonusAction)return SourcePoisonConstraint("ConditionPreventsBonusAction");
            if(!ordinary&&!CharacterAdvancementRules.BonusActionAvailable(s,c.Actor))return SourcePoisonConstraint("BonusActionUnavailable");
            if(OrdinaryInventory.Busy(s,c.Actor)||CharacterAdvancementRules.Busy(s,c.Actor))return SourcePoisonConstraint("PoisonCoatingWorkerOccupied");
            var dose=s.SourcePoison.Doses.SingleOrDefault(x=>x.Id==c.PoisonApply.DoseId&&x.ActorId==c.Actor);
            if(dose==null||s.SourcePoison.Coatings.Any(x=>x.DoseId==dose.Id))return SourcePoisonConstraint("PreparedPoisonDoseUnavailable");
            var vial=s.PortableEquipment.SingleOrDefault(x=>x.Id==dose.VialId);
            var weapon=s.PortableEquipment.SingleOrDefault(x=>x.Id==c.Target);
            var ready=s.MeleeWeaponReadiness.SingleOrDefault(x=>x.ItemId==c.Target);
            if(vial==null||vial.OwnerId!=c.Actor||vial.CustodianId!=c.Actor||!PortableEquipmentRules.Accessible(s,c.Actor,vial)
                ||PortableEquipmentRules.HasPendingClaim(s,vial))return SourcePoisonConstraint("PoisonVialUnavailable");
            if(weapon==null||weapon.OwnerId!=c.Actor||weapon.CustodianId!=c.Actor||weapon.ParentId!=""||weapon.Placement!=PortablePlacement.Carried
                ||!SourceMeleeWeaponRules.IsWeaponProfile(weapon.ProfileId)||ready?.Kind!=WeaponReadinessKind.Held
                ||!s.Lives.Single(x=>x.ActorId==c.Actor).HeldItems.Contains(weapon.Id)||!PortableEquipmentRules.Accessible(s,c.Actor,weapon)
                ||PortableEquipmentRules.HasPendingClaim(s,weapon))return SourcePoisonConstraint("PoisonRequiresHeldMeleeWeapon");
            if(SourceMeleeFreeHands(s,c.Actor)<1)return SourcePoisonConstraint("PoisonRequiresFreeHand");
            if(s.SourcePoison.Coatings.Any(x=>x.WeaponId==weapon.Id&&x.Present))return SourcePoisonConstraint("WeaponAlreadyCoated");
            if(s.SourcePoison.Coatings.Count>=CampfirePoisonProfile.MaxCoatings)return SourcePoisonConstraint("PoisonCoatingHistoryFull");
            return null;
        }
        private NativeResolutionFailureV1 ResolveSourcePoisonFailureV1(Snapshot s,Command c)
        {
            var failure=SourcePoisonCommandConstraintV1(s,c);if(failure!=null)return failure;
            if(c.Kind==CommandKind.InterruptPoisonPreparation) {EndSourcePoisonRest(s,c,RestIntervalStatus.Interrupted,"explicit-interruption");return null;}
            if(c.Kind==CommandKind.ApplyPreparedPoison) {
                int hands=SourceMeleeFreeHands(s,c.Actor);
                if(!CharacterAdvancementRules.SpendBonusAction(s,c.Actor))throw new InvalidOperationException("Assessed poison Bonus Action disappeared.");
                s.SourcePoison=s.SourcePoison.WithCoatings(s.SourcePoison.Coatings.Append(new SourcePoisonCoatingRecord(c.Id,s.Revision+1,c.Actor,
                    c.PoisonApply.DoseId,c.Target,s.WorldSchedule.Id,s.Encounter.TurnOrdinal,s.RuleClock,hands)));
                return null;
            }
            SourcePoisonSupplyAccess(s,SourcePoisonFood,NutritionKind.FoodPounds,out var food);
            SourcePoisonSupplyAccess(s,SourcePoisonWater,NutritionKind.WaterPints,out var water);
            var attempt=new SourcePoisonRestAttempt(c.Id,s.Revision+1,c.Actor,CampfirePoisonProfile.SiteId,CampfirePoisonProfile.KitId,
                SourcePoisonVials,c.Id+".occupancy",CampfirePoisonProfile.SuppliesFactId,SourcePoisonFood,food,SourcePoisonWater,water);
            s.Work=s.Work.Reserve(attempt.Id,new[]{new WorkerInterval(attempt.WorkerIntervalId,attempt.Id,c.Actor,attempt.StartedAt,attempt.ScheduledEnd)},Array.Empty<ResourceReservation>());
            s.SourcePoison=s.SourcePoison.WithAttempts(s.SourcePoison.Attempts.Append(attempt));return null;
        }
        private static void EndSourcePoisonRest(Snapshot s,Command c,RestIntervalStatus status,string reason)
        {
            var active=s.SourcePoison.Active;if(active==null)throw new InvalidOperationException("Actual preparation required.");
            s.Work=s.Work.CancelFutureWork(active.Id,s.RuleClock);
            s.SourcePoison=s.SourcePoison.WithAttempts(s.SourcePoison.Attempts.Select(x=>x.Id==active.Id?x.WithEnd(status,c.Id,s.Revision+1,s.RuleClock,reason):x));
            if(status!=RestIntervalStatus.Completed)return;
            var output=SourcePoisonRecipes.Select((recipe,i)=>new SourcePreparedPoisonDose(active.Id+".dose."+recipe.Substring("poison.".Length),
                active.ActorId,recipe,active.VialIds[i],active.KitId,active.Id,active.SuppliesFactId,c.Id,s.Revision+1,s.RuleClock));
            s.SourcePoison=s.SourcePoison.WithDoses(s.SourcePoison.Doses.Concat(output));
        }
        private static void SettleSourcePoisonRest(Snapshot s,Command c)
        {
            if(!CampfirePoisonProfile.IsSelected(s)||s.SourcePoison.Active==null)return;
            var active=s.SourcePoison.Active;var access=SourcePoisonRestAccess(s,active);
            if(access!=null){EndSourcePoisonRest(s,c,RestIntervalStatus.Interrupted,access.NativeCode);return;}
            if(s.RuleClock==active.ScheduledEnd)EndSourcePoisonRest(s,c,RestIntervalStatus.Completed,"completed-initial-watch");
        }
        private static IEnumerable<CommandCost> SourcePoisonCosts(Command c)
            =>c.Kind==CommandKind.ApplyPreparedPoison?new[]{new CommandCost("bonus-action","",1),new CommandCost("prepared-poison",c.PoisonApply.DoseId,1)}:Array.Empty<CommandCost>();
        private IEnumerable<Command> DiscoverSourcePoison(Snapshot s,Authority authority,string actor)
        {
            if(actor!=CampfirePoisonProfile.OwnerId||!CampfirePoisonProfile.IsSelected(s))yield break;
            string prefix="poison.option."+s.Revision.ToString(CultureInfo.InvariantCulture);
            if(!s.SourcePoison.EnemiesLocal) {
                var active=s.SourcePoison.Active;
                var c=new Command(prefix+".preparation",actor,s.Revision,active==null?CommandKind.BeginPoisonPreparation:CommandKind.InterruptPoisonPreparation,
                    active?.Id??CampfirePoisonProfile.SiteId);
                if(SourcePoisonCommandConstraintV1(s,c)==null)yield return c;
                if(active!=null&&authority.CanAdvanceClock) {
                    var remaining=CampGreens.Subtract(active.ScheduledEnd,s.RuleClock);
                    if(remaining.Numerator<=int.MaxValue&&remaining.Denominator<=int.MaxValue)
                        yield return new Command(prefix+".clock",actor,s.Revision,CommandKind.AdvanceClock,x:(int)remaining.Numerator,y:(int)remaining.Denominator);
                }
                yield break;
            }
            int index=0;
            foreach(var dose in s.SourcePoison.Doses.Where(x=>!s.SourcePoison.Coatings.Any(c=>c.DoseId==x.Id)))
                foreach(var weapon in s.MeleeWeaponReadiness.Where(x=>x.Kind==WeaponReadinessKind.Held)) {
                    var c=new Command(prefix+".coat."+(index++).ToString(CultureInfo.InvariantCulture),actor,s.Revision,CommandKind.ApplyPreparedPoison,
                        weapon.ItemId,poisonApply:new SourcePoisonApplyRequest(dose.Id));
                    if(SourcePoisonCommandConstraintV1(s,c)==null)yield return c;
                }
        }
    }
}
#endif
