# Campfire Ambush Soldier targeting and review

This TEST_ONLY playtest increment follows the [previous shot review](../2026-12-19-campfire-shot-review/README.md) on Engine. [Implementation](SOURCE.json) spans `51cec5ca8` and `1a3ba86ac`. The gameplay rules, AI, RNG, visibility, saved data and enemy statistics are unchanged.

## In play

* Hover a visible enemy with the Soldier. After the forecast has appeared for the same attack and enemy, one click fires. A quick click without that preview shows **Preview · Click again to fire**. Changing the target, changing the shot, opening the log or replacing the encounter invalidates the prior confirmation. A pre-initiative declaration still waits for the Soldier's turn.
* The body takes priority. If the ray misses, the Soldier can select a living visible dwarf within its drawn ground ring. The nearest eligible center wins, with roster order breaking exact ties. Scouted silhouettes remain inspection only. Point abilities like Overwatch still use ground coordinates. Selecting a dwarf consumes that click even when a shot is rejected.
* A threatened shot shows the disadvantage percentage and the lower-of-two dice rule. The HUD names nearby danger only when the native preview supplies that reason. Missing facts display **Odds unavailable**. The historical log retains **Not captured** for unmatched forecasts. The UI neither infers enemy defenses nor predicts the next roll.
* Click **Combat log** at upper right, then **Soldier shots**. The latest-shot row is also a direct shortcut. The sheet shields the action dock and playfield. Close it with **×** or right-click. A pending response takes priority. The preparation tray returns when the log closes.

## Observations

| Evidence | Result |
| --- | --- |
| [First Windows build](FIRST_PLAYER.json) | A fresh approach with Hide, Thief and Soldier repositioning and queued Sniper Shot. The Soldier saw 65% Normal, rolled 18 + 5 and hit Deep Dwarf 1. Piercing was 5 + 3 DEX + 2 bolt + 2 stance = 12. The log matched 12 HP lost and 10 → 9 bolts. This preceded the final overlap guard. |
| [Unity Play Mode](POINTER.txt) | 58 checks in the real 3D scene using virtual devices. Six independent shots committed exactly once each. The front rim case proved a body ray miss before hovering and firing. Overlap checks used temporary visual positions, disabled visuals and colliders, and a scouted flag. The native state stayed intact. |
| [Editor HUD](HUD.json) | 547 checks across ten suites. [261 Soldier checks](HUD_SOLDIER.txt) cover manual, automated and reaction shots, cancellation, confirmation, receipts, resource use and log isolation. [Victory review](HUD_CHECK.txt) preserved the canonical terminal bytes. |
| [Engine cases](FOCUSED.json) | 28 focused tests against the fresh [headless build](FOUNDATION.json), including native forecast and probability math. [Package](PACKAGE.json) is a static check. [Unity compilation](UNITY_COMPILATION.json) covers 621 entries including the temporary Editor builder. |
| [Windows build](BUILD_RESULT.json) | Unity 6000.3.28f1 Win64 Development. Zero errors or warnings. Of seven compared binaries only UnityLaboratory changed from the prior accepted player. |
| [Packaged checks](PARITY.json) | [Eight shot branches](SHOT_REVIEW.json), 12 binary checkpoints, seven trace hashes, and both full replays matched the [Commander baseline](../2026-12-17-campfire-commander/README.md) and previous shot evidence. Staged victory in round 14, volley defeat in round 18 and unchanged unresolved round 26 pause. These are fixed cases, not a win-rate estimate. |

[Normal aim at 1600×900](readyAim1600.png) and [disadvantage at 1024×640](threatHitAim1024.png) show the same confirmation contract. The 75% example has a 56.25% chance when both dice must succeed. [Resolved disadvantage](threatHitShots1600.png) and [ordinary plus Overwatch](seriesShots1024.png) show separate shot results. These are offscreen UI Toolkit renders. The pointer is anchored for the two aim captures. Live raycasting was tested separately.

## Target changes in the 3D scene

