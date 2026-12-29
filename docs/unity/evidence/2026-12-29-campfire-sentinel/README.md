# Campfire Soldier • ranged protection

This is a **TEST_ONLY** development encounter. Start a fresh Campfire Ambush to use the r1 Soldier. Older saves keep their own profiles. The party remains the level 4 Paladin, Cleric, Soldier and Thief against six CR 2 Deep Dwarves.

## Playing the Soldier

Use Guarded to take the Soldier from AC 16 to 17. He carries a two-handed repeating crossbow with ten bolts loaded and twenty in reserve. He receives no shield bonus or stationary shield reduction. He shares the front with the Paladin from just outside melee reach. The Paladin still owns his shield defense.

* Keep a firing lane alongside the Paladin or between the Cleric and an approaching dwarf. When pinned, Tactical Reposition uses the Bonus Action to get clear while keeping the Action for a shot. The guide checks available commands and does not assume a free disengagement.
* Select **Covering Fire** against a dwarf threatening an ally. A hit deals normal damage and applies −2 to its next qualifying attack against another party member. **Warning Shot** can instead impose disadvantage. Watch the status on the visible target.
* Use **Suppression Fire** against a group. It costs three bolts. A failed save slows a target. Overwatch instead watches a square, and the Reaction is separate from its designation. The Soldier header shows grip, AC, watch and reaction state, with a warning at close range.
* **Command Step** can offer an exposed ally a move. The recipient answers separately. Auto Party evaluates the ally’s visible threats and legal destinations before accepting. It does not force the player to take the step.

The guide preserves native action costs, rolls, hit points, enemy choices and sight tests. The Soldier can get hit without any quota or taunt. The recorded positions are observations, not new cover or interception rules. No additional class ability, item, or level 5 benefit was introduced.

## Comparison

All three groups use seeds 1, 2, 3, 4, 9, 14, 19 and 816. The same preparation commands lead to matching opening keys at revision 124. Comparisons start at revision 125. The opening watch designation predates these counts. Subsequent command choices change RNG consumption and fight length.

- **Prior** runs the previous b1 profile from scratch in C#. The genesis, opening and terminal saves matched all 24 accepted b1 checkpoints byte for byte.
- **Position** runs a separate C# build of r1 with the new footwork but without the new support and response priorities. The one changed guide is retained. All sixteen genesis and opening saves matched the full r1 trials.
- **Unity** runs the complete r1 guide in eight separate Unity 6000.3.28f1 Play Mode processes. Each starts with empty save and cache paths and preferences disabled, and uses one session from revision zero through the terminal result. The driver advances legal commands programmatically and checks the scene and HUD at checkpoints. This does not measure frame pacing or manual play quality.

In the seed table W and L give the result and final round. End HP is ordered Paladin, Soldier, Cleric, Thief. “Cover / Warning used” counts effects consumed by attacks. A standing actor has positive HP, and HP lost includes repeated injuries after healing.

## What changed in the fights

The Soldier stayed closer to the front line, used more covering shots and was standing at the end of every fight. The party won eight of eight compared with seven previously. Position alone also won eight. The full guide finished with 30 party members standing out of 32, compared with 26 under positioning alone. The Cleric took only two hits across the full eight despite facing more attack rolls than under b1.

**The Paladin still takes most of the pressure.** Dwarves rolled against the Soldier only four times, each while the Cleric or Paladin was still up. The Paladin faced 233 rolls compared with 189 under b1. Total party HP lost rose by eight and healing on Cleric commands rose by 35. These fights do not establish a reduction in overall healing demand.

The Soldier used more control shots and hit less often. The comparison includes five disadvantaged shots and only one Sniper Shot under the full guide. All seven immediate movement reversals began adjacent to a living dwarf. He never took a second movement step on the same turn. Resource exhaustion in seed 1 left three turns without an Action. These are trade-offs to watch in further play.

