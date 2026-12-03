# Decennium Descent — Campfire Ambush character and enemy builds

Prepared for Chris and Codex • 3 December 2026

**Content design and implementation handoff.** Four level-4 player characters, six actual bestiary opponents, and a playable encounter direction. This document supersedes the numerical-club bootstrap as the intended content. It does not claim these builds already run in Unity, that the encounter is balanced, or that a new engine increment has passed review.

## 1. Controlling scope and source authority

The fixed party is **Paladin, Cleric, Soldier and Thief**, each character level 4. Ancestry, background, legal selections, equipment placement, scenario roles and the local encounter premise below are deliberate encounter-authoring choices. They are not previously established named characters or events.

The selected opponent is the current public **Deep Dwarf, CR 2** bestiary entry. Make six separate individuals. The source labels its rating Challenge/CR, not character level. Do not convert it to six level-2 player-class characters or relabel generic test actors. The request for rating-two enemies is represented here by that exact CR 2 entry; no equivalence between CR and character level is asserted.

Source content is pinned to main **46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4**. The attached player rulebook supplies preserved source text; the reviewed character, ancestry, equipment and shared class procedures supply their stated operational completions. Class playtest cards retain their stated PLAYTEST/provisional status. The current promoted public bestiary, not a legacy monster JSON, controls the enemy statistics. The source index accompanies this packet.

The technical baseline is Engine **f94a9b584ff2b29f9ef5f04acda1abbe2abf0167**. Its ten-actor bootstrap is useful technical history, not acceptance of generic clubs as these characters, or of its fixed turn order as the game's initiative.

## 2. Party at a glance

All initial values below assume the stated usable equipment and no injury, temporary effect or expended resource. A legal authored starting state must establish those conditions; level advancement or opening the scene must not refill resources.

| Actor | Ancestry and class progression | Role | HP | Equipped AC | Approach Speed | Initiative |
|---|---|---|---:|---:|---:|---:|
| C01 | Mountain Dwarf, Paladin 4, Mercy Oath | Front line, protection, emergency healing | 40 | 19 | 25 ft | +0 |
| C02 | Nomadic Human, Cleric 4 / Bishop, Radiance | Healing, cures, consecration, ranged divine attack | 35 | 18 | 30 ft | +2 |
| C03 | Mountain Dwarf, Soldier 4 / Commander | Repeating crossbow, reaction fire, suppression | 40 | 18 | **15 ft, Burdened** | +5 |
| C04 | Shadow Goblin, Thief 4 / Rake | Scout, flank, poison, illusion and recovery | 35 | 15 | 30 ft | +9 |

Arch titles are stages of the existing Base class, not additional classes. None has a Hero path, multiclass, feat, Extra Attack or magical equipment. All use PB +2 and the standard array. They are new pregenerated individuals, not renamed canonical NPCs.

### Ability derivation

Each array is ordered STR / DEX / CON / INT / WIS / CHA.

| Actor | Standard array allocation | Ancestry changes | Level-4 ASI | Final scores |
|---|---|---|---|---|
| C01 | 15 / 10 / 13 / 8 / 12 / 14 | STR +2, CON +2 | STR +1, CON +1 | **18 / 10 / 16 / 8 / 12 / 14** |
| C02 | 12 / 13 / 14 / 8 / 15 / 10 | Human +1 all; Nomadic additional CON +1, WIS +1 | WIS +1, CHA +1 | **13 / 14 / 16 / 9 / 18 / 12** |
| C03 | 13 / 15 / 14 / 10 / 12 / 8 | STR +2, CON +2 | DEX +1, WIS +1 | **15 / 16 / 16 / 10 / 13 / 8** |
| C04 | 8 / 15 / 14 / 13 / 12 / 10 | DEX +2, CON +1, CHA +1 | DEX +1, CON +1 | **8 / 18 / 16 / 13 / 12 / 11** |

HP uses maximum first-level HD and fixed rounded-up averages thereafter, recalculated with current CON: Paladin/Soldier 10 + 3×6 + 4×3 = 40; Cleric/Thief 8 + 3×5 + 4×3 = 35. Each retains four actual Hit Dice, with expenditure separate from maximum HP.

## 3. C01 — Mountain Dwarf Paladin 4, Mercy

**Background:** Aethel City Guard Veteran. **Fighting Style:** Defense. Medium; base Speed 25 ft. Mountain Dwarf traits include source-scoped Darkvision 60 ft, poison-save advantage and poison resistance, Stonecunning, weapon/armor training and the actual mountain benefits. None grants Deep Dwarf monster traits or immunity to Load.

