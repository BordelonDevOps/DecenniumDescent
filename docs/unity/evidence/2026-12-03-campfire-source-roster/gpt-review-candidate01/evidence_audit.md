# Campfire source roster — independent evidence audit

Candidate: `3fd1c0ffba1ee98252e05db264c7e4434e132918`.

**Result: source/build/result bindings pass; one stale non-runtime README pin was found in the retained index-verification report.** This is not a new C# test or a runtime acceptance verdict. Root source reviewers separately inspect the implementation.

## Independently checked

- Outer archive: 16,917,218 bytes; SHA256 `57fcec0bc444d77cc681131744a03179f3d3009742d0773ff09c99a713d38d7e`. Exactly 91 unique members, comprising 90 correctly sized/SHA256-pinned members plus `MANIFEST.json`; extracted bytes match ZIP bytes.
- All four candidate compiler-input archives have exactly 649 unique entries, matching every retained per-source size/hash and whole-archive hash. Final archive `inputs-20261203T231858905675Z.zip` SHA256 is `28b593801f4ed016f162c4af3351ac7bdacf8cba5c3bb29990a44d2498961d9f`.
- Computed Git blob identities independently from all 649 final source byte sequences and matched them against the actual candidate tree and `COMMIT_BINDINGS.json`. The Git bundle verifies with prerequisite `72190fd0bd51984adfddc60931968aaf31a2faf1`; candidate parent is `3d340e792492b8d4963215f0798e877d4c8dbddf`, whose parent is the published prerequisite. No candidate publication is asserted.
- Extracted all 34 authority bindings from the actual compiled `CampfireSourceRosterContent.cs`, independently rehashed the supplied authority files and matched their computed Git blob IDs to each exact pinned revision/path. No binding mismatch was found.
- Final build, focused, compatibility and legacy-codec reports all bind the same 649 final inputs. Both gameplay runners bind the four supplied DLLs, whose actual bytes match the qualification summary. Final compilation report is `run-20261203T231900490Z-0b8742b5`; it is correctly subsequent to the final input freeze.
- Final build: compile PASS and one genesis case PASS. Focused: all five registered `campfire_source_` cases PASS. Compatibility: ten disjoint selected existing cases PASS. JSONL case completions exactly match the final case lists. The genesis build case is already one of the five focused cases and is not an extra distinct case.
- Retained process records explicitly report exit 0 for final compilation, focused cases, compatibility cases, static package validation and legacy-codec check. These are inspected historical producer observations, not newly witnessed executions by this reviewer.
- All five supplied continued save files are byte-identical: 125,250 bytes; SHA256 `c72837d591368f7d2b9da330f30bbe68e3cac2d8a7bbbd26e513dbad5ab4a2fa`. The actual test source builds the command sequence, rejects shield-worn reload, performs native preparation/shot, and compares fresh, genesis-restored, actual-reload-restored, exact-retry and restore-after-every-command continuations. The retained text reports 72 commands. One path resumes from the genuine reload checkpoint; this is a common trajectory through five execution modes, not five distinct full gameplay stories.
- All six supplied older saves match their original/current-codec hashes and byte counts in the retained codec report. Four Soldier save byte sequences additionally match the previous accepted Sniper review packet independently. The other two old saves are supplied with source paths and retained producer provenance, but were not independently recovered from an earlier raw archive during this audit. The report is codec-only validation, not gameplay replay.
- Earlier failures and intermediate results remain separate. The first archive differs from the second only in `CampfireSourceRosterContent.cs`; the third changes that source plus `PeriodicRiderRecords.cs`; the final changes only `CampfireSourceRosterCases.cs`. Nonempty historical report inventories match their own respective archives, and final tests were rerun against final identities. No evidence of transferred passes was found.
- The collection-only long-path failure/correction is explicitly retained, with no claim of native source changes or rerun for that correction.

## Concrete evidence discrepancy

`evidence/INDEX_SOURCE_BINDINGS.json` contains 686 recorded tree bindings. **685 match the final candidate; the README row does not.**

| Field | Retained index row | Actual candidate and packet README |
|---|---|---|
| Path | `docs/unity/evidence/2026-12-03-campfire-source-roster/README.md` | Same |
| Bytes | 5,631 | 6,283 |
| SHA256 | `2d1728ee13433283fa540627d75de097c9d3613b360801b9ac8c89f0a741fae9` | `7f1e1dd29dc7a4187ac40c7145bd27df9c57c04a8dfc772eed2e0156849adb0d` |
| Git blob | `6dfe0c888b66a4e8e04571e9e334e6aa9de40189` | See machine-readable audit for independently read candidate tree ID |

The outer packet manifest correctly pins the actual final README. All 649 compiler bindings are correct. The old README blob was not available in the supplied bundle/object set, so its specific wording change was not independently reconstructed. Preserve the original report as a historical index snapshot and supply a final README pin/clarification; do not present that historical row as the current committed README. This correction does not require native tests by itself.

## Limits

No fresh native compilation, DLL execution, gameplay, full regression or Unity validation was performed. The accepted predecessor's 1,813 passes are not a new roster full-regression result. Original producer working-tree/index cleanliness was not directly observed. Immutable candidate source/Git identity was checked instead. Hashing all source files does not constitute reviewing every source line.

`evidence_audit.json` includes exact DLL hashes, authority bindings, case names, prior attempt classifications, raw-save comparisons and the stale row. `evidence_audit.py` contains the independent audit procedure.
