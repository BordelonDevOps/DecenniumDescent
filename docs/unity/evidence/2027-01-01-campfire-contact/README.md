# Campfire Build13 | foot contact, staging and enemy turns

This is a TEST_ONLY follow-up to [Build12](../2027-01-01-campfire-footwork/README.md) at `79f5f81406ed4ff640e947c372d26c15b7376a61` on Engine. The owner asked for another pass on foot sliding, delays when moving and pauses during enemy turns. In the existing Part 4 review, GPT asked for coverage by class, wider ankle bands, an unrestricted measurement, separate movement and command timings, a full seed 1 replay, interaction checks and historical compatibility.

## Implementation

- The running gait has a shorter flight phase and a lower recovery arc. The inside leg shortens its reach and both heels have more lateral clearance when planting into a bend. The supporting foot keeps a world-space anchor. The rear ankle can extend a little further only as the heel rolls off the floor. The two-link solver still enforces reach. Speed, route geometry and the native movement budget are unchanged.
- On a fresh manual ground click in Infiltration the actor can shift weight in place while the first traversal request runs. The request marker belongs to that route and revision, and cancellation clears it. The published traversal controls facing. Only confirmed movement can translate the character. A target approach or pending tactical reaction cannot trigger this early gesture.
- Each HUD refresh uses its existing speed, stance and interval calculation for both the movement readout and its tooltip. Other consumers still obtain a fresh budget.
- With Auto Party active, a creature attack deferred for Shield has a 240 ms pause. An automatic decline has a 160 ms pause while the original attacker still owns the continuation. This replaces two 840 ms waits without changing the decision or resuming early. The resumed strike and Cast Shield keep their full time. Automatic Mercy recipient selection and Overwatch designation use 320 ms for HUD feedback. Movement, manual responses and actions with impacts keep the previous timing.
- Command fingerprints write the same six header fields and append optional data in the existing order. Empty optional fields no longer occupy a large concatenation array. Carrying checks allocate a set only if the item has a second parent link. The check seeds it with the first parent and retains the existing unique-parent lookup, cycle, custody and placement checks. These two source changes touch shared code. In the Campfire completion profile, the exact-path sight sampler also checks unchanging actor and condition predicates once per ordered pair. It still tests geometry at each eligible sample. The result is local to that call and cannot survive a knowledge write. No new gameplay authority, format, grants or history limits are introduced.

## Reading the evidence

The Unity 6000.3.28f1 D3D11 Play Mode trials use isolated projects with empty storage and a fresh seed 1. L3 is the published Build12 control. M1 and M2 are pilots. M3 was the first integrated fight. M4 was a staging pilot. M5 is the [frozen Build13 candidate](source.json). The tests used rendered batch Play Mode. No old saved encounter was substituted for the opening. Compatibility loads ran separately. The pilot patches are retained against the parent. Hardware and process load can affect timings, and one matched fight cannot predict every machine or seed.

## Foot placement

Each moving interval contributes the smaller horizontal displacement of the two qualifying ankles. The ankle must be in the stated height band above its own initial standing height at both ends of the interval. The unrestricted column removes that height test and includes flight. All distances are world units, with 2.15 per cell. Fast means above one unit per second. The [per-frame calculation](contact.py) also reports time without a qualifying ankle, distance near corners, lower-ankle travel and rates per covered second. These proxies cannot establish exact sole contact.

| Six paths in the first run | 0.01 | 0.025 | 0.05 | 0.10 | Unrestricted | Lower ankle by height |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Build12 | 1.653 | 6.845 | 16.071 | 24.023 | 23.686 | 25.423 |
| M1 | 2.194 | 5.684 | 14.594 | 15.457 | 15.394 | 17.103 |
| M2 | 0.903 | 2.107 | 9.634 | 14.284 | 14.224 | 15.483 |
| M3 | 1.004 | 2.046 | 9.878 | 14.275 | 14.154 | 15.194 |
| Build13 M5 | 1.095 | 2.378 | 9.999 | 14.286 | 14.354 | 15.696 |

[M1](movement/m1/pilot.patch.txt) improved the wider measurements but increased narrow travel and fast time in the 0.01 band. [M2](movement/m2/pilot.patch.txt) adjusted roll-off, lateral clearance and heel timing. M3 retained that gait. The first M3 run spent 5,447 ms outside the 0.01 band versus 6,053 ms before. Fast time in that band fell from 788 to 495 ms. In the 0.05 band, missed time fell from 1,830 to 983 ms and fast time fell from 4,283 to 2,518 ms. Across all heights the first run showed a 40% drop in travel. In M3 the first Thief approach increased from 0.564 to 0.605 unrestricted units. The other approach fell from 0.589 to 0.561 and moving reversal travel fell from 0.058 to 0.026. [Yaw through first alignment](movement/reverse.json), including the time turning at rest, fell from 0.054 to 0.047 units with the stricter 0.003 band.

