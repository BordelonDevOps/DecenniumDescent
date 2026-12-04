# Lay on Hands effect source review

Candidate: `56b1207120a2ab95647406ce339bbb467d756b9a`. Published prerequisite: `211501602a37cbb6254b6c1e28435fd70eefb642`. Scope: finite elected healing, touch and actual paid producer, separate5-point cleansing, no borrowed Cleric riders, typed Mercy/shared allowance, and Dying/Stable continuation.

**No concrete blocker found in this effects scope.** The reviewed implementation is consistent with recorded source/API concurrence `d87e935d-d6dd-577c-a9a3-335d3b59ac40` and touch concurrence `fa469cc9-05aa-5ea3-a29d-90f7a3e2bec3`. This supports bounded acceptance only. No native test, compilation, Unity execution, or source modification was performed by this reviewer.

## Source and agreement

`authority/paladin/paladin.md:22,34,48,98–106` supplies the separate5×Paladin-level pool, no RP/Dissonance substitution, level-limited ordinary Action, living-creature touch, and separate5-point Poisoned/disease-save option. `supplemental-authority/class-resource-reference/CLASS_RESOURCE_REFERENCE.md:117–121` explicitly separates the ordinary L-point ceiling from cleansing. The accepted touch completion requires5ft, self permitted, existing observation/geometry conditions, at least one actually free hand plus bodily/Action eligibility, and real handling rather than automatic stow. Target eligibility is not ally-only; current host authority is separate.

The module deliberately leaves disease-save unavailable without an actual disease/DC/save source. Positive Poisoned controls remain mechanical. The genuine Thief poison→Cleric cure obligation is not replaced by Paladin cleansing.

## Findings from actual source

| Requirement | Inspected implementation |
| --- | --- |
| Exact elected payment | `Laboratory/Model/SourceCampfireLayOnHands.cs:91–111` rechecks admission, pays one Action and the full requested points from the actual Paladin pool before recovery, records the actual source, command/revision/turn/calendar/target and pool predecessor, and settles the effect. No RP mutation, RNG draw or clock advancement is added. |
|1–4 ordinary versus5 cleansing | `Runtime/Core/SourceLayOnHandsRecords.cs:8–21` rejects ordinary0/5 or non5 alternate requests. `:37–66` derives requested healing only for Heal, requires sufficient actual predecessor pool, forbids disease outcomes, and requires zero potential/unchanged HP for CurePoisoned. `SourceCampfireLayOnHands.cs:34–35` explicitly refuses DiseaseSave before payment. |
| Source-owned finite20 | `CampfireLayOnHandsProfile.cs:14–16,47–58` validates actual automatic Paladin grant, exact level4 source origin, immutable initial20 pool and funding allocation. `:59–87` binds each receipt/choice/turn/target, subtracts actual earlier elected payments and checks current pool plus complete receipt coverage. No refill path is introduced. |
| Touch and actual body/hands | `SourceCampfireLayOnHands.cs:40–70` checks current real regular turn, condition boundaries, existing capable-body/Action conditions, unspent Action, `SourceMeleeFreeHands>=1`, stationary access, living actual target,≤5ft, observation-enabled line-of-effect and actual perception. `SourceMeleeWeaponHandling.cs:42–54` includes held weapons, crossbow grips, other items and worn shield occupancy without treating Shield Trained as a spare healing hand. `TestOnlySharedWorldPolicy.cs:362–368` supplies the existing bodily/life restrictions in addition to occupancy. |
| Living nonally permitted | `SourceCampfireLayOnHands.cs:60–70` contains no ally predicate. Creature living qualification is explicit; dead targets are refused. Discovery at`:123–134` uses current authority as an independent selection gate. Mercy separately retains its own ally qualification. |
| Normal capped/restricted healing | `SourceCampfireLayOnHands.cs:99–104` derives current target `HealingPotential(elected points)`, calls existing native healing and applies life state. `PlaytestLife.cs:110–119` rejects Dead, respects recovery prohibition/ceiling, preserves unchanged zero-gain state, and uses existing positive-recovery Dying/Stable reset while retaining Wounds. Full elected points remain paid even at a cap or0 actual gain. |
| Staged paid producer, not an invented trigger | `SourceLayOnHandsRules.cs:18–39` checks explicit122 profile, actual staged use membership, exact command/expected/commit revisions, actor/target/source grant, actual calendar/turn/time, elected mode/payment, spent Action, actual pool after, unchanged live RNG, no prior cure/Mercy, and exact base HP/potential. No invocation from an unrelated receipt or current-only reconstruction is accepted by this bridge. |
| Separate actual Poisoned cure | `SourceLayOnHandsRules.cs:49–75` requires the five-point cure producer and exact target condition stamp. It performs only a named generic-curable Poisoned operation and records exact ended applications. `SourceQualifiedConditionCure.cs:62–66,97–110` authorizes that actual source, target, kind and checkpoint through the existing cure transaction. No healing or Mercy call occurs in this branch, including full-HP cleansing. |
| No Rite or spell substitution | The ordinary branch ends in typed Mercy, and the alternate branch ends in its own cure (`SourceLayOnHandsRules.cs:57–75`). Neither calls Ground, Radiance, Faith or Rite settlement. `SourceLayOnHandsRecords.cs:42,46–49` retains0 RNG words and actual elected healing. Existing amendment says no RP/Dissonance; the new resolver adds neither. |
| Typed Mercy, original positive base | `SourceMercyRules.cs:102–106` validates the actual healing producer and exits for original ActualGain≤0. `:109–121` rechecks Mercy eligibility, uses its separately adjusted/capped1HP recovery, and consumes allowance even when that bonus is0. `CampfireLayOnHandsProfile.cs:33–39` joins exact producer type/command, recipient, revision/time, positive original gain and base HP-after. Cure-only uses cannot qualify. |
| Shared allowance across producers | `SourceMercyRules.cs:74–79` retains owner/source/recipient/calendar/round identity without producer type. Existing Core duplicate-round rejection remains `CampfireHealingProfile.cs:169–176`; the new typed branch only chooses the correct predecessor validation. `SourceMercyRecords.cs` appends the enum kind without reclassifying earlier Rite/Invocation records. There is no recursive Mercy heal trigger. |
| Historical boundaries | `CampfireHealingProfile.cs:87–88` rejects Lay on Hands Mercy outside the explicit successor. `CampfireLayOnHandsProfile.cs:59–87` validates command/receipt origin, real owner turn, recipient living source, caps, payment chronology and cure provenance. The staged source checks and selected-policy replay jointly protect historical contact/life state; this effect review does not replace the separate complete codec/replay audit. |

