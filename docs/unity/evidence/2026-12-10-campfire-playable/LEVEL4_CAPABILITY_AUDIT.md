# Level-4 Campfire capability audit

The current playable scene does **not** expose the complete granted level-4 kit. It selects accepted source 128 (`CreateRepositionPolicy`); local source 129 Tactical Assessment is present but unaccepted and inactive. This is a source/code inspection, with no tests run and no engine changes. The prototype remains TEST_ONLY.

The Paladin currently has **four usable class ability systems**: **Lay on Hands, Merciful Smite, Aura of Mercy, and Blessing of the Meek**. Mercy-modified Smite already implements base Divine Strike/Smite; it is not a fifth independent ability. Defense and martial proficiency are applied passively. Ordinary attacks, movement, stances, inventory, and multiple response buttons do not increase this count.

## What the actual four characters own

`CampfireSourceRosterContent.cs:67–90` is the exact chronological build. Every grant in those rows is reconciled against the machine-readable companion report. Owning a grant is not permission to execute an unimplemented effect. `CampfireSourceScenario.cs:108–130` gates native commands, and `CampfireSourceSession.cs:53–78` exposes only commands that currently pass native assessment. The icon bar follows these available options, so a missing icon can mean a legitimate current prerequisite, an unconnected producer, or both.

## Paladin

| Granted capability | Current access | Limit or gap |
| --- | --- | --- |
| Lay on Hands | CONNECTED_CONTEXTUAL — UseLayOnHands; actual Action and pool points; heal 1–4 or cure Poisoned, costing 5 points. | Real usable free hand and living touch target; initial sword+shield must be handled. Disease-save mode remains unsupported. |
| Divine Strike / Mercy-modified Smite | CONNECTED_CONTEXTUAL — ResolveMercifulSmite after a qualifying actual melee hit; AllocateMercifulSmiteHealing for a positive allocatable pool. | One ability system, not two damage packets. Actual RP 4 is shared with Blessing. Pending reaction/KO/allocation choices must complete. |
| Aura of Mercy and level-4 aura radius | CONNECTED_CONTEXTUAL — SelectMercyBeneficiaries at conscious Paladin starts; selected allies receive source-qualified healing/necrotic benefits. | 0–3 actual eligible allies within 10 ft, current consciousness/range and once-per-round ledgers; not a universally active heal button. |
| Blessing of the Meek | CONNECTED_CONTEXTUAL — CastKnownSpell with the exact selected Oath spell; Action + 2 RP, actual components and strain. | Initial weapon+shield can prevent gesture; actual issued amulet and free usable hand or qualifying held focus required. Other known spells are not admitted. |
| Martial Proficiency; Fighting Style: Defense | PASSIVE_CONNECTED — Native source weapon proficiency and authored armored AC include Defense +1. | Not additional buttons. Dueling and Protection were not chosen; arbitrary body-armor replacement is not generally implemented. |
| Divine Sense | NOT_ADMITTED_IN_SOURCE128 — No connected source 128 command/producer. | Owning grant and any declared initial use capacity are not executable support. |
| Protective Stance | NOT_ADMITTED_IN_SOURCE128 — No connected source 128 command/producer. | Owning grant and any declared initial use capacity are not executable support. |
| Sacred Touch | NOT_ADMITTED_IN_SOURCE128 — No connected source 128 command/producer. | No automatic zero-cost stabilization producer; a paid Lay on Hands heal is not its substitute. |
| Righteous Challenge | NOT_ADMITTED_IN_SOURCE128 — No connected source 128 command/producer. | Owning grant and any declared initial use capacity are not executable support. |
| Bolstering Presence | NOT_ADMITTED_IN_SOURCE128 — No connected source 128 command/producer. | Owning grant and any declared initial use capacity are not executable support. |
| Divine Health | NO_CURRENT_PRODUCER_CONTEXT — Declared advantage on disease saves. | No source 128 disease/save producer; do not claim universal immunity or an independently qualified working disease feature. |

**Exact declared spells:** arcane-ward (rank 0), guidance (rank 0), sanctuary (rank 1), detect-magic (rank 1), paladin.supplement.oath-of-mercy.blessing-of-the-meek (rank 1), purify-food-and-drink (rank 1).
Only Paladin Blessing of the Meek has a source 128 cast producer. The other declared spells remain known-source records, not playable spell buttons; generic spell code elsewhere is not evidence that this profile admits them.

## Cleric

