# Campfire Ambush · Level 4 capability ledger

**TEST_ONLY · Scouted setup · 17 December 2026.** All four characters have four recorded levels. Each still has gaps. This is a source and code inspection. **Connected** means the selected policy has a command or effect path. Conditions, costs and timing still apply. **Missing** means no such path was found for this encounter. No new gameplay test or Unity acceptance is claimed here.

The [roster](../../../../engine/com.decennium.foundation/Laboratory/Model/CampfireSourceRosterContent.cs#L67) establishes the builds, starting resources and known spells. The [scenario](../../../../engine/com.decennium.foundation/Laboratory/Model/CampfireSourceScenario.cs#L49) selects `CreateScoutedPolicy` over the ten-shot profile. Check `SourceCampfireCommand`, discovery and [session options](../../../../engine/com.decennium.foundation/Laboratory/Model/CampfireSourceSession.cs#L120) before counting a capability. An allocation, icon or handler confined to another profile does not establish execution.

## Selected party

| Character and branch | Starting HP / AC | Initiative | Level 4 increases | Starting pools |
|---|---|---|---|---|
| Mountain Dwarf Paladin · Oath of Mercy | 40 / 19 | +0 | STR 18, CON 16 | 4 RP, 20 Lay on Hands |
| Nomadic Human Cleric · Bishop, Radiance | 35 / 18 | +2 | WIS 18, CHA 12 | 9 RP, 5 Conviction |
| Mountain Dwarf Soldier · Commander | 40 / 16 | +5 | DEX 16, WIS 13 | 10 bolts loaded, 20 reserve |
| Shadow Goblin Thief · Rake | 35 / 15 | +9 | DEX 18, CON 16 | 3 RP, zero prepared doses |

AC describes the initial kit. Initiative shows the modifier before situational effects. The Soldier has chain mail and a two-handed repeating crossbow. The [ten-shot issue](../2026-12-17-campfire-ten/README.md) excludes the old shield and its +2 AC. Earlier saves retain their own profiles.

## Class features

Code references below use [Laboratory/Model](../../../../engine/com.decennium.foundation/Laboratory/Model) unless marked [Core](../../../../engine/com.decennium.foundation/Runtime/Core). The [build packet](../2026-12-03-campfire-content-handoff/packet/Decennium_Descent_Campfire_Character_and_Enemy_Builds.md) fixes the selected branches. Alternatives outside those builds are excluded.

### Paladin

| Status | What the player can use or what remains | Evidence |
|---|---|---|
| Connected | **Lay on Hands** spends an Action with a free hand at touch range. Heal 1–4 HP or pay 5 points to cure Poisoned. The disease-save mode remains unavailable. | `SourceCampfireLayOnHands.cs`, `UseLayOnHands` |
| Connected | **Divine Strike / Merciful Smite** is one own-turn melee-hit choice. Pay 1 RP for 1d6 or 2 RP for 2d8 radiant, once per round. Allocate half the actual radiant damage rounded down, capped at 3 healing. | `SourceCampfireSmite.cs`, `ResolveMercifulSmite`, `AllocateMercifulSmiteHealing` |
| Connected | **Aura of Mercy** selects up to three qualifying allies within 10 ft at the Paladin's start. Healing and necrotic reduction have separate limits. **Blessing of the Meek** costs 2 RP, applies healing and conditional AC, and checks casting requirements. Martial proficiency and the chosen Defense style contribute to the issued weapon and armored AC. | `SourceMercyRules.cs`, `SourceCampfireBlessing.cs`, `SourceMeleeWeaponRules.cs`, `SharedCharacterAdvancement.cs` |
| **Missing** | **Righteous Challenge** has a declared encounter capacity only. It needs a Bonus Action, one use per encounter, a perceived enemy within 30 ft and a WIS save. Failure imposes conditional disadvantage against other creatures through the target's next turn. The enemy retains its choices. | [Paladin rules, lines 188–196](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/classes/paladin.md#L188), `paladin.base.righteous-challenge` |
| Missing | Divine Sense, Protective Stance and its interception Reaction, Sacred Touch stabilization and inspection, and Bolstering Presence. No disease-save path establishes Divine Health. | `paladin.md` lines 98–236 and 299–318, roster levels 1–3 |

### Cleric

| Status | What the player can use or what remains | Evidence |
|---|---|---|
| Connected | **Healing Rite** costs 2 RP. **Consecrate** costs 2 RP and creates a timed zone. Consecrated Ground, Radiance and Aura of Faith apply to qualifying events, including conditional Rite healing and Aura saves. All six foes are Humanoids, so the Undead attack penalty has no recipient. | `SourceCampfireHealing.cs`, `SourceHealingClassRules.cs`, `SourceCampfireConsecration.cs`, `SourceMeleeClassRules.QualifyAura` |
| Connected | **Divine Smite** is a ranged Action costing 1 Conviction even on a miss. **Divine Invocation** spends 2 from that same pool plus 3 RP for Radiance healing of 1–3 eligible allies and a possible cure. Divine Favor and Conviction Pool support these resources. | `SourceCampfireDivineSmite.cs`, `SourceCampfireInvocation.cs`, `cleric.conviction` |
| **Missing** | **Sacred Chant** initiation, concentration and maintenance, plus **Sermon of Purpose** moving its single Conviction gain to pulse two. The issued healer's kit does not establish Battlefield Medic Trauma Response. | [Cleric rules, lines 308–316 and 374–382](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/classes/cleric.md#L308), `cleric.arch.sermon-of-purpose` |

### Soldier

| Status | What the player can use or what remains | Evidence |
|---|---|---|
| Connected | **Sniper Shot** costs an Action, Bonus Action and bolt. **Covering Fire** and **Warning Shot** each spend an Action and bolt with separate recharges. Ordinary attacks use d10, Sniper d12 and Overwatch d8 before applicable modifiers. Reload moves at most five real bolts per Action. | [Sniper amendment](../../SOLDIER_SNIPER_SHOT_RULE_DECISIONS.md), `SharedWorldRangedCombat.cs`, Core `CampfireTechniquesProfile.cs` |
| Connected | **Tactical Reposition** uses a Bonus Action and a separate half-Speed budget. **Command Step** can offer a willing adjacent ally a 5 ft move after an eligible Action. | `SourceCampfireReposition.cs`, `SourceMeleeDiscovery.cs`, `SharedCommandStep.cs` |
| Partial | **Overwatch** supports designation, qualifying movement, a Reaction shot and rider choices. Attack-from-zone and reveal triggers remain incomplete. **Tactical Awareness** adds +2 initiative. A separate +2 Perception consumer was not established. Shield Trained has no shield in this kit. Steady Aim lacks a half-cover case on this map. | `SourceCampfireOverwatch.cs`, `SourceOverwatchAttackTriggerUnavailable`, `SourceCampfireApproachEntry.cs`, `SharedCharacterAdvancement.cs` |
| **Missing** | **Tactical Assessment** and **Suppression Fire** have no selected Campfire command. The [prior scaling conflict](../2026-12-10-campfire-playable/LEVEL4_CAPABILITY_AUDIT.md) remains outside this change. Palisade Deployment starts at level 5. | [Soldier rules, lines 283–375](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/classes/soldier.md#L283), `SourceCampfireCommand` |

### Thief

| Status | What the player can use or what remains | Evidence |
|---|---|---|
| Connected | **Hide** is an approach action with observer checks. **Combat Opener** adds +5 initiative. **Sneak Attack** on a qualifying own-turn finesse melee hit adds 2d6 once and ignores 1 flat DR. It needs advantage, a threatening ally within 5 ft, or the Thief's qualifying condition on the foe. Raw disadvantage blocks it. In this scouted scenario only, the Thief can earn advantage on one targeted finesse opening attempt by passing Hide against that target and acting first, without moving or taking an intervening action. Facing alone gives no backstab. | `SourceCampfireApproachObservation.cs`, `SourceCampfireApproachEntry.cs`, `SourceMeleeClassRules.QualifiesSneakAttack`, `TestOnlyClubAttackPolicy.cs` |
| Partial | **Poisoncraft / Apply Poison** supports the secured eight-hour Watch and Bonus Action melee coating with Bloodleech, Crippler or Venombite. Mindburn is known but absent from the prepared batch. Projectile coating and ranged Sneak Attack are unverified here. | `SourceCampfirePoison.cs`, `SourcePoisonApplications.cs`, Core `CampfirePoisonProfile.Recipes` |
| **Missing** | **Feint**, **Vanish** and **Cunning Movement** lack their Bonus Action paths. The Vanish use is recorded. Ordinary Hide does not grant invisibility. Disable Device, Lockpick Mastery and Trap Intuition lack a supported scenario task. Goblin Nimble Escape, Fury of the Small and Shadow Blend lack connected activation or consumption. | [Thief rules, lines 20–26, 84–212 and 238–342](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/classes/thief.md#L20), roster `thief.arch.vanish`, `InitialUses` |

## Spell access

Only **Blessing of the Meek** passes the Campfire [spell identity check](../../../../engine/com.decennium.foundation/Runtime/Core/CampfireBlessingProfile.cs#L42). The following `KnownSpell` allocations still lack a Campfire cast path. Class healing and Smite commands are counted separately.

| Owner | Missing rank 0 | Missing ranked spells |
|---|---|---|
| Paladin | Arcane Ward, Guidance | Sanctuary, Detect Magic, Purify Food and Drink |
| Cleric | Arcane Ward, Guidance, Spare the Dying, Sense Magic | Sanctuary, Purify Food and Drink, Detect Magic, Dispel Magic (Lesser), Shield |
| Thief | Minor Illusion, Spare the Dying | Disguise Self, Mirror Image, Silent Image |

The Soldier has no spell selections. Shield requires a pre-resolution Reaction. Sanctuary requires a save and a lawful retarget or forgo choice. Neither effect follows from drawing a status icon.

## Six Deep Dwarves

The [bestiary entry](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/docs/bestiary/Decennium_Descent_Monster_Manual_Canon_Rewrite_Source_Pack/Monster_Manual_of_the_Known_Descent_Source/entries/deep-dwarf.md#L38) gives each **CR 2**, Medium Lawful Neutral Humanoid, AC 13, HP 68, Speed 40 ft, STR 12, DEX 14, CON 13, INT 12, WIS 12, CHA 11. No listed resistances, immunities or condition immunities. Printed save DC 13 and 450 XP budget are reference values. CR is a creature rating.

* `camp.deep-dwarf.01` through `.06` have separate lives, positions and equipment. The [encounter bindings](../2026-12-03-campfire-content-handoff/GPT_ENEMY_PROCEDURE_BINDINGS.json) give each a two-handed warhammer and common clothes. `SourceMeleeWeaponRules.Resolve` binds **Heavy Blow** to that weapon, +5 to hit, one target within 5 ft, 1d10+2 bludgeoning. A legal opportunity attack spends a Reaction.
* **Prepared Ground** requires a qualifying fortified lair position. Core `CampfireApproachProfile.PreparedGroundQualified` returns false on this campsite. `CampfireSourceSession.Choose` selects admitted attacks and movement. The full bestiary tactics of prioritizing movement controllers and falling back through defensive layers are unverified.

## Source check

I compared SHA-256 values from the pinned Git blobs with the roster's `CampfireSourceBinding` entries. All eleven checked bindings matched. At `46a4d527` these were the four class files, `paladin-oaths`, `spell-catalog` and `deep-dwarf`. At `1cf42894` they were `input-0`, `input-3` and `input-4`. At `3d340e79` it was `genesis-concurrence`. The amended Soldier file differs from the original class blob. The separate Sniper amendment governs shot dice and costs. This check covers source identity only.
