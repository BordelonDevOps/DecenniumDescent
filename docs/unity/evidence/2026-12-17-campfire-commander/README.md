# Campfire Soldier c1

GPT accepted this bounded TEST_ONLY implementation after reviewing the supplied results. The review and its limits are recorded in [ACCEPTANCE.json](ACCEPTANCE.json).

## Scope

Engine implementation `179d918227bd734e7f606c363e394b5d5422bae6` builds on `446d662d2`. Fresh Campfire development sessions and New Ambush use this TEST_ONLY profile. Existing saves retain the profile they were authored under. This delivery covers the Soldier in this encounter. Production authority, the implementation map, AI tactics and enemy statistics are unchanged.

## Play the Soldier

* Start a new encounter. Position the Soldier outside melee reach. Select a shot and hover a visible enemy, or point at an enemy with the repeater equipped. A pre-initiative opening declaration reserves intent. The executable shot shows its current odds when the Soldier can actually fire.
* With a standard bolt, an Aggressive Soldier's Sniper Shot in the tested position had a 75% chance. With a perceived hostile threatening the shooter from within 5 ft, the same target had a 56.25% chance. That penalty can apply even when shooting a different dwarf. Check movement and the cost of Reposition before committing a Bonus Action.
* Use **Log +** or **Combat log** in the menu. The session log keeps the latest 320 entries, newest first, and clears on restart or restore. It reports actual dice, selected roll, modifier and damage from resolved attacks. The HP changes are shown separately. A hit in the probe was 19 + 5 = 24 and 11 + 3 DEX + 2 bolt + 2 stance = 18 piercing. A disadvantaged miss rolled 2 and 3, kept 2 and added 5. These are fresh examples. The earlier unrecorded playtest rolls cannot be recovered.
* For **Tactical Assessment**, choose an ally by portrait or in the scene, then a visible enemy within 60 ft. The Soldier cannot select themself. The paid observation reveals armor category and cover. The ally gains +1 on their next attack against that enemy, including a missed reaction. The unused bonus ends at the end of the Soldier's next regular turn. It costs the shared Bonus Action, so plan around Sniper Shot.
* For **Suppression Fire**, place the 15 ft square, click enemies to adjust the selection of one to three, then click **Fire**. Re-aim or cancel before committing. This costs an Action and three loaded standard bolts. A single 1d6 piercing roll is shared. Each target saves separately against DEX DC 13. Failure costs 10 ft of Speed through the end of the next Soldier turn. Success halves damage, rounded down, and avoids the slow. This can enable an ally's existing Command Step. Both new techniques have independent recharges of three regular Soldier starts.

## Authority and limits