One example shows how the two frontline roles work together. In [round 13 of seed 14](traces/Unity/r1-14/control.tsv), the Soldier hit Deep Dwarf 5 for nine damage at revision 515. The dwarf used up the penalty attacking the Paladin at revision 524. The roll of 15 plus 3 missed AC 20. Adding back the two points would reach 20. The [defense log](traces/Unity/r1-14/defense.tsv) records the shield block at 11 HP. This is one attack, with no assumption about alternate damage or later turns.

| Across eight seeds | Prior b1 | Position only | Unity r1 |
| --- | ---: | ---: | ---: |
| Wins / total rounds | 7 / 114 | 8 / 132 | 8 / 124 |
| Standing at end out of 32 / remaining HP | 27 / 770 | 26 / 712 | 30 / 858 |
| Party HP lost / restored / drops to zero | 904 / 474 / 13 | 1027 / 539 / 16 | 912 / 570 / 12 |
| HP restored on Cleric commands | 380 | 402 | 415 |
| Incoming attacks on a still-standing Soldier with a Paladin or Cleric up | 0 | 4 | 4 |
| Living Soldier ends / two-handed | 100 / 100 | 126 / 126 | 118 / 118 |
| Beside Paladin / screening Cleric | 0 / 0 | 22 / 18 | 22 / 16 |
| Adjacent dwarf / dwarf two or three cells away | 3 / 70 | 1 / 105 | 1 / 103 |
| Moves / moves beyond first on a turn | 31 / 11 | 39 / 0 | 37 / 0 |
| Immediate returns / returns from contact | 5 / 0 | 5 / 5 | 7 / 7 |
| Reposition activations / steps | 0 / 0 | 11 / 11 | 9 / 9 |
| Command Step offers / acceptances | 0 / 0 | 0 / 0 | 2 / 2 |
| Guarded choices / Action unspent at end | 100 / 0 | 127 / 4 | 120 / 3 |
| D20 hits / shots / accuracy | 100 / 131 / 76.3% | 121 / 165 / 73.3% | 111 / 159 / 69.8% |
| Mean displayed hit chance | 75.0% | 73.6% | 74.7% |
| Pincer / disadvantage / natural 20 | 44 / 0 / 10 | 42 / 5 / 9 | 63 / 5 / 8 |
| Sniper Shot hits / shots | 9 / 13 | 2 / 3 | 1 / 1 |
| D20 damage after defense before clipping | 1057 | 1244 | 1166 |
| Enemy HP removed on Soldier commands, including volleys | 1061 | 1242 | 1214 |
| Designations in combat / Overwatch shots / hits | 77 / 65 / 50 | 94 / 84 / 63 | 92 / 83 / 58 |
| Snare / Push choices / actual feet pushed | 47 / 0 / 0 | 55 / 0 / 0 | 52 / 1 / 5 |
| Covering Fire shots / applied / consumed | 18 / 15 / 6 | 35 / 26 / 17 | 45 / 30 / 17 |
| Covering penalty changed the recorded hit threshold on a miss | 0 | 3 | 1 |
| Warning Shots / applied / consumed | 4 / 3 / 2 | 17 / 10 / 8 | 23 / 16 / 13 |
| Assessment applied / consumed | 1 / 1 | 6 / 3 | 5 / 2 |
| Suppression volleys / target saves / slow applied | 13 / 38 / 21 | 13 / 39 / 17 | 14 / 42 / 20 |
| Bolts spent / reloads / ends with no ammunition | 170 / 20 / 0 | 204 / 29 / 5 | 201 / 27 / 3 |

| Across eight seeds | Prior b1 | Position only | Unity r1 |
| --- | ---: | ---: | ---: |
| Paladin incoming / at zero / hits | 189 / 6 / 71 | 209 / 11 / 85 | 233 / 14 / 87 |
| Paladin HP lost / restored / standing at end | 651 / 413 / 6 | 732 / 479 / 6 | 717 / 516 / 7 |
| Soldier incoming / at zero / hits | 9 / 2 / 7 | 6 / 0 / 1 | 4 / 0 / 3 |
| Soldier HP lost / restored / standing at end | 40 / 0 / 7 | 8 / 0 / 8 | 27 / 0 / 8 |
| Cleric incoming / at zero / hits | 15 / 1 / 7 | 23 / 1 / 8 | 20 / 0 / 2 |
| Cleric HP lost / restored / standing at end | 49 / 8 / 7 | 72 / 2 / 6 | 23 / 0 / 8 |
| Thief incoming / at zero / hits | 36 / 4 / 23 | 35 / 0 / 23 | 26 / 0 / 17 |
| Thief HP lost / restored / standing at end | 164 / 53 / 7 | 215 / 58 / 6 | 145 / 54 / 7 |