| Sheet field | Build |
|---|---|
| HP / Hit Dice | 40 / 4d10 |
| AC | Chain mail 16 + shield 2 + Defense 1 = **19** |
| Main attack | Longsword, one hand: **+6, 1d8+4 slashing** |
| Thrown attack | Five actual javelins: **+6, 1d6+4 piercing**, 30/120 ft |
| Class DC / technique attack | **12 / +4**; S 1, M 2 |
| Resources | RP maximum 4; Lay on Hands maximum 20 |
| Other limits | Divine Sense 2/LR; Protective Stance 1/SR; Bolstering Presence 1/SR; Righteous Challenge 1/encounter |
| Trained saves | WIS +3; CHA +4 |
| Trained skills | Athletics +6; Insight +3; Intimidation +4; Persuasion +4 |
| Tools / languages | Smith's tools, dice set, land vehicles; Common and Dwarvish |

Tool training does not create those items. Watchman's Eye and background standings remain scoped to the actual city/Aethel relationships; they grant no universal underground detection bonus.

### Progression and actions

| Level | Actual grants and choices |
|---|---|
| 1 | Lay on Hands, Divine Sense, Martial Proficiency, Divine Strike, Protective Stance, Sacred Touch |
| 2 | Righteous Challenge, Bolstering Presence, **Defense**, Divine Smite pricing, ordinary spell access |
| 3 | **Mercy Oath:** Merciful Smite, Aura of Mercy, Blessing of the Meek; Divine Health |
| 4 | STR +1 / CON +1 and the legal ordinary repertoire addition |

- **Smite:** on an eligible own-turn melee hit, pay 1 RP for 1d6 radiant or 2 RP for 2d8 radiant. One paid Smite per round. It is not a second attack. Mercy healing is half the actual radiant packet, rounded down and capped at **3**, allocated among up to three eligible living allies within 10 ft.
- **Aura of Mercy:** while conscious, select up to three allies at own turn start within the 10-ft aura. Their first qualifying finite/paid healing each round gains 1 HP; first necrotic damage is reduced by 1. No regeneration.
- **Lay on Hands:** Action and actual pool expenditure; ordinary healing is at most **4 HP per activation**. The explicit alternate spends **5 points** to end Poisoned or allow an immediate save against a disease that permits saves. It does not heal 5 HP, remove a Wound or revive the Dead.
- **Blessing of the Meek:** rank-1 Oath spell, Action, 2 RP, one living ally within 30 ft, 2d6+2 healing; if initially below half HP, +2 AC until next own start. Preserve actual spell strain.
- **Sacred Touch:** eligible stabilization, not healing or resurrection. Its separate inspection has its own 1 RP/one-minute cost.
- **Divine Health:** disease-save advantage, not disease immunity. Protective Stance spends the real Reaction; Challenge is a source-defined penalty, not forced AI control.

### Complete spell selections

| Acquisition | Spell | Placement |
|---|---|---|
| Level 2 | Arcane Ward; Guidance | Rank 0 |
| Level 2 | Sanctuary; Detect Magic | Rank 1 |
| Level 3, additional Oath grant | Blessing of the Meek | Rank 1 Oath spell |
| Level 4 | Purify Food and Drink | Rank 1 |

Use the exact Decennium operational spell records and later accepted amendments. No namesake external spell may replace their components, timing, cost or effects.

### Equipment and hands

Fixed package: chain mail, longsword, shield, five javelins, amulet holy symbol and Priest's Pack. Background: old guard insignia, Aethel map, common clothes, manacles, belt pouch and 10 gp.

Approach carry is **78 lb / 7.8 Load**: chain 55, sword 3, shield 6, javelins 10, symbol 1, clothes 3. This is below the Medium STR-18 Burdened threshold of 9 Load. All remaining package items and coins are in the real staging cache. Armor still imposes Stealth disadvantage.

Start sword held, shield donned, holy symbol visibly worn. An S-component spell requires a real free hand: stow/release the sword through the applicable handling procedure. The amulet supplies permitted F, not a third hand. Do not use the longsword's two-handed die while holding the shield.

**Mercy conduct matters:** this particular detachment must have established hostile conduct. Species or alignment is not a sufficient target justification. Accept genuine surrender and protect noncombatants; the objective is not mandatory execution of six people.

## 4. C02 — Nomadic Human Cleric 4 / Bishop, Radiance

**Background:** Battlefield Medic. Medium, Speed 30 ft, no ancestry darkvision. Human grants and Nomadic additions apply once. Choose Perception for Human Versatility and Dwarvish as the additional language.

| Sheet field | Build |
|---|---|
| HP / Hit Dice | 35 / 4d8 |
| AC | Scale mail 14 + DEX 2 + shield 2 = **18** |
| Weapon | Mace **+3, 1d6+1 bludgeoning** |
| Class/spell attack and DC | **+6 / 14**; S 1, M 4 |
| Resources | RP maximum **9**; Conviction maximum **5** with selected Conviction Pool |
| Trained saves | WIS +6; CHA +3 |
| Trained skills | Religion +1; Persuasion +3; Medicine +6; Insight +6; Perception +6; Survival +6 |
| Tools / languages | Healer's kit, herbalism kit training; Common, Dwarvish |