[Soldier cards](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/data/public/class_playtests/soldier.json) and the [shared scaling rule](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/CLASS_PLAYTEST_RULES.md) inform the level-four binding. The [Campfire build handoff](../2026-12-03-campfire-content-handoff/packet/Decennium_Descent_Campfire_Character_and_Enemy_Builds.md#L189) supports 1d6. The older [level-three fixture](../../SOLDIER_LEVEL3_RULE_DECISIONS.md) keeps 3d6. The [ranged decisions](../../SOLDIER_SNIPER_SHOT_RULE_DECISIONS.md) remain in force, including the separate d8 Overwatch die.

GPT reviewed this conflict and the implementation in [Unity Rules Engine Development Part 4](https://chatgpt.com/g/g-p-67f17555a8dc8191a2b5b81e6d8adc12-dungeon-crawler/c/6b208bf0-9720-83e9-8539-f15169e5a97b). Its approved geometry is limited to the Campfire map. A player-selected center defines a supported axis-aligned 3×3 square. Range, perception, line of effect and the actual positions of individual living enemies determine valid selections. The map has no partial-cover model. The forecast reveals exact aggregate probability and roll mode only for currently admitted visible shots. Only a perceived threat may explain close-range disadvantage. No roll changes, accuracy increases, automatic targeting bonuses, criticals on saves, recurring zone or additional ammunition damage were introduced.

## Verification

* `SOURCE.json`, `FOUNDATION.json`, `FOCUSED.json`, `PACKAGE.json` and `UNITY_COMPILATION.json` record source hashes and the boundaries of each run. The Roslyn runner executed one named case. The expanded 28-case selection on the same assemblies includes that case, historical profiles, the assessment reaction, Overwatch and the forecast checks covering 1,680 distinct die outcomes. This is targeted testing. The entire foundation suite was not rerun.
* The ten Unity Editor HUD checks have 310 passing assertions, including 27 for this update. The PNGs show offscreen UI Toolkit rendering at 1024×640. Probes also captured 1600×900 locally. The actual Windows player was launched separately. Automated gameplay traces use the shipped managed assemblies, distinct from mouse-driven play.
* `guards.json` and `step.json` cover authority, revocation, retry, invalid geometry, payment, pending Command Step and restored consent. `COMMANDER.json` records all three volley sizes, mixed saves, consumption, unused expiry, recharges, opening and threatened shot. In the three-target probe 10 bolts became 7, the die was 3 and saves of 5, 4 and 20 dealt 3, 3 and 1 after defense.

## Fight outcomes

All routes start from seed 1. The retained Windows traces use the real enemy policy. Manual choices in the scripts go through normal option discovery and submission.

| Setup | Result | Evidence |
| --- | --- | --- |
| Scout and stage all four, Thief opening, normal party guide | Victory in round 14 at revision 503. All four survived. The Soldier fired eight Sniper Shots. | `VICTORY.json`, `victory.tsv` |
| Same staging, choose Tactical Assessment for the Paladin versus dwarf 3 and a three-target volley in round 1, resume the guide | Defeat in round 18 at revision 524. The mark was consumed. | `VOLLEY_FIGHT.json`, `volley-fight.tsv` |
| Shorter approach, clear the queued opening, assess for the Thief and suppress three, resume the guide | Paused at the existing turn limit in round 26 at revision 640. Soldier hit 17 of 21 subsequent shots, including 11 of 13 Sniper Shots. | `COMMANDER.json`, `staging.tsv`, first two commands of `continuation.tsv`, then `after-volley.tsv` |

These are specific encounter outcomes. The changed action sequence also changes subsequent dice. The results do not estimate a general win rate or a causal damage advantage. No player save was used.

### A late-turn problem found during testing

At revision 640 the engine had used its last ordinary turn start. Dwarf 4 still had seven legal options but no legal End Turn and no action the existing enemy policy would take. The old zero-options check missed the pause. GPT approved extending recognition only in c1 at the exact existing ceiling, with the current enemy owning the decision, no pending choice, discard or defeated side, no legal end, and a read-only policy lookup returning no command. The prior zero-options path remains. This does not expand the history budget.

The corrected player reports an unresolved encounter, preserves Save and New Ambush, and creates no result or command. Prior and corrected saves at this point hash identically. Control cases include a player turn, a pending response, ordinary enemy turns and a selectable stance on the very last turn. A different historical save still pauses at revision 697. See `HUD_LIMIT.txt` and `HUD_SOLDIER.txt`.

## Reproduction

From `engine`, use PowerShell 7. Use new output directories. For the remaining focused checks, load the four Foundation assemblies produced by Test-Foundation and call `Decennium.Foundation.Tests.FoundationCases.Run` for each name in `FOCUSED.json` with a distinct results directory. The guard and Command Step scripts are retained as source text and use the same CompiledRun and OutputDirectory arguments.

```powershell
pwsh -File tools/Test-Foundation.ps1 -CaseName campfire_shot_preview_native -ResultsRoot artifacts/commander-review/core
pwsh -File tools/Validate-Package.ps1 -ResultsRoot artifacts/commander-review/package
$b = (Get-ChildItem artifacts/commander-review/core -Directory -Filter 'run-*' | Select-Object -Last 1).FullName
pwsh -File UnityLaboratory/AgentScripts/Check-CampfireCommander.ps1 -FullFight -CompiledRun $b -OutputDirectory artifacts/commander-review/commander
pwsh -File UnityLaboratory/AgentScripts/Check-CampfireScouted.ps1 -Commander -CompiledRun $b -OutputDirectory artifacts/commander-review/scouted
pwsh -File UnityLaboratory/AgentScripts/Check-CampfireScouted.ps1 -CommanderVolley -CompiledRun $b -OutputDirectory artifacts/commander-review/volley
```

For Editor verification, place disposable copies of `pending.bin`, `ready.bin`, `threat.bin` and `afterVolley.bin` from the Commander run in `artifacts/campfire-commander/inputs`, naming the last copy `limit.bin`. The recorded batch used the same pre-correction limit bytes. Use the existing approved Campfire scene and earlier HUD fixture inputs. Copy the retained runner and wrapper as `batch.cs.txt` and `build.ps1` in `artifacts/campfire-commander`, then run the wrapper from `engine` with a fresh log name and Unity 6000.3.28f1 closed. The wrapper temporarily includes the Editor runner in the local package. The player contains no test runner. To repeat the packaged simulation probes, pass its `CampfireAmbush_Data/Managed` directory as CompiledRun. Keep players, private saves and generated binary inputs local.
