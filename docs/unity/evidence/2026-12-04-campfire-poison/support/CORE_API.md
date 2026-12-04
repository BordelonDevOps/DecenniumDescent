# Source poison125 Core API (rest/delivery contract)

Prefix `TEST_ONLY.campfire-poison-v1-`, wire125 over base61, marker0xCF. All existing source profile selectors inherit this explicit successor; all older bytes remain unchanged.

- `Snapshot.SourcePoison : SourcePoisonRecord`.
- Commands appended: `BeginPoisonPreparation` (Target exact SiteId), `InterruptPoisonPreparation` (Target actual attempt.Id), `ApplyPreparedPoison` (Target held physical melee weapon).
- Last optional `Command` parameter `SourcePoisonApplyRequest poisonApply=null`; property `PoisonApply`; DTO `SourcePoisonApplyRequest(string doseId)` / `DoseId`; receipt `poison-apply-v1` + doseId (8fields total).
- Core constants: `CampfirePoisonProfile.SiteId="camp.preparation.secured-site"`, `SuppliesFactId="camp.party.thief.ordinary-poison-supplies"`, `OwnerId="camp.party.thief"`, `KitId="camp.party.thief.poisoner-s-kit.1"`, `WatchSeconds=28800`, `BeneficialCadenceSeconds=86400`. Public `IsSelected`, `Owns`, `ClaimsItem(s,itemId)`, `ContentMass(s,vialId)`, `IsLocal(s,actorId)`, `PayloadConstraintV1(s,c)`.

## Immutable constructors

```
SourcePoisonRestAttempt(string id,long revision,string actorId,string siteId,string kitId,
 IEnumerable<string> vialIds,string workerIntervalId,string suppliesFactId,
 string foodLotId,RuleQuantity foodAvailable,string waterLotId,RuleQuantity waterAvailable,
 RestIntervalStatus status=RestIntervalStatus.Active,string endCommandId="",long endRevision=0,
 RuleTime? endedAt=null,string endReason="")
```
Properties use PascalCase parameter names; `StartCommandId=>Id`, `StartedAt=>default`, `ScheduledEnd=>28800`, `SuppliesConsumed=>Status==Completed`. `WithEnd(RestIntervalStatus status,string commandId,long revision,RuleTime at,string reason)` returns updated immutable history row. Only Active/Completed/Interrupted; completion exactly28800; interruption0..28800; zero interruption may restart; positive elapsed interruption closes opportunity. `WorkerIntervalId` points to actual WorkLedger occupancy, whose JobId equals attempt.Id. Typed KitId/VialIds are actual exclusive physical reservations while Active; no fake ResourceLot.

```
SourcePreparedPoisonDose(string id,string actorId,string recipeId,string vialId,string kitId,
 string attemptId,string suppliesFactId,string createdCommandId,long revision,RuleTime at)
```
Properties PascalCase; `MassPounds=>new RuleQuantity(1,50)`. Actual recipe IDs poison.bloodleech/poison.crippler/poison.venombite. Dose content is available until a matching Coating consumes it. Vial/kit mass remains existing; Core physical Mass adds unspent contents to the actual vial.

```
SourcePoisonCoatingRecord(string commandId,long revision,string actorId,string doseId,string weaponId,
 string calendarId,int turnOrdinal,RuleTime at,int availableHands,
 string endCauseId="",long endRevision=0,RuleTime? endedAt=null,
 SourcePoisonCoatingEndReason endReason=SourcePoisonCoatingEndReason.None)
```
Properties PascalCase; `Id=>CommandId`, `ExpiresAt=>At+60`, `BonusActionPaid=>1`, `Present=>EndReason==None`.
`WithEnd(string causeId,long revision,RuleTime at,SourcePoisonCoatingEndReason reason)`; end enum None/Expired/AttemptsSpent. Attempts consumed by separate actual attack records, max2. No automatic stow, Action or projectile support.

```
SourcePoisonRecord(string ownerId,string sourceBindingId,string sourceRevision,
 IEnumerable<SourcePoisonRestAttempt> attempts=null,IEnumerable<SourcePreparedPoisonDose> doses=null,
 IEnumerable<SourcePoisonCoatingRecord> coatings=null,
 string entryCommandId="",long entryRevision=0,RuleTime? entryAt=null)
```
Properties PascalCase; `Active` is single Active attempt/null; `BeneficialCompletedAt` sole Completed attempt.EndedAt/null; `SuppliesConsumed` successful attempt exists; `PreparationOpen` no entry/success/positive elapsed interruption; `EnemiesLocal` iff actual EntryCommandId exists. `WithAttempts`, `WithDoses`, `WithCoatings`, `WithEntry(commandId,revision,at)` preserve all other histories.

Effects DTO contract is being coordinated separately; append optional collections to envelope, preserving named arguments. No effect semantics are being inferred before reading actual EFFECT_CONCURRENCE.

## Narrow hooks and authority

Root owns actual phase/site access and Lab claims guards. Core `ClaimsItem` exposes exact active Kit/Vial reservations. Core adds physical vial content mass; no inventory item creation. Core command preflight rejects mixed/new poison payload outside selected125 and requires current actor/inventory permissions before matching receipts. Root will bind preparation-clock authority, pristine admission, real worker occupancy, independent actual food/water accessibility, actual finite supplies reservation/consumption and boundary interruption order. These are mandatory, not inferred from `InventoryCombat=false`.

## Effects constructor contract (actual concurrence701b4cd8)