Only the healer's kit is owned. Nomadic environmental benefits remain source-scoped. No deity, divine weapon exception or universal veteran reputation bonus is invented.

### Exact card acquisition

| Level | Selected cards | Automatic stage or choice |
|---|---|---|
| 1 | Consecrate; Healing Rite; Divine Smite; Conviction Pool | Cleric engine |
| 2 | Consecrated Ground; Sacred Chant | Invocation Attunement: **Radiance** |
| 3 | Divine Invocation; Aura of Faith | **Bishop** |
| 4 | Sermon of Purpose | WIS +1 / CHA +1 |

- **Cleric Divine Smite:** Action, 1 Conviction, legal target within 60 ft, +6 attack for 1d8+4 radiant. This is separate from the Paladin's triggered melee Smite.
- **Healing Rite:** Action, 2 RP, living ally within 30 ft, 1d8+4 base healing. Ground, Radiance and Aura riders remain separately qualified stages, with actual HP caps and original causes. Radiance's permitted Frightened/Poisoned cure does not cure Wounds or Dead.
- **Consecrate:** Action, 2 RP, 15-ft-radius zone centered within 30 ft, three rounds, recharge 3, one own zone. Its Undead attack penalty does **not** affect these Humanoids.
- **Divine Invocation, Radiance:** Action, 2 Conviction +3 RP, up to three allies within 30 ft, 1d8+4 each; one permitted Frightened/Poisoned cure; recharge 3.
- **Aura of Faith:** conscious/perception/range requirements remain; +1 saves and the specified own Rite rider. Do not bake its conditional bonus into every displayed base save.
- **Sacred Chant / Sermon:** real concentration and pulse timing. Sermon moves the one Conviction-generation pulse to the second; it does not also generate another point on the third.
- **Battlefield Medic:** actual healer-kit charge and successful stabilization are necessary for its 1 HP Trauma Response. It is not passive free healing.

### Complete spell selections

| Acquisition | Rank-0 selections | Ranked selections |
|---|---|---|
| Level 1 | Arcane Ward; Guidance; Spare the Dying | Sanctuary; Purify Food and Drink — rank 1 |
| Level 2 | — | Detect Magic — rank 1 |
| Level 3 | — | Dispel Magic (Lesser) — rank 2 |
| Level 4 | Sense Magic | Shield — rank 1 |

Total: four cantrips and five ranked spells. Ordinary spell costs, concentration, components, Dissonance/Refrain and source-specific durations remain native. Shield is the actual spell, not a permanent extra shield-item bonus.

### Equipment and hands

Fixed package: scale mail, mace, shield, amulet holy symbol and Priest's Pack. Background: healer's kit with ten actual charges, service token, journal, common clothes, belt pouch and 10 gp.

Approach carry is **62 lb / 6.2 Load**: scale 45, mace 4, shield 6, symbol 1, clothes 3, healer's kit 3. This is below the Medium STR-13 Burdened threshold of 6.5 Load. Remaining possessions and coins stay in the staging cache. Armor still imposes Stealth disadvantage.

Start mace sheathed, shield donned, symbol visible and one hand free. Healing and components cannot silently ignore reach, occupied hands or actual authority over the patient.

## 5. C03 — Mountain Dwarf Soldier 4 / Commander

**Background:** Aethel City Guard Veteran. Use the Soldier's actual ranged martial engine. Medium, base Speed 25 ft; the selected heavy kit leaves actual approach Speed **15 ft through Burden**.

| Sheet field | Build |
|---|---|
| HP / Hit Dice | 40 / 4d10 |
| AC | Chain 16 + shield 2 under Shield Trained = **18** |
| Main attack | Repeating heavy crossbow **+5, 1d10+3 piercing**, 80/320 ft |
| Sidearm | Dagger **+5, 1d4+3 piercing**, thrown 20/60 ft |
| Class DC | **13**, CON-based; S 1, M 3 |
| Resources | Actual ammunition, Reaction and individual recharges; **no RP or ordinary spellcasting** |
| Trained saves | STR +4; CON +5 |
| Trained skills | Perception +3, or +5 in qualifying combat; Survival +3; Athletics +4; Insight +3 |
| Initiative | DEX +3 and Tactical Awareness +2 = **+5** |
| Tools / languages | Carpenter's tools, siege engineer's kit, mason's tools, dice set, land vehicles; Common and Dwarvish |

Tool ownership is separate. Mountain Dwarf traits and armor exceptions have the same boundaries as C01; they do not waive carrying limits.

