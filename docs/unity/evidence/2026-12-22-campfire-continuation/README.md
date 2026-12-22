# Campfire combat continuation

Development build of the TEST_ONLY Campfire Ambush, branch `Engine`. Implementation [2a5efecca](https://github.com/BordelonDevOps/DecenniumDescent/commit/2a5efecca730ae516932c6aab0ea4083127dfa7f) descends from [80953f924](https://github.com/BordelonDevOps/DecenniumDescent/commit/80953f9245158674ba883aa7539d7013a2fd86c1). The scope is combat history and its save path. No changes to classes, enemy tactics, attack formulas, dice, encounter geometry or production authority.

## Player controls

- A new ambush starts on the continuation profile. **Save** uses `campfire-continuation-v1.ddsave`. **Load** prefers that slot.
- **Load previous version** opens the previous completion slot when present. The preceding coordinated version (a9) also loads when no new save exists. Restoring an older profile preserves its rules.
- For a9, use **Continue in new slot** from the menu or **Continue fight** at its old pause. The old file remains untouched. Use **Save** to write the continued fight. Other historical profiles retain their own limits and cannot use this conversion.

## What happened on seed 9

| Play path | Determinism check | Outcome |
|---|---|---|
| [Original coordinated encounter](traces/historical9.tsv) | Reproduced all 642 recorded combat rows through revision 769, 254 starts, RNG 2605641804 | Paused at round 26 |
| [Continue the original](traces/proof9.tsv) | Recreated from zero, continued the saved position, and separately submitted all 769 commands to a fresh continuation policy. The three paths produced identical bytes at the fork and on all 65 following transitions. Reloaded again at 255 starts. | Defeat in round 29 at revision 834, 284 starts |
| [Start fresh](traces/fresh9.tsv) | 614 original combat rows through revision 741. Restored at 741 and again at 798. The same choices, rolls and bytes on 68 paired transitions. | Defeat in round 27 at revision 809, 264 starts |
| [Earlier tactical profile](traces/stage8-compat14.tsv) | Seed 14 reproduced the previously accepted terminal save hash at revision 497 | Victory |

The old movement check reserved room for a possible chain of reactions. With 10 actors it budgeted 11 steps and 99 offers. At revision 741 the receipt check needed 741 + 1 + 3 × 99 = 1,039 entries against 1,017 available before exit. A fresh continuation now permits the main watch to step at revision 742. Replaying the old decision to end the turn is still legal. Determinism compares identical commands under a known profile.

From the saved pause the relief guard advanced immediately at revision 770. The Thief counterattacked at 809 and repositioned at 810. The relief guard downed the Thief at 822, the main watch struck at 833, and the engine ended the encounter at 834. Dwarves 2 and 5 survived both runs. Neither fight required manual overrides or a forced ending. The offline test watchdog fails an unresolved run.

## Persistence boundary

The j1 content fingerprint binds the prior coordinated rules and the versioned DDJ1 envelope. The complete canonical wire-134 payload includes every receipt, principal, command identity, turn start and gameplay ledger. Segments carry at most 65,536 bytes. Their ordered lengths and chained SHA-256 digests detect corruption. The file reader verifies the whole chain before interpreting counts. A digest supplies no gameplay authority. The session validates the full policy replay from genesis. Each verified append checks its own predecessor.

Explicit continuation validates the original under its original policy, rebinds only profile identity and condition journal scope, replays in the successor, and checks the reverse binding against the original bytes. The original file, in-memory session and history remain available. Original profiles keep their existing byte layouts and bounds. The continuation removes fixed aggregate combat ceilings while preserving per-action, roster, ammunition, setup and response rules.

This is a full-history save. Size and replay time grow with the encounter. Arrays, memory, disk and the existing byte-array API still impose physical limits. The segmented reader rejects files larger than the signed length supported by the writer. There is no history eviction, revision reset or promise of constant-time restore.

## Verification

- [Verification manifest](VERIFICATION.json) records source hashes, scoped tests, package checks and compilation. The long waiting test used real commands to reach 513 starts, 1,079 receipts and 51 Mercy selections. After strict restore, a duplicate returned its original revision, a conflict failed, revoked access failed, and the next turn matched at 514 starts and 1,080 receipts. This waiting test is separate from the two completed battles.
- Tests cover missing, repeated, swapped, shortened, altered and trailing frames, wrong envelope, invalid counts, reordered receipt revision, noncanonical clock, wrong seed, changed RNG with valid framing, unauthorized conversion, and legacy bounds.
- [Recovery on isolated copies](RECOVERY.json) rejected a cross-profile write and rejected loading or overwriting a damaged final segment. Recovery verified the previous revision 769 by policy replay and preserved the damaged bytes separately.
- [Editor Play Mode](PLAY_MODE.txt) exercised the live scene in batch mode with temporary probe files. It verified a separate slot, restored a pending Soldier Overwatch shot and fired it once, clicked **Continue fight**, saved and strictly reloaded at revision 770 and advanced to 771. The seed 9 probe supplies the matching seed explicitly. The regular scene still defaults to seed 1. All file writes used isolated generated saves.
- [Windows build](WINDOWS.json) covers the Windows x64 development build and its packaged managed assemblies loaded in a fresh PowerShell process. [Continuation](traces/windows-proof9.tsv) and [fresh play](traces/windows-fresh9.tsv) match the corresponding headless combat rows excluding elapsed times, including terminal hashes. No claim of manual Windows input testing, full regression coverage or production readiness.
- [Measurements](MEASUREMENTS.json) are individual warm-process native observations. The converted save grew from 322,837 bytes at the pause to 337,664 at defeat. The latter restored in 1,335 ms in the native harness. The recorded process peak includes PowerShell and the runtime. These figures exclude scene startup, rendering and UI delays.

## Reproduce

Run the foundation tools from `engine` with the two registered cases `campfire_continuation_integrity` and `campfire_continuation_long_history`. Copy the [probe sources](probes/) to `engine/artifacts/continuity`, removing the final `.txt` on PowerShell and list files only. With the historical build, run `run.ps1` in Baseline mode named `historical9`. With the candidate assemblies run Proof named `proof9` and Fresh named `fresh9`, specifying `-PriorSave artifacts/continuity/historical9.ddsave`. The scripts require the corresponding compiled run paths and the committed tactical traces. Use separate output names for repeat runs. The Unity runner uses a local Windows Editor installation. It removes only its own temporary probe source. No player binaries or generated saves are tracked here.
