# Campfire Ambush · Preserve the flank

This is a TEST_ONLY decision guide for level 4 Paladin, Cleric, Soldier and Thief against six CR 2 Deep Dwarves. The comparison uses the same preparation and eight seeds as [Team](../2026-12-30-campfire-team/README.md). Shade (x1) is the earlier Thief reference. Team (y1) is the previous playtest baseline at `e2fca26582fcffc97dce196a533e241aa0c55c46`. Flank (z1) is this candidate.

## What changed

The Paladin still shields adjacent allies. For himself, he saves the solo stance until after Guard or an ordinary melee attack when the Cleric cannot act or has less than 2 RP. Self healing keeps the existing quarter-health emergency threshold. When pressed from opposing directions at half health or lower by at least four adjacent visible enemies, he can spend Disengage to regroup. The Cleric must be able to act, have at least 2 RP and be within 15 feet on a clear line. This checks affordability. The Cleric still makes her own decisions.

The paid step must keep adjacent allies protected, screen an ally beside the Cleric, break the opposed pairs, avoid hazards and avoid gaining new contacts while retaining melee contact. The guide preserves a possible finishing swing, judged by the existing normal weapon damage ceiling. It pays first and evaluates the legal positions again. The move and attacks retain their normal costs.

The Thief no longer returns on the second contact alone. He can keep pressuring the rear while the Paladin is healthy. He still prioritizes support when the Paladin falls to half or cannot act. The Soldier limits automatic Command Step offers to one per recipient on that turn. This preserves manual input and offers to other allies. Native command rules, enemy decisions, class resources, rolls, damage, content authority and save formats remain unchanged.

Fresh ambushes select z1 with its own fingerprint and `campfire-flank-v1.ddsave` slot. Existing saves retain their guide. Load can fall back to the preceding slots. Repeat keeps the loaded profile. Keep the distinction between these guides when reproducing a result.

## Same eight fights

| Metric | Shade x1 | Team y1 | Flank z1 |
| --- | ---: | ---: | ---: |
| Victories out of 8 | 8 | 8 | 8 |
| Heroes standing out of 32 | 28 | 29 | 31 |
| Rounds | 122 | 121 | 121 |
| Paladin standing out of 8 | 4 | 6 | 7 |
| Paladin transitions to zero HP | 6 | 9 | 7 |
| Paladin deaths at end | 2 | 1 | 1 |
| Paladin HP lost | 614 | 721 | 629 |
| Paladin HP restored from all sources | 373 | 483 | 425 |
| Pincer rows / defense rows against standing Paladin | 174/202 (86.1%) | 178/228 (78.1%) | 153/230 (66.5%) |
| HP lost in those pincers | 578 | 617 | 500 |
| Dwarf attack records targeting the Paladin | 214 | 233 | 233 |
| Cleric HP lost | 90 | 40 | 42 |
| Soldier HP lost | 12 | 14 | 12 |
| Thief HP lost | 190 | 166 | 166 |
| Thief transitions to zero HP | 0 | 1 | 0 |
| Thief hits on isolated provision, relief or cargo guards | 32 | 10 | 30 |
| HP removed on those hits | 376 | 117 | 381 |
| All Thief hits | 100 | 88 | 94 |
| Coatings | 24 | 24 | 24 |
| Backstab hits | 5 | 5 | 5 |
| Unseen Sneak hits excluding Backstab | 5 | 4 | 5 |
| Sneak hits after round one | 62 | 64 | 63 |
| Distant Thief turn ends in melee / standing ends | 19/117 | 2/115 | 16/116 |
| HP lost after those distant melee ends | 118 | 10 | 107 |
| Wounded Thief turn ends | 33 | 10 | 19 |
| Wounded and distant in melee | 4 | 2 | 0 |
| HP lost after wounded distant melee ends | 11 | 10 | 0 |
| Wounded Cunning Movement uses | 16 | 5 | 10 |
| Of those, uses reducing adjacent enemies | 12 | 5 | 8 |
| Paladin Protective Stance uses | 3 | 7 | 6 |
| Cleric Healing Rites | 20 | 24 | 21 |
| Cleric Trauma Responses | 1 | 8 | 4 |
| Soldier rolled Overwatch shots | 73 | 84 | 72 |