### Exact card acquisition

| Level | Selected cards |
|---|---|
| 1 | Covering Fire; Warning Shot; Shield Trained; Tactical Awareness |
| 2 | Tactical Reposition; Steady Aim |
| 3 | Tactical Assessment; Suppression Fire; enter **Commander** |
| 4 | Command Step; DEX +1 / WIS +1 |

The automatic **Overwatch engine** is also present. Its optional zone upgrade is not selected. Palisade Deployment starts at 5; Intercepting Shot at 6; Fortify Zone at 9. None belongs on this level-4 action bar.

- **Overwatch:** Bonus Action to designate a visible 15-ft square within weapon range until next own regular start. A qualifying perceived trigger allows one real Reaction, legal line of fire and actual ammunition attack. Use the actual crossbow: **+5, 1d10+3**, then the selected native Snare/Bleed/Push rider. The class's “normally 1d8+DEX” example does not replace the equipped weapon die; shared weapon-attack rules use the actual weapon.
- **Covering Fire:** Action, one bolt, recharge 2; normal ranged hit/damage and the specified next-attack-against-an-ally penalty.
- **Warning Shot:** Action, one bolt, recharge 2, visible enemy within 60 ft; hit deals the weapon die only, without DEX damage, and applies the stated next-attack disadvantage.
- **Shield Trained:** permits the repeating crossbow and strapped shield. Stationary qualification grants 1 flat DR. It creates no extra hand or free reload.
- **Tactical Reposition:** Bonus Action, recharge 2, half actual Speed without opportunity attacks, on a legal route.
- **Steady Aim:** ignores half-cover AC bonus, not three-quarter or full cover.
- **Tactical Assessment:** Bonus Action, recharge 3, visible enemy within 60 ft; actual armor category/cover and the specified ally attack bonus, not a hidden full stat sheet.
- **Suppression Fire:** Action, three actual bolts, recharge 3; a 15-ft square, up to three perceived enemies, DEX DC 13; 1d6 piercing and −10-ft Speed on failure, half damage and no slow on success. No invented on-hit riders.
- **Command Step:** following the Soldier's own Action, once per round on its own turn, one willing adjacent ally moves 5 ft legally without opportunity attacks. No extra attack or shared free Action.

### Equipment, ammunition and real movement

Fixed kit: chain mail, repeating heavy crossbow, **20 total bolts**, dagger, shield, Dungeoneer's Pack. Background: guard insignia, Aethel map, clothes, manacles, pouch, 10 gp.

Explicit pregen accounting choice: buy one source bolt case for **1 gp** from that money; retain **9 gp** in the staging cache. This is documented character-equipment allocation, not a claim that an engine shop receipt already exists.

Cache the Dungeoneer's Pack, manacles, map and remaining coins. Carry chain 55 lb, crossbow 20, bolts 1.5, dagger 1, shield 6, case 1, clothes 3, insignia 0.1 and pouch 1: **88.6 lb / 8.86 Load**. At STR 15, Burden begins at 7.5 Load. Actual Speed is **15 ft**; source Burden disadvantages and chain-mail Stealth disadvantage apply. Do not silently make this character as mobile as the Thief.

The magazine begins empty under the package rule. Perform a legal pre-approach loading sequence: **five loaded bolts plus fifteen in the case**, not twenty plus five. Repeating 5 still needs a real reload Action and appropriate hand. Doff shield → load → don shield is an unambiguously lawful sequence using the actual handling costs. During combat that costs time and temporarily changes AC.

## 6. C04 — Shadow Goblin Thief 4 / Rake

**Background:** Underworld Escapee. Choose Intelligence for noncombat class tool/sense checks. Small, base Speed 30 ft, Superior Darkvision 120 ft. This is an individual party member, not a faction-wide moral claim.

| Sheet field | Build |
|---|---|
| HP / Hit Dice | 35 / 4d8 |
| AC | Leather 11 + DEX 4 = **15** |
| Weapons | Shortsword **+6, 1d6+4 piercing**; two daggers **+6, 1d4+4**, thrown 20/60 ft |
| Sneak Attack | **2d6**, exact qualification, once on own regular turn |
| Class/spell DC | **14** from DEX; S 1, M 4; +6 spell attack if an actual spell requires it |
| Resources | RP maximum **3**; three Tier-I poison doses maximum; feature-specific uses/recharges |
| Initiative / trained saves | **+9** with Combat Opener; DEX +6, INT +3 |
| Trained skills | Acrobatics +6; Investigation +3; Perception +3; Sleight of Hand +6; Stealth +6; Deception +2; Insight +3 |
| Tools / languages | Thieves' tools, poisoner's kit, disguise kit, dice set; Common and Goblin |

