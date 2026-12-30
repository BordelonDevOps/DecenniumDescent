# Campfire Ambush · Party cohesion and recovery

The new TEST_ONLY party guide uses the same four level 4 characters, six CR 2 Deep Dwarves, preparation route and combat rules as x1. Start a fresh encounter to use y1. It has a separate `campfire-team-v1.ddsave` slot. Loading an x1 save preserves the original guide, including the old decisions at ammunition exhaustion. Keep the prior saves. There is no automatic conversion.

## Seed 14

Three runs answer different questions. The two additional runs are excluded from the standard eight.

| Run | Outcome | What changed |
| --- | --- | --- |
| Standard | Victory, round 16 | The Thief withdrew after striking. The Paladin finished at 1 HP after two Trauma Responses. |
| Hold at revision 130 | Victory, round 13 | The Thief ended the turn at (5,9) after the first strike. All four finished above zero, with 25 HP on the Paladin. Only that one command changed by hand. |
| Exact former stall | Defeat, round 33 | A fresh y1 session repeated the original x1 inputs up to the exhausted Soldier's decision at revision 764. The new guide then played freely to the end. |

In the original C# alternate opening the Soldier's last shot was at revision 752. He stood alone at (9,0) with 1 HP, no bolts and five offered moves. He could see dwarf 06. The old guide looked for a reload, then ended the turn. Rounds 28 through 76 consisted of 588 stance and turn-ending commands with no HP change or movement. The diagnostic stopped at revision 1351. That cutoff belongs to the probe.

For the exact regression the runner used the old profile to recover the original inputs. The tested session started with an empty profile at revision zero and reached the same opening at revision 124. It compared each of 640 committed records through revision 764, including automatic enemy steps. It did not transplant a save, force a winner or adjust a die. At 765 the Soldier dropped the crossbow, at 766 he drew the dagger and across two turns he moved eight squares to (10,8). He attacked at revisions 787, 801 and 829, even standing back up and recovering his dagger before the last attempt. The last two removed 3 and 5 HP. The game ended normally at revision 852. See [the original stall](traces/OriginalStall/hold-14.tsv), [available commands](traces/OriginalStall/hold-check-14.tsv), [the new run](traces/Stall/y1-14/seed14.tsv) and [branch check](stall.json).

## Party decisions

* **Soldier** keeps his normal ranged priorities and reloads while stock exists. At actual exhaustion the guide checks custody, physical access, readiness and pending claims before giving up the crossbow. It uses one offered handling command at a time. Closing for melee requires a ready weapon. This addresses the demonstrated case with a recoverable sidearm. An inaccessible dagger does not create a weapon, a move or an assured resolution.
* **Paladin** keeps the existing challenge, group protection and ally defenses. Against multiple visible contacts he can spend the existing Protective Stance on his own exposed position at half HP or lower. If the Cleric is dead, down or has less than the 2 RP needed for a Rite, he can use his remaining touch pool earlier against multiple active threats.
* **Cleric** retains her rules and guide. Changes in spacing and timing affect healing and recovery opportunities. Finishing standing can follow a drop and a recovery.
* **Thief** considers two visible opponents next to a standing Paladin a reason to help earlier. He still honors planned strikes, Hide and poison costs, and looks for safe Cunning Movement exits. When hurt or under pressure he favors exits close to an active ally after checking cover. The policy does not read a hidden observer's detection outcome.

## Eight standard Unity fights

Values below are terminal HP. Zero and alive is different from death. Only positive HP counts as standing.

| Seed | Rounds | Paladin | Cleric | Soldier | Thief |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 14 | 1 | 31 | 40 | 12 |
| 2 | 12 | 21 | 35 | 40 | 35 |
| 3 | 15 | 30 | 35 | 40 | 26 |
| 4 | 14 | 13 | 35 | 40 | 35 |
| 9 | 16 | 0, alive | 35 | 40 | 1 |
| 14 | 16 | 1 | 35 | 40 | 35 |
| 19 | 14 | 16 | 35 | 40 | 18 |
| 816 | 20 | dead | 0, alive | 26 | 5 |

| Measure | Previous x1 | Team y1 |
| --- | ---: | ---: |
| Victories / rounds | 8 / 122 | 8 / 121 |
| Heroes standing | 28 / 32 | 29 / 32 |
| Paladin standing / dead | 4 / 2 | 6 / 1 |
| Paladin drops / HP lost / HP restored | 6 / 614 / 373 | 9 / 721 / 483 |
| Pincers against a standing Paladin | 174 / 202 (86%) | 178 / 228 (78%) |
| Protective Stance / Trauma Response uses | 3 / 1 | 7 / 8 |
| Cleric / Soldier / Thief HP lost | 90 / 12 / 190 | 40 / 14 / 166 |
| Living Thief turns ending distant in melee | 19 / 117 | 2 / 115 |
| HP lost following those exposed endings | 118 | 10 |
| HP lost after ending in melee close to allies | 65 | 153 |
| Thief attacks on isolated targets while the Paladin had 2+ contacts and over 20 HP | 21 / 41 | 2 / 46 |
| Thief direct HP removed from living enemies | 1,281 | 1,286 |
| Backstab hits / poison coatings / unseen follow-up Sneak hits | 5 / 24 / 5 | 5 / 24 / 4 |
| Isolated hits on provision, relief and cargo watches | 32 | 10 |
| Soldier Overwatch shots / after an attack | 73 / 62 | 84 / 74 |
| Unused Actions, Paladin / Cleric / Soldier / Thief | 0 / 9 / 2 / 2 | 1 / 3 / 0 / 1 |