| Seed | Prior | Position | Unity | End HP P / S / C / T | Soldier hits / shots | Bolts left | Cleric incoming | Soldier incoming | Cover / Warning used |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | W12 | W19 | W20 | 11 / 40 / 35 / 24 | 14 / 24 | 0 | 6 | 0 | 2 / 2 |
| 2 | W12 | W13 | W13 | 20 / 28 / 35 / 26 | 16 / 19 | 8 | 0 | 1 | 2 / 1 |
| 3 | L21 | W17 | W16 | 0 / 35 / 12 / 35 | 16 / 22 | 2 | 11 | 1 | 5 / 1 |
| 4 | W13 | W13 | W14 | 12 / 40 / 35 / 35 | 13 / 18 | 6 | 0 | 1 | 1 / 2 |
| 9 | W14 | W14 | W12 | 26 / 40 / 35 / 35 | 12 / 17 | 7 | 0 | 0 | 2 / 0 |
| 14 | W14 | W18 | W19 | 6 / 40 / 35 / 0 | 14 / 18 | 9 | 3 | 0 | 3 / 4 |
| 19 | W13 | W17 | W17 | 20 / 40 / 35 / 7 | 16 / 24 | 0 | 0 | 0 | 1 / 2 |
| 816 | W15 | W21 | W13 | 24 / 30 / 35 / 27 | 10 / 17 | 7 | 0 | 1 | 1 / 1 |

## Ammunition use

| Across eight seeds | Prior b1 | Position only | Unity r1 |
| --- | ---: | ---: | ---: |
| Standard shot bolts | 31 | 26 | 7 |
| Sniper Shot bolts | 13 | 3 | 1 |
| Covering Fire bolts | 18 | 35 | 45 |
| Warning Shot bolts | 4 | 17 | 23 |
| Suppression Fire bolts | 39 | 39 | 42 |
| Overwatch reaction bolts | 65 | 84 | 83 |

Seed 1 exhausted all ammunition in round 16 at revision 639 (RespondOverwatch). He ended 3 subsequent turns with an unused Action (rounds 17, 18, 19).

Seed 19 exhausted all ammunition in round 17 at revision 650 (CoveringFire). He ended 0 subsequent turns with an unused Action.

## A closer look at seed 3

The b1 party lost. The positioning comparison and full r1 both won. In Unity the Soldier stepped forward at revision 161, spent a Tactical Reposition step at 212 and took a hit for 5 at 435. The Cleric accepted Command Step twice at revisions 506 and 534. Four Covering Fire penalties were consumed on attacks against her. None alone turned a hit into a miss on the recorded die. She lost 23 HP compared with 43 under b1. She ended on 12 HP, the Soldier on 35 and the Thief on 35. The Paladin was at zero. See [control events](traces/Unity/r1-3/control.tsv) and [command trace](traces/Unity/r1-3/seed3.tsv).

## Verification and limits

