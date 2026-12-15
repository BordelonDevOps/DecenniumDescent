# Campfire Ambush · Thief preparation and tactical HUD

This Source134 TEST_ONLY delivery is bound to [implementation ac1ea8ebf](https://github.com/BordelonDevOps/DecenniumDescent/commit/ac1ea8ebf2809f1bc7bc2389ab2d5365473bda15) on Engine. The native command catalog, rules, observation limits, schemas and production authority are unchanged.

## Playing a fresh encounter

1. Choose **Prepare · 8h** from the opening Thief panel with any companion selected. **Finish · 8h** completes the Watch in game time and spends the existing supplies. **Interrupt** stops it without creating doses. **Skip** declines without consuming time. Preparation requires the initial Watch before the clock advances.
2. Complete any equipment work first. Auto Party still needs separate consent to set down the Soldier’s shield and load the crossbow. It leaves the coating and entry decisions to you.
3. Wait for the Thief’s next action using the displayed interval. Choose **Coat Shortsword** beneath Bloodleech, Crippler or Venombite. The effect requires a failed save. **Keep doses** defers coating, and **Apply poison** reopens the chooser while approaching if doses remain.
4. Coating takes six game seconds and spends a Bonus Action. Cancelling keeps the dose and leaves that action spent. The confirmed timer starts at 60 seconds and two attempts. Misses count. Time continues through other preparations, Hide and movement.
5. Choose **Enter campsite**, then **Hide** and click to move. Hide is an attempt. Selection, camera movement and route preview do not grant sight or a free attack.

![Unity Play Mode with the three prepared doses](FieldPicker.png)

![The eastward route preview after a Hide attempt, with 54 seconds left](FieldRoute.png)

These 1280 × 720 renders combine the active Play Mode camera and the actual UI Toolkit panel offscreen. The route uses a programmatic preview of a ground cell. The captures do not inject pointer input or disclose concealed enemies. The [XCOM 2 reference](https://youtu.be/TQlUV_Q2u68?t=851) informed the route and overhead indicators. The [Pathfinder reference](https://youtu.be/g65VITfZjWg?t=65) informed the wide action dock, portraits and journal.

## Verification

| Evidence | Result |
| --- | --- |
| [Source bindings](SOURCE.json), [package](PACKAGE.json), [Unity](UNITY_COMPILATION.json) | Static validation passed. All 23 changed paths matched commit bytes. All 790 foundation source hashes and 595 Unity compilation inputs were checked. The 551 shared Core, Persistence and LabModel entries matched exactly. |
| [Foundation](FOUNDATION.json), [native recipe cases](NATIVE_RECIPES.json) | The fresh ordinary Watch and coating case passed including pending and completed restoration and replay. Six additional cases passed against the same compiled headless assemblies. These cover preparation, coating expiry, attempts, three effects and strict history. |
| [Windows build](BUILD_RESULT.json), [file hashes](PLAYER_MANIFEST.json) | Unity 6000.3.28f1, CampfireAmbush3D, Win64 Development. Build report succeeded with zero errors and zero warnings. The manifest includes the build report and excludes DoNotShip directories. |
| [Poison HUD](HUD_POISON.txt) | 24 checks across six fresh documents. Registered UI Toolkit callbacks and real workers, with explicit settlement of pending activity boundaries. Includes default Paladin selection, premature entry and waiting, interruption, cancellation, skip, keeping doses, and gear with five real bolts. |
| [Built assembly paths](POISONS.json) | Five paths twice each. Same receipt and RNG traces and terminal save hashes. All three single-recipe routes reached revision 10, cancellation and retry 15, Watch with gear 20. Each ended at (5,2) before combat with 53 seconds and two attempts remaining. |
| [Skip HUD](HUD_CHECK.txt), [managed replay](AUTO.json) | 23 checks. Explicit skip followed by the existing gear, entry, Hide and approach sequence reached Victory at revision 530. Both managed traces matched the [retained Part 8 trace](../2026-12-15-campfire-auto-party/fresh.tsv) byte for byte. The HUD terminal digest matched the managed runs. No poison-enabled victory claim. |

## Reproduction and limits

Use isolated fresh test sessions. The Editor test assembly contains `CampfirePoisonHudProbe.Verify`, `CampfirePartyHudProbe.Verify` and `CampfireLabFrames.Capture`. Run each with `-batchmode -force-d3d11 -quit -executeMethod` and the method name against the UnityLaboratory project. For `CampfireFieldCapture.Start`, omit `-quit` because it exits after the Play Mode sequence. The graphics probes need a graphics device and use Unity 6000.3.28f1 preview APIs. The Edit Mode renders exercised 1024 × 640, 1280 × 720 and 1920 × 1080.

The temporary Editor wrapper combined the tracked stage compilation and finish build helpers with calls to the poison HUD and layout probes. Its exact bytes are retained in [the build wrapper](BatchRunner.cs.txt). Four duplicate import warnings in this temporary wrapper were separate from the Windows build report. The wrapper was removed from the project. An earlier Direct3D 12 batch capture exited during scene startup with code -1073740940. The cause is unconfirmed. Two Direct3D 11 scene captures completed successfully. The Editor flag does not change the player graphics settings.

Run `Check-CampfirePoisons.ps1` in PowerShell 7 with `-CompiledRun` pointing to the built player’s Managed directory and `-OutputDirectory` to a separate report folder. Run `Check-CampfireParty.ps1` the same way with `-Replay` and the Part 8 baseline directory. Only fresh test saves were exercised. No historical checkpoints, player slots or prior encounters were loaded. The historical stage probe was adapted to explicitly skip and was not executed. The standalone player, physical pointer, combat frame rate and visual parity were not qualified by this run.

Unity Rules Engine Development Part 4 accepted this implementation for TEST_ONLY publication after reviewing supplied excerpts and evidence. Codex concurs. No new grants, Feint, Mindburn, additional mechanics or observation authority were introduced. Full level 4 coverage and production acceptance remain open. The existing player stayed untouched. See [the review record](ACCEPTANCE.json) for scope and disposition.
