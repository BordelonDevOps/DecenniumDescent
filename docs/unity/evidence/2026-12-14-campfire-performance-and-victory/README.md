# Campfire Ambush · Windows victory and targeting

**Accepted for the source134 TEST_ONLY demo with performance limitations.** [GPT's final disposition](ACCEPTANCE.json) covers implementation `e584af713ab22ad4f022c99b002f0f8817573e20` on `81464737e3825d51aa771717bd047516a36f32e2` and this evidence. Codex agrees with that scope. Production readiness and wider engine milestones remain open.

## Play the encounter

Use [the round guide](../../../../engine/tools/CampfireWin/README.md) or [the exact player actions](PLAYER_ACTIONS.tsv). At fresh preparation the party has yet to spot the dwarves. Enter the campsite and approach the fire. **Camp** frames the party, the fire and living enemies the party can see. **Focus** returns to the selected unit. The count in the upper left reports sight even when a close camera leaves enemies outside the frame.

On the first Soldier turn at revision 79, five dwarves are near the fire. The sixth is the closest red ring above the party. Select **Sniper Shot** in the first class slot and click that dwarf. In the recorded route dwarf 02 goes from 57 to 47 HP. The Soldier fires 17 times and reloads four times including preparation. The Cleric heals early, then uses Divine Smite. The Paladin spends Mercy and Smite choices on the front line.

[Round 1 with all six in sight](round-1.png) · [Last enemy](last-foe.png) · [Victory](victory.png)

## What ran

| Path | Evidence | Result |
|---|---|---|
| Seed 1 from fresh preparation in the C# session | [Victory](VICTORY.json), [script](../../../../engine/tools/CampfireWin/Test-CampfireWin.ps1) | 295 party selections, 24 clock commands and 249 normal enemy commands through round 21. All six dwarves attacked, 34 attacks combined. All six died. |
| Independent replay from the initial state | [Comparison](REPLAY.json), [archive](REPLAY.zip), [replay tool](../../../../engine/tools/CampfirePerformance/Replay-Victory.ps1) | The previous FullReplay assemblies and the candidate VerifiedPrefix assemblies agreed through all 568 commands. Each run checked all four receipt fields. Outcome, clock, RNG and canonical save digests agreed at every revision. Terminal restore and replay from 545 matched exact bytes. |
| Unity 6000.3.28f1 Play Mode | [Victory controller probe](UNITY_VICTORY.json), [movement](UNITY_MOVEMENT.json), [targeting](UNITY_TARGETING.json) | Restored checkpoints, tested the first Soldier shot and the last 23 commands with automatic enemies. Captured the three images here in Play Mode. Same terminal save. |
| Windows x64 Development player | [Build](BUILD_RESULT.json), [manifest](PLAYER_MANIFEST.json), [timings](WINDOWS.json) | Mouse input through the desktop window from the earned round 20 save at revision 545. Fifteen player commands and eight automatic commands ended at revision 568. |

The last dwarf had 17 HP. The Cleric's mace reduced that to 12. The Soldier used Focused and Sniper Shot, leaving 1 HP and three bolts loaded. The Paladin chose Mercy beneficiaries, took Guarded, then finished dwarf 03 with the one-handed longsword. The **Finish fight** click committed `EndFixedEncounter`. The victory screen showed Paladin 31/40, Soldier 40/40, Cleric Dying and Thief Fallen. A fallen or downed party member can still require **End turn**. At one camera angle the damage text came close to the overhead name.

This demonstrates one winning route. Earlier exploratory approaches that reached simulation limits were separate runs. The [prior loss](../2026-12-14-campfire-finish/) remains a valid outcome. The winning run used the existing rules, equipment, costs, AI and random sequence with no Overwatch, roll retries or save edits. The full route was exercised by the host. The mouse run covered the closing stretch.

## Responsiveness

Final Windows sample from `player-20261215T004615422Z`, with `-campfireTiming` using its separate development save slot. All 307 manifest entries matched again after Victory. Zero build errors or warnings. No exceptions or errors found in the measured player log. The normal player starts in preparation. The separate test slot was subsequently set to the earned revision 79 and verified through **Load save** and **Camp** with six in sight.

| Milliseconds, nearest rank | Median | p95 | Maximum |
|---|---:|---:|---:|
| Dispatch to acknowledgement queued | 1.2 | 3.1 | 5.1 |
| Dispatch to end of frame | 13.5 | 27.0 | 33.3 |
| Snapshot capture | 0.4 | 1.1 | 1.6 |
| Command | 285.0 | 376.6 | 392.1 |
| Options | 28.3 | 942.9 | 954.8 |
| Worker wait including command and options | 360.5 | 1230.5 | 1265.9 |
| Main-thread UI publication | 19.2 | 27.9 | 40.8 |
| Dispatch until choices ready, 23 commands | 381.8 | 1251.7 | 1286.6 |
| Dispatch until choices ready, 15 player commands | 402.3 | 1251.7 | 1251.7 |

All 23 submissions reached Unity's end-of-frame callback in the dispatch frame. This measures a rendering boundary. It excludes the physical input and display path. No logged Update gap exceeded 100 ms from first dispatch through closure. Each worker spanned at least 14 frames. Totals exclude player deliberation and deliberate enemy pacing of 0.9 seconds. The UI blocks further submissions until the new choices are ready.

**The 250 ms p95 goal was missed.** Three commits around the Soldier's turn at revisions 552–554 took over one second, mostly calculating options. Strict restore of revision 545 took 16.05 seconds over 853 frames with loading feedback. The [interim run](FIRST_WINDOWS.json) had nine gaps over 100 ms and a 794.4 ms maximum gap. UI publication p95 went from 774.9 to 27.9 ms. Overall time to playable choices increased from 1057.9 to 1251.7 ms at p95. Background load differed. These observations support improved frame continuity only. The interim log includes its first completed sequence only. An extra player instance during intermediate testing was excluded. The final binary ran alone.

The [historical round 7 move](../2026-12-14-campfire-finish/UNITY_MOVEMENT.json) took 4943 ms in Play Mode. The candidate took 374 ms with the same input and output hashes. [Headless profiles](PERFORMANCE.json) compare the same 11 commands from the historical loss, including first-use costs. Median host time was 2945 ms on the prior assemblies, 5251 ms with explicit FullReplay on the new assemblies and 68 ms with the new default for this scenario. These single runs include contention and exclude Unity rendering.

## Verification boundaries

- [Source](SOURCE.json), [headless compilation and ownership test](HEADLESS.json), [ten related regressions](REGRESSIONS.json), [static package checks](PACKAGE.json) and [Unity compilation](UNITY_COMPILATION.json) identify the inputs and focused checks. The full unrelated regression suite was outside this pass.
- External saves still require complete reconstruction. A private verified predecessor belongs to one source134 session. The next receipt and canonical state must agree before the checkpoint advances. Earlier scenarios retain their defaults. [Command isolation](ISOLATION.json) covers 564 receipts across eleven read-only validators. Some wrappers expose arrays through deliberate SyncRoot access. The local reader relies on the audited consumers and cannot be treated as universally immutable.
- Target checks cover selection, sight, responder and turn ownership, stale aims, invalid ground, terminal locks, self-healing, wrong-side targeting and dead colliders. Living at zero HP stays distinct from dead. The old picker omitted 51 legal Consecrate centers at the historical revision 249. Filtering those additions reproduces the old ordered digest. A cast at (0,5) paid two RP and survived restore. Disabling and re-enabling the HUD during movement preserved one publication, blocked duplicate and restart actions and matched the reference save.
- [Bolt pacing](BOLT_PACING.json) and [defeat](EARLIER_DEFEAT.json) are supporting earlier probes. The final mouse run separately confirmed the projectile, piercing feedback, ammunition change and closure on the rebuilt player.
- [Replay archive](REPLAY.zip) contains 19 winning checkpoints, the trace, both replay tables, compilation evidence and component timings. Historical loss and victory revision numbers refer to different states. Compare hashes before substituting checkpoints.
- [Part 3](PART_3.json), [Part 4](PART_4.json) and [final acceptance](ACCEPTANCE.json) retain the requests and responses as arrays of lines. Review covered supplied excerpts, results and the final raw timing lines. GPT did not run the executable or independently rehash artifacts. The accepted scope ends at this demo. No new module or change to production authority.
