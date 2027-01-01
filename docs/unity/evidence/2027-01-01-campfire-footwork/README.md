# Campfire footwork and response time | Build12

This TEST_ONLY change follows [Build11](../2027-01-01-campfire-infiltration/README.md) on Engine at `f64b416ac125e455357943b1a5828f1468ba16d2`. The owner requested improved foot placement, faster staging and less waiting in combat. GPT agreed to compare the same routes and full fight, retain the timing outliers, and check movement payment, counterattacks, visibility, control handoff, replay and supported saves. The [six source inputs](source.json) were frozen as L3 before the full trial. No game content, fixtures, dice, actions, action costs, time progression or player saves were changed.

## What changed

- A foot touching down acquires a ground point. Its horizontal correction now follows that world point into toe-off instead of carrying a fixed local offset with the hip. Reach and lateral limits still protect the knee. During the opening turn the character shifts weight and rolls a heel, then keeps the supporting foot planted as the first committed step begins. On a bend, the inside foot lands wider and closer to the hips.
- A committed edge starts with a small push. The existing braking bound and destination still control distance. Each actor now protects its newer committed destination if earlier contact feedback arrives while the HUD is publishing. Replacement clears that protection. No route authorizes translation before the native movement result.
- The HUD retains a badge only when its ability, position and role agree. Each refresh recomputes text, availability and charges. Changed roles and stale labels are removed. The real-time pause before automation after a stance changes from 230 to 110 ms. After handing the turn to a living visible actor it changes from 280 to 140 ms. An unseen actor has the same 140 ms handoff regardless of HP. Attack and step delays remain unchanged.
- The engine checks the caller's current authority before an indexed first-match receipt scan. The duplicate check uses the two valid identifiers directly, preserving ordinal equality. One source validation reuses its fixed historical grants only within that call. The change adds no shared eligibility or cross-validation cache. All receipts still have to parse, and the checkpoint still reconstructs the transition independently.

## Movement in Unity

The D3D11 Editor trials use fresh seed 1 on Unity 6000.3.28f1. Build11 is K2. L1 and L2 are exploratory motion pilots over K2. [The first](movement/l1/pilot-changes.txt) reduced cumulative drift but exposed a tactical round-trip to an earlier cell. The driver's original 30 assertions missed that error. An independent distance check found 4.41421 rendered cells for 2.41421 cells of authorized travel. The Paladin walked back to (7,7) and forward to (7,8) after already reaching (7,8). [The second](movement/l2/pilot-changes.txt) guarded the destination and eliminated that extra travel. Its repeated Thief paths still slipped more than the baseline. L3 adjusted transfer timing, the pivot and the opening heel lift. We kept the [distance checks](movement/paths-l3.json) for all trials, including L1's failure.

For L3 all 30 original assertions passed, all nine routes reached their paid corners in order, and every sampled distance stayed within 0.001 world units of the cumulative authorized distance, including fractional clocks. The interrupted Paladin stopped at (6,9). All ten saves including the opening matched K2 byte for byte. The [staging log](movement/l3/play.txt) covers cancellation and queued Auto Party handoff. Per-trial screenshots were taken after the relevant timings.

### Foot placement

For each moving frame interval, the measurement uses the smaller horizontal displacement of the ankles near the floor at both ends. The primary threshold is 0.01 world units above starting ankle height. A cell spans 2.15 world units. Fast means over 1 world unit per second. The six ordinary routes include two Thief approaches, one reversal, and one route each for the Soldier, Paladin and Cleric. Warm-up, the cancellation lane and the tactical path are separate.

| Six ordinary paths | Build11 | L1 | L2 | Build12 |
| --- | ---: | ---: | ---: | ---: |
| Sum of near-ground travel, world units | 6.343 | 1.804 | 3.801 | 1.653 |
| Time moving quickly near the ground, ms | 2547 | 799 | 1552 | 788 |
| Moving time without a qualifying ankle, ms | 4439 | 6646 | 6291 | 6053 |

The primary totals decreased by 74% and 69%. More frames have both ankles outside that band, so the table also reports the time with no measurement. At a wider 0.04 threshold the travel decreased from 18.067 to 12.608 and fast motion fell from 5461 to 3654 ms. The direction holds at 0.005 and 0.02 too. [Reversal travel](movement/reverse.json) from first yaw to within five degrees of alignment, including the stationary part, fell from 0.257 to 0.054 at a stricter 0.003 threshold. The separate interrupted tactical path fell from 0.551 to 0.038 moving-frame units. These ankle measurements approximate contact. They cannot establish that the boot sole is always fixed or that every animation looks natural.

### Initial response

Each measurement starts with the same ground request. An observed committed position is the first sample with the native cell revision visible to the HUD or the committed-only movement notice. The difference from that observation to displayed travel is frame-sampled and excludes the native work that preceded it. Walking begins at displacement above 0.01 world units. The first clear heel lift is measured separately. These are six starts, so the nearest-rank 95th percentile equals the worst one.