### Build13 M5 against Build12

The [two staging runs](staging.json) cover 202.1 world units per version over twelve starts. Every row includes the same routes in both versions. Values in each column run from Build12 to Build13.

| Class | Within 0.05 | Unrestricted | Unrestricted near bends |
| --- | ---: | ---: | ---: |
| Cleric | 7.717 → 3.939 | 13.610 → 6.648 | 4.460 → 2.701 |
| Paladin | 12.855 → 7.537 | 19.607 → 11.360 | 5.857 → 2.248 |
| Soldier | 9.165 → 6.028 | 11.861 → 8.239 | 3.246 → 2.820 |
| Thief | 2.372 → 2.431 | 2.372 → 2.431 | 2.242 → 2.163 |
| Total | 32.110 → 19.935 | 47.449 → 28.677 | 15.805 → 9.931 |

The wider band covered 94.3% then 97.1% of motion. Fast ankle travel time fell from 8.49 to 5.15 seconds. The largest single displacement inside the band increased from 0.138 to 0.151 world units. In the 0.01 band, time without a low ankle decreased from 12.03 to 10.81 seconds and travel decreased from 3.362 to 2.107. Both first-run Thief approaches improved in unrestricted travel (0.564 to 0.535 and 0.589 to 0.544), as did the moving reversal (0.058 to 0.035). The repeat erased those gains for the Thief in aggregate. The strict near-ground travel during first alignment, including stationary turns, declined from 0.054 to 0.035 units.

## Time to move

M3 was the first integrated trial. The [ordinary repeat](movement/repeat-m3.json) shows why another change was needed. Across 12 starts the first weight shift improved from 116 to 37 ms but median travel start increased from 195 to 199 ms. Both sampled HUD and travel tails improved. Unrestricted Thief travel rose from 2.372 to 2.394 units including both reversals. The total over all classes fell from 47.449 to 28.281. Root motion did not precede the observed committed position.

In the Build12 diagnostic, each of eight first clock requests was dispatched on the next frame after publishing the traversal. M4 makes a single additional check in LateUpdate if the start completed after the route's Update. A successful first ground request, matching published snapshot, same actor, exact first edge and active manual route are required. The ordinary input checks still run, including cancellation, turn, selection, reactions and the visual gate. Auto Party takes priority. The check expires in the same frame. It never submits recursively from a callback. This can start an eligible clock request one frame earlier. A cancellation on the next frame cannot reverse an already submitted clock. A non-pivoting approach uses the already raised heel for a small initial push after payment. The speed ceiling and braking limit are unchanged.

In the [first full fight](combat/timing-m3.json), the Thief's step at revision 428 waited 462 ms for the command and another 427 ms for choices. M5 extends the existing manual step handoff to Auto Party. A matching paid receipt on a fully resolved ordinary step can begin visual travel while the next choices are prepared. Session, request, selection, panel, automation mode, original revision and active intent must still match. A response, interruption or injury disqualifies the step. This path cannot dispatch an extra command. It gives no early movement to enemies.

| First staging event | Build12 median / p95 ms | M5 median / p95 ms |
| --- | ---: | ---: |
| Heel lift | 116 / 129 | 33 / 45 |
| Traversal observed | 87 / 96 | 106 / 114 |
| Payment observed | 180 / 263 | 196 / 233 |
| First horizontal movement | 195 / 263 | 203 / 233 |
| Movement after observed payment | 6 / 20 | 0 / 13 |
| Cell visible in HUD | 236 / 299 | 253 / 310 |

The [first and repeat](movement/repeat.json) rows use nearest-rank p95 over twelve starts, so the p95 is the maximum. The early weight shift is visible sooner. The median click-to-travel time and both HUD timings worsened here. The sampling point is the probe's Update. Observing payment and movement in the same frame does not imply zero command cost. The [first-run paths](movement/paid.json) retain individual checks including stop, turns and the separate manual tactical lane. First manual tactical travel took 99 then 119 ms.

### Alternating runs

[Four additional fresh processes](movement/paired-m5.json) ran Build12, M5, M5, Build12, each passing 17 checks. The same six ordinary lanes per run provide 12 samples per side. The [full pool](alternating.json) adds the first two runs per build for 24 starts each. The two measures give different impressions of HUD delay. Both are retained.

