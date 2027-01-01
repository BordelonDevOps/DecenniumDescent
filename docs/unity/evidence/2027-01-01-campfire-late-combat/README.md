# Campfire Ambush | Build09 J1

This is a performance change to the TEST_ONLY Campfire encounter on Engine. Its parent is [Build08](../2027-01-01-campfire-staging/README.md) at `37f6897ae8da83d566384051c88b47bde395bcec`. The [eight-file inventory](source.json) has SHA-256 `6fe4bc1d422a9a82fcac40f0f2019db13cb89353c59a16947e7e743cc8589a62`. The full-index patch has SHA-256 `35241cd4e59227a9c497287a59c8cd64567da2a34b2726556250e61f21a2b214`.

GPT requested new matched Unity comparisons on the same host. Suggested targets were under 200 ms median and 300 ms p95 for enemy command through publication, fewer than 17 late publication frames over 50 ms and under 150 ms median for the tactical start. The published Build08 values were 229.9 / 392.6 ms, 41 frames and 165.43 ms. The primary comparisons below use fresh Build08 controls. Raw samples and adverse results are part of the evidence.

## Changes and boundaries

- The HUD now reorders visible initiative buttons by actor instead of destroying a suffix when the leader changes. Each update still evaluates sight, position in the order, HP at impact, response and active state. The click handler verifies attachment, current snapshot, availability and visibility again. Resource badges and the passive waiting label stay attached when compatible. Executable turn buttons are recreated from current native options.
- HP logging skips sight queries only for actors without a reportable HP loss, healing, temporary HP loss or death. Both sight checks remain for reportable changes. Actor placement first requires the existing display test. For enemies in approach that requires local direct sight. It resolves the exact point through the same WorldPositionResolver that supplies the direct-sight entries in KnownLocations. The health flag consumes that same result synchronously. No remembered coordinate authorizes a reveal. The separate briefing and fire rules remain intact.
- For every committed action including tactical steps and enemy turns, the simulation now copies mutable receipt rows into exactly sized arrays. A newly created append row still passes through detached verification and commitment. CommandReceipt.Copy must include any future fields. A preflight check found a mismatch in the exception for a malformed null array in the first draft. The reviewed change explicitly retains ArgumentNullException. No Unity candidate trial used the earlier draft.
- During approach validation, a linear scan proves that revisions run in order from one without gaps. Only then can a lookup index by revision. Otherwise the same single-match scan runs. Cause identity and revision checks remain, with the existing field-sensitive reader confined to this snapshot validation. The command kind lookup uses the defined enum values, and the ordinary no-rider constant needs no reflection. There is no cross-validation receipt or eligibility cache.
- The DDJ1 writer reserves bounded space and verifies ordering before deciding whether the stable sort is needed. Existing strict decoding, framing, full serialization and byte comparisons remain. The comparisons use byte spans. No changes to AI, selection costs, clock, command order, RNG, history limits, serialization format, presentation pace or the movement payment gate were made.

## Staging and tactical movement

The [paired routes](play-mode/comparison-staging-j1b.json) use two new seed 1 trials per build in the isolated 3D Editor. Timing starts at MoveToCell after preview. Each run measures six ordinary staging routes. Warm-up, stop and tactical moves are separate. Visible movement means over 0.01 world units from the start. The prepayment guard uses 0.0001 world units. The first visible cell uses the public HUD revision. The table gives median / nearest-rank p95 / maximum in milliseconds. At these small sample sizes p95 is the maximum for starts.

| Measure | Build08 | Build09 |
| --- | ---: | ---: |
| First staging foot motion | 117.34 / 188.38 / 188.38 | 98.52 / 229.07 / 229.07 |
| First staging translation | 247.94 / 404.47 / 404.47 | 210.29 / 375.29 / 375.29 |
| First staging HUD cell | 263.64 / 495.93 / 495.93 | 219.31 / 413.62 / 413.62 |
| Frame time while moving | 11.65 / 17.19 / 90.34 | 11.88 / 17.08 / 147.65 |
| Frames over 50 / 100 ms during motion, count | 5 / 0 | 8 / 2 |
| Total stationary ms between movements | 0.0 | 0.0 |
| First tactical translation | 157.42 / 174.68 / 174.68 | 133.57 / 147.11 / 147.11 |
| First tactical HUD cell | 188.60 / 211.69 / 211.69 | 139.92 / 140.72 / 140.72 |

The four individual [tactical starts](play-mode/routes.json) in control then candidate order were 140.1602, 174.6831, 147.1098, 120.0278 ms. Each Paladin route started at (7, 7) and paused at (6, 9) for the mandatory reaction at r146. No character translated before payment. The ordinary routes hit all bends in order. Each trial passed 30 assertions and matched nine save files from the previous build byte for byte.