| First six ordinary starts, median / p95 in ms | Build11 | Build12 |
| --- | ---: | ---: |
| BeginWorldStep publication | 95 / 146 | 87 / 96 |
| First heel lift | 227 / 296 | 115 / 120 |
| First committed position observed | 196 / 275 | 199 / 263 |
| Observed position to displayed travel | 22 / 23 | 0 / 12 |
| Request to displayed travel | 214 / 281 | 210 / 263 |
| Request to HUD cell change | 243 / 342 | 274 / 296 |

[The individual traces](movement/starts.json) show a mixed result. The Cleric's initial travel took 263 ms instead of 211 ms and the reversal took 233 ms instead of 217 ms. The first Thief approach improved from 277 to 188 ms. The separate tactical start improved from 112 to 99 ms. Some visible movement starts and the median HUD cell change still wait longer than the baseline.

### Repeat timing

After other test and build jobs ended, the [shorter trials](movement/ordinary-l3.json) repeated the same warm-up, cancellation and six ordinary routes in fresh Editor sessions. Each passed 17 checks and reproduced all eight matching saves and distances. Near-ground travel again decreased from 6.462 to 1.708, fast travel from 2541 to 751 ms and unmeasured time increased from 4393 to 5975 ms.

| Median / p95, ms | Repeat Build11 | Repeat Build12 | Both Build11 | Both Build12 |
| --- | ---: | ---: | ---: | ---: |
| Heel lift | 221 / 239 | 122 / 129 | 221 / 296 | 116 / 129 |
| Request to travel | 219 / 224 | 194 / 248 | 218 / 281 | 195 / 263 |
| Request to HUD cell change | 235 / 261 | 217 / 299 | 243 / 342 | 236 / 299 |

[Recalculation from transforms](movement/repeat.json) uses 12 starts per build for the pooled columns. The p95 is again the maximum. The repeat alone had a slower worst case for both HUD and travel, on the Soldier. The paired median change across the twelve travel starts was −30 ms and the worst change was +53 ms. Both build medians and the pooled tail improved, with substantial variation by run and route. No statistical significance or guaranteed frame budget is implied.

## Stale positions and reactions

A separate [paired Play Mode control](controls/comparison.json) held one worker after the early payment notice for revision 142 and deliberately synchronized the previous revision once. With one step, one dispatch and one HUD publication, [Build11](controls/k2Control/play.txt) rendered 6.450002 world units for a 2.15 edge. It reached the correct destination but failed the distance check. [Build12](controls/l3Control/play.txt) rendered 2.150001. The five paired saves and controls.tsv are byte identical. The timing hooks in held.patch.txt are isolated to the two control runs. Neither the regular movement runs, the full fight nor the player uses the hold.

All 24 Build12 control assertions passed. The HUD showed 3 doses, then 2 and a prepared Backstab, then 3 again for a fresh Thief. A fresh Soldier no longer showed the previous Overwatch marker. The repeated refresh reused the button and dose badge on an unchanged layout. The formation change itself rebuilt the tile. The visibility route gained and lost visible actors across four mask changes with zero sampled frames showing stale rigs.

Both branches use a new Infiltration scenario and legal setup commands with first-round holds to force a specific opportunity. The Thief remained at (8,6) with zero observed drift while dwarf 01 attacked and while Interpose was pending. Neither a cancellation attempt, an actor switch nor another route bypassed the decision. Clicking accept transferred 3 of 5 damage to the Paladin, leaving Paladin / Thief HP at 37 / 33. Decline left them at 40 / 30. Both branches completed the deferred step to (8,5) exactly once and passed strict replay. These forced reactions exercise a separate case from the ordinary fight.

## Full fight and deterministic replay

The [Build12 Editor run](combat/l3fight/play.txt) started fresh, used the recorded formation and the live Auto Party and enemy policies, paused for the opening handoff and reached victory in round 16. The observed duration fell from 343.90 to 301.56 seconds. All four party members survived with 16, 25, 40 and 35 HP. The Paladin fell at revision 442 and the Cleric used Trauma Response at 453. All six Deep Dwarves died. Neither the profile nor the encounter seed changed.

[The comparison](combat/comparison-l3fight.json) verifies the formation, all 508 chronological combat commits and all 41 observed moves. The commands, targets, identifiers, HP, cells, pending flags and RNG match Build11. The opening, terminal and independent replay files match the previous run byte for byte. FullReplay restored the terminal state. A fresh second simulation repeated player choices and recomputed enemy decisions. Both terminal saves have SHA-256 `2560e5763f6af994246e77d792bad7a6c22fa253f01bf9d3d9646ce759c34896`.

The Build11 report retains its failed mandatory-hit assertion. [The driver change](combat/Clash.patch.txt) checks the seed 1 miss explicitly, including the prepared weapon and target, starting and ending RNG, spent Bloodleech attempt and absence of Sneak Attack damage. The detailed assertions run after timing. All nine Build12 fight checks passed. Both Editor logs reported a SearchDatabase startup exception outside gameplay. No gameplay exceptions were reported in the full fight.