The harassment measure counts actual hits against three original watch assignments when no other standing hero was adjacent to that enemy. These duties persist as dwarves move. It is a proxy for independent pressure, without assuming the target was still behind the formation or granting any flanking bonus. Distance uses Chebyshev cells. Distant means more than two cells from all other standing heroes. Melee here means an adjacent standing foe. Wounded means at most 17 of 35 HP. Subsequent losses count until the next Thief command or the end of combat. HP totals use per-command net changes from r125. Multiple drops can occur in one fight. The pincer measure uses rows with an attacker and positive Paladin HP before resolution.

### Outcomes in HUD order

HP columns show Paladin, Cleric, Soldier, Thief. Raw HP arrays store the Thief before the Soldier. The last five columns describe z1.

| Seed | y1 HP | z1 HP | Rounds | Paladin drops | HP lost | HP restored | Pincers |
| ---: | --- | --- | ---: | ---: | ---: | ---: | ---: |
| 1 | 1, 31, 40, 12 | 0, 13, 29, 2 | 17 | 1 | 63 | 23 | 9/10 |
| 2 | 21, 35, 40, 35 | 24, 35, 40, 12 | 12 | 0 | 56 | 40 | 21/24 |
| 3 | 30, 35, 40, 26 | 24, 35, 40, 33 | 16 | 0 | 52 | 36 | 23/35 |
| 4 | 13, 35, 40, 35 | 11, 28, 40, 23 | 13 | 3 | 96 | 67 | 24/27 |
| 9 | 0, 35, 40, 1 | 13, 35, 40, 3 | 14 | 1 | 95 | 68 | 32/35 |
| 14 | 1, 35, 40, 35 | 15, 28, 40, 25 | 16 | 1 | 93 | 68 | 11/27 |
| 19 | 16, 35, 40, 18 | 11, 35, 40, 21 | 19 | 1 | 96 | 67 | 7/40 |
| 816 | 0, 0, 26, 5 | 18, 35, 40, 35 | 14 | 0 | 78 | 56 | 26/32 |

Flank finished with 31 heroes standing compared with 29 in Team. The Paladin ended on his feet in seven fights, with 92 fewer HP lost and 58 fewer HP restored. The count of post-opening dwarf attack records targeting him stayed at 233. HP loss on the other three heroes combined stayed at 220. The Cleric took two more and the Soldier two fewer. The Thief took the same total damage.

* [Seed 1](traces/Unity/z1-1/seed1.tsv) regressed from a Paladin at 1 HP to a death. The Cleric healed him from 5 to 15 at r252. A natural 20 dealt 16 at r268 and another dwarf struck him while down at r276. His death count across the eight remains one. Seed 4 still required three recoveries.
* The Paladin finished at 13 and 18 HP on seeds 9 and 816, respectively. He had finished both at zero in Team, including a death on 816. The Thief finished seed 1 at 2 HP and seed 9 at 3 HP.
* The Thief regained most of Shade’s independent pressure, with 30 isolated watch hits for 381 HP. **The risk changed.** He finished 16 turns away from allies in melee, up from two. He lost 107 HP in those intervals. All 16 began above half HP. When wounded, eight of ten Cunning Movement uses reduced adjacent foes. None of the 19 wounded turn ends left him both distant and in melee. His exposure is still worth watching.
* Soldier rolled Overwatch shots decreased from 84 to 72. The guide still uses the same shot and damage rules. Combat totals alone cannot identify the contribution of any single preference.

* [Seed 14](traces/Unity/z1-14/seed14.tsv) round 4, 19 HP, Cleric 3 RP. Paid Disengage at r291, moved from (7,7) to (6,6) at r292, then selected UseProtectiveStance.
* [Seed 19](traces/Unity/z1-19/seed19.tsv) round 3, 19 HP, Cleric 4 RP. Paid Disengage at r237, moved from (7,7) to (7,6) at r238, then selected UseProtectiveStance.

