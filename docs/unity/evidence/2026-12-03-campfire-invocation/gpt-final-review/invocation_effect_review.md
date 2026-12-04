# Invocation effect source review

Candidate: `ecb3c9d4388c726cd7ddb2cdc4b30cd4198ad439`. Scope: actual shared Invocation healing, independent cure, typed Mercy linkage and shared allowance, retained effect chronology/provenance. This is an independent static source/evidence inspection; no C# compilation, native test, Unity run, or gameplay execution was performed for this review.

**Disposition: no concrete blocker found in this effect scope.** The inspected implementation follows concurrence `488eb057-2866-538f-8090-2185723c990a`. This is scoped support for bounded acceptance, not whole-profile, full-fight, poison-producer, or Unity qualification.

## Source agreement

The pinned Cleric authority gives the actual costs and Radiance Invocation in `authority/cleric/cleric.md:470–478`, the once-own-regular-turn paid Conviction vent at `:26–28`, owner-start recharge at `:32`, and healing ceiling/dead-recipient restriction at `:34`. The source path selection is explicit at `:36`. The existing Radiance **Rite** rider is a different trigger (`:168–178`). Mercy's finite/paid healing and per-selected-ally round bound are retained at `authority/paladin/paladin.md:451–459`.

The agreement records cure-before-Mercy independent of healing, generalized recipient event identity without producer-specific allowances, independent recharge cursors, genuine zero-floor vent, and separate mechanical positive-vent/cure evidence. `MODULE_DEFINITION.md` supplies the bounded actual-initiative scope and the continuing genuine poison/cure obligation. Those distinctions are preserved in the reviewed code and test assertions.

## Inspected behavior

