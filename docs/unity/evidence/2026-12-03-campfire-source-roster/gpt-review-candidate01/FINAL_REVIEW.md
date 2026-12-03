# Campfire source-built roster — bounded review

**Verdict: CHANGES_REQUIRED. Candidate `3fd1c0ffba1ee98252e05db264c7e4434e132918` is not yet accepted.** Three concrete corrections are needed within the submitted composition boundary. There is also one documentation-only evidence clarification. This is not a rejection of the ten-actor design or a request to restart accepted Sniper, TAC-10 or INT-05 qualification.

Reviewed parent: `3d340e792492b8d4963215f0798e877d4c8dbddf`. Published prerequisite: `72190fd0bd51984adfddc60931968aaf31a2faf1`. The two submitted commits remain unpublished for purposes of this review.

Input: `Campfire_Source_Roster_Review_3fd1c0ffb.zip`, 16,917,218 bytes, SHA256 `57fcec0bc444d77cc681131744a03179f3d3009742d0773ff09c99a713d38d7e`.

## CFR-01 — admitted encounter close reaches an absent legacy actor

`Laboratory/Model/CampfireSourceScenario.cs:59–63` includes `EndFixedEncounter` in the new profile's admitted command list. Its query dispatcher sends a well-shaped current-turn request to `CalendarEndConstraintV1`. That guard evaluates `ResolvedConflict` before its stance check (`SharedWorldCombatPolicy.cs:376–385`).

`ResolvedConflict` recognizes the older `TEST_ONLY.campfire-v1-` bootstrap, but not the new `TEST_ONLY.campfire-source-v1-` profile (`SharedWorldCombatPolicy.cs:307–313`). With no Ferry, post-recovery or later encounter, it looks up `AdditionalTacticalActor.Id`. That actor is absent from the new ten-actor roster, so `Single(...)` throws. The public query catches this as `PolicyFailure`; assessment/execution take technical-failure handling instead of an intentional unsupported-capability refusal.

This is a source-proven reachable defect, not a fresh runtime reproduction by this reviewer. It needs no victory state: begin the genuine encounter, then submit `EndFixedEncounter` for the current owned actor and exact current turn with the normal empty payload. The authority and earlier shape/pending guards permit that path. Discovery omitting this command does not repair its separate admitted/manual path.

**Smallest correction:** remove this command from the new profile's admitted list, or explicitly refuse it before the legacy helper. Full-fight closure is not required in this increment. Add a genuine begun-state check, also after strict restore, covering the intentional query/assessment/execution refusal and unchanged canonical state. Preserve old-profile closure behavior. `native_review.md` contains the exact call chain and an explicitly unexecuted reproduction sketch.

## CFR-02 — Cleric fixed Religious implements training is absent

The Cleric's `TrainingIds` in `CampfireSourceRosterContent.cs:78` contain healer's kit and herbalism kit but omit **Religious implements**. No other roster declaration supplies that fixed proficiency.

The supplied, hash-verified `CHARACTER_FOUNDATION_TABLES.md:60` grants it, and line 83 explicitly preserves the proficiency label even while its equipment procedures remain unfinished. `authority/cleric/cleric.md:18` agrees. This is independent of the accepted mundane mace completion and does not need a deity decision.

**Smallest correction:** record the existing fixed training with its foundation/class source. Do not create an item, bonus or implemented tool procedure. Add an exact source-derived genesis and strict-restore assertion; comparing a generated array only against itself would not establish completeness.

## CFR-03 — Sniper's declaration points to the pre-amendment packet

`CampfireSourceRosterContent.cs:284` records the automatic Sniper capability with `SourceBindingId="input-0"`. That binding is the original `Campfire_Build_Manifest.json`, which does not contain Sniper Shot. The Soldier's per-build source list at line 84 also omits the accepted amendment.

The correct amendment is already retained globally as `input-3`: `SOLDIER_SNIPER_SHOT_RULE_DECISIONS.md` at accepted implementation `1cf42894bb48cf39acaf8a6553c6ca612b65387e`, SHA256 `347fd25579c40b792cb18e32314f13c1225158f2fa0d7f22c349bbeebf2b000d`. It explicitly establishes the automatic Soldier-1 grant and distinguishes it from original source-book content. Current Soldier data is separately retained as `input-9`.

**Smallest correction:** point this capability declaration to `input-3` and include the amendment in the Soldier's per-build source list. Assert the attribution survives strict restore. This changes provenance, not accepted Sniper acquisition or damage mechanics.

## E-01 — retained index report contains an earlier README pin

Of 686 rows in `evidence/INDEX_SOURCE_BINDINGS.json`, 685 match the final candidate. Its README row names 5,631 bytes and SHA256 `2d1728ee13433283fa540627d75de097c9d3613b360801b9ac8c89f0a741fae9`. The actual final README is 6,283 bytes, SHA256 `7f1e1dd29dc7a4187ac40c7145bd27df9c57c04a8dfc772eed2e0156849adb0d`.

