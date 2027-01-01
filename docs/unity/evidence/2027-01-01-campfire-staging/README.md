# Campfire Ambush | Build08 S1

Engine parent `d80d87bd099ffa7041f06c92431c18be963e8e49` (Build07 Q3). This qualification covers the TEST_ONLY Campfire scenario. It includes changes to shared Core and Persistence. There is no promotion of rules, content or authority. The Unity presentation, movement speed, frame pacing settings, graphics, AI and encounter rules did not change.

[Source inventory](source.json) SHA-256 `6ac26f8dbf343e42294d7f16b0b39ffd3b7088bf30f1ef18fa27678842f70497`. The nine-file full-index diff against the parent has SHA-256 `d3940f2682e4a9b3f11e4322d118cfd2ed326b837820772fe8433354b17ab5b8`.

## What changed

- During staging, discovery built equipment choices and declarations again for the secondary clock grant. The ordinary approach path now requests its clock candidates directly while preserving their order and individual assessments. The general paths remain available for poison preparation, pending work and secured states.
- Every inventory authorization used to clone the full snapshot for each candidate. The internal Campfire options reader can now share one separate, detached claims view during its synchronous read. Command shape, principal, current grants, required owners, receipt checks and native eligibility still run per request. The view is scoped to the read and cleared on exit. Submission and public assessment retain their existing behavior.
- **Maintenance requirement.** Only the reviewed, sealed TestOnlySharedWorldPolicy opts in to IReadOnlyCampfireClaimsV1. Neither that provider nor any helper it calls may mutate the supplied snapshot, retain it or expose its mutable contents. This is an internal contract on code, without a deeply immutable snapshot type. Recheck all claim paths on change or remove the opt-in. Unmarked providers keep individual copies. The current source review found no write or retention in the inspected claim paths. It was not a formal proof.
- The DDJ1 reader reuses short text storage within each reader and still requires exact byte counts and strict UTF-8. Canonical comparisons bound the writer's initial capacity hint using the existing bytes. There is no change to validation, serialization format, replay order or history length. The buffers do not persist across operations.

## Fresh Unity movement trials

Two new control runs and two candidate runs used the same seed 1 driver and the same six ordinary staging routes per run. The [staging comparison](play-mode/comparison-staging-s1b.json) measures from MoveToCell after preview, in isolated Editor Play Mode. First movement means a displacement greater than 0.01 world units. The earlier payment check uses 0.0001 world units. The visible cell is the HUD revision, which can follow the committed movement. There are 12 starts per build, so nearest-rank p95 equals the slowest start. Each column gives median / p95 / worst in milliseconds.

| Ordinary staging | Build07 | Build08 |
| --- | ---: | ---: |
| First foot displacement | 142.83 / 208.40 / 208.40 | 128.57 / 150.61 / 150.61 |
| First character translation | 360.62 / 467.88 / 467.88 | 253.55 / 417.18 / 417.18 |
| First cell shown on HUD | 404.06 / 704.66 / 704.66 | 280.30 / 334.06 / 334.06 |
| Frame time during movement | 11.80 / 22.12 / 123.77 | 11.74 / 16.60 / 72.63 |
| All route frames including settling | 11.80 / 21.23 / 123.77 | 11.74 / 16.22 / 72.63 |

- The median first translation per run was 385 and 323 ms on the controls, 255 and 233 ms on S1. The Soldier went from 408 to 252 ms across his two attempts. The 482 ms stationary gap during his first control route did not recur, including on the second control. In motion, 22 of 5,222 control frames exceeded 50 ms and four exceeded 100 ms. Two of 5,266 candidate frames exceeded 50 ms and none exceeded 100 ms.
- The reversing Thief still took 416 ms to translate on average after the turn request, down from 455 ms. The Cleric took 258 ms versus 247 ms. In the two separate tactical moves, the median rose from 147 to 165 ms (individual control starts 130 and 165, candidate 161 and 170). Each stopped at (6, 9) for the mandatory r146 reaction. Cold start, explicit cancellation and tactical movement are excluded from the six-route staging figures. Two observations per route are insufficient to infer a stable per-class change.
- Both candidate runs passed 30 assertions apiece and each of their nine saves matched the control bytes. All ordinary routes reached every bend in order with no unpaid translation and no observed stationary interval between movements. [Transform checks](play-mode/routes.json) also include foot and settling samples. These are position proxies, without physical contact sensing.
- Separate diagnostic controls covered [delayed work and duplicate reports](controls/s1Gate/summary.json), [errors, handoff, cancellation and reaction stops](controls/s1Edge/summary.json), [sight, HP and delayed fire effects](controls/s1Sight/summary.json) and [HUD behavior](controls/comparison-s1Hud.json). The first prior-worker opportunity had no previous worker. Later ones exercised actual old workers. The HUD comparison covered 85 matching rows, all party selections, legal targeting and cancellation, pending responses and 44 consecutive publications using automated UI Toolkit input.

## Full Unity fight on seed 1

