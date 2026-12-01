#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        private bool harvestPreservationEnabled;
        private bool harvestPreservationTreatmentEnabled;
        private bool harvestPreservationExposureEnabled;

        /// <summary>Build the explicit schema74 TEST_ONLY witness over the existing finite harvest fixture.
        /// The two-interval workload is harness scaffolding so it remains unfinished at the first
        /// sourced preservation boundary; it is not a crafting duration.</summary>
        public static TestOnlySharedWorldPolicy WithHarvestPreservation(SharedHarvestFixture harvest=null,uint seed=1)
        {
            var policy=WithHarvest(harvest??new SharedHarvestFixture(),seed);
            policy.harvestPreservationEnabled=true;
            using(var sha=SHA256.Create())policy.ContentFingerprint="TEST_ONLY.mgt05a-v1-"
                +string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(policy.ContentFingerprint
                    +"|harvest-preservation-derived-v1|fresh-only-reservation-work-adapter-v1|fixture-work=two-age-intervals"
                    +"|portable-identities=TEST_ONLY.harvest-tray:item,prototype.generic-pound-lot:mass-pound;volume=unknown"))
                    .Select(x=>x.ToString("x2",CultureInfo.InvariantCulture)));
            return policy;
        }

        /// <summary>Builds the explicitly separate schema75 TEST_ONLY closed-container treatment profile.
        /// Schema74 remains byte/fingerprint/behavior compatible and retains its own adapter.</summary>
        public static TestOnlySharedWorldPolicy WithHarvestPreservationTreatment(SharedHarvestFixture harvest=null,uint seed=1)
        {
            var selected=harvest??new SharedHarvestFixture();
            if(selected.SmallFinitePool)throw new ArgumentException("MGT-05B admits only the single existing generic fish-meat unit.",nameof(harvest));
            var policy=WithHarvestPreservation(selected,seed);
            policy.harvestPreservationTreatmentEnabled=true;
            using(var sha=SHA256.Create())policy.ContentFingerprint="TEST_ONLY.mgt05b-v1-"
                +string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(policy.ContentFingerprint
                    +"|schema75|closed-container|generic.ordinary-fish-meat|fresh-or-degraded|whole-available-lot<=10lb"
                    +"|work=1800s|supply=1/2lb|cooking-wisdom-dc10|protection=86400s|terminal-seal"))
                    .Select(x=>x.ToString("x2",CultureInfo.InvariantCulture)));
            return policy;
        }

        /// <summary>Build the schema76 TEST_ONLY exposure/opening profile. Existing schema74/75
        /// factories and their fingerprints remain unchanged.</summary>
        public static TestOnlySharedWorldPolicy WithHarvestPreservationExposure(SharedHarvestFixture harvest=null,uint seed=1)
        {
            var policy=WithHarvestPreservationTreatment(harvest,seed);
            policy.harvestPreservationExposureEnabled=true;
            using(var sha=SHA256.Create())policy.ContentFingerprint="TEST_ONLY.mgt05c-v1-"
                +string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(policy.ContentFingerprint
                    +"|schema76|"+HarvestPreservationExposureFixture.Key))
                    .Select(x=>x.ToString("x2",CultureInfo.InvariantCulture)));
            return policy;
        }

        internal static PortableStorageProfileRecord[] PreservationPortableProfiles()=>new[]{
            new PortableStorageProfileRecord("TEST_ONLY.harvest-tray","item",null),
            new PortableStorageProfileRecord("prototype.generic-pound-lot",SharedHarvestFixture.MaterialUnit,null)
        };

        internal static void InitializePreservationPortableProfiles(Snapshot s)
        {
            if(s.SchemaVersion!=Snapshot.HarvestPreservationSchema)
                throw new ArgumentException("Harvest preservation portable profiles require schema74.");
            s.PortableStorageProfiles=PreservationPortableProfiles();
        }

        internal static string ValidatePreservationPortableProfiles(Snapshot s)
        {
            if(s.SchemaVersion!=Snapshot.HarvestPreservationSchema||!s.TestOnly||s.PortableStorageProfiles==null
                ||s.PortableStorageProfiles.Length!=2)return "HarvestPreservationPortableProfileMismatch";
            var tray=s.PortableStorageProfiles.SingleOrDefault(x=>x.ProfileId=="TEST_ONLY.harvest-tray");
            var pounds=s.PortableStorageProfiles.SingleOrDefault(x=>x.ProfileId=="prototype.generic-pound-lot");
            if(tray==null||tray.QuantityUnitId!="item"||tray.PackedVolumePerUnitCubicFeet.HasValue||tray.MassPerUnitLb.HasValue
                ||tray.AllowedContainedProfileIds.Count!=0||pounds==null
                ||pounds.QuantityUnitId!=SharedHarvestFixture.MaterialUnit||pounds.PackedVolumePerUnitCubicFeet.HasValue
                ||pounds.MassPerUnitLb.HasValue||pounds.AllowedContainedProfileIds.Count!=0)
                return "HarvestPreservationPortableProfileMismatch";
            return null;
        }

        internal static PortableStorageProfileRecord[] HarvestPreservationTreatmentPortableProfiles()=>PreservationPortableProfiles()
            .Concat(new[]{new PortableStorageProfileRecord(HarvestPreservationTreatmentFixture.ContainerProfileId,"item",null)}).ToArray();

        internal static void InitializeHarvestPreservationTreatmentPortableProfiles(Snapshot s)
        {
            if(s.SchemaVersion!=Snapshot.HarvestPreservationTreatmentSchema
                &&s.SchemaVersion!=Snapshot.HarvestPreservationExposureSchema)
                throw new ArgumentException("Harvest treatment portable profiles require schema75 or76.");
            s.PortableStorageProfiles=HarvestPreservationTreatmentPortableProfiles();
        }

        internal static string ValidateHarvestPreservationTreatmentPortableProfiles(Snapshot s)
        {
            if((s.SchemaVersion!=Snapshot.HarvestPreservationTreatmentSchema
                    &&s.SchemaVersion!=Snapshot.HarvestPreservationExposureSchema)||!s.TestOnly||s.PortableStorageProfiles==null
                ||s.PortableStorageProfiles.Length!=3)return "HarvestTreatmentPortableProfileMismatch";
            string[] priorIds={"TEST_ONLY.harvest-tray","prototype.generic-pound-lot"};
            string prior=ValidatePreservationPortableProfiles(new Snapshot{SchemaVersion=Snapshot.HarvestPreservationSchema,
                TestOnly=true,PortableStorageProfiles=s.PortableStorageProfiles.Where(x=>priorIds.Contains(x.ProfileId,StringComparer.Ordinal)).ToArray()});
            var container=s.PortableStorageProfiles.SingleOrDefault(x=>x.ProfileId==HarvestPreservationTreatmentFixture.ContainerProfileId);
            if(prior!=null||container==null||container.QuantityUnitId!="item"||container.PackedVolumePerUnitCubicFeet.HasValue
                ||container.MassPerUnitLb.HasValue||container.AllowedContainedProfileIds.Count!=0)
                return "HarvestTreatmentPortableProfileMismatch";
            return null;
        }

        private static bool HarvestRequirementWorkCommand(CommandKind kind)
            =>kind==CommandKind.StartHarvestRequirementWork||kind==CommandKind.PauseHarvestRequirementWork
                ||kind==CommandKind.ResumeHarvestRequirementWork;

        private static HarvestRequirementWorkRecord ReplaceHarvestRequirementWork(Snapshot s,HarvestRequirementWorkRecord value)
        {
            s.HarvestRequirementWorks=s.HarvestRequirementWorks.Select(x=>x.Id==value.Id?value:x).ToArray();
            return value;
        }

        private static RuleTime AddHarvestRequirementTime(RuleTime first,RuleTime second)
        {
            var sum=new RuleQuantity(first.Numerator,first.Denominator)+new RuleQuantity(second.Numerator,second.Denominator);
            return new RuleTime(sum.Numerator,sum.Denominator);
        }

        private static RuleTime SubtractHarvestRequirementTime(RuleTime first,RuleTime second)
        {
            var difference=new RuleQuantity(first.Numerator,first.Denominator)-new RuleQuantity(second.Numerator,second.Denominator);
            return new RuleTime(difference.Numerator,difference.Denominator);
        }

        private RuleTime HarvestRequirementDuration(Snapshot s,string lotId)
        {
            if(!HarvestPreservationRules.TryProject(s,lotId,out var view))throw new ArgumentException("Unknown harvest preservation lineage.");
            var unit=s.HarvestUnits.Single(x=>x.Id==view.HarvestUnitId);
            return new RuleTime(checked(unit.PreservationIntervalSeconds*2L));
        }

        private static RuleTime? NextHarvestRequirementWorkBoundary(Snapshot s)
        {
            RuleTime? next=null;
            foreach(var job in s.HarvestRequirementWorks.Where(x=>x.Status==HarvestRequirementWorkStatus.Working)) {
                var interval=s.Work.WorkerIntervals.Single(w=>w.JobId==job.Id&&w.Start<=s.RuleClock&&w.End>s.RuleClock);
                if(!next.HasValue||interval.End<next.Value)next=interval.End;
                if(!HarvestPreservationRules.TryProject(s,job.InventoryLotId,out var view))
                    throw new InvalidOperationException("Harvest requirement lineage disappeared.");
                var unit=s.HarvestUnits.Single(x=>x.Id==view.HarvestUnitId);
                RuleTime boundary=unit.OriginAt.AddSeconds(unit.PreservationIntervalSeconds);
                if(boundary>s.RuleClock&&(!next.HasValue||boundary<next.Value))next=boundary;
            }
            return next;
        }

        private string AssessHarvestRequirementWork(Snapshot s,Command c,out HarvestRequirementWorkRecord current,
            out HarvestPreservationView preservation)
        => AssessHarvestRequirementWorkFailureV1(s,c,out current,out preservation)?.Code;

        private NativeResolutionFailureV1 AssessHarvestRequirementWorkFailureV1(Snapshot s,Command c,out HarvestRequirementWorkRecord current,
            out HarvestPreservationView preservation)
        {
            current=null;preservation=null;
            if(!harvestPreservationEnabled||s.SchemaVersion!=Snapshot.HarvestPreservationSchema)return NativeResolutionFailureV1.AtOrigin("HarvestRequirementWorkNotSelected","engine/com.decennium.foundation/Laboratory/Model/SharedHarvestPreservation.cs",160);
            bool start=c.Kind==CommandKind.StartHarvestRequirementWork;
            if((start?c.Inventory==null:c.Inventory!=null)||c.Target==""||c.X!=0||c.Y!=0
                ||c.Combat!=null||c.Advancement!=null||c.Ranged!=null||c.OverwatchRider!=OverwatchRider.None
                ||c.SuppressionFire!=null||c.DefensiveFormation!=null||c.ExpeditionAssignment!=null
                ||c.HarvestSelection!=null||c.MiningSelection!=null||c.ProspectingExposure!=null||c.RouteMappingWork!=null)
                return NativeResolutionFailureV1.AtOrigin("InvalidHarvestRequirementWorkCommand","engine/com.decennium.foundation/Laboratory/Model/SharedHarvestPreservation.cs",166);
            if(s.InventoryCombat)return NativeResolutionFailureV1.AtOrigin("HarvestRequirementWorkDuringCombatUnsupported","engine/com.decennium.foundation/Laboratory/Model/SharedHarvestPreservation.cs",167);
            if(start) {
                if(c.Inventory.Amount==default||c.Inventory.Destination!=""||c.Inventory.Handling!=HandlingKind.Pickup)
                    return NativeResolutionFailureV1.AtOrigin("InvalidHarvestRequirementInput","engine/com.decennium.foundation/Laboratory/Model/SharedHarvestPreservation.cs",170);
                if(s.HarvestRequirementWorks.Any(x=>x.Status==HarvestRequirementWorkStatus.Working
                    ||x.Status==HarvestRequirementWorkStatus.Paused))return NativeResolutionFailureV1.AtOrigin("HarvestRequirementWorkAlreadyOpen","engine/com.decennium.foundation/Laboratory/Model/SharedHarvestPreservation.cs",172);
                if(!HarvestPreservationRules.TryProject(s,c.Target,out preservation))return NativeResolutionFailureV1.AtOrigin("HarvestRequirementNeedsHarvestedMass","engine/com.decennium.foundation/Laboratory/Model/SharedHarvestPreservation.cs",173);
                if(preservation.State!=HarvestPreservationState.Fresh)return NativeResolutionFailureV1.AtOrigin("FreshIngredientRequired","engine/com.decennium.foundation/Laboratory/Model/SharedHarvestPreservation.cs",174);
                var item=s.InventoryLots.Single(x=>x.LotId==c.Target);
                var physical=s.PortableEquipment.Single(x=>x.Id==item.LotId&&x.LinkKind==PortableLinkKind.InventoryLot
                    &&x.LinkedId==item.LotId&&x.MassBasis==PortableMassBasis.GenericPounds);
                if(!PortableEquipmentRules.Accessible(s,c.Actor,physical))return NativeResolutionFailureV1.AtOrigin("InventoryOutOfReach","engine/com.decennium.foundation/Laboratory/Model/SharedHarvestPreservation.cs",178);
                if(!CapableWorker(s,c.Actor))return NativeResolutionFailureV1.AtOrigin("HarvestRequirementWorkerIncapable","engine/com.decennium.foundation/Laboratory/Model/SharedHarvestPreservation.cs",179);
                if(OrdinaryInventory.Busy(s,c.Actor))return NativeResolutionFailureV1.AtOrigin("WorkerBusy","engine/com.decennium.foundation/Laboratory/Model/SharedHarvestPreservation.cs",180);
                if(c.Inventory.Amount>s.Work.AvailableAmount(c.Target))return NativeResolutionFailureV1.AtOrigin("InventoryQuantityUnavailable","engine/com.decennium.foundation/Laboratory/Model/SharedHarvestPreservation.cs",181);
                return null;
            }
            current=s.HarvestRequirementWorks.SingleOrDefault(x=>x.Id==c.Target&&x.WorkerId==c.Actor);
            if(current==null)return NativeResolutionFailureV1.AtOrigin("UnknownHarvestRequirementWork","engine/com.decennium.foundation/Laboratory/Model/SharedHarvestPreservation.cs",185);
            if(c.Kind==CommandKind.PauseHarvestRequirementWork) {
                if(current.Status!=HarvestRequirementWorkStatus.Working)return NativeResolutionFailureV1.AtOrigin("HarvestRequirementWorkNotWorking","engine/com.decennium.foundation/Laboratory/Model/SharedHarvestPreservation.cs",187);
                return null;
            }
            if(current.Status!=HarvestRequirementWorkStatus.Paused)return NativeResolutionFailureV1.AtOrigin("HarvestRequirementWorkNotPaused","engine/com.decennium.foundation/Laboratory/Model/SharedHarvestPreservation.cs",190);
            if(!HarvestPreservationRules.TryProject(s,current.InventoryLotId,out preservation))return NativeResolutionFailureV1.AtOrigin("HarvestRequirementNeedsHarvestedMass","engine/com.decennium.foundation/Laboratory/Model/SharedHarvestPreservation.cs",191);
            if(preservation.State!=HarvestPreservationState.Fresh)return NativeResolutionFailureV1.AtOrigin("FreshIngredientRequired","engine/com.decennium.foundation/Laboratory/Model/SharedHarvestPreservation.cs",192);
            string currentLotId=current.InventoryLotId;
            var bound=s.PortableEquipment.Single(x=>x.Id==currentLotId&&x.LinkKind==PortableLinkKind.InventoryLot
                &&x.LinkedId==currentLotId&&x.MassBasis==PortableMassBasis.GenericPounds);
            if(!PortableEquipmentRules.Accessible(s,c.Actor,bound))return NativeResolutionFailureV1.AtOrigin("InventoryOutOfReach","engine/com.decennium.foundation/Laboratory/Model/SharedHarvestPreservation.cs",196);
            if(!CapableWorker(s,c.Actor))return NativeResolutionFailureV1.AtOrigin("HarvestRequirementWorkerIncapable","engine/com.decennium.foundation/Laboratory/Model/SharedHarvestPreservation.cs",197);
            if(OrdinaryInventory.Busy(s,c.Actor))return NativeResolutionFailureV1.AtOrigin("WorkerBusy","engine/com.decennium.foundation/Laboratory/Model/SharedHarvestPreservation.cs",198);
            string reservationId=current.ReservationId;
            var claim=s.Work.Reservations.Single(x=>x.Id==reservationId);
            if(claim.RemainingAmount!=current.RequiredAmount)return NativeResolutionFailureV1.AtOrigin("HarvestRequirementReservationUnavailable","engine/com.decennium.foundation/Laboratory/Model/SharedHarvestPreservation.cs",201);
            return null;
        }

        private void BookHarvestRequirementWork(Snapshot s,HarvestRequirementWorkRecord job)
        {
            RuleTime end=AddHarvestRequirementTime(s.RuleClock,job.Work.Remaining);
            string intervalId=job.Id+".labor."+(s.Revision+1).ToString(CultureInfo.InvariantCulture);
            s.Work=s.Work.Reserve(job.Id,new[]{new WorkerInterval(intervalId,job.Id,job.WorkerId,s.RuleClock,end)},Array.Empty<ResourceReservation>());
        }

        private void PauseHarvestRequirementWork(Snapshot s,HarvestRequirementWorkRecord job,
            HarvestRequirementWorkStatus status,HarvestRequirementPauseReason reason,ActiveWorkProgress progress=null)
        {
            if(job.Status!=HarvestRequirementWorkStatus.Working)return;
            s.Work=s.Work.CancelFutureWork(job.Id,s.RuleClock);
            ReplaceHarvestRequirementWork(s,job.With(s.RuleClock,progress??job.Work,status,reason));
        }

        private void PauseIncompatibleHarvestRequirementWork(Snapshot s)
        {
            if(!harvestPreservationEnabled)return;
            foreach(var job in s.HarvestRequirementWorks.Where(x=>x.Status==HarvestRequirementWorkStatus.Working).ToArray())
                if(!CapableWorker(s,job.WorkerId))PauseHarvestRequirementWork(s,job,
                    HarvestRequirementWorkStatus.Paused,HarvestRequirementPauseReason.WorkerUnavailable);
        }

        private void CreditHarvestRequirementWork(Snapshot s,RuleTime elapsed)
        {
            if(!harvestPreservationEnabled||elapsed==default)return;
            RuleTime start=SubtractHarvestRequirementTime(s.RuleClock,elapsed);
            foreach(var job in s.HarvestRequirementWorks.Where(x=>x.Status==HarvestRequirementWorkStatus.Working).ToArray()) {
                if(!s.Work.WorkerIntervals.Any(w=>w.JobId==job.Id&&w.Start<=start&&w.End>=s.RuleClock))continue;
                if(!HarvestPreservationRules.TryProject(s,job.InventoryLotId,out var view))
                    throw new InvalidOperationException("Harvest requirement lineage disappeared during work.");
                var unit=s.HarvestUnits.Single(x=>x.Id==view.HarvestUnitId);
                RuleTime boundary=unit.OriginAt.AddSeconds(unit.PreservationIntervalSeconds);
                if(start>=boundary||s.RuleClock>boundary)
                    throw new InvalidOperationException("Fresh-required work crossed its scheduled preservation boundary.");
                ActiveWorkProgress progress=job.Work.Credit(elapsed);
                if(s.RuleClock==boundary)
                    PauseHarvestRequirementWork(s,job,HarvestRequirementWorkStatus.Paused,
                        HarvestRequirementPauseReason.IngredientNotFresh,progress);
                else ReplaceHarvestRequirementWork(s,job.With(s.RuleClock,progress,HarvestRequirementWorkStatus.Working,
                    HarvestRequirementPauseReason.None));
            }
        }

        private string ResolveHarvestRequirementWork(Snapshot s,Command c)
        => ResolveHarvestRequirementWorkFailureV1(s,c)?.Code;

        private NativeResolutionFailureV1 ResolveHarvestRequirementWorkFailureV1(Snapshot s,Command c)
        {
            NativeResolutionFailureV1 failure=AssessHarvestRequirementWorkFailureV1(s,c,out var current,out var preservation);
            if(failure!=null)return failure;
            if(c.Kind==CommandKind.StartHarvestRequirementWork) {
                string id="harvest.requirement."+(s.Revision+1).ToString(CultureInfo.InvariantCulture);
                string reservation=id+".ingredient";
                var progress=new ActiveWorkProgress(new[]{HarvestRequirementDuration(s,c.Target)});
                current=new HarvestRequirementWorkRecord(id,c.Actor,c.Target,reservation,c.Inventory.Amount,
                    HarvestIngredientRequirement.Fresh,HarvestRequirementWorkStatus.Working,
                    HarvestRequirementPauseReason.None,s.RuleClock,s.RuleClock,progress);
                s.Work=s.Work.Reserve(id,Array.Empty<WorkerInterval>(),new[]{new ResourceReservation(reservation,id,c.Target,c.Inventory.Amount)});
                BookHarvestRequirementWork(s,current);
                s.HarvestRequirementWorks=s.HarvestRequirementWorks.Concat(new[]{current}).ToArray();
                return null;
            }
            if(c.Kind==CommandKind.PauseHarvestRequirementWork) {
                PauseHarvestRequirementWork(s,current,HarvestRequirementWorkStatus.Paused,
                    HarvestRequirementPauseReason.Explicit);return null;
            }
            BookHarvestRequirementWork(s,current);
            ReplaceHarvestRequirementWork(s,current.With(s.RuleClock,current.Work,
                HarvestRequirementWorkStatus.Working,HarvestRequirementPauseReason.None));
            return null;
        }
    }
}
#endif
