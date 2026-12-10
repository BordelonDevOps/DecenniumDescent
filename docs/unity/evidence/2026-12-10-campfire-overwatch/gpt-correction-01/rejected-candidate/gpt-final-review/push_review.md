# Source126 Push, edge geometry and rider-availability review

Candidate: `eadfabe2db11f4158a3b19ea2fa76e4bed817d72`  
Disposition in this component scope: **no confirmed blocker found**.

This is a source/diff, authority and test-body review against scope agreement `1fe271db-c95f-505f-9a1f-857278851029`. No compiler, native engine, supplied script, test, decoder or Unity was executed. The parent review separately verifies package identity, retained terminals and the overall acceptance. I did not author the submitted implementation. Paths below are relative to `source/com.decennium.foundation/` unless labeled otherwise.

## Direction and complete-edge checks

The sign-vector direction is computed from the actual pending rider's owner and target positions (`Laboratory/Model/SharedOverwatchExecution.cs:289–306`). It is the explicit source126 quantization agreed in the scope response, not a newly recovered universal interpretation of “directly away.” The response remains tied to the paid shot's pending rider; unrelated state progression is separately blocked by the existing pending-choice machinery.

`SourceCampfireOverwatch.cs:98–117` rejects a zero vector, calls the shared `WorldSpatialQueries.Step` with diagonal/corner checks and actual support, then adds the source-sized hostile-body side test. Shared Step (`SharedWorldDefinitions.cs:192–200`) establishes adjacent destination, support/bounds, terrain corner and actual destination occupancy. `PlanarCombatGeometry.NeighborPassesCornerRule` (`:36–40`) rejects only a diagonal with both orthogonal sides completely blocked.

The additional side predicate uses the pushed target's own alliance relation, excludes the target itself, and considers actual local actors. The actual Thief is Small, all other selected bodies Medium (`CampfireSourceRosterContent.cs:58`); the helper supports exactly those two categories and fails rather than defaulting an unknown category. A same/adjacent-size hostile body blocks passage; an allied side occupant remains passable difficult terrain. Destination occupancy remains blocking regardless of friendship. This matches the pinned combat source's occupied-space and corner rules rather than treating every occupant as a wall.

The source126 helper is used only by the new-profile Push branch. The old cardinal restriction and shared general Step implementation are unchanged. No alternative direction, path search, forced teleport, collision damage or movement-budget payment was introduced.

## Actual save, displacement and records

`SourceOverwatchEffects.cs:40–73` requires the real pending Push choice. It derives actual target STR, save proficiency, current Wounds, strain and an existing Venombite next-save modifier; Aura qualification uses the existing source owner/target rules. DC derives from actual Soldier `8 + PB + CON`. The save consumes its real eligible Venombite penalty and retains a source Aura row even when that contribution is zero. Automatic failure retains zero natural/words and no RNG advance; ordinary resolution makes the real d20 draw. `SourceAuraOfFaithRecords.cs:50–65` and `CampfireOverwatchProfile.ValidAuraCause` (`:64–76`) agree with the stored save total/outcome/RNG and the actual rider command/preceding ranged attack.

After a failed save, the checked endpoint changes by exactly one neighboring cell or remains at the original position when blocked (`SharedOverwatchExecution.cs:332–344`). It spends no voluntary movement, creates no ordinary OA or Press, adds no collision damage and refunds no shot cost. Actual displacement marks movement-sensitive Shield Trained state (`SharedCharacterAdvancement.cs:279–283`), refreshes observations when that subsystem is selected, updates legacy held Club/crossbow coordinates and retains the source ordinary weapon's carrier-relative custody/readiness. The actual Deep Dwarf hammer is portable carrier-relative equipment, so it does not require fabricated absolute item coordinates.

The old decision permits applicable forced-movement event consumers. This profile has only the actual Soldier Overwatch owner; his interval is already spent by the producing shot, so there is no independently available second Overwatch owner/shot to suppress. This inspection does not qualify arbitrary multi-owner forced-movement trigger chains.

## Staggered and solvable choices

The controlling class rule says Staggered's next forced movement gains five feet (`supplemental-authority/class-playtest-rules/CLASS_PLAYTEST_RULES.md:82`). It is not implemented as an extra-distance producer here. Admission explicitly refuses the Push election if that clause is present (`SourceCampfireOverwatch.cs:154–155`), with a redundant native branch at `SharedOverwatchExecution.cs:304`; Snare and Bleed remain separate elections. General discovery tests show all three ordinary legal riders after the genuine paid hit. No default five-foot displacement silently overrides Staggered.

The supplied condition journal does not admit a Staggered producer. `CampfireOverwatchIntegrityCases.cs:52–54` verifies rejection of an unsupported arranged identity and explicitly labels it; it does not execute a genuine Staggered Push refusal. Treat this as source/static guard coverage, not a campaign witness or a completed Staggered mechanic. The eventual once-use and blocked/partial-distance accounting remain open.

## Zone support and exposed visibility