| Event | Interleaved Build12 → M5, median / p95 ms | All runs Build12 → M5, median / p95 ms |
| --- | ---: | ---: |
| Heel lift | 121 / 134 → 37 / 49 | 117 / 132 → 34 / 47 |
| Traversal observed | 95 / 107 → 96 / 116 | 89 / 106 → 103 / 114 |
| Payment observed | 205 / 294 → 184 / 267 | 191 / 263 → 194 / 233 |
| First horizontal movement | 211 / 311 → 186 / 274 | 204 / 263 → 197 / 244 |
| Movement after observed payment | 11 / 17 → 0 / 13 | 11 / 17 → 0 / 13 |
| Cell visible in HUD | 248 / 356 → 233 / 330 | 242 / 305 → 251 / 310 |

On the last two processes specifically, the M5 travel median was 175 vs 196 ms for the final control, but the tail grew to 274 vs 206 ms. The HUD median was 237 vs 226 ms. In the [separate dispatch diagnostic](movement/measure-m5.json), all eight first clock requests changed from one frame after the traversal publication to the same frame. Because the control diagnostic overlapped other work, only dispatch order is used here.

Across all four sets of lanes per version, total travel of the slower ankle over 404.2 world units fell from 95.181 to 57.261 unrestricted and from 64.375 to 40.072 within the 0.05 band. Travel near bends fell from 31.642 to 20.317 unrestricted. Thief travel was essentially flat at 4.768 to 4.773, with 4.544 to 4.354 near bends. The other unrestricted totals fell from 27.209 to 13.690 for the Cleric, 39.460 to 22.447 for the Paladin and 23.744 to 16.351 for the Soldier.

## Seed 1 in rendered Unity

The full run started with Hide and the same approach in an empty profile. At r122 all six defenders were surprised. The Thief's prepared Backstab on Deep Dwarf 03 missed at r124, consuming the Bloodleech attempt. There were two manual decisions and one explicit Resume. All 508 [commits](combat/m5fight/commits.tsv) matched the Build12 sequence apart from frame and clock measurements, including the RNG and 41 party cell changes. [Victory](combat/m5fight/play.txt) came in round 16 at r630 with the Paladin, Cleric, Soldier and Thief at 16, 25, 40 and 35 HP. Terminal FullReplay and a separate fresh replay using commands and StepEnemy decisions agreed with the control. The terminal SHA-256 was `2560e5763f6af994246e77d792bad7a6c22fa253f01bf9d3d9646ce759c34896`.

### Where the time went

From the fight driver's start, elapsed time dropped from 301.56 to 269.12 seconds. From the first to the last publication, [the comparable window](combat/timing.json) went from 300.38 to 267.93 seconds. **Most of the gain came from shorter pauses.** Total measured work for all 508 commands increased from 87.35 to 91.60 seconds. Measured durations are wall time, with frame scheduling and execution noise.

| Prior event | Count | Build12 → M5 median gap, ms | Build12 → M5 total gap, s |
| --- | ---: | ---: | ---: |
| Attack waiting for Shield, followed by decline | 18 | 849 → 253 | 15.31 → 4.58 |
| Decline, followed by attack continuation | 18 | 850 → 172 | 15.30 → 3.08 |
| Designate Overwatch | 13 | 852 → 332 | 11.07 → 4.34 |
| Select Mercy recipients | 13 | 851 → 333 | 11.07 → 4.33 |
| Resolved enemy strike | 27 | 853 → 851 | 23.00 → 23.01 |

These [gaps](combat/pauses.json) start at the prior publication and stop at the next request frame. They include effects, input and scheduling. The attack and decline labels use the observed sequence. Results do not establish the exact duration of any single animation.

### Enemy turns

[All 211 enemy commands](combat/enemies.json) are matched by revision, actor, command kind, target, pending flag and ID. They include 90 turn ends, 57 stances, 56 attacks, seven steps and one encounter end. The comparison includes capture, host wait and HUD work. Host wait already includes native work and choice preparation. Adding them again would double count.

| Measurement in ms | Build12 median / p95 / p99 / max | M5 median / p95 / p99 / max |
| --- | ---: | ---: |
| Native command | 127.4 / 239.0 / 313.5 / 489.3 | 135.0 / 232.0 / 284.1 / 405.5 |
| Prepare choices and copies | 1.4 / 59.0 / 142.9 / 196.9 | 1.5 / 64.9 / 187.4 / 207.6 |
| Other worker wait | 6.3 / 11.9 / 12.6 / 13.8 | 6.8 / 11.7 / 12.4 / 13.5 |
| HUD work | 5.1 / 9.7 / 13.2 / 24.5 | 5.2 / 11.1 / 16.1 / 20.7 |
| Total | 152.6 / 275.2 / 372.0 / 503.2 | 154.7 / 266.8 / 330.0 / 634.5 |