| Granted capability | Current access | Limit or gap |
| --- | --- | --- |
| Divine Favor engine; Conviction Pool | RESOURCE_ENGINE_PARTIAL — Actual RP 9 and Conviction 5; native costs persist and spend. | Resource ownership and funded genesis do not imply all class techniques, refill or ordinary spells are executable. |
| Healing Rite | CONNECTED_CONTEXTUAL — UseHealingRite; Action + 2 RP; actual eligible living ally. | Positive, capped and cure outcomes use shared native life/conditions; insufficient resources and turn/target rules suppress options. |
| Consecrate; Consecrated Ground | CONNECTED_CONTEXTUAL — UseConsecrate; Action + 2 RP/Recharge 3; fixed native zone; Ground modifies qualifying Healing Rite. | Six actual Deep Dwarves are humanoids, not Undead; no invented Undead attack penalty. |
| Invocation Attunement: Radiance | PASSIVE_CONNECTED — Selected Radiance modifies Healing Rite and determines Divine Invocation mode. | Other paths are not granted. Radiance Rite riders are not applied to every healing producer. |
| Aura of Faith | PASSIVE_CONNECTED — Source-owned allied saving-throw and Healing Rite bonuses with actual event-time qualification. | Consciousness, perception and15 ft scope matter; not a separate activation. |
| Divine Invocation: Radiance | CONNECTED_CONTEXTUAL — UseDivineInvocation; Action + 3 RP + 2 Conviction/Recharge 3,1–3 legal recipients. | Shared1d8+4 and optional supported cure; no copied Rite-only Ground/Radiance/Faith healing. |
| Divine Smite | NOT_ADMITTED_IN_SOURCE128 — No connected source 128 command. | This is a separate Cleric technique: Action1Conviction, technique attack within60 ft, S d8+M radiant; Paladin Smite does not implement it. |
| Sacred Chant; Sermon of Purpose | NOT_ADMITTED_IN_SOURCE128 — No connected sustained Chant/maintenance/Conviction-generation producer. | Selected Sermon moves the one generated Conviction to pulse 2; it cannot generate free Conviction without actual Chant. |

**Exact declared spells:** arcane-ward (rank 0), guidance (rank 0), spare-the-dying (rank 0), sanctuary (rank 1), purify-food-and-drink (rank 1), detect-magic (rank 1), dispel-magic-lesser (rank 2), sense-magic (rank 0), shield (rank 1).
Only Paladin Blessing of the Meek has a source 128 cast producer. The other declared spells remain known-source records, not playable spell buttons; generic spell code elsewhere is not evidence that this profile admits them.

## Soldier

| Granted capability | Current access | Limit or gap |
| --- | --- | --- |
| Overwatch | CONNECTED_PARTIAL — DesignateOverwatch; RespondOverwatch; rider selection through actual source movement-triggered offers. | Real loaded bolt/Reaction, zone, perception, hands and expiry. Attack-from-zone/reveal triggers are not generally implemented; unsupported live triggers are guarded. |
| Sniper Shot | CONNECTED_CONTEXTUAL — SniperShot; Action+Bonus Action+one actual compatible loaded bolt. | Owner amendment uses1d12 base, actual ammunition modifier and source concealment test; no free extra shot or automatic concealment. |
| Covering Fire; Warning Shot | CONNECTED_CONTEXTUAL — CoveringFire / WarningShot; Action+one actual loaded bolt; independent Recharge 2. | Real target, hands, reload and live Overwatch restrictions; consumer effects belong to actual attack attempts. |
| Tactical Reposition | CONNECTED_CONTEXTUAL — ActivateTacticalReposition; TacticalRepositionStep; Bonus Action/Recharge 2 and separate half-Speed movement budget. | Actual burdened Soldier Speed 15 yields 7; Guarded Speed 10 yields 5. No free ordinary movement or ignored terrain/occupancy. |
| Command Step | CONNECTED_CONTEXTUAL — OfferCommandStep after an eligible actual own Action; explicit willing-ally response. | Optional offer, not a forced prompt after every Action; adjacent ally, independent 5 ft, once/round acceptance. |
| Shield Trained | PASSIVE_CONNECTED — Actual shield/crossbow handling exception and stationary flatDR through native movement/start hooks. | Strapped shield does not make reloading free or supply a missing hand; movement ends stationarity. |
| Tactical Awareness | DECLARED_WITH_CONTEXT_LIMIT — Source initiative includes +2; fixed encounter order is authored. | No actual initiative-roll producer here; independent +2 Perception producer not established by this audit. No automatic hidden-enemy reveal. |
| Steady Aim | NO_CURRENT_PRODUCER_CONTEXT — Source grant says ignore half cover. | Source128 uses exposed no-cover geometry; no positive half-cover campaign consumer is claimed. Decorative trees do not create native cover. |
| Tactical Assessment | LOCAL129_NOT_ACCEPTED_OR_SELECTED — Local source 129 implementation and paid-result adapter exist. | Playable host selects accepted 128; local compilation is not acceptance or promotion. It is absent from this scenario until the review gate is completed. |
| Suppression Fire | SOURCE_CONFLICT_AND_NOT_ADMITTED — No source 128 producer. | Common S tier/packet implies 1d6 at 4; accepted older policy uses Soldier level, old 3d6 at 3 and proposed 4d6 at 4. No new lane settled. Area, multi-target and ammunition effect bindings also remain. |