`SourceCampfireOverwatch.cs:43–57` accepts any supported in-bounds 3x3 footprint and checks all nine cells plus normal weapon range. It does not reject an otherwise supported cell merely because it is occupied. The actual `(2,1)` unsupported ground remains excluded. `CampfireOverwatchIntegrityCases.cs:17–20` asserts the three permitted placements and read-state equality. The owner must be local, aware and not sight-blocked; this remains the explicit exposed calibration domain. It does not initialize observation, infer a sight wall from unsupported ground, or claim earned camp awareness. Per-shot legality is handled by the separate actual target checks.

## Genuine tests represented by inspected bodies

`CampfireOverwatchEffectsCases.cs:34–56` starts from actual public preparation/handling histories, positions an actual obstacle actor through native steps, earns the movement-triggered paid shot, saves the pending rider and resolves the same actual Push command on original/restored sessions. It covers successful/failed STR saves with clear/blocked destinations, expected DC13/STR+1, original RNG state, one real save, unchanged target HP, actual hammer custody and no refunded Reaction.

Lines 58–69 produce actual diagonal displacement with and without friendly side occupants. Lines 71–99 move actual Paladin/Cleric bodies into both hostile side cells through real commands, then require failed-save zero displacement and exact pending-rider restored equality. The route assertions do not mutate actor coordinates to fabricate those obstruction histories. Seed selection is performed at original factory creation, not a mid-history RNG rewrite.

These are test-source observations, not fresh reviewer executions. The retained final focused result and its exact build must be verified by the parent evidence review. The original friendly/hostile corner mistake and its separate correction remain disclosed in `INDEPENDENT_PUSH_HOSTILE_SIDE_REVIEW_ADDENDUM.json`; that supplied reviewer disclosed authorship limits and its earlier miss.

## Explicit limits

- Positive Push target qualification here is the actual enemy lane. The generic source save logic includes Aura, Wounds, strain and Venombite, but these few geometry tests do not establish every modifier/automatic-failure combination as a genuine producer.
- Actual Shield Trained loss from a pushed Soldier and observation-map refresh are source-inspected branches, not claimed genuine source126 Push witnesses: admitted Push targets are the six enemies and the calibration remains exposed.
- Staggered extra distance, arbitrary creature sizes, generalized displacement/pathfinding, multiple Overwatch owners, attack/reveal triggers, earned encounter perception and Unity remain outside this bounded finding.
- No whole-increment verdict or independently rerun compatibility claim is supplied by this component review.

## Fresh inspected-file pins

| Packet file | SHA256 |
|---|---|
| `evidence/OPERATIONAL_DECISIONS.md` | `3c20b57c5c14687fa93ba04d5d225ee0510e7dc531bc215b4fe9d45b5219567f` |
| `evidence/GPT_SCOPE_RESPONSE.json` | `1e0724c0004dd6c297ad87e7ff050c7b4ad7d55bcd1b5caea58da1a955533538` |
| `source/com.decennium.foundation/Laboratory/Model/SourceCampfireOverwatch.cs` | `80733987f3961e0278b3d9aec5ef61146cd2f45d2711e300e485ef12c22b2e0d` |
| `source/com.decennium.foundation/Laboratory/Model/SourceOverwatchEffects.cs` | `6d50e5ee6cc452292a98a86c638322707d679b9ba93b029b540096a2c83be0b5` |
| `source/com.decennium.foundation/Laboratory/Model/SharedOverwatchExecution.cs` | `2bc827c0a615e20eed500a88d4d161c0303b3f61da3d1ddc26c0b762a07e534f` |
| `source/com.decennium.foundation/Laboratory/Model/SharedWorldDefinitions.cs` | `d33512c0ad8876d3651decb0cf3ca2e296036d48d3bcb61df6c542cace060fd6` |
| `source/com.decennium.foundation/Laboratory/Model/PlanarCombatGeometry.cs` | `9bc2587e15daaf85582e14d88cb2983901aade3ebdbdbb4a2db961719028c2ab` |
| `source/com.decennium.foundation/Laboratory/Model/CampfireSourceRosterContent.cs` | `d530d07ed0f132ec7f9fc38637990b765329cff40af67706196fbd63e08a6b52` |
| `source/com.decennium.foundation/Laboratory/Model/SharedCharacterAdvancement.cs` | `e5b2125b6b4babebd3173185653b5419e95241ee5197c0b71067fc658b7928df` |
| `source/com.decennium.foundation/Runtime/Core/CampfireOverwatchProfile.cs` | `17a57b5e74adaebae63757d183c8501ea24acd0a486c9d4e4fc176b8882968d4` |
| `source/com.decennium.foundation/Tests/EditMode/CampfireOverwatchEffectsCases.cs` | `054de5c76ec5c5a49ab0e7b0303f060e4a5633f123664cd89db9d0d64b6f3d02` |
| `source/com.decennium.foundation/Tests/EditMode/CampfireOverwatchIntegrityCases.cs` | `1373aa5789af6c19ea66fbb203412b455b74214081ce93837f8c9cb44a776b44` |
| `supplemental-authority/class-playtest-rules/CLASS_PLAYTEST_RULES.md` | `adb2f4752b45dc70ce792a675bb30dda362aab5056588061bcde3ba31c4c8a81` |
| `authority/combat-actions/COMBAT_ACTION_PLAYTEST.md` | `f90d039142145fbd31c37992ebece70d7926dc4b6081e340f9a2fd9dc7237bc6` |
