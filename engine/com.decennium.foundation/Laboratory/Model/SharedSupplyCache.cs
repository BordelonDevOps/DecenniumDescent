#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>One authored TEST_ONLY chest with finite existing ration and waterskin records.</summary>
    public sealed class SupplyCacheFixture
    {
        public const string CacheId="TEST_ONLY.supply-cache",KeyId="TEST_ONLY.cache-key",ToolsId="TEST_ONLY.thieves-tools";
        public const int CacheX=1,CacheY=2;
        public bool ToolsProficient { get; }
        public bool HasKey { get; }
        public bool HasTools { get; }
        public bool PickRequiresSight { get; }
        public SupplyCacheFixture(bool toolsProficient=true,bool hasKey=false,bool hasTools=true,bool pickRequiresSight=true)
        {ToolsProficient=toolsProficient;HasKey=hasKey;HasTools=hasTools;PickRequiresSight=pickRequiresSight;}
        internal string Key=>"ordinary-lock-dc15-six-active-seconds-open-one-second|key-mass-unrecorded|"+ToolsProficient+"|"+HasKey+"|"+HasTools+"|pick-requires-sight="+PickRequiresSight;
    }
    public enum SupplyCacheInteraction { UnlockWithKey=1,PickWithTools=2,Open=3,Interrupt=4 }
    public static class SupplyCacheRules
    {
        internal static bool Buried(Snapshot s,string cacheId)
            =>s.SchemaVersion>=Snapshot.BuriedCacheSchema&&s.BuriedCacheSites.Any(x=>x.CacheId==cacheId&&x.Buried);
        internal static bool IsCacheLocation(Snapshot s,string location)=>!Buried(s,location)&&s.SupplyCaches.Any(x=>x.Id==location&&x.Open);
        internal static bool Accessible(Snapshot s,string actor,string location)
        {
            var cache=s.SupplyCaches.SingleOrDefault(x=>x.Id==location);
            if(cache==null||Buried(s,location)||!cache.Open)return false;
            var body=s.Actors.SingleOrDefault(x=>x.Id==actor);
            return cache.OwnerId==actor&&body!=null&&Math.Abs((long)body.X-cache.X)+Math.Abs((long)body.Y-cache.Y)<=1;
        }
        public static int PickCheckModifier(CharacterStateFacts character,bool proficient)
        {
            var check=AbilityCheckRules.Derive(character.Character,CharacterAbility.Dexterity,proficient?1:0);
            return check.TotalWithInjury(character,toolCheck:true,manipulatesObject:true);
        }
    }

    public sealed partial class TestOnlySharedWorldPolicy
    {
        private static string SupplyCacheFingerprint(string prior,SupplyCacheFixture fixture)
        {
            using(var sha=SHA256.Create())return "TEST_ONLY.supply-cache-v1-"+string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(prior+"|"+fixture.Key)).Select(b=>b.ToString("x2",CultureInfo.InvariantCulture)));
        }
        private void InitializeSupplyCache(Snapshot s)
        {
            if(supplyCache==null)return;
            string id=SupplyCacheFixture.CacheId,actor=TestOnlyPolicy.ActorId;
            bool reserveStartsCarried = nextCharterPlanProfile?.ReserveWaterStartsCarried == true;
            s.SupplyCaches=new[]{new SupplyCacheRecord(id,actor,SupplyCacheFixture.CacheX,SupplyCacheFixture.CacheY,true,false,
                supplyCache.ToolsProficient,TestOnlyInventoryPolicy.FoodId,TestOnlyFillingPolicy.ActorSkinId)};
            s.SupplyCacheEquipment=(supplyCache.HasKey?new[]{new SupplyCacheEquipmentRecord(SupplyCacheFixture.KeyId,SupplyCacheEquipmentKind.Key,actor,actor,actor)}:Array.Empty<SupplyCacheEquipmentRecord>())
                .Concat(supplyCache.HasTools?new[]{new SupplyCacheEquipmentRecord(SupplyCacheFixture.ToolsId,SupplyCacheEquipmentKind.ThievesTools,actor,actor,actor)}:Array.Empty<SupplyCacheEquipmentRecord>()).ToArray();
            s.Work=new WorkLedger(s.Work.Lots.Select(l=>l.Id==TestOnlyInventoryPolicy.FoodId
                ?new ResourceLot(l.Id,l.UnitId,l.Amount,id,l.CustodianId)
                :l.Id==TestOnlyInventoryPolicy.WaterId
                    ?new ResourceLot(l.Id,l.UnitId,l.Amount,TestOnlyFillingPolicy.ActorSkinId,l.CustodianId):l),s.Work.WorkerIntervals,s.Work.Reservations);
            s.InventoryLots=s.InventoryLots.Select(l=>l.LotId==TestOnlyInventoryPolicy.FoodId
                ?new InventoryLotRecord(l.LotId,l.ParentId,l.OwnerId,l.CreatedAmount,l.CreatedAt,l.Nutrition,l.FreshUntil,InventoryAccess.Ground)
                :l.LotId==TestOnlyInventoryPolicy.WaterId && !reserveStartsCarried
                    ?new InventoryLotRecord(l.LotId,l.ParentId,l.OwnerId,l.CreatedAmount,l.CreatedAt,l.Nutrition,l.FreshUntil,InventoryAccess.Ground):l).ToArray();
            if (!reserveStartsCarried) s.Vessels=s.Vessels.Select(v=>v.Id==TestOnlyFillingPolicy.ActorSkinId
                ?new WaterVesselRecord(v.Id,v.Profile,v.OwnerId,id,actor):v).ToArray();
        }
        private bool IsSupplyCacheCommand(Command c)=>supplyCache!=null&&c.Kind==CommandKind.Interact&&c.Target==SupplyCacheFixture.CacheId;
        private static SupplyCacheRecord Cache(Snapshot s,string id)=>s.SupplyCaches.SingleOrDefault(x=>x.Id==id);
        private static void SetCache(Snapshot s,SupplyCacheRecord value)=>s.SupplyCaches=s.SupplyCaches.Select(x=>x.Id==value.Id?value:x).ToArray();
        private static void SetAttempt(Snapshot s,SupplyCacheAttemptRecord value)=>s.SupplyCacheAttempts=s.SupplyCacheAttempts.Select(x=>x.Id==value.Id?value:x).ToArray();
        internal static bool NearCache(Snapshot s,string actor,SupplyCacheRecord cache)
        {var a=s.Actors.Single(x=>x.Id==actor);return Math.Abs((long)a.X-cache.X)+Math.Abs((long)a.Y-cache.Y)<=1;}
        private bool CredentialAvailable(Snapshot s,string actor,SupplyCacheUnlockMethod method,out SupplyCacheEquipmentRecord item)
        {
            var kind=method==SupplyCacheUnlockMethod.Key?SupplyCacheEquipmentKind.Key:SupplyCacheEquipmentKind.ThievesTools;
            item=s.SupplyCacheEquipment.SingleOrDefault(x=>x.Kind==kind&&x.OwnerId==actor&&x.LocationId==actor&&x.CustodianId==actor);
            return item!=null;
        }
        private bool CanContinueCacheAttempt(Snapshot s,SupplyCacheAttemptRecord attempt)
        {
            var cache=Cache(s,attempt.CacheId);
            return cache!=null&&cache.Locked&&!cache.Open&&attempt.ActorId==cache.OwnerId&&NearCache(s,attempt.ActorId,cache)
                &&CapableWorker(s,attempt.ActorId)&&AvailableHands(s,attempt.ActorId)>0
                &&s.SupplyCacheEquipment.Any(x=>x.Id==attempt.EquipmentId&&x.OwnerId==attempt.ActorId&&x.LocationId==attempt.ActorId&&x.CustodianId==attempt.ActorId);
        }
        private static void RecordAttempt(Snapshot s,SupplyCacheAttemptRecord prior,SupplyCacheAttemptStatus status,int natural,int modifier,bool automaticFailure=false)
        {
            var ended=new SupplyCacheAttemptRecord(prior.Id,prior.CacheId,prior.ActorId,prior.EquipmentId,prior.Method,prior.StartedAt,s.RuleClock,status,natural,modifier,prior.Tactical,automaticFailure);
            if(prior.Status==SupplyCacheAttemptStatus.Working)SetAttempt(s,ended);else s.SupplyCacheAttempts=s.SupplyCacheAttempts.Concat(new[]{ended}).ToArray();
        }
        private void ResolveCacheAttempt(Snapshot s,SupplyCacheAttemptRecord attempt)
        {
            if(!CanContinueCacheAttempt(s,attempt)){RecordAttempt(s,attempt,SupplyCacheAttemptStatus.Interrupted,0,0);return;}
            if(attempt.Method==SupplyCacheUnlockMethod.Key) {
                RecordAttempt(s,attempt,SupplyCacheAttemptStatus.Succeeded,0,0);SetCache(s,Cache(s,attempt.CacheId).With(locked:false));return;
            }
            if(supplyCache.PickRequiresSight&&View(s,attempt.ActorId).BlocksSight) {
                RecordAttempt(s,attempt,SupplyCacheAttemptStatus.Failed,0,0,automaticFailure:true);return;
            }
            var character=CharacterStateFacts.ForActor(s,attempt.ActorId);
            int modifier=SupplyCacheRules.PickCheckModifier(character,Cache(s,attempt.CacheId).ToolsProficient);
            var conditions=View(s,attempt.ActorId);
            var roll=PlaytestDice.RollD20(s.RandomState,disadvantageSources:
                conditions.Has(ConditionKind.Poisoned)||FrightenedRules.VisibleSource(s,attempt.ActorId)?1:0);
            int natural=roll.Natural;s.RandomState=roll.NextRandomState;
            bool success=PlaytestRolls.TaskCheck(natural,modifier,15).Success;
            RecordAttempt(s,attempt,success?SupplyCacheAttemptStatus.Succeeded:SupplyCacheAttemptStatus.Failed,natural,modifier);
            if(success)SetCache(s,Cache(s,attempt.CacheId).With(locked:false));
        }
        private string AssessSupplyCacheCommand(Snapshot s,Command c,out SupplyCacheRecord cache,
            out SupplyCacheUnlockMethod method,out SupplyCacheEquipmentRecord equipment)
            => AssessSupplyCacheCommandFailureV1(s,c,out cache,out method,out equipment)?.Code;

        private NativeResolutionFailureV1 AssessSupplyCacheCommandFailureV1(Snapshot s,Command c,out SupplyCacheRecord cache,
            out SupplyCacheUnlockMethod method,out SupplyCacheEquipmentRecord equipment)
            =>AssessSupplyCacheConstraintV1(s,c,out cache,out method,out equipment);

        private NativeCommandConstraintV1 AssessSupplyCacheConstraintV1(Snapshot s,Command c,out SupplyCacheRecord cache,
            out SupplyCacheUnlockMethod method,out SupplyCacheEquipmentRecord equipment)
        {
            cache=null;method=default(SupplyCacheUnlockMethod);equipment=null;
            if(c.Inventory!=null||c.Combat!=null||c.Target!=SupplyCacheFixture.CacheId||c.Y!=0)return new NativeCommandConstraintV1("InvalidSupplyCacheInteraction", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 117);
            cache=Cache(s,c.Target);if(cache==null)return new NativeCommandConstraintV1("UnknownSupplyCache", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 118);
            if(SupplyCacheRules.Buried(s,cache.Id))return new NativeCommandConstraintV1("SupplyCacheBuried", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 119);
            string cacheId=cache.Id;
            if(c.Actor!=cache.OwnerId)return new NativeCommandConstraintV1("NoSupplyCachePermission", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 121);
            if(!NearCache(s,c.Actor,cache))return new NativeCommandConstraintV1("SupplyCacheOutOfReach", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 122);
            if(s.WorldTraversals.Any(x=>x.ActorId==c.Actor))return new NativeCommandConstraintV1("TraversalRequiresStationaryInteraction", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 123);
            var operation=(SupplyCacheInteraction)c.X;
            if(!Enum.IsDefined(typeof(SupplyCacheInteraction),operation))return new NativeCommandConstraintV1("InvalidSupplyCacheInteraction", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 125);
            if(operation==SupplyCacheInteraction.Interrupt) {
                var pending=s.SupplyCacheAttempts.SingleOrDefault(x=>x.Status==SupplyCacheAttemptStatus.Working&&x.CacheId==cacheId&&x.ActorId==c.Actor);
                return pending==null?new NativeCommandConstraintV1("NoActiveSupplyCacheAttempt", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 128):null;
            }
            if(s.SupplyCacheAttempts.Any(x=>x.Status==SupplyCacheAttemptStatus.Working&&x.CacheId==cacheId))return new NativeCommandConstraintV1("SupplyCacheBusy", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 130);
            if(OrdinaryInventory.Busy(s,c.Actor))return new NativeCommandConstraintV1("WorkerBusy", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 131);
            if(!CapableWorker(s,c.Actor))return new NativeCommandConstraintV1("WorkerCannotPerformTask", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 132);
            if(AvailableHands(s,c.Actor)<1)return new NativeCommandConstraintV1("HandlingHandRequired", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 133);
            if(operation==SupplyCacheInteraction.Open) {
                if(cache.Locked)return new NativeCommandConstraintV1("SupplyCacheLocked", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 135);
                if(cache.Open)return new NativeCommandConstraintV1("SupplyCacheAlreadyOpen", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 136);
                if(s.InventoryCombat) {
                    if(s.Encounter==null||s.Encounter.CurrentActor!=c.Actor||PendingCalendarChoice(s))return new NativeCommandConstraintV1("TacticalChoicePending", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 138);
                    var interval=Interval(s,c.Actor);
                    if(s.InventoryInteractions!=interval.Interactions)return new NativeCommandConstraintV1("TacticalInteractionLedgerMismatch", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 140);
                    if(interval.Interactions>=2)return new NativeCommandConstraintV1("InteractionBudgetUnavailable", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 141);
                    if(interval.Interactions==1&&interval.ActionSpent)return new NativeCommandConstraintV1("ActionAlreadySpent", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 142);
                    if(interval.Interactions==1&&!Permissions(s,c.Actor).Action)return new NativeCommandConstraintV1("ConditionPreventsAction", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 143);
                    return null;
                }
                RuleTime end=GuardArithmeticV1("SupplyCacheOpenConstraint.endpoint",()=>s.RuleClock.AddSeconds(1));
                var condition=NextConditionDeadline(s);if(condition.HasValue&&condition.Value<=end)return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 147);
                var formula=NextFormulaBoundary(s);if(formula.HasValue&&formula.Value<=end)return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 148);
                var dying=NextDyingMarker(s);if(dying.HasValue&&dying.Value<=end)return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 149);
                var remedy=NextRemedyBoundary(s);if(remedy.HasValue&&remedy.Value<=end)return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 150);
                var repairBoundary=NextRepairBoundary(s);if(repairBoundary.HasValue&&repairBoundary.Value<=end)return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 151);
                var manufacturingBoundary=NextManufacturingBoundary(s);if(manufacturingBoundary.HasValue&&manufacturingBoundary.Value<=end)return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 152);
                return null;
            }
            if(operation!=SupplyCacheInteraction.UnlockWithKey&&operation!=SupplyCacheInteraction.PickWithTools)return new NativeCommandConstraintV1("InvalidSupplyCacheInteraction", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 155);
            if(!cache.Locked)return new NativeCommandConstraintV1("SupplyCacheAlreadyUnlocked", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 156);
            method=operation==SupplyCacheInteraction.UnlockWithKey?SupplyCacheUnlockMethod.Key:SupplyCacheUnlockMethod.ThievesTools;
            if(!CredentialAvailable(s,c.Actor,method,out equipment))return method==SupplyCacheUnlockMethod.Key?new NativeCommandConstraintV1("PhysicalKeyUnavailable", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 158):new NativeCommandConstraintV1("ActualThievesToolsRequired", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 158);
            var actionInterval=Interval(s,c.Actor);
            if(actionInterval.ActionSpent)return new NativeCommandConstraintV1("ActionAlreadySpent", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 160);
            if(!Permissions(s,c.Actor).Action)return new NativeCommandConstraintV1("ConditionPreventsAction", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 161);
            if(s.InventoryCombat) {
                if(s.Encounter==null||s.Encounter.CurrentActor!=c.Actor||PendingCalendarChoice(s))return new NativeCommandConstraintV1("TacticalChoicePending", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 163);
                return null;
            }
            return OrdinaryInventory.Busy(s,c.Actor)?new NativeCommandConstraintV1("WorkerBusy", "engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs", 166):null;
        }
        private CommandQueryResult QuerySupplyCacheCommand(Snapshot s,Command c)
        {
            if(!IsSupplyCacheCommand(c))return new CommandQueryResult(false,false,"UnsupportedOperation",s.Revision);
            string failure=AssessSupplyCacheCommand(s,c,out _,out _,out _);
            var costs=new System.Collections.Generic.List<CommandCost>();
            if(failure==null) {
                var operation=(SupplyCacheInteraction)c.X;
                if(operation==SupplyCacheInteraction.Open) {
                    if(s.InventoryCombat) {
                        var interval=Interval(s,c.Actor);
                        costs.Add(new CommandCost(interval.Interactions==0?"ordinary-interaction":"action","",1));
                    } else costs.Add(new CommandCost("work-seconds","",1));
                } else if(operation!=SupplyCacheInteraction.Interrupt) {
                    costs.Add(new CommandCost("action","",1));
                    if(!s.InventoryCombat)costs.Add(new CommandCost("work-seconds","",6));
                }
            }
            return new CommandQueryResult(true,failure==null,failure??"Available",s.Revision,costs);
        }
        private IEnumerable<Command> DiscoverSupplyCacheCommands(Snapshot s,string actor)
        {
            int index=0;
            if(supplyCache==null)yield break;
            foreach(var cache in s.SupplyCaches.OrderBy(x=>x.Id,StringComparer.Ordinal)) {
                if(SupplyCacheRules.Buried(s,cache.Id))continue;
                if(cache.OwnerId!=actor||!NearCache(s,actor,cache))continue;
                var working=s.SupplyCacheAttempts.SingleOrDefault(x=>x.Status==SupplyCacheAttemptStatus.Working
                    &&x.CacheId==cache.Id&&x.ActorId==actor);
                if(working!=null) {
                    yield return SupplyCacheOption(s,actor,cache.Id,SupplyCacheInteraction.Interrupt,index++);
                    continue;
                }
                if(cache.Locked) {
                    if(CredentialAvailable(s,actor,SupplyCacheUnlockMethod.Key,out _))
                        yield return SupplyCacheOption(s,actor,cache.Id,SupplyCacheInteraction.UnlockWithKey,index++);
                    if(CredentialAvailable(s,actor,SupplyCacheUnlockMethod.ThievesTools,out _))
                        yield return SupplyCacheOption(s,actor,cache.Id,SupplyCacheInteraction.PickWithTools,index++);
                } else if(!cache.Open)
                    yield return SupplyCacheOption(s,actor,cache.Id,SupplyCacheInteraction.Open,index++);
            }
        }
        private static Command SupplyCacheOption(Snapshot s,string actor,string cacheId,SupplyCacheInteraction operation,int index)
            =>new Command("option."+s.Revision.ToString(CultureInfo.InvariantCulture)+".supply-cache."+index.ToString(CultureInfo.InvariantCulture),
                actor,s.Revision,CommandKind.Interact,cacheId,(int)operation);
        private string ResolveSupplyCache(Snapshot s,Command c)
        => ResolveSupplyCacheFailureV1(s,c)?.Code;

        private NativeResolutionFailureV1 ResolveSupplyCacheFailureV1(Snapshot s,Command c)
        {
            NativeResolutionFailureV1 failure=AssessSupplyCacheCommandFailureV1(s,c,out var cache,out var method,out var equipment);
            if(failure!=null)return failure;
            var operation=(SupplyCacheInteraction)c.X;
            if(operation==SupplyCacheInteraction.Interrupt) {
                var pending=s.SupplyCacheAttempts.Single(x=>x.Status==SupplyCacheAttemptStatus.Working&&x.CacheId==cache.Id&&x.ActorId==c.Actor);
                InterruptSupplyCacheAttempt(s,pending);return null;
            }
            if(operation==SupplyCacheInteraction.Open) {
                if(s.InventoryCombat) {
                    var interval=Interval(s,c.Actor);var spent=interval.SpendInteraction();SetInterval(s,spent);s.InventoryInteractions=spent.Interactions;
                    SetCache(s,cache.With(open:true));return null;
                }
                NativeResolutionFailureV1 timeFailure=AdvanceToFailureV1(s,s.RuleClock.AddSeconds(1),initiating:c);if(timeFailure!=null)return timeFailure;
                SetCache(s,cache.With(open:true));return null;
            }
            var actionInterval=Interval(s,c.Actor);
            if(s.InventoryCombat) {
                SetInterval(s,PayActionWithEvidenceV1(s,actionInterval));
                var immediate=new SupplyCacheAttemptRecord(OrdinaryInventory.Identity(s,"cache-attempt"),cache.Id,c.Actor,equipment.Id,method,
                    s.RuleClock,s.RuleClock,SupplyCacheAttemptStatus.Interrupted,tactical:true);
                ResolveCacheAttempt(s,immediate);return null;
            }
            string id=OrdinaryInventory.Identity(s,"cache-attempt");RuleTime start=s.RuleClock,endAttempt=start.AddSeconds(6);
            SetInterval(s,PayActionWithEvidenceV1(s,actionInterval));
            s.Work=s.Work.Reserve(id,new[]{new WorkerInterval(id+".labor",id,c.Actor,start,endAttempt)},Array.Empty<ResourceReservation>());
            s.SupplyCacheAttempts=s.SupplyCacheAttempts.Concat(new[]{new SupplyCacheAttemptRecord(id,cache.Id,c.Actor,equipment.Id,method,start,null,SupplyCacheAttemptStatus.Working)}).ToArray();
            return null;
        }
        private static RuleTime? NextSupplyCacheBoundary(Snapshot s)
        {var due=s.SupplyCacheAttempts.Where(x=>x.Status==SupplyCacheAttemptStatus.Working).Select(x=>x.StartedAt.AddSeconds(6)).ToArray();return due.Length==0?(RuleTime?)null:due.Min();}
        private void CompleteSupplyCacheAttempts(Snapshot s)
        {foreach(var attempt in s.SupplyCacheAttempts.Where(x=>x.Status==SupplyCacheAttemptStatus.Working&&x.StartedAt.AddSeconds(6)==s.RuleClock).ToArray())ResolveCacheAttempt(s,attempt);}
        private void InterruptSupplyCacheAttempts(Snapshot s)
        {foreach(var attempt in s.SupplyCacheAttempts.Where(x=>x.Status==SupplyCacheAttemptStatus.Working&&!CanContinueCacheAttempt(s,x)).ToArray())InterruptSupplyCacheAttempt(s,attempt);}
        private static void InterruptSupplyCacheAttempt(Snapshot s,SupplyCacheAttemptRecord attempt)
        {
            if(attempt.Status!=SupplyCacheAttemptStatus.Working)return;
            s.Work=s.Work.CancelFutureWork(attempt.Id,s.RuleClock);
            SetAttempt(s,new SupplyCacheAttemptRecord(attempt.Id,attempt.CacheId,attempt.ActorId,attempt.EquipmentId,attempt.Method,
                attempt.StartedAt,s.RuleClock,SupplyCacheAttemptStatus.Interrupted));
        }
    }
}
#endif