Additional envelope optional parameters AFTER entryAt, in this order: `IEnumerable<SourcePoisonAttackAttempt> attackAttempts=null`, `IEnumerable<SourcePoisonSaveRecord> saves=null`, `IEnumerable<SourcePoisonApplicationRecord> applications=null`, `IEnumerable<SourcePoisonConsumptionRecord> consumptions=null`, `IEnumerable<SourcePoisonCriticalHealingRecord> criticalHealing=null`, `IEnumerable<SourcePoisonTickRecord> ticks=null`. Matching properties and WithAttackAttempts/WithSaves/WithApplications/WithConsumptions/WithCriticalHealing/WithTicks preserve all other state.

```
SourcePoisonAttackAttempt(string attackId,string commandId,long revision,string coatingId,string doseId,
 string sourceOwnerId,string wielderId,string targetId,string weaponId,RuleTime at,int attemptsBefore,
 bool hit,bool critical,SourcePoisonAttemptStatus status=SourcePoisonAttemptStatus.Pending,
 string resolutionCommandId="",long resolvedRevision=0,string saveId="")
```
Status enum Pending/Missed/TargetDead/Saved/Failed. `WithResolution(status,commandId,revision,saveId="")`. `Id=>AttackId`. AttemptsBefore is2/1; one committed original attack consumes one, including pending KO/miss. SourceOwnerId is poisoner, WielderId actual attacker. Actual finalized attack proves the hit/critical; pending attack remains its native genuine pending record.

```
SourcePoisonSaveRecord(string id,string attackId,string settlementCommandId,long revision,RuleTime at,
 string ownerId,string targetId,string recipeId,int dc,int constitutionModifier,int proficiencyBonus,
 int wounds,int strainModifier,int venombiteModifier,int otherTemporaryBonus,
 bool rawAdvantage,bool rawDisadvantage,int first,int second,int selected,
 SourceAuraOfFaithQualification aura,uint randomBefore,uint randomAfter,long wordsConsumed,
 bool automaticFailure=false)
```
PascalCase fields; Second=0 for one die; raw flags cancel normally; signed StrainModifier/VenombiteModifier <=0; Wounds count>=0 subtracted. `Modifier=CON+PB-Wounds+strain+venombite+max(otherTemporary,Aura.Bonus)`; `Total`, `Success` derived. Constructor replays actual1/2d20 stream. No death-save consumer.

```
SourcePoisonApplicationRecord(string id,string saveId,long revision,RuleTime at,string ownerId,
 string targetId,string recipeId,string calendarId,int nextTargetTurn,RuleTime normalExpiresAt,
 RuleTime? criticalExpiresAt,string normalComponentId,string criticalComponentId,
 bool capacityPrevented,string normalPrevention="",string criticalPrevention="")
```
One failed-save application proposal/outcome; immutable journal/periodic component IDs, explicit prevention. Empty component requires a prevention code, except absent noncritical critical component. No numeric stacks or mutable hidden counters. NormalExpiresAt/critical expiry are event-time legal endpoints; latest admitted normal/critical application plus consumption/actual native lifecycle determines current component. Normal refresh cannot mutate prior critical-only row.

```
SourcePoisonConsumptionRecord(string id,string applicationId,SourcePoisonComponentKind component,
 string causeId,long revision,RuleTime at)
```
Component enum Normal/Critical. For actual one-use Crippler attack or Venombite save only; expiry/cure follows actual component lifecycle, not invented consumption. Cause joins actual committed attack or eligible actual save, never read/death-save.

```
SourcePoisonCriticalHealingRecord(string id,string attackId,string doseId,string settlementCommandId,
 long revision,RuleTime at,string actorId,int natural,long hpBefore,long effectiveMax,long potential,
 long hpAfter,uint randomBefore,uint randomAfter,long wordsConsumed)
```
`RawPotential=>Natural`, `ActualGain=>HpAfter-HpBefore`; nonmagical1d4, actual adjusted Potential and capped result, once-per-dose consumed even gain0. Typed Mercy producer `Bloodleech` uses SettlementCommandId+ActorId with actual attack/dose join.

```
SourcePoisonTickRecord(string eventId,string riderId,long revision,RuleTime at,TypedDamageRecord defense)
```
Shared PeriodicRiderEvent owns die/RNG/lifecycle; nested Defense retains real tick typed defense. Source Aura Wound cause may reference this same EventId. Source Aura `Poison` consumer can bind actual poison save/attack; full d20 evidence remains SourcePoisonSaveRecord.

Core maxbounds: MaxRestAttempts/MaxAttempts8, MaxCoatings3, MaxAttackAttempts/MaxSaves/MaxApplications6, MaxConsumptions32, MaxCriticalHealing3, MaxTicks12. Capacity is a technical atomic rejection, never recipe-cap prevention.

## Implementation status
Rest/delivery/effects DTOs and strict wire125 codec are implemented. New source files: Runtime/Core/CampfirePoisonProfile.cs, SourcePoisonRecords.cs, SourcePoisonEffectRecords.cs, SourcePoisonValidation.cs, Runtime/Persistence/SourcePoisonCodec.cs (each with meta). Shared edits: Simulation.cs, CommandHistory.cs, CampfireBlessingProfile.cs, CampfireHealingProfile.cs, SourceMercyRecords.cs, SourceMeleeRecords.cs, AuraOfFaithRecords.cs, PortableEquipmentRecords.cs, WorldActivityRecord.cs, Persistence/SnapshotCodec.cs. No compiler or tests run by this author. Current clock principal is exclusively AdvanceClock; poison begin/interrupt/apply require current actual inventory rights before duplicate matching. Medicine requires current patient control for selected125.
