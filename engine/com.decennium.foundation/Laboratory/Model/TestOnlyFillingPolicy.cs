#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Stable water arrangements only: a finite clean pool at the prepared plot, a skin carried
    /// by each actor and one supported ordinary flask at the plot. Individual openings admit one active
    /// worker at a time. Source pool access supports both workers. Explicit schema6 adds safe intact
    /// movement using supplied access/hand capabilities, not a general equipment/hand-slot model.
    /// Hazards, contamination and tactical filling remain unsupported.</summary>
    public sealed class TestOnlyFillingPolicy : ICommandPolicy
    {
        public const string ActorSkinId="TEST_ONLY.actor-skin",CompanionSkinId="TEST_ONLY.companion-skin",FlaskId="TEST_ONLY.plot-flask",SupplyId="TEST_ONLY.clean-pool";
        private readonly TestOnlyInventoryPolicy inventory;
        private readonly int actorHands,companionHands;
        private readonly bool movable;
        public TestOnlyFillingPolicy(int actorUsableHands=2,int companionUsableHands=2,long remainingFoodFreshness=2592000,
            bool movableVessels=false,TestOnlyCropPolicy cropPolicy=null)
        {
            if(actorUsableHands<0||actorUsableHands>2||companionUsableHands<0||companionUsableHands>2)throw new ArgumentOutOfRangeException(nameof(actorUsableHands));
            movable=movableVessels;actorHands=actorUsableHands;companionHands=companionUsableHands;inventory=new TestOnlyInventoryPolicy(remainingFoodFreshness,cropPolicy);
        }
        public bool TestOnly=>true;
        public string ContentFingerprint {
            get {
                string prefix=(movable?"TEST_ONLY.movable-v1-":"TEST_ONLY.filling-v1-")
                    +actorHands.ToString(CultureInfo.InvariantCulture)+"-"+companionHands.ToString(CultureInfo.InvariantCulture)+"-";
                // Keep every historical filling fingerprint whose inventory child used the
                // original food-freshness identity. Hash only newly parameterized crop profiles.
                if(inventory.ContentFingerprint.StartsWith("TEST_ONLY.inventory-v1-f",StringComparison.Ordinal))
                    return prefix+inventory.ContentFingerprint;
                string key=(movable?"movable":"filling")+"|actorHands="+actorHands.ToString(CultureInfo.InvariantCulture)
                    +"|companionHands="+companionHands.ToString(CultureInfo.InvariantCulture)+"|inventory="+inventory.ContentFingerprint;
                if(CampGreens.IsFirstWorkFingerprint(inventory.ContentFingerprint))return CampGreens.FirstWorkFingerprint(key);
                using(var sha=SHA256.Create())
                    return (movable?"TEST_ONLY.movable-v1-c":"TEST_ONLY.filling-v1-c")
                        +string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(key)).Select(b=>b.ToString("x2",CultureInfo.InvariantCulture)));
            }
        }
        public static Authority Host()=>TestOnlyInventoryPolicy.Host();
        private int Hands(string actor)=>actor==TestOnlyPolicy.ActorId?actorHands:companionHands;
        private static WaterVesselRecord[] InitialVessels()=>new[]{
            new WaterVesselRecord(ActorSkinId,WaterVesselProfile.Waterskin,TestOnlyPolicy.ActorId,TestOnlyPolicy.ActorId,TestOnlyPolicy.ActorId),
            new WaterVesselRecord(CompanionSkinId,WaterVesselProfile.Waterskin,TestOnlyPolicy.CompanionId,TestOnlyPolicy.CompanionId,TestOnlyPolicy.CompanionId),
            new WaterVesselRecord(FlaskId,WaterVesselProfile.OrdinaryFlask,TestOnlyPolicy.CompanionId,TestOnlyCropPolicy.PlotId,TestOnlyPolicy.CompanionId)};
        internal static bool IsBaseFixtureVessel(string id)=>id==ActorSkinId||id==CompanionSkinId||id==FlaskId;
        public Snapshot Initial()
        {
            var s=inventory.Initial();s.SchemaVersion=movable?Snapshot.MovableVesselSchema:Snapshot.VesselSchema;s.ContentFingerprint=ContentFingerprint;s.Vessels=InitialVessels();
            s.Work=new WorkLedger(s.Work.Lots.Select(x=>x.Id==TestOnlyInventoryPolicy.WaterId?new ResourceLot(x.Id,x.UnitId,x.Amount,ActorSkinId,x.CustodianId):x)
                .Concat(new[]{new ResourceLot(SupplyId,TestOnlyInventoryPolicy.WaterUnit,32,TestOnlyCropPolicy.PlotId,TestOnlyPolicy.CompanionId)}));
            s.InventoryLots=s.InventoryLots.Concat(new[]{new InventoryLotRecord(SupplyId,"",TestOnlyPolicy.CompanionId,new RuleQuantity(32),default,NutritionKind.WaterPints,null,InventoryAccess.Ground)}).ToArray();
            s.VesselContents=new[]{new VesselContentRecord(TestOnlyInventoryPolicy.WaterId,ActorSkinId)};return s;
        }
        internal static bool IsWaterFillCommand(CommandKind kind) => kind == CommandKind.StartWaterFill
            || kind == CommandKind.PauseWaterFill || kind == CommandKind.ResumeWaterFill || kind == CommandKind.CancelWaterFill;

        // The same pure family assessment serves execution and connected host queries.
        // Outer authority, world context and dynamic hand checks remain at their existing boundaries.
        internal string AssessWaterFill(Snapshot s, Command c, out WaterFillRecord job)
            => AssessWaterFillFailureV1(s,c,out job)?.Code;

        internal NativeResolutionFailureV1 AssessWaterFillFailureV1(Snapshot s, Command c, out WaterFillRecord job)
            => AssessWaterFillConstraintV1(s,c,out job);

        internal NativeCommandConstraintV1 AssessWaterFillConstraintV1(Snapshot s, Command c, out WaterFillRecord job)
        {
            job = null;
            if(c.Kind==CommandKind.StartWaterFill) {
                if(s.InventoryCombat)return new NativeCommandConstraintV1("TacticalFillingUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs", 68);
                if(c.Inventory==null||c.Inventory.Amount==default||c.Inventory.Destination==""||c.Inventory.Handling!=HandlingKind.Pickup||c.X!=0||c.Y!=0)return new NativeCommandConstraintV1("InvalidFillRequest", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs", 69);
                if(Hands(c.Actor)<2)return new NativeCommandConstraintV1("TwoHandsRequired", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs", 70);
                if(OrdinaryInventory.Busy(s,c.Actor))return new NativeCommandConstraintV1("WorkerBusy", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs", 71);
                var error=WaterFilling.PrerequisiteConstraintV1(s,c.Actor,c.Target,c.Inventory.Destination,c.Inventory.Amount);if(error!=null)return error;
                if(c.Inventory.Amount>s.Work.AvailableAmount(c.Target))return new NativeCommandConstraintV1("FillSourceReservedOrInsufficient", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs", 73);
                if(c.Inventory.Amount>WaterFilling.FreeCapacity(s,c.Inventory.Destination))return new NativeCommandConstraintV1("FillCapacityUnavailable", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs", 74);
                return FillRecordCapacityConstraintV1(s, starting: true);
            }
            if(c.Kind==CommandKind.PauseWaterFill||c.Kind==CommandKind.ResumeWaterFill||c.Kind==CommandKind.CancelWaterFill) {
                if(c.Inventory!=null||c.X!=0||c.Y!=0)return new NativeCommandConstraintV1("InvalidFillRequest", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs", 78);
                job=s.WaterFills.SingleOrDefault(x=>x.Id==c.Target&&x.WorkerId==c.Actor);if(job==null)return new NativeCommandConstraintV1("UnknownWorkerFill", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs", 79);
                if(c.Kind==CommandKind.PauseWaterFill) {
                    if(job.Status!=WaterFillStatus.Working)return new NativeCommandConstraintV1("FillNotWorking", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs", 81);return null;
                }
                if(c.Kind==CommandKind.CancelWaterFill) {
                    if(!job.Pending)return new NativeCommandConstraintV1("FillAlreadyTerminal", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs", 84);return null;
                }
                if(s.InventoryCombat)return new NativeCommandConstraintV1("TacticalFillingUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs", 86);
                if(job.Status!=WaterFillStatus.Paused)return new NativeCommandConstraintV1("FillNotPaused", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs", 87);
                if(Hands(c.Actor)<2)return new NativeCommandConstraintV1("TwoHandsRequired", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs", 88);
                if(OrdinaryInventory.Busy(s,c.Actor))return new NativeCommandConstraintV1("WorkerBusy", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs", 89);
                var error=WaterFilling.PrerequisiteConstraintV1(s,c.Actor,job.SourceLotId,job.DestinationId,job.Amount,job.Id);if(error!=null)return error;
                return FillRecordCapacityConstraintV1(s, starting: false);
            }
            return new NativeCommandConstraintV1("UnsupportedFillCommand", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs", 93);
        }

        private static string FillRecordCapacity(Snapshot s, bool starting)
            => FillRecordCapacityFailureV1(s,starting)?.Code;

        private static NativeResolutionFailureV1 FillRecordCapacityFailureV1(Snapshot s, bool starting)
            => FillRecordCapacityConstraintV1(s,starting);

        private static NativeCommandConstraintV1 FillRecordCapacityConstraintV1(Snapshot s, bool starting)
        {
            // Preserve historical profile admission. This opt-in query/execution surface uses
            // the effective snapshot limits, not WorkLedger's larger construction bound.
            if(!ConnectedWorkControlProfile.SelectedFingerprint(s.ContentFingerprint))return null;
            if(starting&&s.WaterFills.Length>=32)return new NativeCommandConstraintV1("FillRecordCapacityReached", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs", 101);
            if(starting&&s.Work.Reservations.Count>=Snapshot.MaxCropWorkRecords)return new NativeCommandConstraintV1("WorkReservationCapacityReached", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs", 102);
            if(s.Work.WorkerIntervals.Count>=Snapshot.MaxCropWorkRecords)return new NativeCommandConstraintV1("WorkBookingCapacityReached", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs", 103);
            return null;
        }

        internal NativeCommandConstraintV1 AssessIntakeConstraintV1(Snapshot s,Command c,out IntakeRecord job)
        {
            job=null;
            var item=c.Kind==CommandKind.StartIntake?s.InventoryLots.SingleOrDefault(x=>x.LotId==c.Target):null;
            if(item==null||item.Nutrition!=NutritionKind.WaterPints)return inventory.AssessIntakeConstraintV1(s,c,out job);
            if(c.Inventory==null||c.Inventory.Amount==default||c.Inventory.Destination!=""||c.Inventory.Handling!=HandlingKind.Pickup||c.X!=0||c.Y!=0)return new NativeCommandConstraintV1("InvalidInventoryRequest", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs", 122);
            var lot=s.Work.Lots.Single(x=>x.Id==c.Target);
            if(!WaterFilling.Accessible(s,c.Actor,lot))return new NativeCommandConstraintV1("InventoryOutOfReach", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs", 124);
            if(c.Inventory.Amount>s.Work.AvailableAmount(lot.Id))return new NativeCommandConstraintV1("InventoryQuantityUnavailable", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs", 125);
            if(s.InventoryCombat)return new NativeCommandConstraintV1("TacticalIntakeNotAdopted", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs", 129);
            if(OrdinaryInventory.Busy(s,c.Actor))return new NativeCommandConstraintV1("WorkerBusy", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs", 130);
            if(!WaterFilling.ReadyForIntake(s,c.Actor,item,lot))return new NativeCommandConstraintV1("IntakeRequiresReadyCustody", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs", 131);
            return null;
        }

        internal NativeCommandConstraintV1 AssessVesselConstraintV1(Snapshot s,Command c)
            =>movable?VesselHandling.AssessConstraintV1(s,c,Hands,null,out _)
                :new NativeCommandConstraintV1("VesselMovementNotSupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs", 109);

        internal NativeCommandConstraintV1 AssessPhysicalInventoryConstraintV1(Snapshot s,Command c,
            out TestOnlyInventoryPolicy.InventoryHandlingFactsV1 facts)
        {
            facts=null;
            var item=c.Kind==CommandKind.PortionInventory?s.InventoryLots.SingleOrDefault(x=>x.LotId==c.Target):null;
            if(item==null||item.Nutrition!=NutritionKind.WaterPints)return inventory.AssessPhysicalInventoryConstraintV1(s,c,out facts);
                    if(c.Inventory==null||c.Inventory.Amount==default||c.Inventory.Destination!=""||c.Inventory.Handling!=HandlingKind.Pickup||c.X!=0||c.Y!=0)return new NativeCommandConstraintV1("InvalidInventoryRequest", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs", 122);
                    var lot=s.Work.Lots.Single(x=>x.Id==c.Target);
                    if(!WaterFilling.Accessible(s,c.Actor,lot))return new NativeCommandConstraintV1("InventoryOutOfReach", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs", 124);
                    if(c.Inventory.Amount>s.Work.AvailableAmount(lot.Id))return new NativeCommandConstraintV1("InventoryQuantityUnavailable", "engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs", 125);
            facts=new TestOnlyInventoryPolicy.InventoryHandlingFactsV1 {Item=item,Lot=lot,Portion=true,
                Location=lot.LocationId,Custodian=lot.CustodianId,Access=item.Access};return null;
        }

        public string Resolve(Snapshot s,Command c)
        => ResolveFailureV1(s,c)?.Code;

        internal NativeResolutionFailureV1 ResolveFailureV1(Snapshot s,Command c)
        {
            if(c.Kind==CommandKind.StartIntake||c.Kind==CommandKind.InterruptIntake) {
                var failure=AssessIntakeConstraintV1(s,c,out var intake);
                if(failure!=null)return failure;
                if(c.Kind==CommandKind.InterruptIntake)OrdinaryInventory.Interrupt(s,intake,IntakeStatus.Interrupted);
                else OrdinaryInventory.StartIntake(s,c.Actor,c.Target,c.Inventory.Amount);
                return null;
            }
            if(c.Kind==CommandKind.HandleVessel)return movable?VesselHandling.ResolveFailureV1(s,c,Hands):NativeResolutionFailureV1.AtOrigin("VesselMovementNotSupported","engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs",109);
            if(c.Kind==CommandKind.EnterInventoryCombat&&s.WaterFills.Any(j=>j.Pending))return NativeResolutionFailureV1.AtOrigin("PendingFillEncounterTransitionUnsupported","engine/com.decennium.foundation/Laboratory/Model/TestOnlyFillingPolicy.cs",110);
            if(IsWaterFillCommand(c.Kind)) {
                NativeResolutionFailureV1 failure=AssessWaterFillFailureV1(s,c,out var job);if(failure!=null)return failure;
                if(c.Kind==CommandKind.StartWaterFill)WaterFilling.Start(s,c.Actor,c.Target,c.Inventory.Destination,c.Inventory.Amount);
                else if(c.Kind==CommandKind.PauseWaterFill)WaterFilling.Pause(s,job);
                else if(c.Kind==CommandKind.CancelWaterFill)WaterFilling.Cancel(s,job);
                else WaterFilling.Resume(s,job);
                return null;
            }
            if(c.Kind==CommandKind.PortionInventory||c.Kind==CommandKind.HandleInventory) {
                var failure=AssessPhysicalInventoryConstraintV1(s,c,out var facts);
                if(failure!=null)return failure;
                TestOnlyInventoryPolicy.CompletePhysicalInventory(s,c,facts);return null;
            }
            return inventory.ResolveFailureV1(s,c);
        }
        public string ValidateState(Snapshot s)=>ValidateFillingState(s,false);
        internal string ValidateFillingState(Snapshot s,bool encounter,bool actorLife=false,bool ordinaryAttack=false,bool posture=false,bool tactical=false,bool conditions=false)
        {
            try {
                var expected=InitialVessels();
                if(!movable&&(s.Vessels.Length!=expected.Length||expected.Any(e=>!s.Vessels.Any(v=>v.Id==e.Id&&v.Profile==e.Profile&&v.OwnerId==e.OwnerId
                    &&v.LocationId==e.LocationId&&v.CustodianId==e.CustodianId))))return "InvalidFixtureVessels";
                if(s.WaterFills.Any(j=>Hands(j.WorkerId)<2))return "InvalidFillingHands";
                string error=movable?VesselHandling.Validate(s,expected,Hands):null;
                return error??inventory.ValidateInventoryState(s,true,movable,encounter,actorLife,ordinaryAttack,posture,tactical,conditions)??WaterFilling.Validate(s);
            } catch(Exception ex) when(ex is ArgumentException||ex is InvalidOperationException||ex is OverflowException){return "InvalidFillingState";}
        }
    }
}
#endif
