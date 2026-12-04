# Campfire Healing: Mercy and turn-start source review

**Candidate:** `1d9144ddef41a23f6eb5232e3068beebf651d05f`  
**Reviewer scope:** independent static inspection of exact packet source and test bodies; no runtime changes, compilation, test execution or Unity execution.  
**Disposition:** **NO_CONFIRMED_BLOCKER_IN_REVIEWED_SCOPE**.

Reviewed against retained source/API concurrence `78c09c58-dc5f-50e5-b4ab-2c8ea73acd4d`, `MODULE_DEFINITION.md`, packet README and the exact implementation, rather than adopting the included reviewers' conclusions as proof.

## Concrete source findings

- **Two independent allowances, real rounds.** `SourceMercyRules.cs:74–82` compares owner, feature/source binding, recipient, calendar and round independently in healing and necrotic histories. `QualifySelection` takes `s.Encounter.Round` (line56), which is exactly `FixedEncounterRecord.RoundAt(TurnOrdinal)` (Core lines47–50). Neither selection production nor settlement deletes consumption histories. The selected bounded profile has one fixed calendar; generalized phase changes/encounter closure are not admitted by this increment.
- **Current beneficiary qualification.** `SourceMercyRules.cs:11–48` requires actual source grant, alive conscious owner, living allied target, owner-to-recipient perception, conditional authored line of effect, and exact Chebyshev distance at most10ft. It does not require a recipient to be conscious. `ConditionLedger.Unaware` means Petrified or Unconscious. The no-observation-map branch preserves the accepted fully exposed calibration; it does not invent opacity for the movement-blocked cell.
- **Selection history and current rechecks.** `QualifyCurrent` (lines61–71) takes the latest actual source/calendar selection and re-evaluates the event-time predicates. It does not reuse selection-time positions as event truth or manufacture a selection for a newly revived owner.
- **Healing use follows the agreed trigger.** `HealAfterRite` (lines84–98) exits for original base `ActualGain<=0`; uses the actual current qualification and same-round history; computes a separate1-point normal healing potential and cap; appends a consumed record even when potential or actual gain is0. No independent RNG or recursive healing trigger occurs in this helper.
- **Necrotic arithmetic matches the explicit completion.** `SettleNecrotic` (lines100–119) accepts the already computed same packet only for necrotic and `Effective>0` without Mercy. It uses `max(otherFlatReduction,1)` before retained resistance and preserves the packet metadata. It records consumed allowance separately from actual damage prevented. Thus immunity/other prevention/resistance rounding yielding0 exits without consumption; equal/stronger flatDR leaving damage consumes without an extra reduction; Mercy preventing the final point consumes. The helper does not call `Resolve` or draw RNG again. `SharedTypedDamage.cs:25–31` invokes this once before returning the effective packet for life settlement.
- **Actual start choice, not genesis.** `SourceCampfireHealing.cs:73–86` creates the offer only for the actual current conscious Paladin, binding initiating command/revision, calendar, turn, round and time. Begin calls it after entry processing (`SharedWorldCombatPolicy.cs:274–293`); End calls it after actual `AdvanceToFailureV1` and cursor processing (`:611–623`). The currently admitted source profile has no manufacturing continuation producer; no unsupported future continuation was treated as qualified.
- **Zero-cost, no voluntary bypass.** `SourceCampfireHealing.cs:89–123` requires exact live offer/actor/time/turn and eligible0–3 distinct recipients; settlement only records selection and clears pending state. `SharedCommandAssessmentV1.cs:717–718` blocks other voluntary commands. `PendingCalendarChoice` includes the pending selection (`SharedWorldCombatPolicy.cs:299`). `MercySelectionRequest` and immutable selection records enforce list bounds/uniqueness; finite discovery includes empty and complete legal subsets (healing file126–148). An unconscious Paladin creates no blocking offer.
- **Structural history and replay boundary.** `CampfireHealingProfile.cs:54–75,145–177` binds actual start/selection receipts and round, checks latest selection, forbids duplicate same-round use, and requires real Rite/predecessor binding. The codec explicitly carries pending, selections and both consumption histories. Core alone is not a historical-eligibility proof; the policy's existing verified reconstruction remains necessary. The parent review separately covers that complete persistence path.

