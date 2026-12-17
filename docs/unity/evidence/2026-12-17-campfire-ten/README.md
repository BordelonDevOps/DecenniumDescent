# A split ambush with the ten-shot Soldier

The Campfire Ambush Windows demo starts a new **TEST_ONLY** encounter with the Soldier holding a two-handed repeating heavy crossbow. He has 10 bolts loaded, 20 in reserve, chain mail and no shield. The party still has the choice to prepare poisons. Existing five-shot saves keep their original equipment, grip and ammunition.

## Try the opening

This route uses the default seed, manual control and no optional poison Watch. Coordinates are map cells. North increases Y and east increases X regardless of camera rotation. Each step is one adjacent cell. The party approaches on the near side of the wall. Crossing a corner too early can start combat.

1. Skip the Watch, select the Thief and enter the campsite. Wait for his next action, choose **Hide**, then let it complete. Keep him behind cover.
2. Walk the Thief one cell north and three west to (1,3). Walk the Soldier four east to (7,2). Move the Cleric one north and two east to (6,2), then the Paladin one north and two east to (5,2).
3. With the Soldier selected, choose **Begin ambush → Sniper Shot**. You can declare from behind the wall. Initiative rolls now. In this run no dwarf detected anyone before the declaration and all six were surprised.
4. The Thief acts first. Choose **Guarded**, step north to (1,4) and end his turn. Hold there through the second round. The Soldier uses **Focused**, steps east to (8,2) and targets the visible Deep Dwarf 2 with Sniper Shot. Confirm on the dwarf. The shot missed and spent one bolt. There are nine left. Keep shooting on later turns without reloading after each shot.
5. Let allies engage before committing the Thief. In the shorter win the Thief switched to **Aggressive** for rounds 3–8 and back to **Guarded** in round 9. Use the stance control to set the next turn. The Soldier prioritizes visible wounded targets. A normal reload transfers up to five real bolts for an Action. In these wins the two paid reloads fell in rounds 11 and 17.

[Fresh Soldier](FieldTenShot.png) · [Opening choices](FieldOpen.png) · [First target](FieldAim.png) · [First shot](FieldFired.png) · [Unity Play Mode log extract](FIELD.txt)

## Outcomes

| Thief decisions after round 2 | Finish | Sniper Shots | Thief strikes | Survivors |
|---|---|---|---|---|
| [Existing role guide](ADAPTIVE.json) | Victory in round 18, [485 commands](adaptive.tsv) | 16 | 9 including 4 Sneak Attacks | Soldier 40 HP, Paladin 2 HP, Thief alive at 0 HP. Cleric died in round 11. |
| [Stay Guarded](PINCER.json) | Victory in round 19, [504 commands](pincer.tsv) | 17 | 9 including 4 Sneak Attacks | Soldier 40 HP, Paladin 3 HP. Cleric and Thief died. |

Both victories used the same opening and ordinary enemy decisions. The first shot did no damage. The Soldier eventually fired the killing shot in the 18-round run. Each run was repeated from a fresh start, with a canonical save and restoration at declaration (revision 35) and after the first shot (revision 43). The full command sequences, RNG states and terminal saves matched. Both traces also matched independent runs against headless assemblies.

The [script](../../../../engine/UnityLaboratory/AgentScripts/Check-CampfirePincer.ps1) makes legal player decisions using the existing role guide and specific instructions for the flanks, targets and stances. Its optional `-AdaptiveThief` switch selects the 18-round route. The in-game Auto Party toggle does not stage this maneuver automatically. These examples establish two wins on one seed. They do not measure general balance or guarantee survival.

## Authority and compatibility

The [equipment source](../../../../DescentReviewChanges/ReviewBible/docs/mechanics/EQUIPMENT_ACQUISITION_PLAYTEST.md) at lines 95 and 99 establishes two hands, a five-shot baseline, one bolt per attack and up to five carried bolts per paid reload. The owner requested this specific Soldier start loaded with a two-handed ten-shot crossbow and no shield. The exception is confined to the new Campfire profile. Removing the shield reduces AC from 18 to 16. The initial allocation consumes no action or clock time and adds no handling or reload receipts.

The new weapon uses `campfire.repeating-heavy-crossbow-10.v1`. The profile adds `t1-` before the digest in the TEST_ONLY completion fingerprint. The resulting 96-character identity is distinct from the older hexadecimal suffix. The wire version remains 134. A restore selects the recorded policy. Restart constructs a new ten-shot session. There is no automatic save conversion, extra attack, surprise bonus, hidden enemy disclosure, forced aggro or damage adjustment.

## Verification

Implementation `635e31aaa63ff0ad24c90675f9cd7f638aaceed7` follows [the remembered stance work](../2026-12-17-campfire-stance/README.md). [Source hashes](SOURCE.json) cover 29 implementation paths and 28 evidence files. [Review record](ACCEPTANCE.json).

- [Native case](FOUNDATION.json) and [28 legacy cases](LEGACY.json) exercise ordinary shots, Sniper Shot, Warning Shot, Covering Fire, Overwatch, spent actions, empty and partial magazines, ten consecutive attacks, reload limits, actual hand conflicts, corrupt wire counts, duplicate requests and strict restore. The focused test deliberately holds opposing turns. Insufficient stock uses a detached policy query. Cancellation uses a real five-shot preparation reload. The ten-shot profile starts full and cannot expend a bolt in preparation.
- [Unity compilation](UNITY_COMPILATION.json) and [package validation](PACKAGE.json) passed. All 551 shared sources matched across the 791 headless and 597 Unity inputs. [Full runner](FullBatch.cs.txt), [final runner](BatchRunner.cs.txt) and [batch extracts](PLAYMODE.txt) record the Editor passes. [41 ten-shot checks](HUD_TEN.txt), [39 prior stance checks](HUD_STANCE.txt), [24 poison checks](HUD_POISON.txt) and [23 party checks](HUD_CHECK.txt) passed. [1024×640](Ready1024.png) and [1280×720](Ready1280.png) are offscreen HUD checks.
- [Windows development build](BUILD_RESULT.json) and [player manifest](PLAYER_MANIFEST.json) for Unity 6000.3.28f1. The first Windows build supplied the assemblies for both pincer runs and the [five poison paths](POISONS.json) and [530-command legacy victory](AUTO.json). Core, Persistence and LabModel were byte-identical to the final rebuild after a width correction. The legacy results match the earlier baseline.
- The field captures use Unity Play Mode, real button callbacks, route commands, target preview and confirmation through the first shot. They preceded the final empty-reserve wording and narrower HUD spacing. The fights continued to completion in the compiled simulation checks. Physical mouse input, standalone frame rates and other seeds were outside this check. No owner saves were opened.

To reproduce, run `engine/tools/Test-Foundation.ps1 -CaseName campfire_ten_shot_native` under PowerShell 7. Run the pincer script with `-CompiledRun` pointing to the output DLL directory or the player's `CampfireAmbush_Data/Managed` directory and `-OutputDirectory` pointing to a separate evidence folder for each strategy. Use a new PowerShell process for each set of assemblies. The Editor field check uses `-batchmode -force-d3d11 -campfirePincer -executeMethod CampfireFieldCapture.Start` on the laboratory project with graphics enabled.
