# The Paladin holds the line at Campfire Ambush

**Part 17 · TEST_ONLY · Windows development player · `e0ed5e98a97c61209227198636d06f9c770feb77`**

![The Paladin challenges Deep Dwarf 4](RighteousChallenge.jpg)

## Play it

Choose a fresh ambush. Saved encounters keep their original abilities and rules. Leave Auto Party off for manual targeting, or press Esc to take over. Position the Paladin with his longsword and shield at the edge of the camp. Give the Cleric a clear approach just behind him. Resolve the opening and initiative, then select a combat stance on the Paladin’s turn.

* **Class → Bolstering Presence.** Click one to three allies on the field or their portraits, including the Paladin if desired. Click again to remove someone. Confirm the selection to spend one Bonus Action and the short-rest charge. Each recipient within 15 ft must see the Paladin and be seen by him. Self-selection is allowed. The blue badges show actual temporary HP.
* **Class → Righteous Challenge.** On another turn, click a visible dwarf within 30 ft. A committed attempt spends a Bonus Action and the encounter use, even on a successful Wisdom save. A failed save imposes disadvantage on attacks against others while that dwarf sees the living Paladin. The dwarf keeps its own decisions. The penalty ends at the end of that dwarf's next regular turn.
* The Paladin can still swing his sword with his Action. Use the Cleric's Healing Rite for a wounded ally or Divine Invocation for a group. Auto Party prioritizes injured allies and begins prioritizing the Paladin at 8 missing HP, behind a downed ally. This threshold guides the demo's choices and does not change the class rules.

[Challenge targeting](GuardianChallengeAim1280.png) · [Resisted save](GuardianChallengeResult1024.png) · [Three selected allies](GuardianBolsterChoice1280.png) · [Granted temporary HP](GuardianBolsterResult1024.png)

### Recreate the recorded formation

[See the field just before the opening attack](Staging.jpg). The coordinates below are simulation cells. The fire is at (8,8).

1. Prepare Bloodleech, start the approach and use Hide with the Thief. Take the west side of the rocks to (5,9), behind Deep Dwarf 3.
2. Send the Soldier along the southern edge to (12,2). Bring the Paladin around the west end to (6,7). Take one more step east to (7,7) for the exposed formation in the recording. Move the Cleric around the east end to (8,5).
3. Coat the Thief's shortsword and ready the Cleric's mace. The mace was a setup choice in this run. Healing does not require a mace.
4. Open on Deep Dwarf 3 with the Thief's melee attack in Aggressive stance. Let it resolve before turning on Auto Party. The Thief missed this particular opener despite having advantage.

## What happened in two fresh fights

Both began with the same four level-four builds, six unmodified CR 2 Deep Dwarves and seed 1. The Thief used Hide, moved, applied prepared poison and opened with a weapon. The Soldier covered the flank. The only setup change between these two runs was one extra eastward step by the Paladin. This changes legal targets and the subsequent sequence of rolls.

| Formation | Result | What the Paladin and Cleric did |
| --- | --- | --- |
| [Paladin at (6,7)](GUARDIAN.json) | Victory in round 14, 502 commands | 14 Guarded sword-and-shield turns. All eight melee attacks on him missed. Healing restored 29 HP to the Thief and 25 to the Cleric. All four survived with 40, 2, 40 and 15 HP in party order. |
| [Paladin at (7,7)](FRONTLINE.json) | Defeat in round 17, 544 commands | The Paladin was targeted by 19 melee attempts over the whole encounter, including attacks while down. The Cleric restored 15 HP to him. The more exposed position demonstrates the defensive abilities and the risk of overextension. |

[Winning trace](baseline.tsv) · [Exposed front line trace](frontline.tsv) · [Soldier opening](frontline-soldier.tsv)

| Exposed front line | Observed event |
| --- | --- |
| [r129](BolsteringPresence.jpg) | Paladin, Cleric and Thief each gained 2 temporary HP. At r159 the Thief absorbed 2 on a critical hit. |
| [r172](RighteousChallenge.jpg) | Deep Dwarf 4 rolled 3 + 1 against DC 12 and failed. |
| [r189](ShieldHit.jpg) | The Paladin took 5 damage and fell to 35 HP. |
| [r201](ChallengeMiss.jpg) | Deep Dwarf 4 attacked the Thief. At +5 against AC 13 the first die of 8 would hit. Disadvantage selected 7 for a total of 12, a miss. |
| [r214](DivineInvocation.jpg) | Divine Invocation restored 5 HP to the Paladin and 13 to the Thief with Mercy. |
| [r275](HealingRite.jpg) | Following a critical hit the Cleric restored the Paladin from 17 to 27 HP with Healing Rite. |

