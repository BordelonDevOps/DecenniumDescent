#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public enum ExpeditionValueKindV1 { Boolean, Integer, Quantity, Time, Identity, Code, GridCell }
    public enum ExpeditionCardinalityV1 { Scalar, List }
    public enum ExpeditionIdentityRoleV1 { PublicSourceRevision, PublicProcedureSha256 }
    public enum ExpeditionIntegerWidthV1 { Int32=32, Int64=64 }
    public enum ExpeditionTemporalMeaningV1
    { OriginalCommit, ResolvingCommit, AttemptInterval, CurrentObservation, CurrentContinuation }
    public enum ExpeditionQuantityDimensionV1
    { CopperValue, CommandScalar, ItemCount, MassPounds, PrintedLoad, DistanceFeet, GridCoordinate }
    public enum PublicClockContactV1 { Entered, Stopped }

    /// <summary>Closed scalar representation. Only the selected member is populated.
    /// Native rationals remain exact; a Quantity has one unit or technical dimension.
    /// Construction is internal to source-bound, authorized projection code.</summary>
    public sealed class ExpeditionValueV1
    {
        public ExpeditionValueKindV1 Kind { get; }
        public bool? Boolean { get; }
        public long? Integer { get; }
        public ExpeditionIntegerWidthV1? IntegerWidth { get; }
        public RuleQuantity? Quantity { get; }
        public string UnitId { get; }
        public ExpeditionQuantityDimensionV1? Dimension { get; }
        public RuleTime? Time { get; }
        public string Identity { get; }
        public string CodeFamily { get; }
        public string Code { get; }
        public CombatCell? GridCell { get; }

        private ExpeditionValueV1(ExpeditionValueKindV1 kind, bool? boolean = null, long? integer = null,
            RuleQuantity? quantity = null, string unit = null, ExpeditionQuantityDimensionV1? dimension = null,
            RuleTime? time = null, string identity = null, string family = null, string code = null,
            CombatCell? cell = null, ExpeditionIntegerWidthV1? integerWidth = null)
        {
            Kind=kind; Boolean=boolean; Integer=integer; IntegerWidth=integerWidth; Quantity=quantity; UnitId=unit; Dimension=dimension;
            Time=time; Identity=identity; CodeFamily=family; Code=code; GridCell=cell;
        }
        internal static bool ValidPublicSourceIdentityV1(string value,ExpeditionIdentityRoleV1 role)
            =>value!=null&&value.Length==(role==ExpeditionIdentityRoleV1.PublicSourceRevision?40:64)
                &&value.All(c=>c>='0'&&c<='9'||c>='a'&&c<='f'||c>='A'&&c<='F');
        internal static ExpeditionValueV1 OfPublicSourceIdentityV1(string value,ExpeditionIdentityRoleV1 role)
        {
            if(!ValidPublicSourceIdentityV1(value,role))throw new ArgumentException("Invalid source-qualified identity.");
            return OfIdentity(value);
        }
        internal static ExpeditionValueV1 OfConsecrationEnd(ConsecrationEnd value)
        {
            if(!Enum.IsDefined(typeof(ConsecrationEnd),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(ConsecrationEnd),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfRadianceCurePreference(RadianceCurePreference value)
        {
            if(!Enum.IsDefined(typeof(RadianceCurePreference),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(RadianceCurePreference),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfSpellExpiryKind(SpellExpiryKind value)
        {
            if(!Enum.IsDefined(typeof(SpellExpiryKind),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(SpellExpiryKind),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfCastingActivityKind(CastingActivityKind value)
        {
            if(!Enum.IsDefined(typeof(CastingActivityKind),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(CastingActivityKind),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfSpellEffectEndReason(SpellEffectEndReason value)
        {
            if(!Enum.IsDefined(typeof(SpellEffectEndReason),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(SpellEffectEndReason),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfMagicalSettlementReason(MagicalSettlementReason value)
        {
            if(!Enum.IsDefined(typeof(MagicalSettlementReason),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(MagicalSettlementReason),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfGroundSettlementStatus(bool settled)
            =>new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:"GroundSettlementStatus",code:settled?"Settled":"PendingAsObserved");
        internal static ExpeditionValueV1 OfPublicClassV1(string value)
        {
            if(value!="Cleric")throw new ArgumentException("Unknown selected class code.");
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:"public-class",code:value);
        }
        internal static ExpeditionValueV1 OfPublicSchoolV1(string value)
        {
            if(value!="Abjuration"&&value!="Universal"&&value!="Necromancy"&&value!="Divination")throw new ArgumentException("Unknown selected school code.");
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:"public-school",code:value);
        }
        internal static ExpeditionValueV1 OfSpellAcquisitionOrigin(SpellAcquisitionOrigin value)
        {
            if(!Enum.IsDefined(typeof(SpellAcquisitionOrigin),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(SpellAcquisitionOrigin),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfCharacterFeatureGrantOrigin(CharacterFeatureGrantOrigin value)
        {
            if(!Enum.IsDefined(typeof(CharacterFeatureGrantOrigin),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(CharacterFeatureGrantOrigin),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfHitPointGainMethod(HitPointGainMethod value)
        {
            if(!Enum.IsDefined(typeof(HitPointGainMethod),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(HitPointGainMethod),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfExpeditionCloseMetric(ExpeditionCloseMetric value)
        {
            if(!Enum.IsDefined(typeof(ExpeditionCloseMetric),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(ExpeditionCloseMetric),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfExpeditionCloseField(ExpeditionCloseField value)
        {
            if(!Enum.IsDefined(typeof(ExpeditionCloseField),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(ExpeditionCloseField),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfExpeditionCloseKnowledge(ExpeditionCloseKnowledge value)
        {
            if(!Enum.IsDefined(typeof(ExpeditionCloseKnowledge),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(ExpeditionCloseKnowledge),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfCapturedConditionKindV1(string value)
        {
            if(!Enum.TryParse(value,out ConditionKind kind)||!Enum.IsDefined(typeof(ConditionKind),kind)||kind.ToString()!=value)
                throw new ArgumentException("Captured condition has no registered V1 code.",nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(ConditionKind),code:value);
        }
        internal static ExpeditionValueV1 OfFormulaWorkStatus(FormulaWorkStatus value)
        {
            if(!Enum.IsDefined(typeof(FormulaWorkStatus),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(FormulaWorkStatus),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfManufacturingStatus(ManufacturingStatus value)
        {
            if(!Enum.IsDefined(typeof(ManufacturingStatus),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(ManufacturingStatus),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfCraftQuality(CraftQuality value)
        {
            if(!Enum.IsDefined(typeof(CraftQuality),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(CraftQuality),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfCraftQualityChoice(CraftQualityChoice value)
        {
            if(!Enum.IsDefined(typeof(CraftQualityChoice),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(CraftQualityChoice),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfConnectedSpecimenDisposition(ConnectedSpecimenDisposition value)
        {
            if(!Enum.IsDefined(typeof(ConnectedSpecimenDisposition),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(ConnectedSpecimenDisposition),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfMiningAbilityChoice(MiningAbilityChoice value)
        {
            if(!Enum.IsDefined(typeof(MiningAbilityChoice),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(MiningAbilityChoice),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfMiningAttemptStatus(MiningAttemptStatus value)
        {
            if(!Enum.IsDefined(typeof(MiningAttemptStatus),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(MiningAttemptStatus),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfMiningWorkStage(MiningWorkStage value)
        {
            if(!Enum.IsDefined(typeof(MiningWorkStage),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(MiningWorkStage),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfMiningUnitStatus(MiningUnitStatus value)
        {
            if(!Enum.IsDefined(typeof(MiningUnitStatus),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(MiningUnitStatus),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfMiningCheckDegree(MiningCheckDegree value)
        {
            if(!Enum.IsDefined(typeof(MiningCheckDegree),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(MiningCheckDegree),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfWaterFillStatus(WaterFillStatus value)
        {
            if(!Enum.IsDefined(typeof(WaterFillStatus),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(WaterFillStatus),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfReservationStatus(ReservationStatus value)
        {
            if(!Enum.IsDefined(typeof(ReservationStatus),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(ReservationStatus),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfHavenAppraisalStatus(HavenAppraisalStatus value)
        {
            if(!Enum.IsDefined(typeof(HavenAppraisalStatus),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(HavenAppraisalStatus),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfHavenSaleStatus(HavenSaleStatus value)
        {
            if(!Enum.IsDefined(typeof(HavenSaleStatus),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(HavenSaleStatus),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfExpeditionBillStatus(ExpeditionBillStatus value)
        {
            if(!Enum.IsDefined(typeof(ExpeditionBillStatus),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(ExpeditionBillStatus),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfUnrepresentedProfitV1()
            =>new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:"RepresentationKnowledge",code:"Unrepresented");
        internal static ExpeditionValueV1 OfNextCharterPlanStatus(NextCharterPlanStatus value)
        {
            if(!Enum.IsDefined(typeof(NextCharterPlanStatus),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(NextCharterPlanStatus),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfNextCharterAgreementStatus(NextCharterAgreementStatus value)
        {
            if(!Enum.IsDefined(typeof(NextCharterAgreementStatus),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(NextCharterAgreementStatus),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfCharterAttemptOutcome(CharterAttemptOutcome value)
        {
            if(!Enum.IsDefined(typeof(CharterAttemptOutcome),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(CharterAttemptOutcome),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfCharterAttemptEventKind(CharterAttemptEventKind value)
        {
            if(!Enum.IsDefined(typeof(CharterAttemptEventKind),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(CharterAttemptEventKind),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfRepresentationKnowledgeV1(bool represented)
            =>new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:"RepresentationKnowledge",code:represented?"Known":"Unrepresented");
        internal static ExpeditionValueV1 OfNullableBooleanStateV1(bool? value)
            =>new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:"NullableBooleanState",code:!value.HasValue?"Unrepresented":value.Value?"True":"False");
        internal static ExpeditionValueV1 OfCharterApproachMethodV1(string value)
        {
            if(value!=CharterApproachObservation.DirectVisibleSurface)throw new ArgumentException("Unregistered charter observation method.");
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:"CharterApproachMethod",code:value);
        }
        internal static ExpeditionValueV1 OfBoolean(bool value) => new ExpeditionValueV1(ExpeditionValueKindV1.Boolean,boolean:value);
        internal static ExpeditionValueV1 OfInteger(int value) => new ExpeditionValueV1(ExpeditionValueKindV1.Integer,integer:value,integerWidth:ExpeditionIntegerWidthV1.Int32);
        internal static ExpeditionValueV1 OfInteger(long value) => new ExpeditionValueV1(ExpeditionValueKindV1.Integer,integer:value,integerWidth:ExpeditionIntegerWidthV1.Int64);
        internal static ExpeditionValueV1 OfTime(RuleTime value) => new ExpeditionValueV1(ExpeditionValueKindV1.Time,time:value);
        internal static ExpeditionValueV1 OfCommandKindV1(CommandKind value)
        {
            if(!Enum.IsDefined(typeof(CommandKind),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(CommandKind),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfParameterIdentityV1(string value)
        {
            if(value==null)throw new ArgumentNullException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Identity,identity:value);
        }
        internal static ExpeditionValueV1 OfIdentity(string value)
        {
            if(string.IsNullOrEmpty(value))throw new ArgumentException("A projected identity cannot be empty.");
            return new ExpeditionValueV1(ExpeditionValueKindV1.Identity,identity:value);
        }
        internal static ExpeditionValueV1 OfQuantity(RuleQuantity value,string unit)
        {
            if(string.IsNullOrEmpty(unit))throw new ArgumentException("A native quantity needs its authorized unit.");
            return new ExpeditionValueV1(ExpeditionValueKindV1.Quantity,quantity:value,unit:unit);
        }
        internal static ExpeditionValueV1 OfQuantity(RuleQuantity value,ExpeditionQuantityDimensionV1 dimension)
        {
            if(!Enum.IsDefined(typeof(ExpeditionQuantityDimensionV1),dimension))throw new ArgumentOutOfRangeException(nameof(dimension));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Quantity,quantity:value,dimension:dimension);
        }
        internal static ExpeditionValueV1 OfGridCell(CombatCell value) => new ExpeditionValueV1(ExpeditionValueKindV1.GridCell,cell:value);
        internal static ExpeditionValueV1 OfStance(CombatStance value)
        {
            if(!Enum.IsDefined(typeof(CombatStance),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:typeof(CombatStance).FullName,code:value.ToString());
        }
        internal static ExpeditionValueV1 OfDecision(ExpeditionDecisionKind value)
        {
            if(!Enum.IsDefined(typeof(ExpeditionDecisionKind),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:typeof(ExpeditionDecisionKind).FullName,code:value.ToString());
        }
        internal static ExpeditionValueV1 OfCondition(ConditionClause value)
        {
            if(!Enum.IsDefined(typeof(ConditionClause),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:"ConditionClause",code:value.ToString());
        }
        internal static ExpeditionValueV1 OfLifeEvent(LifeEventKind value)
        {
            if(!Enum.IsDefined(typeof(LifeEventKind),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:"Decennium.Foundation.LifeEventKind",code:value.ToString());
        }
        internal static ExpeditionValueV1 OfSealLedger(SealActionLedger value)
        {
            if(!Enum.IsDefined(typeof(SealActionLedger),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:"Decennium.Foundation.SealActionLedger",code:value.ToString());
        }
        internal static ExpeditionValueV1 OfActivityAction(WorldActionCommitment value)
        {
            if(!Enum.IsDefined(typeof(WorldActionCommitment),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:"Decennium.Foundation.WorldActionCommitment",code:value.ToString());
        }
        internal static ExpeditionValueV1 OfKnockoutInstruction(AttackKnockoutMode value)
        {
            if(!Enum.IsDefined(typeof(AttackKnockoutMode),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:typeof(AttackKnockoutMode).FullName,code:value.ToString());
        }
        internal static ExpeditionValueV1 OfPressInstruction(PressHitInstruction value)
        {
            if(!Enum.IsDefined(typeof(PressHitInstruction),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:typeof(PressHitInstruction).FullName,code:value.ToString());
        }
        internal static ExpeditionValueV1 OfOverwatchRiderV1(OverwatchRider value)
        {
            if(!Enum.IsDefined(typeof(OverwatchRider),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:typeof(OverwatchRider).FullName,code:value.ToString());
        }
        internal static ExpeditionValueV1 OfSanctuaryResponseKindV1(SanctuaryResponseKind value)
        {
            if(!Enum.IsDefined(typeof(SanctuaryResponseKind),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:typeof(SanctuaryResponseKind).FullName,code:value.ToString());
        }
        internal static ExpeditionValueV1 OfSanctuarySource(SanctuaryAttackSource value)
        {
            if(!Enum.IsDefined(typeof(SanctuaryAttackSource),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:typeof(SanctuaryAttackSource).FullName,code:value.ToString());
        }
        internal static ExpeditionValueV1 OfSanctuaryStatus(SanctuaryAdmissionStatus value)
        {
            if(!Enum.IsDefined(typeof(SanctuaryAdmissionStatus),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:typeof(SanctuaryAdmissionStatus).FullName,code:value.ToString());
        }
        internal static ExpeditionValueV1 OfExplorationHideStatus(ExplorationHideStatus value)
        {
            if(!Enum.IsDefined(typeof(ExplorationHideStatus),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:typeof(ExplorationHideStatus).FullName,code:value.ToString());
        }
        internal static ExpeditionValueV1 OfExplorationSearchStatus(ExplorationSearchViewStatus value)
        {
            if(!Enum.IsDefined(typeof(ExplorationSearchViewStatus),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:typeof(ExplorationSearchViewStatus).FullName,code:value.ToString());
        }
        internal static ExpeditionValueV1 OfObservationKind(ObservationActionKind value)
        {
            if(!Enum.IsDefined(typeof(ObservationActionKind),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:typeof(ObservationActionKind).FullName,code:value.ToString());
        }
        internal static ExpeditionValueV1 OfObservationEvidence(ObservationEvidenceKind value)
        {
            if(!Enum.IsDefined(typeof(ObservationEvidenceKind),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:typeof(ObservationEvidenceKind).FullName,code:value.ToString());
        }
        internal static ExpeditionValueV1 OfSupplyCacheUnlockMethod(SupplyCacheUnlockMethod value)
        {
            if(!Enum.IsDefined(typeof(SupplyCacheUnlockMethod),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(SupplyCacheUnlockMethod),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfSupplyCacheAttemptStatus(SupplyCacheAttemptStatus value)
        {
            if(!Enum.IsDefined(typeof(SupplyCacheAttemptStatus),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(SupplyCacheAttemptStatus),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfFishingTrapAttemptStatus(FishingTrapAttemptStatus value)
        {
            if(!Enum.IsDefined(typeof(FishingTrapAttemptStatus),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(FishingTrapAttemptStatus),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfFishingTrapRetrievalStatus(FishingTrapRetrievalStatus value)
        {
            if(!Enum.IsDefined(typeof(FishingTrapRetrievalStatus),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(FishingTrapRetrievalStatus),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfFishingTrapPhysicalStatus(FishingTrapPhysicalStatus value)
        {
            if(!Enum.IsDefined(typeof(FishingTrapPhysicalStatus),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(FishingTrapPhysicalStatus),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfFishingTrapCheckOutcome(FishingTrapCheckOutcome value)
        {
            if(!Enum.IsDefined(typeof(FishingTrapCheckOutcome),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(FishingTrapCheckOutcome),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfInventoryAccess(InventoryAccess value)
        {
            if(!Enum.IsDefined(typeof(InventoryAccess),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(InventoryAccess),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfHandlingKind(HandlingKind value)
        {
            if(!Enum.IsDefined(typeof(HandlingKind),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(HandlingKind),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfIntakeStatus(IntakeStatus value)
        {
            if(!Enum.IsDefined(typeof(IntakeStatus),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(IntakeStatus),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfHarvestPreservationTreatmentStatus(HarvestPreservationTreatmentStatus value)
        {
            if(!Enum.IsDefined(typeof(HarvestPreservationTreatmentStatus),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(HarvestPreservationTreatmentStatus),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfHarvestPreservationTreatmentDegree(HarvestPreservationTreatmentDegree value)
        {
            if(!Enum.IsDefined(typeof(HarvestPreservationTreatmentDegree),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(HarvestPreservationTreatmentDegree),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfHarvestPreservationEvidenceKind(HarvestPreservationEvidenceKind value)
        {
            if(!Enum.IsDefined(typeof(HarvestPreservationEvidenceKind),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(HarvestPreservationEvidenceKind),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfPortableOperation(PortableOperation value)
        {
            if(!Enum.IsDefined(typeof(PortableOperation),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(PortableOperation),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfPortablePlacement(PortablePlacement value)
        {
            if(!Enum.IsDefined(typeof(PortablePlacement),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(PortablePlacement),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfPortablePublicPlacement(string value)
        {
            if(value!="Carried"&&value!="Worn"&&value!="Contained"&&value!="Attached"&&value!="Ground"
                &&value!="Held"&&value!="Ready"&&value!="Stowed"&&value!="Dose")throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:"PortablePublicPlacement",code:value);
        }
        internal static ExpeditionValueV1 OfWoundTreatmentOutcome(WoundTreatmentOutcome value)
        {
            if(!Enum.IsDefined(typeof(WoundTreatmentOutcome),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(WoundTreatmentOutcome),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfTemporaryHpEnd(TemporaryHpEnd value)
        {
            if(!Enum.IsDefined(typeof(TemporaryHpEnd),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(TemporaryHpEnd),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfShortRestOutcome(ShortRestOutcome value)
        {
            if(!Enum.IsDefined(typeof(ShortRestOutcome),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(ShortRestOutcome),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfShortRestBenefit(ShortRestBenefit value)
        {
            if(!Enum.IsDefined(typeof(ShortRestBenefit),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(ShortRestBenefit),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfShortRestInterruption(ShortRestInterruption value)
        {
            if(!Enum.IsDefined(typeof(ShortRestInterruption),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(ShortRestInterruption),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfClericLongRestOutcome(ClericLongRestOutcome value)
        {
            if(!Enum.IsDefined(typeof(ClericLongRestOutcome),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(ClericLongRestOutcome),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfClericLongRestBenefit(ClericLongRestBenefit value)
        {
            if(!Enum.IsDefined(typeof(ClericLongRestBenefit),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(ClericLongRestBenefit),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfClericLongRestInterruption(ClericLongRestInterruption value)
        {
            if(!Enum.IsDefined(typeof(ClericLongRestInterruption),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(ClericLongRestInterruption),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfExpeditionRecoveryKind(ExpeditionRecoveryKind value)
        {
            if(!Enum.IsDefined(typeof(ExpeditionRecoveryKind),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(ExpeditionRecoveryKind),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfSearchOutcome(ObservationActionOutcome value)
        {
            if(value!=ObservationActionOutcome.SearchFound&&value!=ObservationActionOutcome.SearchNoFinding)throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(ObservationActionOutcome),code:value.ToString());
        }
        internal static ExpeditionValueV1 OfTraversalStatus(WorldTraversalStatus value)
        {
            if(!Enum.IsDefined(typeof(WorldTraversalStatus),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:typeof(WorldTraversalStatus).FullName,code:value.ToString());
        }
        internal static ExpeditionValueV1 OfReinforcementEvent(ReinforcementEventKind value)
        {
            if(!Enum.IsDefined(typeof(ReinforcementEventKind),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:typeof(ReinforcementEventKind).FullName,code:value.ToString());
        }
        internal static ExpeditionValueV1 OfMoveKind(TacticalMoveKind value)
        {
            if(!Enum.IsDefined(typeof(TacticalMoveKind),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:typeof(TacticalMoveKind).FullName,code:value.ToString());
        }
        internal static ExpeditionValueV1 OfMoveStatus(TacticalMoveStatus value)
        {
            if(!Enum.IsDefined(typeof(TacticalMoveStatus),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:typeof(TacticalMoveStatus).FullName,code:value.ToString());
        }
        internal static ExpeditionValueV1 OfPressOfferStatus(PressOfferStatus value)
        {
            if(!Enum.IsDefined(typeof(PressOfferStatus),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:typeof(PressOfferStatus).FullName,code:value.ToString());
        }
        internal static ExpeditionValueV1 OfClockContact(PublicClockContactV1 value)
        {
            if(!Enum.IsDefined(typeof(PublicClockContactV1),value))throw new ArgumentOutOfRangeException(nameof(value));
            return new ExpeditionValueV1(ExpeditionValueKindV1.Code,family:nameof(PublicClockContactV1),code:value.ToString());
        }
    }

    public sealed class ExpeditionFactCauseV1
    {
        public string OperationId { get; }
        public string RecordId { get; }
        public long Revision { get; }
        internal ExpeditionFactCauseV1(string operationId,long revision,string recordId=null)
        {
            if(string.IsNullOrEmpty(operationId)||revision<1||recordId=="")throw new ArgumentException("Invalid public causal reference.");
            OperationId=operationId;Revision=revision;RecordId=recordId;
        }
    }

    // Each producer uses a fixed, source-qualified definition, never a key generated
    // from a private record identity. Other families add their approved definitions.
    internal sealed class ExpeditionFactDefinitionV1
    {
        internal string Key { get; }
        internal ExpeditionValueKindV1 Kind { get; }
        internal ExpeditionCardinalityV1 Cardinality { get; }
        internal ExpeditionTemporalMeaningV1 TemporalMeaning { get; }
        internal string CodeFamily { get; }
        internal ExpeditionIntegerWidthV1? IntegerWidth { get; }
        internal ExpeditionQuantityDimensionV1? QuantityDimension { get; }
        internal ExpeditionIdentityRoleV1? IdentityRole { get; }
        internal bool NativeUnit { get; }
        internal bool OwnedItemQuantity { get; }
        internal bool AvailableValueAllowed { get; }
        internal bool RetainedSubjectRequired { get; }
        internal ExpeditionFactDefinitionV1(string key,ExpeditionValueKindV1 kind,ExpeditionTemporalMeaningV1 temporal,
            ExpeditionCardinalityV1 cardinality=ExpeditionCardinalityV1.Scalar,string codeFamily=null,
            ExpeditionIntegerWidthV1? integerWidth=null,ExpeditionQuantityDimensionV1? quantityDimension=null,
            bool nativeUnit=false,bool availableValueAllowed=true,bool ownedItemQuantity=false,bool retainedSubjectRequired=false,ExpeditionIdentityRoleV1? identityRole=null)
        {
            if(kind==ExpeditionValueKindV1.Integer
                ?!integerWidth.HasValue||!Enum.IsDefined(typeof(ExpeditionIntegerWidthV1),integerWidth.Value)
                :integerWidth.HasValue)throw new ArgumentException("Native integer width must match the registered kind.");
            if(kind==ExpeditionValueKindV1.Quantity
                ?quantityDimension.HasValue==nativeUnit||quantityDimension.HasValue&&!Enum.IsDefined(typeof(ExpeditionQuantityDimensionV1),quantityDimension.Value)
                :quantityDimension.HasValue||nativeUnit)throw new ArgumentException("Quantity needs exactly one registered unit or dimension binding.");
            if(ownedItemQuantity&&(key!="physical.portable.currentQuantity"||kind!=ExpeditionValueKindV1.Quantity||!nativeUnit))
                throw new ArgumentException("Owned-item alternatives require the registered physical quantity key.");
            // This current status belongs to the exact historical request's attempt, not the current active pick.
            if(retainedSubjectRequired&&(key!="physical.cache.attemptStatus"||temporal!=ExpeditionTemporalMeaningV1.CurrentObservation))
                throw new ArgumentException("Retained subject metadata requires the registered cache attempt status.");
            if(identityRole.HasValue&&(kind!=ExpeditionValueKindV1.Identity||!Enum.IsDefined(typeof(ExpeditionIdentityRoleV1),identityRole.Value)))throw new ArgumentException("Invalid public source identity role.");
            IdentityRole=identityRole;
            RetainedSubjectRequired=retainedSubjectRequired;
            OwnedItemQuantity=ownedItemQuantity;
            Key=key;Kind=kind;TemporalMeaning=temporal;Cardinality=cardinality;CodeFamily=codeFamily;IntegerWidth=integerWidth;
            QuantityDimension=quantityDimension;NativeUnit=nativeUnit;AvailableValueAllowed=availableValueAllowed;
        }
    }

    public enum ExpeditionFactInstanceKindV1 { LifeEvent, TurnBoundary, AffectedTarget, PressOffer, ReinforcementEvent, KnownLocation, PlanSupply, CharterEvent, WorkClaim, WorkBooking, MiningUnit, ManufacturingOutput, CloseMember, CloseCondition, CloseStock, CloseCoverage, KnownSpell, AdvancementFeature, AdvancementSpell, AdvancementHitDie }
    /// <summary>Authorized instance context; ordinal is assigned after filtering.
    /// No native array index, hidden count or protected subject is exported.</summary>
    public sealed class ExpeditionFactInstanceV1
    {
        public ExpeditionFactInstanceKindV1 Kind { get; }
        public int PublicOrdinal { get; }
        public string SubjectId { get; }
        internal ExpeditionFactInstanceV1(ExpeditionFactInstanceKindV1 kind,int ordinal,string subjectId=null)
        {
            if(!Enum.IsDefined(typeof(ExpeditionFactInstanceKindV1),kind)||ordinal<0||subjectId=="")
                throw new ArgumentException("Invalid authorized fact instance.");
            Kind=kind;PublicOrdinal=ordinal;SubjectId=subjectId;
        }
    }

    /// <summary>One fixed registered fact. Unavailable facts carry no values or causes.
    /// List cardinality is independent of availability and does not expose hidden counts.</summary>
    public sealed class ExpeditionFactV1
    {
        public string Key { get; }
        public ExpeditionValueKindV1 ValueKind { get; }
        public ExpeditionCardinalityV1 Cardinality { get; }
        public ExpeditionIntegerWidthV1? IntegerWidth { get; }
        public ExpeditionFactAvailabilityV1 Availability { get; }
        public ExpeditionTemporalMeaningV1 TemporalMeaning { get; }
        public ExpeditionIdentityRoleV1? IdentityRole { get; }
        public ExpeditionFactInstanceV1 Instance { get; }
        public ExpeditionValueV1 Value { get; }
        public IReadOnlyList<ExpeditionValueV1> Values { get; }
        public IReadOnlyList<ExpeditionFactCauseV1> Causes { get; }

        internal ExpeditionFactV1(ExpeditionFactDefinitionV1 definition,ExpeditionFactAvailabilityV1 availability,
            ExpeditionValueV1 value=null,IEnumerable<ExpeditionValueV1> values=null,IEnumerable<ExpeditionFactCauseV1> causes=null,ExpeditionFactInstanceV1 instance=null)
        {
            if(definition==null)throw new ArgumentNullException(nameof(definition));
            var list=values?.ToArray();var causal=(causes??Array.Empty<ExpeditionFactCauseV1>()).ToArray();
            bool available=availability==ExpeditionFactAvailabilityV1.Immediate||availability==ExpeditionFactAvailabilityV1.Retained
                ||availability==ExpeditionFactAvailabilityV1.ObservedCurrent;
            bool current=definition.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentObservation
                ||definition.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentContinuation;
            if(!Enum.IsDefined(typeof(ExpeditionFactAvailabilityV1),availability)
                ||availability==ExpeditionFactAvailabilityV1.ObservedCurrent&&!current
                ||availability==ExpeditionFactAvailabilityV1.Immediate&&current
                ||availability==ExpeditionFactAvailabilityV1.Retained&&definition.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval
                ||availability==ExpeditionFactAvailabilityV1.NotRetained&&current&&!definition.RetainedSubjectRequired
                ||causal.Any(x=>x==null))throw new ArgumentException("Invalid fact availability or temporal meaning.");
            if(available&&!definition.AvailableValueAllowed)throw new ArgumentException("This historical field has no available-value binding.");
            if(!available&&(value!=null||list!=null||causal.Length!=0||instance!=null)
                ||available&&(definition.Cardinality==ExpeditionCardinalityV1.Scalar
                    ?value==null||list!=null:value!=null||list==null))throw new ArgumentException("Invalid fact cardinality or unavailable payload.");
            foreach(var scalar in list??(value==null?Array.Empty<ExpeditionValueV1>():new[]{value}))
                if(scalar==null||scalar.Kind!=definition.Kind
                    ||scalar.Kind==ExpeditionValueKindV1.Identity&&string.IsNullOrEmpty(scalar.Identity)
                    ||definition.IdentityRole.HasValue&&!ExpeditionValueV1.ValidPublicSourceIdentityV1(scalar.Identity,definition.IdentityRole.Value)
                    ||scalar.Kind==ExpeditionValueKindV1.Code&&scalar.CodeFamily!=definition.CodeFamily
                    ||scalar.Kind==ExpeditionValueKindV1.Quantity
                        &&!(definition.OwnedItemQuantity&&scalar.Dimension==ExpeditionQuantityDimensionV1.ItemCount&&scalar.UnitId==null)
                        &&(scalar.Dimension!=definition.QuantityDimension
                        ||definition.NativeUnit==string.IsNullOrEmpty(scalar.UnitId))
                    ||scalar.Kind==ExpeditionValueKindV1.Integer&&(scalar.IntegerWidth!=definition.IntegerWidth
                        ||scalar.IntegerWidth==ExpeditionIntegerWidthV1.Int32&&(scalar.Integer<int.MinValue||scalar.Integer>int.MaxValue)))
                    throw new ArgumentException("Value does not match the registered scalar kind or code family.");
            Key=definition.Key;ValueKind=definition.Kind;Cardinality=definition.Cardinality;TemporalMeaning=definition.TemporalMeaning;
            IntegerWidth=definition.IntegerWidth;IdentityRole=definition.IdentityRole;
            Instance=instance;Availability=availability;Value=value;Values=list==null?null:Array.AsReadOnly(list);Causes=Array.AsReadOnly(causal);
        }
    }

    public enum ExpeditionObligationConditionV1
    { NativeClockAdvance, OutgoingTurnBoundary, PostBoundaryEncounterExitPredicate, NativeOwnStart, NativeUnpaidDash, NativeTurnEnd, NativePhysicalSealTear, NativeAttackResolution, NativePressInstruction, NativeSanctuaryGate, NativeTacticalDeparture, NativePartialTraversal, NativeReinforcementArrival, NativeOrdinaryObservationAttempt, NativePresenceUse, NativeStrainRecoveryChoice, NativeWoundTreatmentInterval, NativeHarvestPreservationInterval, NativeOrdinaryHandling, NativeTacticalInteraction, NativeProtectedSpecimenContainerAccess, NativeIntakeWork, NativeIntakeInterruption, NativeDoseUse, NativeStabilization, NativeCareInterruption, NativeConsumeDecay, NativeShortRest, NativeMutationRest, NativeLongRest, NativeCachePick, NativeCacheInterruption, NativeTrapSetup, NativeTrapPause, NativeTrapCancellation, NativeTrapRetrieval, NativeWaterFilling, NativeMiningWork, NativeResearchWork, NativeManufacturingWork, NativeManufacturingQuality, LegacyMiningPayloadSupplied, NativeAppraisalWork, NativeSaleWork, NativeMealDelivery, NativeBillWork, NativeCharterPlanWork, NativeCharterContinuation, NativeMagicOrAdvancement }
    public enum ExpeditionObligationConsequenceV1
    { MayStopOrSuspendBeforeRequestedTarget, DueEventsAndCapacityRemainAuthoritative, ClosureRequiresPostBoundaryEligibility, StanceUsesRecordedExpiryBoundary, DashRequiresEligibleActionPayment, NativeDueEventsAndNextSlot, SealRequiresNativeActionPayment, MayRequireKnockoutChoice, MayArmOrReplacePress, MayRequireSanctuaryResponse, MayRequireReactionOrFollow, ProgressRequiresNativeClockAndAllowance, AdmissionRequiresNativeEndRoundChecks, MayReachDueCheckOrEndBeforeIt, NativeRepeatAndRechargeRequireExecution, RequiresNativeTreatmentCheckAndSettlement, PhysicalChangeRequiresCompletedHandling, SecondInteractionRequiresEligibleAction, PreserveNativeExposureCutoffAndAge, IntakeRequiresElapsedWorkAndMayStop, RetainConsumedReleaseUntouchedAndCancelFutureWork, RequiresActualHealingRollAndRecipientCap, RequiresMedicineCheckAndConditionalStableRecovery, RetainSpentResourcesAndElapsedTimeReleaseFutureClaims, NativeTemporaryHpStrongestOnly, RequiresUninterruptedHourAndNativeBenefitEligibility, ApplySelectedMutationOnlyOnCompletedRest, RequiresUninterruptedIntervalAndSeparateBenefitEligibility, RequiresNativeCheckAtPaidEndpoint, MayCommitBaitOpportunityAndLaterCheck, RetainProgressAndOriginalSchedule, ReleaseUnconsumedBaitAndOpportunity, RequiresRetainedReceiverAndNativeCompletion, CancelFutureWorkerBooking, CompleteFillAfterNativeRevalidation, RetainFillClaimsReleaseFutureWorkerAndOpening, ReleaseFillClaimsWithoutTransfer, MiningWholeSelectedUnitsAndCheck, RetainWorkAndOriginalSelection, ResearchWorkUsesFixedWindowsAndRealCheck, ManufacturingLosesPartialPhaseRetainsLabor, ManufacturingCancellationSettlesByActualLabor, ManufacturingCheckMayCreateQualityChoice, ResumeOriginalManufacturingAdvance, NativeBatchDeclarationPermanent, CloseResearchWithoutKnowledgeOrCheck, ActualFirstPhaseStabilizesBloodWithSpoilageBeforeTies, FundedQualityOutputAndDueEventsRequired, NonMiningReceiptCannotEncodeMiningPayload, RevalidateSubjectAndAppointmentRetainWorkReleaseClaimForValuationOnly, BilateralSharedWorkAndRevalidatedEndpointExchangeOnly, RevalidateAfterSharedSecondRollbackOnFailureAcquisitionNotIntake, FrozenReceiptChainReportAtCompletionWithoutPayment, FiniteAuthorityAndWorkshopReportWithoutReservationOrDeparture, SeparateDepartureObjectiveAndReturnRevalidateMandateReadinessAndMovement, EarnedSpellOnlyThroughAtomicAdvancement, GroundRecordsIntentReductionRequiresOriginSettlement, FreeEndPreservesPendingChoicesAndNativeCarry, CurrentDetectionAndPerceptionDoNotPromiseSchoolDisclosure, NativeSpellExpiryConcentrationReplacementAndOriginSettlement, GuidanceRequiresLaterEligibleSelectedCheck, SanctuaryRequiresActualLaterAttackAdmission, NativeHealingCapsAndElectedCureRemainIndependent, RadianceAvailabilityUsesActualOwnerCadence, DeclarationRequiresActualObjectiveBeforeAward, AtomicAdvancementDoesNotRefillCurrentHealthOrFunding, InvocationPaysOnceAndSharesOneHealingRoll, RechargeRequiresThreeActualOwnStarts, ZoneExpiryReplacementAndContributionsRequireNativeSourceAndGeometry }

    /// <summary>Source-bound future requirement, never an observed event or payment.</summary>
    public sealed class ExpeditionConditionalObligationV1
    {
        public string Key { get; }
        public ExpeditionDiagnosticStageV1 NativeStage { get; }
        public ExpeditionObligationConditionV1 ConditionCode { get; }
        public ExpeditionObligationConsequenceV1 ConsequenceCode { get; }
        public IReadOnlyList<string> ParameterReferences { get; }
        internal ExpeditionConditionalObligationV1(string key,ExpeditionDiagnosticStageV1 stage,
            ExpeditionObligationConditionV1 condition,ExpeditionObligationConsequenceV1 consequence,params string[] parameters)
        {
            Key=key;NativeStage=stage;ConditionCode=condition;ConsequenceCode=consequence;
            ParameterReferences=Array.AsReadOnly((string[])(parameters??Array.Empty<string>()).Clone());
        }
    }
}
#endif