Two separate [Editor fights](combat/comparison-s1fight.json) used the same driver. Each started with a fresh encounter, followed 124 legal preparation receipts, switched on Auto Party through the HUD, selected the two Paladin opening options and resumed Auto. Both ended in victory in round 16. The Paladin dropped at r444 and the Cleric used Trauma Response at r455. The Paladin, Cleric, Soldier and Thief finished at 16, 25, 40 and 35 HP. All six Deep Dwarves were dead.

The 508 observed commands (r125 through r632), turn order, targets, pending responses, RNG and party positions and HP matched at every recorded revision. The opening and terminal saves matched byte for byte. A strict terminal load and an independent replay from fresh state using player receipts and newly computed enemy moves reproduced the terminal bytes. Terminal SHA-256 was `59b6f9653a9473c9145fc6ea162157c45331c00a10d63d910d210577606409a3`.

The [frame comparison](combat/frame-comparison.json) reports median / p95 / worst in milliseconds unless a row specifies counts. The enemy-active sample counts every frame where a dwarf is the displayed active actor. The publication sample instead uses the frame interval immediately following each of 211 enemy command publications, verifying the revision for each one. A command can change the active actor, so these populations differ. Command times include work on a background thread and do not measure how long rendering froze.

| Measure | Build07 | Build08 |
| --- | ---: | ---: |
| Time to victory, seconds | 372.18 | 374.34 |
| Time to last commit, seconds | 371.00 | 373.15 |
| All captured frames | 11.45 / 18.49 / 249.49 | 11.31 / 17.83 / 149.72 |
| All frames over 100 / 250 ms, count | 10 / 0 | 2 / 0 |
| Enemy active | 11.48 / 19.19 / 249.49 | 11.34 / 18.07 / 143.35 |
| Enemy active over 100 / 250 ms, count | 6 / 0 | 1 / 0 |
| Enemy publication frame | 32.95 / 61.33 / 123.27 | 37.07 / 57.04 / 90.05 |
| Enemy publication over 100 / 250 ms, count | 2 / 0 | 0 / 0 |
| Enemy UI work | 12.40 / 24.80 / 38.40 | 13.40 / 27.30 / 62.30 |
| Enemy option preparation | 1.80 / 107.70 / 439.20 | 2.30 / 90.60 / 441.20 |
| Enemy command execution | 175.30 / 274.30 / 435.10 | 192.60 / 338.20 / 517.60 |
| Enemy command through publication | 205.30 / 373.40 / 604.90 | 229.90 / 392.60 / 809.20 |

The [long frame counts](combat/tails.json) are mixed. The number of frames over 50 ms fell from 107 to 91 and over 100 ms from ten to two. The remaining two occurred outside publication at r142 and r203. The all-frame count over 33 ms rose from 472 to 506. Across all 508 publications the frame median rose from 33.11 to 37.30 ms, p95 fell from 61.33 to 57.46 ms and worst fell from 123.27 to 90.05 ms. From r430 on, publication frames over 50 ms increased from 17 to 41 while other frames over 50 ms fell from 13 to 10. The late publication median went from 35.59 to 42.06 ms. Summing the time in excess of 50 ms per frame across the whole fight gives 2,208 ms versus 1,102 ms. In the late publication group alone the excess rose from 320 to 352 ms. This remains a noticeable late-game cost.

Enemy command through publication was slower on this run, especially late. The longest candidate wait followed dwarf 06 ending its turn at r494 (517.6 ms command, 216.8 ms preparing options, 62.3 ms UI, 809.2 ms total including handoff). The worst enemy options time occurred after EndRegularTurn at r150 on both builds, 439.2 versus 441.2 ms. Party options median / p95 improved from 70.6 / 214.4 to 52.1 / 156.1 ms. The data support fewer severe frame hitches and faster ordinary staging. A general increase in enemy turn speed is unproven. The two runs were separated in time on a shared host.

The 3D fight ran in automated Unity Editor Play Mode at normal pacing in a separate process. There were no concurrent Unity builds during the timed runs. The below-normal priority C# test process had finished before the candidate fight. These measurements do not cover controller input latency, a standalone Windows playthrough or additional fresh seeds.

## Instrumented early combat

The [paired profile](profile/comparison-early-b08p1.json) is separate from the main fight. It records the same 86 publications at r125 through r210 on both builds. The sum of Unity's allocation-in-frame samples was 1,631.85 versus 1,431.38 MB. Both runs recorded 10 collections. Total GC.Collect marker time rose from 190.99 to 204.48 ms and incremental marker time from 561.59 to 568.52 ms. These counters can overlap.

Publication frame median / p95 / maximum went from 37.38 / 59.45 / 76.89 to 36.60 / 54.34 / 115.58 ms. The slowest S1 frame included 88 ms between camera callbacks. The longest frame outside publication fell from 164.88 to 82.01 ms, but both runs had five such frames above 50 ms. The long pauses seen near r135, r157 and r176 in the prior full fight did not repeat at the same magnitude even on the instrumented control. Attribution to a particular collector, camera or command would be speculative.

In the instrumented setup the Thief moved later (287 to 367 ms) and his first HUD cell changed later (359 to 494 ms). The Cleric moved a little earlier (263 to 255 ms), with the HUD changing at 299 versus 303 ms. Keep these individual observations separate from the uninstrumented repeated staging measurements.

