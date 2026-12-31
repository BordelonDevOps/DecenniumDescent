# Campfire Ambush | Running, sneaking and turning

This TEST_ONLY change targets the existing Unity Campfire presentation on Engine, starting at `188b71fc70c5f5762a7483a75e64e58706e17d41`. The [four source files](source.json) keep combat, visibility checks, pathfinding, costs, timing in the simulation, save data and RNG under the existing rules. The supplied models and their equipment remain in place.

## What changed

- Speed now carries across published edges. The root accelerates once, brakes for the end or a late command and visits paid bends exactly. It stays on the original path. The approach run cruises at 4.15 world units per second and a careful approach at 2.8. A single frame advances at most 75 ms of visible travel.
- Ground routes can prepare the next step during the approach to a bend after checking allowance, active actor, response, current position and available options. The route controller still re-plans and submits one native command at a time. Targeted approaches wait for arrival. A pending bend holds additional submissions. The line preserves the paid vertex and the new allowance separately.
- The legs match the distance actually travelled. The heel recovers lower at slow speeds. The first push starts partway through contact. The shoulders, gaze and torso lead into the turn. A reversal starts with a pivot before the first forward step. A conflicting presentation bearing cannot prevent that pivot from finishing.
- Escape or right-click withdraws the route. An already committed movement still displays through its endpoint. Required responses retain priority.

## First full measurement with all four characters

[Unity Play Mode](play-mode/comparison-c4.json) used fresh seed 1 commands in isolated D3D11 Editor sessions. The comparison used the same two Thief routes and Soldier route on the parent and subsequent packages. The warm-up and the stop trial were also checked for save parity. Repeated runs are from the same host, with variable background activity. The earlier C4 candidate supplies the first timing table. The [raw probes and traces](play-mode/) and [independent calculation](drivers/check-motion.py) give the measurement boundaries.

| Staging route | Cells | Elapsed between first and last movement, parent / C4 | Time stationary mid-route, parent / C4 | Peak yaw change per frame, parent / C4 |
| --- | ---: | ---: | ---: | ---: |
| Thief 1 | 8 | 6.86 / 6.49 s | 694 / 0 ms | 25.2 / 10.0 degrees |
| Thief 2 | 8 | 7.08 / 6.50 s | 907 / 0 ms | 24.5 / 9.4 degrees |
| Soldier | 8 | 4.97 / 4.62 s | 795 / 0 ms | 29.9 / 19.8 degrees |
| Paladin | 11 | C4 6.13 s | C4 0 ms | C4 8.2 degrees |
| Cleric | 8 | C4 4.52 s | C4 0 ms | C4 14.0 degrees |

Timing starts at first displacement and ends at last displacement, including any intervening stops. At most 0.0001 cell of displacement in an interval counts as stationary. Input delay is separate and still measurable. Each measured C4 staging run visited every turning vertex in sequence, ending at zero measured destination error. The first visible displacement on the reverse trial came after about 107 degrees of rotation. The movement controller reached the opposite endpoint after four cells.

[Foot movement](play-mode/measures.json) is an estimate. For each moving interval with an ankle within 0.003 world units of its recorded minimum height at both ends, divide total smaller low-ankle displacement by travel in those intervals. The first Thief run went from 4.69% to 3.98% and the Soldier from 7.39% to 3.87%. The Cleric measured 11.2% on a different course with no paired control. The broader measure including airborne motion worsened on the Thief. The smaller ankle displacement at p95 rose from 0.00313 to 0.00637 cells on run 1. Neither estimate proves perfect foot contact. In C4, the dark Thief veil obscured some detail.

## Interruptions and integrity

All 30 [C4 Play Mode checks](play-mode/c4/play.txt) passed. Five pairs of saves and their captured command sequences agreed exactly. Escape during the first worker ultimately settled at (4,3). Right-click with Auto Party queued in the second step stopped at (3,3), revision 10, with Auto off. A separate artificial test overwrote the rendered bearing on 59 pivot frames and still reached (1,6). Four fresh close-up runs used the minimum in-game zoom after timing.

The seed 1 opening matched its retained reference at revision 124. The pending choice at revision 142 blocked early movement without changing save bytes. After Ordinary weapon damage, the Paladin followed (7,7) to (7,8) to (6,9). At revision 146 a real reaction held the last step to (7,10). The test ends before resolving that reaction.

The [first pass](play-mode/candidate/) and [incomplete second warm-up](play-mode/c2/incomplete.json) are retained. The latter timed out under compiler contention after 46 frames in 30 s. The third pass was superseded before Play Mode to address the pivot lock. The C4 timed traversal ran separately from the Windows build. Unity reported an Editor Search indexing exception on startup in the control and candidate Play Mode projects. This did not prevent the tests from completing.

## Foreground play and later fixes

The [foreground Windows run](live/walk-c4.json) used mouse events on a new seed 1, skipped poison preparation, advanced first with the Paladin selected and then with the Thief selected, completed Hide and took the southern approach around the ledge. The Thief arrived in Backstab range with 35/35 HP, 10 ft, 3 RP and all six in sight. The aim was cancelled without attacking. During the last step the destination fill briefly obscured the Thief. The [change from C4 to C5](play-mode/delta-c4-to-c5.patch) fades ordinary destinations into the selection ring, trims the underlay to that ring and lifts the tint of the dark stealth material. Danger and shortfall warnings retain their own colors.

