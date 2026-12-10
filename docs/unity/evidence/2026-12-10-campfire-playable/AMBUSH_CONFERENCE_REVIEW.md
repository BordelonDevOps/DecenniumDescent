# Campfire ambush conference review

Date: 2026-12-10. Disposition: **concur with the bounded source/API proposal; no confirmed rule contradiction found in the inspected scope.** This is a source review, not runtime, UI, build or module acceptance. Precombat setup remains unimplemented; no code or tests were changed or executed for this review. The separate current UI review remains outside this disposition.

## Retained response and inspection

`GPT_APPROACH_AND_INITIATIVE_2026-12-10.md` is an exact copy of the downloaded `C:/Users/cbord/Downloads/Decennium_Campfire_Approach_and_Initiative_2026-12-10.md`. The destination was confirmed absent before copying with overwrite disabled. Source and destination SHA-256 matched: `3005c8dfb5feb835904040e69aa62def72f5843e2e1f57cb1ac954bca3b58c72` (18,429 bytes). The response was preserved without editorial changes.

The conference identifies retained source128 `27eac950b43d93c7982ba21b9ba5a9969cd31a59` as its inspected implementation. I compared its relevant claims with the pinned authorities recorded in `AMBUSH_SETUP_SOURCE_FINDINGS.md`, the retained enemy-procedure concurrence, the source roster and the existing observation/entry seams. Current matching source files were read; this was not an exhaustive transitive audit.

## Confirmed rules and content

- **Opening intent:** `COMBAT_ACTION_PLAYTEST.md:29-39` requires awareness, initiative and real turn permissions. Holding a declared intent, then revalidating and paying exactly once on its actor's lawful turn, respects those rules and the packet's no-free-volley restriction. Declaring intent is neither an attack roll nor damage/reveal. The initiator may lose initiative. A guaranteed resolved hit before initiative is not granted by these sources.
- **Awareness:** current sight, known position and Hidden are distinct (`COMBAT_ACTION_PLAYTEST.md:172-180`; `OBSERVATION_RULE_DECISIONS.md:19-26`). Breaking sight or hiding cannot erase a supported warning or prior recognition of a threat. An enemy already aware of another threatening PC is not made surprised merely by the Thief being Hidden. The proposal correctly avoids assigning the global sensory/life `Unaware` condition to every enemy who has not detected this party.
- **Actual modifiers:** the source roster at `CampfireSourceRosterContent.cs:63,67-90` supports Paladin +0, Cleric +2, Soldier +5 (DEX +3 plus selected Tactical Awareness +2), Thief +9 (DEX +4 plus selected Combat Opener +5), and each Deep Dwarf +2. Thief Stealth is +6 from DEX +4 and proficiency +2, with no Expertise grant. These are base values: an actual roll must still account for current qualified conditions, injuries and benefits.
- **Feature boundaries:** selected Combat Opener explicitly grants no surprise round, extra Action or automatic advantage (`classes/thief.md:238-250`). Nimble Escape permits Bonus Action Hide/Disengage (`ANCESTRY_BACKGROUND_SOURCE_BINDINGS.md:432`); it does not supply success or remove Hide's observation prerequisites. Shadow Blend's actual dim/dark predicate and termination remain separate (`:475`). The proposal does not authorize art lighting as that predicate.
- **Prepared Ground correction:** its procedure is already adopted, not awaiting a new rule ruling. `GPT_ENEMY_PROCEDURE_BINDINGS.json`, response `34f0fa24-3ab3-5b09-b372-2a9dd7100fee`, grants advantage on the first actual qualifying attack/check, including active Search or initiative, only at an intact fortified position inside the occupied lair with recorded familiarity. It excludes passive scores, saves, damage and previews. One use is shared across approach/combat/withdrawal/reentry for that actor and camp instance; a miss, failure or disadvantage cancellation consumes it, while rejection/rollback/duplicate does not. Initiative is a DEX check (`CORE_RESOLUTION_PLAYTEST.md:83`). The native consumer and actual scene qualification remain missing. My earlier inventory must not be read as reopening this accepted procedure; only its map predicate remains unbound.

The six dwarves' adopted WIS12/untrained Perception +1/passive11 and ordinary senses are confirmed by the same retained enemy binding. No PC dwarf Darkvision or hearing evidence channel is granted. Source128 retains Prepared Ground as a declaration; the existing fixed initiative values do not prove that a roll consumed it.

## Explicit new bounded policy concurred with

The proposal correctly labels these as Campfire integration decisions rather than recovered universal mechanics:

1. Separate secured preparation, local approach and tactical encounter phases, with real actor locality and no fabricated prepared inventory or unrelated recovery.
2. Persist an opening intent through awareness/initiative/tie resolution; revalidate its exact actor, target, physical equipment, permissions and resources before one paid execution. Invalid intent returns to player choice without silent retargeting or repeated payment/RNG.
3. Persist per-participant threat-awareness evidence independently of instantaneous sight, using supported visual/known-threat evidence and explicit authored warnings; do not infer an all-camp alarm or unsupported hearing.
4. Use a documented deterministic initiative draw order. For this scene's Director tie policy, equal-total NPCs precede PCs; tied NPCs use stable actor IDs; tied PCs retain explicit player-relative-order choice. This is allowed Director adjudication under the source, not an existing universal tie rule. Pending choices retain their rolls.
5. Carry actual clock, expenditure, deadlines, periodic cursors and prior histories into the encounter epoch. No reset to time zero, synthesized combat turns for the eight-hour Watch, duplicate ticking or free refresh may result from a UI phase change. The prepared checkpoint, if offered, must be genuinely produced.

These decisions are coherent and suitable for a finite implementation contract. They do not themselves prove the required producers or transition validation exist.

## Still unbound and implementation-sensitive

The actual map still needs authoritative cells/paths, support, sight occluders, cover, observer enrollment/ranges, initial local positions, applicable warning facts, and any genuine fortified-lair/familiarity facts. Campfire seating, facing, darkness and stone models do not supply those facts automatically. If light mechanics are excluded, they cannot enable Shadow Blend or impose sight penalties. Prepared Ground must evaluate false wherever its full predicate is unproven.

Two concrete reused-code risks in the proposal are confirmed by source inspection: `ObservationRules.Initialize/Refresh` iterate actors through `DirectSightAt`, while `CanSee/LocationKnown` separately apply Campfire locality (`ObservationRules.cs:52-95,118-135`); enrolling nonlocal staging actors could therefore seed unsupported knowledge. `SharedObservationActions.cs:273-274` currently collects only Poisoned/Frightened disadvantage in that helper, so source-built Hide must bind actual armor/Load/other qualified modifiers rather than assume that legacy helper is complete.

The older entry helper genuinely rolls only Hero/Defender and handles DEX/injury (`SharedLaterEncounter.cs:136-151,197-226`). It is a reusable precedent, not a ten-actor feature/tie implementation. Source-specific phase, payment and clock adapters are still required; neither removing Unity auto-entry alone nor relabeling source125-128 saves is sufficient.

Minor citation correction only: the proposal's `classes/soldier.md:113` anchor should be `:144-156` for Tactical Awareness in the inspected source128 bytes; its operative +2 Perception/initiative text is at line152. The asserted mechanic is correct.

## Additional exact source bindings

The following inspected files exactly matched their source128 Git blobs. Existing combat/Thief/packet hashes remain recorded in `AMBUSH_SETUP_SOURCE_FINDINGS.md`.

| Path | Raw SHA-256 |
|---|---|
| `docs/unity/evidence/2026-12-03-campfire-content-handoff/GPT_ENEMY_PROCEDURE_BINDINGS.json` | `f0f2f975129df410072cfc12abae468a7adb9e59f24bbaa4737b6b8c83d5b0b3` |
| `DescentReviewChanges/ReviewBible/docs/mechanics/classes/soldier.md` | `8461b712da173b103d870794dc97ae5432d5a7d80d3ed81f15cefdeeff9b7e35` |
| `DescentReviewChanges/ReviewBible/docs/mechanics/CORE_RESOLUTION_PLAYTEST.md` | `69d0e64394de58c4d86a3ec57cf282978d131a1a9c1eaa21632bb7d3b72562da` |
| `DescentReviewChanges/ReviewBible/docs/mechanics/ANCESTRY_BACKGROUND_SOURCE_BINDINGS.md` | `6ddd6127c67ff3b4e98dfefbb54858ddacd2c49be78d1b50e36e444e93684bc0` |
| `engine/com.decennium.foundation/Laboratory/Model/CampfireSourceRosterContent.cs` | `d530d07ed0f132ec7f9fc38637990b765329cff40af67706196fbd63e08a6b52` |

The roster's `input-4` binds the enemy decision to `1cf42894bb48cf39acaf8a6553c6ca612b65387e` with the same retained SHA-256. This review changes only conference documentation; it authorizes no runtime claim, source129 acceptance or broader engine-completion claim.