The background's duplicated fixed Stealth becomes Insight. Its duplicated thieves' tools training becomes **disguise-kit proficiency** under the reviewed same-category duplicate rule; both are supported Other Tools. Ownership alone would not grant that training. No automatic Expertise.

DEX governs the Thief's class DC/M. The INT/WIS selection explicitly concerns noncombat tools/senses; it is not an invented INT casting override. Use DC 14 consistently for the selected illusions.

### Exact card acquisition

| Level | Selected cards |
|---|---|
| 1 | Disable Device; Feint; Lockpick Mastery; Apply Poison |
| 2 | Trap Intuition; Sneak Attack upgrade |
| 3 | Vanish; Combat Opener; enter **Rake** |
| 4 | Cunning Movement; DEX +1 / CON +1 |

Baseline Sneak Attack and Tier-I recipe knowledge are automatic. The selected Sneak Attack upgrade ignores 1 flat DR on its qualifying hit; it does not add another Sneak Attack or change 2d6 to 3d6.

- **Sneak Attack:** actual finesse/ranged hit and the exact advantage/active-ally/own-condition qualification. Disadvantage prevents it even when cancelled. Poison ticks, replicas and allies cannot proc it.
- **Feint:** Bonus Action, recharge 2, perceiving target within 10 ft; actual DEX+PB or CHA+PB versus passive Insight.
- **Vanish:** Bonus Action, 1/SR; ends at its stated deadline or attack/damage/forced-save trigger. Not permanent invisibility.
- **Cunning Movement:** Bonus Action, recharge 2; half Speed without opportunity attacks; may pass a hostile occupied cell, not end there or pass impassable terrain.
- **Nimble Escape:** racial Bonus Action Hide/Disengage. It competes with Feint, Vanish, movement and poison coating for the same allowance.
- **Shadow Blend:** Action in actual dim light/darkness, one rest-limited use, with its exact movement/Action/Reaction termination. Not mobile invisibility.
- **Fury of the Small:** +4 on one eligible damage event against a larger target, with its actual rest-limited use.
- **Lockpick Mastery / Trap Intuition / Disable Device:** require their actual task, tool, access and timing. No automatic camp detection or universal +5 to checks.

### Complete spell selections

| Acquisition | Spell | Rank |
|---|---|---:|
| Level 1 | Minor Illusion; Spare the Dying | 0 |
| Level 3 | Disguise Self; Mirror Image | 1 |
| Level 4 | Silent Image | 1 |

Two cantrips and three ranked spells match the minor-caster schedule. Ranked selections cost 2 RP at this placement. Minor Illusion, Mirror Image and Silent Image retain source concentration; Disguise Self does not. An image creates no real cover, light or collision, and does not force an AI distraction without the actual observer procedure. Spare stabilizes rather than heals. Keep the Thief's exact hidden-casting/Refrain exception; do not erase base Dissonance.

### Equipment and three actual poisons

Fixed kit: leather, shortsword, two daggers, thieves' tools, Thief class token and Burglar's Pack. Background: small memento, disguise kit, common clothes, hooded cloak, pouch, 10 gp.

**Explicit authored expedition issue:** one actual poisoner's kit, the source 50-gp/2-lb item, plus three actual one-dose glass vials. This is not a free class-package item or a purchase made with only 10 gp. Record the issue separately. Prepare the three doses during the actual source-permitted long rest with that kit; do not fabricate preparation receipts.

| Dose, one each | On a failed save | Critical rider, also requiring the failed save |
|---|---|---|
| Bloodleech | CON DC 14; Bleed 1d4 at next two target starts | Heal 1d4 once per dose |
| Crippler | CON DC 14; −1 to next attack through next target end | Also halve Speed for that duration |
| Venombite | CON DC 14; Poisoned through next target end | −1 to next saving throw |

Mindburn is also known from automatic Tier-I knowledge but **not prepared in this three-dose loadout**. No unsupported higher-tier recipes.

Start all doses uncoated. One dose coats one melee weapon or two projectiles, lasts one minute or two attack attempts, and a miss spends an attempt. Apply Poison permits Bonus Action coating. Do not stack multiple coatings or accumulate infinite rest preparations. Actual enemy poison defenses remain decisive.

Cache the Burglar's Pack, disguise kit and all coins. Known gear plus the three empty vial items weighs **23.5 lb**: leather 10, sword 2, daggers 2, thieves' tools 1, token 0.1, memento 0.1, clothes 3, cloak 2, pouch 1, poison kit 2 and vials 0.3.

Apply the equipment guide's existing **0.02-lb small physical source-unit fallback to each separate prepared coating dose**. Record the original contents weight as unspecified and 0.02 lb as its operational estimate, not a measured canonical reagent weight. The empty 0.1-lb vial is separate: each filled vial is 0.12 lb. This does not borrow Basic Poison's inclusive full-vial profile. Total approach carry is **23.56 lb / 2.356 Load**, below the Small STR-8 Burden threshold of 3 Load, so Speed remains **30 ft**.