## Retained execution assertions inspected

`Tests/EditMode/CampfireLayOnHandsCases.cs:61–83` genuinely elects1/2/3/4 points, reaches a capped positive use and a later zero use, checks full payment, unchanged RNG/clock and no Cleric rider records. At`:100–131`, real stow establishes the hand, both modes first reject occupied hands, read surfaces agree, authority/retry/conflict checks are made, and five actual4-point full-HP uses exhaust20 without Mercy or RP expenditure. The nonally case at`:133–149` uses a real living enemy with explicitly enlarged current authority, saves/restores/retries, and rejects retry after that authority is removed; it demonstrates eligibility without adding an allied Mercy grant. Its HP result is correctly asserted zero, not positive nonally recovery.

The new shared-allowance case at`:85–98` is stronger than the previous isolated extra-Action control: a real Paladin Lay on Hands is followed by the actual Cleric turn's paid Rite **or** Invocation in the same round. Both later effects gain HP but cannot create another Mercy row. No synthetic second Action is supplied.

`CampfireLayOnHandsContinuationCases.cs:14–75` uses actual Heavy Blow criticals and a pending knockout choice to produce Dying and Stable separately. The Dying route includes the real intervening death save. Paid touch recovers4 base+1 Mercy, resets relevant death/Stable counters, leaves Prone and dropped mace intact, and preserves linked injuries. Actual standing, pickup and continued Cleric attack then occur. Five complete modes per scenario compare canonical bytes, including pending-knockout restore, exact retries and restore after every command.

`CampfireLayOnHandsMechanicalCases.cs:14–47` clearly labels unearned Poisoned/Corrupted/Dead inputs. It asserts five-point cure does not heal, removes eligible/suppressed but not protected Poisoned components, separately halves base and Mercy under Corrupted, does not consume Mercy after original zero gain, and rejects Dead without debit. These are component controls, not supported campaign producers. `CampfireLayOnHandsIntegrityCases.cs:17–50` declares eight negative restore inputs, including refunded pool, false payment predecessor, recipient substitution, removed/relabelled Mercy, fabricated cure and unsupported disease history. These assertions are inspected evidence, not tests freshly executed for this report.

`QUALIFICATION_SUMMARY.json` records final build `run-20261204T041553814Z-ad62bcbf`,698 inputs,7 focused cases (direct included),14 affected cases, and two five-mode routes:

| Retained route | Commands | Final bytes | Final SHA256 |
| --- | ---: | ---: | --- |
| Dying |77|131073|`78fc82d1741f9049807dc5d8e40976dad508440640f42ddf05ac0a54c862e618`|
| Stable |57|127396|`ed0939c3b805ddc8daf5660cad1a7819912f6c541b46f48d0c79736814109185`|

The main review owns fresh archive/Git/compiler/report-terminal/save-hash reconciliation. This report has not rerun those cases, transferred prior passes, or certified the entire698-file implementation.

## Remaining scope limits

