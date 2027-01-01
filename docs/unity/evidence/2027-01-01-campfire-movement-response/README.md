# Campfire movement response and defensive transitions

This is a TEST_ONLY change on Engine, relative to [C7](../2026-12-31-campfire-locomotion/README.md) at `3dd7adbd83ffa26bae1af418bd0388bede1a1fe7`. [Source hashes](source.json) identify the six files in the implementation. No class, damage, enemy, AI, path cost, RNG or persistence rule changed. The tests below cover the Campfire slice only.

## What players should see

Ground input goes through the regular path and command checks in the input frame. The selected character can turn toward an accepted traversal while the feet stay in place. Translation waits for the live session to commit the clock that actually changes the actor's cell. The renderer can show that first staging step while the HUD is still preparing actions. The other actors, input and targeted attacks continue to use ordinary publication.

The handoff requires the original worker and session, current intent, selected actor, matching receipt, consecutive revision, expected endpoint, staging, living actor, visibility and no required response. It uses a separate copy, consumed once. It cannot submit the next step. A cancelled route still finishes what was paid for. Reactions stop anticipation of the next turn and let the mover settle at the interruption.

The Cleric lifts a trailing foot earlier when a turn would pull the planted heel outside her stance. Stride distance, touchdown phase and maximum lift stay the same. The Paladin carries a readied shield through a march and brings it forward while braking. Only verified block contact triggers the short recovery. Guard, Protective Stance and Interpose keep their own action and response rules.

## Matched movement measurements

Unity 6000.3.28f1, isolated D3D11 Editor Play Mode. R0 is the same parent rerun on the test machine. R3 is the candidate. Each column summarizes six staging route requests across all four characters, including a second Thief pass and a forced reversal. The warm-up, cancellation and tactical interruption are separate. Every entry is median / p95 / worst in ms. With six observations the nearest-rank p95 equals the maximum.

| From route request until | C7 archived | R0 rerun | R3 |
| --- | ---: | ---: | ---: |
| First root displacement over 0.0001 cell | 514 / 652 / 652 | 398 / 583 / 583 | 307 / 448 / 448 |
| Root over 0.01 world units | 531 / 652 / 652 | 412 / 610 / 610 | 337 / 473 / 473 |
| Either ankle over 0.01 horizontal units | 401 / 652 / 652 | 348 / 438 / 438 | 171 / 194 / 194 |
| HUD presents the first changed cell | 389 / 644 / 644 | 343 / 433 / 433 | 409 / 461 / 461 |

These are frame observations from the real navigation entry point. Mouse hardware and display scanout are outside the measurement. A turn can move an ankle before translation. The first observed paid revision is an upper bound on native commitment. It arrived at a median of 289 ms, p95 and worst 382 ms (R3 only). Five of the six roots started before HUD publication. The forced reversal finished its pivot first and started translating after HUD publication. Maximum observed root travel before the committed cell was zero. HUD publication is a separate observation and was **slower** than R0 here. In the separate tactical approach, first root displacement over 0.01 also slowed, from 247 to 288 ms. Timing varies with editor load. There is no claim of a general command throughput improvement.

All six paths reached their ordered turn vertices without a still interval between moving frames. All nine save outputs match R0 byte for byte. Escape settled the first step at (4,3). A right click cancelled a queued Auto Party request after the second step at (3,3). Both runs passed 30 checks. The tactical route again stopped at (6,9) for a required reaction at revision 146. After arrival, residual yaw dropped from 1.77 degrees to zero and simultaneous ankle travel from 0.06490 to 0.00009 world units. This measure sums the lesser horizontal ankle displacement across each pair of frames while the root is stationary.

On the Cleric's same eight-cell route, low-ankle drift was **11.216% in C7, 10.109% in R0 and 8.021% in R3**. It divides the smaller horizontal displacement of qualifying ankles by root travel over the same moving intervals, summed before division. Both samples must be within 0.003 units of that ankle's measured floor. With a broader 0.01 threshold, low travel fell from 2.135 to 1.882 world units. The first two corners improved, the last worsened from 0.223 to 0.382 and moving time without a qualifying low ankle increased from 1.13 to 1.43 seconds. Peak lift stayed at 0.322. These transforms are proxies for contact. The remaining drift and cape occlusion limit claims about sole placement and mesh clipping.

Run `python drivers/recalculate.py` here to verify [measurements](play-mode/measures.json) from the retained TSV samples, including the neighboring C7 evidence when present. [Per-route diagnostics](play-mode/comparison-r3.json) include camera-independent transforms and the broader threshold. [Source and save checks](play-mode/source-check.json) cover the 927 parent C# files after newline normalization, the exact R3 replacements and the separate delayed-worker variant.

To rerun Unity, use a disposable copy of UnityLaboratory with its local package, `DECENNIUM_TEST_ONLY` and the generated CampfireAmbush3D scene. Set the company to DDTrial and assign a unique new product and GUID per run. Put one retained probe in the package's Laboratory/Unity directory as RelayProbe.cs. The probe supplies its own partial accessors. Use the candidate package for PaidProbe and both R3 experiments, the parent for R0 RelayProbe and each respective source for FightProbe. The normal movement and combat probes require no edits to runtime files. Experiment patches must be isolated and removed before any ordinary run. The probes are batch drivers and require empty saves and cache, an empty output directory and the matching product argument. For FightProbe add `-campfireTiming` to record the dispatch and HUD timings.

```text
Unity.exe -batchmode -noaudio -force-d3d11 -job-worker-count 2 -projectPath "<project>" -executeMethod RelayProbe.Run -campfireSeed 1 -trialProduct "<product>" -trialOutput "<output>" -trialInput "<path to cold-stage.tsv>" -logFile "<output>/editor.log"
```