Start shortsword in one hand, other hand free, daggers sheathed. Real coating, casting and item retrieval still use the actual accessible hand and container.

## 7. Six Deep Dwarves — one exact bestiary profile, six individuals

The public entry describes intelligent Deep Folk of Tier 1, floors 1–10. Their territorial, political and religious motives vary; they are not a single evil faction. A six-person meal/watch detachment at an occupied defended waystation is an authored use consistent with that context.

| Native field | Each individual |
|---|---|
| Type / size / alignment | Humanoid / Medium / Lawful Neutral |
| Source rating | **CR 2**; printed XP budget 450 |
| AC / HP / Speed | **13 / 68 / 40 ft** |
| STR / DEX / CON / INT / WIS / CHA | **12 / 14 / 13 / 12 / 12 / 11** |
| Resistances / immunities / condition immunities | None listed |
| Attack | **Heavy Blow: +5, 1d10+2 bludgeoning**, one target |
| Trait | **Prepared Ground:** advantage on the first attack or check made from a fortified position in its lair |
| Save DC field | 13; does not add a saving throw to Heavy Blow |

Keep printed +5 and +2; do not derive replacements from PC STR/proficiency. Roll the printed die formula; average 8 is not a forced damage result. There is no source multiattack, ranged attack, knockdown rider, Enlarge, invisibility or imported Duergar racial package.

Six full-health enemies total **408 HP**. The printed XP budget sums to 2,700, but this is neither a difficulty result nor an automatic reward. Combat balance is untested. Do not secretly lower those statistics or manipulate rolls to make the prototype winnable.

| Actor ID | Authored role | Initial presentation | Tactical distinction, without new powers |
|---|---|---|---|
| camp.deep-dwarf.01 | Watch leader | Seated facing main passage | Chooses local stand/withdraw behavior; no leader buff or free ally actions |
| camp.deep-dwarf.02 | Main-passage watch | Standing at fire-circle edge | Observes main approach and uses actual cover |
| camp.deep-dwarf.03 | Side-passage watch | Standing at opposite edge | Observes side approach using its own information |
| camp.deep-dwarf.04 | Provision keeper | Seated at cooking pot | Protects supplies; fights or falls back legally |
| camp.deep-dwarf.05 | Relief watch | Seated beside fire | Moves toward an observed threatened approach |
| camp.deep-dwarf.06 | Cargo watch | Seated near impounded case | Protects the objective; carrying it requires actual handling/capacity |

These are labels and behavior allocations, not six new creature variants. Four seated and two standing still gives the requested six enemies around one campfire. No offscreen seventh sentry or spawned reinforcements.

### Three concrete source bindings still required

1. **Heavy Blow:** the public block supplies accuracy, damage and type but not a fully operational reach/activation/category contract. The later B02 proposal's melee 5-ft / one-Action completion is useful but remains explicitly proposed. Confirm that exact completion in shared C# source authority before representing it as a settled native action.
2. **Prepared Ground:** exact first-use/reset, eligible check, occupied-lair and fortification predicates need the narrow procedure binding. The PG02 proposal is not automatically approved by its presence in a reviewed archive. Preserve the trait rather than delete it for convenience.
3. **Senses, language and equipment:** the printed block does not grant a PC dwarf's senses/languages or an actual Club/Warhammer inventory item. Use a source-qualified individual allocation or resolve the omission explicitly. A visual blunt implement cannot silently create loot value, item weight, disarm behavior or player Club riders.

The 108 review and 109 follow-up do not grant broad bestiary implementation approval. This packet retains that status accurately.

## 8. Encounter authoring and intended flow

### Premise and layout

Author a small occupied stone waystation on **Tier 1, Floor 4**, within the entry's source habitat. The six are one local passage-warden detachment, on a meal/watch break. This particular unit has forcibly seized a legitimate expedition's supplies and harmed its couriers; the party is recovering the identifiable case. These are **new local scenario facts**, not a canonical named clan, quest, law or historical event.

This establishes specific adversarial conduct without declaring all Deep Dwarves evil. It also supports the Mercy Paladin's choices. A challenge or genuine surrender can matter. Do not invent a social DC or compelled surrender rule; any scripted non-roll response is an openly authored decision.

Use one fire courtyard, a main approach, a side approach, mapped stone cover, the cargo position and an inner defensive line. These are encounter-authored geometry. The campsite is part of the actually occupied fortified waystation; open ground at the fire does not automatically qualify for Prepared Ground. No required arbitrary 5×5-map restriction carries over from the bootstrap.