There were 20 then 16 commands over 250 ms and one over 500 ms in each run. Only 79 of 211 were faster. Processing time increased from 34.11 to 34.87 seconds. The separate 210 gaps after enemy publications fell from 68.85 to 58.26 seconds. That subset overlaps the gap table above. Each interval includes the time until the next request, which can be a player response. The last enemy action ends the fight.

At r548 Deep Dwarf 06 ended its turn in 381.8 ms in Build12, 256.1 ms in M3 and **634.5 ms in M5**. M5 spent 405.5 ms in command work, 207.6 preparing the next choices and copies, 2.7 elsewhere in host wait, 18.4 on the HUD and 0.3 on capture. Both the command and the follow-up read worsened. The largest increase versus Build12 was in preparing choices. Neither shorter pacing nor gait changes fix that outlier.

During those enemy requests through the first interval after publication, intervals over 50 ms fell from two to one and peak fell from 62.79 to 50.46 ms. Over the entire fight both runs recorded 11 intervals over 50 ms and none over 100 ms. Whole-fight frame median fell from 11.41 to 11.26 ms, p95 rose from 15.83 to 16.91 ms and peak rose from 76.59 to 77.68 ms. These are Unity probe intervals, with no GPU present-time claim. The final 203 command median / p95 rose from 203 / 304 to 207 / 330 ms. UI p95 in that window rose from 10.9 to 11.0 ms and peak fell from 40.9 to 20.7 ms.

### Tactical movement

[Receipt and position checks](combat/paid-m5fight.json) found 20 of the 32 ordinary party steps began before HUD publication, each with the corresponding paid revision. The movement trace has [one extra column](combat/Glide.patch.txt) recording the last consumed payment. No movement ahead of payment or travel beyond the recorded allowance was detected. An [earlier calculation](combat/chord-l3fight.json) incorrectly used a straight line for multi-cell Cunning Movement, reporting 1.815 units of excess travel in Build12. The corrected audit allows the length of the axial and diagonal legs of a shortest grid path. It checks cumulative distance at every sample, with a 0.001 tolerance. Positions were sampled in Update. The probe does not time the internal instant of commit.

| Request frame to travel | Build12 median / p95 ms | M5 median / p95 ms |
| --- | ---: | ---: |
| Same 26 steps with sampled origins | 269 / 365 | 187 / 325 |
| All 32, including crossings between samples | 279 / 401 | 215 / 366 |
| First motion **after HUD notification** measured from request | 249 / 342 | 262 / 388 |

The [matched calculation](combat/crossings-m5fight.json) checks continuous segments within 0.001 units of the origin where a frame missed the precise vertex. The first sampled point past it must be authorized. Time comes from an actual sample over 0.01 units from the origin. This retains waiting for a previous step to arrive. Looking only at the first motion after notification misses the early part of the M5 stride. Even with the new handoff, request-to-publication median / p95 grew from 223 / 315 to 237 / 348 ms. At r428 M5 work took 235.4 ms versus 228.9 in Build12. The 896.7 ms M3 outlier did not recur there.

The [fight ankle results](contact.json) cover about 142.04 units of travel per run. Unrestricted travel fell from 46.121 to 28.871 and the 0.05-band measure from 39.653 to 24.917. Unrestricted results were 0.722 to 0.243 for the Cleric, 4.361 to 1.972 for the Paladin, 4.300 to 1.757 for the Soldier and 36.738 to 24.899 for the Thief. He accounted for 115.2 of those root travel units. The Cleric took only one combat step. The longer staging lanes are important for judging her movement.

### Repeating the late handoff

The [standalone .NET comparison](native/METHOD.md) alternated the control and candidate in A, B, B, A order through revisions 519–552. Each of the [four 34-command traces](native/paired/abba.json) matched on ordered outcomes, choices and save hashes. These timings exclude rendering and are separate from Unity measurements.

At r548 Deep Dwarf 06 handed off to the Soldier. Resolving the turn and preparing the next choices took 100.2 and 115.2 ms in the controls versus 127.7 and 149.6 ms in the candidates. The read included 50 options for the Soldier. Both candidate trials were slower here. Neither reproduced the magnitude of the Unity spike. The standalone run cannot explain the whole Unity delay.