See the [comparison](comparison.json), [position and withdrawal records](positioning.json) and [Unity traces](traces/Unity). Run `python drivers/flank_metrics.py` from this folder to check both summaries. The sample is fixed and informed the tuning. It does not estimate performance on unseen seeds.

## Rejected tactics and recovery

[Pilot results](pilots.json) include unfinished runs as censored observations. These were separate C# experiments, excluded from the eight Unity results. [Selected adverse traces](pilots/) preserve the losses, the declined-offer loop, the unsuccessful disengagement and the abandoned seed 9 line. Pilot H passed up a swing against a 3 HP opponent on 816. Pilot I retreated with no Cleric RP on seed 9 at r368. At r1443 the Thief and Soldier were both at zero. We stopped that run without a verdict. Only the revised profile was qualified. Pilot saves are private test fixtures.

* Pilot C repeated offers and responses for 513 recorded commands in round 12. Pilot D matches through r548 and reaches a real defeat. None of the ten Unity trials encountered a Command Step offer. The separate C# [reproduction](refusal/result.json) starts a fresh seed 1 using the final DLLs. It plays the prescribed inputs through r546, then lets the guide choose. [Control rows](refusal/control.tsv) record offer, refusal, Tactical Assessment and end turn at r547–550. A manual repeat was still legal. All 550 receipts matched the reference. This intentionally scripted branch is distinct from the eight normal starts.
* Two supplementary Unity cases check seed 14. A held opening reaches victory at r602 in round 16 with all four standing. [The historical stalled position](stall.json) replays 640 original inputs to r764. The Soldier drops the empty crossbow, retrieves his dagger, moves and attacks. The recorded branch ends in defeat at r852, round 33. Progress is the regression criterion. The placeholder still shows a crossbow when using the dagger.

## Verification

* [Compilation](compilation.json) has 877 source hashes. The [static scan](package.json) covers 1,871 package inputs. [32 distinct focused checks](tests.json) passed, including the profile, affordable retreat, guide refusal and predecessor controls. The screen case was also run at compilation. This targeted pass excludes the full engine and Edit Mode suites.
* [Ten fresh Unity 6000.3.28f1 Play Mode processes](runs.json) used two isolated D3D11 editor projects. A driver submitted the native party guide and enemy decisions from preparation and sampled the mounted scene and HUD (252 observations). Auto Party was visually off. This exercise did not click through the HUD. Independent C# runs matched 40 traces and 31 save pairs byte for byte. No whole round consisted solely of stance selections and end turns. See [Unity inputs](unity-source.json) and the [original stall input](stall-origin.json).
* Editor diagnostics include 10 x UnityEditor.Search.SearchDatabase startup indexing exception, 1 x Unity Curl error 35. No unclassified error or exception was reported by the scan. The Windows build succeeded with zero build errors or warnings.
* [Eight y1 continuations](legacy/continued.json) matched 3,816 command rows and ending save bytes. The resumed roster order and its display key differed, with the same positions. See also the [previous reference hashes](legacy/references.json).
* [Windows x64 Development player](windows/windows.json) passed startup and the historical HUD save checks. The packaged assemblies were tested outside the player against [184 saves](windows/replay/summary.json) including the 31 new ones. This check included 45,010 receipts and 28,275 rows. All 153 predecessor records matched. The [additional per-command comparison](windows/per-command/summary.json) covers seven of those same saves and includes all 88 commands after the old stall checkpoint.
* Windows launcher SHA-256 `0e74ad636ce1132a6165c348645008943dc1a5201978378827adf1d52de0312e`. Packaged LabModel SHA-256 `f6c6ce0c8e6e73d74fdc6bea32e7074c5ed8a5e39a36c9d103ad4b1e65445433`. Use the managed DLL hashes to distinguish builds.

The review packet contains the source, patch, review images and these reports. Save bytes, screenshots, binaries, caches and temporary projects remain local. The full trial drivers require local staging inputs. Both metrics checks use only these committed records.