The fire cooks food and illuminates the scene. Bind its actual light/sight representation to source rules. Do not invent burn damage, smoke concealment, a magical aura or a fire-explosion ability. Sitting is a pose, not Prone, asleep, unarmed or automatically surprised.

### Playable sequence

1. **Preparation:** show the four real sheets and inventories. Establish legal genesis, resource state, physical cache and actual ammunition/poison preparation. Let the player inspect equipment, roles and costs.
2. **Approach:** select any party member; selection never grants its turn or another character's knowledge. The Thief can scout while the other three stage behind cover. Armor and the Soldier's Burden remain meaningful.
3. **Scouting and report:** use actual perception, stealth, lighting, hearing and known-location rules. A later bounded AI “scout this point and report” task uses those same operations and reports only observed information. The UI must not reveal six enemies merely because six exist in the scenario.
4. **Opening:** the player may position, challenge, attack or withdraw. Actual awareness and source initiative determine encounter entry. Roll/source-resolve initiative for all ten participants; do not carry over an authored party-first fixture order. Tactical Awareness and Combat Opener are actual initiative modifiers.
5. **Surprise:** evaluate per participant with the accepted procedure. A camp pose does not grant it. No free attack plus four free party turns; any opening attack, ordinary timing, reactions and six-second-round transition use the real rules.
6. **Combat:** Paladin controls a front, Cleric places a meaningful healing zone, Soldier establishes a firing position and actual Overwatch, Thief seeks a legal flank and spends finite tricks. This is an available tactical plan, not an enforced script or guaranteed victory.
7. **Enemy response:** use observed information, the entry's movement-control/defended-position doctrine and real paid routes toward the second line. No omniscient target selection, scripted teleport, free group turn or invisible reinforcement.
8. **Outcome and continuation:** retrieve the real case and secure departure. Dead, downed, stabilized, surrendered and withdrawn actors remain distinct. Carry injury, spent resources, ammunition, inventory and elapsed time forward; no extraction volume that deletes threats or heals the party.

Withdrawal must remain possible through actual movement/retreat rules. Full kill elimination can be one combat outcome, not the only scenario success condition.

### Tactical presentation and control

- Angled camera with pan, rotate and zoom; readable terrain height and occlusion.
- Four portraits, explicit selected character versus acting character, real turn order and pending-response owner.
- Source-derived action bars: Mercy melee/healing; Radiance/Bishop; repeating-crossbow control; Rake stealth/poison/illusion.
- Legal paths and actual movement costs, including the Soldier's Burden. Denials remain understandable without disclosing hidden facts.
- Target previews use real attack, defense, cover, range and visibility rules; no imported XCOM hit formula.
- Clear species silhouettes: two armored Mountain Dwarves, a Human Cleric, a Small Shadow Goblin and six recognizable Deep Dwarves. Gear matches held items, reloads, shields and hands.
- Attack/reaction/condition animations follow committed engine events. Animations do not resolve damage or spend resources.
- Health/status displays use current authorized facts. Firelight and seated animations do not silently change mechanics.
- Save/load must preserve pending choices, awareness, source uses, resources and deterministic continuation.

First complete milestone is **a faithful solo encounter** with all four directly controllable characters, actual enemy behavior, a real ending and supported save/restore. Bounded companion automation follows the same command path. Co-op is later in the POC sequence: host authority, an explicit control split such as two characters each, safe handoff and no duplicate reactions. It is not a prerequisite for proving this solo fight.

## 9. Codex implementation order and completion evidence

1. **Bind content before substituting actors.** Give each character a chronological creation/advancement record, exact grants and source item IDs. Give each enemy its own bestiary, life, turn, knowledge, authority and source-use state.
2. **Complete the selected mechanics in shared C#.** General level-4 ancestry/class grants; real weapons/armor/hands/ammunition; Paladin/Oath, Commander and Rake procedures; selected Bishop grants; poison and selected spell procedures. Reuse accepted seams without assuming a narrow existing Cleric fixture implements every owner, spell or level.
3. **Resolve only the actual source gaps.** The three enemy bindings remain explicit. The item contents estimate uses an existing general fallback. Source-supported ordinary attack dice, LoH alternate pricing and Thief DEX class DC are already explained above; do not manufacture additional gates for those.
4. **Implement awareness and encounter entry.** Ten genuine participants, source perception/stealth, initiative, per-actor surprise, response priority and AI knowledge.
5. **Replace technical visuals with the intended representation.** Recognizable characters, camp, equipment and animations with all outcome decisions still native.
6. **Prove a complete solo fight.** Victory/objective recovery and withdrawal/defeat paths, lawful class identity, consumed ammo/poisons, actual reaction chains, load/reload costs, save during pending responses and continued play.
7. **Address the known history bound.** The bootstrap's ten-actor movement reservation can refuse after retained attacks accumulate. Derive and validate a safe tighter bound or bounded-history design; do not conceal refusal or arbitrarily raise caps.
8. **Then expand to companion tasking/co-op and polish.** Preserve deterministic state, ownership, supported saves and TEST_ONLY boundaries. No broad engine-completion claim.

