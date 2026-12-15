# Campfire Ambush · Tactical presentation

**Accepted for the source134 TEST_ONLY Windows demo.** [Unity Rules Engine Development Part 4](ACCEPTANCE.json) reviewed both implementation commits, the reported player and Unity results, timings and selected code excerpts. Codex concurs. The reviewer did not run the project or inspect the visuals independently. This evidence directory adds no gameplay or simulation authority.

## Play

Open the CampfireAmbush3D scene in the Unity laboratory or launch the Windows Development player. Choose a portrait, use **Prepare**, then **Enter campsite**. Move the Thief past the end of the rocks to expose the camp. Initiative can start before the party sees any enemies. The camera frames the first sighting. **Camp** restores the overview, **Focus** or **F** follows the selected actor, and clicking a visible initiative portrait moves the camera without transferring control. Use WASD or middle drag to pan, Q/E to rotate and the wheel to zoom. The menu can disable automatic framing.

Click a stance, then an ability and a marked target. Direct clicks on opponents use the existing attack or approach flow. The route shows a first available step, advisory later tiles, distance and the current budget. Each step still needs a current native command. Escape or right-click cancels an aim or stops the remainder of a route after a submitted step publishes. Resolve any unfinished movement or reaction. Space ends a regular turn. **Finish fight** closes a won encounter.

[Opening shot](aiming.png) · [Impact](impact-79.png) · [Victory](victory.png)

These captures are from Unity Play Mode at 1593 × 896. Windows interaction was checked separately at 1280 × 720.

## What was exercised

- **Fresh Windows approach.** The Thief left preparation and moved behind the rocks. Detection stopped the route for initiative with zero visible enemies. After Guarded and an advance, four observed dwarves fit in the frame and 4 ft remained. The first build cropped one of them and displayed movement information twice. The second build addressed both issues and moved route work off the main thread.
- **Early Windows fight.** A separate load of the earned r79 checkpoint showed six Deep Dwarves. The Soldier selected Sniper Shot, clicked the one marked foe and dealt 10 piercing damage. Ammunition went from 5 to 4. After the enemy turn the Thief chose Guarded and attacked the same dwarf, leaving 30/68 HP.
- **Windows finish.** Loaded r545 and played all 23 transitions through r568 with mouse input and automatic enemies enabled. Cleric melee, manual Mercy selection, Guarded Paladin miss, Focused Soldier shot from 12 to 1 HP, enemy counterattack, two downed party turns, a second manual Mercy choice, Guarded Paladin final hit and Finish fight led to round 21 Victory. Paladin 31/40, Soldier 40/40, Cleric dying, Thief fallen. Loaded r79 again from Victory. Only the separate timing slot was used for these loads. It was restored to its original r79 hash.
- **Unity control.** [Play Mode results](PLAY.json) cover an in-flight route stop at r2 preserving a partial traversal, a restarted two-tile walk to (6,2) by r6, and separate r79 and r545 checkpoint installs. The probe checked Sniper cancellation and duplicate dispatch protection. It compared 24 resulting receipts by principal, ID and fingerprint. The r80 and r554 popups each followed their own visible flight. An early probe confused earlier popup history or a fading previous miss with a new result. The final check uses both count deltas and the committed revision. The terminal encoded save matched r568 byte for byte.
- **Turn handling.** The menu toggle covers enemy turns and eligible downed turns. On r559 and r564 the only native party choice was EndRegularTurn. The player dispatch path submitted that command once per revision. The scheduler processed each turn. A pending decision, response, open menu, active targeting, another option, disabled automation or a conscious actor prevents that convenience.

## Measurements

[Raw Windows timing lines and summaries](WINDOWS.json) include the initial and final builds. Times are milliseconds. The 13 approach transitions start at r1 and end at r14. The late sample starts at r545 and ends at r568. Percentiles use nearest rank. UI time measures the main thread's publication work. Actionable time includes resolution, option preparation, worker wait and publication, excluding deliberate animation and turn pacing.

| Measurement | Comparison | Final |
| --- | ---: | ---: |
| Approach Update gaps over 100 ms | 13 | 0 |
| Approach UI median | 63.2 | 11.3 |
| Approach UI p95 | 139.3 | 15.1 |
| Approach actionable median | 208.5 | 225.1 |
| Approach actionable maximum | 477.6 | 492.8 |
| Late actionable median | 314.6 | 335.5 |
| Late actionable p95 | 429.0 | 391.3 |
| Late actionable maximum | 464.9 | 399.8 |
| Soldier option preparation maximum | 144.0 | 140.6 |
| Soldier actionable maximum | 429.0 | 399.8 |
| Late end-of-frame acknowledgment maximum | 17.4 | 26.7 |
| Late Update gaps over 100 ms | 0 | 0 |

The comparison uses the initial Part 6 player for approach and [Part 5](../2026-12-14-campfire-soldier-and-restore/README.md) for late combat. The route now keeps rendering while commands resolve. Total route computation did not get faster. The 250 ms late p95 goal remains open. Direct preparation controls are synchronous and entering the camp produced a 331.7 ms Update gap. Input stays gated during command execution. End-of-frame timing is a feedback proxy. It does not measure physical input latency or comprehensive graphical frame rates.

In the same process r79 loaded in 1,591.6 ms, r545 in 3,571.0 ms and r79 again in 1,321.1 ms. There was no controlled fresh-process r545 comparison. Unity reported reduced punctual-light shadow resolution at runtime to fit the shadow atlas. The build report had zero warnings and zero errors.

## Reproduction and limits

[Source and save hashes](SOURCE.json) identify the two implementation commits on the Part 5 baseline. The changed files were compared byte for byte against committed blobs. [Unity compilation](UNITY_COMPILATION.json) covers nine assemblies and 576 source entries, including the 13 changed presentation C# files. [Package checks](PACKAGE.json), [focused headless regression](HEADLESS.json) and [three Edit Mode cases](EDITMODE.json) passed. All 786 headless inventory hashes still matched after the final Unity-only edits. The [Windows build report](BUILD_RESULT.json) and [308-file manifest](PLAYER_MANIFEST.json) bind the local x64 Development output, excluding the report and timing log. The binary stays local.

To reproduce the Play Mode control, extract the [prior replay](../2026-12-14-campfire-performance-and-victory/REPLAY.zip) to a new run-* folder under engine/artifacts/campfire-win and place [VICTORY.json](../2026-12-14-campfire-performance-and-victory/VICTORY.json) alongside it as victory.json. The probe takes the last matching run folder by ordinal name. The three save inputs were checked against the archive. From engine/UnityLaboratory with the CampfireAmbush3D scene active, run CampfireStageCompilationEvidence.Run in Edit Mode and CampfireStageProbe.Run from idle fresh preparation in Play Mode using the Unity CLI script runner with the corresponding files in AgentScripts. Stop Play Mode before CampfireFinishBuild.Run.

The figures and animations remain placeholders. No continuous gameplay video, single uninterrupted fresh-to-victory physical run, manual audio assessment, complete graphics benchmark, exhaustive targeting or camera matrix, full-engine qualification, universal behavioral parity or production acceptance is claimed. The tests and captures are bounded evidence for this demo.
