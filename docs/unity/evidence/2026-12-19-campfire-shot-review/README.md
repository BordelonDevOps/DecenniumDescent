# Soldier shot review in Campfire Ambush

This is a TEST_ONLY presentation update on Engine commit `1d3d4232810473e733d954ee13d65ef9699e7e49`. It keeps the accepted [c1 Soldier rules](../2026-12-17-campfire-commander/README.md). No change to character progression, accuracy, damage, enemy behavior, simulation state or save format.

[GPT and Codex accepted this revision for playtesting](ACCEPTANCE.json). The input limits are recorded below.

## Play

Hover a visible enemy with the repeating crossbow or aim a shot from the Soldier's bar. Once the exact shot has been previewed, click to fire. A quick click on a new target previews first. A pre-initiative declaration still reserves intent. The executable shot gets its own forecast on the Soldier's turn.

Open **Menu → Combat log → Soldier shots**, or click the latest shot above the battlefield feed. The log pauses automatic choices and movement dispatch while open. Right-click or use the close button to return. The results screen also offers review. Restarting or loading clears the session history. The combined log keeps the most recent 320 events.

Each card pairs the pre-shot forecast with one visible committed attack. A missing match shows **Not captured**. The percentage comes from the session before submission, never from an old hover or a later game state. Damage after defenses can exceed remaining HP. The separate HP, temporary HP and excess fields make the difference visible. Direct-shot counts exclude Suppression Fire saving throws and Bleed ticks.

## What the checks showed

| Case | Forecast and dice | Result |
| --- | --- | --- |
| Sniper Shot | 75%, 19 + 5 | 11 + 3 Dexterity + 2 bolt + 2 stance = 18 piercing |
| Disadvantage, visible enemy within 5 ft | 56.25%, kept 2 of 2 and 3 | Miss, one bolt spent, no damage |
| Same penalty, separate run | 56.25%, kept 11 of 16 and 11 | 6 + 3 + 2 + 2 = 13 piercing |
| Warning Shot and Covering Fire | Each 75%, 19 + 5 | 5 and 10 damage respectively |
| Critical crossbow hit | Natural 20 | Both damage dice retained, 4 + 6 + 7 = 17 |
| Enemy at 1 HP | 75%, 9 + 5 | 11 after defense, 1 HP lost, 10 excess |
| Ordinary attack followed by Overwatch | 75% on both | Two hits, 10 + 15 = 25. Bleed stays separate. |

The fixed-seed routes exercise particular rule outcomes. They do not estimate real-world hit rates. See the [threatened aim](threatHitAim1024.png), [resolved shot](threatHitShots1600.png), [Overwatch choice](overwatchOffer1024.png), [two-shot review](seriesShots1024.png) and [excess damage](excessShots1024.png). These are offscreen Unity UI Toolkit captures. The 3D scene was checked separately in the Windows player.

## Evidence

* [Source](SOURCE.json), [Unity compilation](UNITY_COMPILATION.json), [static package](PACKAGE.json) and [Windows player](BUILD_RESULT.json) record the candidate. All 621 Unity compilation entries matched including the temporary Editor runner. All 1,731 package files and 812 prior Roslyn sources matched. The Unity presentation assembly changed. The packaged Core, LabModel and Persistence assemblies have identical hashes to c1.
* All [28 focused cases](FOCUSED.json) were run again against the unchanged [headless build](../2026-12-17-campfire-commander/FOUNDATION.json). All [529 assertions across ten Editor suites](HUD.json) passed, including [243 Soldier assertions](HUD_SOLDIER.txt). [The party test](HUD_CHECK.txt) opened and closed review after victory without changing the terminal save.
* [Eight packaged branches](SHOT_REVIEW.json) check the forecast, receipt, target, rolls, bolt cost, restoration and stale-command rejection. Holding fire produced no attack, RNG change or bolt cost. The continuous UI test reached the byte-identical reaction snapshot from the ordinary shot without loading between them.
* [Replay comparison](COMPARISON.json) matched all 12 checkpoints and seven trace hashes in the [accepted c1 evidence](../2026-12-17-campfire-commander/COMPARISON.json). The complete Commander, Victory and Volley Fight JSON values matched the prior reports. The staged Thief route won in round 14 at revision 503. The alternative volley route lost in round 18 at revision 524. The extended branch still paused unresolved at revision 640. These checks call the actual Windows managed assemblies.

## Player and input checks

[The Windows player](LAUNCH.json) was observed in fresh Preparation at 1440×810 with all four party members, six scouted dwarves and Auto Party off. Menu → Combat log → Soldier shots showed 0 / 0. Right-click returned to the same Poisoncraft choice at 00:00:00. No player save was loaded. The log temporarily covers a portion of the preparation panel while open.

The Windows automation sent L and Escape without a visible response. The [separate keyboard test](KEYS.txt) used the Unity Input System test fixture and a disposable keyboard. Eight assertions passed, including key-down detection, input capture, Escape in both script orders, Auto Party preservation and identical save bytes. The early batch attempts used an unfocused Editor or a fixture helper that expected an NUnit context. The retained run queued keyboard states through the isolated test runtime. Physical keyboard delivery in Windows and physical mouse timing remain unverified. Editor checks exercised prior-frame option identity, explicit target and mode changes, unspent hover, repeated submission and repeated tracer presentation.

## Repeat

Use PowerShell 7 from `engine` and fresh output directories. Start with the [c1 baseline instructions](../2026-12-17-campfire-commander/README.md) for the headless build, Commander inputs, focused cases and earlier HUD prerequisites. Run `UnityLaboratory/AgentScripts/Check-CampfireShotReview.ps1` with the same CompiledRun and its own OutputDirectory. Put its five binary inputs and the four Commander inputs in `artifacts/campfire-shot-review/inputs`, copying `afterVolley.bin` as `limit.bin`. Keep all inputs local.

Copy [the wrapper](Build.ps1.txt) and [the temporary runner](UnityBatch.cs.txt) to `artifacts/campfire-shot-review` as `build.ps1` and `batch.cs.txt`. Close the Editor and run `./artifacts/campfire-shot-review/build.ps1 -Name verify` with Unity 6000.3.28f1. Re-run the Commander, Scouted (-Commander and -CommanderVolley) and ShotReview scripts with the resulting player's `CampfireAmbush_Data/Managed` folder as CompiledRun. Compare the generated checkpoints, summaries and trace hashes to the c1 baseline.

For the separate keyboard check, copy [the input wrapper](KeyboardProbe.ps1.txt) and [the test source](KeyboardProbe.cs.txt) to the same artifacts directory as `keys.ps1` and `keys.cs.txt`. Run `./artifacts/campfire-shot-review/keys.ps1 -Name input-check` in a closed-Editor workspace with the same staged test inputs. This runs after the Windows build. The runner removes its temporary Editor-only source and metadata.
