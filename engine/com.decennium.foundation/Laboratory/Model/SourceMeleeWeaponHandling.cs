#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        private const string SourceMeleeHandlingFile="engine/com.decennium.foundation/Laboratory/Model/SourceMeleeWeaponHandling.cs";

        internal static bool SourceMeleeHandlingCommand(CommandKind kind)
            =>kind==CommandKind.HandleMeleeWeapon||kind==CommandKind.ReleaseMeleeGrip
                ||kind==CommandKind.DoffPortableShield||kind==CommandKind.EquipPortableItem||kind==CommandKind.HandlePortableEquipment;

        /// <summary>Readiness is created once for the new profile; old source allocations remain immutable.</summary>
        internal static void InitializeSourceMeleeEquipment(Snapshot s)
        {
            if(!CampfireMeleeProfile.IsSelected(s)||s.Revision!=0||s.Receipts.Length!=0||s.MeleeWeaponReadiness.Length!=0)
                throw new ArgumentException("Source melee readiness requires fresh selected genesis.");
            var rows=new List<SourceWeaponReadinessRecord>();
            foreach(var allocation in s.CampfireGenesis.Allocations.Where(x=>x.Kind=="PhysicalItem"&&CampfireMeleeProfile.IsOrdinaryMeleeProfile(x.ProfileId))) {
                var item=s.PortableEquipment.SingleOrDefault(x=>x.Id==allocation.ParentId);
                if(item==null||item.ProfileId!=allocation.ProfileId||item.OwnerId!=allocation.ActorId
                    ||item.CustodianId!=allocation.ActorId||item.ParentId!=""||item.HeldHands!=0
                    ||allocation.Quantity!=new RuleQuantity(1)||allocation.Unit!="item")
                    throw new ArgumentException("Source melee readiness lacks its actual issued weapon.");
                var kind=allocation.Placement=="Stowed"?WeaponReadinessKind.BodyStowed
                    :allocation.Placement=="HeldOneHand"||allocation.Placement=="HeldTwoHands"?WeaponReadinessKind.Held
                    :allocation.Placement=="Ground"?WeaponReadinessKind.Ground
                    :throw new ArgumentException("Unsupported source melee initial placement.");
                int hands=kind==WeaponReadinessKind.Held?(allocation.Placement=="HeldTwoHands"?2:1):0;
                if(item.Placement!=(kind==WeaponReadinessKind.Ground?PortablePlacement.Ground:PortablePlacement.Carried)
                    ||s.Lives.Single(x=>x.ActorId==item.CustodianId).HeldItems.Contains(item.Id)!=(kind==WeaponReadinessKind.Held))
                    throw new ArgumentException("Source melee physical genesis disagrees with held readiness.");
                rows.Add(new SourceWeaponReadinessRecord(item.Id,kind,hands));
            }
            s.MeleeWeaponReadiness=rows.OrderBy(x=>x.ItemId,StringComparer.Ordinal).ToArray();
        }

        internal static int SourceMeleeFreeHands(Snapshot s,string actor)
        {
            if(!CampfireMeleeProfile.IsSelected(s))throw new ArgumentException("Source melee hands require their selected profile.");
            int weapons=s.MeleeWeaponReadiness.Where(x=>x.Kind==WeaponReadinessKind.Held
                &&s.PortableEquipment.Any(p=>p.Id==x.ItemId&&p.CustodianId==actor&&p.ParentId==""&&p.Placement==PortablePlacement.Carried))
                .Sum(x=>x.GripHands);
            int crossbows=s.RepeatingCrossbows.Where(x=>x.HeldBy==actor).Sum(x=>x.GripHands);
            int otherHeld=s.PortableEquipment.Where(x=>x.CustodianId==actor&&x.ParentId==""&&x.Placement==PortablePlacement.Carried).Sum(x=>x.HeldHands);
            int shields=s.PortableEquipment.Count(x=>x.CustodianId==actor&&x.ParentId==""&&x.Placement==PortablePlacement.Worn
                &&x.ProfileId=="armor-and-shields.shield");
            // Shield Trained's crossbow exception can produce negative ordinary availability.
            // Never turn that exception into an extra ordinary handling or loading hand.
            return 2-weapons-crossbows-otherHeld-shields;
        }

        internal static void SourceMeleeSetGrip(Snapshot s,string itemId,int hands)
        {
            if(!CampfireMeleeProfile.IsSelected(s)||hands<1||hands>2)throw new ArgumentException("Invalid source melee grip.");
            var current=s.MeleeWeaponReadiness.Single(x=>x.ItemId==itemId);
            var item=s.PortableEquipment.Single(x=>x.Id==itemId);
            if(current.Kind!=WeaponReadinessKind.Held||item.ParentId!=""||item.Placement!=PortablePlacement.Carried
                ||!s.Lives.Single(x=>x.ActorId==item.CustodianId).HeldItems.Contains(itemId)
                ||hands>current.GripHands&&SourceMeleeFreeHands(s,item.CustodianId)<hands-current.GripHands)
                throw new ArgumentException("Source melee grip requires an actually available supporting hand.");
            SetSourceMeleeReadiness(s,new SourceWeaponReadinessRecord(itemId,WeaponReadinessKind.Held,hands));
        }

        private static void SetSourceMeleeReadiness(Snapshot s,SourceWeaponReadinessRecord value)
            =>s.MeleeWeaponReadiness=s.MeleeWeaponReadiness.Select(x=>x.ItemId==value.ItemId?value:x).ToArray();

        private static void SetSourceMeleeLifeHeld(Snapshot s,string actor,string itemId,bool held)
        {
            var life=s.Lives.Single(x=>x.ActorId==actor);
            var items=life.HeldItems.Where(x=>x!=itemId);
            if(held)items=items.Append(itemId);
            var changed=new ActorLifeRecord(life.ActorId,life.MaximumHp,life.Hp,life.TemporaryHp,life.LinkedInjuries,life.Stable,life.Dead,
                life.UsesDeathSaves,life.DeathSuccesses,life.DeathFailures,life.StableUntil,life.LastDeathTurn,life.Prone,
                items.OrderBy(x=>x,StringComparer.Ordinal));
            s.Lives=s.Lives.Select(x=>x.ActorId==actor?changed:x).ToArray();
        }

        /// <summary>Mandatory consequence, not paid voluntary handling. Safe before or after life clears HeldItems.</summary>
        internal static void DropSourceMeleeEquipment(Snapshot s,ActorState actor)
        {
            if(!CampfireMeleeProfile.IsSelected(s))return;
            foreach(var ready in s.MeleeWeaponReadiness.Where(x=>x.Kind==WeaponReadinessKind.Held).ToArray()) {
                var item=s.PortableEquipment.Single(x=>x.Id==ready.ItemId);
                if(item.CustodianId!=actor.Id)continue;
                SetPortable(s,item.With(placement:PortablePlacement.Ground,groundX:actor.X,groundY:actor.Y));
                SourceApproachGroundEquipment.Drop(s,actor.Id,item.Id);
                SetSourceMeleeReadiness(s,new SourceWeaponReadinessRecord(item.Id,WeaponReadinessKind.Ground,0));
                SetSourceMeleeLifeHeld(s,actor.Id,item.Id,false);
            }
            foreach(var item in s.PortableEquipment.Where(x=>x.CustodianId==actor.Id&&x.ParentId==""
                &&x.Placement==PortablePlacement.Carried&&x.HeldHands>0).ToArray()) {
                SetPortable(s,item.With(placement:PortablePlacement.Ground,groundX:actor.X,groundY:actor.Y,heldHands:0));
                SourceApproachGroundEquipment.Drop(s,actor.Id,item.Id);
                SetSourceMeleeLifeHeld(s,actor.Id,item.Id,false);
            }
            foreach(var crossbow in s.RepeatingCrossbows.Where(x=>x.HeldBy==actor.Id).ToArray()) {
                s.RepeatingCrossbows=s.RepeatingCrossbows.Select(x=>x.Id==crossbow.Id?x.DropAt(actor.X,actor.Y):x).ToArray();
                SourceApproachGroundEquipment.Drop(s,actor.Id,crossbow.Id);
                SetSourceMeleeLifeHeld(s,actor.Id,crossbow.Id,false);
            }
            // Worn shields/armor are not automatically doffed by an onset consequence.
            PortableEquipmentRules.SynchronizeLinks(s);
        }

        internal static IEnumerable<string> SourceMeleeHandlingOwners(Snapshot s,Command c)
        {
            if(!CampfireMeleeProfile.IsSelected(s)||!SourceMeleeHandlingCommand(c.Kind))return Array.Empty<string>();
            string owner=s.PortableEquipment.SingleOrDefault(x=>x.Id==c.Target)?.OwnerId
                ??s.RepeatingCrossbows.SingleOrDefault(x=>x.Id==c.Target)?.OwnerId;
            return owner==null?Array.Empty<string>():new[]{owner};
        }

        private static NativeCommandConstraintV1 SourceMeleeHandlingConstraint(string code,[CallerLineNumber]int line=0)
            =>new NativeCommandConstraintV1(code,SourceMeleeHandlingFile,line);

        private static bool SourceMeleeShield(Snapshot s,PortableEquipmentRecord item)
            =>item!=null&&item.ProfileId=="armor-and-shields.shield"&&item.Wearable&&s.CampfireGenesis.Allocations.Any(x=>x.Kind=="PhysicalItem"
                &&x.ActorId==item.OwnerId&&x.ParentId==item.Id&&x.ProfileId==item.ProfileId&&x.Quantity==new RuleQuantity(1)&&x.Placement=="Worn");

        internal NativeCommandConstraintV1 AssessSourceMeleeHandlingConstraintV1(Snapshot s,Command c,bool ordinary=false)
        {
            if(!CampfireMeleeProfile.IsSelected(s)||!SourceMeleeHandlingCommand(c.Kind))return SourceMeleeHandlingConstraint("SourceMeleeHandlingUnavailable");
            bool transfer=c.Kind==CommandKind.HandleMeleeWeapon||c.Kind==CommandKind.HandlePortableEquipment;
            if(transfer!=(c.Inventory!=null)||c.Target==""||c.Combat!=null||c.Ranged!=null||c.Advancement!=null||c.X!=0||c.Y!=0
                ||transfer&&(c.Inventory.Amount!=new RuleQuantity(1)||c.Inventory.Destination!=""))
                return SourceMeleeHandlingConstraint("InvalidSourceMeleeHandlingRequest");
            if(!s.Actors.Any(x=>x.Id==c.Actor))return SourceMeleeHandlingConstraint("UnknownWorldActor");
            if(!ordinary&&(!s.InventoryCombat||s.Encounter==null))return SourceMeleeHandlingConstraint("SourceMeleeHandlingRequiresEncounter");
            if(PendingCalendarChoice(s))return SourceMeleeHandlingConstraint("TacticalChoicePending");
            if(!ordinary&&s.Encounter.CurrentActor!=c.Actor)return SourceMeleeHandlingConstraint("WrongRegularTurn");
            if(OrdinaryInventory.Busy(s,c.Actor))return SourceMeleeHandlingConstraint("WorkerBusy");
            if(!CapableWorker(s,c.Actor))return SourceMeleeHandlingConstraint("WorkerCannotPerformTask");
            if(s.WorldTraversals.Any(x=>x.ActorId==c.Actor&&!SourceApproachSpatial.RetainedEntryPose(s,x)))return SourceMeleeHandlingConstraint("TraversalRequiresStationaryInteraction");

            var interval=Interval(s,c.Actor);
            if(!ordinary&&interval.Interactions!=s.InventoryInteractions)return SourceMeleeHandlingConstraint("TacticalInteractionLedgerMismatch");
            bool action=c.Kind==CommandKind.DoffPortableShield||c.Kind==CommandKind.EquipPortableItem;
            if(!ordinary&&(action||transfer&&interval.Interactions==1)) {
                if(interval.ActionSpent)return SourceMeleeHandlingConstraint("ActionAlreadySpent");
                if(!Permissions(s,c.Actor).Action)return SourceMeleeHandlingConstraint("ConditionPreventsAction");
            }
            if(!ordinary&&transfer&&interval.Interactions>=2)return SourceMeleeHandlingConstraint("InteractionBudgetUnavailable");

            var item=s.PortableEquipment.SingleOrDefault(x=>x.Id==c.Target);
            var ready=s.MeleeWeaponReadiness.SingleOrDefault(x=>x.ItemId==c.Target);
            var crossbow=s.RepeatingCrossbows.SingleOrDefault(x=>x.Id==c.Target);
            if(c.Kind==CommandKind.ReleaseMeleeGrip) {
                if(item==null||ready==null||ready.Kind!=WeaponReadinessKind.Held||ready.GripHands!=2
                    ||item.OwnerId!=c.Actor||item.CustodianId!=c.Actor||item.ParentId!=""||item.Placement!=PortablePlacement.Carried)
                    return SourceMeleeHandlingConstraint("SourceMeleeSupportGripUnavailable");
            } else if(c.Kind==CommandKind.HandleMeleeWeapon&&crossbow!=null) {
                if(crossbow.Id!=CampfireSourceRosterContent.SoldierWeaponId||crossbow.OwnerId!=c.Actor||crossbow.CustodianId!=c.Actor)
                    return SourceMeleeHandlingConstraint("SourceWeaponCustodyRequired");
                if(c.Inventory.Handling==HandlingKind.Drop) {
                    if(crossbow.HeldBy!=c.Actor)return SourceMeleeHandlingConstraint("SourceWeaponNotHeld");
                } else if(c.Inventory.Handling==HandlingKind.Pickup) {
                    if(crossbow.HeldBy!="")return SourceMeleeHandlingConstraint("SourceWeaponNotGrounded");
                    var body=s.Actors.Single(x=>x.Id==c.Actor);
                    if(CampfireApproachProfile.IsSelected(s)?!SourceApproachGroundEquipment.WithinReach(s,c.Actor,crossbow.Id,crossbow.CellX,crossbow.CellY)
                        :Math.Abs((long)body.X-crossbow.CellX)+Math.Abs((long)body.Y-crossbow.CellY)>1)
                        return SourceMeleeHandlingConstraint("PortableItemOutOfReach");
                    if(SourceMeleeFreeHands(s,c.Actor)<1)return SourceMeleeHandlingConstraint("HandlingHandRequired");
                } else return SourceMeleeHandlingConstraint("CrossbowBodyStorageUnavailable");
            } else if(c.Kind==CommandKind.HandleMeleeWeapon) {
                if(item==null||ready==null||item.OwnerId!=c.Actor||item.CustodianId!=c.Actor||item.ParentId!="")
                    return SourceMeleeHandlingConstraint("SourceWeaponCustodyRequired");
                if(!PortableEquipmentRules.Accessible(s,c.Actor,item))return SourceMeleeHandlingConstraint("PortableItemOutOfReach");
                if(PortableEquipmentRules.HasPendingClaim(s,item))return SourceMeleeHandlingConstraint("PortableItemHasPendingWork");
                switch(c.Inventory.Handling) {
                    case HandlingKind.Retrieve:
                        if(ready.Kind!=WeaponReadinessKind.BodyStowed)return SourceMeleeHandlingConstraint("SourceWeaponNotBodyStowed");
                        if(SourceMeleeFreeHands(s,c.Actor)<1)return SourceMeleeHandlingConstraint("HandlingHandRequired");
                        break;
                    case HandlingKind.Stow:
                    case HandlingKind.Drop:
                        if(ready.Kind!=WeaponReadinessKind.Held)return SourceMeleeHandlingConstraint("SourceWeaponNotHeld");
                        break;
                    case HandlingKind.Pickup:
                        if(ready.Kind!=WeaponReadinessKind.Ground||item.Placement!=PortablePlacement.Ground)
                            return SourceMeleeHandlingConstraint("SourceWeaponNotGrounded");
                        if(SourceMeleeFreeHands(s,c.Actor)<1)return SourceMeleeHandlingConstraint("HandlingHandRequired");
                        break;
                    default:return SourceMeleeHandlingConstraint("SourceWeaponHandlingUnavailable");
                }
            } else {
                if(!SourceMeleeShield(s,item)||item.OwnerId!=c.Actor||item.CustodianId!=c.Actor||item.ParentId!="")
                    return SourceMeleeHandlingConstraint("SourceShieldCustodyRequired");
                if(!PortableEquipmentRules.Accessible(s,c.Actor,item))return SourceMeleeHandlingConstraint("PortableItemOutOfReach");
                if(PortableEquipmentRules.HasPendingClaim(s,item))return SourceMeleeHandlingConstraint("PortableItemHasPendingWork");
                if(c.Kind==CommandKind.DoffPortableShield) {
                    if(item.Placement!=PortablePlacement.Worn)return SourceMeleeHandlingConstraint("ShieldNotWorn");
                } else if(c.Kind==CommandKind.EquipPortableItem) {
                    if(item.Placement!=PortablePlacement.Carried||item.HeldHands!=1)return SourceMeleeHandlingConstraint("ShieldMustBeHeldToDon");
                } else if(c.Inventory.Handling==HandlingKind.Drop) {
                    if(item.Placement!=PortablePlacement.Carried||item.HeldHands!=1)return SourceMeleeHandlingConstraint("ShieldMustBeDoffedToDrop");
                } else if(c.Inventory.Handling==HandlingKind.Pickup) {
                    if(item.Placement!=PortablePlacement.Ground)return SourceMeleeHandlingConstraint("SourceWeaponNotGrounded");
                    if(SourceMeleeFreeHands(s,c.Actor)<1)return SourceMeleeHandlingConstraint("HandlingHandRequired");
                } else return SourceMeleeHandlingConstraint("SourceShieldHandlingUnavailable");
            }
            var projected=s.Copy();ApplySourceMeleeHandling(projected,c);
            var projection=CheckPortableProjectedStateFailureV1(projected);
            return projection?.Constraint??(projection==null?null:SourceMeleeHandlingConstraint(projection.Code));
        }

        internal IReadOnlyList<CommandCost> SourceMeleeHandlingCosts(Snapshot s,Command c)
        {
            if(c.Kind==CommandKind.ReleaseMeleeGrip)return Array.Empty<CommandCost>();
            if(c.Kind==CommandKind.DoffPortableShield||c.Kind==CommandKind.EquipPortableItem)return new[]{new CommandCost("action","",1)};
            var result=new List<CommandCost>{new CommandCost("interaction","",1)};
            if(Interval(s,c.Actor).Interactions==1)result.Add(new CommandCost("action","",1));
            return result;
        }

        internal NativeResolutionFailureV1 ResolveSourceMeleeHandlingFailureV1(Snapshot s,Command c)
        {
            NativeReadInspectionV1.RequireExecution(NativeReadOperationV1.Resolver);
            var failure=AssessSourceMeleeHandlingConstraintV1(s,c);if(failure!=null)return failure;
            if(c.Kind==CommandKind.DoffPortableShield||c.Kind==CommandKind.EquipPortableItem)
                SetInterval(s,PayActionWithEvidenceV1(s,Interval(s,c.Actor)));
            else if(c.Kind!=CommandKind.ReleaseMeleeGrip) {
                var paid=Interval(s,c.Actor).SpendInteraction();SetInterval(s,paid);s.InventoryInteractions=paid.Interactions;
            }
            ApplySourceMeleeHandling(s,c);
            return null;
        }

        private static void ApplySourceMeleeHandling(Snapshot s,Command c)
        {
            if(c.Kind==CommandKind.ReleaseMeleeGrip) {SourceMeleeSetGrip(s,c.Target,1);return;}
            var body=s.Actors.Single(x=>x.Id==c.Actor);
            var crossbow=s.RepeatingCrossbows.SingleOrDefault(x=>x.Id==c.Target);
            if(c.Kind==CommandKind.HandleMeleeWeapon&&crossbow!=null) {
                bool pickup=c.Inventory.Handling==HandlingKind.Pickup;
                var changed=pickup?new RepeatingCrossbowRecord(crossbow.Id,crossbow.ProfileId,crossbow.OwnerId,crossbow.CustodianId,
                    c.Actor,1,body.X,body.Y,crossbow.LoadedBoltLots.ToArray()):crossbow.DropAt(body.X,body.Y);
                s.RepeatingCrossbows=s.RepeatingCrossbows.Select(x=>x.Id==changed.Id?changed:x).ToArray();
                if(pickup)SourceApproachGroundEquipment.PickUp(s,changed.Id);else SourceApproachGroundEquipment.Drop(s,c.Actor,changed.Id);
                SetSourceMeleeLifeHeld(s,c.Actor,changed.Id,pickup);return;
            }
            var item=s.PortableEquipment.Single(x=>x.Id==c.Target);
            if(c.Kind==CommandKind.HandleMeleeWeapon) {
                var kind=c.Inventory.Handling==HandlingKind.Stow?WeaponReadinessKind.BodyStowed
                    :c.Inventory.Handling==HandlingKind.Drop?WeaponReadinessKind.Ground:WeaponReadinessKind.Held;
                bool ground=kind==WeaponReadinessKind.Ground,held=kind==WeaponReadinessKind.Held;
                SetPortable(s,item.With(placement:ground?PortablePlacement.Ground:PortablePlacement.Carried,
                    groundX:ground?body.X:0,groundY:ground?body.Y:0));
                if(ground)SourceApproachGroundEquipment.Drop(s,c.Actor,item.Id);else SourceApproachGroundEquipment.PickUp(s,item.Id);
                SetSourceMeleeReadiness(s,new SourceWeaponReadinessRecord(item.Id,kind,held?1:0));
                SetSourceMeleeLifeHeld(s,c.Actor,item.Id,held);return;
            }
            bool worn=c.Kind==CommandKind.EquipPortableItem;
            bool drop=c.Kind==CommandKind.HandlePortableEquipment&&c.Inventory.Handling==HandlingKind.Drop;
            SetPortable(s,item.With(placement:worn?PortablePlacement.Worn:drop?PortablePlacement.Ground:PortablePlacement.Carried,
                groundX:drop?body.X:0,groundY:drop?body.Y:0,heldHands:worn||drop?0:1));
            if(drop)SourceApproachGroundEquipment.Drop(s,c.Actor,item.Id);else SourceApproachGroundEquipment.PickUp(s,item.Id);
            SetSourceMeleeLifeHeld(s,c.Actor,item.Id,!drop);
            if(c.Kind==CommandKind.DoffPortableShield) {
                // Preserve the existing Soldier completion: releasing the support grip is
                // part of doffing the shield, never a free release of the whole crossbow.
                s.RepeatingCrossbows=s.RepeatingCrossbows.Select(x=>x.HeldBy==c.Actor&&x.GripHands==2?x.WithGrip(1):x).ToArray();
            }
        }
    }
}
#endif