## Mechanics, authority and persistence checks

- The [ordered comparison](discovery/comparison.json) exercised 103 states, 412 actor reads, 8,411 options, 6,472 cards, 99 commits and 35 steps per build. The paired traces covered setup, poison, pending work, interruption, continuation and the clock pass. Command identities, costs encoded in requests, endpoints, denial details, descriptions and ordering matched. Reads preserved the save bytes and reloading the endpoints reproduced the options.
- The 75 measured post-setup reads allocated 267,965,608 versus 121,495,304 managed bytes on the calling thread, down 54.66%. The 35 reads in transit fell 67.25% and the 35 reads after clock advancement fell 46.31%. The slowest post-clock read increased from 283 to 465 ms on the shared machine. These are headless timings.
- [Same-binary control](discovery/batch/comparison.json) compared the original bridge (False) with the scoped bridge (True) using identical candidates and authority. Five nonempty fixtures, two warm-ups each, 20 measured batches per bridge and 16,248 candidate assessments per side reduced calling-thread allocations from 293,657,656 to 151,173,056 bytes. Median batch time went from 369 to 199 ms. [Authority checks](authority/claims5/claims.json) covered nine groups including missing grants, duplicate and conflicting requests, stale observations, wrong principals, mutation attempts, escaped delegates, exceptions and interleaving. The unmarked test provider saw 34 distinct inputs. See the [method and harness corrections](encoder/METHOD.md).
- The [isolated DDJ1 comparison](encoder/summary.json) used the parent assemblies and a codec-only overlay in ABBA order, with seven fixtures including legacy, 28 malformed variants, short reads, UTF-8 and segment boundaries. Across 72 framed calls per operation per side, median Decode allocations went from 6,146,372 to 5,114,632 bytes and predecessor comparison from 1,557,272 to 872,964. The median times went from 28.08 to 24.61 ms and 3.28 to 3.10 ms. The maxima rose from 64.84 to 89.58 ms and 6.15 to 24.46 ms. Median Encode time rose from 15.60 to 17.91 ms. Process-wide Decode pause totals rose from 181 to 199 ms. The results support lower allocations without guaranteeing shorter pauses.
- [Corrected attribution](encoder/corrected-profile.json) restores preflight and validation window totals from the earlier scratch profile. The prior script consumed iterators while counting the samples. The restored totals are 126,528 µs and 27,053,960 bytes for preflight, 493,769 µs and 76,263,024 bytes for validation windows. The underlying historical samples are unchanged.
- The [full candidate long-history test](encoder/long.log) reached seed 9 revision 1079 after 513 starts and 51 mercy choices and continued through start 514 at r1080. [Compilation and test inventory](validation.json) covers 886 shared inputs and 67 passing focused tests plus 1,889 package inputs and 19 static checks. This is a targeted regression selection.

## Windows and reproduction

The [Windows development player](windows/windows.json) was rebuilt in Unity 6000.3.28f1 for x86-64 with Mono. The build completed with no errors or warnings. [Compiled source inventory](windows/compiled-source.json) covers 670 C# paths. The fresh [seed 1](windows/smoke-1.json) and [seed 14](windows/smoke.json) startup checks used separate data and no existing encounter. The local fresh seed 1 shortcut uses the [recorded launch arguments](windows/shortcut.json).

The [strict replay panel](windows/recent/summary.json) used the Windows managed assemblies under the .NET harness. All 31 DDJ1 fixtures across seeds 1, 2, 3, 4, 9, 14, 19 and 816 reproduced the original bytes. The checks covered 8,343 receipts and 5,099 rows, including two saves past 256 starts. Four additional [HUD saves](windows/hud.json) and [nine disclosure checks](windows/DISCLOSURE.txt) passed. The full live simulation ran in Unity Editor Play Mode. These Windows checks establish startup and compatibility, without a separate standalone frame-rate measurement.

Run the following with Python 3 from this evidence directory. These commands work with the retained text files.

```text
python play-mode/recalculate.py
python combat/intervals.py
python combat/tails.py
```

The [Unity inventory](unity-runs-s1.json) binds the trial overlays, probes and results to the [control source comparison](b08-source-control.json). The route and battle probes live only in isolated scratch projects. Script copies in this directory preserve the experiment, with the original trial names and expected layout. Full reruns require Unity, the matching package checkout, a disposable project and raw inputs. Use the existing [Build07 reproduction notes](../2027-01-01-campfire-responsiveness/README.md) for the base project layout. Put launchers next to the scratch project P, project.template, cold-stage.tsv, source overlays and probes. Use a fresh product per trial, pass a unique name and the appropriate source directory, and keep artificial holds and profiler additions out of ordinary movement and battle trials.

Raw saves, binaries, editor logs, large per-character frame dumps and screenshots stay outside Git. The frame intervals, selected shield windows, route samples, timing reports and hashes are retained here. The isolated Editor recorded a SearchDatabase startup diagnostic also seen on the control. Gameplay and replay checks continued to their terminal assertions. Timing samples on this shared host are descriptive. They include no controlled physical mouse latency test or cross-hardware guarantee.