* The first Unity pass found an error on seed 14. The Soldier header assumed that only one Overwatch interval existed. The corrected header selects the greatest regular turn start like the native resolver. Only the view changed after preliminary review. [Regression evidence](hud/overwatch-fix.json) records the failure, corrected source digest, repeated checkpoints and checks against the latest interval. All eight final Unity fights and the separate HUD exercise ran on the correction.
* Seed 816 reached victory at revision 545. The first test then checked an inactive child label after the result screen had hidden the entire command panel. The corrected test requires the live controls to be hidden at the terminal screen and checks the current interval during play. A fresh Unity repeat produced identical save and trace hashes. Both test drivers and the initial log hash are retained. This correction changed no game files.
* [Multi-turn HUD verification](hud/watch-restore.txt) checks the seed 14 Soldier header on r153, r157, r166, two legal branches of r167 and r205. It calls the actual readout in a separate Unity Editor probe before and after full replay without writing to a player slot. [Packaged verification](watch-packaged.json) checks all six states from the Windows assemblies. Firing spent one bolt. Declining forfeited the watch without using one.
* [HUD exercise](hud/play.txt) uses seed 3 with a separate opening that leaves the watch unassigned. The test verified button center picks, sent UI Toolkit navigation events, aimed Covering Fire and opened the combat log. The forecast was 60%. A 14 + 7 hit AC 16, dealing 14 piercing and leaving nine bolts. Designating Overwatch at (9, 6) used the Bonus Action, with the Reaction and RNG unchanged. [Windows HUD replay](hud02-packaged.json) checked four saves, including the shot and designation.
* [23 focused cases](tests.json) cover native rules, command handling, observation, control and regression paths. [Package validation](package.json) is static. See [source hashes](source.json), [authority](authority.json), [compilation](UNITY_COMPILATION.json) and [build](BUILD_RESULT.json). The Windows development player started fresh on seed 9 using D3D11 in an isolated timing slot. [Startup](player02-smoke.json) recorded no restore. Windows replay uses the rebuilt managed assemblies separately from the running player. The launcher hash is unchanged across the two builds. [Managed assembly hashes](windows.json) isolate the correction to the Unity presentation DLL.
* The candidate’s C# assemblies resumed 24 older openings through the terminal state. The d1, m1 and b1 groups reproduced 3,527, 3,503 and 3,542 command rows respectively. Thirteen rows required sorting simultaneous HP changes for comparison. No save bytes were normalized. All opening and terminal saves matched. See the [continuation reports](legacy).
* [Full replay](replay/summary.json) covers 98 saves, including 74 exact earlier rows and 24 new Unity saves. Saved bytes, receipts and the terminal command trace are checked separately. The four HUD checkpoints and six watch-state checks are additional. [Editor diagnostics](editor-diagnostics.json) records Editor search-index exceptions and any network diagnostics separately from gameplay results.
* [Runs](runs.json) includes original file hashes. Shared Play Mode logs replace private local save and cache paths and trim line endings. Their published hashes are listed separately. The TSVs preserve the measured bytes. Local saves, player binaries and screenshots are retained outside Git. No performance, campaign-wide balance or production-readiness claim follows from this encounter.

## Reading the evidence

[Metrics](metrics.json) counts d20 shots separately from Suppression Fire. Damage on a rolled hit can exceed remaining HP. Enemy HP removed is clipped to actual losses on Soldier commands. Incoming attacks count resolved melee rolls including opportunity attacks and attacks on downed characters. A pending Shield prompt is not a roll.

[Control](control.json) distinguishes application from consumption. The Covering Fire margin test holds the selected die and defense fixed and adds back the two points on a miss. It does not simulate an alternate fight. Disadvantage can have multiple causes. Formation samples use end-of-turn coordinates, not tactical grants. The shoulder measure requires a living Paladin within two cells and the nearest living dwarf two to three cells away. The screen measure requires the Cleric within two cells, a dwarf within three and an angle of at least 135 degrees at the Soldier. Counts can overlap.

[Footwork](footwork.json) records consecutive reversals, adjacent enemies, ammunition exhaustion and displayed shot chances. The movement record alone cannot determine optimal play. To recompute these reports from this folder, use Python 3 with the retained traces.

```powershell
python drivers/metric/soldier_metrics.py Prior=traces/Prior Position=traces/Position Unity=traces/Unity -o metrics-check.json
python drivers/metric/soldier_control.py Prior=traces/Prior Position=traces/Position Unity=traces/Unity -o control-check.json
python drivers/metric/footwork.py traces > footwork-check.json
```