Ordinary staging translation began about 38 ms sooner at the median. The tactical start met the 150 ms target in both candidate trials. Five of six ordinary route medians improved. The Paladin's route went the other way, from 275.10 to 294.45 ms. His first trial had the worst foot start and the second had both in-motion frames above 100 ms, 106.07 and 147.65 ms around r26–27. The [samples](play-mode/j1b/paladin.tsv) show one busy frame and one revision change. The sample does not establish why these hitches occurred. The count above 50 ms rose from five to eight despite slightly lower p95 frame time.

## Full Unity fight on seed 1

Two separate [Editor fights](combat/comparison-j1fight.json) used the same driver. Each started with a fresh encounter, followed 124 legal preparation receipts, switched on Auto Party through the HUD, selected the two Paladin opening options and resumed Auto. Both ended in victory in round 16. The Paladin dropped at r444 and the Cleric used Trauma Response at r455. The Paladin, Cleric, Soldier and Thief finished at 16, 25, 40 and 35 HP. All six Deep Dwarves were dead.

The 508 observed commands (r125 through r632), turn order, targets, pending responses, RNG and party positions and HP matched at every recorded revision. The opening and terminal saves matched byte for byte. A strict terminal load and an independent replay from fresh state using player receipts and newly computed enemy moves reproduced the terminal bytes. Terminal SHA-256 was `59b6f9653a9473c9145fc6ea162157c45331c00a10d63d910d210577606409a3`.

The [frame comparison](combat/frame-comparison.json) reports median / p95 / worst in milliseconds unless a row specifies counts. The enemy-active sample counts every frame where a dwarf is the displayed active actor. The publication sample instead uses the frame interval immediately following each of 211 enemy command publications, verifying the revision for each one. A command can change the active actor, so these populations differ. Command times include work on a background thread and do not measure how long rendering froze.

| Measure | Build08 | Build09 |
| --- | ---: | ---: |
| Time to victory, seconds | 363.16 | 345.97 |
| Time to last commit, seconds | 361.95 | 344.78 |
| All captured frames | 11.33 / 17.39 / 154.45 | 11.40 / 17.32 / 190.77 |
| All frames over 100 / 250 ms, count | 3 / 0 | 8 / 0 |
| Enemy active | 11.38 / 17.90 / 134.05 | 11.43 / 17.06 / 190.77 |
| Enemy active over 100 / 250 ms, count | 1 / 0 | 4 / 0 |
| Enemy publication frame | 36.77 / 61.46 / 154.45 | 25.52 / 43.72 / 102.00 |
| Enemy publication over 100 / 250 ms, count | 2 / 0 | 1 / 0 |
| Enemy UI work | 13.30 / 28.30 / 102.50 | 5.50 / 11.80 / 24.60 |
| Enemy option preparation | 2.00 / 75.90 / 289.50 | 1.60 / 69.70 / 210.10 |
| Enemy command execution | 183.70 / 291.10 / 703.10 | 145.60 / 299.60 / 436.60 |
| Enemy command through publication | 211.30 / 362.40 / 846.90 | 168.60 / 339.20 / 538.80 |
| Combined command through publication | 225.70 / 375.60 / 929.40 | 185.45 / 361.10 / 569.00 |
| Combined publication frames | 36.99 / 56.69 / 154.45 | 25.94 / 44.18 / 102.00 |
| Late publication frames (r430 onward) | 41.45 / 62.42 / 154.45 | 26.32 / 36.97 / 73.96 |
| Late publications over 50 ms, count | 40 | 3 |
| Late publication excess above 50 ms, total ms | 534.467 | 40.308 |
| Outside publication over 50 ms, count | 12 | 49 |
| Late HUD work (r430 onward) | 17.70 / 31.30 / 102.50 | 6.70 / 11.80 / 49.60 |
| Late enemy command through publication | 254.70 / 417.90 / 846.90 | 207.40 / 303.40 / 402.90 |
| Total enemy command waits, seconds | 46.24 | 39.64 |
| Party step request frame to foot motion | 330.58 / 451.36 / 506.88 | 263.85 / 415.85 / 522.70 |
| Party step request frame to translation | 349.07 / 584.19 / 694.45 | 283.74 / 578.84 / 686.13 |
| Party step notification to translation | 37.55 / 296.05 / 299.33 | 32.17 / 300.99 / 301.40 |
| Translation after notification, initial angle over 68 degrees | 65.12 / 299.33 / 299.33 | 69.58 / 301.40 / 301.40 |
| Foot motion after notification, initial angle over 68 degrees | 33.51 / 42.59 / 42.59 | 29.15 / 42.56 / 42.56 |
| Translation after notification, initial angle up to 68 degrees | 30.64 / 40.67 / 40.67 | 22.66 / 40.33 / 40.33 |