**Limits.** The Paladin took more damage, fell more often and faced more pincers in absolute terms. His survival depended on more healing. He barely survived seeds 1 and 14, ended at zero on 9 and died on 816. On 816 the Cleric also finished alive at zero. The Thief shifted attacks toward the front, lost less HP overall and finished all eight standing but fell once. The guide still exposes the front line. The results are specific to this formation and eight deterministic seeds.

Distance here means more than two five-foot grid squares from every positive-HP ally, using Chebyshev distance. Melee means adjacent to a standing dwarf. Subsequent loss runs to the next Thief command and is an association only. Isolated targets have no other standing ally of the Thief adjacent. Unused Actions are regular turn ends at positive HP with the Action unspent, regardless of movement and bonus actions. See [comparison.json](comparison.json) and run `python drivers/team_metrics.py` from this directory to recompute the tables.

## What changed in the fight

On seed 14 the Thief normally takes Cunning Movement to (5,11) at revision 130. He can help hold the front from (5,9) instead. With the same opening inputs up to that decision the second approach leaves the Paladin 24 HP higher at victory. One favorable alternative is insufficient reason to require the Thief to hold position in every fight.

The Paladin fell three times in seed 1 and twice each in 14 and 19. Each of those fights ended with him standing. On seed 9, 24 of 25 incoming attacks against the standing Paladin had a pincer. On seed 816 it was 25 of 27. These are the two standard fights where he did not finish standing. Across the eight runs, the Cleric used Healing Rite 24 times, up from 20. The Paladin regained 118 HP via Lay on Hands, up from 70. All eight standard fights ended with no Cleric RP left.

## Selection and boundaries

The [five C# pilots](pilots.json) include the rejected three-contact withdrawal rule, earlier armor use, and the Soldier pincer-ranking trial that lost seed 3. The final guide uses the half-HP stance, earlier healing and two-contact response. Review corrections required a reachable sidearm and recognition of a dead Cleric. No pilot save is used as a player save. No seed-specific policy or new damage, stealth, ammunition, resource, encounter, AI authority or enemy rules were added.

## Verification

* The [build input](compilation.json), [29 unique focused checks](tests.json) and [static package validation](package.json) cover this change. The sidearm check was run directly and again with the focused cases. This was a targeted pass. It excludes the full engine suite and interactive UI qualification.
* [Ten fresh Unity 6000.3.28f1 Play Mode processes](runs.json) used two isolated D3D11 editor projects. A driver submits native party decisions and enemy actions, starting from preparation, and samples the mounted Campfire scene and HUD (249 stable observations). The Auto Party button was off. No UI clicks are implied. Each trial matched its separate C# run byte for byte on all four traces and on all retained save pairs (40 traces and 31 saves in total). None spent a whole round only selecting stances and ending turns. The [driver inputs](unity-source.json) and [original branch origin](stall-origin.json) identify the exact sources.
* Editor log scan recorded 1 x UnityEditor ILPP cleanup exception, 10 x UnityEditor.Search.SearchDatabase startup indexing exception, 1 x Unity Curl error 35. No unclassified exceptions or errors were reported by the scan. Windows BuildReport returned success with zero errors and warnings. A nonfatal Curl 35 certificate message appeared in the build log.
* [Eight x1 continuations](legacy/continued.json) from the old openings matched all 3,819 command rows and final save bytes. [Older comparison records](legacy/references.json) identify reference hashes only. The guide does not migrate or rewrite historical saves.
* [Win64 Development player](windows/windows.json) started fresh on seed 14 using D3D11 in a separate test slot. Four historical HUD saves passed. The [packaged DLL replay](windows/replay/summary.json) ran in separate processes against 153 saves (122 prior and 31 new). The [supplemental replay](windows/per-command/summary.json) includes the same seven special-branch saves and verifies all 88 commands following the stall checkpoint. It does not add seven distinct saves. The Windows launcher SHA-256 is `0e74ad636ce1132a6165c348645008943dc1a5201978378827adf1d52de0312e`. The packaged LabModel SHA-256 is `1acb8111929ead31736caf21ed9cbbe630523b755f3cb6f4912074b692246d18`. Use the managed DLL hashes to distinguish builds.
* The second screenshot of the Soldier in the review packet shows the placeholder still carrying the crossbow during melee. The HUD and recorded command show the dagger. A model swap and animation pass remain outside this guide change.

Raw save files, Windows binaries, editor projects and the four review images stay local. Trace rows, checksums, driver sources and summaries are retained here. The drivers record a specific staging layout and reference fixtures, so the full Unity and Windows runs require those local inputs. The metrics check can run directly from this evidence folder.
