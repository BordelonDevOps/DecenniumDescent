#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        private PortableKitFixture portableKit;
        private static bool PortableCommand(CommandKind kind)=>kind==CommandKind.HandlePortableEquipment||kind==CommandKind.EquipPortableItem
            ||kind==CommandKind.RemovePortableItem||kind==CommandKind.DoffPortableShield||kind==CommandKind.OpenPortableContainer||kind==CommandKind.ClosePortableContainer;
        private void InitializePortableEquipment(Snapshot s)
        {
            if(portableKit==null)return;
            PortableEquipmentRules.Initialize(s);
        }
        private static void InitializeSoldierPortableEquipment(Snapshot s)
        {
            if(s.SchemaVersion<Snapshot.SoldierInitialBuildSchema||s.PortableEquipment.Length!=0)
                throw new ArgumentException("Soldier starting equipment requires a clean schema28 physical-equipment ledger.");
            string actor=TestOnlyPolicy.ActorId;RuleQuantity Q(long value)=>new RuleQuantity(value);
            const string fitRule=SoldierInitialEquipmentIds.PackFitRule;
            var fitMembers=new[]{SoldierInitialEquipmentIds.Rations,SoldierInitialEquipmentIds.Waterskin,SoldierInitialEquipmentIds.Water,
                SoldierInitialEquipmentIds.Pitons,SoldierInitialEquipmentIds.Tinderbox};
            var rations=SoldierInitialEquipmentIds.Rations;var skin=SoldierInitialEquipmentIds.Waterskin;var water=SoldierInitialEquipmentIds.Water;
            var replacedStock=new[]{TestOnlyInventoryPolicy.FoodId,TestOnlyInventoryPolicy.WaterId};
            bool inheritedActorSkin=s.Vessels.Any(x=>x.Id==TestOnlyFillingPolicy.ActorSkinId&&x.OwnerId==actor&&x.CustodianId==actor)
                &&s.VesselContents.Count(x=>x.VesselId==TestOnlyFillingPolicy.ActorSkinId&&x.LotId==TestOnlyInventoryPolicy.WaterId)==1;
            if(s.Work.Reservations.Any(x=>replacedStock.Contains(x.LotId))
                ||s.InventoryLots.Any(x=>x.ParentId!=""&&replacedStock.Contains(x.ParentId))
                ||s.VesselContents.Any(x=>replacedStock.Contains(x.LotId)
                    &&!(x.LotId==TestOnlyInventoryPolicy.WaterId&&x.VesselId==TestOnlyFillingPolicy.ActorSkinId))
                ||s.VesselContents.Any(x=>x.VesselId==TestOnlyFillingPolicy.ActorSkinId&&x.LotId!=TestOnlyInventoryPolicy.WaterId)
                ||s.WaterFills.Any(x=>x.SourceLotId==TestOnlyInventoryPolicy.WaterId||x.DestinationId==TestOnlyFillingPolicy.ActorSkinId)
                ||s.VesselMoves.Any(x=>x.VesselId==TestOnlyFillingPolicy.ActorSkinId))
                throw new ArgumentException("Soldier starter stores cannot replace stock with active descendants, reservations or vessel assignments.");
            if(!inheritedActorSkin)throw new ArgumentException("Soldier starter stores require the inherited, unmodified actor waterskin fixture.");
            s.Work=new WorkLedger(s.Work.Lots.Where(x=>!replacedStock.Contains(x.Id)).Concat(new[]{
                new ResourceLot(rations,TestOnlyInventoryPolicy.FoodUnit,Q(20),SoldierInitialEquipmentIds.Pack,actor),
                new ResourceLot(water,TestOnlyInventoryPolicy.WaterUnit,Q(4),skin,actor)
            }),s.Work.WorkerIntervals,s.Work.Reservations);
            s.InventoryLots=s.InventoryLots.Where(x=>!replacedStock.Contains(x.LotId)).Concat(new[]{
                new InventoryLotRecord(rations,"",actor,Q(20),s.RuleClock,NutritionKind.FoodPounds,new RuleTime(2592000),InventoryAccess.Stowed),
                new InventoryLotRecord(water,"",actor,Q(4),s.RuleClock,NutritionKind.WaterPints,null,InventoryAccess.Stowed)
            }).ToArray();
            s.Vessels=s.Vessels.Where(x=>x.Id!=TestOnlyFillingPolicy.ActorSkinId)
                .Concat(new[]{new WaterVesselRecord(skin,WaterVesselProfile.Waterskin,actor,SoldierInitialEquipmentIds.Pack,actor)}).ToArray();
            s.VesselContents=s.VesselContents.Where(x=>x.VesselId!=TestOnlyFillingPolicy.ActorSkinId&&!replacedStock.Contains(x.LotId))
                .Concat(new[]{new VesselContentRecord(water,skin)}).ToArray();
            PortableEquipmentRecord Fixed(string id,string profile,string parent,PortablePlacement placement,long weight)
                =>FixedQ(id,profile,parent,placement,Q(weight));
            PortableEquipmentRecord FixedQ(string id,string profile,string parent,PortablePlacement placement,RuleQuantity weight)
                =>new PortableEquipmentRecord(id,profile,actor,actor,parent,placement,PortableLinkKind.None,"",PortableMassBasis.Fixed,weight,weight);
            var items=new[]{
                new PortableEquipmentRecord(SoldierInitialEquipmentIds.ChainMail,"armor-and-shields.chain-mail",actor,actor,"",PortablePlacement.Worn,
                    PortableLinkKind.None,"",PortableMassBasis.Fixed,Q(55),Q(55),wearable:true),
                new PortableEquipmentRecord(SoldierInitialEquipmentIds.Shield,"armor-and-shields.shield",actor,actor,"",PortablePlacement.Worn,
                    PortableLinkKind.None,"",PortableMassBasis.Fixed,Q(6),Q(6),wearable:true),
                Fixed(SoldierInitialEquipmentIds.Dagger,"simple-melee-weapons.dagger","",PortablePlacement.Carried,1),
                new PortableEquipmentRecord(SoldierInitialEquipmentIds.Pack,"adventuring-gear.backpack",actor,actor,"",PortablePlacement.Ground,
                    PortableLinkKind.None,"",PortableMassBasis.Fixed,Q(5),Q(5),capacityPounds:Q(30),capacityCubicFeet:Q(1),
                    wearable:true,open:true,fitRuleId:fitRule,fitMemberIds:fitMembers,groundX:0,groundY:0),
                new PortableEquipmentRecord(rations,"adventuring-gear.rations-1-day",actor,actor,SoldierInitialEquipmentIds.Pack,
                    PortablePlacement.Contained,PortableLinkKind.InventoryLot,rations,PortableMassBasis.FoodPounds,Q(20),null),
                new PortableEquipmentRecord(skin,"adventuring-gear.waterskin",actor,actor,SoldierInitialEquipmentIds.Pack,
                    PortablePlacement.Contained,PortableLinkKind.WaterVessel,skin,PortableMassBasis.Fixed,Q(5),Q(1)),
                new PortableEquipmentRecord(water,"prototype.potable-water.pint",actor,actor,skin,PortablePlacement.Contained,
                    PortableLinkKind.InventoryLot,water,PortableMassBasis.WaterPints,Q(4),null),
                Fixed(SoldierInitialEquipmentIds.Tinderbox,"adventuring-gear.tinderbox",SoldierInitialEquipmentIds.Pack,PortablePlacement.Contained,1),
                FixedQ(SoldierInitialEquipmentIds.Pitons,"adventuring-gear.piton",SoldierInitialEquipmentIds.Pack,PortablePlacement.Contained,Q(5).Scale(1,2)),
                Fixed(SoldierInitialEquipmentIds.Crowbar,"adventuring-gear.crowbar",SoldierInitialEquipmentIds.Pack,PortablePlacement.Attached,5),
                Fixed(SoldierInitialEquipmentIds.Hammer,"adventuring-gear.hammer",SoldierInitialEquipmentIds.Pack,PortablePlacement.Attached,3),
                Fixed(SoldierInitialEquipmentIds.Torches,"adventuring-gear.torch",SoldierInitialEquipmentIds.Pack,PortablePlacement.Attached,10),
                Fixed(SoldierInitialEquipmentIds.Rope,"adventuring-gear.rope-hempen-50-feet",SoldierInitialEquipmentIds.Pack,PortablePlacement.Attached,10)
            };
            s.PortableEquipment=items.Concat(new[]{new PortableEquipmentRecord(TestOnlyFillingPolicy.CompanionSkinId,"adventuring-gear.waterskin",
                TestOnlyPolicy.CompanionId,TestOnlyPolicy.CompanionId,"",PortablePlacement.Carried,PortableLinkKind.WaterVessel,
                TestOnlyFillingPolicy.CompanionSkinId,PortableMassBasis.Fixed,Q(5),Q(1))}).ToArray();
        }
        private static void SetPortable(Snapshot s,PortableEquipmentRecord value)
            =>s.PortableEquipment=s.PortableEquipment.Select(x=>x.Id==value.Id?value:x).ToArray();
        private static bool NearPortable(ActorState a,ActorState b)=>Math.Abs((long)a.X-b.X)+Math.Abs((long)a.Y-b.Y)<=1;
        private static string PendingPackOrItem(Snapshot s,PortableEquipmentRecord item)
        {
            if(PortableEquipmentRules.HasPendingClaim(s,item))return "PortableItemHasPendingWork";
            return null;
        }
        private static string CheckPortableProjectedState(Snapshot projected)
        => CheckPortableProjectedStateFailureV1(projected)?.Code;

        private static NativeResolutionFailureV1 CheckPortableProjectedStateFailureV1(Snapshot projected)
        {
            try {
                PortableEquipmentValidation.Validate(projected);
                PortableEquipmentRules.ValidateFixture(projected);
                if(projected.Actors.Any(a=>!PortableEquipmentRules.FitsCarrier(projected,a.Id)))return NativeResolutionFailureV1.AtOrigin("CarryingCapacityExceeded","engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs",94);
                return null;
            } catch(ArgumentException ex) {
                if(ex.Message.Contains("fit",StringComparison.OrdinalIgnoreCase))return NativeResolutionFailureV1.AtOrigin("ContainerFitNotEstablished","engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs",97);
                if(ex.Message.Contains("capacity",StringComparison.OrdinalIgnoreCase))return NativeResolutionFailureV1.AtOrigin("ContainerCapacityExceeded","engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs",98);
                return NativeResolutionFailureV1.AtOrigin("InvalidPortableTransition","engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs",99);
            }
        }
        private string AssessPortableShieldDoff(Snapshot s,Command c,out PortableEquipmentRecord shield,out RepeatingCrossbowRecord crossbow)
            => AssessPortableShieldDoffFailureV1(s,c,out shield,out crossbow)?.Code;

        private NativeResolutionFailureV1 AssessPortableShieldDoffFailureV1(Snapshot s,Command c,out PortableEquipmentRecord shield,out RepeatingCrossbowRecord crossbow)
            => AssessPortableShieldDoffConstraintV1(s,c,out shield,out crossbow);

        private NativeCommandConstraintV1 AssessPortableShieldDoffConstraintV1(Snapshot s,Command c,out PortableEquipmentRecord shield,out RepeatingCrossbowRecord crossbow)
        {
            shield=null;crossbow=null;
            if(s.SchemaVersion<Snapshot.SoldierInitialBuildSchema)return new NativeCommandConstraintV1("FeatureRequiresSchema28", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 105);
            if(c.Inventory!=null||c.Combat!=null||c.Advancement!=null||c.Ranged!=null||c.X!=0||c.Y!=0)return new NativeCommandConstraintV1("InvalidPortableRequest", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 106);
            if(!s.InventoryCombat||connectedCombat==null||s.Encounter==null)return new NativeCommandConstraintV1("ShieldDoffRequiresTacticalCombat", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 107);
            if(PendingCalendarChoice(s))return new NativeCommandConstraintV1("TacticalChoicePending", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 108);
            if(c.Actor!=s.Encounter.CurrentActor)return new NativeCommandConstraintV1("WrongRegularTurn", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 109);
            if(OrdinaryInventory.Busy(s,c.Actor))return new NativeCommandConstraintV1("WorkerBusy", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 110);
            if(!CapableWorker(s,c.Actor)||!Permissions(s,c.Actor).Action)return new NativeCommandConstraintV1("ConditionPreventsAction", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 111);
            if(s.WorldTraversals.Any(x=>x.ActorId==c.Actor))return new NativeCommandConstraintV1("TraversalRequiresStationaryInteraction", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 112);
            var build=s.InitialCharacterLoadouts.SingleOrDefault(x=>x.ActorId==c.Actor);
            var sourceShield=sourceCampfire?s.PortableEquipment.SingleOrDefault(x=>x.Id==c.Target):null;
            if(sourceCampfire?!SourceCampfireShieldItem(s,c.Actor,sourceShield):build==null||c.Target!=build.ShieldId)return new NativeCommandConstraintV1("ShieldDoffUnavailable", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 114);
            shield=sourceCampfire?sourceShield:s.PortableEquipment.SingleOrDefault(x=>x.Id==build.ShieldId);
            if(shield==null||shield.ProfileId!="armor-and-shields.shield"||!shield.Wearable||shield.CustodianId!=c.Actor
                ||shield.ParentId!=""||shield.Placement!=PortablePlacement.Worn||shield.HeldHands!=0)return new NativeCommandConstraintV1("ShieldNotWorn", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 117);
            if(!CharacterAdvancementRules.ShieldTrainedCrossbowException(s,c.Actor))return new NativeCommandConstraintV1("ShieldTrainedRequired", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 118);
            crossbow=s.RepeatingCrossbows.SingleOrDefault(x=>x.Id==(sourceCampfire?CampfireSourceRosterContent.SoldierWeaponId:build.CrossbowId));
            if(crossbow==null||crossbow.HeldBy!=c.Actor||crossbow.CustodianId!=c.Actor||(sourceCampfire?crossbow.GripHands<1||crossbow.GripHands>2:crossbow.GripHands!=2)
                ||!s.Lives.Single(x=>x.ActorId==c.Actor).HeldItems.Contains(crossbow.Id))return new NativeCommandConstraintV1("CrossbowMustBeHeldTwoHanded", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 121);
            var interval=Interval(s,c.Actor);
            if(interval.Interactions!=s.InventoryInteractions)return new NativeCommandConstraintV1("TacticalInteractionLedgerMismatch", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 123);
            if(interval.ActionSpent)return new NativeCommandConstraintV1("ActionAlreadySpent", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 124);
            return null;
        }
        // One shared ordinary-handling payment path; legacy Club admission uses exactly the
        // same reservations, boundary denials and shared-time advancement as portable items.
        internal bool PortableDescriptionSelectedV1=>sourceCampfire||portableKit!=null||soldierCharacterBuild!=null||harvestFixture!=null||ordinaryReceptacles!=null||huntingTrapFixture!=null;
        private string PayOrdinaryPortableHandling(Snapshot s,Command c)
        => PayOrdinaryPortableHandlingFailureV1(s,c)?.Code;

        private NativeResolutionFailureV1 PayOrdinaryPortableHandlingFailureV1(Snapshot s,Command c)
        {
            RuleTime start=s.RuleClock,end=start.AddSeconds(1);
            var condition=NextConditionDeadline(s);if(condition.HasValue&&condition.Value<=end)return NativeResolutionFailureV1.AtOrigin("TimedHandlingBoundaryUnsupported","engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs",132);
            var formula=NextFormulaBoundary(s);if(formula.HasValue&&formula.Value<=end)return NativeResolutionFailureV1.AtOrigin("TimedHandlingBoundaryUnsupported","engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs",133);
            var dying=NextDyingMarker(s);if(dying.HasValue&&dying.Value<=end)return NativeResolutionFailureV1.AtOrigin("TimedHandlingBoundaryUnsupported","engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs",134);
            var remedy=NextRemedyBoundary(s);if(remedy.HasValue&&remedy.Value<=end)return NativeResolutionFailureV1.AtOrigin("TimedHandlingBoundaryUnsupported","engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs",135);
            var repairBoundary=NextRepairBoundary(s);if(repairBoundary.HasValue&&repairBoundary.Value<=end)return NativeResolutionFailureV1.AtOrigin("TimedHandlingBoundaryUnsupported","engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs",136);
            var manufacturingBoundary=NextManufacturingBoundary(s);if(manufacturingBoundary.HasValue&&manufacturingBoundary.Value<=end)return NativeResolutionFailureV1.AtOrigin("TimedHandlingBoundaryUnsupported","engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs",137);
            var recipe347Boundary=NextRecipe347Boundary(s);if(recipe347Boundary.HasValue&&recipe347Boundary.Value<=end)return NativeResolutionFailureV1.AtOrigin("TimedHandlingBoundaryUnsupported","engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs",138);
            var pressureBoundary=NextExpeditionPressureBoundary(s);if(pressureBoundary.HasValue&&pressureBoundary.Value<=end)return NativeResolutionFailureV1.AtOrigin("TimedHandlingBoundaryUnsupported","engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs",139);
            string id=OrdinaryInventory.Identity(s,"portable");
            s.Work=s.Work.Reserve(id,new[]{new WorkerInterval(id+".labor",id,c.Actor,start,end)},Array.Empty<ResourceReservation>());
            NativeResolutionFailureV1 timeFailure=AdvanceToFailureV1(s,end,initiating:c);if(timeFailure!=null)return timeFailure.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
            return null;
        }
        private static void HoldCastingClub(Snapshot s,string actor)
        {
            var position=s.Actors.Single(x=>x.Id==actor);
            s.Clubs=s.Clubs.Select(x=>x.Id==SpellCastingProfile.CompanionClubId
                ?new ClubInstance(x.Id,x.ProfileId,x.OwnerId,x.CustodianId,actor,position.X,position.Y):x).ToArray();
            s.Lives=s.Lives.Select(x=>x.ActorId==actor
                ?ActorLifeRules.Record(actor,ActorLifeRules.Read(x),x.Prone,x.HeldItems.Append(SpellCastingProfile.CompanionClubId)):x).ToArray();
        }
        private NativeCommandConstraintV1 AssessCastingClubPickupConstraintV1(Snapshot s,Command c,out ClubInstance selectedClub)
        {
            selectedClub=null;
            if(c.Kind!=CommandKind.HandlePortableEquipment||c.Inventory==null||c.Inventory.Handling!=HandlingKind.Pickup
                ||c.Inventory.Destination!="")return new NativeCommandConstraintV1("CastingClubOperationUnsupported", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 156);
            var club=s.Clubs.SingleOrDefault(x=>x.Id==c.Target);
            if(club==null||club.ProfileId!=SpellCastingProfile.CompanionClubProfileId||c.Actor!=ClericRpProfile.Actor
                ||club.OwnerId!=c.Actor||club.CustodianId!=c.Actor)return new NativeCommandConstraintV1("CastingClubOwnershipRequired", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 159);
            if(club.HeldBy!=""||s.Lives.Any(x=>x.HeldItems.Contains(club.Id)))return new NativeCommandConstraintV1("CastingClubMustBeGrounded", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 160);
            if(s.InventoryCombat)return new NativeCommandConstraintV1("CastingClubPickupRequiresExploration", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 161);
            if(PendingCalendarChoice(s))return new NativeCommandConstraintV1("TacticalChoicePending", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 162);
            var actor=s.Actors.Single(x=>x.Id==c.Actor);
            if(Math.Abs((long)actor.X-club.CellX)+Math.Abs((long)actor.Y-club.CellY)>1)return new NativeCommandConstraintV1("PortableItemOutOfReach", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 164);
            if(OrdinaryInventory.Busy(s,c.Actor))return new NativeCommandConstraintV1("WorkerBusy", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 165);
            if(!CapableWorker(s,c.Actor))return new NativeCommandConstraintV1("WorkerCannotPerformTask", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 166);
            if(AvailableHands(s,c.Actor)<1)return new NativeCommandConstraintV1("HandlingHandRequired", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 167);
            if(s.WorldTraversals.Any(x=>x.ActorId==c.Actor))return new NativeCommandConstraintV1("TraversalRequiresStationaryInteraction", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 168);
            selectedClub=club;return null;
        }

        private string CompleteCastingClubPickup(Snapshot s,Command c,ClubInstance club)
        => CompleteCastingClubPickupFailureV1(s,c,club)?.Code;

        private NativeResolutionFailureV1 CompleteCastingClubPickupFailureV1(Snapshot s,Command c,ClubInstance club)
        {
            NativeReadInspectionV1.RequireExecution(NativeReadOperationV1.Resolver);
            var projected=s.Copy();HoldCastingClub(projected,c.Actor);
            NativeResolutionFailureV1 failure=CheckPortableProjectedStateFailureV1(projected);if(failure!=null)return failure;
            RuleTime start=s.RuleClock;
            failure=PayOrdinaryPortableHandlingFailureV1(s,c);if(failure!=null)return failure;
            // Recheck the completed shared-time state before changing physical possession.
            if(!CapableWorker(s,c.Actor)||AvailableHands(s,c.Actor)<1)return NativeResolutionFailureV1.AtOrigin("WorkerCannotPerformTask","engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs",174,NativeAssessmentEnforcementStageV1.NativeContinuation);
            HoldCastingClub(s,c.Actor);
            string id=OrdinaryInventory.Identity(s,"portable");
            s.PortableHandling=s.PortableHandling.Append(new PortableHandlingRecord(id,s.Revision+1,c.Actor,club.Id,"","","",
                PortableOperation.Pickup,PortablePlacement.Ground,PortablePlacement.Carried,start,s.RuleClock,false)).ToArray();
            // The transaction adds its receipt/revision before full structural validation.
            // Recheck only carrying here; the just-completed handling row is revision+1.
            return s.Actors.Any(x=>!PortableEquipmentRules.FitsCarrier(s,x.Id))?NativeResolutionFailureV1.AtOrigin("CarryingCapacityExceeded","engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs",181,NativeAssessmentEnforcementStageV1.NativeContinuation):null;
        }
        private sealed class PortableHandlingFactsV1
        {
            internal PortableEquipmentRecord Item;
            internal ClubInstance Club;
            internal bool Focus, Vial;
            internal PortablePlacement Before, After;
            internal string From, To, Recipient;
            internal PortableOperation Operation;
        }

        private NativeCommandConstraintV1 AssessPortableEquipmentConstraintV1(Snapshot s,Command c,out PortableHandlingFactsV1 facts)
        {
            facts=null;
            if(CampfireMeleeProfile.IsSelected(s)&&SourceMeleeHandlingCommand(c.Kind))
                return AssessSourceMeleeHandlingConstraintV1(s,c);
            if(!sourceCampfire&&portableKit==null&&soldierCharacterBuild==null&&harvestFixture==null&&ordinaryReceptacles==null&&huntingTrapFixture==null)return new NativeCommandConstraintV1("PortableEquipmentNotSelected", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 185);
            bool transfer=c.Kind==CommandKind.HandlePortableEquipment;
            if(transfer!=(c.Inventory!=null)||c.Combat!=null||c.X!=0||c.Y!=0)return new NativeCommandConstraintV1("InvalidPortableRequest", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 187);
            if(transfer&&c.Inventory.Amount!=new RuleQuantity(1))return new NativeCommandConstraintV1("PortableItemsAreIndivisible", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 188);
            if(SpellCastingProfile.AdmitsCompanionClub(s,c.Target)) {
                var failure=AssessCastingClubPickupConstraintV1(s,c,out var club);
                if(failure==null)facts=new PortableHandlingFactsV1 { Club=club };
                return failure;
            }
            var item=s.PortableEquipment.SingleOrDefault(x=>x.Id==c.Target);if(item==null)return new NativeCommandConstraintV1("UnknownPortableItem", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 190);
            bool sourceShield=sourceCampfire&&SourceCampfireShieldItem(s,c.Actor,item);
            if(sourceCampfire&&(!sourceShield||c.Kind!=CommandKind.DoffPortableShield&&c.Kind!=CommandKind.EquipPortableItem
                &&!(transfer&&(c.Inventory.Handling==HandlingKind.Drop||c.Inventory.Handling==HandlingKind.Pickup))))
                return new NativeCommandConstraintV1("SourceCampfireEquipmentCapabilityUnavailable","engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs",191);
            bool sourceShieldDon=sourceShield&&c.Kind==CommandKind.EquipPortableItem;
            if(sourceShield) {
                if(!s.InventoryCombat||s.Encounter==null||PendingCalendarChoice(s)||s.Encounter.CurrentActor!=c.Actor)
                    return new NativeCommandConstraintV1("ShieldPreparationRequiresRegularTurn","engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs",192);
                if(c.Advancement!=null||c.Ranged!=null)return new NativeCommandConstraintV1("InvalidPortableRequest","engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs",193);
                var sourceInterval=Interval(s,c.Actor);
                if(sourceInterval.Interactions!=s.InventoryInteractions)return new NativeCommandConstraintV1("TacticalInteractionLedgerMismatch","engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs",194);
                if(transfer&&(sourceInterval.Interactions>=2||sourceInterval.Interactions==1&&sourceInterval.ActionSpent))
                    return new NativeCommandConstraintV1("InteractionBudgetUnavailable","engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs",195);
                if(transfer&&sourceInterval.Interactions==1&&!Permissions(s,c.Actor).Action)
                    return new NativeCommandConstraintV1("ConditionPreventsAction","engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs",196);
            }
            bool focus=SpellCastingProfile.IsFocus(s,item);
            if(focus&&transfer&&(c.Inventory.Handling==HandlingKind.Stow||c.Inventory.Handling==HandlingKind.Retrieve))
                return new NativeCommandConstraintV1("SpellFocusStorageUnsupported", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 193);
            bool vial = item.LinkKind == PortableLinkKind.AlchemyDose;
            bool selectedStow = vial && s.ConnectedStowedVial && transfer && c.Inventory.Handling == HandlingKind.Stow
                && c.Inventory.Destination == ConnectedVialRules.PackId && item.Placement == PortablePlacement.Carried
                && item.CustodianId == c.Actor && item.HeldHands == 1;
            bool selectedRetrieve = vial && s.ConnectedStowedVial && transfer && c.Inventory.Handling == HandlingKind.Retrieve
                && item.ParentId == ConnectedVialRules.PackId && item.Placement == PortablePlacement.Contained;
            bool selectedPack = s.ConnectedStowedVial && item.Id == ConnectedVialRules.PackId;
            string selectedVialId = ConnectedVialRules.SelectedId(s);
            var packedVial = selectedPack ? s.PortableEquipment.SingleOrDefault(x => x.Id == selectedVialId
                && x.LinkKind == PortableLinkKind.AlchemyDose) : null;
            bool packContainsVial = packedVial?.ParentId == item.Id && packedVial.Placement == PortablePlacement.Contained;
            bool tacticalVialAccess = s.ConnectedTacticalVial && s.InventoryCombat
                && s.LaterEncounter?.Entry != null && s.Encounter?.Id == s.LaterEncounter.Definition.EncounterId
                && c.Actor == ConnectedVialRules.CarrierId
                && (selectedRetrieve && item.Id == selectedVialId || packContainsVial && c.Kind == CommandKind.OpenPortableContainer);
            if (vial && (s.InventoryCombat && !tacticalVialAccess || c.Actor != ConnectedVialRules.CarrierId || !transfer
                || (c.Inventory.Handling != HandlingKind.Pickup && !selectedStow && !selectedRetrieve)))
                return new NativeCommandConstraintV1("ConnectedVialHandlingUnsupported", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 211);
            bool packHandlingRestricted = s.InventoryCombat
                ? (packContainsVial || s.ConnectedTacticalVial && packedVial?.Placement == PortablePlacement.Carried
                    && packedVial.CustodianId == ConnectedVialRules.CarrierId) && !tacticalVialAccess
                : packContainsVial && c.Kind != CommandKind.OpenPortableContainer && c.Kind != CommandKind.ClosePortableContainer;
            if (packHandlingRestricted)
                return new NativeCommandConstraintV1("ConnectedVialPackHandlingUnsupported", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 217);
            if (tacticalVialAccess) {
                if (PendingCalendarChoice(s)) return new NativeCommandConstraintV1("TacticalChoicePending", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 219);
                if (s.Encounter.CurrentActor != c.Actor || s.InventoryTurnActor != c.Actor) return new NativeCommandConstraintV1("WrongRegularTurn", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 220);
            }
            bool installedCampStorageRoot=portableStorageFixture!=null
                &&item.Id==TestOnlyExpeditionCampConstructionFixture.PackLotId
                &&s.TemporaryCampInstallations.Any(x=>x.LotId==item.Id&&x.Kind==TemporaryCampFixtureKind.FittingPack);
            if(huntingTrapFixture?.Find(item.Id)!=null&&s.HuntingTrapDeployments.Any(x=>x.TrapItemId==item.Id)
                ||huntingTrapFixture?.Find(item.Id)!=null&&s.HuntingTrapActions.Any(x=>x.TrapItemId==item.Id&&x.Status==HuntingTrapActionStatus.Working))
                return new NativeCommandConstraintV1("HuntingTrapDeviceInUse", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 227);
            if(!PortableEquipmentRules.Accessible(s,c.Actor,item))return new NativeCommandConstraintV1("PortableItemOutOfReach", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 228);
            if(OrdinaryInventory.Busy(s,c.Actor))return new NativeCommandConstraintV1("WorkerBusy", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 229);
            if(!CapableWorker(s,c.Actor))return new NativeCommandConstraintV1("WorkerCannotPerformTask", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 230);
            bool doffShield=c.Kind==CommandKind.DoffPortableShield;
            bool dropsHeldItem=transfer&&c.Inventory.Handling==HandlingKind.Drop&&item.HeldHands>0;
            if(AvailableHands(s,c.Actor)<1&&!doffShield&&!dropsHeldItem&&!selectedStow&&!(focus&&item.HeldHands==1)&&!(sourceShieldDon&&item.HeldHands==1))return new NativeCommandConstraintV1("HandlingHandRequired", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 233);
            if(s.WorldTraversals.Any(x=>x.ActorId==c.Actor))return new NativeCommandConstraintV1("TraversalRequiresStationaryInteraction", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 234);
            var before=item.Placement;string from=item.ParentId,to="",recipient="";var after=before;PortableOperation operation;
            switch(c.Kind) {
                case CommandKind.HandlePortableEquipment:
                    switch(c.Inventory.Handling) {
                        case HandlingKind.Pickup:
                            operation=PortableOperation.Pickup;
                            if(c.Inventory.Destination!=""||item.ParentId!=""||item.Placement!=PortablePlacement.Ground)return new NativeCommandConstraintV1("InvalidPortablePickup", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 241);
                            after=PortablePlacement.Carried;break;
                        case HandlingKind.Drop:
                            operation=PortableOperation.Drop;
                            if(c.Inventory.Destination!=""||item.ParentId!=""||item.CustodianId!=c.Actor||item.Placement!=PortablePlacement.Carried)
                                return item.Placement==PortablePlacement.Worn?new NativeCommandConstraintV1("RemoveWornContainerFirst", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 246):new NativeCommandConstraintV1("InvalidPortableDrop", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 246);
                            after=PortablePlacement.Ground;break;
                        case HandlingKind.Retrieve:
                            operation=PortableOperation.Retrieve;
                            if(c.Inventory.Destination!=""||item.ParentId==""||(item.Placement!=PortablePlacement.Contained&&item.Placement!=PortablePlacement.Attached))return new NativeCommandConstraintV1("InvalidPortableRetrieval", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 250);
                            if(PortableEquipmentRules.HasPendingClaim(s,item))return new NativeCommandConstraintV1("PortableItemHasPendingWork", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 251);
                            after=PortablePlacement.Carried;to="";break;
                        case HandlingKind.Stow:
                            operation=PortableOperation.Stow;to=c.Inventory.Destination;
                            if(item.ParentId!=""||item.CustodianId!=c.Actor||item.Placement!=PortablePlacement.Carried
                                ||to==""||!s.PortableEquipment.Any(x=>x.Id==to))
                                return new NativeCommandConstraintV1("InvalidPortableStow", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 257);
                            var pack=s.PortableEquipment.Single(x=>x.Id==to);
                            if(!PortableEquipmentRules.Accessible(s,c.Actor,pack)||!pack.Open)return new NativeCommandConstraintV1("PortableContainerOutOfReach", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 259);
                            var destinationProfile=PortableStorageProfileValidation.Find(s,pack.ProfileId);
                            if(destinationProfile!=null&&destinationProfile.AllowedContainedProfileIds.Count!=0) {
                                var destinationFailure=PortableStorageProfileValidation.StorageDestinationFailureConstraintV1(s,pack,item);
                                if(destinationFailure!=null)return destinationFailure;
                            } else if(!PortableEquipmentValidation.FitsAuthoredMember(s,pack,item))return new NativeCommandConstraintV1("ContainerFitNotEstablished", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 264);
                            if(PortableEquipmentRules.HasPendingClaim(s,item))return new NativeCommandConstraintV1("PortableItemHasPendingWork", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 265);
                            after=PortablePlacement.Contained;break;
                        case HandlingKind.Handover:
                            operation=PortableOperation.Handover;recipient=c.Inventory.Destination;
                            if(item.ParentId!=""||item.CustodianId!=c.Actor||item.Placement!=PortablePlacement.Carried||recipient==c.Actor
                                ||!s.Actors.Any(a=>a.Id==recipient)||!NearPortable(s.Actors.Single(a=>a.Id==c.Actor),s.Actors.Single(a=>a.Id==recipient)))return new NativeCommandConstraintV1("InvalidPortableHandover", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 270);
                            if(AvailableHands(s,recipient)<1||OrdinaryInventory.Busy(s,recipient))return new NativeCommandConstraintV1("RecipientHandsUnavailable", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 271);
                            if(s.WorldTraversals.Any(x=>x.ActorId==recipient))return new NativeCommandConstraintV1("RecipientTraversalInProgress", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 272);
                            if(PortableEquipmentRules.HasPendingClaim(s,item,installedCampStorageRoot))return new NativeCommandConstraintV1("PortableItemHasPendingWork", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 273);
                            after=PortablePlacement.Carried;break;
                        default:return new NativeCommandConstraintV1("InvalidPortableHandling", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 275);
                    }
                    break;
                case CommandKind.EquipPortableItem:
                    // The source assigns ten minutes to don heavy armor and an Action to don a
                    // shield. This narrow handler only implements ordinary one-second handling;
                    // do not route distinct donning procedures through that cost.
                    if(soldierCharacterBuild!=null&&!focus)return new NativeCommandConstraintV1("EquipmentDonDoffProcedureUnsupported", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 282);
                    operation=PortableOperation.Wear;
                    if(c.Inventory!=null||!item.Wearable||item.ParentId!=""||item.CustodianId!=c.Actor||item.Placement!=PortablePlacement.Carried)return new NativeCommandConstraintV1("CannotWearPortableItem", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 284);
                    if(sourceShieldDon) {
                        if(!s.InventoryCombat||s.Encounter==null||PendingCalendarChoice(s)||s.Encounter.CurrentActor!=c.Actor)
                            return new NativeCommandConstraintV1("ShieldDonRequiresRegularTurn","engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs",285);
                        var donInterval=Interval(s,c.Actor);
                        if(donInterval.ActionSpent)return new NativeCommandConstraintV1("ActionAlreadySpent","engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs",286);
                        if(!Permissions(s,c.Actor).Action)return new NativeCommandConstraintV1("ConditionPreventsAction","engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs",287);
                    }
                    after=PortablePlacement.Worn;break;
                case CommandKind.RemovePortableItem:
                    if(soldierCharacterBuild!=null&&!focus)return new NativeCommandConstraintV1("EquipmentDonDoffProcedureUnsupported", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 287);
                    operation=PortableOperation.Remove;
                    if(c.Inventory!=null||!item.Wearable||item.ParentId!=""||item.CustodianId!=c.Actor||item.Placement!=PortablePlacement.Worn)return new NativeCommandConstraintV1("PortableItemNotWorn", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 289);
                    after=PortablePlacement.Carried;break;
                case CommandKind.DoffPortableShield:
                    operation=PortableOperation.ShieldDoff;
                    var doffFailure=AssessPortableShieldDoffConstraintV1(s,c,out _,out _);
                    if(doffFailure!=null)return doffFailure;
                    if(item.Id!=c.Target)return new NativeCommandConstraintV1("ShieldDoffUnavailable", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 295);
                    after=PortablePlacement.Carried;break;
                case CommandKind.OpenPortableContainer:
                    operation=PortableOperation.Open;
                    if(c.Inventory!=null||!item.CapacityPounds.HasValue||item.Open)return new NativeCommandConstraintV1("PortableContainerCannotOpen", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 299);
                    if(s.OrdinaryReceptacleLocks.Any(x=>x.ContainerId==item.Id&&x.Locked))return new NativeCommandConstraintV1("PortableContainerLocked", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 300);
                    break;
                case CommandKind.ClosePortableContainer:
                    operation=PortableOperation.Close;
                    if(c.Inventory!=null||!item.CapacityPounds.HasValue||!item.Open)return new NativeCommandConstraintV1("PortableContainerNotOpen", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 304);
                    break;
                default:return new NativeCommandConstraintV1("PortableEquipmentNotImplemented", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 306);
            }
            bool physicalMove=operation==PortableOperation.Pickup||operation==PortableOperation.Drop||operation==PortableOperation.Retrieve
                ||operation==PortableOperation.Stow||operation==PortableOperation.Handover||operation==PortableOperation.Remove;
            if((physicalMove||operation==PortableOperation.Close)
                &&PortableEquipmentRules.HasPendingClaim(s,item,installedCampStorageRoot&&(physicalMove||operation==PortableOperation.Close)))
                return new NativeCommandConstraintV1("PortableItemHasPendingWork", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 312);
            if(installedCampStorageRoot&&physicalMove)return new NativeCommandConstraintV1("InstalledTemporaryCampCannotMove", "engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs", 313);
            facts=new PortableHandlingFactsV1 {Item=item,Focus=focus,Vial=vial,Before=before,After=after,
                From=from,To=to,Recipient=recipient,Operation=operation};
            return null;
        }

        private string ResolvePortableEquipment(Snapshot s,Command c)
        => ResolvePortableEquipmentFailureV1(s,c)?.Code;

        private NativeResolutionFailureV1 ResolvePortableEquipmentFailureV1(Snapshot s,Command c)
        {
            NativeReadInspectionV1.RequireExecution(NativeReadOperationV1.Resolver);
            if(CampfireMeleeProfile.IsSelected(s)&&SourceMeleeHandlingCommand(c.Kind))
                return ResolveSourceMeleeHandlingFailureV1(s,c);
            var initial=AssessPortableEquipmentConstraintV1(s,c,out var facts);if(initial!=null)return initial;
            if(facts.Club!=null)return CompleteCastingClubPickupFailureV1(s,c,facts.Club);
            var item=facts.Item;bool focus=facts.Focus,vial=facts.Vial;
            var before=facts.Before;var after=facts.After;var operation=facts.Operation;
            string from=facts.From,to=facts.To,recipient=facts.Recipient;
            Snapshot projected=s.Copy();var projectedItem=projected.PortableEquipment.Single(x=>x.Id==item.Id);
            bool ground=after==PortablePlacement.Ground;
            bool stationaryProfileAccess=(operation==PortableOperation.Open||operation==PortableOperation.Close)
                &&PortableStorageProfileValidation.Find(s,item.ProfileId)!=null;
            string newCustodian=operation==PortableOperation.Handover?recipient
                :operation==PortableOperation.Stow?projected.PortableEquipment.Single(x=>x.Id==to).CustodianId
                :operation==PortableOperation.Pickup||operation==PortableOperation.Retrieve?c.Actor:projectedItem.CustodianId;
            string newParent=operation==PortableOperation.Stow?to
                :operation==PortableOperation.Retrieve||operation==PortableOperation.Pickup||operation==PortableOperation.Drop||operation==PortableOperation.Handover?"":projectedItem.ParentId;
            var changed=projectedItem.With(custodianId:newCustodian,
                parentId:newParent,placement:after,open:operation==PortableOperation.Open?true:operation==PortableOperation.Close?false:null,
                groundX:ground?(stationaryProfileAccess?projectedItem.GroundX:projected.Actors.Single(x=>x.Id==c.Actor).X):0,
                groundY:ground?(stationaryProfileAccess?projectedItem.GroundY:projected.Actors.Single(x=>x.Id==c.Actor).Y):0,
                heldHands:after==PortablePlacement.Carried?(operation==PortableOperation.ShieldDoff||vial||focus||SourceCampfireShieldItem(projected,c.Actor,projectedItem)?1:projectedItem.HeldHands):0);
            SetPortable(projected,changed);
            SynchronizeSourceCampfireShieldHeld(projected,changed);
            if(operation==PortableOperation.ShieldDoff) {
                var crossbowId=sourceCampfire?CampfireSourceRosterContent.SoldierWeaponId:projected.InitialCharacterLoadouts.Single(x=>x.ActorId==c.Actor).CrossbowId;
                projected.RepeatingCrossbows=projected.RepeatingCrossbows.Select(x=>x.Id==crossbowId?x.WithGrip(1):x).ToArray();
            }
            if(newCustodian!=item.CustodianId)foreach(var child in PortableEquipmentRules.Descendants(projected,item.Id))SetPortable(projected,child.With(custodianId:newCustodian));
            SynchronizeMiningToolStructureLocation(projected,projected.PortableEquipment.Single(x=>x.Id==item.Id));
            PortableEquipmentRules.SynchronizeLinks(projected);
            NativeResolutionFailureV1 projectionError=CheckPortableProjectedStateFailureV1(projected);if(projectionError!=null)return projectionError;
            bool tactical=s.InventoryCombat;
            RuleTime operationStart=s.RuleClock;
            if(tactical) {
                if(operation==PortableOperation.ShieldDoff||sourceCampfire&&operation==PortableOperation.Wear&&SourceCampfireShieldItem(s,c.Actor,item)) {
                    var interval=Interval(s,c.Actor);
                    SetInterval(s,PayActionWithEvidenceV1(s,interval));
                } else {
                if(connectedCombat==null||s.Encounter==null||s.Encounter.CurrentActor!=c.Actor||PendingCalendarChoice(s))return "TacticalChoicePending";
                var interval=Interval(s,c.Actor);
                if(interval.Interactions!=s.InventoryInteractions||interval.Interactions>=2)return NativeResolutionFailureV1.AtOrigin("InteractionBudgetUnavailable","engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs",346);
                if(interval.Interactions==1&&interval.ActionSpent)return NativeResolutionFailureV1.AtOrigin("ActionAlreadySpent","engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs",347);
                if(interval.Interactions==1&&!Permissions(s,c.Actor).Action)return NativeResolutionFailureV1.AtOrigin("ConditionPreventsAction","engine/com.decennium.foundation/Laboratory/Model/SharedPortableEquipment.cs",348);
                var spent=interval.SpendInteraction();SetInterval(s,spent);s.InventoryInteractions=spent.Interactions;
                }
            } else {
                NativeResolutionFailureV1 timeFailure=PayOrdinaryPortableHandlingFailureV1(s,c);if(timeFailure!=null)return timeFailure.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
            }
            // The action and any shared-time work finish before physical custody changes.
            item=s.PortableEquipment.Single(x=>x.Id==c.Target);
            newParent=operation==PortableOperation.Stow?to
                :operation==PortableOperation.Retrieve||operation==PortableOperation.Pickup||operation==PortableOperation.Drop||operation==PortableOperation.Handover?"":item.ParentId;
            changed=item.With(custodianId:newCustodian,
                parentId:newParent,placement:after,open:operation==PortableOperation.Open?true:operation==PortableOperation.Close?false:null,
                groundX:ground?(stationaryProfileAccess?item.GroundX:s.Actors.Single(x=>x.Id==c.Actor).X):0,
                groundY:ground?(stationaryProfileAccess?item.GroundY:s.Actors.Single(x=>x.Id==c.Actor).Y):0,
                heldHands:after==PortablePlacement.Carried?(operation==PortableOperation.ShieldDoff||vial||focus||SourceCampfireShieldItem(s,c.Actor,item)?1:item.HeldHands):0);
            SetPortable(s,changed);
            SynchronizeSourceCampfireShieldHeld(s,changed);
            if(operation==PortableOperation.ShieldDoff) {
                var crossbowId=sourceCampfire?CampfireSourceRosterContent.SoldierWeaponId:s.InitialCharacterLoadouts.Single(x=>x.ActorId==c.Actor).CrossbowId;
                s.RepeatingCrossbows=s.RepeatingCrossbows.Select(x=>x.Id==crossbowId?x.WithGrip(1):x).ToArray();
            }
            if(newCustodian!=item.CustodianId)foreach(var child in PortableEquipmentRules.Descendants(s,item.Id))SetPortable(s,child.With(custodianId:newCustodian));
            SynchronizeMiningToolStructureLocation(s,s.PortableEquipment.Single(x=>x.Id==item.Id));
            PortableEquipmentRules.SynchronizeLinks(s);
            string eventId=OrdinaryInventory.Identity(s,"portable");
            var record=new PortableHandlingRecord(eventId,s.Revision+1,c.Actor,item.Id,from,operation==PortableOperation.Stow?to:"",recipient,
                operation,before,after,operationStart,s.RuleClock,tactical);
            s.PortableHandling=s.PortableHandling.Concat(new[]{record}).ToArray();
            return null;
        }

        private void SynchronizeMiningToolStructureLocation(Snapshot s,PortableEquipmentRecord item)
        {
            if(s.SchemaVersion<Snapshot.MiningToolCandidateSchema)return;
            var profiles=s.MiningToolCandidateProfiles.Where(x=>x.ToolItemId==item.Id).ToArray();
            var structureIds=profiles.Select(x=>x.StructureId).ToList();
            if(recipe347Fixture!=null) {
                if(item.Id==TestOnlyRecipe347Fixture.BodyItemId)structureIds.Add(TestOnlyRecipe347Fixture.BodyStructureId);
                if(item.Id==TestOnlyRecipe347Fixture.MiningToolsItemId)structureIds.Add(TestOnlyRecipe347Fixture.MiningToolsStructureId);
                if(item.Id==TestOnlyRecipe347Fixture.AssayKitId)structureIds.Add(TestOnlyRecipe347Fixture.AssayKitStructureId);
            }
            structureIds=structureIds.Distinct(StringComparer.Ordinal).ToList();
            if(structureIds.Count==0)return;
            string location;
            if(item.Placement==PortablePlacement.Ground) {
                var deposit=s.MiningDeposits.SingleOrDefault(x=>x.SiteX==item.GroundX&&x.SiteY==item.GroundY
                    &&profiles.Any(p=>p.DepositId==x.Id));
                location=deposit?.SiteId??"ground."+item.GroundX.ToString(CultureInfo.InvariantCulture)
                    +"."+item.GroundY.ToString(CultureInfo.InvariantCulture);
            } else location=item.ParentId!=""?item.ParentId:item.CustodianId;
            foreach(string structureId in structureIds) {
                var structure=s.Structures.SingleOrDefault(x=>x.Id==structureId);
                if(structure!=null&&(structure.LocationId!=location||structure.CustodianId!=item.CustodianId))
                    s.Structures=s.Structures.Select(x=>x.Id==structureId?x.WithLocationAndCustodian(location,item.CustodianId):x).ToArray();
            }
        }
    }
}
#endif