| Concern | Actual implementation and evidence |
| --- | --- |
| One payment and shared roll | `Laboratory/Model/SourceCampfireInvocation.cs:100–126` rechecks admission, reads actual balances, draws one d8, pays one Action/3 RP/2 Conviction, and loops all recipients using that same draw plus actual WIS-derived modifier. `s.RandomState` advances once at line120. Each recipient calls existing condition-adjusted healing and life rules separately. |
| Distinct authorized requested recipients | `Runtime/Core/DivineInvocationRecords.cs:16–25` requires1–3 distinct valid targets and restricts the optional cure to one selected recipient; it canonicalizes target order. `SourceCampfireInvocation.cs:27–98` validates the actual current actor, source grants, own regular turn, resource/recharge availability, and each living allied actual recipient/range/access before settlement. |
| Independent caps and Corrupted | Each base recovery uses `View(...).HealingPotential(shared amount)` and `PlaytestLife.Heal` (`SourceCampfireInvocation.cs:112–118`). Mercy later independently applies `HealingPotential(1)` and the cap (`SourceMercyRules.cs:102–114`). Therefore Corrupted adjustment is not applied by multiplying one combined packet, and one capped recipient does not alter the shared roll or another recipient's potential. |
| Strict staged source | `SourceInvocationRules.cs:18–51` checks exact actual staged use, command/expected/current revision, actor/grant/source binding, turn/calendar/time, complete requested choice, paid balances/Action, current RNG, actual WIS modifier, exact per-target HP checkpoints, absent prior cure/Mercy, and paid recharge origin. Recomputing a draw from retained RNG validates provenance; it does not mutate the live RNG. |
| Cure independent of HP gain | `SourceInvocationRules.cs:54–60` has no positive-gain test. At `:63–81` the selected Frightened/Poisoned cure is authorized through `ConditionCureInvocation.ForDivineInvocation` and settled on the actual target journal. It runs after every base recovery and before Mercy. Only present, named, generically curable applications enter the existing cure transaction. |
| Cure provenance | `SourceQualifiedConditionCure.cs:54–60` adds a source-specific overload bound to the validated staged Invocation, actual source revision, requested recipient and cure stamp. `SourceInvocationRecords.cs:42–67` retains the same payment/RNG/base rows while replacing only cure outcome via `WithCure`. `CampfireInvocationProfile.cs:34–41,96–103` validates operation/kind/target/stamp and ended application provenance. |
| No Rite-only riders | The new effect path calls only independent cure and `SourceMercyRules.HealAfterInvocation` (`SourceInvocationRules.cs:63–86`). It does not create a HealingRite record or call Ground, Radiance Rite, or Faith Rite healing. Core validation still joins Radiance and Faith to genuine Rite origins (`CampfireHealingProfile.cs:119–149`). The genuine test explicitly has active Ground and asserts zero Rite/Ground/Radiance/Faith healing records (`CampfireInvocationCases.cs:85–87`). |
| Correct Mercy triggering and timing | `SourceMercyRules.cs:90–99` requires exact actual Invocation/use/recipient/current HP checkpoint, then tests the recipient's **original base ActualGain>0**. `:102–114` requalifies current Mercy after cure, recovers separately, and appends consumption even when cap or Corrupted reduces Mercy gain to0. No heal-from-Mercy path recursively invokes the producer. |
| Event identity versus allowance identity | `SourceMercyRecords.cs:86–110` records producer kind, command and recipient; Invocation cannot impersonate a Rite through `RiteCommandId` (it returns empty). `CampfireHealingProfile.cs:82–86` adds recipient to Invocation-capable event identity. In contrast `SourceMercyRules.cs:74–79` retains one owner/source/recipient/calendar/round allowance across producer kinds; `CampfireHealingProfile.cs:167–179` rejects duplicate round consumption and validates the appropriate predecessor type. |
| Positive-gain/capped-zero consumption | `CampfireInvocationProfile.cs:42–49` joins each Mercy record to the exact actual Invocation recipient, revision, time, positive original gain, and base HP-after. `CampfireInvocationCases.cs:88–93` asserts separate two-recipient records from one Invocation, one0HP and one1HP Mercy gain. Full-HP base recipient gets no Mercy use. |
| Exact paid vent, bounded zero history | `SourceInvocationRecords.cs:24–31,74–89` retains3RP/2Conviction payment, one floor-zero vent, zero-strain genesis and use history. `CampfireInvocationProfile.cs:73–109` validates finite balance chronology, actual receipt/turn/source and chained Dissonance; no positive Dissonance producer is manufactured. Current module's once-turn admission plus3-start recharge prevents repeated use from creating extra vents. |
| Actual event time and immutable predecessor chain | The use retains command/revision/calendar/turn/clock, shared RNG state and each original HP chain. `CampfireInvocationProfile.cs:75–105` validates receipts, exact payload, historical encounter order, actual turn interval, WIS4 and prior RP/Conviction spending across Invocation, Consecrate and Rite. `SourceMercyRules.cs:92–96` and Core's `ValidateMercy` bind the child effect to that same exact event. |
| Existing path isolation | `SharedDivineInvocation.cs:36,85` dispatches the new path only for the explicit new selected profile. The old legacy resolver and source-specific old cure overload remain otherwise unchanged. `CampfireHealingProfile.cs:85–86` rejects Invocation Mercy in old envelopes; the old default Mercy constructor producer remains HealingRite. Full codec/replay equivalence is assigned to the separate persistence review, not inferred here. |

## Evidence assessed, without fresh execution

Read the concrete assertions in `CampfireInvocationCases.cs:69–119`: actual Heavy Blow injury histories, one shared roll, per-recipient capped/open/full-HP gains, real paid balances, active Ground exclusion, two typed Mercy rows, next three owner Starts, second paid Invocation, and five complete replay/restore/retry modes. The finite Conviction/RP chronology case at `:147–161` establishes an actual post-Invocation Rite using the same remaining RP. The request-domain case at `:121–145` asserts14 target subsets, pure reads, current recipient authority before fresh submission and matching retry, and unchanged RNG for refusal.

Read the explicit isolated evidence in `CampfireInvocationMechanicalCases.cs:19–69`: full-HP Frightened/Poisoned cure with protected application retained; separately adjusted Corrupted base/Mercy with consumed0HP Mercy; a deliberately unearned second Action checking shared cross-producer allowance; positive Dissonance3→2 as record arithmetic only. None of those controls is represented as a genuine supported campaign or earned condition producer. In particular, the cross-producer test supplements the source proof; it does not establish a real same-turn second-Action gameplay producer.

`QUALIFICATION_SUMMARY.json` records6 focused cases (direct case included),51 affected cases, and five98-command modes whose final136107-byte saves have SHA256 `70fb76ca7cf58caa10d2ab5bdc45134ba4e5b8812197a37703dd0b6a1b0462f1`. These are retained results, not executions performed by this reviewer. Main review owns independent complete archive, raw result/terminal, compiler-input/Git, and save-hash reconciliation.

