# Campfire Ambush · Soldier turns and save restoration

**Accepted for source134 Campfire TEST_ONLY with performance limits.** GPT and Codex agree on the [bounded disposition](ACCEPTANCE.json) for `dd22f2f286d9ae78a938843db6548c499f817cd4` and `0b265e7332ba03ab8428e483fca88ce6994a5d4b` on [the previous delivery](../2026-12-14-campfire-performance-and-victory/README.md) at `721173fc35ce67eb2b3715e98c2ab4f718a8ec6d`. This directory adds evidence only. Production and general engine qualification remain open.

## Windows results

Times in milliseconds on the same round 20 save, revision 545. A transition ends when the next choices have been published. The first column uses the [prior Windows run](../2026-12-14-campfire-performance-and-victory/WINDOWS.json). [Intermediate measurements](INTERIM_WINDOWS.json) include the first build's misses. [Final measurements](WINDOWS.json) include the raw commands and all five repeats.

| Measurement | Previous | First build | Final | Proposed limit |
|---|---:|---:|---:|---:|
| First restore in a new process | 16045.7 | 4844.2 | **4172.4** | 4000 |
| Median repeated restore | — | 4209.8 | **3232.4** | 4000 |
| Soldier options on turn entry, r552 | 954.8 | 191.2 | 144.0 | 250 |
| Soldier options after Focused, r553 | 942.9 | 180.5 | 137.8 | 250 |
| Soldier options after Sniper Shot, r554 | 783.1 | 159.9 | 76.3 | 250 |
| Transition into Soldier turn | 1286.6 | 500.9 | 429.0 | 500 |
| Transition after Focused | 1251.7 | 452.4 | 382.0 | 500 |
| Transition after Sniper Shot | 1057.7 | 530.9 | 367.1 | 500 |
| All transitions, 95th percentile | 1251.7 | 500.9 | 429.0 | 500 |

**Two goals remain unmet.** The first restore took 172.4 ms longer than the four-second objective. The 429.0 ms 95th percentile exceeded the original 250 ms aspiration. All 23 transitions finished within 464.9 ms, with a median of 314.6 ms. Input stays gated until command execution and option preparation finish. The maximum Unity end-of-frame acknowledgment was 17.4 ms, a proxy for feedback that excludes hardware click-to-photon latency. No Update gap over 100 ms was logged during the measured command sequence.

The sample covers one first-process load, 23 consecutive commits and five repeat loads in a single Windows x64 Development player. Repeats ranged from 3159.0 to 3246.1 ms. Percentiles use nearest rank. The machine had an i5-4590, four logical processors, 16 GB RAM and a Samsung 870 EVO SSD. Unity Editor stayed open. There was no OS cache flush or controlled hardware-load comparison. These numbers characterize this route on this machine only.

## What changed

The [diagnostic sample](DIAGNOSTIC.json) identified repeated observation refresh during strict reconstruction. Its instrumented headless times include overhead. The final build resolves observer inputs once per refresh, uses exact geometry for eligible rays and Overwatch footprints, and records a visible endpoint directly when only the last sighting matters. Entry detection retains its separate sweep. Soldier discovery avoids a redundant approach-clock query in local combat and skips impossible Overwatch placements after the bonus action is spent. The range test uses both coordinate extremes of the zone. These changes leave external reconstruction, command validation, encounter rules and save encoding intact.

## Verification

- [Source hashes](SOURCE.json), [headless compilation and ownership case](HEADLESS.json), [ten focused regressions](REGRESSIONS.json), [three Overwatch checks](OVERWATCH.json), [static package checks](PACKAGE.json), [Unity compilation](UNITY_COMPILATION.json), [build](BUILD_RESULT.json) and [307 player file hashes](PLAYER_MANIFEST.json) identify the final candidate. Unity 6000.3.28f1 reported zero build errors and warnings. The earlier build has separate files prefixed `INTERIM_`. The wider unrelated suite was outside this pass.
- [Geometry](GEOMETRY.json) compared 40,370 rays, 29,608 footprints and 29,615 range checks. [Breakpoint](BREAKPOINTS.json) comparisons covered 7,312 sequences and 33,994 exact parameters. [Sight refresh](SIGHT.json) covers 44 comparisons. [Path sight](PATH.json) covers 80 detached probes, one full and half step along each cardinal direction for each actor at r79. The ordered digests include all eleven knowledge fields. Geometry probes establish equality without admitting synthetic moves.
- [Soldier discovery](OPTIONS.json) compared ordered command IDs, fingerprints, cards and canonical before/after hashes at 24 revisions. Six independent late runs and one early session preserved the projections, including 47, 57 and 11 options at r552–554. Files ending in `_BASE.json` retain the corresponding references. [Isolation](ISOLATION.json) and [historical checks](HISTORIC.json) cover earlier saves, retries, stale inputs, terminal lock and rejection of altered state with a valid checksum. The internal reader still relies on its audited consumers.
- The [568-command replay](REPLAY.csv) from initial state matches `baseline-victory.csv` in the [earlier archive](../2026-12-14-campfire-performance-and-victory/REPLAY.zip) byte for byte. Every receipt, clock, RNG and canonical digest agreed. The terminal save SHA-256 is `4de79deb40863b387b7fb803815d3d6abc4bac224dd204416060be3a63d1a03e`.
- [GPT consultations](REVIEW.json) and [final acceptance](ACCEPTANCE.json) preserve the exchanges in Unity Rules Engine Development Part 4. GPT reviewed supplied excerpts, results and timing records. Codex ran the executable and computed the hashes locally. GPT did not independently run or hash the build.

## Reproducing the checks

Use PowerShell 7 from the repository root. Run `pwsh -File engine/tools/Test-Foundation.ps1 -CaseName campfire_verified_prefix_ownership_retries_and_strict_restore`. Use the reported run directory as `-CompiledRun` for each [performance tool](../../../../engine/tools/CampfirePerformance) in a fresh process. Use `Test-CampfireGeometry.ps1` with a fresh `-OutputPath` and run `Test-CampfireBreakpoints.ps1`. For `Test-CampfireSightRefresh.ps1` and `Test-SoldierOptions.ps1`, create the reference with prior assemblies and supply that report as `-Baseline` on the final run. Extract the linked archive into a scratch directory. Run [Compare-PathSight.ps1](Compare-PathSight.ps1) for each build with `-Save` pointing at `r79.ddsave` and a separate `-OutputFile`. Run `Replay-Victory.ps1` with `-Mode VerifiedPrefix`, `-Terminal` pointing at `r568.ddsave` and a new `-Transcript`. Compare bytes with the archived baseline.

For the Windows run use `-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -campfireTiming` and the isolated timing slot. The archived `r545.ddsave` SHA-256 is `3bd771b1ca40afc19db25e4d9c21d3785508ca5f1aa9e5fa291dd6aedf2f361f`. Load once from preparation. Follow the [recorded actions](../2026-12-14-campfire-performance-and-victory/PLAYER_ACTIONS.tsv) with automatic enemy turns. Fifteen player commands and eight automatic commands reached round 21 Victory. The Cleric reduced Deep Dwarf 3 to 12 HP. The Soldier chose Focused and fired Sniper Shot, leaving 1 HP and three loaded bolts with ten in reserve. The projectile and piercing text appeared, with the feedback close to the overhead label. The Paladin finished the fight. The result showed Paladin 31/40, Soldier 40/40, Cleric Dying and Thief Fallen. Load the same save once from Victory and four more times from the menu.