The deliverable is not complete merely because ten models move, a button labeled Smite damages an enemy, or a scripted enemy death ends the scene. The selected actual rules and inventory must generate those results.

## 10. Inspection limits and retained decisions

This handoff is source inspection and authored build design. No new gameplay, Unity, save/replay, balance or performance tests were run for these sheets. Existing acceptance belongs to its exact earlier runtime/evidence, not to this document.

No fixture state, preexisting class progression receipt or accepted enemy identity is relabeled as a new character. No original rulebook, canonical bestiary, native code, save format or Engine branch was changed here.

All four characters' remaining currency stays in the actual cache. The reviewed equipment guide explicitly supplies fifty ordinary coins per pound as an operational convention; it is not an original-book quotation or zero-weight assumption. Character affiliation/name cosmetics can be chosen without granting deity weapons or new mechanics.

The original POC plan is retained separately as planning history. This document controls the corrected party and enemy makeup wherever it differs from a prior minimal-melee/bootstrap interpretation.

## 11. Exact source map

The accompanying source index records exact Git blobs, SHA256 values and URLs. Principal references are listed below.

<!-- GENERATED_SOURCE_LINKS -->
- **character creation:** [CHARACTER_CREATION_PLAYTEST.md](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/CHARACTER_CREATION_PLAYTEST.md)
- **character foundations:** [CHARACTER_FOUNDATION_TABLES.md](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/CHARACTER_FOUNDATION_TABLES.md)
- **ancestry background:** [ANCESTRY_BACKGROUND_PLAYTEST.md](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/ANCESTRY_BACKGROUND_PLAYTEST.md)
- **ancestry source bindings:** [ANCESTRY_BACKGROUND_SOURCE_BINDINGS.md](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/ANCESTRY_BACKGROUND_SOURCE_BINDINGS.md)
- **class rules:** [CLASS_PLAYTEST_RULES.md](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/CLASS_PLAYTEST_RULES.md)
- **spell integration:** [SPELL_INTEGRATION_RULES.md](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/SPELL_INTEGRATION_RULES.md)
- **paladin:** [paladin.md](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/classes/paladin.md)
- **paladin oaths:** [PALADIN_OATHS_AND_OATHBREAKERS.md](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/PALADIN_OATHS_AND_OATHBREAKERS.md)
- **cleric:** [cleric.md](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/classes/cleric.md)
- **soldier:** [soldier.md](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/classes/soldier.md)
- **thief:** [thief.md](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/classes/thief.md)
- **equipment packages:** [EQUIPMENT_STARTING_PACKAGES.md](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/EQUIPMENT_STARTING_PACKAGES.md)
- **equipment acquisition:** [EQUIPMENT_ACQUISITION_PLAYTEST.md](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/EQUIPMENT_ACQUISITION_PLAYTEST.md)
- **equipment procedures:** [EQUIPMENT_ITEM_PROCEDURES.md](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/EQUIPMENT_ITEM_PROCEDURES.md)
- **body equipment:** [BODY_EQUIPMENT_PLAYTEST.md](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/BODY_EQUIPMENT_PLAYTEST.md)
- **equipment catalog:** [equipment_acquisition_candidate.json](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/data/playtest/equipment_acquisition_candidate.json)
- **spell catalog:** [catalog.json](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/data/public/spell_playtests/catalog.json)
- **combat actions:** [COMBAT_ACTION_PLAYTEST.md](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/COMBAT_ACTION_PLAYTEST.md)
- **canon manifest:** [CANON_MANIFEST.json](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/docs/canon/CANON_MANIFEST.json)
- **deep dwarf:** [deep-dwarf.md](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/docs/bestiary/Decennium_Descent_Monster_Manual_Canon_Rewrite_Source_Pack/Monster_Manual_of_the_Known_Descent_Source/entries/deep-dwarf.md)
- **bestiary candidate status:** [BESTIARY_SOURCE_CANDIDATE.md](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/BESTIARY_SOURCE_CANDIDATE.md)
- **bestiary 108 review:** [REVIEW.md](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/docs/audit/2026-10-08/full-game/bestiary-reconciliation-108/derived/REVIEW.md)
- **bestiary 108 procedures:** [PROCEDURES.json](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/docs/audit/2026-10-08/full-game/bestiary-reconciliation-108/derived/PROCEDURES.json)
- **bestiary 109 review:** [REVIEW.md](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/docs/audit/2026-10-08/full-game/bestiary-schedule-confirmed-109/decision/REVIEW.md)
