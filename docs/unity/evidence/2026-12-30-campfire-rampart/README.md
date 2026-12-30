# Campfire Ambush · Paladin defense and Thief pincers

Both guides won the eight standard fights with all four heroes standing. The Paladin lost 30 less HP, needed 20 less HP restored and fell five times instead of eight. **The Cleric supplied 11 more HP to him.** His own healing fell by 31. The Thief recovered all three missing pincer bonuses in seed 2 and had one fewer turn ending in distant melee across the eight fights.

These results cover the TEST_ONLY Campfire party guide for the level 4 Paladin, Cleric, Soldier and Thief against six CR 2 Deep Dwarves. [Shelter](../2026-12-30-campfire-shelter/README.md) at `873b7b576dd2e08d4c4e6609400392d36c832371` is the a2 reference. Fresh games use Rampart (b2) with `campfire-rampart-v1.ddsave`. Restored saves retain their existing profiles. Combat rules, resources, manual actions, enemy choices for a given state, RNG algorithms and save format remain unchanged.

## What changed for the Paladin

* Under pressure from four or more adjacent enemies, the guide can pay for Disengage at up to 60% health. Above half health the new square must retain at least two contacts. The existing checks for a funded Cleric, avoiding new contacts, breaking a pincer, maintaining a screen and preserving a finishing blow still apply.
* If he would spend Lay on Hands on himself, he can take Guard when he has more than 5 HP, his shield is ready, the adjacent Cleric has less than 2 RP and one visible adjacent opponent is at half health or better. The guide requires an available Guard, checks the line to the Cleric and avoids consecutive Guard turns. Guard never replaces an already selected ally heal or self-heal at 5 HP or below. The guide can still choose its own healing first if an injured ally is conscious.

In [seed 4](traces/Unity/b2-4/seed4.tsv) at 22/40 HP he paid for Disengage at r217, stepped from (7,7) to (7,6) at r218 and entered Protective Stance at r219. He held contact with the two enemies at (8,7) and (8,6) while standing next to the Cleric at (7,5). Incoming pincers against him fell from 24 to 15. He lost 80 HP instead of 96, went down zero times instead of three and ended at 17 HP. He restored 8 HP himself instead of 29. The Soldier took 6 HP of damage at r458 instead of finishing untouched. The Cleric supplied 49 instead of 38.

In [seed 14](traces/Unity/b2-14/seed14.tsv) he chose Guard at 9 HP at r511 and delayed a self-heal until r538. His defense rose from 20 to 22 for the r523 attack. The roll of 15 plus 3 missed either way. Later commands and rolls diverged. He lost 79 HP instead of 93 and healed himself for 13 instead of 23. The Cleric still supplied 45 HP. The change in the fight cannot be attributed to a blocked hit at r523.

These two fights account for all the reduction in Paladin damage and healing. **Seed 1 remains precarious.** Trauma Response revived him twice, at r428 and r488, and he ended with 1 HP. In seed 9 the Thief ended with 3 HP.

## How the Thief earns the bonus

When hurt, the Thief still ranks visible contact risk first on approach. He favors a pincer with support or an adjacent supported alternative and movement for two steps. He can also circle one foe if supported, a clear Cunning Movement exit is offered and he has not moved. The guide checks the available actions again after moving or striking. Support means proximity to an active companion. It does not guarantee cover or reserve an exit. If necessary, he can step back into support while remaining in reach of the same enemy.

The [prior](traces/Shelter/a2-2/seed2.tsv) and [current](traces/Unity/b2-2/seed2.tsv) seed 2 traces show the same three attacks on dwarf 06 at (10,9). The Soldier was at (10,3). Attacking from (9,10) instead of (9,9) changed the angle from 90 to 135 degrees. This earned the existing +2 to hit. The rolls and HP removed stayed the same.