The [fifth pass](play-mode/c5/report.json) found a problem outside the 30 checks. Even though every save matched, a Soldier turn passed within 0.000695 world units of its paid vertex without sampling it exactly. The [sixth pass](play-mode/delta-c5-to-c6.patch) tightened the check and added more braking distance while waiting for a straight continuation. That diff also normalizes 93 previously LF-only lines in the mixed-line-ending world file to CRLF. C6 hit each checked vertex. The Soldier still paused 85 ms and the Paladin 401 ms during late worker results. Worker timing can vary substantially between runs on this host.

At the end of that Soldier run, both boots were sliding along the ground to resume the usual lead foot. [C7](play-mode/delta-c6-to-c7.patch) finishes one footfall and then the other. The two 145 ms recovery steps use the last foot positions in world space. Motion, reactions and attacks can take over during this transition. The controller has no additional wait for recovery.

## Final C7 traversal

[Unity Play Mode](play-mode/comparison-c7.json) sampled the same paid vertices in path order with zero final position error on all completed staging routes. Five shared save files and the associated command sequences were identical to the parent. All nine C7 trial saves matched C4 byte for byte. The real reaction at revision 146 still took priority. The timing checks ran before close-up capture and the standalone build.

| Character | Distance in cells | First motion wait (ms) | Travel (s) | Stationary during travel (ms) | Peak frame yaw | Low ankle drift in travel |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Thief 1 | 8 | 454 | 6.49 | 0 | 11.6 degrees | 3.93% |
| Thief 2 | 8 | 349 | 6.52 | 0 | 9.5 degrees | 3.79% |
| Soldier | 8 | 652 | 4.60 | 0 | 14.1 degrees | 4.13% |
| Paladin | 11 | 574 | 6.51 | 0 | 21.8 degrees | 6.14% |
| Cleric | 8 | 312 | 4.52 | 0 | 12.2 degrees | 11.22% |
| Thief reversal | 4 | 578 | 3.27 | 0 | 6.1 degrees | 0.51% |

| Stop | Left ankle low travel, C6 / C7 | Right ankle low travel, C6 / C7 | Simultaneous travel, C6 / C7 |
| --- | ---: | ---: | ---: |
| Soldier | 0.1385 / 0.0000 | 0.3382 / 0.0001 | 0.2835 / 0.0001 |
| Cleric | 0.0016 / 0.0000 | 0.0226 / 0.0000 | 0.0307 / 0.0005 |
| Paladin | 0.0000 / 0.0000 | 0.0007 / 0.0000 | 0.0007 / 0.0000 |
| Thief 1 | 0.0004 / 0.0000 | 0.0023 / 0.0000 | 0.0004 / 0.0003 |
| Thief 2 | 0.0004 / 0.0000 | 0.0000 / 0.0000 | 0.0004 / 0.0000 |
| Thief reversal | 0.0000 / 0.0000 | 0.0000 / 0.0000 | 0.1979 / 0.0000 |

The second table uses world units. [Recovery](play-mode/recovery.json) starts at the last moving frame and extends to the end of the capture. Low travel sums horizontal distance per ankle while it was within 0.003 units of the floor at both ends of each frame interval. Simultaneous travel sums the smaller horizontal displacement of the two ankles per interval, including raised feet. The [script](drivers/check-recovery.py) retains measured tail durations because the later pass observed each arrival for longer. The quantities describe visible motion. They do not measure sole contact or guarantee no skating on another run. The Cleric had the most residual low ankle displacement relative to travel on this sample.

There was a counterexample during interruption. At the Paladin’s [reaction prompt](play-mode/feet-c6-c7.json), simultaneous ankle travel after the root stopped increased from 0.00925 to 0.09398 world units. That capture includes a combat pose change and differs in frame intervals and duration. All movement still halted at the required cell. The evidence supports smoother ordinary arrivals, with less certainty during interruptions. The Soldier’s first displacement also waited 652 ms here, up from 547 ms on the parent. None of the mid-route timings include that delay.

I repeated the [foreground mouse trial](live/walk-c7.json) in Build05. The Thief used Hide, travelled around the south ledge to the edge of the firelight, reached the destination and could aim Backstab at the adjacent dwarf. Escape cancelled targeting at 23 s of staging, 35/35 HP, 10 ft and 3 RP. The character remained visible at the destination. The marker fade was also captured at 0.1782 cells from arrival in the Unity close-up run. Neither foreground pass submitted an attack. Part of the C7 desktop session overlapped a background replay process.

The Windows timings cover 25 command publications. Between publications 6 and 25, the 286 sampled frame gaps had a 22.69 ms median, 47.05 ms p95 and 60.22 ms maximum. This interval is the command sequence and can omit the last visual recovery. The full process log is local. The retained report includes frame deltas, commit lines and rendering markers.

## Build and replay

The [validation report](validation.json) covers 19 package checks and 52 focused C# cases, including opportunity attacks, Interpose, tactical movement, healing, stealth and poison. The focused cases use the unchanged shared assemblies. The Unity view is covered by [Play Mode](play-mode/c7/play.txt) and the [Windows x64 development player](windows/windows.json). The seeded measurements use automated input on the real scene. The test driver is separate from the player. The retained build scripts require their staged project and prior fixture inputs.

The [Windows replay table](windows/recent/strict.tsv) is byte-identical to the parent for 31 current-profile saves across 1, 2, 3, 4, 9, 14, 19 and 816. A separate process ran the packaged simulation libraries and checked 8,343 receipts and 5,099 combat rows. The final checks also cover four HUD saves, nine disclosure probes and fresh startup on seeds 14 and 1. This pass did not replay the entire historical corpus or rebalance the encounter. Timing is a sample of the observed workstation. Neither perfect foot contact nor universal absence of stalls is claimed.
