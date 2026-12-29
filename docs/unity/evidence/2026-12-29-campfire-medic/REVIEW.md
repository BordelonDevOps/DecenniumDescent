# Campfire Cleric review and release verification

[Unity Rules Engine Development Part 4](https://chatgpt.com/g/g-p-67f17555a8dc8191a2b5b81e6d8adc12-dungeon-crawler/c/6b208bf0-9720-83e9-8539-f15169e5a97b) reviewed the source and results on 29 December 2026 UTC.

The preliminary review accepted the rescue mechanism and requested a correction to older save behavior. The first build of the Cleric decision logic also affected d1. Both guides now select the new priorities only for m1. Eight independent d1 continuations started at the original opening saves. All 3,527 command rows agreed, allowing for the order of actors in 11 simultaneous HP fields after decoding. All eight complete terminal saves matched byte for byte.

GPT accepted the bounded TEST_ONLY Campfire Cleric increment. It verified the final archive hash, 26 staged source hashes, 32 trace hashes, the two guide corrections, legacy continuation, 50 strict replay records, the forged healing-gain rejection test and four actual seed 9 rescues. This was a review of the supplied materials. Codex ran the simulations, Unity and Windows checks. The review authorized a normal fast-forward including a separate evidence commit, conditional on matching source, fresh Windows startup and successful replays against the packaged assemblies.

| Item | Identifier |
| --- | --- |
| Implementation | [5cd870542](https://github.com/BordelonDevOps/DecenniumDescent/commit/5cd870542cbb4f3df1e3f57c667290b8f26acdc2) |
| Preliminary review archive SHA-256 | `d4567412b5cb0a15321510aa49440c0406f15c2f4ca1905ef87882da5baba6dc` |
| Final review archive SHA-256 | `1dd44aeaa0ee49a663b2e002c820b093b17fe0e063d749aef2fa15e391b693d6` |

## Windows qualification

Unity 6000.3.28f1 built a 64-bit Development Player with 0 errors and 0 warnings. The [build summary](BUILD_RESULT.json) identifies the scene, size and relative artifact location. [Compilation](UNITY_COMPILATION.json) records 653 source entries across nine assemblies, including the temporary Editor build helper in [drivers/build.cs.txt](drivers/build.cs.txt). The helper was removed after the build. The 21 modified non-test C# files match the Unity compilation inventory. The headless suite covers the two updated test sources. Three metadata files complete the 26-file manifest. Nine [combat log checks](DISCLOSURE.txt) passed.

The Windows executable was launched separately in batch mode with Direct3D 11, a dedicated timing slot and seed 9. It initialized the 3D scene with 11 frame batches and no restore marker or runtime exception. The first probe incorrectly expected a restore-only log line during a fresh start. The corrected probe checked frame output and the absence of that marker. [Startup](player-smoke.json) records that smoke test. The complete combat comparisons ran in Unity Editor Play Mode.

[Packaged assembly verification](windows/summary.json) used the compiled player Core, Persistence and LabModel DLLs in a separate PowerShell process. All 50 files matched byte for byte under full historical replay. The [Windows results](windows/strict.tsv) equal the [corrected headless results](replay/strict.tsv), including both HUD rescue saves and all 7,030 post-opening command rows across the sixteen terminal saves. See [packaged hashes](packaged.json). The executable and saves remain local.

## Interpretation and reproduction

The [source manifest](source.json) records hashes relative to engine. The five [authority hashes](authority.json) are relative to repository root. The governing procedures are [Battlefield Medic](../../../../DescentReviewChanges/ReviewBible/docs/mechanics/ANCESTRY_BACKGROUND_PLAYTEST.md#L162) and [healer's kit](../../../../DescentReviewChanges/ReviewBible/docs/mechanics/EQUIPMENT_ITEM_PROCEDURES.md#L13). Begin with a new ambush to use the m1 profile. A restored older d1 encounter deliberately retains its earlier options and automatic choices.

[Candidate traces](traces/candidate/) cover all eight original m1 Play Mode trials. Compare [spending](traces/spending/), [positioning](traces/position/) and the [previously retained d1 baseline](../2026-12-29-campfire-opening/traces/). The additional seed 9 confirmation omits the local save path line and strips trailing spaces. Verification drivers and strict replay tables retain original bytes for their hashes, including terminal tabs for empty fields. The [driver folder](drivers/) records the local verification scripts. These scripts depend on the original artifact layouts, isolated Editor projects and local save corpus.

A focused check from the engine directory is `pwsh -NoProfile -File tools/Test-Foundation.ps1 -CaseName campfire_medic_native`. Run the same command with `campfire_medic_controls` for the component and compatibility cases.