Across the 68 commands per build, submission allocation fell 5.01% and allocation for publication and preparation fell 7.31%. Combined elapsed time **increased** 1.84%. For the 24 enemy commands per build, combined median declined from 79.0 to 77.2 ms but cumulative elapsed increased from 2,019 to 2,037 ms. This supports lower allocations and leaves an open performance issue on the late handoff. Earlier load-sensitive diagnostics, including an overlap with Unity replay, are retained separately.

The [native controls](native/summary.json) exercise the shared command fingerprint, inventory and visibility paths. They cover 1,290 fingerprint comparisons including all 630 recorded receipts, combinations of the 26 optional payload groups, 5,160 mismatch checks, legacy and exact sight sampling, and containment cases. Validation, authority, fallback and replay checks remain in place. The candidate DLLs trace back to [this compilation](validation.json) and the control DLLs to [Build12](../2027-01-01-campfire-footwork/validation.json).

## Safety and repeatability

- The [early request control](controls/m5Launch/play.txt) injected a stale revision. The rejected Thief request shifted weight but produced no yaw or translation, returned both ankles to baseline and preserved save bytes. In a separate branch, a queued Auto Party request and a right click during a held request left just the accepted start receipt, with no clock advance or step. Facing could align with that accepted traversal. Both replays passed.
- The [automatic handoff](controls/m5Payout/play.txt) held the HUD at r150 during a paid Cleric step. Stopping Auto Party before consumption suppressed early translation for 97 frames. Stopping it after consumption allowed that one step to finish. Each branch reached r151 once, with one callback, equivalent saves and strict replay. The measured route length was 2.150001 units.
- The [held worker checks](controls/m5Control/play.txt) passed 24 checks with the same transcript and five save hashes as L3. A forced r141 sync after r142 did not send the character back. Six enemy rig visibility states matched reveal and conceal transitions. With an opportunity attack and a pending Interpose, Thief drift stayed zero. Interpose resisted cancellation, actor and route changes. Accept transferred 3 HP of damage to the Paladin, decline transferred zero. Both branches resolved the deferred step once.
- The timing project uses retained overlays. Its older sources have normalized line endings and a different EditMode test registration list. The runtime comparison excludes the test list. The alternating-run driver checked every end marker and all 17 results per process because its process handles did not supply exit codes. The [Unity inventory](unity-runs-m5.json) identifies the test drivers and temporary overlays. Delay gates and stale input injection were confined to separate safety trials. The [validation](validation.json) covers 19 package checks over 1,893 source entries and compilation of Core, Persistence, LabModel and the focused runner against 888 entries. The headless assemblies were compiled before the last Unity-only adjustment. Their full source inventory was rehashed against M5. All 40 [focused cases](validation/controls.list) passed. This is a targeted regression run.
- The clean [Windows development player](windows/windows.json) built in Unity 6000.3.28f1 with zero warnings and errors. All 671 compiled package inputs matched, including all nine intended changes. Fresh D3D11 starts for seeds [1](windows/smoke-1.json) and [14](windows/smoke.json) opened Infiltration at revision 1, the Thief selected, three doses available, no elapsed time and no restore.
- Separately, built assemblies matched the 31 retained strict historical results (8,343 receipts and 5,099 checked rows), four legacy HUD saves including three Watch saves, nine disclosure checks and 48 Infiltration checkpoints across eight seeds. The larger historical matrix was outside this run. Only seed 1 ran the full rendered fight. These results cover this Campfire slice and the exercised shared code. Production authority and broader engine qualification remain unchanged.

## Reproducing the measurements

Use Python 3 with `-B` from this evidence directory. Run [alternating.py](alternating.py) for the repeated staging comparison. Run [combat/enemies.py](combat/enemies.py) and [combat/measure.py](combat/measure.py) for per-command and whole-fight timing. Give [combat/flow.py](combat/flow.py), [combat/paid.py](combat/paid.py) and [combat/crossings.py](combat/crossings.py) the arguments `l3fight m5fight`. Run [contact.py](contact.py) with `l3 m1 m2 m3 m5 l3ordinary m3ordinary m4ordinary m5ordinary l3fight m3fight m5fight`. The scripts print JSON. The [frame reducer](combat/reduce.py) keeps both endpoints of moving ankle samples plus the clock. The [position reducer](combat/position.py) separately retains changes for every frame's actor, payment and position columns. Expanding that data was compared row by row with the Unity originals before retention. The portable paid-step audit regenerates and compares the edge tables.

The driver uses only the BeginWorldStep rows in the older [approach path](movement/cold-stage.tsv). The [actual formation](combat/m5fight/formation.tsv) and fresh-start logs show what ran. The player, test saves, full frame dumps, renders and review ZIP stay local. The retained reports include hashes. Machine-specific engine paths in the portable traces are replaced with `<engine>`.
