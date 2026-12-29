#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>First connected exploration/management dispatcher. One persistent world, exact
    /// partial positions and ordinary interval spending; calendar creation is not combat entry.
    /// The fixed two-actor calendar excludes the remote companion at the prepared plot.
    /// Optional explicit combat and research fixtures extend the same dispatcher.</summary>
    public sealed partial class TestOnlySharedWorldPolicy : ICommandPolicy, ICommandInventoryClaims
    {
        private readonly TestOnlyClubAttackPolicy bodies;
        private TestOnlyFillingPolicy inventory = new TestOnlyFillingPolicy(movableVessels: true);
        private readonly TacticalCombatFixture terrain;
        private readonly ConditionCombatFixture conditions;
        private readonly SharedCombatFixture connectedCombat;
        private readonly SupplyCacheFixture supplyCache;
        private SharedFishingTrapFixture fishingTrap;
        private SharedFishingTrapFixture[] fishingTrapProfiles = Array.Empty<SharedFishingTrapFixture>();
        private bool fishingTrapLegacy;
        private bool fishingTrapBaitOnly;
        private bool fishingTrapResponsibilityHandoverEnabled;
        private bool expeditionAssignmentsEnabled;
        private bool cropAssignmentsEnabled;
        private bool cacheExcavationEnabled;
        private bool offCalendarActivityEnabled;
        private bool dodgeActionEnabled;
        private bool readyActionEnabled;
        private ObservationFixture observationFixture;
        private ObservationAlgorithmVersion observationAlgorithmVersion = ObservationAlgorithmVersion.ExactPathIntervalsV2;
        private bool initializationStarted;
        private TestOnlyContentManifest contentManifest;
        private string contentFingerprint;
        private bool firstWorkTendingEnabled;
        public bool TestOnly => true;
        public string ContentFingerprint {
            get=>firstWorkTendingEnabled?CampGreens.FirstWorkFingerprint(contentFingerprint):contentFingerprint;
            private set=>contentFingerprint=value;
        }
        public TestOnlySharedWorldPolicy EnableCampGreensFirstWorkTending()
        {
            if(initializationStarted||firstWorkTendingEnabled)
                throw new InvalidOperationException("Select Camp Greens first-work tending once before initialization.");
            firstWorkTendingEnabled=true;
            return this;
        }
        public TestOnlySharedWorldPolicy(int walkingSpeed = 30, ConditionCombatFixture conditions = null, params TacticalTerrainCell[] terrain)
            :this((SharedCombatFixture)null,walkingSpeed,conditions,terrain) { }
        public TestOnlySharedWorldPolicy(SharedCombatFixture combat,int walkingSpeed = 30, ConditionCombatFixture conditions = null, params TacticalTerrainCell[] terrain)
            :this(combat,(SharedResearchFixture)null,walkingSpeed,conditions,terrain) { }
        public TestOnlySharedWorldPolicy(SharedCombatFixture combat,SharedResearchFixture research,int walkingSpeed = 30, ConditionCombatFixture conditions = null, params TacticalTerrainCell[] terrain)
            :this(combat,research,null,walkingSpeed,conditions,terrain) { }
        public TestOnlySharedWorldPolicy(SharedCombatFixture combat,SharedResearchFixture research,SharedCraftingFixture crafting,int walkingSpeed = 30, ConditionCombatFixture conditions = null, params TacticalTerrainCell[] terrain)
            :this(combat,research,crafting,null,walkingSpeed,conditions,terrain) { }
        public TestOnlySharedWorldPolicy(SharedCombatFixture combat,SharedResearchFixture research,SharedCraftingFixture crafting,SharedRepairFixture repair,int walkingSpeed = 30, ConditionCombatFixture conditions = null, params TacticalTerrainCell[] terrain)
            :this(combat,research,crafting,repair,null,walkingSpeed,conditions,terrain) { }
        public TestOnlySharedWorldPolicy(SharedCombatFixture combat,SharedResearchFixture research,SharedCraftingFixture crafting,SharedRepairFixture repair,SharedManufacturingFixture manufacturing,int walkingSpeed = 30, ConditionCombatFixture conditions = null, params TacticalTerrainCell[] terrain)
            :this(combat,research,crafting,repair,manufacturing,null,walkingSpeed,conditions,terrain) { }
        public TestOnlySharedWorldPolicy(SharedCombatFixture combat,SharedResearchFixture research,SharedCraftingFixture crafting,SharedRepairFixture repair,SharedManufacturingFixture manufacturing,SupplyCacheFixture supplyCache,int walkingSpeed = 30, ConditionCombatFixture conditions = null, params TacticalTerrainCell[] terrain)
            :this(combat,research,crafting,repair,manufacturing,supplyCache,walkingSpeed,conditions,terrain,null) { }
        private TestOnlySharedWorldPolicy(SharedCombatFixture combat,SharedResearchFixture research,SharedCraftingFixture crafting,
            SharedRepairFixture repair,SharedManufacturingFixture manufacturing,SupplyCacheFixture supplyCache,int walkingSpeed,
            ConditionCombatFixture conditions,TacticalTerrainCell[] terrain,SharedWorldConfiguration scenario)
        {
            worldConfiguration=scenario;
            connectedCombat=combat;
            this.supplyCache=supplyCache;
            this.research=research;
            this.crafting=crafting;
            this.repair=repair;
            this.manufacturing=manufacturing;
            if(manufacturing!=null&&(repair==null||research==null||research.WorkerId!=TestOnlyPolicy.CompanionId
                ||!research.RecipeIds.SequenceEqual(manufacturing.RecipeIds,StringComparer.Ordinal)))throw new ArgumentException("Manufacturing requires matching repair and formula recipe profiles.");
            if(repair!=null&&crafting==null)throw new ArgumentException("Repair requires the explicit physical crafting fixture.");
            if(crafting!=null&&combat==null)throw new ArgumentException("Crafting consequences require the explicit calendar host.");
            if(research!=null&&combat==null)throw new ArgumentException("Research requires the explicit connected calendar host.");
            this.conditions = conditions ?? new ConditionCombatFixture();
            this.terrain = new TacticalCombatFixture(new AdditionalTacticalActor(4, combat==null?4:0, walkingSpeed,
                combat?.EnemyHp??26,combat?.EnemyMaximumHp??26), terrain);
            bodies = new TestOnlyClubAttackPolicy(actorHp:crafting?.HeroHp??26,companionHp:crafting?.CompanionHp??26,actorBaseWalkingSpeed: walkingSpeed, companionBaseWalkingSpeed: walkingSpeed,
                tactical: this.terrain, conditions: this.conditions,seed:combat?.Seed??1,
                deferredConditionTargets:scenario?.Actors.Select(x=>x.Id).ToArray());
            ContentFingerprint = (combat==null?"TEST_ONLY.shared-v1-":"TEST_ONLY.connected-v1-") + bodies.ContentFingerprint.Substring("TEST_ONLY.club-v1-".Length);
            if(research!=null)ContentFingerprint=ResearchFingerprint(ContentFingerprint,research);
            if(crafting!=null)ContentFingerprint=CraftingFingerprint(ContentFingerprint,crafting);
            if(repair!=null)ContentFingerprint=RepairFingerprint(ContentFingerprint,repair);
            if(manufacturing!=null)ContentFingerprint=ManufacturingFingerprint(ContentFingerprint,manufacturing);
            if(supplyCache!=null)ContentFingerprint=SupplyCacheFingerprint(ContentFingerprint,supplyCache);
        }
        public TestOnlySharedWorldPolicy(PortableKitFixture portableKit,SharedCombatFixture combat,SupplyCacheFixture supplyCache,
            int walkingSpeed=30,ConditionCombatFixture conditions=null,params TacticalTerrainCell[] terrain)
            :this(combat,null,null,null,null,supplyCache,walkingSpeed,conditions,terrain)
        {
            this.portableKit=portableKit??throw new ArgumentNullException(nameof(portableKit));
            if(combat==null||supplyCache==null||!supplyCache.HasTools||supplyCache.HasKey)
                throw new ArgumentException("Portable kit requires the selected cache and tools, and rejects an unsourced-mass key fixture.");
            ContentFingerprint=PortableEquipmentRules.Fingerprint(ContentFingerprint,portableKit);
        }
        /// <summary>Composed TEST_ONLY profile for shared inventory, physical-cache exploration,
        /// crafting consequences and portable equipment. Existing constructor profiles remain unchanged.</summary>
        public TestOnlySharedWorldPolicy(PortableKitFixture portableKit,SharedCombatFixture combat,
            SharedCraftingFixture crafting,SupplyCacheFixture supplyCache,int walkingSpeed=30,
            ConditionCombatFixture conditions=null,params TacticalTerrainCell[] terrain)
            :this(combat,null,crafting,null,null,supplyCache,walkingSpeed,conditions,terrain)
        {
            this.portableKit=portableKit??throw new ArgumentNullException(nameof(portableKit));
            if(combat==null||crafting==null||supplyCache==null||!supplyCache.HasTools||supplyCache.HasKey)
                throw new ArgumentException("Composed portable crafting profile requires its explicit host, consequence and cache fixtures.");
            ContentFingerprint=PortableEquipmentRules.Fingerprint(ContentFingerprint,portableKit);
        }
        /// <summary>Source-resolved opt-in profile. The legacy schema20 constructor above retains
        /// its original content fingerprint and saved-profile compatibility.</summary>
        public TestOnlySharedWorldPolicy(TestOnlyContentManifest manifest,PortableKitFixture portableKit,SharedCombatFixture combat,SupplyCacheFixture supplyCache,
            int walkingSpeed=30,ConditionCombatFixture conditions=null,params TacticalTerrainCell[] terrain)
            :this(portableKit,combat,supplyCache,walkingSpeed,conditions,terrain)
        {
            BindContentManifest(manifest);
        }
        /// <summary>Extended connected fixture profile binds the same finite manifest while
        /// retaining the exact schema20 simulation path for research, manufacturing and combat.</summary>
        public TestOnlySharedWorldPolicy(TestOnlyContentManifest manifest,PortableKitFixture portableKit,SharedCombatFixture combat,
            SharedResearchFixture research,SharedCraftingFixture crafting,SharedRepairFixture repair,SharedManufacturingFixture manufacturing,
            SupplyCacheFixture supplyCache,int walkingSpeed=30,ConditionCombatFixture conditions=null,params TacticalTerrainCell[] terrain)
            :this(combat,research,crafting,repair,manufacturing,supplyCache,walkingSpeed,conditions,terrain)
        {
            if(portableKit==null)throw new ArgumentNullException(nameof(portableKit));
            this.portableKit=portableKit;
            if(combat==null||supplyCache==null||!supplyCache.HasTools||supplyCache.HasKey)
                throw new ArgumentException("Portable kit requires the selected cache and tools, and rejects an unsourced-mass key fixture.");
            ContentFingerprint=PortableEquipmentRules.Fingerprint(ContentFingerprint,portableKit);
            BindContentManifest(manifest);
        }
        /// <summary>Source-resolved manufacturing profile without unrelated portable-equipment state.</summary>
        public TestOnlySharedWorldPolicy(TestOnlyContentManifest manifest,SharedCombatFixture combat,SharedResearchFixture research,
            SharedCraftingFixture crafting,SharedRepairFixture repair,SharedManufacturingFixture manufacturing,
            int walkingSpeed=30,ConditionCombatFixture conditions=null,params TacticalTerrainCell[] terrain)
            :this(combat,research,crafting,repair,manufacturing,null,walkingSpeed,conditions,terrain)
        {
            BindContentManifest(manifest);
        }
        private void BindContentManifest(TestOnlyContentManifest manifest)
        {
            contentManifest=manifest??throw new ArgumentNullException(nameof(manifest));
            string error=contentManifest.ValidateBindings();
            if(error!=null)throw new ArgumentException(error,nameof(manifest));
            if(research!=null&&research.RecipeIds.Any(id=>!contentManifest.Supports(contentManifest.ResolveSemantic("crafting",id),ContentOperation.FormulaResearch)
                ||!contentManifest.Supports(contentManifest.ResolveSemantic("crafting",id),ContentOperation.FormulaCopy)))
                throw new ArgumentException("Formula recipe profile is absent from the selected content manifest.",nameof(manifest));
            if(manufacturing!=null&&manufacturing.RecipeIds.Any(id=>!contentManifest.Supports(contentManifest.ResolveSemantic("crafting",id),ContentOperation.Manufacture)
                ||!contentManifest.Supports(contentManifest.ResolveSemantic("crafting",id),ContentOperation.UseProducedItem)))
                throw new ArgumentException("Manufacturing recipe profile is absent from the selected content manifest.",nameof(manifest));
            ContentFingerprint=contentManifest.BindFingerprint(ContentFingerprint);
        }
        public static Authority Host() => new Authority("TEST_ONLY.host", new[] { TestOnlyPolicy.ActorId, TestOnlyPolicy.CompanionId, AdditionalTacticalActor.Id }, true, true,
            new[] { TestOnlyPolicy.ActorId, TestOnlyPolicy.CompanionId, AdditionalTacticalActor.Id }, new[] { TestOnlyPolicy.ActorId, TestOnlyPolicy.CompanionId });
        public Snapshot Initial()
        {
            NativeReadInspectionV1.RequireExecution(NativeReadOperationV1.HistoryReplay);
            initializationStarted = true;
            if(contentManifest!=null&&contentManifest.ValidateBindings()!=null)throw new InvalidOperationException("ContentManifestBuildMismatch");
            if(sourceCampfire)return InitialSourceCampfire();
            var s = bodies.Initial(); s.SchemaVersion = SelectedSchema; s.ContentFingerprint = ContentFingerprint;
            s.DeclaredGeometry = declaredGeometry;
            s.Consecration = consecrationDeclaration;
            s.OrdinaryMagic = ordinaryMagicDeclaration;
            var companion = s.Actors.Single(a => a.Id == TestOnlyPolicy.CompanionId); companion.X = 3; companion.Y = 3;
            // The remote worker starts with both hands available. Its supplied Club is on the
            // ground at the plot; the two calendar actors begin holding their one-handed Clubs.
            s.Clubs = s.Clubs.Select(c => c.HeldBy == companion.Id ? new ClubInstance(c.Id, c.ProfileId, c.OwnerId, c.CustodianId, "", 3, 3) : c).ToArray();
            s.Lives = s.Lives.Select(l => l.ActorId == companion.Id ? ActorLifeRules.Record(l.ActorId, ActorLifeRules.Read(l), l.Prone) : l).ToArray();
            AddConfiguredActors(s);
            InitializeCampfireActors(s);
            InitializeHavenBuyer(s);
            InitializeLaterEncounter(s);
            InitializePostRecoveryActor(s);
            InitializeFerryActor(s);
            InitializeReinforcement(s);
            InitializeRetreat(s);
            InitializeReengagement(s);
            InitializeSurpriseEntry(s);
            s.WorldSchedule = new WorldScheduleRecord("world.fixed-calendar", default, campfireAmbush ? CampfireAmbushScenario.Order : new[] { TestOnlyPolicy.ActorId, AdditionalTacticalActor.Id });
            s.WorldIntervals = s.WorldSchedule.Order.Select(a => new WorldIntervalRecord(a, s.WorldSchedule.LatestStart(a, 0))).ToArray();
            if (offCalendarActivityEnabled||s.SchemaVersion>=Snapshot.OffCalendarActivitySchema)
                s.WorldActivityIntervals = s.Actors.Where(a => !s.WorldSchedule.Order.Contains(a.Id)).OrderBy(a => a.Id, StringComparer.Ordinal)
                    .Select(a => new WorldActivityIntervalRecord(s.WorldSchedule.Id, a.Id,
                        WorldActivityIntervalRecord.IndexAt(s.WorldSchedule, s.RuleClock))).ToArray();
            if(connectedCombat!=null)SyncCalendarBodies(s);
            InitializeResearch(s);
            InitializeCrafting(s);
            InitializeRepair(s);
            InitializeResearchStation(s);
            InitializeManufacturing(s);
            InitializeSupplyCache(s);
            if (!connectedFishingTrap) InitializeFishingTrap(s);
            InitializePortableEquipment(s);
            if (connectedFishingTrap) InitializeFishingTrap(s);
            InitializeBuriedCache(s);
            InitializeOrdinaryReceptacles(s);
            InitializeHuntingTrapDevices(s);
            InitializeHarvest(s);
            InitializeMining(s);
            InitializeHavenAppraisal(s);
            InitializeProspecting(s);
            if(s.SchemaVersion>=Snapshot.SharedBonusActionSchema&&s.BonusActions.Length==0)
                s.BonusActions=s.WorldIntervals.Select(x=>new ActorBonusActionRecord(x.ActorId,checked((int)x.LastStart))).ToArray();
            InitializeCharacterAdvancement(s);
            if(harvestPreservationTreatmentEnabled)InitializeHarvestPreservationTreatmentFixture(s);
            InitializeRepeatingCrossbow(s);
            InitializePeriodicRider(s);
            InitializeOverwatchFoundation(s);
            InitializeSoldierInitialLoadout(s);
            InitializeSoldierCharacterBuild(s);
            InitializeOverwatchRuntime(s);
            if (observationFixture != null)
            {
                observationFixture.Initialize(s);
                ObservationRules.Initialize(s, observationFixture);
                InitializeExplorationSearch(s);
                InitializeExplorationHide(s);
            }
            InitializeExpeditionRouteTravel(s);
            InitializeRouteMappingWork(s);
            InitializeRouteReconnaissance(s);
            InitializeDailyProvisioning(s);
            InitializeRestDebt(s);
            InitializeStrainRecovery(s);
            InitializeMoraleRest(s);
            InitializeHavenCare(s);
            InitializeExpeditionPressure(s);
            InitializeExpeditionCampUse(s);
            InitializeExpeditionCampConstruction(s);
            InitializePortableStorage(s);
            InitializeHavenTender(s);
            InitializeHavenMeal(s);
            InitializeExpeditionBill(s);
            if(harvestPreservationEnabled) {
                if(harvestPreservationTreatmentEnabled)InitializeHarvestPreservationTreatmentPortableProfiles(s);
                else InitializePreservationPortableProfiles(s);
            }
            InitializeRecipe347(s);
            InitializeConnectedBloodSpecimen(s);
            InitializeConnectedRecipe4Batch(s);
            InitializeWoundTreatment(s);
            InitializeClericRp(s);
            InitializeClericRepertoire(s);
            InitializeFrightened(s);
            InitializeClericSettlement(s);
            InitializeClericCasting(s);
            InitializeClericLongRest(s);
            InitializePostRecoverySource(s);
            InitializeBishopEntry(s);
            InitializeFerrySource(s);
            InitializeSoldierSniperShot(s);
            if(contentManifest!=null) {
                string bindingError=contentManifest.ValidatePortableSnapshot(s);
                if(bindingError!=null)throw new InvalidOperationException(bindingError);
            }
            return s;
        }
        private static WorldIntervalRecord Interval(Snapshot s, string actor) => s.WorldIntervals.Single(x => x.ActorId == actor);
        private static void SetInterval(Snapshot s, WorldIntervalRecord value) => s.WorldIntervals = s.WorldIntervals.Select(x => x.ActorId == value.ActorId ? value : x).ToArray();
        private static WorldActivityIntervalRecord ActivityInterval(Snapshot s, string actor)
            => s.WorldActivityIntervals.Single(x => x.ActorId == actor);
        private static void SetActivityInterval(Snapshot s, WorldActivityIntervalRecord value)
            => s.WorldActivityIntervals = s.WorldActivityIntervals.Select(x => x.ActorId == value.ActorId ? value : x).ToArray();
        private static void RefreshActivityIntervals(Snapshot s, string deferredActor = null)
        {
            if (s.SchemaVersion < Snapshot.OffCalendarActivitySchema) return;
            foreach (var activity in s.WorldActivityIntervals.ToArray()) {
                long current = WorldActivityIntervalRecord.IndexAt(s.WorldSchedule, s.RuleClock);
                if (activity.ActorId == deferredActor
                    && WorldActivityIntervalRecord.StartAt(s.WorldSchedule, current) == s.RuleClock) continue;
                if (activity.IntervalIndex != current)
                    SetActivityInterval(s, new WorldActivityIntervalRecord(s.WorldSchedule.Id, activity.ActorId, current));
            }
        }
        internal static RuleQuantity ActivityRemaining(Snapshot s, string actor)
        {
            var activity = ActivityInterval(s, actor);
            var allowance = new RuleQuantity(Speed(s, actor)).Scale(activity.DashPaid ? 2 : 1);
            return allowance > activity.MovementSpent ? allowance - activity.MovementSpent : default;
        }
        private static bool ActivityHasLabor(Snapshot s, string actor)
        {
            var activity = ActivityInterval(s, actor);
            RuleTime start = WorldActivityIntervalRecord.StartAt(s.WorldSchedule, activity.IntervalIndex);
            RuleTime end = WorldActivityIntervalRecord.EndAt(s.WorldSchedule, activity.IntervalIndex);
            return WorldActivityValidation.HasActiveLabor(s, actor, start, end);
        }
        private static bool CanContinueActivityLabor(Snapshot s, string actor)
        {
            var activity = ActivityInterval(s, actor);
            if (activity.Action == WorldActionCommitment.None) return true;
            if (activity.Action == WorldActionCommitment.Dash || activity.Action == WorldActionCommitment.Search || activity.Action == WorldActionCommitment.SealTear) return false;
            var prior = s.Work.WorkerIntervals.SingleOrDefault(x => x.Id == activity.ActionReference
                && x.WorkerId == actor && x.End == s.RuleClock);
            return prior != null;
        }
        private static void CommitActivityLabor(Snapshot s, string actor, string workReference)
        {
            if (workReference == "" || !IsOffCalendarActivity(s, actor)) return;
            var activity = ActivityInterval(s, actor);
            SetActivityInterval(s, activity.CommitActiveLabor(workReference));
        }
        private static bool StartsOrResumesActivityWork(Command c)
        {
            switch (c.Kind) {
                case CommandKind.PlantCrop: case CommandKind.TendCrop: case CommandKind.HarvestCrop:
                case CommandKind.HandleInventory: case CommandKind.StartIntake: case CommandKind.StartWaterFill:
                case CommandKind.ResumeWaterFill: case CommandKind.HandleVessel:
                case CommandKind.StartFormulaResearch: case CommandKind.StartFormulaCopy: case CommandKind.ResumeFormulaWork:
                case CommandKind.StartHarvestPreservationTreatment:
                case CommandKind.StartCraftRemedy: case CommandKind.StartToolRepair: case CommandKind.ResumeToolRepair:
                case CommandKind.StartManufacturing: case CommandKind.ResumeManufacturing: case CommandKind.UseAlchemyDose:
                case CommandKind.StartRecipe347: case CommandKind.ResumeRecipe347:
                case CommandKind.StartExpeditionWork: case CommandKind.HandlePortableEquipment: case CommandKind.EquipPortableItem:
                case CommandKind.ResumeCacheExcavation:
                case CommandKind.RemovePortableItem: case CommandKind.OpenPortableContainer: case CommandKind.ClosePortableContainer:
                case CommandKind.StartHarvest: case CommandKind.ResumeHarvest:
                case CommandKind.StartHarvestRequirementWork: case CommandKind.ResumeHarvestRequirementWork:
                case CommandKind.StartMining: case CommandKind.ResumeMining:
                case CommandKind.StartHavenAppraisal: case CommandKind.ResumeHavenAppraisal:
                case CommandKind.StartExpeditionBill: case CommandKind.ResumeExpeditionBill:
                case CommandKind.StartNextCharterPlan: case CommandKind.ResumeNextCharterPlan:
                case CommandKind.StartHavenSale: case CommandKind.ResumeHavenSale:
                case CommandKind.StartProspecting: case CommandKind.ResumeProspecting:
                case CommandKind.StartMiningAssay: case CommandKind.ResumeMiningAssay:
                case CommandKind.StartMineralPreparation: case CommandKind.ResumeMineralPreparation:
                    return true;
                case CommandKind.Interact:
                    return c.X == (int)FishingTrapInteraction.Set || c.X == (int)FishingTrapInteraction.Resume
                        || c.X == (int)FishingTrapInteraction.Retrieve || c.X == (int)FishingTrapInteraction.ResumeRetrieval
                        || c.X == (int)OrdinaryReceptacleInteraction.UnlockWithKey || c.X == (int)OrdinaryReceptacleInteraction.PickWithTools;
                default: return false;
            }
        }
        private static bool IsOffCalendarActivity(Snapshot s, string actor)
            => s.SchemaVersion >= Snapshot.OffCalendarActivitySchema
                && s.WorldActivityIntervals.Any(x => x.ActorId == actor)
                && WorldTiming.ForActor(s, actor) == null;
        private static void SetEdge(Snapshot s, WorldTraversalRecord edge) => s.WorldTraversals = s.WorldTraversals.Select(x => x.ActorId == edge.ActorId ? edge : x).ToArray();
        private static ConditionView View(Snapshot s, string actor) => TestOnlyClubAttackPolicy.ConditionsFor(s, actor).View();
        private static ConditionPermissions Permissions(Snapshot s, string actor)
        {
            var a = s.WorldIntervals.SingleOrDefault(x => x.ActorId == actor);
            // Permission projection asks whether any movement occurred, not its rounded foot count.
            var permissions = View(s, actor).PermissionsForLife(ActorLifeRules.Read(s.Lives.Single(x => x.ActorId == actor)),
                a != null && a.ActionSpent ? 1 : 0, a == null || a.MovementSpent == default ? 0 : 1);
            return SurprisePermissions.Restrict(s, actor, ExpeditionStrainRules.RestrictPermissions(s, actor, permissions));
        }
        private static long Speed(Snapshot s, string actor) => TestOnlyClubAttackPolicy.WalkingSpeed(s, actor);
        internal static RuleQuantity Remaining(Snapshot s, string actor)
        {
            var a = Interval(s, actor); var available = new RuleQuantity(Speed(s, actor)).Scale(a.DashPaid ? 2 : 1);
            return available > a.MovementSpent ? available - a.MovementSpent : default;
        }
        private long CostPerFoot(Snapshot s, WorldTraversalRecord edge) => CostPerFoot(s, edge.ActorId, edge.ToX, edge.ToY);
        private long CostPerFoot(Snapshot s, string actor, int x, int y) => PrototypeTraversal.MovementCost(1, OrdinaryTraversal.Walk,
            terrain: SharedDeclaredGeometry.TerrainAt(s, terrain, x, y), crawling: View(s, actor).Has(ConditionKind.Prone));
        private static bool CapableWorker(Snapshot s, string actor)
        {
            var view = View(s, actor);
            // Supplied ordinary labor requires deliberate bodily activity. No blanket test for
            // "has a condition": poison, invisibility and unrelated sensory clauses do not stop it.
            return ActorLifeRules.CanAct(s, actor) && !ExpeditionStrainRules.Current(s, actor).Incapacitated
                && !view.Unaware && !view.Clauses.Incapacitated && !view.Clauses.Immobile;
        }
        private static int AvailableHands(Snapshot s, string actor) => CampfireMeleeProfile.IsSelected(s)?SourceMeleeFreeHands(s,actor):CampfireGenesisProfile.IsSelected(s)?SourceCampfireHands(s,actor):s.Creatures.Any(x=>x.ActorId==actor) ? 0 : 2 - s.Clubs.Where(c => c.HeldBy == actor).Count()
            - s.RepeatingCrossbows.Where(c => c.HeldBy == actor).Sum(c => c.GripHands)
            - s.PortableEquipment.Where(x=>x.CustodianId==actor&&x.ParentId==""&&x.Placement==PortablePlacement.Carried).Sum(x=>x.HeldHands)
            - (CharacterAdvancementRules.ShieldOccupiesHand(s,actor)?1:0);
        private static int RepeatingCrossbowAttackHands(Snapshot s,string actor,RepeatingCrossbowRecord weapon)
            =>AvailableHands(s,actor)+weapon.GripHands+(CharacterAdvancementRules.ShieldTrainedCrossbowException(s,actor)?1:0);
        private void PauseIncompatibleWork(Snapshot s,bool includeFormula=true)
        {
            foreach (var actor in s.Actors.Where(a => !CapableWorker(s, a.Id))) {
                foreach (var crop in s.Crops.Where(c => c.Tasks.Any(t => t.WorkerId == actor.Id && t.Status == CropWorkStatus.Working)).ToArray()) CampGreens.Pause(s, crop.Id, actor.Id);
                foreach (var fill in s.WaterFills.Where(f => f.WorkerId == actor.Id && f.Status == WaterFillStatus.Working).ToArray()) WaterFilling.Pause(s, fill);
                foreach (var intake in s.Intakes.Where(i => i.ActorId == actor.Id && i.Status == IntakeStatus.Working).ToArray()) OrdinaryInventory.Interrupt(s, intake, IntakeStatus.Interrupted);
            }
            if(includeFormula)PauseIncompatibleFormulaWork(s);
            PauseIncompatibleRemedies(s);
            PauseIncompatibleRepairs(s);
            PauseIncompatibleManufacturing(s);
            PauseIncompatibleRecipe347(s);
            InterruptSupplyCacheAttempts(s);
            InterruptIncompatibleOrdinaryAttempts(s);
            InterruptIncompatibleHuntingTrapActions(s);
            PauseFishingTrapSetupIfIncompatible(s);
            PauseIncompatibleHarvesting(s);
            PauseIncompatibleHarvestRequirementWork(s);
            PauseIncompatibleMining(s);
            ReconcileHavenAppraisal(s);
            ReconcileHavenSale(s);
            ReconcileExpeditionBill(s);
            ReconcileNextCharterPlan(s);
            PauseIncompatibleProspecting(s);
            PauseIncompatibleMiningAssay(s);
            PauseIncompatibleMineralPreparation(s);
            PauseIncompatibleCacheExcavation(s);
            PauseIncompatibleRouteMappingWork(s);
            PauseIncompatibleRouteReconnaissance(s);
            PauseIncompatibleTemporaryCampConstruction(s);
        }
        private static void RefreshIntervals(Snapshot s, string deferredActor = null)
        {
            var schedule = s.WorldSchedule; long slot = schedule.SlotAt(s.RuleClock);
            s.WorldIntervals = s.WorldIntervals.Select(a => {
                if (a.ActorId == deferredActor || WorldTiming.ForActor(s, a.ActorId).Id != schedule.Id) return a;
                long start = schedule.LatestStart(a.ActorId, slot);
                return start == a.LastStart ? a : SourceApproachRefreshInterval(s,a,start);
            }).ToArray();
            s.WorldSchedule = schedule.At(slot);
            if(s.SchemaVersion>=Snapshot.CalendarCombatSchema)SyncCalendarBodies(s);
        }
        private static string AssessDashPayment(Snapshot s, string actor, bool activity)
            => AssessDashPaymentFailureV1(s,actor,activity)?.Code;

        private static NativeResolutionFailureV1 AssessDashPaymentFailureV1(Snapshot s, string actor, bool activity)
            => AssessDashPaymentConstraintV1(s, actor, activity);

        private static NativeCommandConstraintV1 AssessDashPaymentConstraintV1(Snapshot s, string actor, bool activity)
        {
            var strain = ExpeditionStrainRules.Current(s, actor);
            bool paid = activity ? ActivityInterval(s, actor).DashPaid : Interval(s, actor).DashPaid;
            if (paid) return strain.DashProhibited ? new NativeCommandConstraintV1("ExpeditionStrainPreventsDash", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 417) : null;
            if (activity && ActivityHasLabor(s, actor)) return new NativeCommandConstraintV1("OffCalendarLaborOverlapsActivity", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 418);
            if (activity ? ActivityInterval(s, actor).Action != WorldActionCommitment.None : Interval(s, actor).ActionSpent)
                return new NativeCommandConstraintV1("ActionAlreadySpent", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 420);
            if (ExpeditionStrainRules.DashLocked(s, actor)) return new NativeCommandConstraintV1("ExpeditionStrainDashLocked", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 421);
            if (strain.DashProhibited) return new NativeCommandConstraintV1("ExpeditionStrainPreventsDash", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 422);
            if (!Permissions(s, actor).Dash) return new NativeCommandConstraintV1("ConditionPreventsDash", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 423);
            return null;
        }
        private static string PayRun(Snapshot s, string actor)
        => PayRunFailureV1(s,actor)?.Code;

        private static NativeResolutionFailureV1 PayRunFailureV1(Snapshot s, string actor)
        {
            NativeResolutionFailureV1 failure = AssessDashPaymentFailureV1(s, actor, false);
            if (failure != null || Interval(s, actor).DashPaid) return failure;
            SetInterval(s, Interval(s, actor).PayDash());
            NativeExecutionCaptureV1.Record(s,actor,NativeExecutionEventKindV1.Action,new RuleQuantity(1));
            NativeExecutionCaptureV1.Record(s,actor,NativeExecutionEventKindV1.Dash,new RuleQuantity(1));
            ExpeditionStrainRules.RecordDash(s, actor, s.Revision + 1);
            return null;
        }
        private static string PayActivityDash(Snapshot s, string actor, string commandId, long commandRevision)
        => PayActivityDashFailureV1(s,actor,commandId,commandRevision)?.Code;

        private static NativeResolutionFailureV1 PayActivityDashFailureV1(Snapshot s, string actor, string commandId, long commandRevision)
        {
            NativeResolutionFailureV1 failure = AssessDashPaymentFailureV1(s, actor, true);
            var activity = ActivityInterval(s, actor);
            if (failure != null || activity.DashPaid) return failure;
            SetActivityInterval(s, activity.PayDash(commandId, commandRevision));
            NativeExecutionCaptureV1.Record(s,actor,NativeExecutionEventKindV1.Action,new RuleQuantity(1));
            NativeExecutionCaptureV1.Record(s,actor,NativeExecutionEventKindV1.Dash,new RuleQuantity(1));
            ExpeditionStrainRules.RecordDash(s, actor, commandRevision);
            return null;
        }
        private static CommandReceipt TraversalInstructionReceipt(Snapshot s, WorldTraversalRecord edge)
        {
            var receipt = s.Receipts.SingleOrDefault(x => x.Revision == edge.StartedRevision);
            if (receipt == null) return null;
            Command command;
            try { command = CommandHistory.Read(receipt); }
            catch (ArgumentException) { return null; }
            return command.Actor == edge.ActorId && command.Kind == CommandKind.BeginWorldStep && command.Target == "run"
                ? receipt : null;
        }
        private void ReconcileTraversal(Snapshot s)
        {
            foreach (var edge in s.WorldTraversals.Where(x => x.Status != WorldTraversalStatus.Suspended).ToArray()) {
                bool scheduled=WorldTiming.ForActor(s, edge.ActorId)!=null;
                bool offCalendar=IsOffCalendarActivity(s,edge.ActorId);
                var activity = offCalendar ? ActivityInterval(s, edge.ActorId) : null;
                bool needsFreshDash=edge.Running&&offCalendar&&!activity.DashPaid;
                if (needsFreshDash && s.RuleClock == WorldActivityIntervalRecord.StartAt(s.WorldSchedule, activity.IntervalIndex)) {
                    bool blocked = WorldSpatialQueries.Step(s, edge.ActorId, edge.FromX, edge.FromY, edge.ToX, edge.ToY,
                        false, false, (x, y) => WorldWalkable(s, x, y)) != SpatialStepFailure.None;
                    if (blocked || !Permissions(s, edge.ActorId).VoluntarySpeed || Speed(s, edge.ActorId) == 0) {
                        SetEdge(s, edge.With(edge.DistanceFeet, WorldTraversalStatus.Suspended));
                        continue;
                    }
                    var instruction = TraversalInstructionReceipt(s, edge);
                    string paymentError = instruction == null ? "TraversalInstructionMissing"
                        : PayActivityDash(s, edge.ActorId, instruction.Id, instruction.Revision);
                    if (paymentError != null || ActivityRemaining(s, edge.ActorId) == default) {
                        SetEdge(s, edge.With(edge.DistanceFeet, WorldTraversalStatus.Suspended));
                        continue;
                    }
                    needsFreshDash = false;
                }
                bool cannotDash=edge.Running&&(!Permissions(s,edge.ActorId).Dash
                    ||scheduled&&PayRun(s,edge.ActorId)!=null||!scheduled&&!offCalendar);
                bool noMovement=scheduled?Remaining(s,edge.ActorId)==default
                    :offCalendar?ActivityRemaining(s,edge.ActorId)==default:false;
                if (!Permissions(s, edge.ActorId).VoluntarySpeed || Speed(s, edge.ActorId) == 0 || cannotDash
                    || ReengagementTraversalObstruction(s, edge) != null)
                    SetEdge(s, edge.With(edge.DistanceFeet, WorldTraversalStatus.Suspended));
                else SetEdge(s, edge.With(edge.DistanceFeet, needsFreshDash||noMovement
                    ? WorldTraversalStatus.WaitingForRefresh : WorldTraversalStatus.Moving));
            }
            ReconcileFrightenedTraversal(s);
        }
        private static RuleTime? NextConditionDeadline(Snapshot s)
        {
            var values = s.Conditions.Select(j => ConditionResolutionScope.Read(j).Ledger).SelectMany(l => l.Applications.Where(x => !x.EndedAt.HasValue).Select(x => x.Application.Expires)
                .Concat(l.Immunities.Where(x => !x.EndedAt.HasValue).Select(x => x.Grant.Expires))).Where(x => x.HasValue && x.Value.Time > s.RuleClock).Select(x => x.Value.Time).ToArray();
            return values.Length == 0 ? (RuleTime?)null : values.Min();
        }
        private string AdvanceTo(Snapshot s, RuleTime target, bool exitAfterSlot=false, Command initiating=null, ManufacturingAdvanceRecord continuation=null)
        => AdvanceToFailureV1(s,target,exitAfterSlot,initiating,continuation)?.Code;

        private NativeResolutionFailureV1 AdvanceToFailureV1(Snapshot s, RuleTime target, bool exitAfterSlot=false, Command initiating=null, ManufacturingAdvanceRecord continuation=null)
        {
            NativeReadInspectionV1.RequireExecution(NativeReadOperationV1.DeadlineAdvancement);
            if (target <= s.RuleClock) throw new ArgumentException("Positive shared advance required.");
            if (s.InventoryCombat && s.Reinforcement?.Pending == true && ReinforcementEdge(s) != null
                && initiating?.Kind != CommandKind.EndRegularTurn && initiating?.Kind != CommandKind.EndFixedEncounter)
                return NativeResolutionFailureV1.AtOrigin("ReinforcementApproachRequiresTacticalEnd","engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs",499);
            int subevent = 0;
            while (s.RuleClock < target) {
                ReconcileRouteTravel(s); ReconcileTraversal(s); ReconcileReinforcement(s, initiating);
                ReconcileShortRest(s, initiating);
                ReconcileClericLongRestAccess(s, initiating);
                RuleTime segmentStart = s.RuleClock; RuleTime next = target;
                var poisonDue=SourcePoisonRules.NextBoundary(s);if(poisonDue.HasValue&&poisonDue.Value<next)next=poisonDue.Value;
                var preparationDue=s.SourcePoison?.Active?.ScheduledEnd;if(preparationDue.HasValue&&preparationDue.Value<next)next=preparationDue.Value;
                var groundDue=NextConsecrationBoundary(s);if(groundDue.HasValue&&groundDue.Value<next)next=groundDue.Value;
                var sealDue=NextFerrySealBoundary(s);if(sealDue.HasValue&&sealDue.Value<next)next=sealDue.Value;
                var castingDue=NextCastingBoundary(s); if(castingDue.HasValue&&castingDue.Value<next)next=castingDue.Value;
                var searchDue = s.ExplorationSearch?.Pending?.DueAt;
                if (searchDue.HasValue && searchDue.Value > segmentStart && searchDue.Value < next) next = searchDue.Value;
                var hideDue = s.ExplorationHide?.Pending?.DueAt;
                if (hideDue.HasValue && hideDue.Value > segmentStart && hideDue.Value < next) next = hideDue.Value;
                var bufferDeadline = NextConsumeDecayDeadline(s);
                if (bufferDeadline.HasValue && bufferDeadline.Value < next) next = bufferDeadline.Value;
                var treatment = WoundTreatmentStation.Active(s);
                if (treatment != null && treatment.DueAt < next) next = treatment.DueAt;
                var shortRest = ShortRestBerth.Active(s);
                if (shortRest != null && shortRest.DueAt < next) next = shortRest.DueAt;
                var condition = NextConditionDeadline(s); if (condition.HasValue && condition.Value < next) next = condition.Value;
                var fearRepeat = NextFrightenedRepeatDeadline(s); if (fearRepeat.HasValue && fearRepeat.Value < next) next = fearRepeat.Value;
                var readyExpiry=NextReadyActionExpiry(s);if(readyExpiry.HasValue&&readyExpiry.Value<next)next=readyExpiry.Value;
                var periodic = NextPeriodicMarker(s); if(periodic.HasValue&&periodic.Value<next)next=periodic.Value;
                var formula = NextFormulaBoundary(s); if (formula.HasValue && formula.Value < next) next = formula.Value;
                var dying = NextDyingMarker(s); if(dying.HasValue&&dying.Value<next)next=dying.Value;
                var remedy = NextRemedyBoundary(s); if(remedy.HasValue&&remedy.Value<next)next=remedy.Value;
                var repairBoundary = NextRepairBoundary(s); if(repairBoundary.HasValue&&repairBoundary.Value<next)next=repairBoundary.Value;
                var manufacturingBoundary=NextManufacturingBoundary(s);if(manufacturingBoundary.HasValue&&manufacturingBoundary.Value<next)next=manufacturingBoundary.Value;
                var recipe347Boundary=NextRecipe347Boundary(s);if(recipe347Boundary.HasValue&&recipe347Boundary.Value<next)next=recipe347Boundary.Value;
                var cacheBoundary=NextSupplyCacheBoundary(s);if(cacheBoundary.HasValue&&cacheBoundary.Value<next)next=cacheBoundary.Value;
                var excavationBoundary=NextCacheExcavationBoundary(s);if(excavationBoundary.HasValue&&excavationBoundary.Value<next)next=excavationBoundary.Value;
                var receptacleBoundary=NextOrdinaryReceptacleBoundary(s);if(receptacleBoundary.HasValue&&receptacleBoundary.Value<next)next=receptacleBoundary.Value;
                var huntingTrapBoundary=NextHuntingTrapActionBoundary(s);if(huntingTrapBoundary.HasValue&&huntingTrapBoundary.Value<next)next=huntingTrapBoundary.Value;
                var trapBoundary=NextFishingTrapBoundary(s);if(trapBoundary.HasValue&&trapBoundary.Value<next)next=trapBoundary.Value;
                var harvestBoundary=NextHarvestBoundary(s);if(harvestBoundary.HasValue&&harvestBoundary.Value<next)next=harvestBoundary.Value;
                var harvestRequirementBoundary=NextHarvestRequirementWorkBoundary(s);
                if(harvestRequirementBoundary.HasValue&&harvestRequirementBoundary.Value<next)next=harvestRequirementBoundary.Value;
                var harvestTreatmentBoundary=NextHarvestPreservationTreatmentBoundary(s);
                if(harvestTreatmentBoundary.HasValue&&harvestTreatmentBoundary.Value<next)next=harvestTreatmentBoundary.Value;
                var harvestCoverageBoundary=HarvestPreservationRules.NextCoverageBoundary(s);
                if(harvestCoverageBoundary.HasValue&&harvestCoverageBoundary.Value<next)next=harvestCoverageBoundary.Value;
                var miningBoundary=NextMiningBoundary(s);if(miningBoundary.HasValue&&miningBoundary.Value<next)next=miningBoundary.Value;
                var appraisalBoundary=NextAppraisalBoundary(s);if(appraisalBoundary.HasValue&&appraisalBoundary.Value<next)next=appraisalBoundary.Value;
                var saleBoundary=NextHavenSaleBoundary(s);if(saleBoundary.HasValue&&saleBoundary.Value<next)next=saleBoundary.Value;
                var billBoundary=NextExpeditionBillBoundary(s);if(billBoundary.HasValue&&billBoundary.Value<next)next=billBoundary.Value;
                var planBoundary=NextCharterPlanBoundary(s);if(planBoundary.HasValue&&planBoundary.Value<next)next=planBoundary.Value;
                var attemptBoundary=NextCharterAttemptBoundary(s);if(attemptBoundary.HasValue&&attemptBoundary.Value<next)next=attemptBoundary.Value;
                var prospectingBoundary=NextProspectingBoundary(s);if(prospectingBoundary.HasValue&&prospectingBoundary.Value<next)next=prospectingBoundary.Value;
                var miningAssayBoundary=NextMiningAssayBoundary(s);if(miningAssayBoundary.HasValue&&miningAssayBoundary.Value<next)next=miningAssayBoundary.Value;
                var mineralPreparationBoundary=NextMineralPreparationBoundary(s);if(mineralPreparationBoundary.HasValue&&mineralPreparationBoundary.Value<next)next=mineralPreparationBoundary.Value;
                var tacticalFeatureBoundary=SoldierTacticalFeatures.NextDeadline(s);if(tacticalFeatureBoundary.HasValue&&tacticalFeatureBoundary.Value<next)next=tacticalFeatureBoundary.Value;
                var routeBoundary=NextRouteTravelBoundary(s);if(routeBoundary.HasValue&&routeBoundary.Value<next)next=routeBoundary.Value;
                var pressureBoundary=NextExpeditionPressureBoundary(s) ?? NextLocalRetreatPressureBoundary(s);
                if(pressureBoundary.HasValue&&pressureBoundary.Value<next)next=pressureBoundary.Value;
                var campUseBoundary=NextCampUseBoundary(s);if(campUseBoundary.HasValue&&campUseBoundary.Value<next)next=campUseBoundary.Value;
                var campConstructionBoundary=NextTemporaryCampConstructionBoundary(s);if(campConstructionBoundary.HasValue&&campConstructionBoundary.Value<next)next=campConstructionBoundary.Value;
                var routeMappingWorkBoundary=NextRouteMappingWorkBoundary(s);if(routeMappingWorkBoundary.HasValue&&routeMappingWorkBoundary.Value<next)next=routeMappingWorkBoundary.Value;
                var routeReconnaissanceBoundary=NextRouteReconnaissanceBoundary(s);if(routeReconnaissanceBoundary.HasValue&&routeReconnaissanceBoundary.Value<next)next=routeReconnaissanceBoundary.Value;
                var provisioningBoundary=NextProvisioningBoundary(s);if(provisioningBoundary.HasValue&&provisioningBoundary.Value<next)next=provisioningBoundary.Value;
                var restDebtBoundary=NextRestDebtBoundary(s);if(restDebtBoundary.HasValue&&restDebtBoundary.Value<next)next=restDebtBoundary.Value;
                var moraleRestBoundary=NextMoraleRestBoundary(s);if(moraleRestBoundary.HasValue&&moraleRestBoundary.Value<next)next=moraleRestBoundary.Value;
                var havenCareBoundary=NextHavenCareBoundary(s);if(havenCareBoundary.HasValue&&havenCareBoundary.Value<next)next=havenCareBoundary.Value;
                var active = s.WorldTraversals.Where(x => x.Status != WorldTraversalStatus.Suspended).ToArray();
                // Stationary, living actors have no per-Start event here. The arithmetic cursor
                // skips empty intervals; active movement must visit its real budget boundaries.
                if (active.Length != 0 || s.InventoryCombat || s.Encounter!=null&&s.Lives.Any(x=>x.Hp==0&&!x.Stable&&!x.Dead&&x.UsesDeathSaves)) {
                    var boundary = s.WorldSchedule.Start(checked(s.WorldSchedule.ProcessedSlot + 1)); if (boundary < next) next = boundary;
                }
                var laterEpoch = s.FerryWraith?.Admission?.Epoch ?? s.PostRecoveryEncounter?.Admission?.Epoch ?? s.Reinforcement?.Admission?.Phase.Epoch ?? s.LaterEncounter?.Entry?.Epoch;
                if (laterEpoch != null && (s.InventoryCombat || active.Any(edge => laterEpoch.Order.Contains(edge.ActorId)))) {
                    var boundary = laterEpoch.Start(checked(laterEpoch.ProcessedSlot + 1));
                    if (boundary < next) next = boundary;
                }
                foreach (var activity in s.WorldActivityIntervals) {
                    var boundary = WorldActivityIntervalRecord.EndAt(s.WorldSchedule, activity.IntervalIndex);
                    var horizon = target < boundary ? target : boundary;
                    bool activeOffCalendarWork = horizon > s.RuleClock
                        && (s.Work.WorkerIntervals.Any(w => w.WorkerId == activity.ActorId && w.Start < horizon && w.End > s.RuleClock
                            && !WoundTreatmentStation.PatientOccupancy(s, w) && !ShortRestBerth.RestOccupancy(s, w) && !ClericLongRestProfile.RestOccupancy(s, w))
                            || WorldActivityValidation.ActiveLaborReference(s, activity.ActorId, s.RuleClock, horizon) != "");
                    if ((active.Any(e => e.ActorId == activity.ActorId && e.Status == WorldTraversalStatus.Moving)
                        || activeOffCalendarWork) && boundary > s.RuleClock && boundary < next) next = boundary;
                    var nextWorkStart = s.Work.WorkerIntervals.Where(w => w.WorkerId == activity.ActorId
                        && w.Start > s.RuleClock && w.Start < next).Select(w => w.Start).DefaultIfEmpty(next).Min();
                    if (nextWorkStart < next) next = nextWorkStart;
                }
                foreach (var activity in s.WorldActivityIntervals.Where(x => x.DashPaid
                    && WorldActivityValidation.HasActiveLabor(s, x.ActorId, segmentStart, next)))
                    throw new InvalidOperationException("OffCalendarActionAlreadySpent");
                var activityLabor = s.WorldActivityIntervals.ToDictionary(x => x.ActorId,
                    x => WorldActivityValidation.ActiveLaborReference(s, x.ActorId, segmentStart, next), StringComparer.Ordinal);
                var observationSegments = new System.Collections.Generic.List<ObservationMovementSegment>();
                WorldTraversalRecord stagedPressureArrival = null;
                WorldTraversalRecord charterArrival = null;
                WorldTraversalRecord laterArrival = null;
                WorldTraversalRecord postRecoveryArrival = null;
                WorldTraversalRecord ferryArrival = null;
                WorldTraversalRecord bishopDeparture = null;
                WorldTraversalRecord reinforcementArrival = null;
                WorldTraversalRecord reengagementArrival = null;
                RuleQuantity reengagementDistance = default;
                bool completedPressureRetreat = false;
                foreach (var edge in active.Where(x => x.Status == WorldTraversalStatus.Moving)) {
                    long multiplier = CostPerFoot(s, edge); var distance = new RuleQuantity(5) - edge.DistanceFeet;
                    bool scheduled=WorldTiming.ForActor(s, edge.ActorId)!=null;
                    if(scheduled||IsOffCalendarActivity(s,edge.ActorId)) {
                        var available=scheduled?Remaining(s,edge.ActorId):ActivityRemaining(s,edge.ActorId);
                        var remaining = available.Scale(1, multiplier); if (remaining < distance) distance = remaining;
                    }
                    var duration = distance.Scale(6 * multiplier, checked(Speed(s, edge.ActorId) * (edge.Running ? 2 : 1)));
                    var end = CampGreens.Add(s.RuleClock, new RuleTime(duration.Numerator, duration.Denominator)); if (end < next) next = end;
                }
                next = BoundFrightenedTraversal(s, next, out var fearSuspensions);
                var beforeSightBoundary=next;
                next=BoundSourceApproachSight(s,next,out var approachSightDue);
                if(next==s.RuleClock&&approachSightDue.Length>0) {
                    if(ProcessSourceApproachSightBoundary(s,initiating,approachSightDue))return null;
                    next=beforeSightBoundary;
                }
                if (next == s.RuleClock) {
                    foreach (string actor in fearSuspensions) {
                        var edge = s.WorldTraversals.Single(x => x.ActorId == actor);
                        SetEdge(s, edge.With(edge.DistanceFeet, WorldTraversalStatus.Suspended));
                    }
                    continue;
                }
                bool reinforcementEndRound = AtReinforcementEndRound(s, initiating, next, target);
                bool retreatEndRound = AtRetreatSettlement(s, initiating, next, target);
                var elapsed = CampGreens.Subtract(next, s.RuleClock);
                foreach (var edge in active.Where(x => x.Status == WorldTraversalStatus.Moving)) {
                    var priorDistance = edge.DistanceFeet;
                    long multiplier = CostPerFoot(s, edge);
                    var distance = new RuleQuantity(elapsed.Numerator, elapsed.Denominator).Scale(checked(Speed(s, edge.ActorId) * (edge.Running ? 2 : 1)), 6 * multiplier);
                    bool scheduled=WorldTiming.ForActor(s, edge.ActorId)!=null;
                    if(scheduled)SetInterval(s, Interval(s, edge.ActorId).Spend(distance.Scale(multiplier)));
                    else if(IsOffCalendarActivity(s,edge.ActorId))SetActivityInterval(s,ActivityInterval(s,edge.ActorId).Spend(distance.Scale(multiplier)));
                    if(scheduled||IsOffCalendarActivity(s,edge.ActorId))
                        NativeExecutionCaptureV1.Record(s,edge.ActorId,NativeExecutionEventKindV1.MovementFeet,distance.Scale(multiplier));
                    var progress = edge.DistanceFeet + distance;
                    if (distance > default(RuleQuantity)) observationSegments.Add(new ObservationMovementSegment(edge, priorDistance, progress));
                    if(distance>default(RuleQuantity)) {
                        CharacterAdvancementRules.MarkMoved(s,edge.ActorId);
                        CreditCharterMovement(s,edge,elapsed);
                    }
                    if (progress == new RuleQuantity(5)) {
                        if (BishopDepartureEdge(edge)) bishopDeparture = edge;
                        if (s.CharterAttempt != null && IsCharterEdge(s.CharterAttempt, edge)) charterArrival = edge;
                        if (IsLaterApproach(s, edge)) laterArrival = edge;
                        if (IsPostRecoveryApproach(s, edge)) postRecoveryArrival = edge;
                        if (IsFerryApproach(s, edge)) ferryArrival = edge;
                        if (IsReengagementEdge(s, edge)) {
                            reengagementArrival = edge;
                            reengagementDistance = progress;
                        }
                        if (s.Reinforcement?.Pending == true && s.Reinforcement.OwnsApproach(edge))
                            reinforcementArrival = edge;
                        bool pressureArrival = IsPressureHavenArrival(s, edge);
                        if (pressureArrival) stagedPressureArrival = edge;
                        else {
                            var actor = s.Actors.Single(a => a.Id == edge.ActorId); actor.X = edge.ToX; actor.Y = edge.ToY;
                            RecordHideRelocation(s, edge, next, initiating);
                            s.Clubs = s.Clubs.Select(c => c.HeldBy == actor.Id ? new ClubInstance(c.Id, c.ProfileId, c.OwnerId, c.CustodianId, c.HeldBy, actor.X, actor.Y) : c).ToArray();
                            completedPressureRetreat |= IsPressureRetreatDeparture(s, edge.ActorId,
                                edge.FromX, edge.FromY, edge.ToX, edge.ToY);
                        }
                        NativeResolutionFailureV1 trapError=QueueHuntingTrapEntryFailureV1(s,edge.ActorId,"world."+Number(edge.StartedRevision),HuntingTrapEntryKind.ExplorationStep,
                            edge.ToX,edge.ToY,s.Revision+1,next);
                        if(trapError!=null)return (trapError)?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
                        s.WorldTraversals = s.WorldTraversals.Where(x => x.ActorId != edge.ActorId).ToArray();
                        NativeExecutionCaptureV1.Record(s,edge.ActorId,NativeExecutionEventKindV1.WorldEdgeCompleted,new RuleQuantity(1));
                    } else SetEdge(s, edge.With(progress, fearSuspensions.Contains(edge.ActorId)
                        ? WorldTraversalStatus.Suspended : edge.Status));
                }
                var carriedLater = laterArrival == null ? null : Interval(s, laterArrival.ActorId);
                if (laterArrival != null && initiating?.Kind != CommandKind.AdvanceClock)
                    return (NativeResolutionFailureV1.AtOrigin("LaterEncounterRequiresExplicitClockAdvance","engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs",666))?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
                if (reengagementArrival != null && initiating?.Kind != CommandKind.AdvanceClock)
                    return (NativeResolutionFailureV1.AtOrigin("ReengagementRequiresExplicitClockAdvance","engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs",668))?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
                if (postRecoveryArrival != null && initiating?.Kind != CommandKind.AdvanceClock)
                    return (NativeResolutionFailureV1.AtOrigin("PostRecoveryRequiresExplicitClockAdvance","engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs",670))?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
                if (ferryArrival != null && initiating?.Kind != CommandKind.AdvanceClock)
                    return (NativeResolutionFailureV1.AtOrigin("FerryRequiresExplicitClockAdvance","engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs",672))?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
                int reengagementMarker = reengagementArrival == null ? -1 : ReengagementHeroMarker(s, next);
                var routeProgressBefore = s.RouteTravels.Where(x => x.Status == ExpeditionRouteTravelStatus.Moving)
                    .ToDictionary(x => x.StartedRevision, x => x.Progress);
                NativeResolutionFailureV1 routeTrapError=AdvanceRouteTravelFailureV1(s,elapsed,next);if(routeTrapError!=null)return (routeTrapError)?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
                observationSegments.AddRange(RouteObservationSegments(s, routeProgressBefore));
                ObservationRules.ProcessWorldTraversalSegments(s, observationSegments, segmentStart, next, s.Revision + 1,
                    observationAlgorithmVersion);
                // Existing procedures own crop/food/water completion and their local ordering.
                // Movement duration was bounded before their advance, so they cannot over-credit it.
                long previousSlot=s.WorldSchedule.ProcessedSlot;
                SettleCastingTime(s,segmentStart,next,initiating);
                SettleSourceBlessingTime(s,segmentStart,next,initiating);
                var ready = new System.Collections.Generic.List<string>();
                var routeMappingReady = new System.Collections.Generic.List<string>();
                var routeReconnaissanceReady = new System.Collections.Generic.List<string>();
                var repairsReady = new System.Collections.Generic.List<string>();
                var campConstructionReady = new System.Collections.Generic.List<string>();
                var manufacturingReady = new System.Collections.Generic.List<string>();
                var recipe347Ready = new System.Collections.Generic.List<string>();
                if(connectedCombat==null) {
                    if(harvestFixture!=null||miningFixture!=null||prospectingFixture!=null||routeMappingWorkFixture!=null||routeReconnaissanceFixture!=null||expeditionCampConstructionProfile!=null)OrdinaryInventory.AdvanceTo(s,next,world=>{
                        TestOnlyClubAttackPolicy.AdvanceConditions(world,"."+(++subevent).ToString(CultureInfo.InvariantCulture),
                            onlyAtExpiry:s.SchemaVersion>=Snapshot.ExpeditionRouteSchema||miningFixture!=null||prospectingFixture!=null);
                        PauseIncompatibleHarvesting(world);PauseIncompatibleMining(world);PauseIncompatibleProspecting(world);PauseIncompatibleMiningAssay(world);PauseIncompatibleMineralPreparation(world);PauseIncompatibleRouteMappingWork(world);PauseIncompatibleRouteReconnaissance(world);PauseIncompatibleTemporaryCampConstruction(world);
                    },(world,elapsedWork)=>{CreditHarvestWork(world,elapsedWork,initiating);CreditHarvestRequirementWork(world,elapsedWork);CreditHarvestPreservationTreatment(world,elapsedWork);CreditMiningWork(world,elapsedWork);CreditHavenAppraisal(world,elapsedWork);CreditHavenSaleWork(world,elapsedWork);CreditExpeditionBill(world,elapsedWork);CreditNextCharterPlan(world,elapsedWork);CreditProspectingWork(world,elapsedWork);CreditMiningAssayWork(world,elapsedWork);CreditMineralPreparationWork(world,elapsedWork);CreditRouteMappingWork(world,elapsedWork,initiating,routeMappingReady);CreditRouteReconnaissance(world,elapsedWork,routeReconnaissanceReady);CreditTemporaryCampConstruction(world,elapsedWork,campConstructionReady);});
                    else {
                        OrdinaryInventory.AdvanceTo(s, next);
                        TestOnlyClubAttackPolicy.AdvanceConditions(s, "." + (++subevent).ToString(CultureInfo.InvariantCulture),
                            onlyAtExpiry:s.SchemaVersion>=Snapshot.ExpeditionRouteSchema);
                    }
                } else {
                    OrdinaryInventory.AdvanceTo(s,next,world=> {
                        TestOnlyClubAttackPolicy.AdvanceConditions(world,"."+(++subevent).ToString(CultureInfo.InvariantCulture),
                            onlyAtExpiry:s.SchemaVersion>=Snapshot.ExpeditionRouteSchema||miningFixture!=null||prospectingFixture!=null);
                        PauseIncompatibleWork(world,false);
                    }, (world,elapsedWork)=>{CreditFormulaWork(world,elapsedWork,ready);CreditRemedyWork(world,elapsedWork);CreditRepairWork(world,elapsedWork,repairsReady);CreditManufacturing(world,elapsedWork,manufacturingReady);CreditRecipe347(world,elapsedWork,recipe347Ready);CreditFishingTrapWork(world,elapsedWork);CreditHarvestWork(world,elapsedWork,initiating);CreditHarvestRequirementWork(world,elapsedWork);CreditHarvestPreservationTreatment(world,elapsedWork);CreditMiningWork(world,elapsedWork);CreditHavenAppraisal(world,elapsedWork);CreditHavenSaleWork(world,elapsedWork);CreditExpeditionBill(world,elapsedWork);CreditNextCharterPlan(world,elapsedWork);CreditProspectingWork(world,elapsedWork);CreditMiningAssayWork(world,elapsedWork);CreditMineralPreparationWork(world,elapsedWork);CreditCacheExcavationWork(world,elapsedWork);CreditRouteMappingWork(world,elapsedWork,initiating,routeMappingReady);CreditRouteReconnaissance(world,elapsedWork,routeReconnaissanceReady);CreditTemporaryCampConstruction(world,elapsedWork,campConstructionReady);});
                }
                string deferredActivityActor = ferryArrival != null ? FerryWraithProfile.Actor
                    : postRecoveryArrival != null ? PostRecoveryEncounterDefinition.Actor
                    : reinforcementEndRound ? s.Reinforcement.Definition.CompanionId
                    : s.ExplorationSearch?.Pending?.DueAt == s.RuleClock ? s.ExplorationSearch.Definition.SearcherId : null;
                if(s.FerryWraith!=null)SoldierTacticalFeatures.ExpireEndMarkers(s,previousSlot,s.WorldSchedule.SlotAt(s.RuleClock),s.Revision+1);
                ExpireConsecration(s);
                ExpireFerrySealSuppression(s);
                RefreshActivityIntervals(s, deferredActivityActor);
                foreach (var activity in s.WorldActivityIntervals.ToArray()) {
                    string reference = activityLabor[activity.ActorId];
                    if (reference == "") continue;
                    RuleTime intervalStart = WorldActivityIntervalRecord.StartAt(s.WorldSchedule, activity.IntervalIndex);
                    RuleTime intervalEnd = WorldActivityIntervalRecord.EndAt(s.WorldSchedule, activity.IntervalIndex);
                    if (segmentStart < intervalEnd && next > intervalStart)
                        CommitActivityLabor(s, activity.ActorId, reference);
                }
                SyncExpeditionAssignments(s);
                ResolveDueFishingTrapChecks(s);
                ResolveWorldHuntingTrapTriggers(s,initiating);
                CompleteFishingTrapRetrievals(s);
                if(s.FerryWraith==null)SoldierTacticalFeatures.ExpireEndMarkers(s,previousSlot,s.WorldSchedule.SlotAt(s.RuleClock),s.Revision+1);
                RefreshIntervals(s, laterArrival?.ActorId);
                if(s.SchemaVersion>=Snapshot.CraftingConsequenceSchema)ProcessSharedLifeMarkers(s,previousSlot,laterArrival?.ActorId);
                else if(connectedCombat!=null&&s.Encounter!=null&&s.WorldSchedule.ProcessedSlot!=previousSlot) {
                    // Any dying actor forces real boundary visits above; no random save is skipped.
                    ActorLifeRules.RegularStart(s,checked((int)s.WorldSchedule.ProcessedSlot));
                }
                else if(periodicRider!=null&&s.WorldSchedule.ProcessedSlot!=previousSlot) {
                    long slot=s.WorldSchedule.ProcessedSlot;string actor=s.WorldSchedule.Order[(int)(slot%s.WorldSchedule.Order.Count)];
                    SaveWorldLifeMarker(s,actor,s.WorldSchedule.Id,s.WorldSchedule.Origin,slot,checked((int)slot));
                }
                ProcessPeriodicRiderMarker(s,previousSlot,initiating);
                if (!reinforcementEndRound) RefreshLaterEpoch(s, initiating);
                if (!retreatEndRound && reengagementMarker < 0) RefreshReinforcementEpoch(s, initiating);
                RefreshPostRecoveryEpoch(s, initiating);
                RefreshFerryEpoch(s, initiating);
                ResolveReadyMining(s,initiating);
                ResolveReadyProspecting(s);
                ResolveReadyMiningAssays(s);
                ResolveReadyMineralPreparations(s);
                NativeResolutionFailureV1 provisioningError=SettleDueProvisioningFailureV1(s);if(provisioningError!=null)return (provisioningError)?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
                NativeResolutionFailureV1 restDebtError=s.ConnectedClericLongRest?null:ProcessRestDebtBoundaryFailureV1(s);if(restDebtError!=null)return (restDebtError)?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
                ClampExpeditionStrainLife(s);
                FinalizeDueAppraisal(s);
                SettleDueHavenSale(s);
                FinishDueExpeditionBill(s);
                var bloodTreatment = ActiveBloodTreatment(s);
                if (bloodTreatment != null) {
                    NativeResolutionFailureV1 bloodFailure = BloodTreatmentAccessFailureV1(s, bloodTreatment.WorkerId);
                    if (bloodFailure != null) return (bloodFailure)?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
                    CreditHarvestPreservationTreatment(s, elapsed, afterDueEvents: true);
                }
                foreach(string id in ready) {
                    var job=s.FormulaWork.Single(x=>x.Id==id);
                    if(ResearchAccess(s,job.WorkerId,false)==null)FinishFormulaCheck(s,job);
                }
                foreach(string id in repairsReady) {
                    var job=s.RepairWork.Single(x=>x.Id==id);
                    if(RepairAccessFailureV1(s,job.WorkerId,job.TargetId,false)==null)FinishRepair(s,job);
                }
                foreach(string id in manufacturingReady){
                    var job=s.ManufacturingOrders.Single(x=>x.Id==id);
                    if(ManufacturingAccess(s,job.WorkerId,false,true,job.RecipeId)==null)FinishManufacturingCheck(s,job,initiating);
                }
                foreach(string id in recipe347Ready){
                    var job=s.Recipe347WorkOrders.Single(x=>x.Id==id);
                    if(Recipe347AccessFailureV1(s,job.WorkerId,job.Ability)==null){NativeResolutionFailureV1 checkError=FinishRecipe347CheckFailureV1(s,job,initiating);if(checkError!=null)return (checkError)?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);}
                }
                PauseIncompatibleWork(s); CompleteSupplyCacheAttempts(s); CompleteOrdinaryReceptacleAttempts(s);
                ResolveReadyTemporaryCampChecks(s,campConstructionReady,initiating);
                CompleteHuntingTrapActions(s,initiating); ReconcileTraversal(s);
                ResolveReadyRouteMappingWorkChecks(s, routeMappingReady, initiating);
                ResolveReadyRouteReconnaissanceChecks(s, routeReconnaissanceReady, initiating);
                ObservationRules.Refresh(s, s.RuleClock, s.Revision + 1);
                ExpireReadyActionsAtStart(s,initiating);
                NativeResolutionFailureV1 moraleInterruptionError=InterruptMoraleRestOnIncapacityFailureV1(s,initiating,continuation);
                if(moraleInterruptionError!=null)return (moraleInterruptionError)?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
                var deferredMoraleRestOfferIntervals = new System.Collections.Generic.List<string>();
                NativeResolutionFailureV1 moraleRestError=ProcessMoraleRestBoundaryFailureV1(s,initiating,continuation,
                    deferredMoraleRestOfferIntervals);if(moraleRestError!=null)return (moraleRestError)?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
                NativeResolutionFailureV1 havenCareError=ProcessHavenCareBoundaryFailureV1(s,initiating,continuation);if(havenCareError!=null)return (havenCareError)?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
                NativeResolutionFailureV1 pressureCheckpointError=ProcessExpeditionPressureBoundaryFailureV1(s,s.RuleClock,initiating,
                    stagedPressureArrival,completedPressureRetreat);if(pressureCheckpointError!=null)return (pressureCheckpointError)?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
                NativeResolutionFailureV1 retreatPressureError = ProcessLocalRetreatPressureBoundaryFailureV1(s, initiating);
                if (retreatPressureError != null) return (retreatPressureError)?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
                SuspendObstructedReengagementApproach(s);
                ProcessCampUseBoundary(s,initiating);
                NativeResolutionFailureV1 moraleOfferError=OpenMoraleRestRecoveryOffersFailureV1(s,initiating,
                    deferredMoraleRestOfferIntervals);if(moraleOfferError!=null)return (moraleOfferError)?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
                NativeResolutionFailureV1 recoveryOfferError=s.ConnectedClericLongRest?null:OpenStrainRecoveryOffersFailureV1(s,initiating);
                if(recoveryOfferError!=null)return (recoveryOfferError)?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
                FinishDueNextCharterPlan(s);
                ReconcileCharterAttempt(s,initiating,charterArrival);
                if (reinforcementArrival != null) RecordReinforcementArrival(s, initiating, reinforcementArrival);
                ReconcileReinforcement(s, initiating);
                if (reinforcementEndRound) ResolveReinforcementEndRound(s, initiating);
                if (retreatEndRound) SettleRetreatRound(s, initiating);
                ReconcileWoundTreatment(s, initiating);
                if (reengagementArrival != null) {
                    TestOnlyClubAttackPolicy.AdvanceConditions(s, ".clock-final", onlyAtExpiry: true);
                    if (reengagementMarker >= 0) RefreshReinforcementEpoch(s, initiating);
                    ResolveReengagementArrival(s, reengagementArrival, initiating, reengagementMarker, reengagementDistance);
                    return (ProcessClericLongRestBoundaryFailureV1(s,initiating))?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
                }
                if (ferryArrival != null) {
                    TestOnlyClubAttackPolicy.AdvanceConditions(s,".clock-final",onlyAtExpiry:true);
                    NativeResolutionFailureV1 contactRestFailure=ProcessClericLongRestBoundaryFailureV1(s,initiating);
                    if(contactRestFailure!=null)return (contactRestFailure)?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
                    ResolveFerryArrival(s,ferryArrival,initiating,target);
                    return null;
                }
                if (postRecoveryArrival != null) {
                    TestOnlyClubAttackPolicy.AdvanceConditions(s, ".clock-final", onlyAtExpiry: true);
                    NativeResolutionFailureV1 contactRestFailure=ProcessClericLongRestBoundaryFailureV1(s,initiating);
                    if(contactRestFailure!=null)return (contactRestFailure)?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
                    ResolvePostRecoveryArrival(s,postRecoveryArrival,initiating,target);
                    return null;
                }
                if (laterArrival != null) {
                    ResolveLaterApproachArrival(s, laterArrival, initiating, target, carriedLater, previousSlot);
                    return (ProcessClericLongRestBoundaryFailureV1(s,initiating))?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
                }
                if (FinishOrdinaryObservationAtAdvanceBoundary(s, initiating)) {
                    NativeResolutionFailureV1 restObservationFailure=ProcessClericLongRestBoundaryFailureV1(s,initiating);
                    if(restObservationFailure!=null)return (restObservationFailure)?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
                    CompleteBishopDeparture(s,initiating,bishopDeparture);
                    if (connectedCombat != null) {
                        ObserveCalendar(s);
                        ExpireReadyActionsAtStart(s, initiating);
                    }
                    return null;
                }
                SourcePoisonRules.Expire(s,initiating);
                SettleSourcePoisonRest(s,initiating);
                if(ProcessSourceApproachSightBoundary(s,initiating,approachSightDue))return null;
                ReconcileShortRest(s, initiating);
                NativeResolutionFailureV1 longRestFailure=ProcessClericLongRestBoundaryFailureV1(s,initiating);
                if(longRestFailure!=null)return (longRestFailure)?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
                CompleteBishopDeparture(s,initiating,bishopDeparture);
                if(ManufacturingChoicePending(s)||!legacyStrainRecoverySemantics&&HasPendingRecoveryOffer(s)){
                    TestOnlyClubAttackPolicy.AdvanceConditions(s,".clock-final",s.SchemaVersion<Snapshot.ExpeditionRouteSchema,
                        s.SchemaVersion>=Snapshot.ExpeditionRouteSchema);
                    s.ManufacturingAdvance=continuation??new ManufacturingAdvanceRecord(target,exitAfterSlot,initiating.Id,s.Revision+1,
                        initiating.Kind==CommandKind.EndRegularTurn||initiating.Kind==CommandKind.EndFixedEncounter?initiating.Target:"");
                    if(connectedCombat!=null){ObserveCalendar(s);ExpireReadyActionsAtStart(s,initiating);}return null;
                }
                if(legacyStrainRecoverySemantics&&HasPendingRecoveryOffer(s)){
                    TestOnlyClubAttackPolicy.AdvanceConditions(s,".clock-final",s.SchemaVersion<Snapshot.ExpeditionRouteSchema,
                        s.SchemaVersion>=Snapshot.ExpeditionRouteSchema);
                    if(connectedCombat!=null){ObserveCalendar(s);ExpireReadyActionsAtStart(s,initiating);}return null;
                }
            }
            TestOnlyClubAttackPolicy.AdvanceConditions(s,".clock-final",s.SchemaVersion<Snapshot.ExpeditionRouteSchema,
                s.SchemaVersion>=Snapshot.ExpeditionRouteSchema);
            if(connectedCombat!=null){ObserveCalendar(s,exitAfterSlot);ExpireReadyActionsAtStart(s,initiating);}
            return null;
        }
        private string ResolveCore(Snapshot s, Command c, bool assessFormula = false, bool assessTactical = false,
            PlanningPassage? passage = null, bool sanctuaryChecked=false, bool assessFilling=false)
        => ResolveCoreFailureV1(s,c,assessFormula,assessTactical,passage,sanctuaryChecked,assessFilling)?.Code;

        private NativeResolutionFailureV1 ResolveCoreFailureV1(Snapshot s, Command c, bool assessFormula = false, bool assessTactical = false,
            PlanningPassage? passage = null, bool sanctuaryChecked=false, bool assessFilling=false)
        {
            NativeReadInspectionV1.RequireExecution(NativeReadOperationV1.Resolver);
            var openingFailure = WorldOpeningConstraintV1(s, c);
            if (openingFailure != null) return openingFailure;
            if (ClericLongRestProfile.IsCommand(c.Kind)) return assessTactical ? AssessClericLongRestFailureV1(s,c) : ResolveClericLongRestFailureV1(s,c);
            var longRestInterruption = ActiveLongRestInterruptionV1(s, c);
            if (longRestInterruption != null) return longRestInterruption;
            if(medicCampfire&&c.Kind==CommandKind.UseTraumaResponse)
                return assessTactical ? TraumaConstraint(s,c) : ResolveTrauma(s,c);
            if(wardCampfire){
                if(CampfireWardProfile.Own(c.Kind)){
                    if(assessTactical)return WardConstraint(s,c);
                    var result=ResolveWard(s,c);
                    if(result==null&&CampfireWardProfile.IsResponse(c.Kind))s.SourceWard.ShieldPending=false;
                    return result;
                }
                if(!assessTactical&&!assessFormula&&!assessFilling){
                    var wardFailure=OpenWardWindow(s,c,out bool held);
                    if(wardFailure!=null||held)return wardFailure;
                }
            }
            bool resolvedSanctuarySave=false;
            if(s.ConnectedClericCasting&&!sanctuaryChecked) {
                if(PendingSanctuary(s)!=null || c.Kind==CommandKind.RespondSanctuary)
                    return ResolveSanctuaryResponseFailureV1(s,c,assessTactical);
                if(SanctuaryAttackCommand(c)) {
                    NativeResolutionFailureV1 gate=BeginSanctuaryGateFailureV1(s,c,out bool suspended,assessTactical,out resolvedSanctuarySave);
                    if(gate!=null || suspended)return gate;
                }
            }
            bool unseen=UnseenBeforeWatchEvent(s,c);
            var tail=ResolveAfterSanctuaryFailureV1(s,c,assessFormula,assessTactical,passage,assessFilling);
            if(tail==null&&!assessFormula&&!assessTactical&&!assessFilling) {
                if(wardCampfire&&c.Actor==WardCaster&&CampfireWardProfile.IsMagicAction(c.Kind)){
                    s.SourceWard.MagicThisTurn=true;
                    if(c.Kind==CommandKind.UseDivineInvocation)s.SourceWard.Strain=s.SourceWard.Strain.ReduceAtSettledEnd(1);
                }
                CompleteSourceApproachOpening(s,c);
                ProcessSourceApproachImmediateSight(s,c);
                SourceProtectiveRules.CheckEnd(s);
                if(bulwarkCampfire)SourceGuardRules.CheckCancellation(s);
                CompleteWatchEvent(s,c,unseen);
            }
            return resolvedSanctuarySave?tail?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation):tail;
        }

        private NativeResolutionFailureV1 ResolveAfterSanctuaryFailureV1(Snapshot s,Command c,bool assessFormula,
            bool assessTactical,PlanningPassage? passage,bool assessFilling)
        {
            if(bulwarkCampfire&&c.Kind==CommandKind.TakeGuard)
                return assessTactical ? GuardConstraint(s,c) : ResolveGuard(s,c);
            if(SourceApproachOwnCommand(s,c))return assessTactical?SourceApproachCommandConstraintV1(s,c):ResolveSourceApproachFailureV1(s,c);
            NativeResolutionFailureV1 guidanceFailure=GuidanceChoiceFailureFailureV1(s,c);if(guidanceFailure!=null)return guidanceFailure;
            NativeResolutionFailureV1 contaminationFailure=SpellCastingProfile.PhysicalConstraintV1(s,c);
            if(contaminationFailure!=null)return contaminationFailure;
            if(CampfirePoisonProfile.IsSelected(s)&&SourcePoisonCommand(c.Kind))
                return assessTactical?SourcePoisonCommandConstraintV1(s,c):ResolveSourcePoisonFailureV1(s,c);
            if (CampfireBlessingProfile.IsSelected(s) && c.Kind==CommandKind.CastKnownSpell)
                return assessTactical?SourceBlessingConstraintV1(s,c):ResolveSourceBlessingFailureV1(s,c);
            if (s.ConnectedClericCasting && c.Kind==CommandKind.CastKnownSpell)
                return assessTactical?AssessSpellCastFailureV1(s,c):ResolveSpellCastFailureV1(s,c);
            if (s.ConnectedClericCasting && SpellCastingProfile.IsUtilityCommand(c.Kind))
                return assessTactical?AssessCastingUtilityFailureV1(s,c):ResolveCastingUtilityFailureV1(s,c);
            if (ClericRepertoireProfile.IsCommand(c.Kind)) return ClericRepertoireProfile.CommandConstraintV1(s, c);
            var classRecoveryFailure = ClassRecoveryConstraintV1(s, c);
            if (classRecoveryFailure != null) return classRecoveryFailure;
            if (c.Kind == CommandKind.UseConsecrate) return ResolveConsecrateFailureV1(s,c);
            if (c.Kind == CommandKind.UseDivineInvocation) return ResolveDivineInvocationFailureV1(s,c);
            if(CampfireProtectiveProfile.IsCommand(c.Kind))return ResolveSourceProtectiveFailureV1(s,c);
            if(CampfireGuardianProfile.IsCommand(c.Kind))return ResolveSourceGuardianFailureV1(s,c);
            if(CampfireChantCommands.Own(c.Kind))return ResolveSacredChant(s,c);
            if(CoordinatedThiefAction(s,c))return ResolveCoordinatedThiefFailureV1(s,c);
            if(c.Kind==CommandKind.UseFeint)return ResolveSourceFeintFailureV1(s,c);
            if(c.Kind==CommandKind.UseDivineSmite)return ResolveSourceDivineSmiteFailureV1(s,c);
            if (c.Kind == CommandKind.UseLayOnHands) return ResolveSourceLayOnHandsFailureV1(s,c);
            if (c.Kind == CommandKind.ResolveMercifulSmite) return ResolveSourceSmiteElectionFailureV1(s,c);
            if (c.Kind == CommandKind.AllocateMercifulSmiteHealing) return ResolveSourceSmiteHealingFailureV1(s,c);
            if (c.Kind == CommandKind.UseHealingRite) return ResolveHealingRiteFailureV1(s, c);
            if (c.Kind == CommandKind.SelectMercyBeneficiaries) return ResolveMercySelectionFailureV1(s,c);
            if (c.Kind == CommandKind.UseIntimidatingPresence) return assessTactical
                ? AssessIntimidatingPresenceFailureV1(s, c) : ResolveIntimidatingPresenceFailureV1(s, c);
            if (ShortRestBerth.IsCommand(c.Kind)) return ResolveShortRestFailureV1(s, c);
            var shortRestInterruption = ActiveShortRestInterruptionV1(s, c);
            if (shortRestInterruption != null) return shortRestInterruption;
            if (c.Kind == CommandKind.ConsumeDecay) return ResolveConsumeDecayFailureV1(s, c);
            if (WoundTreatmentStation.IsCommand(c.Kind)) return ResolveWoundTreatmentFailureV1(s, c);
            var woundOuter = WoundTreatmentOuterConstraintV1(s, c);
            if (woundOuter != null) return woundOuter;
            var searchActivityConflict = SearchActivityConflict(s, c);
            if (searchActivityConflict != null) return searchActivityConflict;
            var hideActivityConflict = HideActivityConflict(s, c);
            if (hideActivityConflict != null) return hideActivityConflict;
            if (c.Kind == CommandKind.CancelExplorationHide)
                return s.ExplorationHide == null ? NativeResolutionFailureV1.AtOrigin("OrdinaryHideUnavailable","engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs",918) : CancelExplorationHideFailureV1(s, c);
            if (s.ExplorationHide != null && !s.InventoryCombat && c.Kind == CommandKind.Hide) return BeginExplorationHideFailureV1(s, c);
            if (s.ExplorationSearch != null && c.Kind == CommandKind.CancelExplorationSearch) return CancelExplorationSearchFailureV1(s, c);
            if (s.ExplorationSearch != null && !s.InventoryCombat && c.Kind == CommandKind.Search) return BeginExplorationSearchFailureV1(s, c);
            if (retreatDefinition != null && RetreatValidation.IsCommand(c.Kind)) return ResolveRetreatInstructionFailureV1(s, c);
            NativeResolutionFailureV1 hostileRetreatAttack = RetreatHostileAttackFailureFailureV1(s, c);
            if (hostileRetreatAttack != null) return hostileRetreatAttack;
            if(c.Kind==CommandKind.RecordHarvestPreservationExposure)return ResolveHarvestPreservationExposureFailureV1(s,c);
            if(c.Kind==CommandKind.EnterInventoryCombat||c.Kind==CommandKind.BeginFixedEncounter) {
                NativeResolutionFailureV1 harvestTransitionFailure=HarvestPreservationTacticalTransitionFailureFailureV1(s);
                if(harvestTransitionFailure!=null)return harvestTransitionFailure;
            }
            if (IsExpeditionCampUseCommand(c.Kind)) return ResolveExpeditionCampUseFailureV1(s, c);
            NativeResolutionFailureV1 pendingRecoveryFailure = PendingRecoveryChoiceFailureFailureV1(s, c);
            if (pendingRecoveryFailure != null) return pendingRecoveryFailure;
            if (IsStrainRecoveryCommand(c.Kind)) return ResolveStrainRecoveryChoiceFailureV1(s, c);
            if (IsRestDebtCommand(c.Kind)) return ResolveRestDebtCommandFailureV1(s, c);
            if (IsMoraleRestCommand(c.Kind)) return ResolveMoraleRestCommandFailureV1(s, c);
            if (IsHavenCareCommand(c.Kind)) return ResolveHavenCareCommandFailureV1(s, c);
            if (HasActiveHavenCare(s) && (c.Kind == CommandKind.EnterInventoryCombat
                || c.Kind == CommandKind.BeginFixedEncounter))
                return "HavenCareCombatTransitionUnsupported";
            NativeResolutionFailureV1 havenCareActorFailure=HavenCareActorCommandFailureFailureV1(s,c);
            if(havenCareActorFailure!=null)return havenCareActorFailure;
            NativeResolutionFailureV1 moraleRestingActorFailure = MoraleRestingActorCommandFailureFailureV1(s, c);
            if (moraleRestingActorFailure != null) return moraleRestingActorFailure;
            NativeResolutionFailureV1 restingActorFailure = RestingActorCommandFailureFailureV1(s, c);
            if (restingActorFailure != null) return restingActorFailure;
            if(IsHavenAppraisalCommand(c.Kind))return ResolveHavenAppraisalFailureV1(s,c);
            if(c.Kind==CommandKind.CloseExpeditionEpisode)return ResolveExpeditionCloseFailureV1(s,c);
            if (ReinforcementValidation.IsInstruction(c.Kind)) return ResolveReinforcementInstructionFailureV1(s, c);
            if (c.Kind == CommandKind.StabilizeCompanion) return ResolveCompanionStabilizationFailureV1(s, c);
            if (IsReinforcementControl(s, c)) return ResolveReinforcementControlFailureV1(s, c);
            if(IsCharterAttemptCommand(c.Kind))return ResolveCharterAttemptFailureV1(s,c);
            if(IsNextCharterAgreementCommand(c.Kind))return ResolveNextCharterAgreementFailureV1(s,c);
            if(IsNextCharterPlanCommand(c.Kind))return ResolveNextCharterPlanFailureV1(s,c,passage);
            if(IsExpeditionBillCommand(c.Kind))return ResolveExpeditionBillFailureV1(s,c);
            if(IsHavenSaleCommand(c.Kind))return ResolveHavenSaleFailureV1(s,c);
            if(c.Kind==CommandKind.PurchaseHavenMeal)return ResolveHavenMealPurchaseFailureV1(s,c,out _);
            NativeResolutionFailureV1 mealServingFailure=HavenMealServingCommandFailureFailureV1(s,c);
            if(mealServingFailure!=null)return mealServingFailure;
            var tenderFailure=WholeTenderPortionConstraintV1(s,c);
            if(tenderFailure!=null)return tenderFailure;
            if (IsTemporaryCampConstructionCommand(c.Kind)) return ResolveTemporaryCampConstructionFailureV1(s,c);
            if(c.Kind==CommandKind.EnterInventoryCombat&&HasActiveMoraleRest(s))
                return "MoraleRestInterruptionAuthorityUnsupported";
            if (RouteMappingResultCommand(c.Kind)) return ResolveRouteMappingResultCommandFailureV1(s, c);
            if (RouteMappingWorkCommand(c.Kind)) return ResolveRouteMappingWorkFailureV1(s, c);
            if (RouteReconnaissanceCommand(c.Kind)) return ResolveRouteReconnaissanceFailureV1(s, c);
            if (RouteTravelCommand(c.Kind)) return ResolveRouteTravelCommandFailureV1(s, c);
            var routeTravelOuter = RouteTravelOuterConstraintV1(s, c);
            if (routeTravelOuter != null) return routeTravelOuter;
            if (c.Kind == CommandKind.Hide || c.Kind == CommandKind.Search) return ResolveObservationActionFailureV1(s, c);
            if(c.Kind==CommandKind.HandoverFishingTrapResponsibility)
                return ResolveFishingTrapResponsibilityHandoverFailureV1(s,c);
            if (s.BloodSpecimen != null && (c.Kind == CommandKind.HandleInventory || c.Kind == CommandKind.PortionInventory)) {
                NativeResolutionFailureV1 bloodHandling = BloodSpecimenHandlingFailureFailureV1(s,c);
                if (bloodHandling != null) return bloodHandling;
            }
            var activityWorkFailure = OffCalendarWorkConstraintV1(s,c);
            if(activityWorkFailure!=null)return activityWorkFailure;
            if((c.Kind==CommandKind.RespondOverwatch||c.Kind==CommandKind.ResolveOverwatchRider)&&(connectedCombat==null||!s.InventoryCombat))
                return NativeResolutionFailureV1.AtOrigin("OverwatchRequiresTacticalCombat","engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs",993);
            if(c.Kind==CommandKind.AwardCharacterMilestone||c.Kind==CommandKind.AdvanceCharacterLevel)return ResolveCharacterAdvancementFailureV1(s,c);
            if(PeriodicEventCommand(c.Kind))return ResolvePeriodicEventFailureV1(s,c);
            var medicineOuter=PeriodicMedicineOuterConstraintV1(s,c);if(medicineOuter!=null)return medicineOuter;
            if(contentManifest!=null) {
                NativeResolutionFailureV1 contentError=contentManifest.CommandConstraintV1(s,c);
                if(contentError!=null)return contentError;
            }
            NativeResolutionFailureV1 recipeWatchFailure=Recipe347WorkWatchCommandFailureFailureV1(s,c);if(recipeWatchFailure!=null)return recipeWatchFailure;
            if(ManufacturingChoicePending(s)&&c.Kind!=CommandKind.ResolveManufacturingQuality
                &&c.Kind!=CommandKind.ResolveRecipe347Quality)return NativeResolutionFailureV1.AtOrigin("ManufacturingChoicePending","engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs",1003);
            if(c.Kind==CommandKind.AssignExpeditionWork||c.Kind==CommandKind.CancelExpeditionWork||c.Kind==CommandKind.StartExpeditionWork)
                return ResolveExpeditionAssignmentFailureV1(s,c);
            if(c.Kind==CommandKind.TearExposedSeal)return ResolveFerrySealFailureV1(s,c,assessTactical);
            if(CacheExcavationCommand(c))return ResolveCacheExcavationControlFailureV1(s,c);
            if(CampfireMeleeProfile.IsSelected(s)&&SourceMeleeHandlingCommand(c.Kind))
                return ResolveSourceMeleeHandlingFailureV1(s,c);
            if(PortableCommand(c.Kind)) {
                NativeResolutionFailureV1 preservationHandlingError=HarvestPreservationTreatmentPortableHandlingFailureFailureV1(s,c);
                if(preservationHandlingError!=null)return preservationHandlingError;
                var protectedOpening=(harvestPreservationExposureEnabled||connectedBloodSpecimen)&&c.Kind==CommandKind.OpenPortableContainer
                    ?HarvestPreservationExposureFixture.ActiveTreatment(s,c.Target):null;
                NativeResolutionFailureV1 portableError=ResolvePortableEquipmentFailureV1(s,c);
                if(portableError!=null)return portableError;
                if(protectedOpening!=null)AppendControlledHarvestOpening(s,c,protectedOpening);
                return null;
            }
            if(IsHuntingTrapCommand(s,c))return ResolveHuntingTrapCommandFailureV1(s,c);
            if(IsOrdinaryReceptacleCommand(s,c))return ResolveOrdinaryReceptacleFailureV1(s,c);
            if(IsProspectingCommand(c))return ResolveProspectingFailureV1(s,c);
            if(IsMiningAssayCommand(c))return ResolveMiningAssayFailureV1(s,c);
            if(IsMineralPreparationCommand(c))return ResolveMineralPreparationFailureV1(s,c);
            if(IsMiningCommand(c))return ResolveMiningFailureV1(s,c);
            if(Recipe347Command(c.Kind))return ResolveRecipe347FailureV1(s,c);
            if(HarvestPreservationTreatmentCommand(c.Kind))
                return s.BloodSpecimen!=null&&assessFormula?AssessHarvestPreservationTreatmentFailureV1(s,c,out _,out _):ResolveHarvestPreservationTreatmentFailureV1(s,c);
            if(HarvestRequirementWorkCommand(c.Kind))return ResolveHarvestRequirementWorkFailureV1(s,c);
            if(IsHarvestCommand(c))return ResolveHarvestFailureV1(s,c);
            if(ManufacturingCommand(c.Kind))return connectedRecipe4Batch ? ResolveManufacturingFailureV1(s,c,assessFormula)
                : connectedFormulaResearch ? AssessConnectedManufacturingFailureV1(s,c) : ResolveManufacturingFailureV1(s,c);
            if(IsFishingTrapCommand(c))return ResolveFishingTrapFailureV1(s,c);
            if(IsSupplyCacheCommand(c))return ResolveSupplyCacheFailureV1(s,c);
            if(RepairCommand(c.Kind))return ResolveRepairFailureV1(s,c);
            if(CraftingCommand(c.Kind))return connectedFormulaResearch && !IsConnectedRecipe4InjuryDispatch(s,c)
                ? NativeResolutionFailureV1.AtOrigin("ConnectedCraftingNotSelected","engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs",1035) : ResolveCraftingConsequenceFailureV1(s,c);
            if(FormulaCommand(c.Kind))return connectedCombat!=null&&PendingCalendarChoice(s)?NativeResolutionFailureV1.AtOrigin("TacticalChoicePending","engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs",1036):ResolveFormulaWorkFailureV1(s,c,assessFormula);
            if(connectedCombat!=null) {
                if(c.Kind==CommandKind.BeginFixedEncounter) {
                    if(HasActiveMoraleRest(s))return "MoraleRestInterruptionAuthorityUnsupported";
                    if(HasActiveHavenCare(s))InterruptActiveHavenCare(s,c.Id,s.Revision+1,s.Revision+1);
                    return EnterCalendarCombatFailureV1(s,c);
                }
                if(s.InventoryCombat) {
                    if (assessTactical) return ResolveCalendarCombatFailureV1(s, c, assessTactical: true);
                    string[] meleeBefore=s.MeleeAttacks.Select(x=>x.Id).ToArray();
                    string[] rangedBefore=s.RangedAttacks.Select(x=>x.Id).ToArray();
                    NativeResolutionFailureV1 combatError=ResolveCalendarCombatFailureV1(s,c);
                    if(combatError==null)RecordPressureCombatSources(s,meleeBefore,rangedBefore);
                    return combatError;
                }
            }
            if(c.Kind==CommandKind.TacticalAssessment)return RangedOutsideEncounterConstraintV1(c);
            if(c.Kind==CommandKind.OfferCommandStep||c.Kind==CommandKind.RespondCommandStep
                ||c.Kind==CommandKind.ActivateDefensiveFormation||c.Kind==CommandKind.RespondDefensiveFormation)
                return FormationOutsideEncounterConstraintV1(c);
            if(c.Kind==CommandKind.SuppressionFire)return RangedOutsideEncounterConstraintV1(c);
            if(c.Kind==CommandKind.SniperShot||c.Kind==CommandKind.AttackRepeatingCrossbow||c.Kind==CommandKind.ReloadRepeatingCrossbow
                ||c.Kind==CommandKind.WarningShot||c.Kind==CommandKind.CoveringFire)
                return RangedOutsideEncounterConstraintV1(c);
            if (c.Combat != null) return SharedUnimplementedConstraintV1(c);
            if (c.Kind == CommandKind.AdvanceClock) {
                if(CampfirePoisonProfile.IsSelected(s)) {var poisonClock=SourcePoisonClockConstraintV1(s,c);if(poisonClock!=null)return poisonClock;}
                NativeResolutionFailureV1 clockPayloadFailure = WorldAdvancePayloadFailureFailureV1(c); if (clockPayloadFailure != null) return clockPayloadFailure;
                return AdvanceToFailureV1(s, CampGreens.Add(s.RuleClock, new RuleTime(c.X, c.Y)),initiating:c);
            }
            if (c.Kind == CommandKind.BeginWorldStep) {
                NativeResolutionFailureV1 assessment = AssessWorldStepFailureV1(s, c, out var facts); if (assessment != null) return assessment;
                bool scheduled=facts.Scheduled;
                bool offCalendarActivity=facts.OffCalendar&&IsOffCalendarActivity(s,c.Actor);
                // No implicit combat is fabricated. Entering/leaving a hostile engagement requires
                // the upcoming tactical continuation host before the departure can be admitted.
                if (facts.StartsEncounter) {
                    var transitionFailure=WorldStepEncounterConstraintV1(s);
                    if(transitionFailure!=null)return transitionFailure;
                    return EnterCalendarCombatFailureV1(s,new Command(c.Id,c.Actor,c.ExpectedRevision,CommandKind.BeginFixedEncounter));
                }
                if (c.Target == "run") {
                    if(scheduled) { NativeResolutionFailureV1 error = PayRunFailureV1(s, c.Actor); if (error != null) return error; }
                    else { NativeResolutionFailureV1 error=PayActivityDashFailureV1(s,c.Actor,c.Id,s.Revision+1);if(error!=null)return error; }
                }
                var actor = s.Actors.Single(x => x.Id == c.Actor);
                if (facts.DetachesRoute)
                {
                    var routeSpatial = s.RouteTravelSpatial.SingleOrDefault(x => x.TravelerId == c.Actor);
                    if (routeSpatial == null || routeSpatial.Detached) return NativeResolutionFailureV1.AtOrigin("RoutePositionAuthorityMismatch","engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs",1086);
                    SetRouteSpatial(s, routeSpatial.With(routeSpatial.X, routeSpatial.Y, true));
                }
                var edge = AddOrdinaryWorldTraversal(s, c, facts, c.Target == "run");
                AttachCharterWorldStep(s,c,edge,facts.CharterDeparture);
                RecordBishopDepartureStart(s,c,edge);
                SyncExpeditionAssignments(s,c.Actor); return null;
            }
            if (c.Kind == CommandKind.SuspendWorldStep || c.Kind == CommandKind.ResumeWorldStep) {
                NativeResolutionFailureV1 assessment=AssessTraversalControlFailureV1(s,c,out var edge);if(assessment!=null)return assessment;
                if (c.Kind == CommandKind.SuspendWorldStep) {
                    SetEdge(s, edge.With(edge.DistanceFeet, WorldTraversalStatus.Suspended)); return null;
                }
                bool offCalendarActivity=IsOffCalendarActivity(s,c.Actor);
                bool waitingForFreshActivityDash=offCalendarActivity&&edge.Running&&edge.Status==WorldTraversalStatus.WaitingForRefresh;
                if(edge.Running) {
                    if(WorldTiming.ForActor(s,c.Actor)!=null) { NativeResolutionFailureV1 error = PayRunFailureV1(s, c.Actor); if (error != null) return error; }
                    else { NativeResolutionFailureV1 error=PayActivityDashFailureV1(s,c.Actor,c.Id,s.Revision+1);if(error!=null)return error; }
                }
                SetEdge(s, edge.With(edge.DistanceFeet, WorldTraversalStatus.Moving));
                ResumeCharterTraversal(s,c,edge); ReconcileTraversal(s); return null;
            }
            if (c.Kind == CommandKind.DispatchConditionEvent) {
                if(harvestPreservationTreatmentEnabled&&s.HarvestPreservationTreatmentAttempts.Any(x=>
                    x.Status==HarvestPreservationTreatmentStatus.Working&&x.WorkerId==c.Actor))
                    return NativeResolutionFailureV1.AtOrigin("HarvestTreatmentInterruptionUnsupported","engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs",1111);
                var fact = conditions.Events.SingleOrDefault(x => x.Operation.Id == c.Target && x.Target == c.Actor);
                if (s.WorldTraversals.Any(x => x.ActorId == c.Actor && x.DistanceFeet != default)
                    && (fact?.Operation.Application?.Kind == "Unconscious" || fact?.Operation.Application?.Kind == "Prone")) return NativeResolutionFailureV1.AtOrigin("OffGridPhysicalConsequenceUnsupported","engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs",1114);
                NativeResolutionFailureV1 error = bodies.ResolveFailureV1(s, c); if (error != null) return error;
                PauseIncompatibleWork(s); ReconcileRouteTravel(s); ReconcileTraversal(s); return null;
            }
            if (c.Kind == CommandKind.Move || c.Kind == CommandKind.Interact) return NativeResolutionFailureV1.AtOrigin("UseWorldTraversal","engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs",1118);
            bool management = c.Kind == CommandKind.PlantCrop || c.Kind == CommandKind.TendCrop || c.Kind == CommandKind.HarvestCrop || c.Kind == CommandKind.PauseCrop || c.Kind == CommandKind.SetCropConditions
                || c.Kind == CommandKind.PortionInventory || c.Kind == CommandKind.HandleInventory || c.Kind == CommandKind.StartIntake || c.Kind == CommandKind.InterruptIntake
                || c.Kind == CommandKind.StartWaterFill || c.Kind == CommandKind.PauseWaterFill || c.Kind == CommandKind.ResumeWaterFill || c.Kind == CommandKind.CancelWaterFill || c.Kind == CommandKind.HandleVessel;
            if (!management) return SharedUnimplementedConstraintV1(c);
            var managementFailure=OrdinaryManagementConstraintV1(s,c);
            if(managementFailure!=null)return managementFailure;
            // Handling has its own one-second synchronous cost. Its existing stationary procedure
            // cannot observe an intervening capability change or another body's exact partial
            // position. Keep those combinations explicitly gated until that procedure is resumable.
            var timingFailure=SynchronousHandlingConstraintV1(s,c);
            if(timingFailure!=null)return timingFailure;
            if (assessFilling) return inventory.AssessWaterFillFailureV1(s, c, out _);
            var openingForPortion=c.Kind==CommandKind.PortionInventory
                ?HarvestPreservationExposureFixture.ActiveOpeningForPortion(s,c.Actor,c.Target):null;
            var existingLotIds=openingForPortion==null?null:new System.Collections.Generic.HashSet<string>(
                s.InventoryLots.Select(x=>x.LotId),StringComparer.Ordinal);
            var before = s.RuleClock;
            NativeResolutionFailureV1 failure = c.Kind==CommandKind.HandleVessel&&(strainRecoveryProfile!=null||s.ConnectedClericCasting)
                ?VesselHandling.ResolveFailureV1(s,c,actor=>AvailableHands(s,actor),id=>s.PortableEquipment.Length==0
                    &&TestOnlyFillingPolicy.IsBaseFixtureVessel(id)||s.ConnectedClericCasting&&id==TestOnlyFillingPolicy.FlaskId)
                :inventory.ResolveFailureV1(s, c);
            if (failure != null) return failure;
            if(openingForPortion!=null) {
                var child=s.InventoryLots.Single(x=>!existingLotIds.Contains(x.LotId));
                s.HarvestPreservationEvidence=s.HarvestPreservationEvidence.Concat(new[]{
                    new HarvestPreservationEvidenceRecord("preservation.evidence."+(s.Revision+1).ToString(CultureInfo.InvariantCulture),
                        HarvestPreservationEvidenceKind.InVesselPortion,openingForPortion.TreatmentAttemptId,openingForPortion.VesselId,
                        c.Id,s.Revision+1,s.RuleClock,openingEvidenceId:openingForPortion.Id,childLotId:child.LotId)
                }).ToArray();
            }
            if (s.RuleClock > before) {
                SettleCastingTime(s,before,s.RuleClock,c);
                SettleSourceBlessingTime(s,before,s.RuleClock,c);
                CreditFormulaWork(s,CampGreens.Subtract(s.RuleClock,before),new System.Collections.Generic.List<string>());
                CreditRemedyWork(s,CampGreens.Subtract(s.RuleClock,before));
                CreditRepairWork(s,CampGreens.Subtract(s.RuleClock,before),new System.Collections.Generic.List<string>());
                CreditManufacturing(s,CampGreens.Subtract(s.RuleClock,before),new System.Collections.Generic.List<string>());
                CreditRecipe347(s,CampGreens.Subtract(s.RuleClock,before),new System.Collections.Generic.List<string>());
                CreditMiningWork(s,CampGreens.Subtract(s.RuleClock,before));
                CreditHavenAppraisal(s,CampGreens.Subtract(s.RuleClock,before));
                CreditHavenSaleWork(s,CampGreens.Subtract(s.RuleClock,before));
                CreditExpeditionBill(s,CampGreens.Subtract(s.RuleClock,before));
                CreditNextCharterPlan(s,CampGreens.Subtract(s.RuleClock,before));
                CreditProspectingWork(s,CampGreens.Subtract(s.RuleClock,before));
                CreditMiningAssayWork(s,CampGreens.Subtract(s.RuleClock,before));
                CreditMineralPreparationWork(s,CampGreens.Subtract(s.RuleClock,before));
                CreditCacheExcavationWork(s,CampGreens.Subtract(s.RuleClock,before));
                CreditRouteMappingWork(s,CampGreens.Subtract(s.RuleClock,before),c);
                CreditRouteReconnaissance(s,CampGreens.Subtract(s.RuleClock,before));
                CreditTemporaryCampConstruction(s,CampGreens.Subtract(s.RuleClock,before),new System.Collections.Generic.List<string>());
                CreditHarvestPreservationTreatment(s,CampGreens.Subtract(s.RuleClock,before));
                // No traversal or condition deadline can occur inside the admitted interval.
                TestOnlyClubAttackPolicy.AdvanceConditions(s, ".handling"); RefreshActivityIntervals(s);
                CommitActivityLabor(s, c.Actor, WorldActivityValidation.ActiveLaborReference(s, c.Actor, before, s.RuleClock));
                RefreshIntervals(s); RefreshLaterEpoch(s, c); RefreshReinforcementEpoch(s, c); RefreshPostRecoveryEpoch(s, c); RefreshFerryEpoch(s, c); PauseIncompatibleWork(s);
                if(connectedCombat!=null)ObserveCalendar(s);
                NativeResolutionFailureV1 provisioningError=SettleDueProvisioningFailureV1(s);if(provisioningError!=null)return provisioningError.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
                NativeResolutionFailureV1 restDebtError=s.ConnectedClericLongRest?null:ProcessRestDebtBoundaryFailureV1(s);if(restDebtError!=null)return restDebtError.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
                ClampExpeditionStrainLife(s);
                NativeResolutionFailureV1 recoveryOfferError=s.ConnectedClericLongRest?ProcessClericLongRestBoundaryFailureV1(s,c):OpenStrainRecoveryOffersFailureV1(s,c);if(recoveryOfferError!=null)return recoveryOfferError.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
            }
            return null;
        }
        private NativeCommandConstraintV1 WholeTenderPortionConstraintV1(Snapshot s,Command c)
        {
            if(havenSaleProfile!=null&&c.Kind==CommandKind.PortionInventory&&c.Target==TestOnlyHavenSaleProfile.TenderLotId)
                return new NativeCommandConstraintV1("HavenSaleWholeTenderOnly", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 960);
            return null;
        }
        private NativeCommandConstraintV1 SynchronousHandlingConstraintV1(Snapshot s,Command c)
        {
            if ((c.Kind == CommandKind.HandleInventory || c.Kind == CommandKind.HandleVessel) && s.WorldTraversals.Length != 0) return new NativeCommandConstraintV1("ConcurrentTraversalHandlingUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1131);
            if (c.Kind == CommandKind.HandleInventory || c.Kind == CommandKind.HandleVessel) {
                var searchDue = s.ExplorationSearch?.Pending?.DueAt;
                if (searchDue.HasValue && searchDue.Value <= GuardArithmeticV1("SynchronousHandling.endpoint.1",()=>s.RuleClock.AddSeconds(1))) return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1134);
                var hideDue = s.ExplorationHide?.Pending?.DueAt;
                if (hideDue.HasValue && hideDue.Value <= GuardArithmeticV1("SynchronousHandling.endpoint.2",()=>s.RuleClock.AddSeconds(1))) return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1136);
                var bufferDeadline = NextConsumeDecayDeadline(s);
                if (bufferDeadline.HasValue && bufferDeadline.Value <= GuardArithmeticV1("SynchronousHandling.endpoint.3",()=>s.RuleClock.AddSeconds(1))) return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1138);
                var shortRest = ShortRestBerth.Active(s);
                if (shortRest != null && shortRest.DueAt <= GuardArithmeticV1("SynchronousHandling.endpoint.4",()=>s.RuleClock.AddSeconds(1))) return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1140);
                var groundDeadline=NextConsecrationBoundary(s);
                if(groundDeadline.HasValue&&groundDeadline.Value<=GuardArithmeticV1("SynchronousHandling.endpoint.5",()=>s.RuleClock.AddSeconds(1)))return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1142);
                var sealDeadline=NextFerrySealBoundary(s);
                if(sealDeadline.HasValue&&sealDeadline.Value<=GuardArithmeticV1("SynchronousHandling.endpoint.6",()=>s.RuleClock.AddSeconds(1)))return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1144);
                var deadline = NextConditionDeadline(s);
                if (deadline.HasValue && deadline.Value <= GuardArithmeticV1("SynchronousHandling.endpoint.7",()=>s.RuleClock.AddSeconds(1))) return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1146);
                var fearDeadline = NextFrightenedRepeatDeadline(s);
                if (fearDeadline.HasValue && fearDeadline.Value <= GuardArithmeticV1("SynchronousHandling.endpoint.8",()=>s.RuleClock.AddSeconds(1))) return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1148);
                var periodic = NextPeriodicMarker(s);
                if(periodic.HasValue&&periodic.Value<=GuardArithmeticV1("SynchronousHandling.endpoint.9",()=>s.RuleClock.AddSeconds(1)))return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1150);
                var formula = NextFormulaBoundary(s);
                if(formula.HasValue&&formula.Value<=GuardArithmeticV1("SynchronousHandling.endpoint.10",()=>s.RuleClock.AddSeconds(1)))return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1152);
                var dying=NextDyingMarker(s);if(dying.HasValue&&dying.Value<=GuardArithmeticV1("SynchronousHandling.endpoint.11",()=>s.RuleClock.AddSeconds(1)))return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1153);
                var remedy=NextRemedyBoundary(s);if(remedy.HasValue&&remedy.Value<=GuardArithmeticV1("SynchronousHandling.endpoint.12",()=>s.RuleClock.AddSeconds(1)))return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1154);
                var repairBoundary=NextRepairBoundary(s);if(repairBoundary.HasValue&&repairBoundary.Value<=GuardArithmeticV1("SynchronousHandling.endpoint.13",()=>s.RuleClock.AddSeconds(1)))return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1155);
                var manufacturingBoundary=NextManufacturingBoundary(s);if(manufacturingBoundary.HasValue&&manufacturingBoundary.Value<=GuardArithmeticV1("SynchronousHandling.endpoint.14",()=>s.RuleClock.AddSeconds(1)))return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1156);
                var recipe347Boundary=NextRecipe347Boundary(s);if(recipe347Boundary.HasValue&&recipe347Boundary.Value<=GuardArithmeticV1("SynchronousHandling.endpoint.15",()=>s.RuleClock.AddSeconds(1)))return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1157);
                var miningBoundary=NextMiningBoundary(s);if(miningBoundary.HasValue&&miningBoundary.Value<=GuardArithmeticV1("SynchronousHandling.endpoint.16",()=>s.RuleClock.AddSeconds(1)))return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1158);
                var appraisalBoundary=NextAppraisalBoundary(s);if(appraisalBoundary.HasValue&&appraisalBoundary.Value<=GuardArithmeticV1("SynchronousHandling.endpoint.17",()=>s.RuleClock.AddSeconds(1)))return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1159);
                var saleBoundary=NextHavenSaleBoundary(s);if(saleBoundary.HasValue&&saleBoundary.Value<=GuardArithmeticV1("SynchronousHandling.endpoint.18",()=>s.RuleClock.AddSeconds(1)))return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1160);
                var billBoundary=NextExpeditionBillBoundary(s);if(billBoundary.HasValue&&billBoundary.Value<=GuardArithmeticV1("SynchronousHandling.endpoint.19",()=>s.RuleClock.AddSeconds(1)))return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1161);
                var planBoundary=NextCharterPlanBoundary(s);if(planBoundary.HasValue&&planBoundary.Value<=GuardArithmeticV1("SynchronousHandling.endpoint.20",()=>s.RuleClock.AddSeconds(1)))return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1162);
                var attemptBoundary=NextCharterAttemptBoundary(s);if(attemptBoundary.HasValue&&attemptBoundary.Value<=GuardArithmeticV1("SynchronousHandling.endpoint.21",()=>s.RuleClock.AddSeconds(1)))return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1163);
                var prospectingBoundary=NextProspectingBoundary(s);if(prospectingBoundary.HasValue&&prospectingBoundary.Value<=GuardArithmeticV1("SynchronousHandling.endpoint.22",()=>s.RuleClock.AddSeconds(1)))return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1164);
                var miningAssayBoundary=NextMiningAssayBoundary(s);if(miningAssayBoundary.HasValue&&miningAssayBoundary.Value<=GuardArithmeticV1("SynchronousHandling.endpoint.23",()=>s.RuleClock.AddSeconds(1)))return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1165);
                var mineralPreparationBoundary=NextMineralPreparationBoundary(s);if(mineralPreparationBoundary.HasValue&&mineralPreparationBoundary.Value<=GuardArithmeticV1("SynchronousHandling.endpoint.24",()=>s.RuleClock.AddSeconds(1)))return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1166);
                var cacheExcavationBoundary=NextCacheExcavationBoundary(s);if(cacheExcavationBoundary.HasValue&&cacheExcavationBoundary.Value<=GuardArithmeticV1("SynchronousHandling.endpoint.25",()=>s.RuleClock.AddSeconds(1)))return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1167);
                var tacticalFeatureBoundary=SoldierTacticalFeatures.NextDeadline(s);
                if(tacticalFeatureBoundary.HasValue&&tacticalFeatureBoundary.Value<=GuardArithmeticV1("SynchronousHandling.endpoint.26",()=>s.RuleClock.AddSeconds(1)))return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1169);
                var routeMappingWorkBoundary=NextRouteMappingWorkBoundary(s);
                if(routeMappingWorkBoundary.HasValue&&routeMappingWorkBoundary.Value<=GuardArithmeticV1("SynchronousHandling.endpoint.27",()=>s.RuleClock.AddSeconds(1)))return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1171);
                var routeReconnaissanceBoundary=NextRouteReconnaissanceBoundary(s);
                if(routeReconnaissanceBoundary.HasValue&&routeReconnaissanceBoundary.Value<=GuardArithmeticV1("SynchronousHandling.endpoint.28",()=>s.RuleClock.AddSeconds(1)))return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1173);
                var restDebtBoundary=NextRestDebtBoundary(s);
                if(restDebtBoundary.HasValue&&restDebtBoundary.Value<=GuardArithmeticV1("SynchronousHandling.endpoint.29",()=>s.RuleClock.AddSeconds(1)))return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1175);
                var moraleRestBoundary=NextMoraleRestBoundary(s);
                if(moraleRestBoundary.HasValue&&moraleRestBoundary.Value<=GuardArithmeticV1("SynchronousHandling.endpoint.30",()=>s.RuleClock.AddSeconds(1)))return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1177);
                var havenCareBoundary=NextHavenCareBoundary(s);
                if(havenCareBoundary.HasValue&&havenCareBoundary.Value<=GuardArithmeticV1("SynchronousHandling.endpoint.31",()=>s.RuleClock.AddSeconds(1)))return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1179);
                var pressureBoundary=NextExpeditionPressureBoundary(s) ?? NextLocalRetreatPressureBoundary(s);
                if(pressureBoundary.HasValue&&pressureBoundary.Value<=GuardArithmeticV1("SynchronousHandling.endpoint.32",()=>s.RuleClock.AddSeconds(1)))return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1181);
                var campConstructionBoundary=NextTemporaryCampConstructionBoundary(s);
                if(campConstructionBoundary.HasValue&&campConstructionBoundary.Value<=GuardArithmeticV1("SynchronousHandling.endpoint.33",()=>s.RuleClock.AddSeconds(1)))return new NativeCommandConstraintV1("TimedHandlingBoundaryUnsupported", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1183);
            }
            return null;
        }
        public string ValidateState(Snapshot s) => ValidateState(s, () => ValidateCanonicalHistory(s));

        private string ValidateState(Snapshot s, Func<string> verifyHistory)
        {
            NativeReadInspectionV1.RequireExecution(NativeReadOperationV1.PolicyValidation);
            try {
                if(sourceCampfire)return ValidateSourceCampfire(s,verifyHistory);
                if ((s.SchemaVersion != SelectedSchema
                    && !(expeditionPressureProfile != null && s.SchemaVersion == Snapshot.ExpeditionPressureSchema))
                    || s.Receipts.Length != s.Revision) return "InvalidSharedWorldHeader";
                if ((declaredGeometry == null) != (s.DeclaredGeometry == null)
                    || declaredGeometry != null && !declaredGeometry.SameAs(s.DeclaredGeometry))
                    return "DeclaredGeometryBindingMismatch";
                if ((ferryDeclaration==null)!=(s.FerryWraith==null)
                    || ferryDeclaration!=null&&(ferryDeclaration.PredecessorFingerprint!=s.FerryWraith.PredecessorFingerprint
                        ||ferryDeclaration.CompanionConsents!=s.FerryWraith.CompanionConsents||ferryDeclaration.DirectorAuthorizes!=s.FerryWraith.DirectorAuthorizes))
                    return "FerrySourceDeclarationMismatch";
                if(s.FerryWraith!=null)SharedTypedDamage.ValidateConditionHistory(s);
                if ((postRecoveryDefinition == null) != (s.PostRecoveryEncounter == null)
                    || postRecoveryDefinition != null && postRecoveryDefinition.Binding != s.PostRecoveryEncounter.Definition.Binding)
                    return "PostRecoveryDefinitionMismatch";
                if (surpriseEntryBinding != null && !surpriseEntryBinding.SameAs(s.SurpriseEntry?.Binding))
                    return "SurpriseEntryBindingMismatch";
                if ((explorationSearchDefinition == null) != (s.ExplorationSearch == null)
                    || explorationSearchDefinition != null && !explorationSearchDefinition.SameAs(s.ExplorationSearch.Definition))
                    return "OrdinarySearchBindingMismatch";
                if ((explorationHideDefinition == null) != (s.ExplorationHide == null)
                    || explorationHideDefinition != null && !explorationHideDefinition.SameAs(s.ExplorationHide.Definition))
                    return "OrdinaryHideBindingMismatch";
                if (s.ExplorationHide?.Pending != null && !HiderCapable(s, s.ExplorationHide.Definition.HiderId))
                    return "OrdinaryHidePendingAfterCapabilityLoss";
                string hideRollError = ValidateExplorationHideRolls(s);
                if (hideRollError != null) return hideRollError;
                string assignmentBindingsError = ValidateExpeditionAssignmentBindings(s);
                if (assignmentBindingsError != null) return assignmentBindingsError;
                string advancementError=CharacterAdvancementRules.ValidateHistorical(s);if(advancementError!=null)return advancementError;
                string routeTravelError=ValidateRouteTravelState(s);if(routeTravelError!=null)return routeTravelError;
                if (retreatDefinition == null) {
                    string pressureError=ValidateExpeditionPressureFixtureState(s);if(pressureError!=null)return pressureError;
                }
                string campUseError=ValidateExpeditionCampFixtureState(s);if(campUseError!=null)return campUseError;
                string campConstructionError=ValidateTemporaryCampConstructionFixtureState(s);if(campConstructionError!=null)return campConstructionError;
                string portableStorageError=ValidatePortableStorageState(s);if(portableStorageError!=null)return portableStorageError;
                string billError=ValidateExpeditionBillProfile(s);if(billError!=null)return billError;
                string harvestTreatmentFixtureError=ValidateHarvestPreservationTreatmentFixture(s);
                if(harvestTreatmentFixtureError!=null)return harvestTreatmentFixtureError;
                string harvestExposureFixtureError=ValidateHarvestPreservationExposureFixture(s);
                if(harvestExposureFixtureError!=null)return harvestExposureFixtureError;
                string routeMappingError=ValidateRouteMappingResultState(s);if(routeMappingError!=null)return routeMappingError;
                string routeMappingWorkError=ValidateRouteMappingWorkState(s);if(routeMappingWorkError!=null)return routeMappingWorkError;
                string routeReconnaissanceError=ValidateRouteReconnaissanceState(s);if(routeReconnaissanceError!=null)return routeReconnaissanceError;
                string dailyProvisioningError=ValidateDailyProvisioningState(s);if(dailyProvisioningError!=null)return dailyProvisioningError;
                string huntingTrapError=ValidateHuntingTrapFixtureState(s);if(huntingTrapError!=null)return huntingTrapError;
                if(s.SchemaVersion>=Snapshot.ExpeditionRouteSchema&&TestOnlyClubAttackPolicy.HasUnprocessedConditionDeadline(s))
                    return "UnprocessedConditionDeadline";
                if (observationFixture != null) {
                    string observationError = observationFixture.ValidateSnapshot(s);
                    if (observationError != null) return observationError;
                }
                // This laboratory has exactly one expedition member outside the tactical
                // calendar. The calendar remains the initiative roster; the companion can use
                // the shared exploration clock without gaining combat turns.
                if(s.WorldSchedule!=null&&s.WorldTraversals.Any(x=>!s.WorldSchedule.Order.Contains(x.ActorId)
                    &&(x.ActorId!=TestOnlyPolicy.CompanionId&&!IsOffCalendarActivity(s,x.ActorId)
                        ||x.Running&&s.SchemaVersion<Snapshot.OffCalendarActivitySchema)))return "InvalidExplorationTraveler";
                string formulaError=ValidateFormulaProfile(s);if(formulaError!=null)return formulaError;
                string manufacturingError=ValidateManufacturingProfile(s);if(manufacturingError!=null)return manufacturingError;
                if(manufacturing!=null&&manufacturing.RecipeIds.Count>1&&contentManifest==null)return "ManufacturingContentManifestRequired";
                if(contentManifest!=null) {
                    string bindingError=contentManifest.ValidateBindings();if(bindingError!=null)return bindingError;
                    bindingError=contentManifest.ValidatePortableSnapshot(s);if(bindingError!=null)return bindingError;
                    if(s.ContentFingerprint!=ContentFingerprint)return "ContentFingerprintMismatch";
                }
                if(portableKit!=null) {
                    PortableEquipmentRules.ValidateFixture(s);
                    var pack=s.PortableEquipment.SingleOrDefault(x=>x.Id==PortableKitFixture.Pack);
                    if(pack==null||!PortableEquipmentRules.FixtureFitValid(s,pack))return "InvalidPortableKitFixture";
                }
                if(overwatchFoundation!=null&&(s.SchemaVersion!=Snapshot.SharedBonusActionSchema
                    &&s.SchemaVersion!=Snapshot.OverwatchSchema&&s.SchemaVersion!=Snapshot.OverwatchExecutionSchema
                    &&s.SchemaVersion!=Snapshot.SoldierInitialLoadoutSchema&&s.SchemaVersion!=Snapshot.SoldierInitialBuildSchema
                    &&s.SchemaVersion!=Snapshot.SoldierTacticalTechniquesSchema&&s.SchemaVersion!=Snapshot.CharacterAdvancementHistorySchema
                    &&s.SchemaVersion!=Snapshot.TacticalAssessmentSchema
                    &&s.SchemaVersion!=Snapshot.CommandStepSchema&&s.SchemaVersion!=Snapshot.SuppressionFireSchema
                    &&s.SchemaVersion!=Snapshot.DefensiveFormationSchema
                    &&!(characterAdvancement!=null&&characterAdvancement.LevelFourAdvancementEnabled
                        &&s.SchemaVersion==Snapshot.SharedCharacterAdvancementSchema)
                    &&!(huntingTrapFixture!=null&&s.SchemaVersion==Snapshot.HuntingTrapSchema)
                    &&!(dodgeActionEnabled&&s.SchemaVersion==Snapshot.DodgeSchema)
                    &&!(readyActionEnabled&&s.SchemaVersion==Snapshot.ReadyActionSchema)
                    ||s.CharacterFeatureGrants.Count(g=>g.ActorId==TestOnlyPolicy.ActorId&&g.FeatureId==CharacterFeatureIds.Overwatch
                        &&g.Origin==CharacterFeatureGrantOrigin.AutomaticClassFeature)!=1
                    ||s.CharacterFeatureGrants.Any(g=>g.ActorId==TestOnlyPolicy.ActorId&&g.FeatureId==CharacterFeatureIds.Overwatch
                        &&g.Origin==CharacterFeatureGrantOrigin.AutomaticClassFeature&&(g.MilestoneId!=""||g.GrantedRevision!=0))))return "InvalidOverwatchFoundationFixture";
                if(overwatchRuntime!=null&&((s.SchemaVersion!=Snapshot.OverwatchSchema&&s.SchemaVersion!=Snapshot.OverwatchExecutionSchema
                    &&!(huntingTrapFixture!=null&&s.SchemaVersion==Snapshot.HuntingTrapSchema)
                    &&!(dodgeActionEnabled&&s.SchemaVersion==Snapshot.DodgeSchema)
                    &&!(readyActionEnabled&&s.SchemaVersion==Snapshot.ReadyActionSchema)
                    &&!SoldierOverwatchRuntimeSchema(s))||s.OverwatchIntervals.Length<1
                    ||s.OverwatchIntervals.Any(x=>x.ActorId!=TestOnlyPolicy.ActorId)))return "InvalidOverwatchDesignationFixture";
                if(periodicRider!=null) {
                    if(s.SchemaVersion<Snapshot.PeriodicRiderSchema||s.PeriodicRiders.Any(x=>!(ammunitionBleedEnabled&&AmmunitionBleedRules.IsProfile(x))&&(x.ProfileId!=PeriodicRiderFixture.ProfileId
                        ||x.FamilyId!=PeriodicRiderFixture.FamilyId||x.SourceId!=PeriodicRiderFixture.SourceId||x.DamageType!="piercing"||x.RemainingTicks>1))
                        ||s.PeriodicRiders.Where(x=>x.Present).GroupBy(x=>x.TargetId+"|"+x.OwnerId+"|"+x.SourceId,StringComparer.Ordinal).Any(g=>g.Count()>1)
                        ||!soldierSniperShotEnabled&&s.SkillTraining.Any(x=>x.SkillId!="medicine"))return "InvalidPeriodicRiderFixture";
                }
                var miningSkills=s.SkillTraining.Where(x=>x.SkillId=="mining-tools").ToArray();
                if(miningFixture!=null) {
                    var expectedMiningWorkers=MiningTrainingWorkerIds;
                    var authoredDeposits=miningFixture.Deposits.Select(x=>x.Deposit).ToArray();
                    var authoredCategories=miningFixture.Deposits.SelectMany(x=>x.Categories).ToArray();
                    var authoredUnits=miningFixture.Deposits.SelectMany(x=>x.Units).ToArray();
                    var authoredItems=miningFixture.Deposits.SelectMany(x=>x.PhysicalItems).ToArray();
                    var authoredSurfaces=miningFixture.Deposits.SelectMany(x=>x.WorkSurfaces).ToArray();
                    var groundItems=authoredItems.Where(x=>x.Placement==PortablePlacement.Ground).ToDictionary(x=>x.Id,StringComparer.Ordinal);
                    var assayProfiles=miningFixture.AssayProfiles;
                    var assaySamples=miningFixture.AssaySamples;
                    var destructiveProfiles=miningFixture.DestructiveAssayProfiles;
                    var preparationProfiles=miningFixture.MineralPreparationProfiles;
                    if(s.SchemaVersion!=SelectedSchema
                        ||!s.MiningDeposits.Select(x=>x.Id).OrderBy(x=>x,StringComparer.Ordinal)
                            .SequenceEqual(authoredDeposits.Select(x=>x.Id).OrderBy(x=>x,StringComparer.Ordinal))
                        ||!s.MiningCategories.Select(x=>x.Id).OrderBy(x=>x,StringComparer.Ordinal)
                            .SequenceEqual(authoredCategories.Select(x=>x.Id).OrderBy(x=>x,StringComparer.Ordinal))
                        ||!s.MiningUnits.Select(x=>x.Id).OrderBy(x=>x,StringComparer.Ordinal)
                            .SequenceEqual(authoredUnits.Select(x=>x.Id).OrderBy(x=>x,StringComparer.Ordinal))
                        ||s.PortableEquipment.Count(x=>authoredItems.Any(a=>a.Id==x.Id))!=authoredItems.Length
                        ||s.Structures.Count(x=>authoredSurfaces.Any(a=>a.Id==x.Id))!=authoredSurfaces.Length
                        ||s.MiningAssayProfiles.Length!=assayProfiles.Length
                        ||!s.MiningAssayProfiles.OrderBy(x=>x.Id,StringComparer.Ordinal)
                            .Zip(assayProfiles.OrderBy(x=>x.Id,StringComparer.Ordinal),(a,b)=>a.HasSameContent(b)).All(x=>x)
                        ||s.MiningAssaySamples.Length!=assaySamples.Length
                        ||!s.MiningAssaySamples.OrderBy(x=>x.Id,StringComparer.Ordinal)
                            .Zip(assaySamples.OrderBy(x=>x.Sample.Id,StringComparer.Ordinal),(a,b)=>a.HasSameContent(b.Sample)).All(x=>x)
                        ||s.DestructiveMiningAssayProfiles.Length!=destructiveProfiles.Length
                        ||!s.DestructiveMiningAssayProfiles.OrderBy(x=>x.Id,StringComparer.Ordinal)
                            .Zip(destructiveProfiles.OrderBy(x=>x.Id,StringComparer.Ordinal),(a,b)=>a.Id==b.Id&&a.SampleId==b.SampleId
                                &&a.MethodProfileId==b.MethodProfileId&&a.SampleAmount==b.SampleAmount).All(x=>x)
                        ||s.MineralPreparationProfiles.Length!=preparationProfiles.Length
                        ||!s.MineralPreparationProfiles.OrderBy(x=>x.Id,StringComparer.Ordinal)
                            .Zip(preparationProfiles.OrderBy(x=>x.Id,StringComparer.Ordinal),(a,b)=>a.HasSameContent(b)).All(x=>x)
                        ||miningSkills.Length!=expectedMiningWorkers.Length
                        ||miningSkills.Any(x=>!expectedMiningWorkers.Contains(x.ActorId,StringComparer.Ordinal)
                            ||x.ProficiencyRank!=MiningFixtureTrainingRank(x.ActorId))
                        ||s.PortableEquipment.Where(x=>groundItems.ContainsKey(x.Id)&&x.Placement==PortablePlacement.Ground)
                            .Any(x=>!(s.SchemaVersion>=Snapshot.HavenAppraisalSchema&&s.MiningUnits.Any(u=>u.Id==x.Id
                                &&u.Status==MiningUnitStatus.Extracted&&u.ReceivedLotId==u.Id))
                                &&(x.GroundX!=groundItems[x.Id].GroundX||x.GroundY!=groundItems[x.Id].GroundY)))
                        return "InvalidMiningFixture";
                    if(miningAssistanceEnabled&&s.MiningAttempts.Any(attempt=>!MatchesMiningStartReceipt(s,attempt)))
                        return "InvalidMiningAssistantHistory";
                } else if(s.MiningDeposits.Length+s.MiningCategories.Length+s.MiningUnits.Length+s.MiningAttempts.Length
                    +s.MiningAssayProfiles.Length+s.MiningAssayAttempts.Length+s.MiningAssaySamples.Length
                    +s.DestructiveMiningAssayProfiles.Length+s.DestructiveMiningAssayAttempts.Length
                    +s.MineralPreparationProfiles.Length+s.MineralPreparationAttempts.Length!=0
                    ||prospectingFixture==null&&miningSkills.Length!=0
                    ||prospectingFixture!=null&&(miningSkills.Length!=(prospectingFixture.Trained?ProspectingWorkerIds.Length:0)
                        ||miningSkills.Any(x=>!ProspectingWorkerIds.Contains(x.ActorId,StringComparer.Ordinal)||x.ProficiencyRank!=1)))return "MiningFixtureNotSelected";
                var fishingSkills=s.SkillTraining.Where(x=>x.SkillId=="fishing-tackle").ToArray();
                if(fishingTrapProfiles.Length==0) {
                    bool harvestSelected=harvestFixture!=null;
                    if(s.FishingTrapAttempts.Length!=0||!harvestSelected&&fishingSkills.Length!=0||s.FishingOpportunities.Length!=0
                        ||!harvestSelected&&s.FishingCreatures.Length!=0||s.FishingTraps.Length!=0||s.FishingReceiveLocations.Length!=0
                        ||s.FishingTrapRetrievals.Length!=0||s.FishingStockManifests.Length!=0||s.FishingStockAllocations.Length!=0)
                        return "FishingTrapFixtureNotSelected";
                    if(harvestSelected) {
                        var expectedHarvestWorkers=HarvestWorkerIds;
                        int expectedSkills=harvestFixture.Trained?expectedHarvestWorkers.Length:0;
                    int expectedHarvestSchema=harvestPreservationExposureEnabled?Snapshot.HarvestPreservationExposureSchema
                        :harvestPreservationTreatmentEnabled?Snapshot.HarvestPreservationTreatmentSchema
                        :harvestPreservationEnabled?Snapshot.HarvestPreservationSchema:harvestFixture.SchemaVersion;
                    if(s.SchemaVersion!=expectedHarvestSchema||fishingSkills.Length!=expectedSkills
                            ||fishingSkills.Any(x=>!expectedHarvestWorkers.Contains(x.ActorId,StringComparer.Ordinal)||x.ProficiencyRank!=1)
                            ||s.FishingCreatures.Length!=1||s.FishingCreatures[0].Id!=SharedHarvestFixture.CreatureId
                            ||s.FishingCreatures[0].OriginId!=HarvestSiteId||s.FishingCreatures[0].SiteId!=HarvestSiteId
                            ||s.FishingCreatures[0].LocationId!=HarvestSiteId||s.FishingCreatures[0].CustodianId!=OffCalendarWorkerId
                            ||s.FishingCreatures[0].LifeState!=FishingCreatureLifeState.Dead
                            ||s.HarvestDonors.Length!=1||s.HarvestManifests.Length!=1
                            ||s.HarvestDonors[0].OwnerId!=OffCalendarWorkerId||s.HarvestManifests[0].SiteId!=HarvestSiteId
                            ||s.HarvestCategories.Length!=(harvestFixture.SmallFinitePool?(harvestFixture.SingleCategoryMultipleUnits?1:2):1)
                            ||s.HarvestUnits.Length!=(harvestFixture.SmallFinitePool?3:1)
                            ||!s.HarvestUnits.Any(x=>x.Id==HarvestFiniteLotId)
                            ||s.PortableEquipment.Count(x=>x.Id==SharedHarvestFixture.ToolkitId)!= (harvestFixture.HasToolkit?1:0)
                            ||s.PortableEquipment.Count(x=>x.Id==SharedHarvestFixture.KnifeId)!= (harvestFixture.HasKnife?1:0)
                            ||s.PortableEquipment.Count(x=>x.Id==SharedHarvestFixture.ContainerId)!= (harvestFixture.HasContainer?1:0)
                            ||s.PortableEquipment.Where(x=>x.Id==SharedHarvestFixture.ToolkitId||x.Id==SharedHarvestFixture.KnifeId
                                ||x.Id==SharedHarvestFixture.ContainerId).Any(x=>x.GroundX!=HarvestSiteX||x.GroundY!=HarvestSiteY)
                            ||s.Structures.Count(x=>x.Id==SharedHarvestFixture.WorkSurfaceId)!=(harvestFixture.HasWorkSurface?1:0)
                            ||s.Structures.Any(x=>x.Id==SharedHarvestFixture.WorkSurfaceId&&x.LocationId!=HarvestSiteId))
                            return "InvalidHarvestFixture";
                    } else if(s.HarvestDonors.Length+s.HarvestManifests.Length+s.HarvestCategories.Length+s.HarvestUnits.Length+s.HarvestAttempts.Length!=0)
                        return "HarvestFixtureNotSelected";
                } else if(s.SchemaVersion!=SelectedSchema
                    ||fishingSkills.Length!=fishingTrapProfiles.Select(x=>x.SetterId).Distinct(StringComparer.Ordinal).Count()
                    ||fishingTrapProfiles.GroupBy(x=>x.SetterId,StringComparer.Ordinal).Any(g=>
                        !fishingSkills.Any(skill=>skill.ActorId==g.Key&&skill.ProficiencyRank==g.First().ProficiencyRank))
                    ||s.FishingTrapAttempts.Any(x=>{
                        var profile=fishingTrapProfiles.SingleOrDefault(p=>p.TrapIdentity==x.TrapId);
                        return profile==null||x.SetterId!=profile.SetterId
                            ||(!fishingTrapResponsibilityHandoverEnabled&&x.ResponsibleHolderId!=profile.SetterId)
                            ||x.OpportunityId!=(PhysicalFishingEnabled?profile.OpportunityIdentity:SharedFishingTrapFixture.OpportunityId)
                            ||x.CreatureId!=(PhysicalFishingEnabled?profile.CreatureIdentity:SharedFishingTrapFixture.CreatureId)
                            ||x.SiteId!=(PhysicalFishingEnabled?profile.SiteIdentity:SharedFishingTrapFixture.SiteId)
                            ||(fishingTrapLegacy
                                ?(x.BaitLotId!=""||x.BaitReservationId!=""||x.BaitExposedAt.HasValue)
                                :(x.BaitLotId!=profile.BaitLotIdentity||x.BaitReservationId!=x.Id+".bait"))
                            ||x.CapturedCreatureId!=""&&x.CapturedCreatureId!=(PhysicalFishingEnabled?profile.CreatureIdentity:SharedFishingTrapFixture.CreatureId)
                            ||x.CheckDc!=0&&x.CheckDc!=profile.CatchDc;
                    })
                    ||(fishingTrapResponsibilityHandoverEnabled&&s.Actors.Any(x=>FishingTrapObligations(s,x.Id).Length>1))
                    ||PhysicalFishingEnabled&&(s.FishingOpportunities.Length!=fishingTrapProfiles.Length
                        ||s.FishingCreatures.Length!=fishingTrapProfiles.Select(x=>x.CreatureIdentity).Distinct(StringComparer.Ordinal).Count()
                        ||s.SchemaVersion>=Snapshot.FishingStockSchema&&(s.FishingStockManifests.Length!=fishingTrapProfiles
                            .Select(x=>x.SharedStockIdentity+"|"+x.StockVersionIdentity).Distinct(StringComparer.Ordinal).Count()
                            ||s.FishingStockAllocations.Length!=fishingTrapProfiles.Length)
                        ||s.SchemaVersion<Snapshot.FishingStockSchema&&(s.FishingStockManifests.Length!=0||s.FishingStockAllocations.Length!=0)
                        ||s.FishingTraps.Length!=fishingTrapProfiles.Length
                        ||s.FishingReceiveLocations.Length!=fishingTrapProfiles.Length
                        ||s.FishingTrapRetrievals.Any(x=>!fishingTrapProfiles.Any(p=>p.TrapIdentity==x.TrapId))
                        ||fishingTrapProfiles.Any(profile=>{
                            var opportunity=s.FishingOpportunities.SingleOrDefault(x=>x.Id==profile.OpportunityIdentity);
                            var creature=s.FishingCreatures.SingleOrDefault(x=>x.Id==profile.CreatureIdentity);
                            var trap=s.FishingTraps.SingleOrDefault(x=>x.TrapId==profile.TrapIdentity);
                            var receiver=s.FishingReceiveLocations.SingleOrDefault(x=>x.Id==profile.ReceiverIdentity);
                            var bait=s.Work.Lots.SingleOrDefault(x=>x.Id==profile.BaitLotIdentity);
                            return opportunity==null||creature==null||trap==null||receiver==null
                                ||opportunity.SiteId!=profile.SiteIdentity||opportunity.StockVersionId!=profile.StockVersionIdentity
                                ||opportunity.CandidateCreatureId!=profile.CreatureIdentity
                                ||creature.OriginId!=profile.SiteIdentity||creature.SiteId!=profile.SiteIdentity
                                ||creature.ProfileId!="TEST_ONLY.ordinary-river-fish.1lb"
                                ||bait==null||bait.UnitId!=SharedFishingTrapFixture.BaitUnit
                                ||trap.SiteId!=profile.SiteIdentity||trap.SupportId!=profile.SupportIdentity
                                ||trap.StructuralAc!=15||trap.CatchCapacityPounds!=10
                                ||trap.CatchCapacityCubicFeet!=new RuleQuantity(1)||trap.BodyVolumeCubicFeet!=new RuleQuantity(2)
                                ||trap.RecoveryCordFeet!=20
                                ||trap.X!=(trap.Status==FishingTrapPhysicalStatus.Retrieved?profile.ReceiverX:profile.TrapX)
                                ||trap.Y!=(trap.Status==FishingTrapPhysicalStatus.Retrieved?profile.ReceiverY:profile.TrapY)
                                ||receiver.SiteId!=profile.SiteIdentity||receiver.SupportId!=profile.ReceiverSupportIdentity
                                ||receiver.X!=profile.ReceiverX||receiver.Y!=profile.ReceiverY
                                ||receiver.CapacityPounds!=new RuleQuantity(20)||receiver.CapacityCubicFeet!=new RuleQuantity(3)
                                ||receiver.RecoveryPathFeet!=profile.RecoveryPathFeet;
                        }))
                    ||!PhysicalFishingEnabled&&(s.FishingOpportunities.Length!=0||s.FishingCreatures.Length!=0
                        ||s.FishingTraps.Length!=0||s.FishingReceiveLocations.Length!=0||s.FishingTrapRetrievals.Length!=0
                        ||s.FishingStockManifests.Length!=0||s.FishingStockAllocations.Length!=0))
                    return "InvalidFishingTrapFixture";
                string prospectingError=ValidateProspectingFixtureState(s);
                if(prospectingError!=null)return prospectingError;
                return verifyHistory();
            } catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is OverflowException || ex is System.IO.InvalidDataException) { return "InvalidSharedWorldState"; }
        }

        private string ValidateCanonicalHistory(Snapshot snapshot)
            => ReconstructCanonicalHistory(snapshot, null, out _, out _);

        private string ReconstructCanonicalHistory(Snapshot snapshot, PlanningPassage? collected,
            out byte[] canonical, out PlanningPassage? passage)
        {
            canonical = null;
            passage = null;
            var replay = Initial();
            replay.SchemaVersion = snapshot.SchemaVersion;
            foreach (var receipt in snapshot.Receipts.OrderBy(x => x.Revision)) {
                var traversal = collected?.PendingCrossing(replay, nextCharterPlanProfile.Terms);
                if (!ReplayReceipt(replay, receipt)) return "InvalidSharedWorldHistory";
                collected = collected?.Advance(replay, traversal, receipt);
            }

            // Compare every persisted subsystem, including nested tasks and consumed reservations.
            var codec = new SnapshotCodec();
            var input = codec.Encode(snapshot);
            if (!input.SequenceEqual(codec.Encode(replay))) return "InvalidSharedWorldReplay";
            canonical = input;
            passage = collected;
            return null;
        }

        private bool ReplayReceipt(Snapshot replay, CommandReceipt receipt, PlanningPassage? passage = null, bool verifiedExecution = false)
        {
            NativeReadInspectionV1.RequireExecution(NativeReadOperationV1.HistoryReplay);
            var command = CommandHistory.Read(receipt);
            if (command.ExpectedRevision != replay.Revision || Resolve(replay, command, passage, verifiedExecution) != null) return false;
            replay.Revision = receipt.Revision;
            replay.Receipts = replay.Receipts.Concat(new[] { receipt }).ToArray();
            return true;
        }
    }
}
#endif