| Prior → current revision | Hit chance | d20 | HP removed | Next action |
| --- | --- | ---: | ---: | --- |
| 333 → 333 | 65% → 75% | 15 | 12 | Step to (9,9) |
| 395 → 396 | 65% → 75% | 17 | 10 | Step to (9,9) |
| 424 → 427 | 80% → 90% | 6 | 9 | Cunning Movement to (8,11) |

The net gain was two pincer attacks. Seed 2 gained three and seed 4 had one fewer. The Thief struck more isolated sentries, but made three fewer total attacks and dealt less damage overall.

## Comparison

| Measure | Shelter | Rampart |
| --- | ---: | ---: |
| Victories | 8 | 8 |
| Heroes standing out of 32 | 32 | 32 |
| Paladin standing out of 8 | 8 | 8 |
| Paladin knockdowns | 8 | 5 |
| Paladin HP lost | 681 | 651 |
| Paladin HP restored | 478 | 458 |
| Pincers against the standing Paladin | 165/252 (65.5%) | 156/256 (60.9%) |
| Paladin HP lost to pincers while standing | 536 | 482 |
| Paladin HP restored by himself | 157 | 126 |
| Paladin HP restored by Cleric | 321 | 332 |
| Paladin Lay on Hands uses | 27 | 21 |
| Cleric Healing Rite uses | 23 | 24 |
| Cleric Trauma Response uses | 6 | 4 |
| Cleric HP lost | 22 | 15 |
| Soldier HP lost | 0 | 6 |
| Soldier Overwatch rolls | 73 | 71 |
| Thief hits / attacks | 92 / 103 | 90 / 100 |
| Thief hits on isolated sentries | 30 | 33 |
| HP removed on those hits | 385 | 426 |
| Thief pincer attacks | 73 | 75 |
| Thief damage to live targets | 1304 | 1272 |
| Sneak hits after round one | 64 | 58 |
| Successful Backstabs | 5 | 5 |
| Weapon coatings | 24 | 24 |
| Distant melee endings / Thief turn endings | 13/115 | 12/115 |
| HP lost after distant melee endings | 72 | 72 |
| HP lost after supported melee endings | 78 | 77 |
| Distant endings without adjacent enemies | 64 | 69 |
| Enemy attacks targeting the Thief | 25 | 25 |
| Total Thief HP lost | 150 | 149 |
| Thief knockdowns | 0 | 0 |

The exposure count did not rise on any seed. The damage afterward shifted between fights. In seed 1 a step at r526 moved an 11 HP loss into the supported category. In seed 4 the Thief took 11 HP of damage after distant melee endings instead of zero. His total loss there fell from 12 to 11. In seed 14 he drew one additional attack with unchanged HP loss. No Thief turn at 17 HP or below ended in distant melee. He spent more turns far from allies without adjacent enemies, with no damage during those windows.

The back-line measure counts hits on an enemy assigned to provisions, relief or cargo watch with no other standing hero adjacent to that enemy. This uses initial duties as a proxy. It does not require the dwarf to stay at his original post. A distant melee ending means the Thief ends his turn adjacent to an enemy and more than two grid cells from every other standing hero. Distance counts diagonals as one cell. Damage is counted until his next command or the end of combat. The damage window measures association and includes attacks from other opponents.

HP columns below list Paladin, Cleric, Soldier and Thief. Raw party HP in thief.tsv and comparison.json lists the Thief before the Soldier. The last two columns show distant melee endings / HP lost afterward. Rounds and knockdowns reflect the new guide.