The outer manifest correctly binds the final README, and all 649 compiler-input bindings match. Preserve the retained index report as a historical snapshot and add an explicit current README binding/clarification. Do not describe the stale row as a final-byte verification. This documentation correction alone needs no native rerun. The earlier README's text was not independently reconstructed.

## What the inspection establishes

- The outer size/hash, all 91 ZIP members and all 90 manifest pins match. All four 649-source candidate archives match their own inventories. The final 649 source bytes match the actual candidate Git tree. The Git bundle resolves to the stated candidate/parent/prerequisite chain.
- All 34 source-authority bindings match supplied bytes and their exact pinned Git revisions. Hash verification is distinct from reviewing every source line.
- The four final DLL hashes agree across final build and retained execution reports. Five focused cases and ten selected existing compatibility cases passed with retained exit-zero records. The compile-time genesis test overlaps the focused five and is not a sixth distinct case.
- The five 72-command execution modes have byte-identical 125,250-byte continued saves, SHA256 `c72837d591368f7d2b9da330f30bbe68e3cac2d8a7bbbd26e513dbad5ab4a2fa`. These are five modes of one genuine preparation/shot trajectory, not five different full gameplay stories.
- All six supplied historical saves match the codec round-trip report. Four Soldier saves additionally match the earlier accepted Sniper packet independently. The other two have retained producer provenance; they were not separately recovered from earlier raw archives in this review. Codec round-trip evidence does not establish historical gameplay replay.
- Source inspection supports ten real subjects; separate player/enemy roles; immutable build chronology; separate revision-zero funding; actual issued custody; the empty Soldier magazine and paid shield/reload sequence; and strict policy-bound restoration through trusted genesis plus exact receipt replay.
- The dedicated wire117 envelope over base61 and extracted creature codec do not show another confirmed persistence defect in the inspected scope. No additional confirmed authority/custody defect was found. Unsupported melee, reactions, class features and encounter systems remain explicit.
- Earlier failures and intermediate candidates are separately bound. No pass transfer was found. No claim is made that the final roster reran all 1,813 cases or ran Unity.

## Correction and verification scope

Correct CFR-01 through CFR-03 and E-01 without replacing this increment with full-fight work. Compile one corrected candidate; run the direct new guard/training/provenance assertions plus the existing bounded five focused cases, five execution modes and affected compatibility checks. Source/provenance changes legitimately change genesis/save bytes, so establish the corrected build's own canonical results instead of transferring this candidate's hash or passes. Retain this candidate's evidence and this review.

These findings do not, by themselves, demand a complete 1,813-case restart or reopening accepted Sniper/INT-05. Broaden validation only if the chosen correction changes a wider shared boundary or a concrete regression requires it. A corrected delivery still needs an actual bounded disposition; this report is not advance acceptance.

## Next native dependency after composition correction

The next concrete scope should be reusable native melee resolution on the actual issued weapons, plus the already-concurred Deep Dwarf **Heavy Blow**. Keep the accepted enemy figures and procedure; do not replace them with generic Club statistics or inherit Club-only Press/stance features accidentally.

That increment should demonstrate real source-bound weapon/creature attack provenance, actual ownership/custody and hands, applicable proficiency/ability/property rules, reach and Action payment, hit/miss/critical damage and life outcomes, and lawful pending reaction/knockout handling with strict restore/retry. Include selected mandatory modifiers or effects needed for an admitted attack; where a dependency is unfinished, keep the affected action explicitly unavailable rather than silently ignoring the feature. Keep optional unimplemented actions visibly unsupported.

Acceptance should require genuine commands on the actual roster subjects, rejection/authority/payment controls, deterministic restore through any newly admitted pending state, and preservation of affected older profiles. It does not require every weapon or unrelated creature in the engine. Remaining selected class/spell/poison/Prepared Ground procedures, actual perception/initiative/encounter entry, full-fight/history bounds, and Unity presentation then follow the existing dependency order. Co-op remains later. This defines the next boundary, not its implementation or acceptance.

## Inspection limits

This review performed archive/hash/Git/report reconciliation and static source/test-body inspection. It did **not** independently compile C#, execute DLLs/tests/codecs/gameplay, run Unity or observe the producer's working-tree cleanliness. Runtime results above are inspected retained producer evidence. No implementation source, original repository checkout or source authority was changed; the Git bundle was inspected in a separate object store. Prior accepted Sniper, INT-05 and TAC-10 decisions remain intact. Overall Campfire, Unity and engine completion remain open.

Supporting reports: `native_review.md`, `provenance_review.md`, `persistence_review.md`, `evidence_audit.md`, `evidence_audit.json`, and the retained audit procedure `evidence_audit.py`.