The [wait breakdown](combat/waits.json) uses 203 late commands including r430. Enemy command totals sum all 211 dispatch-to-publication intervals. They exclude windups and recovery between commands. The 32 party TacticalStep comparisons start at the observed request frame and end at the first foot or root displacement over 0.01 world units after notification. They include turning and the time for simulation. The other nine party moves and seven enemy steps are separate. The angle groups use facing to the new destination at the last pre-publication sample. These angles describe the starting geometry, and do not assert whether the runtime pivot branch executed. These observations are distinct from the two directed Paladin tactical starts.

The median enemy wait met the 200 ms goal and fell by about 43 ms. Its p95 stayed above 300 ms despite an improvement of 23 ms. EndRegularTurn alone accounted for 19.80 seconds across 90 dwarf actions, down from 22.76. The native enemy command p95 rose from 291.1 to 299.6 ms and party option p95 from 138.8 to 149.7 ms. Late publication passed the target with three frames above 50 ms. The late HUD median dropped 62%. See the [frame tails](combat/tails.json) for the exact groups.

Across the full fight, publication frames above 50 ms fell from 67 to 18. Other frames above 50 ms rose from 12 to 49. Overall count went from 79 to 67 but total time in excess of the 50 ms threshold rose from 833 to 1,455 ms. Seven non-publication frames exceeded 100 ms, at r300, r351 twice, r352, r354, r361 and r366. One occurred in round 5 and six in round 6. These include both busy and idle frames. The worst interval was 190.77 ms at r361 with dwarf 02 active. No cause is established. This remains a mid-fight hitch risk. There were no quarter-second frames.

Median forward movement on party steps started 65 ms sooner. Three Thief reversals at r335, r429 and r622 still took about 300 ms after notification to translate despite early foot movement. Both builds had 15 sharp turns and 17 smaller turns. All 41 party paths crossed their destinations. The staged reversal, sharp turns and occasional long waits are distinct from a missing input. No payment, pivot, contact, interrupt or reaction was suppressed.

The 3D fight ran in automated Unity Editor Play Mode at normal pacing in a separate process. There were no concurrent Unity builds during the timed runs. The fresh control overlapped some C# work, including the first headless compilation and the initial native probe. The candidate fight ran after those jobs finished. A separate visible Build09 Windows player opened fresh at seed 1 after the timed fight and strict load. Only the subsequent untimed independent replay overlapped that player. These measurements do not cover controller input latency, a standalone Windows playthrough or additional fresh seeds.

## Paired late-game profile

The [instrumented runs](instrumented/comparison-cost-j1late.json) used identical drivers and 45 timing markers. They advanced from fresh state through r430 by matching native commands. Auto Party then played the same 70 actions at r431 through r500 (28 enemy and 42 party). The timing windows cover the same late-game spike seen in the earlier fight. The table reports milliseconds. Exclusive means subtract the other measured calls nested inside a marker. Times on separate threads can overlap.

| Measure | Build08 | Build09 |
| --- | ---: | ---: |
| Snapshot validation, mean exclusive | 111.65 | 93.33 |
| Option preparation, mean exclusive | 57.26 | 47.06 |
| Canonical encoding, mean exclusive | 44.93 | 42.68 |
| HUD work, median / p95 | 17.55 / 34.30 | 8.25 / 15.70 |
| Publication frame, median / p95 | 40.31 / 61.39 | 28.56 / 43.75 |
| Publication frames over 50 ms, count | 17 | 3 |
| Publication frames over 100 ms, count | 1 | 1 |
| Command through publication, median / p95 | 284.60 / 522.90 | 239.45 / 373.70 |
| Enemy command through publication, median / p95 | 258.30 / 361.30 | 221.30 / 363.00 |
| Enemy native command p95 | 307.20 | 340.30 |

The largest measured worker cost was snapshot validation. Repeated history checks and encoding still dominate late commands. UI work fell across both the presentation and refresh markers. The enemy p95 worsened in this 28-command subset, and one publication frame per run exceeded 100 ms. These instrumented runs are separate from the uninstrumented full fights. The figures cannot isolate every timing change from host load or establish the cause of the difference between the earlier Build07 and Build08 observations.

## Independent checks