### Where the time went

[Independent calculations](combat/timing.json) report median / nearest-rank p95 / worst in milliseconds. The command window includes the worker, choices, host polling and HUD publication. The interval to each enemy command also includes the time since the preceding publication, including intended animation beats. The time spent resolving commands and building choices is already included in the host wait. These overlapping measurements must not be added together.

| Measurement | Build11 | Build12 |
| --- | ---: | ---: |
| Request to publication, 508 commands | 182 / 335 / 660 | 163 / 291 / 503 |
| Enemy request to publication, 211 commands | 165 / 291 / 586 | 153 / 275 / 503 |
| Previous publication to enemy publication | 443 / 1075 / 1246 | 306 / 1054 / 1178 |
| Enemy resolution alone | 146 / 234 / 567 | 127 / 239 / 489 |
| Final 203 commands, request to publication | 221 / 361 / 660 | 203 / 304 / 503 |
| Final 203 commands, HUD work | 7.2 / 12.3 / 46.7 | 6.4 / 10.9 / 40.9 |
| Request to travel, 32 tactical steps | 280 / 456 / 695 | 249 / 342 / 373 |
| Publication frame intervals | 26.6 / 40.1 / 76.8 | 24.9 / 35.6 / 73.2 |
| All sampled frame intervals | 11.34 / 16.89 / 98.16 | 11.41 / 15.83 / 76.59 |

Summed request-to-publication time fell from 99.27 to 87.35 seconds. The rest of the 42.34-second improvement came mostly from shorter gaps following EndRegularTurn and SelectCombatStance. Those gaps together fell from 63.97 to 33.73 seconds. The pause after AttackCreatureFeature was effectively unchanged. The [driver comparison](combat/comparison-l3fight.json) also retains a separate 180-command late window for continuity. This table uses the last 203 commands as in Build11.

Intervals over 50 ms fell from 18 to 11, including 10 to 6 around publication. No measured interval exceeded 100 ms. Enemy resolution p95 alone increased by 5 ms. The worst request in Build12 was dwarf 05 ending its turn at revision 527, with 489 ms spent resolving that command. Timing is from one complete Play Mode fight per version. It does not establish that a different seed, a standalone player or a different machine will have the same timings.

## Native checks

The [paired .NET diagnostic](native/summary.json) used 116 matched actions across revisions 1–10, 513–518 and 610–622. Each pair agreed on ordered choices, cards, fingerprints, receipts, RNG, status, outcome and save hashes. Excluding the first repetition, aggregate option discovery plus submission time fell by 14.4%, 4.0% and 9.5% respectively. Late submission allocations fell by 5.3%. Late option discovery alone took 23.1% longer. The [method](native/METHOD.md) and summary call the baseline Build10. To clarify that label, the two input hashes match the actual Build11 K2 opening and terminal files. The three control DLL hashes match the r3 assemblies in [Build11 validation](../2027-01-01-campfire-infiltration/validation.json). Only presentation changed between those player versions. The diagnostic uses separate PowerShell processes and is distinct from Play Mode and packaged-player data.

The [receipt lookup tests](native/lookup-candidate.json) include first-match semantics, revoked authority, malformed rows, exact retry and conflict. An early negative control used a Thief grant eligible in both contexts. The corrected control uses an ineligible party member. A wider fingerprint rewrite and a character lookup table were tried in scratch and discarded because their time benefit did not justify the changes. Neither is in this patch.

## Compilation and player

[Static validation](validation.json) passed 19 checks over 1,893 inventoried files. Core, Persistence, LabModel and the headless test assembly compiled against the 888-source inventory. All 24 distinct [focused cases](validation/controls.list) passed. This was a targeted run, with no claim of a full C# regression sweep.

The [Windows development player](windows/windows.json) built in Unity 6000.3.28f1 with zero build errors and warnings. All 671 compiled package inputs matched, with only the six changes from Build11. Fresh D3D11 starts for seeds 1 and 14 both entered Infiltration at revision 1 with the Thief selected, three doses available and no elapsed time or old encounter restore.

Separate compatibility checks using the built assemblies matched the 31 strict historical results (8,343 receipts and 5,099 checked rows), four older HUD saves including three Watch saves, nine disclosure checks and 48 Infiltration stages over eight seeds. These were compatibility checks. Only seed 1 ran the full fight here.

The development player, screenshots and saves stay local. The text evidence records their hashes where applicable. The [Unity run inventory](unity-runs-l3.json) distinguishes the control builds, motion pilots and full fight. In portable traces, the workstation-specific engine path is replaced with `<engine>`. The raw hashes identify the originals. The driver reads only BeginWorldStep rows from [cold-stage.tsv](movement/cold-stage.tsv). The earlier preparation and clock rows in that historical file are ignored. [The actual command sequence](movement/l3/formation.tsv) starts with the Infiltration approach and Hide.
