# Campfire melee — persistence and Core boundary review

Implementation `d61284164eef936329cd2fe7ece2f0e53e206009`; submitted packaging successor `e0240b10614395c46adc08efd7fab8d834b60558`; prerequisite `680643d9e8406412dc54fd1c9a01c935bb46ce93`.

**No confirmed persistence/Core blocker found in this inspected boundary.** This is an independent static source and test-body inspection, not runtime execution or the combined acceptance verdict. Line references below are actual final source lines under `engine/com.decennium.foundation/`.

## Version and compatibility boundary

- `Laboratory/Model/CampfireSourceScenario.cs:18–35` preserves `CreatePolicy` and adds explicit `CreateMeleePolicy`/`EnableSourceCampfireMelee` with the distinct `TEST_ONLY.campfire-melee-v1-` fingerprint. Both use the accepted source genesis, but only the new profile initializes melee readiness and class runtime state. Exact selected fingerprint equality remains part of policy validation.
- `Runtime/Core/Simulation.cs:192,392` adds wire118 and selects it only for the actual melee profile. Wire117 remains the non-melee Campfire envelope. The new collections are copied into detached snapshots (`:551`); their record elements are immutable.
- `Runtime/Persistence/SnapshotCodec.cs:207–214,262,472–482` retains the base61 plus Campfire-genesis envelope and adds marker0xC8/readiness/Aura data only for wire118. Wrong marker, unexpected trailing bytes and reconstructed wire-layout mismatch are rejected.
- `ClubAttackCodec.cs:29,52–56` adds source attack provenance only for the melee fingerprint. Legacy dice limits and byte order remain on the old branch. `CharacterAdvancementCodec.cs:132,148` similarly adds the stationarity bootstrap flag only for this profile. Older wire117 and other profiles do not acquire these bytes.
- Command enum values are appended. `CombatRequest` preserves combat-v1/v2/v3 fingerprints when new payload fields are absent; explicit ability/grip uses combat-v4. `CommandHistory.cs:128–134` decodes v4 only for `AttackMeleeWeapon` or `RespondOpportunityAttack`, with exact arity, flags and STR/DEX/grip constructor checks. `Simulation.cs:1359–1372` rejects the new payload/handling on unselected profiles or incompatible command kinds.

## Physical and result invariants

- `SourceMeleeRecords.cs:7–19` defines immutable readiness with bounded valid grips and zero grip when not held. `:149–176` requires exactly one readiness record per issued melee weapon, actual physical item/profile, valid custodian, ground/carried agreement and exact correspondence to the custodian's held-item list; another actor cannot simultaneously hold that identity.
- Melee source and damage groups preserve actual physical weapon/profile, declared ability or fixed feature, source binding, separate base/proficiency/other modifiers, damage type/reach/grip and critical-eligible dice. Constructor checks copy collections, enforce finite counts/valid dice, preserve zero damage on misses and recalculate raw damage from retained groups plus modifiers.
- `SourceMeleeRecords.cs:138–147,177–194` joins each attack to the issued weapon and valid PC/Heavy Blow identity, checks attack modifiers and dice grouping/critical count, and reproduces actual dice stream values/word counts through the recorded effects seed. The existing melee validation retains encounter/pending/resolved-revision constraints.
- `SourceAuraOfFaithRecords.cs` retains immutable event-time owner/target/source, qualification booleans and positions, native distance, base/other/Aura bonus arbitration, consumer, roll/result and RNG metadata. `SourceMeleeRecords.cs:196–207` requires a valid selected grant and a matching retained melee or ranged attack cause with the exact target. This is structural validation; it does not by itself replace policy-bound replay authenticity.
- Source bootstrap stationarity is confined to melee, the actual selected Shield Trained grant and matching world-start identity (`CharacterAdvancementRecords.cs:692–704`). Old profiles reject the new bootstrap state.
- Core current-inventory authority resolves the real physical item, including the immutable issued hammer for Heavy Blow (`Simulation.cs:1553–1559`), before matching-receipt execution. The stricter physical custody/use checks remain in the owning native rule path; the new Core check does not itself grant custody.

## Strict restore and pending history

`CampfireSourceScenario.cs:191–203` validates exact selected content, base schema, fixed roster calendar, receipt count/revision, absence of fabricated Club/Ferry state, and every receipt's actual controller principal, controlled actor and admitted kind. It then invokes the established history verifier. `TestOnlySharedWorldPolicy.cs:1517–1543` reconstructs trusted `Initial()`, replays exact receipts, and compares the complete canonical encoded state. The new fields, historical result facts and source qualifiers are therefore covered by full state equality, not accepted merely because their DTO constructors succeed. Simulation construction also requires exact policy fingerprint/scope (`Simulation.cs:1264–1336`). No new generic verified-checkpoint shortcut was introduced.

Command Step Core validation now recognizes the selected source Soldier's actual level-four grant while preserving the legacy branch (`TacticalMovementRecords.cs:145–176`). Its offer still binds exact own-turn action and offer receipts and the response/move. For ordinary handling, `PaidHandlingReceipt` counts the exact actor's admitted interactions only up to the cited receipt; the first free receipt does not become Action-paid because a later interaction occurred. The payment meaning is additionally reviewed in the handling/class reviews.

The inspected test bodies include strict canonical restore of genuine pending OA and knockout continuations, historical source Aura evidence, conflict/retry controls, new-profile genesis versus unchanged wire117, and the selected level-four Command Step offer/response. These are actual assertions in the supplied source, but I did not execute them. The parent's evidence audit adjudicates their reported results and binary/source identities.

## Limits

No fresh C# compilation, DLL execution, codec invocation, gameplay, broad regression or Unity run was performed. Codec structural acceptance is not a claim of authenticated gameplay restoration. The finite calibration roster, unfinished class/spell/poison producers, full-fight/history capacity and Unity remain outside this inspection. No reason was found here to demand a broad accepted-module qualification restart. Any independent combat, handling or source finding elsewhere still governs the combined verdict.