The [field log](FIELD.txt) and [frame timings](frames.tsv) are from graphics Play Mode through r279. The capture used the real targeting and Auto Party controls programmatically. Camera framing, shield brace, challenge, rally and healing gestures follow committed events. The clip is a silent excerpt. It was recorded before the final outgoing sight check for Bolstering. All three recipients were legal in both versions. The corrected Windows player assemblies reproduced the same command traces and outcomes. The complete fights were run in the managed simulation. The HUD-only captures intentionally omit the scene.

## Source and limits

The [Paladin cards](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/classes/paladin.md#L188-L218) and [shared targeting rules](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/CLASS_PLAYTEST_RULES.md#L21-L33) govern both automatic level-two grants. The Paladin has CHA +2 and proficiency +2. The dwarves have WIS +1 with no Wisdom save proficiency. Ordinary saves succeed on ties. This gives DC 12 and a baseline 50% failure rate. No enemy AI, equipment, stats or abilities were changed.

The [model](../../../../engine/com.decennium.foundation/Laboratory/Model/SourceCampfireGuardian.cs) checks actual perception. Scouting alone cannot authorize a target. Losing sight suspends the Challenge attack penalty and reacquiring sight restores it before expiry. Bolstering is granted once and no continuing distance check is required. Only a strictly stronger temporary HP grant replaces an existing one. Unspent owned points and each unused +2 save benefit expire on the Paladin's next regular Start. Absorption and qualifying saves spend their own benefits independently. [Isolated tests](../../../../engine/com.decennium.foundation/Tests/EditMode/CampfireGuardianCases.cs) exercise one-way sight, loss and reacquisition, death, partial and full absorption, equal and stronger grants and the typed save consumer. The fear control uses the shared save resolver. The charm control tests the same one-use benefit. The six dwarves produce neither effect.

The [g1 profile](../../../../engine/com.decennium.foundation/Runtime/Core/CampfireGuardianProfile.cs) and [save extension](../../../../engine/com.decennium.foundation/Runtime/Persistence/SourceGuardianCodec.cs) cover one encounter without a short rest. Earlier wire 134 profiles retain their bytes and behavior. The [history limit](../2026-12-17-campfire-scouted/LIMIT.json) still applies. Protective Stance and remaining unconnected abilities are outside this increment.

## Verification

Run `engine/tools/Test-Foundation.ps1 -CaseName campfire_guardian_native` in PowerShell 7. The [native report](FOUNDATION.json) covers seven strict checkpoints. [Compatibility](LEGACY.json) uses the same compiled libraries. [Static package validation](PACKAGE.json) and [Unity compilation](UNITY_COMPILATION.json) are separate checks. The two inventories contain 800 and 605 entries with 557 shared C# paths matching by SHA-256.

Run [Check-CampfireScouted.ps1](../../../../engine/UnityLaboratory/AgentScripts/Check-CampfireScouted.ps1) with `-Guardian`, the development player's Managed directory as `-CompiledRun` and a fresh `-OutputDirectory`. Add `-FrontLine` for the second route. Both replays restore seven checkpoints, including the active grants, and compare the complete trace and final save bytes. For the [HUD probe](../../../../engine/UnityLaboratory/Assets/DecenniumCampfireTests/CampfireGuardianProbe.cs), copy the first route's ready.bin to engine/artifacts/campfire-guardian/fixtures. [44 Guardian HUD assertions](HUD_GUARDIAN.txt) ran at two resolutions. The other 162 assertions cover earlier HUD paths. The first development run exposed a missing preview cost, now checked alongside actual payment. GPT identified the one-way sight issue during source review. Both corrected checks passed on the final code. For a fresh Play Mode capture use `-batchmode -force-d3d11 -executeMethod CampfireFieldCapture.Start -campfireMotion -campfireGuardian -campfireThrough 279` with the UnityLaboratory project.

[Source files](SOURCE.json) · [Windows build](BUILD_RESULT.json) · [Player hashes](PLAYER_MANIFEST.json) · [Comparisons](COMPARISON.json) · [GPT review](ACCEPTANCE.json)