| Seed | Shelter HP | Rampart HP | Rounds | Paladin knockdowns | Shelter exposure | Rampart exposure |
| ---: | --- | --- | ---: | ---: | ---: | ---: |
| 1 | 1, 31, 40, 21 | 1, 31, 40, 21 | 15 | 2 | 1 / 11 | 0 / 0 |
| 2 | 24, 35, 40, 12 | 24, 35, 40, 12 | 12 | 0 | 1 / 11 | 1 / 11 |
| 3 | 24, 35, 40, 33 | 24, 35, 40, 33 | 16 | 0 | 2 / 0 | 2 / 0 |
| 4 | 11, 28, 40, 23 | 17, 35, 34, 24 | 13 | 0 | 2 / 0 | 2 / 11 |
| 9 | 13, 35, 40, 3 | 13, 35, 40, 3 | 14 | 1 | 2 / 19 | 2 / 19 |
| 14 | 15, 28, 40, 25 | 19, 28, 40, 25 | 16 | 1 | 1 / 0 | 1 / 0 |
| 19 | 11, 35, 40, 21 | 11, 35, 40, 21 | 19 | 1 | 3 / 22 | 3 / 22 |
| 816 | 18, 35, 40, 35 | 18, 35, 40, 35 | 14 | 0 | 1 / 9 | 1 / 9 |

See [outcomes](comparison.json), [positioning](positioning.json) and [first differences and individual exposure windows](coordination.json). Run `python drivers/rampart_metrics.py` and `python drivers/coordination.py` from this directory to recompute them. These eight seeds guided development and do not estimate a general win rate.

## Negative results and controls

[Exploratory C# trials](pilots.json) used model overlays with the previous profile. A relaxed the retreat threshold without retaining two contacts. The Thief finished seed 14 at zero. C and F moved damage onto the Thief in seed 1. A broader Guard choice in I doubled Paladin knockdowns there. Interrupted runs have no terminal verdict. The separate b2 qualification matched the aggregate and per-seed measures for H.

[Two extra seed 14 starts](stall.json) tested a held opening and the historical stuck position. Holding the opening produced a round 16 victory at r602 with all four standing. In the historical branch the first 640 inputs reproduced the exhausted Soldier at r764. He dropped his crossbow, retrieved his dagger, moved and attacked. This branch ended in defeat at r852 in round 33. The test checks that play can continue. The placeholder model still shows the crossbow during dagger combat.

## Verification

[Compilation](compilation.json) lists 883 inputs. The [package scan](package.json) covers 1,883. All [36 distinct focused cases](tests.json) passed. The choice case also ran during compilation. Its detached ranking probes supplement the simulations. The full engine regression and Edit Mode suites were outside this pass.

[Ten fresh Unity Play Mode sessions](runs.json) used isolated D3D11 projects with a driver submitting commands from preparation. The driver observed the mounted HUD and scene 249 times. The driver submitted the guide directly with Auto Party off. Neither the toggle nor manual targeting was tested. No Command Step was observed in these trials. Separate C# runs matched 40 trace pairs and 31 save pairs byte for byte. [Unity inputs](unity-source.json) bind the runs to the reviewed files. The editor diagnostics include 10 x UnityEditor.Search.SearchDatabase startup indexing exception, 1 x Unity Curl error 35. The scan found no unclassified errors or exceptions.

[Eight a2 continuations](legacy/continued.json) matched 3,875 command rows by content and all opening and terminal save bytes. Three simultaneous HP change lists in seed 14 at r360, r388 and r417 have a different display order. Roster header order and related display keys also changed after decoding. See [the compatibility report](legacy/README.md). [Reference hashes](legacy/references.json) identify the previous saves.

The [Windows x64 Development player](windows/windows.json) built with no build errors or warnings. Startup on fresh seed 14 and four HUD restore checks passed. [Strict replay](windows/replay/summary.json) used the packaged assemblies outside the player. All 246 saves matched across 61,665 receipts and 38,442 checked rows, including 215 unchanged predecessor records. The [per-command controls](windows/per-command/summary.json) cover seven of these same saves and all 88 decisions after the historical stall.

Launcher SHA-256 `0e74ad636ce1132a6165c348645008943dc1a5201978378827adf1d52de0312e`. Packaged LabModel SHA-256 `72890eb8802027e06850315ff1055a5004ad5578ba0b1ca39773454400ebe13f`. Use the managed assembly hashes to distinguish builds.

The review archive includes the source patch and images. Screenshots, binaries, saves and isolated test projects remain local. Full trial drivers require their staging inputs.
