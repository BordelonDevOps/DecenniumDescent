using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation
{
    public enum ExecutionProfile { Laboratory, Release }
    public enum CommandVerification { FullReplay, VerifiedPrefix }
    public enum CommandKind { Move, Interact, AdvanceClock, ReserveWork, ConsumeReservation, ReleaseReservation,
        PlantCrop, TendCrop, HarvestCrop, PauseCrop, SetCropConditions,
        PortionInventory, HandleInventory, StartIntake, InterruptIntake, EnterInventoryCombat, StartWaterFill, PauseWaterFill, ResumeWaterFill, CancelWaterFill, HandleVessel, BeginFixedEncounter, EndRegularTurn, EncounterDash, SelectCombatStance, AttackClub, ResolveKnockout, StandFromProne, DropProne,
        AttackUnarmed, TacticalStep, RespondOpportunityAttack, RespondPress, Disengage, DispatchConditionEvent,
        BeginWorldStep, SuspendWorldStep, ResumeWorldStep, EndFixedEncounter,
        StartFormulaResearch, StartFormulaCopy, PauseFormulaWork, ResumeFormulaWork, CancelFormulaWork,
        DispatchCraftingMishap, StartCraftRemedy, PauseCraftRemedy,
        StartToolRepair, PauseToolRepair, ResumeToolRepair, CancelToolRepair,
        StartManufacturing, PauseManufacturing, ResumeManufacturing, CancelManufacturing, ResolveManufacturingQuality, UseAlchemyDose,
        HandlePortableEquipment, EquipPortableItem, RemovePortableItem, OpenPortableContainer, ClosePortableContainer,
        AwardCharacterMilestone, AdvanceCharacterLevel, ActivateTacticalReposition, TacticalRepositionStep,
        AttackRepeatingCrossbow, ReloadRepeatingCrossbow, DispatchFixturePeriodicRider, CurePeriodicRider,
        SetPeriodicRiderSuppression, SetPeriodicFamilyImmunity, ApplyFixtureMagicalHealing, DesignateOverwatch,
        RespondOverwatch, ResolveOverwatchRider, DoffPortableShield, WarningShot, CoveringFire, TacticalAssessment, OfferCommandStep, RespondCommandStep,
        SuppressionFire, ActivateDefensiveFormation, RespondDefensiveFormation,
        AssignExpeditionWork, CancelExpeditionWork, StartExpeditionWork,
        StartHarvest, PauseHarvest, ResumeHarvest, StartMining, PauseMining, ResumeMining,
        StartProspecting, PauseProspecting, ResumeProspecting, RecordProspectingExposure,
        StartMiningAssay, PauseMiningAssay, ResumeMiningAssay, CancelMiningAssay,
        StartMineralPreparation, PauseMineralPreparation, ResumeMineralPreparation, Hide, Search,
        StartRouteTravel, PauseRouteTravel, ResumeRouteTravel, ConsumeTestOnlyRouteMappingResult, Dodge,
        PauseCacheExcavation, ResumeCacheExcavation, Ready, RespondReady,
        StartRouteMappingWork, PauseRouteMappingWork, ResumeRouteMappingWork,
        StartRouteReconnaissance, PauseRouteReconnaissance, ResumeRouteReconnaissance,
        ScheduleRestWatch, BeginRest, InterruptRest, ResolveExpeditionStrainRecovery,
        BeginMoraleRest, InterruptMoraleRest, BeginHavenCare, InterruptHavenCare,
        BeginCampUse, EndCampUse, BeginLyingLow, EndLyingLow,
        StartTemporaryCampConstruction, PauseTemporaryCampConstruction,
        ResumeTemporaryCampConstruction, ResolveTemporaryCampConstruction,
        StartRecipe347, PauseRecipe347, ResumeRecipe347, CancelRecipe347, ResolveRecipe347Quality,
        StartHarvestRequirementWork, PauseHarvestRequirementWork, ResumeHarvestRequirementWork,
        StartHarvestPreservationTreatment, RecordHarvestPreservationExposure,
        HandoverFishingTrapResponsibility,
        StartHavenAppraisal, PauseHavenAppraisal, ResumeHavenAppraisal, CancelHavenAppraisal,
        StartHavenSale, PauseHavenSale, ResumeHavenSale, FinalizeHavenSale, CancelHavenSale, PurchaseHavenMeal,
        StartExpeditionBill, PauseExpeditionBill, ResumeExpeditionBill, FinalizeExpeditionBill, CancelExpeditionBill, CloseExpeditionEpisode,
        StartNextCharterPlan, PauseNextCharterPlan, ResumeNextCharterPlan, FinalizeNextCharterPlan, CancelNextCharterPlan, InspectNextCharterPlan,
        AcceptNextCharter, WithdrawNextCharter, InspectNextCharterAgreement,
        StartCharterAttempt, ObserveCharterApproach, AbortCharterAttempt, InspectCharterAttempt,
        BeginReinforcementApproach, CancelReinforcementApproach,
        DeclareRetreat, AttemptRetreatEscape, AbandonRetreat, CancelExplorationSearch, CancelExplorationHide, StabilizeCompanion, StartWoundTreatment, InterruptWoundTreatment, ConsumeDecay, BeginShortRest, InterruptShortRest, BeginMutationShortRest, UseHealingRite, CastKnownSpell, AcquireEarnedSpell, UseIntimidatingPresence,
        GroundCastingStrain, EndSpellConcentration, FocusDetectedAura, RespondSanctuary, BeginLongRest, InterruptLongRest, UseDivineInvocation, AttackCreatureFeature, TearExposedSeal, UseConsecrate, SniperShot, AttackMeleeWeapon, HandleMeleeWeapon, ReleaseMeleeGrip, SelectMercyBeneficiaries, UseLayOnHands, ResolveMercifulSmite, AllocateMercifulSmiteHealing, BeginPoisonPreparation, InterruptPoisonPreparation, ApplyPreparedPoison, UseDivineSmite, BeginCampfireApproach, DeclareCampfireOpening, ResolveCampfireInitiativeTie, CancelCampfireActivity, DiscardCampfireOpening, UseFeint, UseRighteousChallenge, UseBolsteringPresence, UseProtectiveStance, RespondInterpose,
        PrepareOverwatch, CancelPreparedOverwatch, PrepareBackstab, CancelPreparedBackstab,
        UseCunningMovement, UseVanish, StartSacredChant, MaintainSacredChant, EndSacredChant,
        CastArcaneWard, CastSanctuary, CastSpareTheDying, CastShield, DeclineShield, EndSanctuary, UseTraumaResponse, TakeGuard }
    public enum Outcome { Rejected, Committed, Duplicate }

    // DTOs are detached copies. No caller ever receives the owned simulation state.
    public sealed class ActorState
    {
        public string Id;
        public int X, Y, Tokens;
        public ActorState Copy() => (ActorState)MemberwiseClone();
    }
    public sealed class ObjectState
    {
        public string Id;
        public int X, Y;
        public bool Opened;
        public ObjectState Copy() => (ObjectState)MemberwiseClone();
    }
    public sealed class CommandReceipt
    {
        public string Principal, Id, Fingerprint;
        public long Revision;
        public CommandReceipt Copy() => new CommandReceipt {
            Principal = Principal, Id = Id, Fingerprint = Fingerprint, Revision = Revision
        };

        // History rows are mutable. Every copy must own its own rows even if
        // the immutable text is shared. Reserve the exact size for an append.
        internal static CommandReceipt[] CopyRows(CommandReceipt[] source, CommandReceipt append = null)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            var rows = new CommandReceipt[checked(source.Length + (append == null ? 0 : 1))];
            for (int i = 0; i < source.Length; ++i) rows[i] = source[i].Copy();
            if (append != null) rows[source.Length] = append;
            return rows;
        }
    }
    public sealed class Snapshot
    {
        public const int Schema = 1;
        public const int WorkSchema = 2;
        public const int CropSchema = 3;
        public const int InventorySchema = 4;
        public const int VesselSchema = 5;
        public const int MovableVesselSchema = 6;
        public const int EncounterSchema = 7;
        public const int ActorLifeSchema = 8;
        public const int ClubAttackSchema = 9;
        public const int PostureSchema = 10;
        public const int TacticalMovementSchema = 11;
        public const int ConditionSchema = 12;
        public const int SharedWorldSchema = 13;
        public const int CalendarCombatSchema = 14;
        public const int FormulaWorkSchema = 15;
        public const int CraftingConsequenceSchema = 16;
        public const int RepairWorkSchema = 17;
        public const int ManufacturingSchema = 18;
        public const int SupplyCacheSchema = 19;
        public const int PortableEquipmentSchema = 20;
        public const int CharacterAdvancementSchema = 21;
        public const int RepeatingCrossbowSchema = 22;
        public const int PeriodicRiderSchema = 23;
        public const int SharedBonusActionSchema = 24;
        public const int OverwatchSchema = 25;
        public const int OverwatchExecutionSchema = 26;
        public const int SoldierInitialLoadoutSchema = 27;
        public const int SoldierInitialBuildSchema = 28;
        public const int SoldierTacticalTechniquesSchema = 29;
        public const int CharacterAdvancementHistorySchema = 30;
        public const int TacticalAssessmentSchema = 31;
        public const int CommandStepSchema = 32;
        public const int SuppressionFireSchema = 33;
        public const int DefensiveFormationSchema = 34;
        public const int FishingTrapLegacySchema = 35;
        public const int FishingTrapBaitSchema = 36;
        public const int FishingTrapSchema = 37;
        public const int FishingStockSchema = 38;
        public const int ExpeditionAssignmentSchema = 39;
        public const int OffCalendarActivitySchema = 40;
        public const int HarvestSchema = 41;
        public const int HarvestManifestSchema = 42;
        public const int MiningSchema = 43;
        public const int ProspectingSchema = 44;
        public const int MiningAssaySchema = 45;
        public const int DestructiveMiningAssaySchema = 46;
        public const int MiningExpeditionAssignmentSchema = 47;
        public const int MineralPreparationSchema = 48;
        public const int MiningToolCandidateSchema = 49;
        public const int OrdinaryReceptacleSchema = 50;
        public const int ObservationSchema = 51;
        public const int ExpeditionRouteSchema = 52;
        public const int RouteObservationSchema = 53;
        public const int RouteMappingSchema = 54;
        public const int HuntingTrapSchema = 55;
        public const int DodgeSchema = 56;
        public const int BuriedCacheSchema = 57;
        public const int ReadyActionSchema = 58;
        public const int RouteMappingWorkSchema = 59;
        public const int RouteReconnaissanceSchema = 60;
        public const int SharedCharacterAdvancementSchema = 61;
        public const int DailyProvisioningSchema = 62;
        public const int RestDebtSchema = 63;
        public const int ExpeditionStrainRecoverySchema = 64;
        public const int MoraleRestSchema = 65;
        public const int HavenCareSchema = 66;
        public const int ExpeditionPressureSchema = 67;
        public const int ExpeditionPressureLifecycleSchema = 68;
        public const int ExpeditionCampUseSchema = 69;
        public const int TemporaryCampConstructionSchema = 70;
        public const int PortableStorageSchema = 71;
        public const int Recipe347Schema = 72;
        public const int PortableCountedLotSchema = 73;
        public const int HarvestPreservationSchema = 74;
        public const int HarvestPreservationTreatmentSchema = 75;
        public const int HarvestPreservationExposureSchema = 76;
        public const int MiningAssistantSchema = 77;
        public const int HavenAppraisalSchema = 78;
        public const int HavenSaleSchema = 79;
        public const int HavenMealSchema = 80;
        public const int ExpeditionBillSchema = 81;
        public const int ExpeditionEpisodeCloseSchema = 82;
        public const int NextCharterPlanSchema = 83;
        public const int NextCharterAgreementSchema = 84;
        public const int CharterAttemptSchema = 85;
        public const int LaterEncounterSchema = 86;
        public const int ReinforcementSchema = 87;
        public const int RetreatSchema = 88;
        public const int ReengagementSchema = 89;
        public const int SurpriseEntrySchema = 90;
        public const int ExplorationSearchSchema = 91;
        public const int ExplorationHideSchema = 92;
        public const int ConnectedExplorationObservationSchema = 93;
        public const int ConnectedBloodSpecimenSchema = 94;
        public const int ConnectedRecipe4BatchSchema = 95;
        public const int ConnectedCarriedVialSchema = 96;
        public const int ConnectedStowedVialSchema = 97;
        public const int ConnectedTacticalVialSchema = 98;
        public const int ConnectedCompanionDoseSchema = 99;
        public const int ConnectedCompanionStabilizationSchema = 100;
        public const int ConnectedWoundTreatmentSchema = 101;
        public const int ConnectedConsumeDecaySchema = 102;
        public const int ConnectedShortRestSchema = 103;
        public const int ConnectedFleshWardenSchema = 104;
        public const int ConnectedClericRpSchema = 105;
        public const int ConnectedClericRepertoireSchema = 106;
        public const int ConnectedFrightenedSchema = 107;
        public const int ConnectedClericSettlementSchema = 108;
        public const int ConnectedClericCastingSchema = 109;
        public const int ConnectedClericLongRestSchema = 110;
        public const int PostRecoveryEncounterSchema = 111;
        public const int BishopEntrySchema = 112;
        public const int DeclaredGeometrySchema = 113;
        public const int FerryWraithSchema = 114;
        public const int ConsecrationSchema = 115;
        public const int OrdinaryMagicSchema = 116;
        public const int CampfireGenesisSchema = 117;
        public const int CampfireMeleeSchema = 118;
        public const int CampfireHealingSchema = 119;
        public const int CampfireConsecrationSchema = 120;
        public const int CampfireInvocationSchema = 121;
        public const int CampfireLayOnHandsSchema = 122;
        public const int CampfireSmiteSchema = 123;
        public const int CampfireBlessingSchema = 124;
        public const int CampfirePoisonSchema = 125;
        public const int CampfireOverwatchSchema = 126;
        public const int CampfireTechniquesSchema = 127;
        public const int CampfireRepositionSchema = 128;
        // 129 and 130 are reserved for separately preserved work.
        public const int CampfireHazardSchema = 131;
        public const int CampfireDivineSmiteSchema = 132;
        public const int CampfireApproachSchema = 133;
        public const int CampfireCompletionSchema = 134;
        public const int MaxActors = 64;
        public const int MaxCropBatches = 8;
        public const int MaxCropWorkRecords = 128;
        // Technical bound keeps the entire snapshot within the existing 1 MiB save limit,
        // including maximum-length identities and a full receipt history. Not a game rule.
        public const int MaxWorkRecords = 256;
        public int SchemaVersion = Schema;
        public string ContentFingerprint;
        public bool TestOnly;
        public long Revision, Clock;
        public uint RandomState;
        public ActorState[] Actors;
        public ObjectState[] Objects;
        public CommandReceipt[] Receipts;
        // Schema 1 uses synthetic Clock ticks only. Schema 2 uses exact RuleClock only,
        // with Clock fixed at zero. No conversion or implicit save migration exists.
        public RuleTime RuleClock;
        public WorkLedger Work;
        public CropBatchRecord[] Crops = Array.Empty<CropBatchRecord>();
        public CropPlotRecord[] CropPlots = Array.Empty<CropPlotRecord>();
        public CropFoodRecord[] CropFood = Array.Empty<CropFoodRecord>();
        public InventoryLotRecord[] InventoryLots = Array.Empty<InventoryLotRecord>();
        public IntakeRecord[] Intakes = Array.Empty<IntakeRecord>();
        public HandlingRecord[] Handling = Array.Empty<HandlingRecord>();
        public bool InventoryCombat;
        public string InventoryTurnActor = "";
        public int InventoryInteractions;
        public WaterVesselRecord[] Vessels = Array.Empty<WaterVesselRecord>();
        public VesselContentRecord[] VesselContents = Array.Empty<VesselContentRecord>();
        public WaterFillRecord[] WaterFills = Array.Empty<WaterFillRecord>();
        public VesselHandlingRecord[] VesselMoves = Array.Empty<VesselHandlingRecord>();
        public ActorCharacterRecord[] Characters = Array.Empty<ActorCharacterRecord>();
        public CreatureActorRecord[] Creatures = Array.Empty<CreatureActorRecord>();
        public TypedDamageRecord[] TypedDamage = Array.Empty<TypedDamageRecord>();
        public ActorLifeRecord[] Lives = Array.Empty<ActorLifeRecord>();
        public ActorLifeEvent[] LifeEvents = Array.Empty<ActorLifeEvent>();
        public ActorMovementRecord[] ActorMovement = Array.Empty<ActorMovementRecord>();
        public ClubInstance[] Clubs = Array.Empty<ClubInstance>();
        public StanceSelectionRecord[] Stances = Array.Empty<StanceSelectionRecord>();
        public DodgeRecord[] Dodges = Array.Empty<DodgeRecord>();
        public ReadyActionRecord[] ReadyActions = Array.Empty<ReadyActionRecord>();
        public ReadyOccurrenceRecord[] ReadyOccurrences = Array.Empty<ReadyOccurrenceRecord>();
        public MeleeAttackRecord[] MeleeAttacks = Array.Empty<MeleeAttackRecord>();
        public PressRecord[] Presses = Array.Empty<PressRecord>();
        public ActorTacticalRecord[] TacticalActors = Array.Empty<ActorTacticalRecord>();
        public TacticalMoveRecord[] TacticalMoves = Array.Empty<TacticalMoveRecord>();
        public PressOfferRecord[] PressOffers = Array.Empty<PressOfferRecord>();
        public ConditionJournal[] Conditions = Array.Empty<ConditionJournal>();
        public FixedEncounterRecord Encounter;
        public ClosedEncounterRecord[] ClosedEncounters = Array.Empty<ClosedEncounterRecord>();
        public WorldScheduleRecord WorldSchedule;
        public WorldIntervalRecord[] WorldIntervals = Array.Empty<WorldIntervalRecord>();
        public WorldTraversalRecord[] WorldTraversals = Array.Empty<WorldTraversalRecord>();
        public FormulaWorkRecord[] FormulaWork = Array.Empty<FormulaWorkRecord>();
        public DyingCadenceRecord[] DyingCadences = Array.Empty<DyingCadenceRecord>();
        public WorldLifeMarkerRecord[] WorldLifeMarkers = Array.Empty<WorldLifeMarkerRecord>();
        public ObjectStructureRecord[] Structures = Array.Empty<ObjectStructureRecord>();
        public CraftingIncidentRecord[] CraftingIncidents = Array.Empty<CraftingIncidentRecord>();
        public RepairWorkRecord[] RepairWork = Array.Empty<RepairWorkRecord>();
        public ManufacturingOrderRecord[] ManufacturingOrders = Array.Empty<ManufacturingOrderRecord>();
        public TradeProgressRecord[] Trades = Array.Empty<TradeProgressRecord>();
        public AlchemyDoseRecord[] AlchemyDoses = Array.Empty<AlchemyDoseRecord>();
        public ManufacturingAdvanceRecord ManufacturingAdvance;
        public SupplyCacheRecord[] SupplyCaches = Array.Empty<SupplyCacheRecord>();
        public SupplyCacheAttemptRecord[] SupplyCacheAttempts = Array.Empty<SupplyCacheAttemptRecord>();
        public SupplyCacheEquipmentRecord[] SupplyCacheEquipment = Array.Empty<SupplyCacheEquipmentRecord>();
        public BuriedCacheSiteRecord[] BuriedCacheSites = Array.Empty<BuriedCacheSiteRecord>();
        public CacheExcavationRecord[] CacheExcavations = Array.Empty<CacheExcavationRecord>();
        public PortableEquipmentRecord[] PortableEquipment = Array.Empty<PortableEquipmentRecord>();
        public PortableHandlingRecord[] PortableHandling = Array.Empty<PortableHandlingRecord>();
        public PortableStorageProfileRecord[] PortableStorageProfiles = Array.Empty<PortableStorageProfileRecord>();
        public EncounterDashRecord[] EncounterDashes = Array.Empty<EncounterDashRecord>();
        public CharacterMilestoneRecord[] CharacterMilestones = Array.Empty<CharacterMilestoneRecord>();
        public CharacterHitDieRecord[] CharacterHitDice = Array.Empty<CharacterHitDieRecord>();
        public CharacterFeatureGrantRecord[] CharacterFeatureGrants = Array.Empty<CharacterFeatureGrantRecord>();
        public CharacterAdvancementRecord[] CharacterAdvancements = Array.Empty<CharacterAdvancementRecord>();
        public CharacterFeatureRuntimeRecord[] CharacterFeatureRuntime = Array.Empty<CharacterFeatureRuntimeRecord>();
        public TacticalCoverRecord[] TacticalCovers = Array.Empty<TacticalCoverRecord>();
        public RepeatingCrossbowRecord[] RepeatingCrossbows = Array.Empty<RepeatingCrossbowRecord>();
        public AmmunitionLotRecord[] AmmunitionLots = Array.Empty<AmmunitionLotRecord>();
        public RangedCombatantRecord[] RangedCombatants = Array.Empty<RangedCombatantRecord>();
        public RangedAttackRecord[] RangedAttacks = Array.Empty<RangedAttackRecord>();
        public PeriodicRiderRecord[] PeriodicRiders = Array.Empty<PeriodicRiderRecord>();
        public PeriodicRiderEventRecord[] PeriodicRiderEvents = Array.Empty<PeriodicRiderEventRecord>();
        public PeriodicFamilyImmunityRecord[] PeriodicImmunities = Array.Empty<PeriodicFamilyImmunityRecord>();
        public SkillTrainingRecord[] SkillTraining = Array.Empty<SkillTrainingRecord>();
        public ActorBonusActionRecord[] BonusActions = Array.Empty<ActorBonusActionRecord>();
        public CharacterInitialClassSelectionRecord[] InitialClassSelections = Array.Empty<CharacterInitialClassSelectionRecord>();
        public CharacterInitialLoadoutRecord[] InitialCharacterLoadouts = Array.Empty<CharacterInitialLoadoutRecord>();
        public ShieldStationarityRecord[] ShieldStationarity = Array.Empty<ShieldStationarityRecord>();
        public OverwatchIntervalRecord[] OverwatchIntervals = Array.Empty<OverwatchIntervalRecord>();
        public OverwatchDesignationRecord[] OverwatchDesignations = Array.Empty<OverwatchDesignationRecord>();
        public OverwatchOfferRecord[] OverwatchOffers = Array.Empty<OverwatchOfferRecord>();
        public OverwatchRiderChoiceRecord[] OverwatchRiderChoices = Array.Empty<OverwatchRiderChoiceRecord>();
        public TacticalAllyRecord[] TacticalAllies = Array.Empty<TacticalAllyRecord>();
        public SoldierTacticalEffectRecord[] SoldierTacticalEffects = Array.Empty<SoldierTacticalEffectRecord>();
        public TacticalAttackAuditRecord[] TacticalAttackAudits = Array.Empty<TacticalAttackAuditRecord>();
        public TacticalAssessmentRecord[] TacticalAssessments = Array.Empty<TacticalAssessmentRecord>();
        public CommandStepOfferRecord[] CommandStepOffers = Array.Empty<CommandStepOfferRecord>();
        public SuppressionFireVolleyRecord[] SuppressionFireVolleys = Array.Empty<SuppressionFireVolleyRecord>();
        public SuppressionSlowRecord[] SuppressionSlows = Array.Empty<SuppressionSlowRecord>();
        public DefensiveFormationActivationRecord[] DefensiveFormations = Array.Empty<DefensiveFormationActivationRecord>();
        public FishingTrapAttemptRecord[] FishingTrapAttempts = Array.Empty<FishingTrapAttemptRecord>();
        public FishingOpportunityRecord[] FishingOpportunities = Array.Empty<FishingOpportunityRecord>();
        public FishingStockManifestRecord[] FishingStockManifests = Array.Empty<FishingStockManifestRecord>();
        public FishingStockAllocationRecord[] FishingStockAllocations = Array.Empty<FishingStockAllocationRecord>();
        public FishingCreatureBodyRecord[] FishingCreatures = Array.Empty<FishingCreatureBodyRecord>();
        public FishingTrapPhysicalRecord[] FishingTraps = Array.Empty<FishingTrapPhysicalRecord>();
        public FishingReceiveLocationRecord[] FishingReceiveLocations = Array.Empty<FishingReceiveLocationRecord>();
        public FishingTrapRetrievalRecord[] FishingTrapRetrievals = Array.Empty<FishingTrapRetrievalRecord>();
        public ExpeditionWorkAssignmentRecord[] ExpeditionAssignments = Array.Empty<ExpeditionWorkAssignmentRecord>();
        public WorldActivityIntervalRecord[] WorldActivityIntervals = Array.Empty<WorldActivityIntervalRecord>();
        public HarvestDonorRecord[] HarvestDonors = Array.Empty<HarvestDonorRecord>();
        public HarvestManifestRecord[] HarvestManifests = Array.Empty<HarvestManifestRecord>();
        public HarvestCategoryRecord[] HarvestCategories = Array.Empty<HarvestCategoryRecord>();
        public HarvestMaterialUnitRecord[] HarvestUnits = Array.Empty<HarvestMaterialUnitRecord>();
        public HarvestAttemptRecord[] HarvestAttempts = Array.Empty<HarvestAttemptRecord>();
        public HarvestRequirementWorkRecord[] HarvestRequirementWorks = Array.Empty<HarvestRequirementWorkRecord>();
        public HarvestPreservationTreatmentAttemptRecord[] HarvestPreservationTreatmentAttempts = Array.Empty<HarvestPreservationTreatmentAttemptRecord>();
        public HarvestPreservationEvidenceRecord[] HarvestPreservationEvidence = Array.Empty<HarvestPreservationEvidenceRecord>();
        public MiningDepositRecord[] MiningDeposits = Array.Empty<MiningDepositRecord>();
        public MiningCategoryRecord[] MiningCategories = Array.Empty<MiningCategoryRecord>();
        public MiningMaterialUnitRecord[] MiningUnits = Array.Empty<MiningMaterialUnitRecord>();
        public MiningAttemptRecord[] MiningAttempts = Array.Empty<MiningAttemptRecord>();
        public HavenAppraisalRecord[] HavenAppraisals = Array.Empty<HavenAppraisalRecord>();
        public HavenSaleRecord[] HavenSales = Array.Empty<HavenSaleRecord>();
        public HavenMealPurchaseRecord[] HavenMealPurchases = Array.Empty<HavenMealPurchaseRecord>();
        public ExpeditionBillCharter ExpeditionBillCharter;
        public ExpeditionBillRecord[] ExpeditionBills = Array.Empty<ExpeditionBillRecord>();
        public ExpeditionEpisodeCloseRecord ExpeditionEpisodeClose;
        public NextCharterPlanRecord[] NextCharterPlans = Array.Empty<NextCharterPlanRecord>();
        public NextCharterAgreementRecord NextCharterAgreement;
        public CharterAttemptRecord CharterAttempt;
        public LaterEncounterRecord LaterEncounter;
        public ReinforcementRecord Reinforcement;
        public RetreatRecord Retreat;
        public ReengagementRecord Reengagement;
        public SurpriseEntryRecord SurpriseEntry;
        public ExplorationSearchRecord ExplorationSearch;
        public ExplorationHideRecord ExplorationHide;
        public ConnectedBloodSpecimen BloodSpecimen;
        public ConnectedRecipe4Batch ConnectedBatch;
        public bool ConnectedCarriedVial;
        public bool ConnectedStowedVial;
        public bool ConnectedTacticalVial;
        public bool ConnectedCompanionDose;
        public bool ConnectedCompanionStabilization;
        public CompanionStabilizationAttempt[] CompanionStabilizations = Array.Empty<CompanionStabilizationAttempt>();
        public bool ConnectedWoundTreatment;
        public WoundTreatmentRecord[] WoundTreatments = Array.Empty<WoundTreatmentRecord>();
        public bool ConnectedConsumeDecay;
        public ConsumeDecayRecord ConsumeDecay;
        public bool ConnectedShortRest;
        public ShortRestRecord[] ShortRests = Array.Empty<ShortRestRecord>();
        public bool ConnectedFleshWarden;
        public FleshWardenRecord FleshWarden;
        public bool ConnectedClericRp;
        public bool ConnectedClericRepertoire;
        public bool ConnectedFrightened;
        public bool ConnectedClericSettlement;
        public bool ConnectedClericCasting;
        public bool ConnectedClericLongRest;
        public PostRecoveryEncounterRecord PostRecoveryEncounter;
        public BishopEntryRecord BishopEntry;
        public DeclaredGeometryRecord DeclaredGeometry;
        public FerryWraithRecord FerryWraith;
        public ConsecrationRecord Consecration;
        public MagicalActivityCalendarRecord OrdinaryMagic;
        public CampfireGenesisRecord CampfireGenesis;
        public SourceWeaponReadinessRecord[] MeleeWeaponReadiness = Array.Empty<SourceWeaponReadinessRecord>();
        public SourceAuraOfFaithSaveRecord[] SourceAuraSaves = Array.Empty<SourceAuraOfFaithSaveRecord>();
        public SourceRadianceUseRecord[] SourceRadianceUses = Array.Empty<SourceRadianceUseRecord>();
        public SourceAuraHealingRecord[] SourceAuraHealing = Array.Empty<SourceAuraHealingRecord>();
        public SourceConsecrationRecord SourceConsecration;
        public SourceInvocationRecord SourceInvocation;
        public SourceLayOnHandsRecord SourceLayOnHands;
        public SourceSmiteRecord SourceSmite;
        public SourceBlessingRecord SourceBlessing;
        public SourcePoisonRecord SourcePoison;
        public SourceCampfireHazardRecord SourceHazard;
        public SourceDivineSmiteRecord SourceDivineSmite;
        public SourceApproachRecord SourceApproach;
        public SourceChantState SourceChant;
        public SourceWardState SourceWard;
        public SourceTraumaUse[] SourceTrauma = Array.Empty<SourceTraumaUse>();
        public SourceGuardUse SourceGuard;
        public SourceProtectiveUse SourceProtective;
        public SourceChallengeUse SourceChallenge;
        public SourceBolsteringUse SourceBolstering;
        public SourceFeintUse[] SourceFeints = Array.Empty<SourceFeintUse>();
        public MercyStartOfferRecord MercyPending;
        public SourceMercySelectionRecord[] MercySelections = Array.Empty<SourceMercySelectionRecord>();
        public SourceMercyHealingRecord[] MercyHealing = Array.Empty<SourceMercyHealingRecord>();
        public SourceMercyNecroticRecord[] MercyNecrotic = Array.Empty<SourceMercyNecroticRecord>();
        public CampfireResourcePoolRecord[] CampfireResources = Array.Empty<CampfireResourcePoolRecord>();
        public ClericLongRestRecord[] ClericLongRests = Array.Empty<ClericLongRestRecord>();
        public ClericLongRestSettlementRecord[] ClericLongRestSettlements = Array.Empty<ClericLongRestSettlementRecord>();
        public ConvictionBalanceRecord ConvictionBalance;
        public CastingStrainRecord[] CastingStrain = Array.Empty<CastingStrainRecord>();
        public SpellCastRecord[] SpellCasts = Array.Empty<SpellCastRecord>();
        public CastingActivityRecord[] CastingActivities = Array.Empty<CastingActivityRecord>();
        public CastingTurnEndRecord[] CastingTurnEnds = Array.Empty<CastingTurnEndRecord>();
        public SpellEffectRecord[] SpellEffects = Array.Empty<SpellEffectRecord>();
        public GuidanceUseRecord[] GuidanceUses = Array.Empty<GuidanceUseRecord>();
        public SpellSaveRecord[] SpellSaves = Array.Empty<SpellSaveRecord>();
        public SanctuaryAdmissionRecord[] SanctuaryAdmissions = Array.Empty<SanctuaryAdmissionRecord>();
        public DetectMagicFocusRecord[] DetectMagicFocuses = Array.Empty<DetectMagicFocusRecord>();
        public ConsumableContaminationRecord[] ConsumableContamination = Array.Empty<ConsumableContaminationRecord>();
        public ClericMilestoneDeclaration ClericMilestone;
        public ClericObjectiveCompletion ClericObjective;
        public ClericInvocationPathRecord ClericInvocationPath;
        public ConvictionCapacityRecord ConvictionCapacity;
        public RadianceUseRecord[] RadianceUses = Array.Empty<RadianceUseRecord>();
        public WarriorAbilityChoiceRecord[] WarriorAbilityChoices = Array.Empty<WarriorAbilityChoiceRecord>();
        public CharacterAbilityRechargeRecord[] AbilityRecharges = Array.Empty<CharacterAbilityRechargeRecord>();
        public FrightenedUseRecord[] FrightenedUses = Array.Empty<FrightenedUseRecord>();
        public FrightenedSaveRecord[] FrightenedSaves = Array.Empty<FrightenedSaveRecord>();
        public FrightenedTimingRecord[] FrightenedTimings = Array.Empty<FrightenedTimingRecord>();
        public KnownSpellRecord[] KnownSpells = Array.Empty<KnownSpellRecord>();
        public ClericClassEntryRecord ClericEntry;
        public ResonancePoolRecord[] ResonancePools = Array.Empty<ResonancePoolRecord>();
        public HealingRiteRecord[] HealingRites = Array.Empty<HealingRiteRecord>();
        public int WireSchemaVersion => CampfireCompletionProfile.IsSelected(this) ? CampfireCompletionSchema : CampfireApproachProfile.IsSelected(this) ? CampfireApproachSchema : CampfireDivineSmiteProfile.IsSelected(this) ? CampfireDivineSmiteSchema : CampfireHazardProfile.IsSelected(this) ? CampfireHazardSchema : CampfireRepositionProfile.IsSelected(this) ? CampfireRepositionSchema : CampfireTechniquesProfile.IsSelected(this) ? CampfireTechniquesSchema : CampfireOverwatchProfile.IsSelected(this) ? CampfireOverwatchSchema : CampfirePoisonProfile.IsSelected(this) ? CampfirePoisonSchema : CampfireBlessingProfile.IsSelected(this) ? CampfireBlessingSchema : CampfireSmiteProfile.IsSelected(this) ? CampfireSmiteSchema : CampfireLayOnHandsProfile.IsSelected(this) ? CampfireLayOnHandsSchema : CampfireInvocationProfile.IsSelected(this) ? CampfireInvocationSchema : CampfireConsecrationProfile.IsSelected(this) ? CampfireConsecrationSchema : CampfireHealingProfile.IsSelected(this) ? CampfireHealingSchema : CampfireMeleeProfile.IsSelected(this) ? CampfireMeleeSchema : CampfireGenesis != null ? CampfireGenesisSchema
            : OrdinaryMagic != null ? OrdinaryMagicSchema
            : Consecration != null ? ConsecrationSchema
            : FerryWraith != null ? FerryWraithSchema
            : DeclaredGeometry != null ? DeclaredGeometrySchema
            : BishopEntry != null ? BishopEntrySchema
            : PostRecoveryEncounter != null ? PostRecoveryEncounterSchema
            : ConnectedClericLongRest ? ConnectedClericLongRestSchema
            : ConnectedClericCasting ? ConnectedClericCastingSchema
            : ConnectedClericSettlement ? ConnectedClericSettlementSchema
            : ConnectedFrightened ? ConnectedFrightenedSchema
            : ConnectedClericRepertoire ? ConnectedClericRepertoireSchema
            : ConnectedClericRp ? ConnectedClericRpSchema
            : ConnectedFleshWarden ? ConnectedFleshWardenSchema
            : ConnectedShortRest ? ConnectedShortRestSchema
            : ConnectedConsumeDecay ? ConnectedConsumeDecaySchema
            : ConnectedWoundTreatment ? ConnectedWoundTreatmentSchema
            : ConnectedCompanionStabilization ? ConnectedCompanionStabilizationSchema
            : ConnectedCompanionDose ? ConnectedCompanionDoseSchema
            : ConnectedTacticalVial ? ConnectedTacticalVialSchema
            : ConnectedStowedVial ? ConnectedStowedVialSchema
            : ConnectedCarriedVial ? ConnectedCarriedVialSchema
            : ConnectedBatch != null ? ConnectedRecipe4BatchSchema
            : BloodSpecimen != null ? ConnectedBloodSpecimenSchema : ExplorationHide != null
            ? ConnectedExplorationObservation.IsSelected(this) ? ConnectedExplorationObservationSchema : ExplorationHideSchema
            : ExplorationSearch != null ? ExplorationSearchSchema : SchemaVersion;
        public ProspectingPatchRecord[] ProspectingPatches = Array.Empty<ProspectingPatchRecord>();
        public ProspectingExposureRecord[] ProspectingExposures = Array.Empty<ProspectingExposureRecord>();
        public ProspectingAttemptRecord[] ProspectingAttempts = Array.Empty<ProspectingAttemptRecord>();
        public MiningAssayProfileRecord[] MiningAssayProfiles = Array.Empty<MiningAssayProfileRecord>();
        public MiningAssayAttemptRecord[] MiningAssayAttempts = Array.Empty<MiningAssayAttemptRecord>();
        public MiningAssaySampleRecord[] MiningAssaySamples = Array.Empty<MiningAssaySampleRecord>();
        public DestructiveMiningAssayProfileRecord[] DestructiveMiningAssayProfiles = Array.Empty<DestructiveMiningAssayProfileRecord>();
        public DestructiveMiningAssayAttemptRecord[] DestructiveMiningAssayAttempts = Array.Empty<DestructiveMiningAssayAttemptRecord>();
        public MineralPreparationProfileRecord[] MineralPreparationProfiles = Array.Empty<MineralPreparationProfileRecord>();
        public MineralPreparationAttemptRecord[] MineralPreparationAttempts = Array.Empty<MineralPreparationAttemptRecord>();
        public MiningToolCandidateProfileRecord[] MiningToolCandidateProfiles = Array.Empty<MiningToolCandidateProfileRecord>();
        public MiningToolInstanceStateRecord[] MiningToolInstanceStates = Array.Empty<MiningToolInstanceStateRecord>();
        public MiningToolUseRecord[] MiningToolUses = Array.Empty<MiningToolUseRecord>();
        public TestOnlyRecipe347FormulaAccessRecord[] Recipe347FormulaAccess = Array.Empty<TestOnlyRecipe347FormulaAccessRecord>();
        public TestOnlyTradeSpecialtyRecord[] Recipe347TradeSpecialties = Array.Empty<TestOnlyTradeSpecialtyRecord>();
        public TestOnlyRecipe347WorkshopRecord[] Recipe347Workshops = Array.Empty<TestOnlyRecipe347WorkshopRecord>();
        public Recipe347WorkOrderRecord[] Recipe347WorkOrders = Array.Empty<Recipe347WorkOrderRecord>();
        public Recipe347OutputProvenanceRecord[] Recipe347Outputs = Array.Empty<Recipe347OutputProvenanceRecord>();
        public Recipe347MiningToolProfileRecord[] Recipe347MiningToolProfiles = Array.Empty<Recipe347MiningToolProfileRecord>();
        public Recipe347MiningToolUseEvidenceRecord[] Recipe347MiningToolUseEvidence = Array.Empty<Recipe347MiningToolUseEvidenceRecord>();
        public Recipe347MiningToolWorkSegmentRecord[] Recipe347MiningToolWorkSegments = Array.Empty<Recipe347MiningToolWorkSegmentRecord>();
        public OrdinaryReceptacleLockRecord[] OrdinaryReceptacleLocks = Array.Empty<OrdinaryReceptacleLockRecord>();
        public OrdinaryReceptacleAttemptRecord[] OrdinaryReceptacleAttempts = Array.Empty<OrdinaryReceptacleAttemptRecord>();
        public int ObservationMapWidth, ObservationMapHeight;
        public ObservationMapCellRecord[] ObservationCells = Array.Empty<ObservationMapCellRecord>();
        public ObservationProfileRecord[] ObservationProfiles = Array.Empty<ObservationProfileRecord>();
        public ObservationActionRecord[] ObservationActions = Array.Empty<ObservationActionRecord>();
        public ObservationHideResultRecord[] ObservationHideResults = Array.Empty<ObservationHideResultRecord>();
        public ObserverKnowledgeRecord[] ObserverKnowledge = Array.Empty<ObserverKnowledgeRecord>();
        public ExpeditionRouteTravelRecord[] RouteTravels = Array.Empty<ExpeditionRouteTravelRecord>();
        public ExpeditionRouteSpatialRecord[] RouteTravelSpatial = Array.Empty<ExpeditionRouteSpatialRecord>();
        public ExpeditionRouteMappingResultRecord[] RouteMappingResults = Array.Empty<ExpeditionRouteMappingResultRecord>();
        public ExpeditionRouteMappingWorkAttemptRecord[] RouteMappingWorkAttempts = Array.Empty<ExpeditionRouteMappingWorkAttemptRecord>();
        public ExpeditionRouteSegmentRecord[] RouteSegments = Array.Empty<ExpeditionRouteSegmentRecord>();
        public ExpeditionRouteReconnaissanceAttemptRecord[] RouteReconnaissanceAttempts = Array.Empty<ExpeditionRouteReconnaissanceAttemptRecord>();
        public DailyProvisioningSettlementRecord[] DailyProvisioningSettlements = Array.Empty<DailyProvisioningSettlementRecord>();
        public DailyProvisioningConsumptionRecord[] DailyProvisioningConsumption = Array.Empty<DailyProvisioningConsumptionRecord>();
        public ExpeditionStrainGainRecord[] ExpeditionStrainGains = Array.Empty<ExpeditionStrainGainRecord>();
        public ExpeditionDashLockRecord[] ExpeditionDashLocks = Array.Empty<ExpeditionDashLockRecord>();
        public RestWatchScheduleRecord[] RestWatchSchedules = Array.Empty<RestWatchScheduleRecord>();
        public RestIntervalRecord[] RestIntervals = Array.Empty<RestIntervalRecord>();
        public RestWatchOutcomeRecord[] RestWatchOutcomes = Array.Empty<RestWatchOutcomeRecord>();
        public RestDebtEventRecord[] RestDebtEvents = Array.Empty<RestDebtEventRecord>();
        public ExpeditionStrainRecoveryGateUpdateRecord[] ExpeditionStrainRecoveryGateUpdates = Array.Empty<ExpeditionStrainRecoveryGateUpdateRecord>();
        public ExpeditionBeneficialRestRecord[] ExpeditionBeneficialRests = Array.Empty<ExpeditionBeneficialRestRecord>();
        public ExpeditionStrainRecoveryOfferRecord[] ExpeditionStrainRecoveryOffers = Array.Empty<ExpeditionStrainRecoveryOfferRecord>();
        public ExpeditionStrainRemovalRecord[] ExpeditionStrainRemovals = Array.Empty<ExpeditionStrainRemovalRecord>();
        public ExpeditionMoraleRestIntervalRecord[] ExpeditionMoraleRestIntervals = Array.Empty<ExpeditionMoraleRestIntervalRecord>();
        public ExpeditionMoraleRestBenefitRecord[] ExpeditionMoraleRestBenefits = Array.Empty<ExpeditionMoraleRestBenefitRecord>();
        public ExpeditionHavenCareIntervalRecord[] ExpeditionHavenCareIntervals = Array.Empty<ExpeditionHavenCareIntervalRecord>();
        public ExpeditionHavenCareAssessmentRecord[] ExpeditionHavenCareAssessments = Array.Empty<ExpeditionHavenCareAssessmentRecord>();
        public ExpeditionPressureCohortRecord[] ExpeditionPressureCohorts = Array.Empty<ExpeditionPressureCohortRecord>();
        public ExpeditionPressureExposureRecord[] ExpeditionPressureExposures = Array.Empty<ExpeditionPressureExposureRecord>();
        public ExpeditionPressureChangeRecord[] ExpeditionPressureChanges = Array.Empty<ExpeditionPressureChangeRecord>();
        public ExpeditionPressureCheckpointRecord[] ExpeditionPressureCheckpoints = Array.Empty<ExpeditionPressureCheckpointRecord>();
        public ExpeditionCampSiteRecord[] ExpeditionCampSites = Array.Empty<ExpeditionCampSiteRecord>();
        public ExpeditionCampActivityRecord[] ExpeditionCampActivities = Array.Empty<ExpeditionCampActivityRecord>();
        public TemporaryCampConstructionAttemptRecord[] TemporaryCampConstructionAttempts = Array.Empty<TemporaryCampConstructionAttemptRecord>();
        public TemporaryCampInstallationRecord[] TemporaryCampInstallations = Array.Empty<TemporaryCampInstallationRecord>();
        public HuntingTrapDeploymentRecord[] HuntingTrapDeployments = Array.Empty<HuntingTrapDeploymentRecord>();
        public HuntingTrapActionRecord[] HuntingTrapActions = Array.Empty<HuntingTrapActionRecord>();
        public HuntingTrapTriggerRecord[] HuntingTrapTriggers = Array.Empty<HuntingTrapTriggerRecord>();
        public HuntingTrapTetherRecord[] HuntingTrapTethers = Array.Empty<HuntingTrapTetherRecord>();
        public Snapshot Copy() => new Snapshot {
            DyingCadences = DyingCadences.ToArray(), Structures = Structures.ToArray(), CraftingIncidents = CraftingIncidents.ToArray(),
            WorldLifeMarkers = WorldLifeMarkers.ToArray(),
            RepairWork = RepairWork.ToArray(), ManufacturingOrders = ManufacturingOrders.ToArray(), Trades = Trades.ToArray(), AlchemyDoses = AlchemyDoses.ToArray(), ManufacturingAdvance = ManufacturingAdvance,
            SupplyCaches = SupplyCaches.ToArray(), SupplyCacheAttempts = SupplyCacheAttempts.ToArray(), SupplyCacheEquipment = SupplyCacheEquipment.ToArray(),
            BuriedCacheSites = BuriedCacheSites.ToArray(), CacheExcavations = CacheExcavations.ToArray(),
            PortableEquipment = PortableEquipment.ToArray(), PortableHandling = PortableHandling.ToArray(),
            PortableStorageProfiles = PortableStorageProfiles.ToArray(),
            CharacterMilestones = CharacterMilestones.ToArray(), CharacterHitDice = CharacterHitDice.ToArray(),
            CharacterFeatureGrants = CharacterFeatureGrants.ToArray(), CharacterAdvancements = CharacterAdvancements.ToArray(),
            CharacterFeatureRuntime = CharacterFeatureRuntime.ToArray(), TacticalCovers = TacticalCovers.ToArray(),
            RepeatingCrossbows = RepeatingCrossbows.ToArray(), AmmunitionLots = AmmunitionLots.ToArray(),
            RangedCombatants = RangedCombatants.ToArray(), RangedAttacks = RangedAttacks.ToArray(),
            PeriodicRiders = PeriodicRiders.ToArray(), PeriodicRiderEvents = PeriodicRiderEvents.ToArray(),
            PeriodicImmunities = PeriodicImmunities.ToArray(), SkillTraining = SkillTraining.ToArray(),
            BonusActions = BonusActions.ToArray(),
            InitialClassSelections = InitialClassSelections.ToArray(),
            InitialCharacterLoadouts = InitialCharacterLoadouts.ToArray(), ShieldStationarity = ShieldStationarity.ToArray(),
            OverwatchIntervals = OverwatchIntervals.ToArray(), OverwatchDesignations = OverwatchDesignations.ToArray(),
            OverwatchOffers = OverwatchOffers.ToArray(), OverwatchRiderChoices = OverwatchRiderChoices.ToArray(),
            ReadyActions = ReadyActions.ToArray(), ReadyOccurrences = ReadyOccurrences.ToArray(),
            TacticalAllies = TacticalAllies.ToArray(), SoldierTacticalEffects = SoldierTacticalEffects.ToArray(), TacticalAttackAudits = TacticalAttackAudits.ToArray(),
            TacticalAssessments = TacticalAssessments.ToArray(),
            CommandStepOffers = CommandStepOffers.ToArray(),
            SuppressionFireVolleys = SuppressionFireVolleys.ToArray(),
            SuppressionSlows = SuppressionSlows.ToArray(),
            DefensiveFormations = DefensiveFormations.ToArray(),
            FishingTrapAttempts = FishingTrapAttempts.ToArray(),
            FishingOpportunities = FishingOpportunities.ToArray(), FishingCreatures = FishingCreatures.ToArray(),
            FishingStockManifests = FishingStockManifests.ToArray(), FishingStockAllocations = FishingStockAllocations.ToArray(),
            FishingTraps = FishingTraps.ToArray(), FishingReceiveLocations = FishingReceiveLocations.ToArray(),
            FishingTrapRetrievals = FishingTrapRetrievals.ToArray(),
            ExpeditionAssignments = ExpeditionAssignments.ToArray(),
            WorldActivityIntervals = WorldActivityIntervals.ToArray(),
            HarvestDonors = HarvestDonors.ToArray(), HarvestManifests = HarvestManifests.ToArray(),
            HarvestCategories = HarvestCategories.ToArray(), HarvestUnits = HarvestUnits.ToArray(), HarvestAttempts = HarvestAttempts.ToArray(),
            HarvestRequirementWorks = HarvestRequirementWorks.ToArray(),
            HarvestPreservationTreatmentAttempts = HarvestPreservationTreatmentAttempts.ToArray(),
            HarvestPreservationEvidence = HarvestPreservationEvidence.ToArray(),
            MiningDeposits = MiningDeposits.ToArray(), MiningCategories = MiningCategories.ToArray(),
            MiningUnits = MiningUnits.ToArray(), MiningAttempts = MiningAttempts.ToArray(),
            HavenAppraisals = HavenAppraisals.ToArray(),
            HavenSales = HavenSales.ToArray(),
            HavenMealPurchases = HavenMealPurchases.ToArray(),
            ExpeditionBillCharter = ExpeditionBillCharter,
            ExpeditionBills = ExpeditionBills.ToArray(),
            ExpeditionEpisodeClose = ExpeditionEpisodeClose,
            NextCharterPlans = NextCharterPlans.ToArray(),
            NextCharterAgreement = NextCharterAgreement,
            CharterAttempt = CharterAttempt,
            LaterEncounter = LaterEncounter,
            Reinforcement = Reinforcement,
            Retreat = Retreat, Reengagement = Reengagement, SurpriseEntry = SurpriseEntry, ExplorationSearch = ExplorationSearch, ExplorationHide = ExplorationHide, BloodSpecimen = BloodSpecimen, ConnectedBatch = ConnectedBatch,
            ConnectedCarriedVial = ConnectedCarriedVial,
            ConnectedStowedVial = ConnectedStowedVial,
            ConnectedTacticalVial = ConnectedTacticalVial,
            ConnectedCompanionDose = ConnectedCompanionDose,
            ConnectedCompanionStabilization = ConnectedCompanionStabilization,
            CompanionStabilizations = CompanionStabilizations.ToArray(),
            ConnectedWoundTreatment = ConnectedWoundTreatment,
            WoundTreatments = WoundTreatments.ToArray(),
            ConnectedConsumeDecay = ConnectedConsumeDecay,
            ConsumeDecay = ConsumeDecay,
            ConnectedShortRest = ConnectedShortRest,
            ConnectedFleshWarden = ConnectedFleshWarden, FleshWarden = FleshWarden,
            ConnectedClericRp = ConnectedClericRp, ClericEntry = ClericEntry,
            ConnectedClericRepertoire = ConnectedClericRepertoire, KnownSpells = KnownSpells.ToArray(),
            ConnectedClericSettlement = ConnectedClericSettlement, ClericMilestone = ClericMilestone, ClericObjective = ClericObjective,
            ConnectedClericCasting = ConnectedClericCasting, CastingStrain = CastingStrain.ToArray(), SpellCasts = SpellCasts.ToArray(),
            ConnectedClericLongRest = ConnectedClericLongRest, ClericLongRests = ClericLongRests.ToArray(),
            PostRecoveryEncounter = PostRecoveryEncounter, BishopEntry = BishopEntry, DeclaredGeometry = DeclaredGeometry, FerryWraith = FerryWraith, Consecration = Consecration, OrdinaryMagic = OrdinaryMagic, CampfireGenesis = CampfireGenesis, CampfireResources = CampfireResources.ToArray(), MeleeWeaponReadiness = MeleeWeaponReadiness.ToArray(), SourceAuraSaves = SourceAuraSaves.ToArray(),
            SourceRadianceUses = SourceRadianceUses.ToArray(), SourceAuraHealing = SourceAuraHealing.ToArray(), MercyPending = MercyPending,
            SourceConsecration = SourceConsecration, SourceInvocation = SourceInvocation, SourceLayOnHands = SourceLayOnHands, SourceSmite = SourceSmite, SourceBlessing = SourceBlessing, SourcePoison = SourcePoison, SourceHazard = SourceHazard, SourceDivineSmite = SourceDivineSmite, SourceApproach = SourceApproach,
            SourceChant = SourceChant?.Copy(),
            SourceWard = SourceWard?.Copy(),
            SourceTrauma = SourceTrauma?.ToArray(),
            SourceGuard = SourceGuard,
            SourceProtective = SourceProtective,
            SourceChallenge = SourceChallenge, SourceBolstering = SourceBolstering,
            SourceFeints = SourceFeints.ToArray(),
            MercySelections = MercySelections.ToArray(), MercyHealing = MercyHealing.ToArray(), MercyNecrotic = MercyNecrotic.ToArray(),
            ClericLongRestSettlements = ClericLongRestSettlements.ToArray(), ConvictionBalance = ConvictionBalance,
            CastingActivities = CastingActivities.ToArray(), CastingTurnEnds = CastingTurnEnds.ToArray(), SpellEffects = SpellEffects.ToArray(),
            GuidanceUses = GuidanceUses.ToArray(), SpellSaves = SpellSaves.ToArray(), SanctuaryAdmissions = SanctuaryAdmissions.ToArray(),
            DetectMagicFocuses = DetectMagicFocuses.ToArray(), ConsumableContamination = ConsumableContamination.ToArray(),
            ClericInvocationPath = ClericInvocationPath, ConvictionCapacity = ConvictionCapacity, RadianceUses = RadianceUses.ToArray(),
            ConnectedFrightened = ConnectedFrightened, WarriorAbilityChoices = WarriorAbilityChoices.ToArray(),
            AbilityRecharges = AbilityRecharges.ToArray(), FrightenedUses = FrightenedUses.ToArray(),
            FrightenedSaves = FrightenedSaves.ToArray(), FrightenedTimings = FrightenedTimings.ToArray(),
            ResonancePools = ResonancePools.ToArray(), HealingRites = HealingRites.ToArray(),
            ShortRests = ShortRests.ToArray(),
            ProspectingPatches = ProspectingPatches.ToArray(), ProspectingExposures = ProspectingExposures.ToArray(),
            ProspectingAttempts = ProspectingAttempts.ToArray(),
            MiningAssayProfiles = MiningAssayProfiles.ToArray(), MiningAssayAttempts = MiningAssayAttempts.ToArray(),
            MiningAssaySamples = MiningAssaySamples.ToArray(),
            DestructiveMiningAssayProfiles = DestructiveMiningAssayProfiles.ToArray(),
            DestructiveMiningAssayAttempts = DestructiveMiningAssayAttempts.ToArray(),
            MineralPreparationProfiles = MineralPreparationProfiles.ToArray(),
            MineralPreparationAttempts = MineralPreparationAttempts.ToArray(),
            MiningToolCandidateProfiles = MiningToolCandidateProfiles.ToArray(),
            MiningToolInstanceStates = MiningToolInstanceStates.ToArray(),
            MiningToolUses = MiningToolUses.ToArray(),
            Recipe347FormulaAccess = Recipe347FormulaAccess.ToArray(), Recipe347TradeSpecialties = Recipe347TradeSpecialties.ToArray(),
            Recipe347Workshops = Recipe347Workshops.ToArray(), Recipe347WorkOrders = Recipe347WorkOrders.ToArray(),
            Recipe347Outputs = Recipe347Outputs.ToArray(), Recipe347MiningToolProfiles = Recipe347MiningToolProfiles.ToArray(),
            Recipe347MiningToolUseEvidence = Recipe347MiningToolUseEvidence.ToArray(), Recipe347MiningToolWorkSegments = Recipe347MiningToolWorkSegments.ToArray(),
            OrdinaryReceptacleLocks = OrdinaryReceptacleLocks.ToArray(), OrdinaryReceptacleAttempts = OrdinaryReceptacleAttempts.ToArray(),
            ObservationMapWidth = ObservationMapWidth, ObservationMapHeight = ObservationMapHeight,
            ObservationCells = ObservationCells.ToArray(), ObservationProfiles = ObservationProfiles.ToArray(),
            ObservationActions = ObservationActions.ToArray(), ObservationHideResults = ObservationHideResults.ToArray(),
            ObserverKnowledge = ObserverKnowledge.ToArray(),
            RouteTravels = RouteTravels.ToArray(),
            RouteTravelSpatial = RouteTravelSpatial.ToArray(),
            RouteMappingResults = RouteMappingResults.ToArray(),
            RouteMappingWorkAttempts = RouteMappingWorkAttempts.ToArray(),
            RouteSegments = RouteSegments.ToArray(), RouteReconnaissanceAttempts = RouteReconnaissanceAttempts.ToArray(),
            DailyProvisioningSettlements = DailyProvisioningSettlements.ToArray(),
            DailyProvisioningConsumption = DailyProvisioningConsumption.ToArray(),
            ExpeditionStrainGains = ExpeditionStrainGains.ToArray(), ExpeditionDashLocks = ExpeditionDashLocks.ToArray(),
            RestWatchSchedules = RestWatchSchedules.ToArray(), RestIntervals = RestIntervals.ToArray(),
            RestWatchOutcomes = RestWatchOutcomes.ToArray(), RestDebtEvents = RestDebtEvents.ToArray(),
            ExpeditionStrainRecoveryGateUpdates = ExpeditionStrainRecoveryGateUpdates.ToArray(),
            ExpeditionBeneficialRests = ExpeditionBeneficialRests.ToArray(),
            ExpeditionStrainRecoveryOffers = ExpeditionStrainRecoveryOffers.ToArray(),
            ExpeditionStrainRemovals = ExpeditionStrainRemovals.ToArray(),
            ExpeditionMoraleRestIntervals = ExpeditionMoraleRestIntervals.ToArray(),
            ExpeditionMoraleRestBenefits = ExpeditionMoraleRestBenefits.ToArray(),
            ExpeditionHavenCareIntervals = ExpeditionHavenCareIntervals.ToArray(),
            ExpeditionHavenCareAssessments = ExpeditionHavenCareAssessments.ToArray(),
            ExpeditionPressureCohorts = ExpeditionPressureCohorts.ToArray(),
            ExpeditionPressureExposures = ExpeditionPressureExposures.ToArray(),
            ExpeditionPressureChanges = ExpeditionPressureChanges.ToArray(),
            ExpeditionPressureCheckpoints = ExpeditionPressureCheckpoints.ToArray(),
            ExpeditionCampSites = ExpeditionCampSites.ToArray(),
            ExpeditionCampActivities = ExpeditionCampActivities.ToArray(),
            TemporaryCampConstructionAttempts = TemporaryCampConstructionAttempts.ToArray(),
            TemporaryCampInstallations = TemporaryCampInstallations.ToArray(),
            HuntingTrapDeployments = HuntingTrapDeployments.ToArray(), HuntingTrapActions = HuntingTrapActions.ToArray(),
            HuntingTrapTriggers = HuntingTrapTriggers.ToArray(), HuntingTrapTethers = HuntingTrapTethers.ToArray(),
            FormulaWork = FormulaWork.ToArray(),
            WorldSchedule = WorldSchedule, WorldIntervals = WorldIntervals.ToArray(), WorldTraversals = WorldTraversals.ToArray(),
            Conditions = Conditions.ToArray(), ClosedEncounters = ClosedEncounters.ToArray(),
            TacticalActors = TacticalActors.ToArray(), TacticalMoves = TacticalMoves.ToArray(), PressOffers = PressOffers.ToArray(),
            ActorMovement = ActorMovement.ToArray(), Clubs = Clubs.ToArray(), Stances = Stances.ToArray(), Dodges = Dodges.ToArray(), MeleeAttacks = MeleeAttacks.ToArray(), Presses = Presses.ToArray(),
            Characters = Characters.ToArray(), Creatures = Creatures.ToArray(), TypedDamage = TypedDamage.ToArray(), Lives = Lives.ToArray(), LifeEvents = LifeEvents.ToArray(),
            Encounter = Encounter, EncounterDashes = EncounterDashes.ToArray(), VesselMoves = VesselMoves.ToArray(), Vessels = Vessels.ToArray(), VesselContents = VesselContents.ToArray(), WaterFills = WaterFills.ToArray(),
            InventoryLots = InventoryLots.ToArray(), Intakes = Intakes.ToArray(), Handling = Handling.ToArray(),
            InventoryCombat = InventoryCombat, InventoryTurnActor = InventoryTurnActor, InventoryInteractions = InventoryInteractions,
            SchemaVersion = SchemaVersion, RuleClock = RuleClock, Work = Work,
            Crops = Crops.ToArray(), CropFood = CropFood.ToArray(), CropPlots = CropPlots.ToArray(),
            ContentFingerprint = ContentFingerprint, TestOnly = TestOnly,
            Revision = Revision, Clock = Clock, RandomState = RandomState,
            Actors = Actors.Select(x => x.Copy()).ToArray(),
            Objects = Objects.Select(x => x.Copy()).ToArray(),
            Receipts = CommandReceipt.CopyRows(Receipts)
        };
    }

    /// <summary>Selected perceived targets for the bounded Soldier Suppression Fire command.
    /// The host still validates target perception, zone membership, weapon, ammunition and authority.</summary>
    public sealed class SuppressionFireRequest
    {
        private readonly string[] targetIds;
        public string TurnId { get; }
        public string WeaponId { get; }
        public string[] TargetIds => (string[])targetIds.Clone();
        internal string Fingerprint => TurnId + "|" + WeaponId + "|" + string.Join(",",targetIds);
        public SuppressionFireRequest(string turnId,string weaponId,IEnumerable<string> targetIds)
        {
            if(!Validation.ValidId(turnId)||!Validation.ValidId(weaponId)||targetIds==null)throw new ArgumentException("Invalid Suppression Fire request.");
            var ids=targetIds.ToArray();
            if(ids.Length<1||ids.Length>3||ids.Any(x=>!Validation.ValidId(x))
                ||ids.Distinct(StringComparer.Ordinal).Count()!=ids.Length)throw new ArgumentException("Suppression Fire requires one to three distinct targets.");
            TurnId=turnId;WeaponId=weaponId;this.targetIds=ids.OrderBy(x=>x,StringComparer.Ordinal).ToArray();
        }
    }

    /// <summary>Ordered, distinct recipient selection for one TEST_ONLY Defensive Formation use.
    /// Order is gameplay state because optional shifts resolve sequentially.</summary>
    public sealed class DefensiveFormationRequest
    {
        private readonly string[] recipientIds;
        internal string Fingerprint=>TurnId+"|"+string.Join(",",recipientIds);
        public string TurnId { get; }
        public string[] RecipientIds=>(string[])recipientIds.Clone();
        public DefensiveFormationRequest(string turnId,IEnumerable<string> recipientIds)
        {
            if(!Validation.ValidId(turnId)||recipientIds==null)throw new ArgumentException("Invalid Defensive Formation request.");
            var ids=recipientIds.ToArray();
            if(ids.Length<1||ids.Length>3||ids.Any(x=>!Validation.ValidId(x))||ids.Distinct(StringComparer.Ordinal).Count()!=ids.Length)
                throw new ArgumentException("Defensive Formation requires one to three distinct recipients.");
            TurnId=turnId;this.recipientIds=ids;
        }
    }

    /// <summary>Canonical category selection for one finite harvest manifest. Conditional
    /// outcome preferences are supplied before the extraction roll and are validated against
    /// the exact selected allocation.</summary>
    public sealed class HarvestSelectionRequest
    {
        private readonly string[] categoryIds;
        public string ManifestVersionId { get; }
        public string FailureVictimPreference { get; }
        public string CriticalRecoveryPreference { get; }
        public string[] CategoryIds => (string[])categoryIds.Clone();
        internal string Fingerprint => ManifestVersionId + "|" + string.Join(",", categoryIds) + "|"
            + FailureVictimPreference + "|" + CriticalRecoveryPreference;
        public HarvestSelectionRequest(string manifestVersionId, IEnumerable<string> categoryIds,
            string failureVictimPreference = "", string criticalRecoveryPreference = "")
        {
            if (!Validation.ValidId(manifestVersionId) || categoryIds == null
                || failureVictimPreference == null || criticalRecoveryPreference == null
                || failureVictimPreference != "" && !Validation.ValidId(failureVictimPreference)
                || criticalRecoveryPreference != "" && !Validation.ValidId(criticalRecoveryPreference))
                throw new ArgumentException("Invalid finite harvest selection.");
            var ids = categoryIds.ToArray();
            if (ids.Length < 1 || ids.Length > HarvestValidation.MaxRecords
                || ids.Any(x => !Validation.ValidId(x))
                || ids.Distinct(StringComparer.Ordinal).Count() != ids.Length)
                throw new ArgumentException("Harvest selection requires distinct category identities.");
            ids = ids.OrderBy(x => x, StringComparer.Ordinal).ToArray();
            if (manifestVersionId.Length + failureVictimPreference.Length + criticalRecoveryPreference.Length
                + string.Join(",", ids).Length > 440)
                throw new ArgumentException("Harvest selection exceeds the receipt bound.");
            ManifestVersionId = manifestVersionId;
            FailureVictimPreference = failureVictimPreference;
            CriticalRecoveryPreference = criticalRecoveryPreference;
            this.categoryIds = ids;
        }
    }

    /// <summary>Explicit exposed-node choice. Category membership and difficulty are read from the
    /// versioned deposit record; the request only carries player choices made before work.</summary>
    public sealed class MiningSelectionRequest
    {
        private readonly string[] categoryIds;
        public string DepositVersionId { get; }
        public MiningAbilityChoice Ability { get; }
        public bool Hurried { get; }
        public string FailureVictimPreference { get; }
        public string CriticalRecoveryPreference { get; }
        public string AssistantId { get; }
        public string[] CategoryIds=>(string[])categoryIds.Clone();
        internal string FingerprintVersion=>AssistantId==""?"mining-selection-v1":"mining-selection-v2";
        internal string Fingerprint=>DepositVersionId+"|"+((int)Ability).ToString(System.Globalization.CultureInfo.InvariantCulture)
            +"|"+(Hurried?"1":"0")+"|"+string.Join(",",categoryIds)+"|"+FailureVictimPreference
            +"|"+CriticalRecoveryPreference+(AssistantId==""?"":"|"+AssistantId);
        public MiningSelectionRequest(string depositVersionId,IEnumerable<string> categoryIds,
            MiningAbilityChoice ability=MiningAbilityChoice.Wisdom,bool hurried=false,string failureVictimPreference="",
            string criticalRecoveryPreference="",string assistantId="")
        {
            if(!Validation.ValidId(depositVersionId)||categoryIds==null||!Enum.IsDefined(typeof(MiningAbilityChoice),ability)
                ||failureVictimPreference==null||failureVictimPreference!=""&&!Validation.ValidId(failureVictimPreference)
                ||criticalRecoveryPreference==null||criticalRecoveryPreference!=""&&!Validation.ValidId(criticalRecoveryPreference)
                ||assistantId==null||assistantId!=""&&!Validation.ValidId(assistantId))
                throw new ArgumentException("Invalid mining selection.");
            var ids=categoryIds.ToArray();
            if(ids.Length<1||ids.Length>MiningValidation.MaxRecords||ids.Any(x=>!Validation.ValidId(x))
                ||ids.Distinct(StringComparer.Ordinal).Count()!=ids.Length)
                throw new ArgumentException("Mining selection requires distinct category identities.");
            ids=ids.OrderBy(x=>x,StringComparer.Ordinal).ToArray();
            if(depositVersionId.Length+failureVictimPreference.Length+criticalRecoveryPreference.Length+assistantId.Length+string.Join(",",ids).Length>400)
                throw new ArgumentException("Mining selection exceeds the receipt bound.");
            DepositVersionId=depositVersionId;Ability=ability;Hurried=hurried;FailureVictimPreference=failureVictimPreference;
            CriticalRecoveryPreference=criticalRecoveryPreference;AssistantId=assistantId;
            this.categoryIds=ids;
        }
    }

    /// <summary>Trusted world-event reference used to activate a pre-authored new exposure.</summary>
    public sealed class ProspectingExposureRequest
    {
        public string ExposureId { get; }
        public string CauseId { get; }
        internal string Fingerprint => ExposureId + "|" + CauseId;
        public ProspectingExposureRequest(string exposureId, string causeId)
        {
            if (!Validation.ValidId(exposureId) || !Validation.ValidId(causeId))
                throw new ArgumentException("Invalid prospecting exposure change reference.");
            ExposureId = exposureId; CauseId = causeId;
        }
    }

    public sealed class Command
    {
        public string Id { get; }
        public string Actor { get; }
        public string Target { get; }
        public long ExpectedRevision { get; }
        public CommandKind Kind { get; }
        public int X { get; }
        public int Y { get; }
        public InventoryRequest Inventory { get; }
        public CombatRequest Combat { get; }
        public CharacterAdvancementRequest Advancement { get; }
        public RangedRequest Ranged { get; }
        public OverwatchRider OverwatchRider { get; }
        public SuppressionFireRequest SuppressionFire { get; }
        public DefensiveFormationRequest DefensiveFormation { get; }
        public ExpeditionAssignmentRequest ExpeditionAssignment { get; }
        public HarvestSelectionRequest HarvestSelection { get; }
        public MiningSelectionRequest MiningSelection { get; }
        public ProspectingExposureRequest ProspectingExposure { get; }
        public RouteMappingWorkRequest RouteMappingWork { get; }
        public IntimidatingPresenceRequest IntimidatingPresence { get; }
        public HealingRiteRequest HealingRite { get; }
        public MercySelectionRequest MercySelection { get; }
        public SpellCastRequest SpellCast { get; }
        public GuidanceChoice Guidance { get; }
        public SanctuaryResponseRequest SanctuaryResponse { get; }
        public DivineInvocationRequest DivineInvocation { get; }
        public LayOnHandsRequest LayOnHands { get; }
        public MercifulSmiteRequest MercifulSmite { get; }
        public SmiteHealingRequest SmiteHealing { get; }
        public SourcePoisonApplyRequest PoisonApply { get; }
        public CampfireOpeningRequest CampfireOpening { get; }
        public CampfireInitiativeTieRequest CampfireInitiativeTie { get; }
        private readonly ConsecrateRequest consecrateRequest;
        public ConsecrateRequest GetConsecrateRequest() => consecrateRequest;
        public Command(string id, string actor, long revision, CommandKind kind,
            string target = "", int x = 0, int y = 0, InventoryRequest inventory = null, CombatRequest combat = null,
            CharacterAdvancementRequest advancement = null, RangedRequest ranged = null, OverwatchRider overwatchRider = OverwatchRider.None,
            SuppressionFireRequest suppressionFire = null,DefensiveFormationRequest defensiveFormation = null,
            ExpeditionAssignmentRequest expeditionAssignment = null,HarvestSelectionRequest harvestSelection = null,
            MiningSelectionRequest miningSelection = null, ProspectingExposureRequest prospectingExposure = null,
            RouteMappingWorkRequest routeMappingWork = null, IntimidatingPresenceRequest intimidatingPresence = null,
            HealingRiteRequest healingRite = null, SpellCastRequest spellCast = null, GuidanceChoice guidance = null,
            SanctuaryResponseRequest sanctuaryResponse = null, DivineInvocationRequest divineInvocation = null, ConsecrateRequest consecrate = null, MercySelectionRequest mercySelection = null, LayOnHandsRequest layOnHands = null, MercifulSmiteRequest mercifulSmite = null, SmiteHealingRequest smiteHealing = null, SourcePoisonApplyRequest poisonApply = null, CampfireOpeningRequest campfireOpening = null, CampfireInitiativeTieRequest campfireInitiativeTie = null)
        { if(overwatchRider != OverwatchRider.None && !Enum.IsDefined(typeof(OverwatchRider),overwatchRider))throw new ArgumentException("Invalid Overwatch rider selection.");
            Id = id; Actor = actor; ExpectedRevision = revision; Kind = kind; Target = target; X = x; Y = y; Inventory = inventory; Combat = combat; Advancement=advancement; Ranged=ranged; OverwatchRider=overwatchRider; SuppressionFire=suppressionFire;DefensiveFormation=defensiveFormation; ExpeditionAssignment=expeditionAssignment;HarvestSelection=harvestSelection;MiningSelection=miningSelection;ProspectingExposure=prospectingExposure;RouteMappingWork=routeMappingWork; IntimidatingPresence=intimidatingPresence; HealingRite=healingRite;
            SpellCast = spellCast; Guidance = guidance; SanctuaryResponse = sanctuaryResponse; DivineInvocation = divineInvocation; consecrateRequest = consecrate; MercySelection = mercySelection; LayOnHands = layOnHands; MercifulSmite = mercifulSmite; SmiteHealing = smiteHealing; PoisonApply = poisonApply; CampfireOpening = campfireOpening; CampfireInitiativeTie = campfireInitiativeTie; }
        internal string Fingerprint
        {
            get
            {
                // Append the same payloads in wire order. Empty optional fields
                // need no slots in a large string.Concat argument array.
                string value = ((int)Kind).ToString(System.Globalization.CultureInfo.InvariantCulture)
                + "|" + Actor + "|" + Target + "|" + ExpectedRevision.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + "|" + X.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + "|" + Y.ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (Inventory != null) value += "|inventory-v1|" + Inventory.Fingerprint;
                if (Combat != null) value += "|" + Combat.FingerprintVersion + "|" + Combat.Fingerprint;
                if (Advancement != null) value += Advancement.UsesClericSettlementReceipt
                    ? "|character-level-v4|" + string.Join(",",Advancement.FeatureIds) + "|" + Advancement.InvocationPath + "|" + Advancement.EarnedSpell
                    : Advancement.UsesLegacyPairReceipt
                    ? "|character-level-v1|" + Advancement.FeatureOne + "|" + Advancement.FeatureTwo
                    : Advancement.AsiAbilityIncreases.Count != 0 || Advancement.FeatId != ""
                        ? "|character-level-v3|" + string.Join(",",Advancement.FeatureIds) + "|"
                            + string.Join(",",Advancement.AsiAbilityIncreases.Select(x=>((int)x).ToString(System.Globalization.CultureInfo.InvariantCulture)))
                            + "|" + Advancement.FeatId
                        : "|character-level-v2|" + string.Join(",",Advancement.FeatureIds);
                if (Ranged != null) value += "|ranged-v1|" + Ranged.Fingerprint;
                if (OverwatchRider != OverwatchRider.None) value += "|overwatch-rider-v1|" + ((int)OverwatchRider).ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (SuppressionFire != null) value += "|suppression-fire-v1|" + SuppressionFire.Fingerprint;
                if (DefensiveFormation != null) value += "|defensive-formation-v1|" + DefensiveFormation.Fingerprint;
                if (ExpeditionAssignment != null) value += ExpeditionAssignment.MiningSelection == null
                    ? "|expedition-assignment-v1|" + ExpeditionAssignment.Fingerprint
                    : "|expedition-mining-assignment-v1|" + ExpeditionAssignment.Fingerprint + "|" + ExpeditionAssignment.MiningSelection.Fingerprint;
                if (HarvestSelection != null) value += "|harvest-selection-v1|" + HarvestSelection.Fingerprint;
                if (MiningSelection != null) value += "|" + MiningSelection.FingerprintVersion + "|" + MiningSelection.Fingerprint;
                if (ProspectingExposure != null) value += "|prospecting-exposure-v1|" + ProspectingExposure.Fingerprint;
                if (RouteMappingWork != null) value += "|route-map-team-v1|" + RouteMappingWork.Fingerprint;
                if (IntimidatingPresence != null) value += "|intimidating-presence-v1|" + IntimidatingPresence.Fingerprint;
                if (consecrateRequest != null) value += "|consecrate-v1|" + consecrateRequest.Fingerprint;
                if (DivineInvocation != null) value += "|divine-invocation-v1|" + DivineInvocation.Fingerprint;
                if (HealingRite != null) value += "|healing-rite-v1|" + ((int)HealingRite.CurePreference).ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (SpellCast != null) value += "|spell-cast-v1|" + SpellCast.Fingerprint;
                if (SanctuaryResponse != null) value += "|sanctuary-response-v1|" + SanctuaryResponse.Fingerprint;
                if (MercySelection != null) value += "|mercy-selection-v1|" + string.Join(",",MercySelection.BeneficiaryIds);
                if (LayOnHands != null) value += "|lay-on-hands-v1|" + LayOnHands.Fingerprint;
                if (MercifulSmite != null) value += "|merciful-smite-v1|" + MercifulSmite.Fingerprint;
                if (SmiteHealing != null) value += "|smite-healing-v1|" + SmiteHealing.Fingerprint;
                if (PoisonApply != null) value += "|poison-apply-v1|" + PoisonApply.Fingerprint;
                if (CampfireOpening != null) value += "|campfire-opening-v1|" + CampfireOpening.Fingerprint;
                if (CampfireInitiativeTie != null) value += "|campfire-tie-v1|" + string.Join(",",CampfireInitiativeTie.ActorOrder);
                if (Guidance != null) value += "|guidance-v1|" + Guidance.EffectId;
                return value;
            }
        }
        // Structural history consistency only; receipts are not authentication credentials.
        public bool MatchesReceipt(CommandReceipt receipt) => receipt != null && ExpectedRevision >= 0
            && ExpectedRevision < long.MaxValue && receipt.Revision == ExpectedRevision + 1
            && receipt.Id == Id && receipt.Fingerprint == Fingerprint;
    }

    // Constructed by the trusted local/host adapter, never from a claimed command identity.
    // Pass the current grant each time so revocation also applies to duplicate requests.
    public sealed class Authority
    {
        public string Principal { get; }
        public bool CanAdvanceClock { get; }
        public bool CanModifyWorld { get; }
        private readonly HashSet<string> actors, inventoryOwners, willingRecipients;
        public Authority(string principal, IEnumerable<string> controlledActors, bool canAdvanceClock = false, bool canModifyWorld = false,
            IEnumerable<string> inventoryOwners = null, IEnumerable<string> willingRecipients = null)
        {
            if (!Validation.ValidId(principal) || controlledActors == null) throw new ArgumentException("Invalid authority.");
            Principal = principal; CanAdvanceClock = canAdvanceClock; CanModifyWorld = canModifyWorld;
            actors = new HashSet<string>(controlledActors, StringComparer.Ordinal);
            this.inventoryOwners = new HashSet<string>(inventoryOwners ?? Array.Empty<string>(), StringComparer.Ordinal);
            this.willingRecipients = new HashSet<string>(willingRecipients ?? Array.Empty<string>(), StringComparer.Ordinal);
            if (actors.Concat(this.inventoryOwners).Concat(this.willingRecipients).Any(x => !Validation.ValidId(x))) throw new ArgumentException("Invalid actor grant.");
        }
        public bool Controls(string actor) => actors.Contains(actor);
        public bool MayUseInventory(string owner) => inventoryOwners.Contains(owner);
        public bool ConsentsToHandover(string recipient) => willingRecipients.Contains(recipient);
    }

    public interface ICommandPolicy
    {
        string ContentFingerprint { get; }
        bool TestOnly { get; }
        // Return null for success. Work on the detached candidate only.
        string Resolve(Snapshot candidate, Command command);
        string ValidateState(Snapshot candidate);
    }
    /// <summary>Capability created after the full initial validation of one Simulation.</summary>
    public sealed class VerifiedSimulationOrigin
    {
        private readonly Snapshot state;
        internal VerifiedSimulationOrigin(Snapshot state) { this.state = state; }
        public Snapshot Capture() => state.Copy();
    }

    public interface IVerifiedCommandPolicy
    {
        IVerifiedCommandCheckpoint Seal(VerifiedSimulationOrigin origin);
    }

    /// <summary>Prepares a checkpoint factory only after complete validation of the detached input.</summary>
    public interface IVerifiedSimulationConstruction
    {
        bool SupportsVerifiedConstruction { get; }
        Func<VerifiedSimulationOrigin, IVerifiedCommandCheckpoint> ValidateForConstruction(Snapshot candidate);
    }

    /// <summary>Private to the owning simulation. Validation returns a new checkpoint only on success.</summary>
    public interface IVerifiedCommandCheckpoint
    {
        string VerifyNext(VerifiedSimulationOrigin origin, Snapshot predecessor, Snapshot candidate,
            CommandReceipt submittedReceipt, out IVerifiedCommandCheckpoint successor);
    }

    /// <summary>Optional resolution from the owning simulation's sealed predecessor.</summary>
    public interface IVerifiedCommandResolution
    {
        bool Resolves(Command command);
        string ResolveNext(VerifiedSimulationOrigin origin, Snapshot predecessor, Snapshot candidate, Command command);
    }

    public sealed class CommandCost
    {
        public string Kind { get; }
        public string ResourceId { get; }
        public RuleQuantity ExactAmount { get; }
        // Existing integer callers retain their exact old value. Fractional consumers must
        // deliberately use ExactAmount; never round, quote a nominal tile, or imply free cost.
        public long Amount=>ExactAmount.Denominator==1?ExactAmount.Numerator:throw new InvalidOperationException("Fractional command cost requires ExactAmount.");
        public CommandCost(string kind, string resourceId, long amount)
        {
            if (!Validation.ValidId(kind) || resourceId == null || resourceId.Length > 96
                || resourceId.Length != 0 && !Validation.ValidId(resourceId) || amount < 1)
                throw new ArgumentException("Invalid command cost.");
            Kind = kind; ResourceId = resourceId; ExactAmount = new RuleQuantity(amount);
        }
        public CommandCost(string kind,string resourceId,RuleQuantity exactAmount)
        {
            if(!Validation.ValidId(kind)||resourceId==null||resourceId.Length>96||resourceId!=""&&!Validation.ValidId(resourceId)||exactAmount==default(RuleQuantity))
                throw new ArgumentException("Invalid exact command cost.");
            Kind=kind;ResourceId=resourceId;ExactAmount=exactAmount;
        }
    }
    public sealed class CommandQueryResult
    {
        private readonly CommandCost[] costs;
        private readonly string[] requiredChoices;
        public bool Supported { get; }
        public bool Admissible { get; }
        public string Code { get; }
        public long ObservedRevision { get; }
        public IReadOnlyList<CommandCost> Costs { get; }
        public IReadOnlyList<string> RequiredChoices { get; }
        public HavenSaleBasis HavenSaleOffer { get; }
        public HavenMealOffer HavenMealOffer { get; }
        public ExpeditionBillBasis ExpeditionBillDraft { get; }
        public NextCharterPlanObservation NextCharterPlanAssessment { get; }
        public NextCharterAgreementAssessment NextCharterAgreementAssessment { get; }
        public CharterAttemptAssessment CharterAttemptAssessment { get; }
        public CommandQueryResult(bool supported, bool admissible, string code, long observedRevision,
            IEnumerable<CommandCost> costs = null, IEnumerable<string> requiredChoices = null)
            : this(supported, admissible, code, observedRevision, costs, requiredChoices, null) { }
        public CommandQueryResult(bool supported, bool admissible, string code, long observedRevision,
            IEnumerable<CommandCost> costs, IEnumerable<string> requiredChoices, HavenSaleBasis havenSaleOffer)
            : this(supported, admissible, code, observedRevision, costs, requiredChoices, havenSaleOffer, null) { }
        public CommandQueryResult(bool supported, bool admissible, string code, long observedRevision,
            IEnumerable<CommandCost> costs, IEnumerable<string> requiredChoices, HavenSaleBasis havenSaleOffer, HavenMealOffer havenMealOffer)
            : this(supported, admissible, code, observedRevision, costs, requiredChoices, havenSaleOffer, havenMealOffer, null) { }
        public CommandQueryResult(bool supported, bool admissible, string code, long observedRevision,
            IEnumerable<CommandCost> costs, IEnumerable<string> requiredChoices, HavenSaleBasis havenSaleOffer,
            HavenMealOffer havenMealOffer, ExpeditionBillBasis expeditionBillDraft)
            : this(supported, admissible, code, observedRevision, costs, requiredChoices, havenSaleOffer, havenMealOffer, expeditionBillDraft, null) { }
        public CommandQueryResult(bool supported, bool admissible, string code, long observedRevision,
            IEnumerable<CommandCost> costs, IEnumerable<string> requiredChoices, HavenSaleBasis havenSaleOffer,
            HavenMealOffer havenMealOffer, ExpeditionBillBasis expeditionBillDraft, NextCharterPlanObservation nextCharterPlanAssessment)
            : this(supported, admissible, code, observedRevision, costs, requiredChoices, havenSaleOffer, havenMealOffer,
                expeditionBillDraft, nextCharterPlanAssessment, null) { }
        public CommandQueryResult(bool supported, bool admissible, string code, long observedRevision,
            IEnumerable<CommandCost> costs, IEnumerable<string> requiredChoices, HavenSaleBasis havenSaleOffer,
            HavenMealOffer havenMealOffer, ExpeditionBillBasis expeditionBillDraft, NextCharterPlanObservation nextCharterPlanAssessment,
            NextCharterAgreementAssessment nextCharterAgreementAssessment)
            : this(supported, admissible, code, observedRevision, costs, requiredChoices, havenSaleOffer, havenMealOffer,
                expeditionBillDraft, nextCharterPlanAssessment, nextCharterAgreementAssessment, null) { }
        public CommandQueryResult(bool supported, bool admissible, string code, long observedRevision,
            IEnumerable<CommandCost> costs, IEnumerable<string> requiredChoices, HavenSaleBasis havenSaleOffer,
            HavenMealOffer havenMealOffer, ExpeditionBillBasis expeditionBillDraft, NextCharterPlanObservation nextCharterPlanAssessment,
            NextCharterAgreementAssessment nextCharterAgreementAssessment, CharterAttemptAssessment charterAttemptAssessment)
        {
            if (observedRevision < 0 || string.IsNullOrEmpty(code) || code.Length > 96
                || code.Any(c => c < 32 || c > 126) || !supported && admissible)
                throw new ArgumentException("Invalid command-query result.");
            this.costs = (costs ?? Array.Empty<CommandCost>()).ToArray();
            this.requiredChoices = (requiredChoices ?? Array.Empty<string>()).ToArray();
            if (this.costs.Any(x => x == null) || this.requiredChoices.Any(x => string.IsNullOrEmpty(x)
                || x.Length > 96 || x.Any(c => c < 32 || c > 126))) throw new ArgumentException("Invalid command-query details.");
            Supported = supported; Admissible = admissible; Code = code; ObservedRevision = observedRevision;
            Costs = Array.AsReadOnly(this.costs); RequiredChoices = Array.AsReadOnly(this.requiredChoices);
            HavenSaleOffer = havenSaleOffer;
            HavenMealOffer = havenMealOffer;
            ExpeditionBillDraft = expeditionBillDraft;
            NextCharterPlanAssessment = nextCharterPlanAssessment;
            NextCharterAgreementAssessment = nextCharterAgreementAssessment;
            CharterAttemptAssessment = charterAttemptAssessment;
        }
    }
    public sealed class CommandOption
    {
        public Command Command { get; }
        public CommandQueryResult Query { get; }
        public CommandOption(Command command, CommandQueryResult query)
        { Command = command ?? throw new ArgumentNullException(nameof(command)); Query = query ?? throw new ArgumentNullException(nameof(query)); }
    }
    /// <summary>Optional read-only command discovery. Query implementations inspect detached state only
    /// and must not roll RNG, write receipts, reserve resources, advance time, or resolve choices.</summary>
    public interface ICommandQueryPolicy
    {
        bool SupportsCommand(CommandKind kind);
        IEnumerable<Command> DiscoverCommands(Snapshot snapshot, Authority authority, string actor);
        CommandQueryResult QueryCommand(Snapshot snapshot, Authority authority, Command command);
    }
    /// <summary>Optional admission for a finite command surface. Assessment stops before execution and RNG.</summary>
    public interface ICommandAdmissionPolicy
    {
        bool SupportsAdmission(CommandKind kind);
        string AssessAdmission(Snapshot snapshot, Command command);
    }

    public enum CommandAdmissionStatus { Admitted, RuleDenied, AlreadyCommitted, Rejected }

    public sealed class CommandAdmission
    {
        public CommandAdmissionStatus Status { get; }
        public string Code { get; }

        internal NativeCommandConstraintV1 FailureConstraint { get; }
        internal NativeAssessmentEnforcementStageV1? FailureStage { get; }
        internal Command FailureCommandV1 { get; }
        internal CommandAdmission(CommandAdmissionStatus status, string code,NativeCommandConstraintV1 failureConstraint=null,
            NativeAssessmentEnforcementStageV1? failureStage=null,Command failureCommand=null)
        {
            Status = status;
            Code = code;
            FailureConstraint=failureConstraint;FailureStage=failureStage;FailureCommandV1=failureCommand;
        }
    }

    /// <summary>Policy-resolved physical inputs; host authority remains outside client payloads.
    /// Called on detached state before duplicate handling and any mutation.</summary>
    public interface ICommandInventoryClaims
    {
        IEnumerable<string> RequiredInventoryOwners(Snapshot state, Command command);
    }

    public sealed class CommandResult
    {
        public Outcome Outcome { get; }
        public string Code { get; }
        public long Revision { get; }
        public bool IsSuspended { get; }
        public RuleTime? TacticalDecisionAt { get; }
        public RuleTime? ReachedClock { get; }
        // Trusted metadata from the actual rejecting check, not another assessment.
        // Uncaptured resolver origins remain absent; Code alone never establishes origin.
        internal NativeExecutionEvidenceV1 ExecutionEvidenceV1 { get; }
        internal NativeCommandConstraintV1 FailureConstraint { get; }
        internal NativeAssessmentEnforcementStageV1? FailureStage { get; }
        internal Command FailureCommandV1 { get; }
        internal CommandResult(Outcome outcome, string code, long revision, bool suspended = false,
            RuleTime? tacticalDecisionAt = null, RuleTime? reachedClock = null,
            NativeCommandConstraintV1 failureConstraint = null, NativeAssessmentEnforcementStageV1? failureStage = null, NativeExecutionEvidenceV1 executionEvidence = null,Command failureCommand = null)
        {
            Outcome = outcome;
            Code = code;
            Revision = revision;
            IsSuspended = suspended;
            TacticalDecisionAt = tacticalDecisionAt;
            ReachedClock = tacticalDecisionAt ?? reachedClock;
            FailureConstraint = failureConstraint;
            FailureStage = failureStage;
            ExecutionEvidenceV1 = executionEvidence;
            FailureCommandV1 = failureCommand;
        }
        internal CommandResult WithExecutionEvidenceV1(NativeExecutionEvidenceV1 evidence)
            =>new CommandResult(Outcome,Code,Revision,IsSuspended,TacticalDecisionAt,ReachedClock,FailureConstraint,FailureStage,evidence,FailureCommandV1);
    }

    public static class Validation
    {
        public const int MaxReceipts = 1024;
        public static bool ValidId(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length > 96) return false;
            foreach (char c in value)
                if (!(c >= 'a' && c <= 'z') && !(c >= 'A' && c <= 'Z')
                    && !(c >= '0' && c <= '9') && c != '_' && c != '-' && c != '.') return false;
            return true;
        }

        private static bool PrintableFingerprint(string value)
        {
            foreach (char c in value) if (c < 32 || c > 126) return false;
            return true;
        }
        // Created inside one Snapshot validation only. The slot is a lookup hint, never
        // authority. A changed field, including on the very same mutable receipt, forces
        // a strict reparse. No state, decisions or commands are shared across validations.
        internal readonly struct ReceiptReader
        {
            private readonly (CommandReceipt Row, Command Parsed)[] slots;

            internal ReceiptReader(Snapshot s)
            {
                slots = CampfireCompletionProfile.IsSelected(s)
                    ? new (CommandReceipt, Command)[s.Receipts.Length] : null;
            }

            internal Command Read(CommandReceipt row)
            {
                if (slots == null || row == null || row.Revision < 1 || row.Revision > slots.Length)
                    return CommandHistory.Read(row);
                int index = (int)row.Revision - 1;
                var prior = slots[index];
                if (prior.Row != null && prior.Row.Revision == row.Revision && prior.Row.Id == row.Id
                    && prior.Row.Principal == row.Principal && prior.Row.Fingerprint == row.Fingerprint)
                    return prior.Parsed;

                var copy = row.Copy();
                var parsed = CommandHistory.Read(copy);
                slots[index] = (copy, parsed);
                return parsed;
            }
        }

        public static void Snapshot(Snapshot s)
        {
            NativeReadInspectionV1.RequireExecution(NativeReadOperationV1.SnapshotValidation);
            if (s == null || !ValidId(s.ContentFingerprint) || s.Revision < 0 || s.Clock < 0 || s.RandomState == 0)
                throw new ArgumentException("Invalid snapshot header.");
            if (s.SchemaVersion == Foundation.Snapshot.ReadyActionSchema
                || s.SchemaVersion == Foundation.Snapshot.RouteMappingWorkSchema
                || s.SchemaVersion == Foundation.Snapshot.RouteReconnaissanceSchema
                || s.SchemaVersion == Foundation.Snapshot.DailyProvisioningSchema
                || s.SchemaVersion == Foundation.Snapshot.RestDebtSchema
                || s.SchemaVersion == Foundation.Snapshot.ExpeditionStrainRecoverySchema) { }
            else if (s.SchemaVersion == Foundation.Snapshot.MoraleRestSchema
                || s.SchemaVersion == Foundation.Snapshot.HavenCareSchema
                || s.SchemaVersion == Foundation.Snapshot.ExpeditionPressureSchema
                || s.SchemaVersion == Foundation.Snapshot.ExpeditionPressureLifecycleSchema
                || s.SchemaVersion == Foundation.Snapshot.ExpeditionCampUseSchema
                || s.SchemaVersion == Foundation.Snapshot.TemporaryCampConstructionSchema
                || s.SchemaVersion == Foundation.Snapshot.PortableStorageSchema
                || s.SchemaVersion == Foundation.Snapshot.Recipe347Schema
                || s.SchemaVersion == Foundation.Snapshot.PortableCountedLotSchema
                || s.SchemaVersion == Foundation.Snapshot.HarvestPreservationSchema
                || s.SchemaVersion == Foundation.Snapshot.HarvestPreservationTreatmentSchema
                || s.SchemaVersion == Foundation.Snapshot.HarvestPreservationExposureSchema
                || s.SchemaVersion == Foundation.Snapshot.MiningAssistantSchema
                || s.SchemaVersion == Foundation.Snapshot.HavenAppraisalSchema || s.SchemaVersion == Foundation.Snapshot.HavenSaleSchema
                || s.SchemaVersion == Foundation.Snapshot.HavenMealSchema || s.SchemaVersion == Foundation.Snapshot.ExpeditionBillSchema
                || s.SchemaVersion == Foundation.Snapshot.ExpeditionEpisodeCloseSchema || s.SchemaVersion == Foundation.Snapshot.NextCharterPlanSchema
                || s.SchemaVersion == Foundation.Snapshot.NextCharterAgreementSchema
                || s.SchemaVersion == Foundation.Snapshot.CharterAttemptSchema
                || s.SchemaVersion == Foundation.Snapshot.LaterEncounterSchema
                || s.SchemaVersion == Foundation.Snapshot.ReinforcementSchema
                || s.SchemaVersion == Foundation.Snapshot.RetreatSchema || s.SchemaVersion == Foundation.Snapshot.ReengagementSchema
                || s.SchemaVersion == Foundation.Snapshot.SurpriseEntrySchema) { }
            else if (s.SchemaVersion == Foundation.Snapshot.ProspectingSchema || s.SchemaVersion == Foundation.Snapshot.MiningAssaySchema
                || s.SchemaVersion == Foundation.Snapshot.DestructiveMiningAssaySchema
                || s.SchemaVersion == Foundation.Snapshot.MiningExpeditionAssignmentSchema
                || s.SchemaVersion == Foundation.Snapshot.MineralPreparationSchema
                || s.SchemaVersion == Foundation.Snapshot.MiningToolCandidateSchema || s.SchemaVersion == Foundation.Snapshot.OrdinaryReceptacleSchema
                || s.SchemaVersion == Foundation.Snapshot.ObservationSchema
                || s.SchemaVersion == Foundation.Snapshot.ExpeditionRouteSchema
                || s.SchemaVersion == Foundation.Snapshot.RouteObservationSchema
                || s.SchemaVersion == Foundation.Snapshot.RouteMappingSchema
                || s.SchemaVersion == Foundation.Snapshot.HuntingTrapSchema
                || s.SchemaVersion == Foundation.Snapshot.BuriedCacheSchema) { }
            else if (s.SchemaVersion != Foundation.Snapshot.Schema && s.SchemaVersion != Foundation.Snapshot.WorkSchema
                && s.SchemaVersion != Foundation.Snapshot.CropSchema && s.SchemaVersion != Foundation.Snapshot.InventorySchema && s.SchemaVersion != Foundation.Snapshot.VesselSchema && s.SchemaVersion != Foundation.Snapshot.MovableVesselSchema && s.SchemaVersion != Foundation.Snapshot.EncounterSchema && s.SchemaVersion != Foundation.Snapshot.ActorLifeSchema && s.SchemaVersion != Foundation.Snapshot.ClubAttackSchema && s.SchemaVersion != Foundation.Snapshot.PostureSchema && s.SchemaVersion != Foundation.Snapshot.TacticalMovementSchema && s.SchemaVersion != Foundation.Snapshot.ConditionSchema && s.SchemaVersion != Foundation.Snapshot.SharedWorldSchema && s.SchemaVersion != Foundation.Snapshot.CalendarCombatSchema && s.SchemaVersion != Foundation.Snapshot.FormulaWorkSchema && s.SchemaVersion != Foundation.Snapshot.CraftingConsequenceSchema && s.SchemaVersion != Foundation.Snapshot.RepairWorkSchema && s.SchemaVersion != Foundation.Snapshot.ManufacturingSchema && s.SchemaVersion != Foundation.Snapshot.SupplyCacheSchema && s.SchemaVersion != Foundation.Snapshot.PortableEquipmentSchema && s.SchemaVersion != Foundation.Snapshot.CharacterAdvancementSchema && s.SchemaVersion != Foundation.Snapshot.RepeatingCrossbowSchema && s.SchemaVersion != Foundation.Snapshot.PeriodicRiderSchema && s.SchemaVersion != Foundation.Snapshot.SharedBonusActionSchema && s.SchemaVersion != Foundation.Snapshot.OverwatchSchema && s.SchemaVersion != Foundation.Snapshot.OverwatchExecutionSchema && s.SchemaVersion != Foundation.Snapshot.SoldierInitialLoadoutSchema && s.SchemaVersion != Foundation.Snapshot.SoldierInitialBuildSchema && s.SchemaVersion != Foundation.Snapshot.SoldierTacticalTechniquesSchema && s.SchemaVersion != Foundation.Snapshot.CharacterAdvancementHistorySchema && s.SchemaVersion != Foundation.Snapshot.TacticalAssessmentSchema && s.SchemaVersion != Foundation.Snapshot.CommandStepSchema && s.SchemaVersion != Foundation.Snapshot.SuppressionFireSchema && s.SchemaVersion != Foundation.Snapshot.DefensiveFormationSchema && s.SchemaVersion != Foundation.Snapshot.FishingTrapLegacySchema && s.SchemaVersion != Foundation.Snapshot.FishingTrapBaitSchema && s.SchemaVersion != Foundation.Snapshot.FishingTrapSchema && s.SchemaVersion != Foundation.Snapshot.FishingStockSchema && s.SchemaVersion != Foundation.Snapshot.ExpeditionAssignmentSchema && s.SchemaVersion != Foundation.Snapshot.OffCalendarActivitySchema && s.SchemaVersion != Foundation.Snapshot.HarvestSchema && s.SchemaVersion != Foundation.Snapshot.HarvestManifestSchema && s.SchemaVersion != Foundation.Snapshot.MiningSchema && s.SchemaVersion != Foundation.Snapshot.DodgeSchema && s.SchemaVersion != Foundation.Snapshot.BuriedCacheSchema && s.SchemaVersion != Foundation.Snapshot.SharedCharacterAdvancementSchema && s.SchemaVersion != Foundation.Snapshot.MiningAssistantSchema)
                throw new ArgumentException("Unsupported snapshot schema.");
            if (s.SchemaVersion >= Foundation.Snapshot.RouteMappingSchema && !s.TestOnly)
                throw new ArgumentException("TEST_ONLY route-mapping state cannot be loaded as release content.");
            if (s.SchemaVersion == Foundation.Snapshot.Schema && (s.Work != null || s.RuleClock != default))
                throw new ArgumentException("Legacy snapshot cannot contain unsaved work or exact time.");
            if (s.SchemaVersion >= Foundation.Snapshot.WorkSchema && (s.Work == null || s.Clock != 0
                || s.Work.Lots.Count > Foundation.Snapshot.MaxWorkRecords
                || s.Work.WorkerIntervals.Count > Foundation.Snapshot.MaxWorkRecords
                || s.Work.Reservations.Count > Foundation.Snapshot.MaxWorkRecords))
                throw new ArgumentException("Invalid work snapshot or session capacity exceeded.");
            if(s.SchemaVersion<Foundation.Snapshot.InventorySchema&&s.Work!=null&&s.Work.RequiresRationalSchema)throw new ArgumentException("Fractional/partial ledger requires an explicit later snapshot schema.");
            if (s.Crops == null || s.CropFood == null || s.CropPlots == null || s.Crops.Length > Foundation.Snapshot.MaxCropBatches
                || s.CropPlots.Length > Foundation.Snapshot.MaxCropBatches || s.CropPlots.Any(p => p == null)
                || s.CropFood.Length > Foundation.Snapshot.MaxCropBatches || s.Crops.Any(c => c == null) || s.CropFood.Any(f => f == null)
                || (s.SchemaVersion < Foundation.Snapshot.CropSchema && (s.Crops.Length != 0 || s.CropFood.Length != 0 || s.CropPlots.Length != 0)))
                throw new ArgumentException("Invalid crop snapshot collections or schema.");
            if (s.SchemaVersion >= Foundation.Snapshot.CropSchema && (s.Work.Lots.Count > Foundation.Snapshot.MaxCropWorkRecords
                || s.Work.WorkerIntervals.Count > Foundation.Snapshot.MaxCropWorkRecords
                || s.Work.Reservations.Count > Foundation.Snapshot.MaxCropWorkRecords))
                throw new ArgumentException("Crop session ledger capacity exceeded.");
            if (s.Actors == null || s.Objects == null || s.Receipts == null || s.Actors.Length == 0
                || s.Actors.Length > global::Decennium.Foundation.Snapshot.MaxActors || s.Objects.Length > 64 || s.Receipts.Length > CampfireContinuationProfile.Limit(s,MaxReceipts))
                throw new ArgumentException("Invalid snapshot counts.");
            if (s.Actors.Any(a => a == null || !ValidId(a.Id) || a.Tokens < 0)
                || s.Objects.Any(o => o == null || !ValidId(o.Id))) throw new ArgumentException("Invalid entity.");
            if (s.Actors.Select(a => a.Id).Concat(s.Objects.Select(o => o.Id)).Distinct(StringComparer.Ordinal).Count()
                != s.Actors.Length + s.Objects.Length) throw new ArgumentException("Duplicate entity ID.");
            if (s.Work != null && s.Work.WorkerIntervals.Any(w => !s.Actors.Any(a => a.Id == w.WorkerId)))
                throw new ArgumentException("Work interval references an unknown actor.");
            if (s.Crops.Select(c => c.Id).Distinct(StringComparer.Ordinal).Count() != s.Crops.Length
                || s.CropPlots.Select(p => p.Id).Distinct(StringComparer.Ordinal).Count() != s.CropPlots.Length
                || s.Crops.SelectMany(c => c.Tasks).Select(t => t.Id).Distinct(StringComparer.Ordinal).Count() != s.Crops.Sum(c => c.Tasks.Count)
                || s.CropFood.Select(f => f.LotId).Distinct(StringComparer.Ordinal).Count() != s.CropFood.Length
                || s.CropFood.Select(f => f.BatchId).Distinct(StringComparer.Ordinal).Count() != s.CropFood.Length)
                throw new ArgumentException("Duplicate crop, work or output identity.");
            foreach (var crop in s.Crops)
            {
                if (crop.UpdatedAt != s.RuleClock || !s.Work.Lots.Any(l => l.Id == crop.SeedLotId) || !s.CropPlots.Any(p => p.Id == crop.PlotId))
                    throw new ArgumentException("Crop clock or seed provenance mismatch.");
                foreach (var task in crop.Tasks)
                    if (!s.Actors.Any(a => a.Id == task.WorkerId)
                        || task.InputReservations.Any(id => !s.Work.Reservations.Any(r => r.Id == id && r.JobId == task.Id)))
                        throw new ArgumentException("Unknown crop worker or input reservation.");
            }
            if (s.CropFood.Any(f => !s.Crops.Any(c => c.Id == f.BatchId) || !s.Work.Lots.Any(l => l.Id == f.LotId)))
                throw new ArgumentException("Unknown crop output lot or source batch.");
            if (s.Receipts.Any(r => r == null || !ValidId(r.Principal) || !ValidId(r.Id)
                || string.IsNullOrEmpty(r.Fingerprint) || r.Fingerprint.Length > 512
                || !PrintableFingerprint(r.Fingerprint) || r.Revision < 1 || r.Revision > s.Revision))
                throw new ArgumentException("Invalid receipt.");
            // Both names passed ValidId above. Ordinal tuple equality preserves
            // the prior composite key without building another string per receipt.
            if (s.Receipts.Select(r => (r.Principal, r.Id)).Distinct().Count() != s.Receipts.Length)
                throw new ArgumentException("Duplicate receipt.");
            ExpeditionAssignmentValidation.Validate(s);
            WorldActivityValidation.Validate(s);
            InventoryValidation.Validate(s);
            WaterVesselValidation.Validate(s);
            VesselHandlingValidation.Validate(s);
            EncounterHistory.Validate(s);
            FixedEncounterValidation.Validate(s);
            CampfireGenesisProfile.Validate(s);
            ActorLifeValidation.Validate(s);
            ClubAttackValidation.Validate(s);
            ActorMovementValidation.Validate(s);
            TacticalMovementValidation.Validate(s);
            ActorConditionValidation.Validate(s);
            WorldScheduleValidation.Validate(s);
            FormulaWorkValidation.Validate(s);
            CraftingConsequenceValidation.Validate(s);
            RepairWorkValidation.Validate(s);
            ManufacturingValidation.Validate(s);
            Recipe347Validation.Validate(s);
            SupplyCacheValidation.Validate(s);
            PortableEquipmentValidation.Validate(s);
            CampfireMeleeProfile.Validate(s);
            var reader = new ReceiptReader(s);
            CampfireHealingProfile.Validate(s, reader);
            CampfireConsecrationProfile.Validate(s, reader);
            CampfireInvocationProfile.Validate(s, reader);
            CampfireLayOnHandsProfile.Validate(s, reader);
            CampfireSmiteProfile.Validate(s, reader);
            CampfireBlessingProfile.Validate(s, reader);
            CampfirePoisonProfile.Validate(s, reader);
            CharacterAdvancementValidation.Validate(s);
            RangedCombatValidation.Validate(s);
            PeriodicRiderValidation.Validate(s);
            OverwatchValidation.Validate(s);
            CampfireOverwatchProfile.Validate(s, reader);
            ReadyActionValidation.Validate(s);
            SoldierTacticalFeatureValidation.Validate(s);
            CampfireTechniquesProfile.Validate(s, reader);
            CampfireRepositionProfile.Validate(s, reader);
            CampfireHazardProfile.Validate(s);
            var sermonRevisions=CampfireChantProfile.ValidateState(s, reader);
            CampfireWardProfile.Validate(s,reader);
            CampfireMedicProfile.Validate(s,reader);
            CampfireBulwarkProfile.Validate(s,reader);
            CampfireDivineSmiteProfile.Validate(s, reader, sermonRevisions);
            CampfireApproachProfile.Validate(s, reader);
            CampfireFeintProfile.Validate(s, reader);
            CampfireGuardianProfile.Validate(s, reader);
            CampfireProtectiveProfile.Validate(s, reader);
            CampfireCommanderProfile.Validate(s, reader);
            CampfireCoordinatedProfile.Validate(s);
            DefensiveFormationValidation.Validate(s);
            FishingTrapValidation.Validate(s);
            HarvestValidation.Validate(s);
            HarvestRequirementWorkValidation.Validate(s);
            HarvestPreservationTreatmentValidation.Validate(s);
            HarvestPreservationEvidenceValidation.Validate(s);
            ConnectedBloodSpecimen.Validate(s);
            ConnectedRecipe4Batch.Validate(s);
            ConnectedVialRules.Validate(s);
            CompanionStabilizationAttempt.Validate(s);
            MiningValidation.Validate(s);
            HavenAppraisalValidation.Validate(s);
            HavenSaleValidation.Validate(s);
            HavenMealPurchaseValidation.Validate(s);
            ExpeditionBillValidation.Validate(s);
            ExpeditionEpisodeCloseValidation.Validate(s);
            NextCharterPlanValidation.Validate(s);
            NextCharterAgreementValidation.Validate(s);
            CharterAttemptValidation.Validate(s);
            LaterEncounterValidation.Validate(s);
            ReinforcementValidation.Validate(s);
            RetreatValidation.Validate(s);
            ReengagementValidation.Validate(s);
            SurpriseEntryValidation.Validate(s);
            ProspectingValidation.Validate(s);
            MiningAssayValidation.Validate(s);
            DestructiveMiningAssayValidation.Validate(s);
            MineralPreparationValidation.Validate(s);
            MiningToolValidation.Validate(s);
            OrdinaryReceptacleValidation.Validate(s);
            ObservationValidation.Validate(s);
            ExplorationSearchValidation.Validate(s);
            ExplorationHideValidation.Validate(s);
            ExpeditionRouteTravelValidation.Validate(s);
            ExpeditionRouteSpatialValidation.Validate(s);
            ExpeditionRouteMappingValidation.Validate(s);
            ExpeditionRouteMappingWorkValidation.Validate(s);
            ExpeditionRouteReconnaissanceValidation.Validate(s);
            ExpeditionProvisioningValidation.Validate(s);
            WoundTreatmentStation.Validate(s);
            ConsumeDecayRecord.Validate(s);
            ShortRestBerth.Validate(s);
            FleshWardenProfile.Validate(s);
            ClericRpProfile.Validate(s);
            ClericRepertoireProfile.Validate(s);
            ClericSettlementProfile.Validate(s);
            SpellCastingProfile.Validate(s);
            ClericLongRestProfile.Validate(s);
            PostRecoveryProfile.Validate(s);
            BishopProfile.Validate(s);
            DeclaredGeometryProfile.Validate(s);
            FerryWraithProfile.Validate(s);
            ConsecrationProfile.Validate(s);
            OrdinaryMagicProfile.Validate(s);
            TypedDamageRecord.Validate(s);
            FrightenedProfile.Validate(s);
            ExpeditionPressureValidation.Validate(s);
            ExpeditionCampValidation.Validate(s);
            TemporaryCampConstructionValidation.Validate(s);
            HuntingTrapValidation.Validate(s);
            CacheExcavationValidation.Validate(s);
        }
    }

    // Single-threaded host owner. Network transport, cadence and production rules are outside this increment.
    public sealed partial class Simulation
    {
        private Snapshot state;
        private readonly ICommandPolicy policy;
        private readonly VerifiedSimulationOrigin verificationOrigin;
        private IVerifiedCommandCheckpoint checkpoint;

        public Simulation(ICommandPolicy policy, Snapshot initial, ExecutionProfile profile)
            : this(policy, initial, profile, CommandVerification.FullReplay) { }

        public Simulation(ICommandPolicy policy, Snapshot initial, ExecutionProfile profile, CommandVerification verification)
        {
            this.policy = policy ?? throw new ArgumentNullException(nameof(policy));
            if (!Enum.IsDefined(typeof(ExecutionProfile), profile)) throw new ArgumentException("Invalid profile.");
            if (!Enum.IsDefined(typeof(CommandVerification), verification)) throw new ArgumentException("Invalid command verification.");
            var owned = initial;
            if (verification == CommandVerification.VerifiedPrefix) {
                // Check the external shape before copying, then fully validate the exact
                // detached predecessor that this instance will own and seal.
                Validation.Snapshot(initial);
                owned = initial.Copy();
            }
            if (verification == CommandVerification.VerifiedPrefix && profile == ExecutionProfile.Laboratory
                && policy.TestOnly && policy is IVerifiedCommandPolicy
                && policy is IVerifiedSimulationConstruction construction && construction.SupportsVerifiedConstruction) {
                ValidateCandidateShape(owned);
                var seal = construction.ValidateForConstruction(owned)
                    ?? throw new ArgumentException("Verified construction did not establish a checkpoint factory.");
                verificationOrigin = new VerifiedSimulationOrigin(owned);
                checkpoint = seal(verificationOrigin)
                    ?? throw new ArgumentException("Verified construction did not establish a checkpoint.");
            } else {
                ValidateCandidate(owned);
                if (profile == ExecutionProfile.Release && (policy.TestOnly || owned.TestOnly))
                    throw new InvalidOperationException("TEST_ONLY content is forbidden in release.");
                if (verification == CommandVerification.VerifiedPrefix) {
                    if (profile != ExecutionProfile.Laboratory || !policy.TestOnly || !(policy is IVerifiedCommandPolicy verifiedPolicy))
                        throw new ArgumentException("Verified prefix is unavailable for this policy and profile.");
                    verificationOrigin = new VerifiedSimulationOrigin(owned);
                    checkpoint = verifiedPolicy.Seal(verificationOrigin)
                        ?? throw new ArgumentException("Verified prefix is unavailable for this selected content.");
                }
            }
            state = verificationOrigin == null ? owned.Copy() : owned;
            readStateV1 = PrepareReadStateV1(state);
            readStateOwnerV1.Current = readStateV1.Stamp;
        }
        /// <summary>Authoritative snapshot for trusted simulation and persistence callers.</summary>
        public Snapshot Capture() { RequireOwnerEntryV1(); return state.Copy(); }

        /// <summary>Player-facing Search history for the controlled observer, without private roll or cue evidence.</summary>
        public ExplorationSearchView ObserveExplorationSearch(Authority authority, string attemptId)
        {
            RequireOwnerEntryV1();
            var search = state.ExplorationSearch;
            if (search == null || authority?.Controls(search.Definition.SearcherId) != true) return null;
            var attempt = search.Attempts.SingleOrDefault(x => x.Id == attemptId);
            if (attempt == null) return null;
            var result = attempt.Status == ExplorationSearchStatus.Completed
                ? state.ObservationActions.Single(x => x.Id == attempt.End.ObservationId) : null;
            return new ExplorationSearchView(attempt, result);
        }
        /// <summary>Player-facing ordinary Hide lifecycle for its controlled hider.</summary>
        public ExplorationHideView ObserveExplorationHide(Authority authority, string attemptId)
        {
            RequireOwnerEntryV1();
            var hide = state.ExplorationHide;
            if (hide == null || authority?.Controls(hide.Definition.HiderId) != true) return null;
            var attempt = hide.Attempts.SingleOrDefault(x => x.Id == attemptId);
            return attempt == null ? null : new ExplorationHideView(attempt);
        }

        private void ValidateCandidateShape(Snapshot candidate)
        {
            Validation.Snapshot(candidate);
            if (candidate.ContentFingerprint != policy.ContentFingerprint || candidate.TestOnly != policy.TestOnly)
                throw new ArgumentException("Content fingerprint or scope mismatch.");
        }

        private void ValidateCandidate(Snapshot candidate)
        {
            ValidateCandidateShape(candidate);
            string error = policy.ValidateState(candidate);
            if (error != null) throw new ArgumentException(error);
        }
        private string ValidateCommandAndAuthority(Authority authority, Command command)
            => AssessCommandAndAuthorityV1(authority, command)?.NativeCode;

        private NativeCommandConstraintV1 AssessCommandAndAuthorityV1(Authority authority, Command command, Snapshot claimsView = null)
        {
            if (authority == null || command == null || !Validation.ValidId(command.Id)
                || !Validation.ValidId(command.Actor) || command.Target == null || command.Target.Length > 96
                || (command.Target.Length != 0 && !Validation.ValidId(command.Target)) || command.ExpectedRevision < 0
                || !Enum.IsDefined(typeof(CommandKind), command.Kind)) return new NativeCommandConstraintV1("InvalidCommand", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1313);
            if(CampfireCommanderProfile.IsSelected(state)&&CampfireCommanderProfile.IsCommand(command.Kind)) {
                if(authority.Principal!="camp.player")return new NativeCommandConstraintV1("NotAuthorized", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1469);
                var commanderShape=CampfireCommanderProfile.PayloadConstraintV1(state,command);
                if(commanderShape!=null)return commanderShape;
            }
            var protectiveShape = CampfireProtectiveProfile.PayloadConstraintV1(state, command);
            if (protectiveShape != null) return protectiveShape;
            var guardianShape = CampfireGuardianProfile.PayloadConstraintV1(state, command);
            if (guardianShape != null) return guardianShape;
            var bulwark=CampfireBulwarkProfile.Preflight(state,command,authority);
            if(bulwark!=null)return bulwark;
            var medic=CampfireMedicProfile.Preflight(state,command,authority);
            if(medic!=null)return medic;
            var ward=CampfireWardProfile.Preflight(state,command,authority);
            if(ward!=null)return ward;
            var chant=CampfireChantCommands.Preflight(state,command,authority);
            if(chant!=null)return chant;
            var coordinated=CampfireCoordinatedProfile.Preflight(state,command,authority);
            if(coordinated!=null)return coordinated;
            var feintShape = CampfireFeintProfile.PayloadConstraintV1(state, command);
            if (feintShape != null) return feintShape;
            if ((command.Kind == CommandKind.UseFeint || CampfireGuardianProfile.IsCommand(command.Kind)
                || CampfireProtectiveProfile.IsCommand(command.Kind)) && authority.Principal != "camp.player")
                return new NativeCommandConstraintV1("NotAuthorized", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1463);
            var approachShape=CampfireApproachProfile.PayloadConstraintV1(state,command);
            if(approachShape!=null)return approachShape;
            if(CampfireApproachProfile.OpeningInventoryOwners(state,command).Any(owner=>!authority.MayUseInventory(owner)))
                return new NativeCommandConstraintV1("InventoryNotAuthorized","engine/com.decennium.foundation/Runtime/Core/Simulation.cs",1409);
            if(CampfireApproachProfile.IsSelected(state)&&authority.Principal==CampfireApproachProfile.ClockPrincipal&&command.Kind!=CommandKind.AdvanceClock)
                return new NativeCommandConstraintV1("NotAuthorized","engine/com.decennium.foundation/Runtime/Core/Simulation.cs",1401);
            var divineShape=CampfireDivineSmiteProfile.PayloadConstraintV1(state,command);
            if(divineShape!=null)return divineShape;
            var repositionShape=CampfireRepositionProfile.PayloadConstraintV1(state,command);
            if(repositionShape!=null)return repositionShape;
            var techniqueShape=CampfireTechniquesProfile.PayloadConstraintV1(state,command);
            if(techniqueShape!=null)return techniqueShape;
            var overwatchShape=CampfireOverwatchProfile.PayloadConstraintV1(state,command);
            if(overwatchShape!=null)return overwatchShape;
            var poisonShape=CampfirePoisonProfile.PayloadConstraintV1(state,command);
            if(poisonShape!=null)return poisonShape;
            if(CampfirePoisonProfile.IsSelected(state)) {
                if(authority.Principal==CampfirePoisonProfile.ClockPrincipal&&command.Kind!=CommandKind.AdvanceClock)
                    return new NativeCommandConstraintV1("NotAuthorized","engine/com.decennium.foundation/Runtime/Core/Simulation.cs",1383);
                if(command.Kind==CommandKind.AdvanceClock&&!(CampfireApproachProfile.IsSelected(state)&&authority.Principal==CampfireApproachProfile.ClockPrincipal
                    &&authority.CanAdvanceClock&&CampfireApproachProfile.Party.Contains(command.Actor)&&authority.Controls(command.Actor))&&(authority.Principal!=CampfirePoisonProfile.ClockPrincipal
                    ||!authority.CanAdvanceClock||!authority.Controls(CampfirePoisonProfile.OwnerId)))
                    return new NativeCommandConstraintV1("NotAuthorized","engine/com.decennium.foundation/Runtime/Core/Simulation.cs",1384);
                bool preparing=command.Kind==CommandKind.BeginPoisonPreparation||command.Kind==CommandKind.InterruptPoisonPreparation;
                if(preparing||command.Kind==CommandKind.ApplyPreparedPoison) {
                    if(!authority.Controls(CampfirePoisonProfile.OwnerId)||!authority.MayUseInventory(CampfirePoisonProfile.OwnerId))
                        return new NativeCommandConstraintV1("InventoryNotAuthorized","engine/com.decennium.foundation/Runtime/Core/Simulation.cs",1388);
                    var ids=preparing?CampfirePoisonProfile.VialIds.Concat(new[]{CampfirePoisonProfile.KitId}):
                        new[]{command.Target,state.SourcePoison.Doses.FirstOrDefault(x=>x.Id==command.PoisonApply.DoseId)?.VialId};
                    if(ids.Where(id=>id!=null).Select(id=>state.PortableEquipment.FirstOrDefault(x=>x.Id==id)).Where(x=>x!=null)
                        .Any(x=>!authority.MayUseInventory(x.OwnerId)))
                        return new NativeCommandConstraintV1("InventoryNotAuthorized","engine/com.decennium.foundation/Runtime/Core/Simulation.cs",1393);
                }
                if(command.Kind==CommandKind.CurePeriodicRider) {
                    var patient=state.PeriodicRiders.FirstOrDefault(x=>x.Id==command.Target)?.TargetId;
                    if(patient!=null&&!authority.Controls(patient))return new NativeCommandConstraintV1("NotAuthorized","engine/com.decennium.foundation/Runtime/Core/Simulation.cs",1397);
                }
            }
            var smiteShape=CampfireSmiteProfile.PayloadConstraintV1(state,command);
            if(smiteShape!=null)return smiteShape;
            if(command.SmiteHealing!=null&&command.SmiteHealing.Allocations.Any(x=>!authority.Controls(x.TargetId)))
                return new NativeCommandConstraintV1("NotAuthorized", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1374);
            if(command.MercifulSmite!=null) {
                var offered=CampfireSmiteProfile.Offer(state,command.Target);
                var physical=offered==null?null:state.PortableEquipment.FirstOrDefault(x=>x.Id==offered.WeaponSource.PhysicalWeaponId);
                if(offered!=null&&!authority.Controls(offered.ActorId))return new NativeCommandConstraintV1("NotAuthorized", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1374);
                if(physical!=null&&!authority.MayUseInventory(physical.OwnerId))return new NativeCommandConstraintV1("InventoryNotAuthorized", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1374);
            }
            var handsShape=CampfireLayOnHandsProfile.PayloadConstraintV1(state,command);
            if(handsShape!=null)return handsShape;
            if(command.LayOnHands!=null&&!authority.Controls(command.Target))
                return new NativeCommandConstraintV1("NotAuthorized", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1374);
            bool combatKind=command.Kind==CommandKind.SelectCombatStance||command.Kind==CommandKind.AttackClub||command.Kind==CommandKind.ResolveKnockout||command.Kind==CommandKind.Dodge
                ||command.Kind==CommandKind.AttackCreatureFeature||command.Kind==CommandKind.AttackMeleeWeapon
                ||command.Kind==CommandKind.AttackUnarmed||command.Kind==CommandKind.RespondOpportunityAttack||command.Kind==CommandKind.RespondPress
                ||command.Kind==CommandKind.RespondOverwatch||command.Kind==CommandKind.Ready||command.Kind==CommandKind.RespondReady
                ||command.Kind==CommandKind.TacticalAssessment
                ||command.Kind==CommandKind.OfferCommandStep||command.Kind==CommandKind.RespondCommandStep||command.Kind==CommandKind.RespondDefensiveFormation;
            if(combatKind!=(command.Combat!=null)||command.Combat!=null&&command.Inventory!=null)return new NativeCommandConstraintV1("UnexpectedCombatPayload", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1320);
            if(command.Kind==CommandKind.AttackCreatureFeature&&command.Combat?.FeatureId=="")return new NativeCommandConstraintV1("CreatureAttackSourceRequired", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1321);
            if(command.Combat!=null&&command.Combat.FeatureId!=""
                &&(!(state.FerryWraith!=null&&command.Actor==FerryWraithProfile.Actor&&command.Combat.FeatureId==FerryWraithProfile.Feature)
                    &&CampfireMeleeProfile.HeavyBlowWeaponId(state,command.Actor,command.Combat.FeatureId)==null
                    ||command.Kind!=CommandKind.AttackCreatureFeature&&(command.Kind!=CommandKind.RespondOpportunityAttack||!command.Combat.Choice)))
                return new NativeCommandConstraintV1("CreatureAttackSourceUnavailable", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1325);
            if(command.Combat?.WeaponAbility!=null&&(!CampfireMeleeProfile.IsSelected(state)
                ||command.Kind!=CommandKind.AttackMeleeWeapon&&(command.Kind!=CommandKind.RespondOpportunityAttack||!command.Combat.Choice))
                ||command.Kind==CommandKind.AttackMeleeWeapon&&command.Combat?.WeaponAbility==null)
                return new NativeCommandConstraintV1("PhysicalMeleePayloadUnavailable", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1326);
            if(command.Kind==CommandKind.HandleMeleeWeapon||command.Kind==CommandKind.ReleaseMeleeGrip) {
                if(!CampfireMeleeProfile.IsSelected(state)||!Validation.ValidId(command.Target)||command.X!=0||command.Y!=0
                    ||command.Kind==CommandKind.ReleaseMeleeGrip&&command.Inventory!=null
                    ||command.Kind==CommandKind.HandleMeleeWeapon&&(command.Inventory==null||command.Inventory.Amount!=new RuleQuantity(1)
                        ||command.Inventory.Destination!=""||command.Inventory.Handling==HandlingKind.Handover))
                    return new NativeCommandConstraintV1("PhysicalMeleeHandlingUnavailable", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1326);
            }
            if((command.Kind==CommandKind.AdvanceCharacterLevel)!=(command.Advancement!=null)
                ||command.Advancement!=null&&(command.Inventory!=null||command.Combat!=null))return new NativeCommandConstraintV1("UnexpectedCommandPayload", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1327);
            if(command.Fingerprint.Length>512)return new NativeCommandConstraintV1("CommandFingerprintTooLong", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1328);
            if((command.Kind==CommandKind.UseConsecrate)!=(command.GetConsecrateRequest()!=null))return new NativeCommandConstraintV1("UnexpectedConsecratePayload", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1329);
            var invocationShape = BishopProfile.InvocationPayloadConstraintV1(state,command);
            if(invocationShape!=null)return invocationShape;
            if(command.DivineInvocation!=null && command.DivineInvocation.TargetIds.Any(x=>!authority.Controls(x)))return new NativeCommandConstraintV1("NotAuthorized", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1332);
            var spellShape = SpellCastingProfile.PayloadConstraintV1(state, command);
            if (spellShape != null) return spellShape;
            if(CampfireBlessingProfile.IsSelected(state)&&command.SpellCast!=null) {
                if(!authority.Controls(command.Target))return new NativeCommandConstraintV1("NotAuthorized", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1448);
                var focus=state.PortableEquipment.FirstOrDefault(x=>x.Id==command.SpellCast.FocusItemId);
                if(focus!=null&&!authority.MayUseInventory(focus.OwnerId))return new NativeCommandConstraintV1("InventoryNotAuthorized", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1450);
            }
            if (command.SpellCast?.WillingTarget == true && !authority.Controls(command.Target)) return new NativeCommandConstraintV1("NotAuthorized", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1335);
            if ((command.Kind == CommandKind.SelectMercyBeneficiaries) != (command.MercySelection != null)
                || command.MercySelection != null && (!CampfireHealingProfile.IsSelected(state) || !Validation.ValidId(command.Target)
                    || command.X != 0 || command.Y != 0 || command.Inventory != null || command.Combat != null || command.Advancement != null
                    || command.Ranged != null || command.OverwatchRider != OverwatchRider.None || command.SuppressionFire != null
                    || command.DefensiveFormation != null || command.ExpeditionAssignment != null || command.HarvestSelection != null
                    || command.MiningSelection != null || command.ProspectingExposure != null || command.RouteMappingWork != null
                    || command.IntimidatingPresence != null || command.HealingRite != null || command.SpellCast != null || command.Guidance != null
                    || command.SanctuaryResponse != null || command.DivineInvocation != null || command.GetConsecrateRequest() != null))
                return new NativeCommandConstraintV1("UnexpectedMercySelectionPayload", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1383);
            if (command.HealingRite != null && (command.Kind != CommandKind.UseHealingRite || !state.ConnectedClericSettlement&&!CampfireHealingProfile.IsSelected(state)
                || command.Inventory != null || command.Combat != null || command.Advancement != null || command.Ranged != null
                || command.IntimidatingPresence != null || command.OverwatchRider != OverwatchRider.None
                || command.SuppressionFire != null || command.DefensiveFormation != null || command.ExpeditionAssignment != null
                || command.HarvestSelection != null || command.MiningSelection != null || command.ProspectingExposure != null
                || command.RouteMappingWork != null)) return new NativeCommandConstraintV1("UnexpectedHealingRitePayload", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1341);
            if (command.Advancement?.UsesClericSettlementReceipt == true
                && (!state.ConnectedClericSettlement || command.Actor != ClericRpProfile.Actor)) return new NativeCommandConstraintV1("UnsupportedAdvancementPath", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1343);
            if (command.HealingRite != null && command.HealingRite.CurePreference != RadianceCurePreference.None
                && !authority.Controls(command.Target)) return new NativeCommandConstraintV1("NotAuthorized", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1345);
            if ((command.Kind == CommandKind.UseIntimidatingPresence) != (command.IntimidatingPresence != null)
                || command.IntimidatingPresence != null && (command.Target != "" || command.X != 0 || command.Y != 0
                    || command.Inventory != null || command.Combat != null || command.Advancement != null || command.Ranged != null
                    || command.OverwatchRider != OverwatchRider.None || command.SuppressionFire != null || command.DefensiveFormation != null
                    || command.ExpeditionAssignment != null || command.HarvestSelection != null || command.MiningSelection != null
                    || command.ProspectingExposure != null || command.RouteMappingWork != null)) return new NativeCommandConstraintV1("UnexpectedIntimidatingPresencePayload", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1351);
            if(command.Kind==CommandKind.ResolveExpeditionStrainRecovery
                &&(command.Target==""||command.X!=0||command.Y!=0||command.Inventory!=null||command.Combat!=null
                    ||command.Advancement!=null||command.Ranged!=null||command.OverwatchRider!=OverwatchRider.None
                    ||command.SuppressionFire!=null||command.DefensiveFormation!=null||command.ExpeditionAssignment!=null
                    ||command.HarvestSelection!=null||command.MiningSelection!=null||command.ProspectingExposure!=null
                    ||command.RouteMappingWork!=null))return new NativeCommandConstraintV1("UnexpectedStrainRecoveryPayload", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1357);
            if ((command.Kind == CommandKind.RecordProspectingExposure) != (command.ProspectingExposure != null)
                || command.ProspectingExposure != null && (command.Inventory != null || command.Combat != null
                    || command.Advancement != null || command.Ranged != null || command.HarvestSelection != null
                    || command.MiningSelection != null || command.Target == "" || command.X != 0 || command.Y != 0))
                return new NativeCommandConstraintV1("UnexpectedProspectingPayload", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1362);
            if(command.Kind==CommandKind.RecordHarvestPreservationExposure
                &&(command.Target==""||command.X!=0||command.Y!=0||command.Inventory!=null||command.Combat!=null
                    ||command.Advancement!=null||command.Ranged!=null||command.OverwatchRider!=OverwatchRider.None
                    ||command.SuppressionFire!=null||command.DefensiveFormation!=null||command.ExpeditionAssignment!=null
                    ||command.HarvestSelection!=null||command.MiningSelection!=null||command.ProspectingExposure!=null
                    ||command.RouteMappingWork!=null))return new NativeCommandConstraintV1("UnexpectedHarvestExposurePayload", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1368);
            if ((command.Kind == CommandKind.StartRouteMappingWork) != (command.RouteMappingWork != null)
                || command.RouteMappingWork != null && (command.Inventory != null || command.Combat != null
                    || command.Advancement != null || command.Ranged != null || command.OverwatchRider != OverwatchRider.None
                    || command.SuppressionFire != null || command.DefensiveFormation != null
                    || command.ExpeditionAssignment != null || command.HarvestSelection != null
                    || command.MiningSelection != null || command.ProspectingExposure != null
                    || command.Target == "" || command.X != 0 || command.Y != 0))
                return new NativeCommandConstraintV1("UnexpectedRouteMappingWorkPayload", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1376);
            bool routeReconnaissanceCommand = command.Kind == CommandKind.StartRouteReconnaissance
                || command.Kind == CommandKind.PauseRouteReconnaissance || command.Kind == CommandKind.ResumeRouteReconnaissance;
            if (routeReconnaissanceCommand && (command.Inventory != null || command.Combat != null
                || command.Advancement != null || command.Ranged != null || command.OverwatchRider != OverwatchRider.None
                || command.SuppressionFire != null || command.DefensiveFormation != null
                || command.ExpeditionAssignment != null || command.HarvestSelection != null
                || command.MiningSelection != null || command.ProspectingExposure != null
                || command.RouteMappingWork != null || command.Target == "" || command.X != 0 || command.Y != 0))
                return new NativeCommandConstraintV1("UnexpectedRouteReconnaissancePayload", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1385);
            if((command.Kind==CommandKind.ResolveOverwatchRider)!=(command.OverwatchRider!=OverwatchRider.None)
                ||command.OverwatchRider!=OverwatchRider.None&&(command.Inventory!=null||command.Combat!=null||command.Advancement!=null||command.Ranged!=null))
                return new NativeCommandConstraintV1("UnexpectedOverwatchPayload", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1388);
            if((command.Kind==CommandKind.SuppressionFire)!=(command.SuppressionFire!=null)
                ||command.SuppressionFire!=null&&(command.Inventory!=null||command.Combat!=null||command.Advancement!=null||command.Ranged!=null
                    ||command.OverwatchRider!=OverwatchRider.None||command.DefensiveFormation!=null||command.Target!=""))return new NativeCommandConstraintV1("UnexpectedSuppressionFirePayload", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1391);
            if((command.Kind==CommandKind.ActivateDefensiveFormation)!=(command.DefensiveFormation!=null)
                ||command.DefensiveFormation!=null&&(command.Inventory!=null||command.Combat!=null||command.Advancement!=null||command.Ranged!=null
                    ||command.OverwatchRider!=OverwatchRider.None||command.SuppressionFire!=null||command.Target!=""||command.X!=0||command.Y!=0))
                return new NativeCommandConstraintV1("UnexpectedDefensiveFormationPayload", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1395);
            bool assignmentKind=command.Kind==CommandKind.AssignExpeditionWork;
            if(assignmentKind!=(command.ExpeditionAssignment!=null)
                ||command.ExpeditionAssignment!=null&&(command.Inventory!=null||command.Combat!=null||command.Advancement!=null||command.Ranged!=null
                    ||command.OverwatchRider!=OverwatchRider.None||command.SuppressionFire!=null||command.DefensiveFormation!=null
                    ||command.HarvestSelection!=null||command.MiningSelection!=null||command.ProspectingExposure!=null
                    ||command.Target!=""||command.X!=0||command.Y!=0)
                ||(command.Kind==CommandKind.CancelExpeditionWork||command.Kind==CommandKind.StartExpeditionWork)
                    &&(command.ExpeditionAssignment!=null||command.Inventory!=null||command.Combat!=null||command.Advancement!=null
                        ||command.Ranged!=null||command.OverwatchRider!=OverwatchRider.None||command.SuppressionFire!=null
                        ||command.DefensiveFormation!=null||command.Target==""||command.X!=0||command.Y!=0))
                return new NativeCommandConstraintV1("UnexpectedExpeditionAssignmentPayload", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1406);
            if(!string.IsNullOrEmpty(command.ExpeditionAssignment?.MiningSelection?.AssistantId))
                return new NativeCommandConstraintV1("MiningAssistantAssignmentUnsupported", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1408);
            if(command.ExpeditionAssignment?.MiningSelection!=null&&state.SchemaVersion<Snapshot.MiningExpeditionAssignmentSchema)
                return new NativeCommandConstraintV1("MiningAssignmentRequiresSchema47", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1410);
            if(command.Kind==CommandKind.RespondDefensiveFormation&&(command.Inventory!=null||command.Advancement!=null||command.Ranged!=null
                ||command.OverwatchRider!=OverwatchRider.None||command.SuppressionFire!=null||command.DefensiveFormation!=null))
                return new NativeCommandConstraintV1("UnexpectedDefensiveFormationResponsePayload", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1413);
            bool rangedKind=command.Kind==CommandKind.AttackRepeatingCrossbow||command.Kind==CommandKind.ReloadRepeatingCrossbow
                ||command.Kind==CommandKind.WarningShot||command.Kind==CommandKind.CoveringFire||command.Kind==CommandKind.SniperShot;
            if(rangedKind!=(command.Ranged!=null)||command.Ranged!=null&&(command.Inventory!=null||command.Combat!=null||command.Advancement!=null))return new NativeCommandConstraintV1("UnexpectedRangedPayload", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1416);
            if ((!authority.Controls(command.Actor) && !(command.Kind==CommandKind.AwardCharacterMilestone&&authority.CanModifyWorld)) || (command.Kind == CommandKind.AdvanceClock && !authority.CanAdvanceClock)
                || ((command.Kind == CommandKind.SetCropConditions || command.Kind == CommandKind.EnterInventoryCombat || command.Kind == CommandKind.BeginFixedEncounter || command.Kind == CommandKind.EndFixedEncounter || command.Kind == CommandKind.DispatchConditionEvent || command.Kind == CommandKind.DispatchCraftingMishap || command.Kind==CommandKind.AwardCharacterMilestone
                    ||command.Kind==CommandKind.DispatchFixturePeriodicRider||command.Kind==CommandKind.SetPeriodicRiderSuppression||command.Kind==CommandKind.SetPeriodicFamilyImmunity||command.Kind==CommandKind.ApplyFixtureMagicalHealing
                    ||command.Kind==CommandKind.RecordProspectingExposure
                    ||command.Kind==CommandKind.RecordHarvestPreservationExposure) && !authority.CanModifyWorld))
                return new NativeCommandConstraintV1("NotAuthorized", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1422);
            var engagement = state.Reengagement?.Definition;
            if (engagement != null && (engagement.IsApproachCommand(state, command)
                || (command.Kind == CommandKind.SuspendWorldStep || command.Kind == CommandKind.ResumeWorldStep)
                    && command.Actor == engagement.LeadId && state.Retreat.SuccessfulExit != null && state.Reengagement.Entry == null
                    && state.WorldTraversals.Any(engagement.IsApproach))
                && (authority.Principal != engagement.ControllerId || !authority.Controls(engagement.CompanionId)))
                return new NativeCommandConstraintV1("ReengagementControllerUnauthorized", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1429);
            string requestedMiningAssistant=command.MiningSelection?.AssistantId??"";
            if (state.Retreat != null && RetreatValidation.IsCommand(command.Kind)
                && (authority.Principal != state.Retreat.Definition.ControllerId
                    || !authority.Controls(state.Retreat.Definition.CompanionId))) return new NativeCommandConstraintV1("RetreatControllerUnauthorized", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1433);
            if (state.Reinforcement != null && authority.Principal != state.Reinforcement.Definition.ControllerId
                && (ReinforcementValidation.IsInstruction(command.Kind) || state.InventoryCombat
                    && (command.Kind == CommandKind.SuspendWorldStep || command.Kind == CommandKind.ResumeWorldStep)
                    && state.WorldTraversals.Any(edge => edge.ActorId == command.Actor && state.Reinforcement.OwnsApproach(edge))))
                return new NativeCommandConstraintV1("ReinforcementControllerUnauthorized", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1438);
            if(requestedMiningAssistant!=""&&!authority.Controls(requestedMiningAssistant))return new NativeCommandConstraintV1("NotAuthorized", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1439);
            if(command.Kind==CommandKind.ResumeMining) {
                var miningAttempt=state.MiningAttempts.FirstOrDefault(x=>x.Id==command.Target&&x.WorkerId==command.Actor);
                if(miningAttempt?.Status==MiningAttemptStatus.Paused&&miningAttempt.AssistantId!=""
                    &&!authority.Controls(miningAttempt.AssistantId))return new NativeCommandConstraintV1("NotAuthorized", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1443);
            }
            if(command.Kind==CommandKind.HandoverFishingTrapResponsibility&&!authority.ConsentsToHandover(command.Target))
                return new NativeCommandConstraintV1("RecipientNotWilling", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1446);
            if (policy is ICommandInventoryClaims claims) {
                try {
                    if (claims.RequiredInventoryOwners(claimsView ?? state.Copy(), command).Any(owner => !Validation.ValidId(owner) || !authority.MayUseInventory(owner))) return new NativeCommandConstraintV1("InventoryNotAuthorized", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1449);
                } catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is OverflowException) { return new NativeCommandConstraintV1("InvalidInventoryClaims", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1450); }
            }
            if (command.Kind == CommandKind.PortionInventory || command.Kind == CommandKind.HandleInventory || command.Kind == CommandKind.StartIntake) {
                var source = state.InventoryLots.FirstOrDefault(x => x.LotId == command.Target);
                if (source != null && !authority.MayUseInventory(source.OwnerId)) return new NativeCommandConstraintV1("InventoryNotAuthorized", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1454);
                if (command.Kind == CommandKind.StartIntake && source != null && state.Vessels.Length != 0) {
                    var lot = state.Work.Lots.First(x => x.Id == source.LotId);
                    var vessel = state.Vessels.FirstOrDefault(x => x.Id == lot.LocationId);
                    if (vessel != null && !authority.MayUseInventory(vessel.OwnerId)) return new NativeCommandConstraintV1("InventoryNotAuthorized", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1458);
                }
                if (command.Kind == CommandKind.HandleInventory && command.Inventory != null
                    && command.Inventory.Handling == HandlingKind.Handover && !authority.ConsentsToHandover(command.Inventory.Destination))
                    return new NativeCommandConstraintV1("RecipientNotWilling", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1462);
            }
            if(command.Kind==CommandKind.HandlePortableEquipment||command.Kind==CommandKind.EquipPortableItem||command.Kind==CommandKind.RemovePortableItem
                ||command.Kind==CommandKind.DoffPortableShield
                ||command.Kind==CommandKind.OpenPortableContainer||command.Kind==CommandKind.ClosePortableContainer) {
                var item=state.PortableEquipment.FirstOrDefault(x=>x.Id==command.Target);
                if(item!=null&&!authority.MayUseInventory(item.OwnerId))return new NativeCommandConstraintV1("InventoryNotAuthorized", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1468);
                if(SpellCastingProfile.AdmitsCompanionClub(state,command.Target)) {
                    var club=state.Clubs.SingleOrDefault(x=>x.Id==command.Target);
                    if(club!=null&&!authority.MayUseInventory(club.OwnerId))return new NativeCommandConstraintV1("InventoryNotAuthorized", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1471);
                }
                if(command.Kind==CommandKind.HandlePortableEquipment&&command.Inventory!=null&&command.Inventory.Handling==HandlingKind.Handover
                    &&!authority.ConsentsToHandover(command.Inventory.Destination))return new NativeCommandConstraintV1("RecipientNotWilling", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1474);
            }
            if (command.Kind == CommandKind.StartWaterFill || command.Kind == CommandKind.ResumeWaterFill) {
                var fill = command.Kind == CommandKind.ResumeWaterFill ? state.WaterFills.FirstOrDefault(x => x.Id == command.Target) : null;
                var source = state.InventoryLots.FirstOrDefault(x => x.LotId == (fill == null ? command.Target : fill.SourceLotId));
                var vessel = state.Vessels.FirstOrDefault(x => x.Id == (fill == null ? command.Inventory?.Destination : fill.DestinationId));
                var sourceLot = source == null ? null : state.Work.Lots.FirstOrDefault(x => x.Id == source.LotId);
                var sourceVessel = sourceLot == null ? null : state.Vessels.FirstOrDefault(x => x.Id == sourceLot.LocationId);
                if ((source != null && !authority.MayUseInventory(source.OwnerId)) || (vessel != null && !authority.MayUseInventory(vessel.OwnerId))
                    || (sourceVessel != null && !authority.MayUseInventory(sourceVessel.OwnerId)))
                    return new NativeCommandConstraintV1("InventoryNotAuthorized", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1484);
            }
            if (command.Kind == CommandKind.HandleVessel) {
                var vessel = state.Vessels.FirstOrDefault(v => v.Id == command.Target);
                if (vessel != null && (!authority.MayUseInventory(vessel.OwnerId) || state.VesselContents.Where(x => x.VesselId == vessel.Id)
                    .Any(x => state.Work.Lots.First(l => l.Id == x.LotId).Amount != default
                        && !authority.MayUseInventory(state.InventoryLots.First(l => l.LotId == x.LotId).OwnerId)))) return new NativeCommandConstraintV1("InventoryNotAuthorized", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1490);
                if (command.Inventory != null && command.Inventory.Handling == HandlingKind.Handover
                    && !authority.ConsentsToHandover(command.Inventory.Destination)) return new NativeCommandConstraintV1("RecipientNotWilling", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1492);
            }
            // The admitted copying command uses its actor-owned writing allotment. Resume also
            // rechecks that owner's current grant before duplicate handling or deferred spending.
            if (command.Kind == CommandKind.StartFormulaCopy && !authority.MayUseInventory(command.Actor)) return new NativeCommandConstraintV1("InventoryNotAuthorized", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1496);
            if (command.Kind == CommandKind.StartCraftRemedy) {
                var incident = state.CraftingIncidents.FirstOrDefault(x => x.Id == command.Target && x.Result == 2);
                var tool = incident == null ? null : state.Structures.FirstOrDefault(x => x.Id == incident.ToolId);
                if (tool != null && !authority.MayUseInventory(tool.OwnerId)) return new NativeCommandConstraintV1("InventoryNotAuthorized", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1500);
            }
            if (command.Kind == CommandKind.ResumeFormulaWork) {
                var job = state.FormulaWork.FirstOrDefault(x => x.Id == command.Target && x.Kind == FormulaWorkKind.Copy);
                if (job != null && !authority.MayUseInventory(job.WorkerId)) return new NativeCommandConstraintV1("InventoryNotAuthorized", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1504);
            }
            if(CampfireMeleeProfile.IsSelected(state)) {
                string physicalId=command.Kind==CommandKind.HandleMeleeWeapon||command.Kind==CommandKind.ReleaseMeleeGrip?command.Target
                    :command.Kind==CommandKind.AttackMeleeWeapon||command.Kind==CommandKind.RespondOpportunityAttack&&command.Combat?.Choice==true?command.Combat.WeaponId:null;
                if(command.Kind==CommandKind.AttackCreatureFeature||command.Kind==CommandKind.RespondOpportunityAttack&&command.Combat?.Choice==true)
                    physicalId=CampfireMeleeProfile.HeavyBlowWeaponId(state,command.Actor,command.Combat?.FeatureId)??physicalId;
                var physical=state.PortableEquipment.FirstOrDefault(x=>x.Id==physicalId);
                if(physical!=null&&!authority.MayUseInventory(physical.OwnerId))return new NativeCommandConstraintV1("InventoryNotAuthorized", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1507);
            }
            if(command.Kind==CommandKind.AttackClub||command.Kind==CommandKind.RespondOpportunityAttack&&command.Combat.Choice) {
                var club=state.Clubs.FirstOrDefault(w=>w.Id==command.Combat.WeaponId);
                if(club!=null&&!authority.MayUseInventory(club.OwnerId))return new NativeCommandConstraintV1("InventoryNotAuthorized", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1508);
            }
            if(command.Kind==CommandKind.Ready) {
                var club=state.Clubs.FirstOrDefault(w=>w.Id==command.Combat.WeaponId);
                if(club!=null&&!authority.MayUseInventory(club.OwnerId))return new NativeCommandConstraintV1("InventoryNotAuthorized", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1512);
            }
            if(command.Kind==CommandKind.RespondReady&&command.Combat.Choice) {
                var occurrence=state.ReadyOccurrences.FirstOrDefault(x=>x.Id==command.Target&&x.Pending);
                var ready=occurrence==null?null:state.ReadyActions.FirstOrDefault(x=>x.Id==occurrence.ReadyActionId);
                var club=ready==null?null:state.Clubs.FirstOrDefault(w=>w.Id==ready.WeaponId);
                if(club!=null&&!authority.MayUseInventory(club.OwnerId))return new NativeCommandConstraintV1("InventoryNotAuthorized", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1518);
            }
            return null;
        }
        private bool AcceptedClockAwaitingChoice(CommandReceipt receipt)
            => AcceptedClockAwaitingChoiceV1(state,receipt);
        internal static bool AcceptedClockAwaitingChoiceV1(Snapshot observed,CommandReceipt receipt)
            => receipt != null && (observed.ManufacturingAdvance != null
                    && observed.ManufacturingAdvance.CommandId == receipt.Id
                    && observed.ManufacturingAdvance.CommandRevision == receipt.Revision
                || observed.ExpeditionStrainRecoveryOffers.Any(x => x.Pending
                    && x.InitiatingCommandId == receipt.Id && x.Revision == receipt.Revision));
        private CommandResult AcceptedResult(CommandReceipt receipt, Outcome outcome)
        {
            bool duplicate = outcome == Outcome.Duplicate;
            var contact = state.Reengagement?.Contacts.SingleOrDefault(x => x.ArrivalRevision == receipt.Revision && x.ArrivalCommandId == receipt.Id);
            if (contact != null)
                return contact.Entered
                    ? new CommandResult(outcome, duplicate ? "AlreadyCommittedAtTacticalDecision" : "CommittedAtTacticalDecision",
                        receipt.Revision, tacticalDecisionAt: contact.At)
                    : new CommandResult(outcome, contact.Failure, receipt.Revision, reachedClock: contact.At);
            var entry = state.LaterEncounter?.Entry;
            if (entry != null && entry.ArrivalRevision == receipt.Revision && entry.ArrivalCommandId == receipt.Id)
                return new CommandResult(outcome, duplicate ? "AlreadyCommittedAtTacticalDecision" : "CommittedAtTacticalDecision",
                    receipt.Revision, tacticalDecisionAt: entry.Epoch.Origin);
            var interruption = state.LaterEncounter?.Interruptions.SingleOrDefault(x => x.Revision == receipt.Revision);
            if (interruption != null && interruption.CommandId == receipt.Id)
                return new CommandResult(outcome, interruption.Reason, receipt.Revision, reachedClock: interruption.At);
            var searchEnd = state.ExplorationSearch?.Attempts.Select(x => x.End)
                .SingleOrDefault(x => x != null && x.Revision == receipt.Revision && x.CommandId == receipt.Id);
            var hideEnd = state.ExplorationHide?.Attempts.Select(x => x.End)
                .SingleOrDefault(x => x != null && x.Revision == receipt.Revision && x.CommandId == receipt.Id);
            if (searchEnd != null || hideEnd != null)
                return new CommandResult(outcome, duplicate ? "AlreadyCommitted" : "Committed", receipt.Revision,
                    reachedClock: searchEnd?.At ?? hideEnd.At);
            bool suspended = AcceptedClockAwaitingChoice(receipt);
            string code = duplicate ? (suspended ? "AlreadyAcceptedSuspended" : "AlreadyCommitted")
                : (suspended ? "AcceptedSuspended" : "Committed");
            return new CommandResult(outcome, code, receipt.Revision, suspended);
        }

        private string PreflightCommand(Authority authority, Command command, out CommandReceipt previous)
        {
            previous = null;
            return (AssessCommandAndAuthorityV1(authority, command)
                ?? AssessCommandAfterAuthorityV1(authority, command, out previous))?.NativeCode;
        }

        private NativeCommandConstraintV1 AssessCommandAfterAuthorityV1(Authority authority, Command command, out CommandReceipt previous)
        {
            previous = null;
            // Keep the first exact match after the authority check. Menu
            // discovery runs this scan for every candidate against the same array.
            var rows = state.Receipts ?? throw new ArgumentNullException("source");
            for (int i = 0; i < rows.Length; i++) {
                var row = rows[i];
                if (row.Principal == authority.Principal && row.Id == command.Id) {
                    previous = row;
                    break;
                }
            }
            if (previous != null) return previous.Fingerprint == command.Fingerprint ? null : new NativeCommandConstraintV1("CommandIdConflict", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1563);
            if (command.ExpectedRevision != state.Revision) return new NativeCommandConstraintV1("StaleRevision", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1564);
            if (!state.Actors.Any(a => a.Id == command.Actor)) return new NativeCommandConstraintV1("UnknownActor", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1565);
            var capacity = CombatHistoryCapacity.For(state);
            int limit = state.SchemaVersion < Snapshot.InventorySchema ? Validation.MaxReceipts
                : capacity.ReceiptLimit(state, command.Kind);
            if (state.Revision == long.MaxValue || state.Receipts.Length >= limit)
                return new NativeCommandConstraintV1("SessionCapacityReached", "engine/com.decennium.foundation/Runtime/Core/Simulation.cs", 1567);
            return null;
        }

        public CommandAdmission AssessCommandAdmission(Authority authority, Command command)
        {
            RequireOwnerEntryV1();
            if (!(policy is ICommandAdmissionPolicy admission) || command == null || !admission.SupportsAdmission(command.Kind))
                return new CommandAdmission(CommandAdmissionStatus.Rejected, "UnsupportedOperation");
            CommandReceipt previous=null;
            var preflight=AssessCommandAndAuthorityV1(authority,command)??AssessCommandAfterAuthorityV1(authority,command,out previous);
            if(preflight!=null)return new CommandAdmission(CommandAdmissionStatus.Rejected,preflight.NativeCode,preflight,
                NativeAssessmentEnforcementStageV1.CorePreflight,command);
            if (previous != null) return new CommandAdmission(CommandAdmissionStatus.AlreadyCommitted, "AlreadyCommitted");
            NativeResolutionFailureV1 failure;
            try { failure = admission is ICommandAdmissionFactsPolicyV1 detailed
                ?detailed.AssessAdmissionFailureV1(state.Copy(),command):admission.AssessAdmission(state.Copy(), command); }
            catch (Exception ex) when (ex is ArgumentException || ex is OverflowException || ex is InvalidOperationException)
            { return new CommandAdmission(CommandAdmissionStatus.Rejected, "PolicyFailure",
                new NativeCommandConstraintV1("PolicyFailure","engine/com.decennium.foundation/Runtime/Core/Simulation.cs",1580),
                NativeAssessmentEnforcementStageV1.NativeEligibility,command); }
            return failure == null ? new CommandAdmission(CommandAdmissionStatus.Admitted, "Available")
                : new CommandAdmission(CommandAdmissionStatus.RuleDenied,failure.Code,failure.Constraint,failure.Stage,failure.EffectiveCommand??command);
        }

        public CommandResult Execute(Authority authority, Command command)
        {
            RequireOwnerEntryV1();
            NativeReadInspectionV1.RequireExecution(NativeReadOperationV1.Resolver);
            CommandReceipt previous = null;
            var preflightFailure = AssessCommandAndAuthorityV1(authority, command)
                ?? AssessCommandAfterAuthorityV1(authority, command, out previous);
            if (preflightFailure != null) return new CommandResult(Outcome.Rejected,preflightFailure.NativeCode,state.Revision,
                failureConstraint:preflightFailure,failureStage:NativeAssessmentEnforcementStageV1.CorePreflight);
            if (previous != null) return AcceptedResult(previous, Outcome.Duplicate);
            Snapshot candidate = state.Copy();
            NativeResolutionFailureV1 failure;
            NativeExecutionEvidenceV1 executionEvidence;
            try {
                using var capture = NativeExecutionCaptureV1.Enter(candidate,command,authority.Principal);
                if(checkpoint is IVerifiedCommandResolution resolution && resolution.Resolves(command))
                    failure=checkpoint is IVerifiedCommandResolutionFactsV1 detailedCheckpoint
                        ?detailedCheckpoint.ResolveNextFailureV1(verificationOrigin,state.Copy(),candidate,command)
                        :resolution.ResolveNext(verificationOrigin,state.Copy(),candidate,command);
                else failure=policy is ICommandResolutionFactsPolicyV1 detailed
                    ?detailed.ResolveFailureV1(candidate,command):policy.Resolve(candidate,command);
                executionEvidence = capture.Freeze();
            }
            catch (Exception ex) when (ex is ArgumentException || ex is OverflowException || ex is InvalidOperationException)
            { return RejectOriginV1("PolicyFailure",1598,null,command); }
            if (failure != null) return new CommandResult(Outcome.Rejected,failure.Code,state.Revision,
                failureConstraint:failure.Constraint,failureStage:failure.Stage,failureCommand:failure.EffectiveCommand??command);
            if (candidate.SchemaVersion != state.SchemaVersion) return RejectOriginV1("SchemaChangeForbidden",1600,NativeAssessmentEnforcementStageV1.CommitValidation,command);
            // Policy cannot rewrite command history, revision, identity or content scope.
            candidate.Revision = state.Revision + 1;
            var submittedReceipt = new CommandReceipt {
                Principal = authority.Principal, Id = command.Id, Fingerprint = command.Fingerprint, Revision = candidate.Revision
            };
            candidate.Receipts = CommandReceipt.CopyRows(state.Receipts, submittedReceipt);
            if (candidate.Clock < state.Clock || candidate.RuleClock < state.RuleClock) return RejectOriginV1("ClockReversal",1607,NativeAssessmentEnforcementStageV1.CommitValidation,command);
            IVerifiedCommandCheckpoint nextCheckpoint = null;
            try {
                if (verificationOrigin == null) {
                    ValidateCandidate(candidate);
                } else {
                    ValidateCandidateShape(candidate);
                    if (checkpoint == null || checkpoint.VerifyNext(verificationOrigin, state.Copy(), candidate.Copy(),
                        submittedReceipt.Copy(), out nextCheckpoint) != null || nextCheckpoint == null)
                        return RejectOriginV1("InvalidResult",1616,NativeAssessmentEnforcementStageV1.CommitValidation,command);
                }
            }
            catch (ArgumentException) { return RejectOriginV1("InvalidResult",1619,NativeAssessmentEnforcementStageV1.CommitValidation,command); }
            var committed = candidate.Copy();
            var acceptedReceipt = committed.Receipts.Single(r => r.Principal == authority.Principal && r.Id == command.Id);
            var nextReadState = PrepareReadStateV1(committed);
            state = committed;
            checkpoint = nextCheckpoint;
            readStateV1 = nextReadState;
            readStateOwnerV1.Current = nextReadState.Stamp;
            return AcceptedResult(acceptedReceipt, Outcome.Committed).WithExecutionEvidenceV1(executionEvidence);
        }
        public CommandQueryResult QueryCommand(Authority authority, Command command)
        {
            RequireOwnerEntryV1();
            long observedRevision=state.Revision;
            var queryPolicy=policy as ICommandQueryPolicy;
            if(queryPolicy==null||command==null||!Enum.IsDefined(typeof(CommandKind),command.Kind)||!queryPolicy.SupportsCommand(command.Kind))
                return new CommandQueryResult(false,false,"UnsupportedOperation",observedRevision);
            string failure = PreflightCommand(authority, command, out var previous);
            if (failure != null) return new CommandQueryResult(true, false, failure, observedRevision);
            if (previous != null) return new CommandQueryResult(true, false, "AlreadyCommitted", observedRevision);
            CommandQueryResult result;
            try { result=queryPolicy.QueryCommand(state.Copy(),authority,command); }
            catch(Exception ex) when(ex is ArgumentException||ex is OverflowException||ex is InvalidOperationException)
            { return new CommandQueryResult(true,false,"PolicyFailure",observedRevision); }
            if(result==null)return new CommandQueryResult(true,false,"PolicyFailure",observedRevision);
            if(!result.Supported)return new CommandQueryResult(false,false,"UnsupportedOperation",observedRevision);
            return new CommandQueryResult(true,result.Admissible,result.Code,observedRevision,result.Costs,result.RequiredChoices,
                result.HavenSaleOffer,result.HavenMealOffer,result.ExpeditionBillDraft,result.NextCharterPlanAssessment,result.NextCharterAgreementAssessment,result.CharterAttemptAssessment);
        }
        public IReadOnlyList<CommandOption> DiscoverCommands(Authority authority, string actor)
        {
            RequireOwnerEntryV1();
            var queryPolicy=policy as ICommandQueryPolicy;
            if(queryPolicy==null||authority==null||!Validation.ValidId(actor)||!authority.Controls(actor))
                return Array.AsReadOnly(Array.Empty<CommandOption>());
            var candidates=queryPolicy.DiscoverCommands(state.Copy(),authority,actor)?.ToArray()??Array.Empty<Command>();
            var options=new List<CommandOption>();
            var ids=new HashSet<string>(StringComparer.Ordinal);
            foreach(var command in candidates) {
                if(command==null||command.Actor!=actor||!queryPolicy.SupportsCommand(command.Kind))continue;
                if(!ids.Add(command.Id))throw new InvalidOperationException("Command discovery produced duplicate option identities.");
                var result=QueryCommand(authority,command);
                if(result.Supported)options.Add(new CommandOption(command,result));
            }
            return Array.AsReadOnly(options.ToArray());
        }
        private CommandResult RejectOriginV1(string code,int baselineLine,NativeAssessmentEnforcementStageV1? stage,Command command)
            =>new CommandResult(Outcome.Rejected,code,state.Revision,
                failureConstraint:new NativeCommandConstraintV1(code,"engine/com.decennium.foundation/Runtime/Core/Simulation.cs",baselineLine),
                failureStage:stage,failureCommand:command);
        private CommandResult Reject(string reason) => new CommandResult(Outcome.Rejected, reason, state.Revision);
    }

    public static class RandomV1
    {
        public const string Algorithm = "xorshift32-v1";
        public static uint Next(ref uint state)
        {
            NativeReadInspectionV1.RequireExecution(NativeReadOperationV1.RandomDraw);
            if (state == 0) throw new ArgumentException("RNG state cannot be zero.");
            unchecked { state ^= state << 13; state ^= state >> 17; state ^= state << 5; }
            return state;
        }
    }
}
