# Lay on Hands 122 — retained-evidence and test-source review

**Disposition: NO CONFIRMED EVIDENCE BLOCKER IN THE BOUNDED INCREMENT.**

Candidate `56b1207120a2ab95647406ce339bbb467d756b9a`; published predecessor `211501602a37cbb6254b6c1e28435fd70eefb642`; final build `run-20261204T041553814Z-ad62bcbf`.

This reviewer independently inspected the packet's initial documents/concurrences, final and failed source archives, result records, incremental case records, terminal evidence, final binaries, actual save bytes and all four new test files. Only local JSON/ZIP/hash/diff/binary-header checks were executed. No supplied script, compiler, C# assembly, test, gameplay, semantic native decoder or replay was executed by this reviewer. The main reviewer owns the separate raw-Git/source-authority/manifest and runtime-mechanics audits.

## Compiler, failed candidate and binary consistency

Both compiler archives have 698 distinct entries, valid CRCs, and exact size/SHA256 agreement with all corresponding input-inventory entries:

| Candidate | Archive SHA256 | Retained outcome |
| --- | --- | --- |
| `inputs-20261204T041225303707Z` | `57d934f6212ba05acb4c968c0c7b3575d4d0eb06adf8bcf5f4f811d9b71577ed` | Compilation PASS; direct 0/1 FAIL; diagnostic 1/6 PASS with five genuine-route failures |
| `inputs-20261204T041551590387Z` | `3daea61bcfeb8fdce5fdbc2b8b0bf2233d5d9f2b4be770f00db5f2851c830406` | Fresh compilation and complete final selected qualification PASS |

A byte comparison of the two archives finds **exactly one changed source**, `Runtime/Core/CommandHistory.cs`: adding `p[6]!="lay-on-hands-v1"` to the pre-existing nine-field legacy advancement parsing condition. All 697 other source inputs, including the four new test files, are identical. The original direct failure and five diagnostic failures retain `InvalidResult`; the one earlier passing case is explicitly mechanical. Final evidence reruns every selected case; it does not transfer the old mechanical pass.

The frozen-Core parser diagnosis separately reports all three canonical payload modes rejected by the old advancement branch. Its Core hash matches the old diagnostic report's Core binding. The diagnosis is correctly labeled DTO/synthetic-receipt evidence, not additional gameplay or qualification. Its underlying interpretation is separately inspected by the main reviewer. Both failed reports' 698 source pins agree with the original inventory; the diagnostic selection/start/incremental results and runner pin agree.

All four final assembly files match stated sizes and SHA256 hashes:

| Assembly | Bytes | SHA256 |
| --- | ---: | --- |
| Core | 1,850,368 | `84459bd6da721445e7c559ac40947415521ee9a1e0d7f96e030e405e5ca488ee` |
| Persistence | 349,184 | `d92a56055e39d77c1a9bb372a4e940d03c2937e3667ded8e6d25446ef4ac0fac` |
| LabModel | 4,349,440 | `c9d1de649d26fc6581970fa5a82b9b1c7a983c834f0ce3e60f0b5988c260bb18` |
| HeadlessTests | 4,577,280 | `27bd262a2b42cf5fe8b5a8ac4b1bd184020c0b5ec4ade4fa75ae54325a167fd8` |

Every final direct/focused/compatibility report binds the same final 698-source inventory. Focused and compatibility start/result records bind these same four assemblies. Their runner hash matches the supplied `Run-Focused.ps1` bytes; that script was not run by this reviewer.

## Counts and terminal reconciliation

| Selection | Result | Retained terminal |
| --- | --- | --- |
| Direct build case | 1/1 PASS, included in focused | chunk `239cf6`, exit 0 |
| Focused | 7/7 distinct PASS | chunk `9d5694`, exit 0 |
| Affected compatibility | 14/14 distinct PASS | chunk `95f9a9`, exit 0 |
| Accepted older saved bytes | 36/36 PASS | chunk `91f61e`, exit 0 |
| Static package | PASS | chunk `3389e3`, exit 0 |
| Compiled source bindings | 34 PASS | chunk `9dd4a0`, exit 0 |

The seven focused and fourteen compatibility names are disjoint: **21 unique selected cases**, not22. Both `started.json` selections agree exactly with `results.json` and `cases.jsonl`; all individual results pass. Focused completion is recorded at `2026-12-04T04:18:21.2610447Z`; compatibility at `04:18:16.7963844Z`. Actual captured terminal records match these final selections. This is inspected retained execution evidence, not fresh process observation by this reviewer.

The compatibility selection covers affected source roster/melee, healing/Mercy, Ground and Invocation behaviors plus two existing Corrupted rules. It is accurately described as affected compatibility rather than the complete1,813-case suite. The one separately pinned resource authority is not miscounted as a thirty-fifth compiled source binding.

## Saves and complete paths

All **25 indexed final saved artifacts** match their declared lengths and SHA256 values. They consist of15 focused outputs,9 compatibility outputs and1 direct-case output. They are not25 independent genuine histories. All30 indexed retained reports/logs/control texts also match their declared bytes/hashes.

Each complete-path group contains five byte-identical final files:

| Scenario | Commands / final revision / receipts | Bytes | SHA256 |
| --- | ---: | ---: | --- |
| Dying | 77 | 131,073 | `78fc82d1741f9049807dc5d8e40976dad508440640f42ddf05ac0a54c862e618` |
| Stable | 57 | 127,396 | `ed0939c3b805ddc8daf5660cad1a7819912f6c541b46f48d0c79736814109185` |

An independent bounded header/receipt parser verifies all ten finals as DDF1/wire122 with ten actors, the stated revision, contiguous receipt revisions1–77 or1–57, and valid trailing SHA256 payload checksums. This does not substitute for native semantic restoration. The source test itself performs all five modes: fresh genesis, strict-restored genesis, strict-restored actual pending knockout, exact retry after every recorded command, and restore after every command; each compares final canonical bytes against the original completed route.

The **36 accepted older input files** independently match reported original/current-codec hashes and actual wire headers. Distribution: wire105×1,114×1,29×4,117×5,118×5,119×10,120×5,121×5. The final five121 inputs are the previously accepted Invocation outputs. These are retained byte-roundtrip checks, not a new execution of every older campaign. The new integrity test also verifies separate117–121 factories and rejection of a122 history by those older policies.

## What the tests establish

All four new test files and their used native-commit/read/reject helpers were read. The seven case meanings agree with the documentation:

- **Elected points, caps and zero:** an actual Heavy Blow injures the Cleric. Subsequent actual Paladin turns pay elected1/2/3/4/4 pool points, retain full elected cost despite caps, reach a positive capped recovery and then zero gain, leave RP/RNG/time unchanged, create typed Mercy only for positive original gain, and create no Cleric/Ground/Radiance/Faith healing records.
- **Real cross-producer allowance:** separate actual Paladin and Cleric turns in one calendar round execute Lay on Hands followed by paid Rite or paid Invocation. Both later healing events have positive gain but do not refresh the already consumed Mercy allowance. This improves on the previous Invocation component-only extra-Action control; no unearned Action is inserted in these new histories.
- **Touch/authority/pool exhaustion:** healing and cleansing reject with both hands occupied; actual longsword stow creates the usable-hand context. Discovery/query/assessment agree without canonical mutation, enumerate self/nearby Cleric elections, and preserve exact Action/pool costs. Invalid counts, unavailable disease mode, out-of-contact/unknown targets, missing caster/recipient authority, same-ID conflict and current authority before matching retry reject atomically. Five actual full-HP uses exhaust20points; a later ready Action cannot spend a nonexistent remaining point.
- **Living nonally:** actual enemy movement creates contact and an explicitly expanded current host grant authorizes that recipient. A paid one-point use on the full-HP enemy commits with **zero actual HP gain**, no Mercy, byte-stable strict restore and exact retry; removing current recipient authority denies retry. This demonstrates eligibility independent of ally status, not a positive-gain enemy-healing witness.
- **Dying/Stable continuation:** two actual critical Heavy Blows, genuine pending KO and the selected native recovery outcome create each state. The Dying route includes an actual intervening death save with failures. Paid4-point healing plus Mercy produces5HP, resets death-save/stability state while preserving Prone, linked injuries and dropped equipment. Actual standing, mace pickup and a continued Cleric melee attack follow. The initial RNG seed is selected before gameplay; life, resources and receipt history are not patched.
- **Mechanical components:** eligible/suppressed/protected Poisoned, Corrupted and Dead states are deliberately arranged copies passed to the component resolver. They demonstrate the separate5-point cure, no HP/Mercy trigger for cure mode, independently reduced ordinary/Mercy recovery, and Dead refusal. They do not establish a genuine122 poison/Corrupted/Dead producer, supported campaign or disease/save mechanism.
- **Eight integrity controls:** missing history, refunded pool, wrong payment predecessor, substituted recipient, missing Mercy, producer-kind relabeling, forged Poisoned cure and unsupported disease history reject. The helper accepts rejection at record construction, codec or selected-policy restore; it does not claim every malformed value reached replay. The genuine baseline remains unchanged.

The ordinary successful-command helper queries and assesses before execution and checks unchanged canonical bytes. Rejection helpers check actual rejection and unchanged state. These support the claimed read-purity/rollback checks; they are not an exhaustive transitive purity or all-observer audit.

## Static-review disclosure and limits

The three supplied static reports disclose their authorship/scope and do not claim independent execution. The initial Core/Persistence review explicitly records missing the parser fallthrough and adds a source-bound correction note; it does not conceal the earlier false-negative review. All25 reviewed C# source-file occurrences available in the compiler extraction match their current report pins. External accepted-review documents and metadata are handled by the main reviewer's broader Git/manifest verification.

No contradiction was found between the retained qualification and the bounded source/API/touch concurrence. Disease/save remains explicitly unavailable. Positive Poisoned cure, Corrupted and Dead component evidence remains mechanical; genuine Thief preparation→poison→positive Cleric cure is still required before full-fight qualification and is not replaced by Paladin cleansing. No new rest/refill, broader physical-contact map, genuine source condition producer, Merciful Smite/Blessing, full fight, ambush/initiative, Unity, full regression, production or whole-engine completion is established here. Prior accepted qualifications remain separate and preserved.