- [Late C# fixture](late-sample/comparison.json) exercised r479–502 twice per build with the original enemies choosing their own commands. The two detail files match byte for byte, including ordered commands and cards, RNG, outcome and save hashes. Median allocated bytes per submission fell from 14,238,576 to 13,083,176. Median wall time rose from 105.30 to 141.32 ms on a single below-normal-priority core during other work. This fixture supports an allocation reduction. Use the full Unity timings for player-facing latency.
- The [visibility probe](visibility/disclosure.cs.txt) compares the two source methods outside Unity with a minimal vector type. All 110 observations over 11 snapshots agreed on presence and exact position, with byte-identical saves after the reads. The [five-pass samples](visibility/views.tsv) include both original paths. The priorBatch columns use the previous per-refresh location dictionary. For five full refreshes at r632, allocations changed from 1,230,840 to 498,144 bytes. Some hidden-only cases saw small allocation increases.
- The [isolated codec comparison](codec/summary.json) kept the Build08 Core and model. Seven fixtures including a legacy save, 28 damaged cases, stable ordering, reversed receipts, file reads, short reads, malformed UTF-8 and segment boundaries were checked. See [method](codec/METHOD.md). Median DDJ1 Encode allocation fell from 4,511,620 to 3,946,588 bytes, but median time rose from 36.54 to 47.49 ms and a candidate sample took 7.42 seconds under contention. No isolated timing improvement is inferred.

- The [combined checks](combined/REVIEW.md) paired the full four-file native change with the previous build. The 21 ledger checks agree, including out-of-order revisions, gaps, duplicate revisions, aliases, null behavior, membership and malformed payloads. All nine authority groups match the prior report exactly. [Seed 9 continuation](combined/output/run.json) reproduced the earlier save hashes at r1079 and r1080, crossing 513 to 514 starts. The [focused inventory](validation.json) records 67 passing checks on 886 shared inputs and 19 static checks on 1,889 package paths.
- Unity controls exercised [delayed and stale work](controls/j1Gate/summary.json), [cancellation, Auto handoff, faults and reactions](controls/j1Edge/summary.json) and [sight, injury and fire](controls/j1Sight/summary.json). All 24, 74 and 18 assertions respectively passed. The [HUD comparison](controls/comparison-j1Hud.json) matched 85 views during 44 successive command updates, including order, portraits, health at impact, choices, targeting, cancellation and response windows.
- The [first pointer probe](controls/j1Pointer/play.txt) recorded five failed composite assertions. All five clicks focused the correct actor, but the parent bar did not observe pointer-up while the button had capture. The [second probe](controls/j1Pointer2/play.txt) listened for release at the button and removed the unused synthetic click fallback. All 14 checks passed. Each of five pointer down/up sequences generated one click and one correct focus with unchanged save bytes. The same button survived rotation and the detached dwarf callback stopped working on loss of sight. These were UI Toolkit events in Play Mode. No game source changed between probes. The failed stack trace has its absolute local prefix shortened in Git. [Original hashes](controls/pointer-original-hashes.json) identify the raw files.

## Build and reproduction

[Windows build](windows/windows.json) used Unity 6000.3.28f1, Mono, Windows x86-64, D3D11, development configuration. All 670 compiled paths were verified and all eight edits appeared in the source inventory. Compilation and packaging finished with no errors or warnings. Fresh startup was checked in isolated player runs on [seed 1](windows/smoke-1.json) and [seed 14](windows/smoke.json), without a restore. The local [shortcut settings](windows/shortcut.json) select a fresh seed 1 encounter. The Windows [managed replay tests](windows/recent/summary.json) use the packaged DLLs under .NET. Across the 31 previous saves, 8,343 receipts and 5,099 rows, the strict result table matched the parent bytes. Four HUD saves and nine disclosure scenarios also passed.

To check the retained measurements from this directory run the following Python 3 commands.

```text
python play-mode/recalculate.py
python combat/intervals.py
python combat/tails.py
python combat/waits.py
```

For full reproduction, [Unity trial inventory](unity-runs-j1.json) records the scratch source compositions and [baseline comparison](b09-baseline.json). The probes run in disposable copies of the Unity project with new product IDs, empty save locations, normal presentation speeds and the indicated probe source. See the [Build08 setup](../2027-01-01-campfire-staging/README.md) for the earlier controls. Full reruns require the matching checkout, editor, original local fixture files, scratch folder layout and referenced launchers. Keep the deliberate fault injections and performance instrumentation separate from the standard paid routes and complete battles. For the headless sample, pass the earlier r229 fixture and the seed 1 terminal fixture to late-sample/run.ps1 with Start 478, End 502, Repeats 2 and Helpers. Both runs begin the measured segment with identical r478 bytes. The visibility helper uses the named scratch saves and reports totals for five repetitions. It replaces only the vector type in the two extracted position methods, with identical float arithmetic.

These are automated Editor tests on a shared machine. Full combat timing covers one fresh fight per build. Use the timings as observations on this hardware. The isolated Editor reported the SearchDatabase initialization diagnostic seen on the control. Untimed functional checks overlapped player packaging and low-priority test jobs. The Windows player build finished before timed candidate trials. Large Editor logs, binaries, saves, full per-body frame dumps and images remain outside Git. The summaries, selected samples and hashes identify the local inputs.