The [switch frame](switch-target.png) shows the aim line, top panel and 75% Sniper Shot preview on Deep Dwarf 2 with 10/10 bolts. A small world-space label above Deep Dwarf 1 remains for this one frame. The labels are updated before pointer sampling. The [next frame](switch-settled.png) and [scene checks](SCENE.txt) verify that the old name clears, the new name appears, and the save bytes remain unchanged before confirmation. This cosmetic delay was disclosed to GPT during acceptance.

These frames combine the Play Mode camera and the live UI Toolkit panel at 1440×810. For the larger render target the test moves the pointer label beside the same projected body. The wider camera view and pointer position are illustrative. These frames do not measure desktop input latency. To reproduce, copy [Capture.cs.txt](Capture.cs.txt) and [Capture.ps1.txt](Capture.ps1.txt) as `capture.cs.txt` and `capture.ps1` beside the other runners. Run `./artifacts/campfire-input-pass/capture.ps1 -Name frames` separately after the scene check.

## Limits

The Play Mode runner uses a 640×480 Editor surface and disposable inputs from the scripted route. Its initial unfocused devices missed input edges. The full fixture required an NUnit context in Play Mode, so the successful scene test uses Unity's isolated input runtime directly. The [standalone Editor keyboard check](KEYS.txt) exercises both script orders. The missing-odds test uses an unbound command from a different session and does not show that a legal current encounter can reach this condition. No player save was opened. See [final Windows interaction](LAUNCH.json) and [review decision](ACCEPTANCE.json) for the limits of the automated tests. No production or successor qualification is claimed.

## Repeat

1. Follow the [Commander procedure](../2026-12-17-campfire-commander/README.md) for headless compilation, the focused case list and the older HUD suites' input prerequisites. From `engine`, generate the scripted Commander and ShotReview inputs with the prior [shot review procedure](../2026-12-19-campfire-shot-review/README.md). Place the nine binary inputs in `artifacts/campfire-input-pass/inputs` with `afterVolley.bin` copied as `limit.bin`.
2. In `artifacts/campfire-input-pass`, copy [Pointer.ps1.txt](Pointer.ps1.txt) and [Pointer.cs.txt](Pointer.cs.txt) as `pointer.ps1` and `pointer.cs.txt`, [Build.ps1.txt](Build.ps1.txt) and [UnityBatch.cs.txt](UnityBatch.cs.txt) as `build.ps1` and `batch.cs.txt`, and [KeyboardProbe.ps1.txt](KeyboardProbe.ps1.txt) and [KeyboardProbe.cs.txt](KeyboardProbe.cs.txt) as `keys.ps1` and `keys.cs.txt`. Use a closed Editor and distinct logs for sequential runs. These are temporary test sources. The wrappers remove their own generated scripts and metadata on exit.
3. Run the commands below in PowerShell 7 from `engine`. Use a new output directory for each scenario. [Compare.ps1.txt](Compare.ps1.txt) goes in the same folder as `compare.ps1`. It compares the full JSON values, omitting only elapsed seconds for ShotReview, and checks the saves, replays and TSV hashes.

```powershell
$f='artifacts/campfire-input-pass'
& "$f/pointer.ps1" -Name scene
& ./tools/Validate-Package.ps1 -ResultsRoot "$f/package"
& "$f/build.ps1" -Name player
& "$f/keys.ps1" -Name keys
$player=(Get-ChildItem "$f/player-*/BUILD_RESULT.json" | Sort-Object LastWriteTime -Descending | Select-Object -First 1).Directory
$m=Join-Path $player.FullName 'CampfireAmbush_Data/Managed'
& ./UnityLaboratory/AgentScripts/Check-CampfireCommander.ps1 -FullFight -CompiledRun $m -OutputDirectory "$f/windows"
& ./UnityLaboratory/AgentScripts/Check-CampfireScouted.ps1 -Commander -CompiledRun $m -OutputDirectory "$f/victory"
& ./UnityLaboratory/AgentScripts/Check-CampfireScouted.ps1 -CommanderVolley -CompiledRun $m -OutputDirectory "$f/volley"
& ./UnityLaboratory/AgentScripts/Check-CampfireShotReview.ps1 -CompiledRun $m -OutputDirectory "$f/shots"
& "$f/compare.ps1"
```