## Test-body inspection and limits

`CampfireHealingContinuationCases.cs:30–93` defines genuine Dying and Stable Heavy-Blow/KO → mandatory start → paid Rite → stand/pickup/attack routes, with five complete execution modes. Lines95–134 inspect actual pending production, zero-choice, current authority, retry/conflict, next-round and117/118 isolation. `CampfireHealingIntegrityCases.cs:14–77` includes missing/altered pending and consumption controls plus actual movement/OA-decline exit/reentry retaining the consumed history. These were inspected as test definitions, not freshly executed by this reviewer.

`CampfireHealingMechanicalCases.cs:85–119` explicitly labels direct necrotic packets as unearned mechanical controls. Its six rows cover Mercy preventing1, other flatDR fully blocking1, equalDR with remaining damage, resistance rounding, Mercy plus resistance, and equality with resistance; it checks repeated packets and separation from a genuine healing allowance. It does not establish a genuine necrotic producer, immunity-producing gameplay, or strictly stronger flatDR gameplay. Immunity and stronger-flatDR behavior are supported here by inspected arithmetic, not a newly executed positive witness. Named condition/Corrupted control inputs also remain mechanical.

The current full-fight limits, absence of a genuine second same-turn paid Rite, absence of a beyond30ft route, and required later genuine Thief-poison/Cleric-cure witness remain unchanged. Future necrotic producers must supply their real cause/provenance and complete target-defense interactions; Core currently rejects manufactured necrotic campaign history (`CampfireHealingProfile.cs:173–177`). No broad profile, transitive purity, full-fight, Unity or whole-engine acceptance is asserted by this report.

## Exact inspected raw-source hashes

| Path under final compiler root | SHA256 |
|---|---|
| `Laboratory/Model/SourceMercyRules.cs` | `cfb0019a707fd3c54db0694a4e050ae641d6600de27ac2e07fd0fd6c5cdd09df` |
| `Laboratory/Model/SourceCampfireHealing.cs` | `f5d105c43563a32ca38983e253c08f8cc3e69316fe34927ee8ede0007b144421` |
| `Laboratory/Model/SharedTypedDamage.cs` | `10d8a8dd584b9a6cf616e31e17d9f7bdfc750995e7e46e9649ab5a6254cb0e9e` |
| `Laboratory/Model/SharedWorldCombatPolicy.cs` | `70ded4d210ea0830eb5c8aea584aa43b566825b160c905395882d5e568b89ce6` |
| `Laboratory/Model/SharedCommandAssessmentV1.cs` | `c51c844664fa3866a6dde4ae0735f695627a7f918e16224b7faae8044b46548b` |
| `Laboratory/Model/ConditionLedger.cs` | `4ebc469701d3e11ec9e27ab52a14f3b06ee8f655b1bb44338b4f6aeeb15520e5` |
| `Runtime/Core/SourceMercyRecords.cs` | `ae9bc62b058214f592b588ee26e021ee9790358590e9ec22ed3c804db5f84e6f` |
| `Runtime/Core/CampfireHealingProfile.cs` | `99024750049a96cf9027037d52b55ee66c580171d357d79322a5acdcc46e72c3` |
| `Runtime/Core/FixedEncounterRecord.cs` | `a86057c225f66162acf92e4664cb53cacb11aeae6a3adf3cb4c02def5161d13f` |
| `Runtime/Persistence/SourceHealingCodec.cs` | `1955b581640c90cfc8de4815ce01ef73f100ec640e1291f188d2f45143ec3bb6` |
| `Tests/EditMode/CampfireHealingMechanicalCases.cs` | `b6b76745dcac3d5a97817bc4bfa9cff455913df3595611699512f642beffd7d0` |
| `Tests/EditMode/CampfireHealingContinuationCases.cs` | `9241b95bcc068a61f28e4c35faed28eeb8c6e8cc5dff05fa308097e369dbaccc` |
| `Tests/EditMode/CampfireHealingIntegrityCases.cs` | `08e28293664405c7a4d321016ae9ed5aa2a0154a9b9590d5e8949538edda1a4d` |