## Failure and cancellation checks

An isolated [delayed-worker probe](play-mode/r3Gate/play.txt) held publication on each side of a real clock handoff. Three cases covered cancellation before the slot, after it, and an uninterrupted one-step move. With the worker held, the session had advanced to r8 and the HUD was at r7. The root stayed planted before release. Early display covered one 2.15-unit cell at most. The final cell, receipt and stop behavior agreed with ordinary publication. Checks include wrong actor, replacement session, duplicate read and a retained delegate from the previous worker. Of 24 logged passes the first prior-worker check had no predecessor. The [instrumentation patch](play-mode/r3Gate/gate.patch.txt) applies only to this experiment.

A second [six-case experiment](play-mode/r3Edge/play.txt) passed 52 checks. With the clock worker faulted before submission the original traversal remained at r7 with no translation. With a fault in option preparation after acceptance, the native clock was accepted at 494 ms, translation began at 535 ms and the HUD caught up at 1,863 ms. This includes an artificial hold and is excluded from ordinary timing. Auto Party requests before and after the visual start took effect after publication. For real changes in sight (000000 to 010000 and 111111 to 110011), all six enemy views stayed at their prior visibility until ordinary publication, then matched the authoritative result. [Failure hooks](play-mode/r3Edge/edge.patch.txt) were confined to this separate copy.

## Fresh seed 1 fight

The same test driver ran in the actual scene on both builds with a fresh session, exercising the same legal staging commands through r124. It switched on Auto Party through the HUD, chose the Paladin's admitted stance and opening melee attack and resumed automation once. The 508 observed commands ended with Victory at r632 in round 16. All six Deep Dwarves fell. The Paladin finished at 16/40 HP, Cleric 25/35, Soldier 40/40 and Thief 35/35. The Paladin fell to zero at r444 and the Cleric's Trauma Response returned him to 1 HP at r455. His need for recovery is unchanged.

[Paired fight](combat/comparison-r3fight.json) and [candidate timeline](combat/r3fight/timeline.tsv) retain the full turn sequence. Every observed revision, actor, command, target, response flag, RNG state, party cell and HP agrees. Each side passed terminal save/load with FullReplay and independent replay from a fresh seed using receipts and recomputed enemy decisions. Opening, terminal and replay saves match their respective controls byte for byte. Terminal and replay SHA-256 is `59b6f9653a9473c9145fc6ea162157c45331c00a10d63d910d210577606409a3`.

The observed fight took 419.17 s on R0 and 396.76 s on R3. The control shared the machine with preparation work during part of the run. These are single samples. Frame-to-root for an automated move includes simulation and camera or playback scheduling and may include motion already underway. The 41 paid cell changes agreed. Some intermediate endpoints fall between samples. All were accounted for using the retained bends and line-segment interpolation.

| Observed metric, median / p95 / worst in ms | R0 | R3 |
| --- | ---: | ---: |
| Request frame to 0.01 root displacement, 41 moves | 490 / 887 / 1524 | 416 / 669 / 885 |
| Dispatch to publication, 508 commands | 306 / 636 / 1231 | 280 / 521 / 1111 |
| Same metric for r431 to r610, 180 commands | 368 / 636 / 982 | 324 / 529 / 1111 |
| Render frame interval | 11.36 / 26.95 / 417.34 | 11.54 / 20.90 / 479.72 |

Frames over 100 ms fell from 90 to 45. Frames over 250 ms rose from 3 to 7, with the largest stalls on Deep Dwarf turns. The median frame and the worst spike both got longer. This pass does not eliminate late stalls.

[Paladin transitions](combat/r3fight/transitions.tsv) include confirmed contact at r290, r363 and r507, with Protective Stance entering at r356. [Shield samples](combat/r3fight/shield-frames.tsv) preserve every Paladin render observation from 110 ms before to 680 ms after these four events. The arm and shield transforms describe animation only. Matching baseline samples are under [r0fight](combat/r0fight). The raw full-fight frame dumps, binaries, screenshots, editor logs and save payloads stay outside Git. The summaries include their hashes. The full battle analysis scripts require those raw inputs. Both Editor runs logged the same SearchDatabase startup exception. They continued through play, terminal checks and replay.

## Build and verification

[Validation](validation.json) records 19 static checks, verification of 1,889 package entries, shared compilation with 886 inputs and 52 passing focused cases. The two model files suppress redundant work in a single ordinary clock enumeration and share staging sight and cover checks within one actor's declaration enumeration, keeping melee reach separate. Admission is still checked per command. R1 and R2 in [revisions](revisions) were intermediate source snapshots. The model bytes did not change after R1.

[Paired headless discovery](discovery/trial/comparison.json) yielded identical ordered traces across 103 states, 412 actor reads, 8,411 options, 6,472 cards, 99 commits and 35 steps in each build. Saves survived reads and four endpoints matched the prior Unity routes. Post-setup managed allocations on the calling thread decreased 3.93%. Timing was mixed, including a slower median post-clock discovery with declarations. Shared compilation and discovery do not exercise the Unity presentation.

[Windows Build06](windows/windows.json) is the 64-bit development player for CampfireAmbush3D. Build reporting recorded zero errors and warnings. The compiled source inventory has 670 paths. Only LabModel and UnityLaboratory changed among the packaged game assemblies. Fresh startups on seeds 1 and 14 did not restore existing saves.

A separate process exercised the built libraries. [Strict replay](windows/recent/strict.tsv) matched the prior table byte for byte across 31 current-profile saves on seeds 1, 2, 3, 4, 9, 14, 19 and 816 (8,343 receipts, 5,099 rows). Four HUD saves and nine disclosure checks ran separately. These checks cover a subset of historical saves. Only seed 1 was played end to end in the Unity scene for this change.