**Declared spells:** None; Soldier has no ordinary spellcasting engine.

## Thief

| Granted capability | Current access | Limit or gap |
| --- | --- | --- |
| Sneak Attack; selected ignore 1 flat DR upgrade | PASSIVE_CONNECTED — Source melee qualifying own-turn hit adds2d6 and ignores1flatDR. | Actual advantage/ally threat/own qualifying condition and no raw disadvantage; no universal every-hit bonus or enemy-turn OA Sneak. |
| Poisoncraft; Apply Poison | NATIVE_CONNECTED_SCENE_ENTRY_BLOCKED — Source125 accepts genuine eight-hour initial preparation and Bonus Action coating with actual prepared dose. | Fresh Unity host immediately begins encounter with zero doses, closing preparation window. Bloodleech/Crippler/Venombite are native; fourth known Tier I Mindburn is not in the bounded batch. |
| Feint | NOT_ADMITTED_IN_SOURCE128 — No connected source 128 command. | Cannot substitute Soldier movement or invent advantage/action economy. |
| Cunning Movement | NOT_ADMITTED_IN_SOURCE128 — No connected source 128 command. | Cannot substitute Soldier movement or invent advantage/action economy. |
| Vanish | NOT_ADMITTED_IN_SOURCE128 — No connected source 128 command. | Selected once/short-rest invisibility is not supplied by crouch, a visual animation or ordinary movement. |
| Disable Device; Lockpick Mastery; Trap Intuition | NO_SCENARIO_OBJECT_AND_UNCONNECTED — Declared tool/check features; no admitted native lock/trap/device gameplay in this encounter. | Decorative chest/scenery is not a source-owned device. Absent targets explain no current use but do not establish completed producers. |
| Combat Opener | DECLARED_WITH_CONTEXT_LIMIT — Authored source initiative includes +5. | Fixed initiative order supplies no genuine roll consumer; does not grant a surprise turn, extra Action or free attack. |

**Exact declared spells:** minor-illusion (rank 0), spare-the-dying (rank 0), disguise-self (rank 1), mirror-image (rank 1), silent-image (rank 1).
Only Paladin Blessing of the Meek has a source 128 cast producer. The other declared spells remain known-source records, not playable spell buttons; generic spell code elsewhere is not evidence that this profile admits them.

## Additional owned background and ancestry obligations

GPT's December 10 coverage guidance explicitly includes these parts of the actual loadout. The source check confirms them; they are **not extra Paladin class abilities** and do not change its four-system playable count.

| Actual owner | Granted feature and source | Present gap / required behavior |
| --- | --- | --- |
| Cleric, Battlefield Medic | Trauma Response; roster allocation32/line274; pinned ancestry source bindings917–925 and operational rules119/162 | No connected stabilization/Trauma Response producer. Actually spend a healer-kit charge and successfully stabilize a dying living creature, then grant1 HP direct-state recovery subject to HP prohibitions. The declared ten-charge kit is not a substitute for the transaction; no dead revival or Wound cure. |
| Thief, Goblin | Nimble Escape; allocation24/line329; pinned source bindings432 | Bonus Action Hide/Disengage must share the actual Bonus Action allowance. Current ordinary Action Disengage is not the ancestry variant, and no source128 Hide producer is admitted. |
| Thief, Goblin | Fury of the Small; allocation25/line330 and initial use426; source bindings434/operational85 | Missing actual choice/consumer despite recorded1/1 use. Add level4 to one chosen existing damage type of one positive raw attack/spell packet against a larger creature, before defenses. Small Thief versus Medium dwarves is a genuine applicable context. |
| Thief, Shadow Goblin | Shadow Blend; allocation28/line333 and initial use427; source bindings475/operational91 | Missing activation/ending producer and native light qualification. An Action in actual dim light/darkness spends the real use; later movement, Action or Reaction ends invisibility. An inert Bonus Action alone does not. Unity's dark appearance is not native dim light. |

These checks cover the specifically identified obligations, not an exhaustive ancestry/background certification. Their source blobs are now included in the companion JSON's verified pins.

## Interruptions required for complete playable coverage