## Continuing limits

- Genuine source-earned Poisoned/Frightened cure, positive Dissonance production, and the genuine Thief poison→Cleric cure witness remain open as recorded. Full-health named-cure controls and the3→2 record calculation do not close them.
- This fixed roster remains an actual-initiative allocation. No outside-initiative invocation/recharge, broader actors or class levels, remote/range branch, other Invocation path, or spell-casting integration is qualified by this inspection.
- No complete fight, encounter opening/closure, Unity presentation, or overall engine acceptance is inferred. Accepted prior module qualification remains separately bound.
- No confirmed change request is raised within the inspected effects scope. This report does not certify all source files or replace the parallel source/authority/persistence reviews.

## Raw-byte pins for inspected inputs

Hashes below were freshly computed from the extracted packet files during this review; no newline normalization was used. Git/packet identity reconciliation is a separate main-review responsibility.

| File | SHA256 |
| --- | --- |
| `evidence/MODULE_DEFINITION.md` | `a2de73de3dc2ad95e4806c571f3a85f0c42f67e9b89c902c4f4ebafd2ec531a9` |
| `evidence/GPT_SOURCE_API_CONCURRENCE.json` | `14728c8147d63da03f22d4c4cbc0e4dcaccc2e153c9eb05a3fa26a7ebafdac25` |
| `evidence/QUALIFICATION_SUMMARY.json` | `a4d2e678a1404799c17a319597b92911d868c6b69f852b490186fb7cfef40255` |
| `source/com.decennium.foundation/Laboratory/Model/SourceCampfireInvocation.cs` | `3c3c6febd0853d19c72224b08c6401c3ae5e1cd952b0fd8f0181b0749588dedb` |
| `source/com.decennium.foundation/Laboratory/Model/SourceInvocationRules.cs` | `1e54cd09e240951c55178916e95b833aff8dcdf67a4afb5b11fd3d242108f8a0` |
| `source/com.decennium.foundation/Laboratory/Model/SourceMercyRules.cs` | `12ed937474b2bd77f7b56a583ab627cabe99a1819da526490e4c058d062bb2ac` |
| `source/com.decennium.foundation/Laboratory/Model/SourceQualifiedConditionCure.cs` | `c14268b05364107c6652402ce782612f067f3930de4e37c31ae59cd62f4093ce` |
| `source/com.decennium.foundation/Laboratory/Model/SharedDivineInvocation.cs` | `f0269f9edee1c2bb62a0b0ae5e0a58b1754ce96b3f2d43d65453835e8246e0f9` |
| `source/com.decennium.foundation/Runtime/Core/SourceInvocationRecords.cs` | `2c4896ac7d179b7b673ccf7999471330018e4559b3c32ca73a67373495cbdcb8` |
| `source/com.decennium.foundation/Runtime/Core/CampfireInvocationProfile.cs` | `f16044adc4dd7fed4ce48caf157eb9cc667e1194c1af593ccce01cf7911cdd97` |
| `source/com.decennium.foundation/Runtime/Core/SourceMercyRecords.cs` | `36ba5bca384dd70a1b7e2ea7e594bd89921db55298a56f753e60b48005e9c7bd` |
| `source/com.decennium.foundation/Runtime/Core/CampfireHealingProfile.cs` | `083e3ed705af5fc3b2539664eb2ec65bf1495c142555f2894e546f3e3efcd742` |
| `source/com.decennium.foundation/Runtime/Core/DivineInvocationRecords.cs` | `ab736b10acaf4eed2cf704fa44ed49b0a3111d23691608d064a124560a46d7ae` |
| `source/com.decennium.foundation/Tests/EditMode/CampfireInvocationCases.cs` | `f35767f6150e155b75e16e36d0bef6942b35c808b098d0896fcf1167e1c15964` |
| `source/com.decennium.foundation/Tests/EditMode/CampfireInvocationMechanicalCases.cs` | `64844e1f405c29450d115f467d1c4fc5349fa3b14feaa8738ca2ce653a5bce2b` |
| `authority/cleric/cleric.md` | `c64b2ca4db24a79d4f6e65f131cd99f8fb33a69d7b3e4008c51e32b014b249d9` |
| `authority/paladin/paladin.md` | `8a38c2bcbf982575ea7e7464794b7fcd8be5caa3b732f56d7cda4b8b2ed3825c` |
