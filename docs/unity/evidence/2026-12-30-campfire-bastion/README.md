# Campfire Ambush | Paladin survival and Thief support

**Seed 1 ended with the Paladin at 16/40 HP after one rescue.** Previously he had 1 HP after two rescues. He lost 23 fewer HP and needed 5 fewer HP from the Cleric. The Thief finished at full health and delivered three hits to isolated enemies from the rear posts, up from two. The other seven standard fights played out the same.

The Cleric still spent all her RP on seed 1. She used the last point one round earlier, took 5 more damage and finished 6 HP lower. Her total healing across the eight fights stayed at 373 HP. The benefit is a smaller share going to the Paladin and one fewer emergency rescue. This test does not establish more healing in reserve.

This compares [Rampart b2](../2026-12-30-campfire-rampart/README.md) at `cb688dbec6735348d57e996d39197330c708c7de` with Bastion c2. Both use the level 4 Paladin, Cleric, Soldier and Thief against six CR 2 Deep Dwarves. The change is confined to the TEST_ONLY Campfire party guide, its profile, save selection and tests. Stats, costs, damage, dice, manual choices, enemy and Cleric priorities, and the save format remain unchanged. New launches use c2 with `campfire-bastion-v1.ddsave`. Restored encounters keep their profile.

## What the guide now does

* **Paladin healing.** When he is at half HP or less, Merciful Smite still prioritizes revivals and usable base points. On a tie the guide favors usable points for him. Secondary Mercy effects can make the final HP gains different.
* **Holding the line.** After spending his Action at half HP or less he can stay beside an active Cleric with a clear line of effect when one visible enemy remains outside his reach. An active Soldier or Thief above half HP must be within 10 feet of that foe. If any living companion is already in melee with that foe, this hold is ruled out. The check uses what the Paladin can see.
* **Thief support.** When the active Paladin is at half HP or less, an unhurt Thief can also step back into support after attacking a lone adjacent opponent while staying in reach of that opponent. At full HP he may circle to create a pincer from outside support. This needs movement for both steps and a currently offered adjacent way back into support. The next options are checked after every command. A return is conditional. Existing target priorities, planned strikes, Feint commitments and preferred escapes still apply.

## Seed 1 in the Unity journal

The [previous fight](traces/Rampart/b2-1/seed1.tsv) and [new fight](traces/Unity/c2-1/seed1.tsv) first differ at revision 191. Merciful Smite previously moved the Paladin from 18 to 20 and the Thief from 29 to 32. The new allocation brought the Paladin to 22 and left the Thief at 29. At r206 the Cleric used Divine Invocation for 8 HP to the Paladin and 6 to the Thief. Previously she used Healing Rite for 10 to the Paladin. Three more Rites consumed the remaining RP by r332 in round 5. The previous last point went to Sacred Chant at r366 in round 6.

At r444 the Paladin fell. The Cleric took 10 damage at r452 and used Trauma Response at r455. The earlier fight needed two Trauma Responses, at r428 and r488. The reduced healing includes less self-healing by the Paladin, 24 HP down from 27. The Cleric made five commands restoring his HP, down from eight, including chant pulses.

The Thief dealt 29 to dwarf 06 at r519 and stepped to (9,8) at r520. The Paladin finished dwarf 02 and stayed at (7,6) beside the Cleric at r585-586. The Thief hit 06 again and used Cunning Movement at r596-597. At r611 the Paladin used Lay on Hands to go from 11 to 16, then closed to (10,7). At r624 the Thief circled to (10,10), used Feint, hit with a pincer at a displayed 93.75% chance, then returned to (9,9) at r627. The Soldier finished the last 10 HP with Overwatch at r631. The fight ended at r632 in round 16, one round later. Later decisions and random draws can diverge. These logs do not identify a specific avoided hit.

## Eight standard fights

| Across eight fights | Rampart | Bastion |
| --- | ---: | ---: |
| Victories | 8 | 8 |
| Heroes standing | 32 | 32 |
| Rounds | 119 | 120 |
| Party HP lost | 821 | 792 |
| Paladin HP lost | 651 | 628 |
| Attacks targeting Paladin | 257 | 259 |
| Pincers on standing Paladin | 156 | 158 |
| HP lost to those pincers | 482 | 484 |
| Paladin falls to zero | 5 | 4 |
| Paladin HP restored | 458 | 450 |
| From his own abilities | 126 | 123 |
| From the Cleric | 332 | 327 |
| Cleric commands restoring Paladin HP | 59 | 56 |
| Paladin revivals by the Cleric | 5 | 4 |
| Trauma Responses | 4 | 3 |
| Healing Rites | 24 | 23 |
| Divine Invocations | 5 | 6 |
| Cleric HP restored to all including herself | 373 | 373 |
| Healing delivered to Thief by Cleric | 37 | 43 |
| Cleric self-healing | 4 | 3 |
| Cleric HP lost | 15 | 20 |
| Soldier HP lost | 6 | 6 |
| Soldier Overwatch rolls | 71 | 73 |
| Thief HP lost | 149 | 138 |
| Thief hits on isolated rear post enemies | 33 | 34 |
| HP removed on those hits | 426 | 458 |
| Thief pincer attacks | 75 | 75 |
| Thief attacks | 100 | 100 |
| Thief hits | 90 | 88 |
| Total HP taken off live targets by the Thief | 1,272 | 1,272 |
| Thief Backstab hits | 5 | 5 |
| Sneak hits after round 1 | 58 | 58 |
| Thief distant melee endings | 12 | 12 |
| Thief HP lost following those endings | 72 | 72 |