No correction request is raised within this effects review. Disease-save remains explicitly unavailable. Positive source-earned Poisoned cure and the required genuine Thief poison→Cleric cure witness remain open; Paladin's mechanical cure is not a substitute. General class levels/actors, noninitiative use/refills, full fight, encounter opening/outcome, positive necrotic producers, and Unity remain outside this acceptance. Continue the already stated Merciful Smite boundary, then Blessing only after its separate missing component binding is resolved; no rule substitution or automatic permission for unqualified mechanics is inferred.

## Inspected raw-byte pins

Fresh SHA256 values below cover extracted bytes without newline normalization. Complete packet/Git identity reconciliation is separate.

| File | SHA256 |
| --- | --- |
| `evidence/MODULE_DEFINITION.md` | `79f275f35ac87744f0cbbde6c4e63a1f73c39caa48aaa7aa1b268477e34b4186` |
| `evidence/GPT_SOURCE_API_CONCURRENCE.json` | `406e007c11cfd1914ca88ac9272aa31dbbd4df06d915e50b8df8f756e655d04a` |
| `evidence/GPT_TOUCH_CONCURRENCE.json` | `9e6440c7ea7e365572a002e55c71d97adabfd015b8566d3f46c5e09590cd3bac` |
| `evidence/QUALIFICATION_SUMMARY.json` | `9404bf1ee5cde0004f81fec6dc86223d740ba6140239213d1ad9e6eda08f05b1` |
| `source/com.decennium.foundation/Laboratory/Model/SourceCampfireLayOnHands.cs` | `abf096950ffc9449ccb09e36a185835a58edbb59892c7393c647f3ac52a680f6` |
| `source/com.decennium.foundation/Laboratory/Model/SourceLayOnHandsRules.cs` | `ee401315d31ec0745749d30ee389080877310cbb0c648fc80c83b8dfe599c0da` |
| `source/com.decennium.foundation/Laboratory/Model/SourceMercyRules.cs` | `11ee92057876118e06ade6d2033530dbadd6e87288b6cd3e81eb9a6e1513eadf` |
| `source/com.decennium.foundation/Laboratory/Model/SourceQualifiedConditionCure.cs` | `b7c9d47ae0c6d9d226ddf2f984b48a34752b81a8381744f04790e2cf201a5b61` |
| `source/com.decennium.foundation/Laboratory/Model/SourceMeleeWeaponHandling.cs` | `8304946ab3c9b8df3715268fc85c8baf0e9e4e7c3551412f86269f9c141efa60` |
| `source/com.decennium.foundation/Laboratory/Model/PlaytestLife.cs` | `2657098b9c3590409e113b9f46510d9ca13611bab353e2f390dc0a81f9c10dfe` |
| `source/com.decennium.foundation/Runtime/Core/SourceLayOnHandsRecords.cs` | `ca71e2f9146d15589bb7e45ffb39d73b6970a9b2a138c62817d293779406b6bf` |
| `source/com.decennium.foundation/Runtime/Core/CampfireLayOnHandsProfile.cs` | `aa15160c437b46db91e674f1f004e54b4f7fcb203ac3a8a27117ccaf3f4a4e2d` |
| `source/com.decennium.foundation/Runtime/Core/CampfireHealingProfile.cs` | `33c4bfbd58da5e03d68c99f5cf39a6f5a2d256cabf6721faabf10b24fc6323df` |
| `source/com.decennium.foundation/Runtime/Core/SourceMercyRecords.cs` | `ac24c92ecda25057b48511294772491c1359d98c9c48ae4634f5e53dc76df885` |
| `source/com.decennium.foundation/Tests/EditMode/CampfireLayOnHandsCases.cs` | `dead2206437c435df76753d63c9879b08e79aa849783b236ade4f88bd891db97` |
| `source/com.decennium.foundation/Tests/EditMode/CampfireLayOnHandsContinuationCases.cs` | `8f18b3b02ad602ce0a6b9b00bdb66a059d282c5e7038bf4a418608585139d09d` |
| `source/com.decennium.foundation/Tests/EditMode/CampfireLayOnHandsMechanicalCases.cs` | `54ddd4900a9fa905c90384acca7c4d541ce6cfd6646a115095e88b623889a62a` |
| `source/com.decennium.foundation/Tests/EditMode/CampfireLayOnHandsIntegrityCases.cs` | `31194cb1fa125b1cc80297af47482f8373a785ec5c8b7b45346cbc2a05956f50` |
| `authority/paladin/paladin.md` | `8a38c2bcbf982575ea7e7464794b7fcd8be5caa3b732f56d7cda4b8b2ed3825c` |
| `supplemental-authority/class-resource-reference/CLASS_RESOURCE_REFERENCE.md` | `9b926a9e07c60ba579edb6b1ffbbbcbeac969e93fb4f8e446621544e988e4b9e` |
