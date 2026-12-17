# Thief Feint in Campfire Ambush

**TEST_ONLY · Level 4 Shadow Goblin Rake · f428e438ed6fae60d5af2023038268faa766ac95**

![The Thief strikes Deep Dwarf 3 after a successful Feint](SneakAttack.jpg)

## Play it

Start a fresh ambush and use the [scouted approach](../2026-12-17-campfire-scouted/README.md). To try Feint manually, keep Auto Party off or take over with Esc. Use Hide and position the Thief while staging. Declare an opening and resolve initiative. Let the Thief make any earned opening strike before using another ability. Feint relies on mutual sight and spends a Bonus Action. It belongs in combat.

On the Thief’s turn choose a stance, then choose **Feint** in Class. Pick **DEX** or **CHA** before clicking a visible dwarf within 10 ft who sees the Thief. Esc cancels the preview. The check is rolled only after confirmation. If successful, attack that dwarf with a weapon before the turn ends. The first matching attempt spends the benefit even if it misses. Attacking another target neither transfers nor spends it. Sneak Attack still needs its own conditions.

The [selector](FeintChoice1280.png), [Dexterity aim](FeintDEXAim1280.png) and [Charisma aim](FeintCHAAim1024.png) show the choice before confirmation. The [successful check](FeintDEXResult1280.png), [failed check](FeintCHAResult1024.png) and [recharge](FeintRecharge1280.png) show the consequences. These UI-only captures omit the battlefield. The [rendered Feint](Feint.jpg) and follow-through above come from Unity Play Mode.

## Source and mechanics

- [Thief card](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/classes/thief.md#L204-L212) and [roster](../../../../engine/com.decennium.foundation/Laboratory/Model/CampfireSourceRosterContent.cs#L85) establish the owned level-one selection and proficiency. The base modifiers are Dexterity +6 or Charisma +2, including PB once. No RP cost.
- [Resolution](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/CORE_RESOLUTION_PLAYTEST.md#L23-L33) uses a task check with the normal degree adjustments. The [review decision](ACCEPTANCE.json) applies the passive-check formula to Wisdom (Insight) and accepts mutual sight as the supported perception test. Each of the six Deep Dwarves has WIS 12 and no Insight proficiency, so 10 + 1 gives 11. This number is derived for the encounter. The bestiary supplies the Wisdom score.
- [Recharge 2](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/CLASS_PLAYTEST_RULES.md#L13-L19) applies to a successful or failed attempt. It falls to one at the next regular Thief start and zero at the following one. This fixed calendar contains no extra-turn mechanism. No out-of-combat activation or post-settlement clock was added.
- The [model](../../../../engine/com.decennium.foundation/Laboratory/Model/SourceCampfireFeint.cs) uses native authority, checks, equipment attacks and Bonus Action payment. The [profile](../../../../engine/com.decennium.foundation/Runtime/Core/CampfireFeintProfile.cs) and [codec](../../../../engine/com.decennium.foundation/Runtime/Persistence/SourceFeintCodec.cs) add paid check history only under the new `f1-` fingerprint on wire 134. Legacy profiles retain their earlier byte format and permissions. The benefit is derived from actual start ordinals and weapon attempts. The issued Thief has melee weapons. This evidence makes no claim for an unequipped ranged weapon or a separate reaction interrupt.

## What ran

The [native test](../../../../engine/com.decennium.foundation/Tests/EditMode/CampfireFeintCases.cs) covers equality on both skills, natural 1 and 20, failed and paid uses, hit and miss, immunity to duplicate submission, a different target, expiration, recharge, raw disadvantage, restore and replay. In the paired range control an actual dwarf steps to (5, 8). A wall blocks the Thief at (3, 8). On the same turn the Thief walks around it to (4, 10). Both positions are 10 ft from that target. Only the clear position offers both choices.

[Unity graphics Play Mode](FIELD.txt) ran a fresh encounter through the Soldier’s shot, the first Feint at r140 and the weapon strike at r141. Dexterity 5 + 6 succeeded at equality. Deep Dwarf 3 went from 40 to 26 HP. The [frame samples](frames.tsv) include readback cost. [32 UI checks](HUD_FEINT.txt) used registered callbacks and isolated fresh fixtures, including a real failed Charisma attempt and strict restore. No personal save was loaded. No manual pointer or frame-rate qualification is claimed.

The [Windows managed run](FEINT.json) used the same preparation and positioning with the Cleric at (8, 5). The opening attack missed. Six paid Feints and nine Sneak Attacks contributed to a **round 12 victory**. The Paladin ended at 32 HP, Cleric 21, Soldier 40 and Thief 21. The Cleric healed the wounded Thief for 38 HP over the fight and used Divine Smite three times. The Paladin used sword and shield, selected Mercy beneficiaries and resolved two Merciful Smites. The Soldier fired eleven Sniper Shots and reloaded once. The [450-command trace](feint.tsv) matched on replay including strict restoration after the first Feint. A [separate Soldier opening](soldier.tsv) spent one bolt. This is a managed run through victory, with rendered verification through the first Feint strike.

The initial role assertion expected Paladin healing as in the previous trace. This route ended with a healthy Paladin and a wounded Thief receiving healing. The Feint run checks for healing either one, while the old profile retains its original assertion. The earlier [round-26 limit](../2026-12-17-campfire-scouted/LIMIT.json) remains a limitation. No universal win, forced enemy targeting or difficulty adjustment is implied.

Use [Check-CampfireScouted.ps1](../../../../engine/UnityLaboratory/AgentScripts/Check-CampfireScouted.ps1) with `-Feint`, `-CompiledRun` pointing at the development player’s Managed directory and a fresh `-OutputDirectory`. Omitting `-Feint` tests the previous scouted profile. For the [Feint HUD probe](../../../../engine/UnityLaboratory/Assets/DecenniumCampfireTests/CampfireFeintProbe.cs), copy the native case’s two feint-ready checkpoints into `engine/artifacts/campfire-feint/fixtures`. The older limit probe still uses the [Part 15 fixture procedure](../2026-12-17-campfire-scouted/README.md).

[Source manifest](SOURCE.json) · [Compilation](UNITY_COMPILATION.json) · [Build](BUILD_RESULT.json) · [Player hashes](PLAYER_MANIFEST.json) · [Native](FOUNDATION.json) · [Compatibility](LEGACY.json) · [Package](PACKAGE.json) · [Prior scouted](SCOUTED.json) · [Ten-shot](PINCER.json) · [Original party](AUTO.json) · [Poison paths](POISONS.json)

Feint is the only new class ability in this increment. The other gaps in [the Level 4 ledger](../2026-12-17-campfire-scouted/LEVEL_FOUR.md) remain open, including Paladin Righteous Challenge and Bolstering Presence. No additional spell, ancestry or character grant has been introduced.
