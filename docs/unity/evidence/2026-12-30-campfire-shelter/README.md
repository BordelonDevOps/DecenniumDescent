# Campfire Ambush · Safer approaches for the Thief

Both guides won all eight fights. With Shelter, all four heroes finished standing in every fight. The Thief continued attacking isolated sentries and took 16 less damage across the sample. **The Paladin still needed two emergency revivals in seed 1 and finished with 1 HP.** His total damage taken, healing and knockdowns all increased.

This is a TEST_ONLY change to the party guide for four level 4 heroes against six CR 2 Deep Dwarves. The prior Flank guide (z1) is the accepted [baseline](../2026-12-30-campfire-flank/README.md) at `e8e175ce895c004261d3bc16232d11505c75044e`. Fresh games use Shelter (a2). Loading an older save retains its own guide. The new save path is `campfire-shelter-v1.ddsave`. Manual choices, enemy behavior, combat math, character resources, RNG implementation and save format are unchanged.

## Why the Paladin died

In the [original fight](traces/Flank/z1-1/seed1.tsv), the Paladin faced three adjacent enemies when he issued Righteous Challenge and five when he used Lay on Hands. He healed from 8 to 13 at r239, then fell to 5. Shield stopped a hit at r249. Healing Rite restored him to 15 at r252 and left the Cleric with 1 RP.

* At r268, dwarf 05 rolled a natural 20 for 16 damage. The Paladin dropped to zero.
* At r276, dwarf 04 critically hit the downed Paladin for 11. That counted as two failures. His HP could not fall further, so HP changes alone miss this event.
* At r277, the Paladin's turn began. His death save was a natural 2. The third failure killed him. The Cleric's next action came at r286.

The [native replay and seven controlled alternatives](diagnosis/README.md) show the life transitions. Earlier stance, self-healing, repositioning and different reactions did not establish a reliable rescue. Several choices lost the encounter. Changing commands can change later dice consumption.

## How the new guide plays

1. When Cunning Movement is recharging, look for a visible enemy within three cells threatening a companion and already under the Soldier's active Covering Fire. The effect guides target selection and grants no new bonus.
2. When a shared threat is within reach and has at most one third of its HP, favor finishing it over switching to an isolated contact above 10 HP. Keep planned strikes, committed Feints and potential low-HP finishes.
3. When injured, break equal contact-risk ties in favor of a melee square within two cells of a standing companion. The Thief can still approach alone.

[Seed 1](traces/Unity/a2-1/seed1.tsv) first diverged at r157. The [Soldier log](traces/Unity/a2-1/control.tsv) records Covering Fire on dwarf 03 from r132 until r161. The Thief moved to (5,9) and struck 03 at r158 for 18. He hit it again at r209, then used Cunning Movement. The Paladin finished it at r238. The Thief applied poison and struck 05 at r257 for 27.

At r277, the new Paladin had lost 41 HP and recovered 26, leaving 25 HP. He later lost another 74 HP and recovered 50. The Cleric used Trauma Response at r428 and r488, each time restoring him from zero to 1. The Paladin's own guide did not change. These results establish survival on this replay. They do not demonstrate stronger defense.

[Seed 2](traces/Unity/a2-2/seed2.tsv) first diverged at r331. The injured Thief stepped to (9,9) instead of (9,10) and still coated his weapon and hit dwarf 06 for 12. His total loss stayed at 29 HP. The support tie-break removed the pincer bonus against 06 at r333, r395 and r424. The forecasts fell from 75%, 75% and 90% to 65%, 65% and 80%. All three rolls still hit and removed the same 12, 10 and 9 HP. This is a real accuracy cost even though the observed damage was unchanged. The other six seeds had matching command, target, position, HP, roll and RNG columns throughout combat.

## Comparison

| Measure | Flank | Shelter |
| --- | ---: | ---: |
| Victories | 8 | 8 |
| Heroes standing out of 32 | 31 | 32 |
| Paladin standing out of 8 | 7 | 8 |
| Paladin knockdowns | 7 | 8 |
| Paladin HP lost | 629 | 681 |
| Paladin HP restored | 425 | 478 |
| Pincers against the standing Paladin | 153/230 (66.5%) | 165/252 (65.5%) |
| Cleric HP lost | 42 | 22 |
| Soldier HP lost | 12 | 0 |
| Soldier Overwatch rolls | 72 | 73 |
| Thief hits / attacks | 94 / 106 | 92 / 103 |
| Thief hits on isolated sentries | 30 | 30 |
| HP removed on those hits | 381 | 385 |
| Thief pincer attacks | 76 | 73 |
| Successful Backstabs | 5 | 5 |
| Weapon coatings | 24 | 24 |
| Distant melee endings / Thief turn endings | 16/116 | 13/115 |
| HP lost after distant melee endings | 107 | 72 |
| HP lost after supported melee endings | 59 | 78 |
| Total Thief HP lost | 166 | 150 |
| Thief knockdowns | 0 | 0 |

All 16 HP of the Thief's total improvement came from seed 1, where he took 17 damage instead of 33. Two of the three fewer distant melee endings came from seed 2. There, 18 HP of damage moved into the supported category. Neither profile ended a turn in distant melee with 17 HP or less. Seed 9 remains close for the Thief at 3 HP.