The Thief landed two fewer hits on seed 1, 10 of 13 instead of 12 of 13. He removed the same 183 HP from live targets, with 58 instead of 26 against isolated rear post enemies. He still had ten pincer attacks on seed 1. The Paladin remained a frequent target. He faced 23 pincers while standing, up from 21 on seed 1. The Cleric ended two turns with her Action unspent at r484 and r620 after her RP ran out. Seed 9 still left the Thief at 3 HP. Three of the four rescues used Trauma Response. The fourth was a Healing Rite at r327 in seed 14.

| Seed | Rounds | Paladin | Cleric | Soldier | Thief | Paladin falls | Cleric HP to Paladin, b2 to c2 | Thief pincers |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 16 | 16 | 25 | 40 | 35 | 1 | 49 to 44 | 10 |
| 2 | 12 | 24 | 35 | 40 | 12 | 0 | 36 to 36 | 10 |
| 3 | 16 | 24 | 35 | 40 | 33 | 0 | 34 to 34 | 9 |
| 4 | 13 | 17 | 35 | 34 | 24 | 0 | 49 to 49 | 7 |
| 9 | 14 | 13 | 35 | 40 | 3 | 1 | 43 to 43 | 14 |
| 14 | 16 | 19 | 28 | 40 | 25 | 1 | 45 to 45 | 7 |
| 19 | 19 | 11 | 35 | 40 | 21 | 1 | 38 to 38 | 8 |
| 816 | 14 | 18 | 35 | 40 | 35 | 0 | 38 to 38 | 10 |

The raw HP order is Paladin, Cleric, Thief, Soldier. The table above uses the HUD order. Loss counts actual HP lost, bounded at zero. Healing counts actual HP restored, including recovery from zero. Pincers count attacks with the bonus, including misses. For the back-line comparison we count hits on standing members of the original provision, relief and cargo watch group with no other standing hero adjacent at the time. Dwarves can move away from their posts. Distant melee means the Thief ended a turn adjacent to an opponent and more than two cells from every other standing hero. Exposure runs until his next command or the end of battle.

[Comparison](comparison.json), [positioning](positioning.json) and [healing and first differences](dependency.json) are computed from the retained journals. Run `python -B drivers/bastion_metrics.py` and `python -B drivers/dependency.py` in this directory to reproduce them. These seeds informed development. Eight wins do not predict a win rate on unseen seeds.

## Alternatives and controls

[Exploratory C# trials](pilots.json) used b2 with model overlays. The healing change alone in A reduced isolated hits on seed 1. Directing Soldier fire toward the Paladin's attackers in E left both the Cleric and Paladin at zero. Holding back alone in H transferred damage to the Thief. K still lost a pincer. P gave the Thief 9 extra damage on seed 14 when a companion was already in melee. Q excluded that hold and required a healthy active flanker other than the Cleric. Selected adverse journals are retained in [pilots](pilots/). The eight-seed results use the separately compiled c2 release.

The first compile of the focused probe found a local variable used before declaration. Further checks caught an overly broad hold condition and an incomplete synthetic dagger request. Those issues were corrected before the qualifying source was frozen.

[Two additional seed 14 runs](stall.json) are excluded from the eight standard fights. A held opening finished with all four standing in round 16 at r602. The historical stalled branch replayed the first 640 combat commands to r764 with the Soldier out of ammunition. He put down the crossbow, retrieved a dagger, advanced and attacked. Play continued to a round 33 defeat at r852. His model still displays the crossbow while he uses the dagger.

## Verification

[Compilation](compilation.json) covered 886 inputs and the [static package check](package.json) covered 1,889. All [38 distinct focused cases](tests.json) passed, including the choice case also run during compilation. These include detached choice probes. The full regression and Unity Edit Mode suites were outside this pass.

[Ten fresh Unity Play Mode sessions](runs.json) in isolated Unity 6000.3.28f1 D3D11 projects used a command driver from preparation through combat. It sampled the mounted HUD and scene 250 times. It submitted the guide directly with Auto Party off. Manual targeting and the toggle were outside this test. There were no Command Step records. Independent C# processes matched all 40 trace pairs and 31 save pairs byte for byte. See the [source inventory](unity-source.json). Editor diagnostics recorded 10 x UnityEditor.Search.SearchDatabase startup indexing exception. The scan found no unclassified exceptions or errors.

[Eight b2 continuations](legacy/README.md) started from the old opening saves at r124. All 3,880 command rows agreed after allowing for three simultaneous HP lists printed in a different order on seed 14. The roster and display key order after decoding differed in all eight headers. Opening and terminal saves matched in all 16 comparisons.

The [Windows x64 Development player](windows/windows.json) built with zero errors and warnings. Fresh D3D11 launches on seeds 1 and 14 and four HUD save checks passed. [Strict replay](windows/replay/summary.json) exercised the packaged assemblies outside the player. All 277 saves matched across 70,008 receipts and 43,541 checked rows, including 246 unchanged predecessor records. The [per-command checks](windows/per-command/summary.json) cover seven of the same saves and all 88 decisions after the historical stall.

Launcher SHA-256 `0e74ad636ce1132a6165c348645008943dc1a5201978378827adf1d52de0312e`. Packaged LabModel SHA-256 `1959b2ec3d13c4762b058f3f1a9ddc4b98dfbfa6ef80794a861085f04cb6ae49`. Use the managed assembly hashes to distinguish builds.

The review archive includes the source patch, changed files and scene images. Binaries, screenshots, saves and test projects remain local. Full execution drivers depend on their local staging inputs.