- **Overwatch attack-from-zone:** `SourceOverwatchAttackTriggerUnavailable` (`SourceCampfireOverwatch.cs:58–90`) can block an enemy's attack when the Soldier has a genuinely available live shot. Movement-triggered Overwatch being playable does not complete this trigger. Do not silently decline/forfeit the player's shot or bypass the guard to keep AI moving.
- **Protective Stance:** the missing selected Paladin feature needs its actual activation, finite use and optional Reaction/interposition on an adjacent ally's weapon hit. Its source unpreventable transferred damage cannot be treated as a new ordinary reducible packet or recursively redirected. Generic Guarded stance is not this class feature.
- **Shield:** the Cleric actually knows it. Pinned spell catalog `/spells/16/operational` requires a Reaction before the triggering attack/damage resolves, then attack re-evaluation against +5 AC; no retroactive repair of already resolved damage. It may protect a perceived willing creature within30 ft, not an invented self-only restriction.
- **Sanctuary:** both Paladin and Cleric actually know it. `/spells/21/operational` requires the actual first-attack WIS save and legal retarget/forgo continuation, with concentration/offensive-break rules. It must not silently erase the attacker's whole Action when lawful alternatives remain.

These remain **coverage obligations, not runtime acceptance**. [GPT coverage guidance](GPT_COVERAGE_GUIDANCE.md) records the observed response and its provenance separately.

## Smallest concrete gaps

1. **Connect the existing genuine preparation stage to scene entry.** The fresh session immediately executes `BeginFixedEncounter` (`CampfireSourceSession.cs:24–32`). Initial poison stock is explicitly zero (`CampfireSourceRosterContent.cs:339`); source 125 permits preparation only in the initial eight-hour window, and `SourceCampfirePoison.cs:36–42` closes it once enemies are local. Let the player perform the admitted kit/rest/clock process before entering combat. Do not seed free doses, invent a rest receipt, or refill after encounter entry. This unlocks the three already implemented recipes; Mindburn still needs its own source-bound consumer.
2. **Complete actual granted producers.** Remaining Paladin actives: Divine Sense, Protective Stance, Sacred Touch, Righteous Challenge and Bolstering Presence. Cleric: Divine Smite plus Sacred Chant/Sermon. Thief: Feint, Vanish and Cunning Movement. Remaining known spell repertoires require source-bound cast/target/component/effect support. These are not icon-only fixes.
3. **Finish the existing Tactical Assessment review before selecting source 129.** Do not treat its compiled local candidate as accepted runtime.
4. **Resolve Suppression Fire separately.** Common `S` tiers and the packet yield 1d6 at level 4; the preserved older decision uses Soldier level (old 3d6 at 3, proposed 4d6 at 4). The accepted next-scope explicitly leaves this conflict unresolved, along with area/multi-target/ammunition bindings. No new scaling is adopted by this audit.
5. **Keep absent contexts honest.** Disease, locks/traps/devices, positive half-cover, initiative rolls and broader Overwatch trigger modes are not demonstrated by the current exposed fixed-order arena. Documented absence does not prove complete implementation of the relevant passive or active system.

## Authority and limits

- Actual owner roster: four level 4 Paladin/Mercy, Cleric/Bishop with Radiance, Soldier/Commander, Thief/Rake; six separate CR2 Deep Dwarves. Model meshes and animation names supply no rules.
- Preserved book/common operational references are pinned at `46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4`. Exact packet/normalized class/amended Sniper bindings are pinned at `1cf42894bb48cf39acaf8a6553c6ca612b65387e`. Genesis allocations are separately bound to `3d340e792492b8d4963215f0798e877d4c8dbddf`. The JSON retains raw SHA-256 verification against each inspected Git blob and exact `/cards/<index>` effects/source provenance.
- The source packet is preserved; accepted amendments control: Soldier has 30 Standard bolts, initially unloaded; ordinary crossbow d10, Overwatch d8, Sniper d12. Class poison capacity 3 is not an initial inventory of 3 prepared doses.
- Paladin chose **Defense**, not Dueling or Protection; Extra Attack is level 5, higher Oath abilities are not granted. Cleric Divine Smite is its own 1-Conviction technique, not the Paladin post-hit Smite. No other subclass/attunement benefits are silently combined.
- Selected conditional/passive features are recorded distinctly from executable, currently reachable effects. This report does not add runtime authority, settle unresolved rules, certify all four full classes, or claim full-game/engine completion.

**Companion evidence:** [LEVEL4_CAPABILITY_AUDIT.json](LEVEL4_CAPABILITY_AUDIT.json) contains every chronological grant, source-card identity/effect, exact spell row, verified authority pin and observed implementation hash.