The back-line measure counts hits on an enemy assigned to provisions, relief or cargo watch with no other standing hero adjacent to that enemy. This uses initial duties as a proxy. It does not require the dwarf to stay at his original post. A distant melee ending means the Thief ends his turn adjacent to an enemy and more than two grid cells from every other standing hero. Distance counts diagonals as one cell. Damage is counted until his next command or the end of combat. The damage window measures association and includes attacks from other opponents.

HP columns below list Paladin, Cleric, Soldier and Thief. Raw party HP in thief.tsv and comparison.json lists the Thief before the Soldier. The last two columns show distant melee endings / HP lost afterward. Rounds and knockdowns reflect the new guide.

| Seed | Flank HP | Shelter HP | Rounds | Paladin knockdowns | Flank exposure | Shelter exposure |
| ---: | --- | --- | ---: | ---: | ---: | ---: |
| 1 | 0, 13, 29, 2 | 1, 31, 40, 21 | 15 | 2 | 2 / 28 | 1 / 11 |
| 2 | 24, 35, 40, 12 | 24, 35, 40, 12 | 12 | 0 | 3 / 29 | 1 / 11 |
| 3 | 24, 35, 40, 33 | 24, 35, 40, 33 | 16 | 0 | 2 / 0 | 2 / 0 |
| 4 | 11, 28, 40, 23 | 11, 28, 40, 23 | 13 | 3 | 2 / 0 | 2 / 0 |
| 9 | 13, 35, 40, 3 | 13, 35, 40, 3 | 14 | 1 | 2 / 19 | 2 / 19 |
| 14 | 15, 28, 40, 25 | 15, 28, 40, 25 | 16 | 1 | 1 / 0 | 1 / 0 |
| 19 | 11, 35, 40, 21 | 11, 35, 40, 21 | 19 | 1 | 3 / 22 | 3 / 22 |
| 816 | 18, 35, 40, 35 | 18, 35, 40, 35 | 14 | 0 | 1 / 9 | 1 / 9 |

See [outcomes](comparison.json), [positioning](positioning.json) and [first differences and individual exposure windows](coordination.json). Run `python drivers/shelter_metrics.py` and `python drivers/coordination.py` from this directory to recompute them. These eight seeds guided development and do not estimate a general win rate.

## Negative results and controls

[Exploratory C# trials](pilots.json) ran separate model overlays on the previous profile. They are excluded from the Unity results. The broad approach preference in B and E stranded seed 9 at the round 60 diagnostic cutoff. All heroes were at zero. F used Disengage before emergency healing and lost seed 1. G and I ended seed 9 with both Paladin and Thief down. Only K's priorities moved to the separately identified a2 profile. Interrupted trials have no terminal verdict.

[Two extra seed 14 starts](stall.json) tested a held opening and the historical stuck position. Holding the opening produced a round 16 victory at r602 with all four standing. In the historical branch the first 640 inputs reproduced the exhausted Soldier at r764. He dropped his crossbow, retrieved his dagger, moved and attacked. This branch ended in defeat at r852 in round 33. The test checks that play can continue. The placeholder model still shows the crossbow during dagger combat.

## Verification

[Compilation](compilation.json) lists 880 inputs. The [package scan](package.json) covers 1,877. All [34 distinct focused cases](tests.json) passed. The choice case also ran during compilation. Its detached ranking probes supplement the simulations. The full engine regression and Edit Mode suites were outside this pass.

[Ten fresh Unity Play Mode sessions](runs.json) used isolated D3D11 projects with a driver submitting commands from preparation. The driver observed the mounted HUD and scene 250 times. The driver submitted the guide directly with Auto Party off. Neither the toggle nor manual targeting was tested. No Command Step was observed in these trials. Separate C# runs matched 40 trace pairs and 31 save pairs byte for byte. [Unity inputs](unity-source.json) bind the runs to the reviewed files. The editor diagnostics include 10 x UnityEditor.Search.SearchDatabase startup indexing exception, 1 x Unity Curl error 35. The scan found no unclassified errors or exceptions.

[Eight z1 continuations](legacy/continued.json) matched 3,869 command rows by content and all opening and terminal save bytes. Three simultaneous HP change lists in seed 14 at r360, r388 and r417 have a different display order. Roster header order and related display keys also changed after decoding. See [the compatibility report](legacy/README.md). [Reference hashes](legacy/references.json) identify the previous saves.

The [Windows x64 Development player](windows/windows.json) built with no build errors or warnings. Startup on fresh seed 14 and four HUD restore checks passed. [Strict replay](windows/replay/summary.json) used the packaged assemblies outside the player. All 215 saves matched across 53,335 receipts and 33,356 checked rows, including 184 unchanged predecessor records. The [per-command controls](windows/per-command/summary.json) cover seven of these same saves and all 88 decisions after the historical stall.

Launcher SHA-256 `0e74ad636ce1132a6165c348645008943dc1a5201978378827adf1d52de0312e`. Packaged LabModel SHA-256 `8daa3cd148bbb6ce8ebb0fa3ceddd33d7a4bc8def0a37d99fe7c4350289bda1b`. Use the managed assembly hashes to distinguish builds.

The review archive includes the source patch and images. Screenshots, binaries, saves and isolated test projects remain local. Full trial drivers require their staging inputs.
