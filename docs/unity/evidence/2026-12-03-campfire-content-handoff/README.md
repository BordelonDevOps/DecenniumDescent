# Campfire content handoff intake

Status: design packet imported and source bytes verified; no Campfire runtime acceptance. The owner has resumed work with “Now continue with the slice”. The current increment is the owner-authorized class-wide Soldier Sniper Shot/ammunition amendment; its implementation and qualification are separate from this intake. The earlier review hold below is historical.

The owner supplied `Decennium_Descent_Campfire_Codex_Handoff.zip` on 2026-12-03. The seven files under [packet](packet/README.md) are retained byte-for-byte. The corrected [character and enemy builds](packet/Decennium_Descent_Campfire_Character_and_Enemy_Builds.md) describe the intended encounter; the original plan inside that packet is historical where superseded. Neither the manifest nor its arithmetic checks are an engine import format or gameplay evidence.

## Owner decisions

- Four directly controllable characters: Paladin, Cleric, Soldier and Thief, all level 4.
- The owner explicitly confirmed **six CR 2 Deep Dwarves** during intake: “Use the six CR 2 Deep Dwarves.” This resolves the earlier level-2 wording without claiming CR equals character level.
- Established Decennium lore and mechanics govern gameplay. The tactical presentation should follow the requested Owlcat/recent-XCOM direction.
- The corrected packet proposes Mountain Dwarf Mercy Paladin, Nomadic Human Radiance Cleric/Bishop, Mountain Dwarf Soldier/Commander and Shadow Goblin Thief/Rake. Ancestries, background selections, equipment allocation, waystation, supply-recovery premise and local enemy roles remain labeled authored scenario choices.

The generic numerical-club scene at `f94a9b584ff2b29f9ef5f04acda1abbe2abf0167` is retained technical history, not the intended game. Its profile and supported saves must not be relabeled as these builds.

## Verification and review

[IMPORT_VERIFICATION.json](IMPORT_VERIFICATION.json) records the archive SHA256, six indexed member size/hash matches, and all 24 source size/Git-blob/SHA256 matches against pinned content commit `46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4`. The seven extracted files also remain byte-identical to the archive. These are integrity checks, not compilation, gameplay, Unity, save/replay, balance or performance tests.

An independent read-only agent review confirmed the roster/presentation alignment after the owner's CR2 decision and the three disclosed enemy procedure gaps. It independently verified all 24 source hashes. The bestiary 108/109 reviews do not grant general operational approval.

The separate [native support map](NATIVE_SUPPORT_MAP.md) identifies reusable procedures, fixed-profile restrictions, missing selected class procedures and the current fixed size/STR carrying calculation. The rulebook hash listed as an external attachment in the source index was not independently checked; the rulebook itself is not in this seven-file archive.

## Current amendments and source concurrence

The [Soldier Sniper Shot rule decision](../../SOLDIER_SNIPER_SHOT_RULE_DECISIONS.md) records the subsequent owner amendment, not a revision of the preserved incoming packet. It adds automatic Soldier-1 Sniper Shot (one Action, one Bonus Action, one actual projectile, d12 base) and versioned Standard/Bleed/Crush ammunition effects on compatible individual projectile hits. It preserves ordinary repeating-crossbow d10 and **Overwatch d8**, resolving the packet's Overwatch d10 conflict. Campfire stock is now 30 total Standard-tipped bolts, five loaded plus 25 reserve after actual preparation; the general Soldier starting package is unchanged and no free special-tip allocation is granted. Historical ammunition, accepted receipts and saves retain their old interpretation. This source amendment is not evidence of completed runtime or Campfire qualification.

GPT response `34f0fa24-3ab3-5b09-b372-2a9dd7100fee` in the existing Part 3 chat supplies the following **Campfire-only provisional completions** under the owner's standing Codex/GPT delegation. [Exact retained response](GPT_ENEMY_PROCEDURE_BINDINGS.json). Codex concurs after checking the cited local sources. This resolves the three design bindings for these six individuals; it does not approve the whole bestiary 108/109 package or claim native implementation.

1. **Heavy Blow:** one physical nonspell melee attack, one Action, one legal target within 5 ft; printed +5 and `1d10+2` bludgeoning remain authoritative, with a normal critical `2d10+2`. An independently legal ordinary opportunity attack uses one Reaction instead of an Action. No Multiattack, Press, knockdown, extra attack or Club fallback is granted.
2. **Prepared Ground:** advantage on the first actually rolled qualifying attack or ability check while occupying an actual intact fortified position inside the occupied lair, with recorded familiarity. Active Perception/Search and initiative qualify; passive scores, saving throws, damage rolls and previews do not. Record one use per actor and camp encounter instance, covering approach, scouting, combat, withdrawal and reentry. A miss, failed check or cancellation of advantage by disadvantage consumes that actual rolled use; rejection, rollback and duplicates do not. Turns, post changes and save/load do not reset it. Only a genuinely fresh scenario supplies a new instance. A campfire, ordinary cover or a label alone does not satisfy the predicate; retain the trait and evaluate false if the authored staging fails it.
3. **Six individual allocations:** ordinary eyesight/hearing and two usable hands; no PC Dwarf traits, Darkvision or special senses. Common and Dwarvish understanding/speaking/reading/writing are authored individual competencies. Printed WIS 12 yields untrained Perception +1 and baseline passive 11. Each receives one unique actual `martial-melee-weapons.warhammer` (2 lb), held in two hands for the linked Heavy Blow, and `adventuring-gear.clothes-common` (3 lb). Losing the usable hammer disables that attack until lawfully restored. Sitting is a pose, not Prone. Add no armor, shield, coins, consumables or generated loot table. AC 13 remains independent of clothing; no Plate is inferred. Hearing anatomy does not establish an implemented sound-evidence channel.

The printed Deep Dwarf profile remains **CR 2, AC 13, HP 68, Speed 40 ft**, with unchanged ability scores, defenses and Heavy Blow numbers. Item identities and ownership are real encounter inventory; these individual loadouts are authored allocations, not printed bestiary facts.

### Local source verification for the enemy bindings

All source references below use content pin `46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4`:

- Public `deep-dwarf.md`, Stat Block / Traits / Actions: the printed statistics, WIS 12, Prepared Ground and Heavy Blow agree with GPT's statement.
- Bestiary reconciliation 108 `derived/PROCEDURES.json`, `/profiles/12/actions/0`: proposed B02 melee reach 5 ft, one Action, +5, d10+2, dice-only critical and independently legal ordinary melee opportunity use. `/profiles/12/traits/0/procedure`: proposed PG02 actual first rolled attack/check, physical fortified position/familiarity, no illegal-declaration consumption or reentry refund. Selecting these scoped completions does not promote the other proposals.
- `DescentReviewChanges/ReviewBible/docs/mechanics/CORE_RESOLUTION_PLAYTEST.md`, Injury rules: initiative is a Dexterity check. `COMBAT_ACTION_PLAYTEST.md`, Hide: passive DC is 10 + WIS Perception modifier including applicable proficiency; the authored untrained WIS-12 individual therefore has baseline 11. Its Opportunity attack procedure still governs actual trigger/resource legality.
- `DescentReviewChanges/ReviewBible/data/playtest/equipment_acquisition_candidate.json`, `/items/47`: `martial-melee-weapons.warhammer`, source weight 2 lb, ordinary d8 bludgeoning / versatile d10. `/items/99`: `adventuring-gear.clothes-common`, source weight 3 lb. The source monster attack's printed modifier remains +5 / +2 rather than being recalculated from the physical item's PC rules.

The unchanged packet is evidence of what was received; it does not override accepted rule decisions by being imported. Corrections and consensus are recorded separately.

## Current implementation boundary

The first dependency is exact content/source identity, chronological character creation and advancement, real inventory/resource provenance, and a mapping to the available native procedures. Selected mechanics, awareness/initiative/surprise, presentation and full solo encounter qualification follow in the packet's documented order. The known ten-actor retained-history reservation limit must be resolved before claiming complete combat. Companion automation and co-op remain later work.

The three enemy bindings now have the explicit scoped GPT/Codex concurrence above; Overwatch remains d8 under the later Soldier amendment. The current Sniper/ammunition increment must retain its own implementation and qualification evidence. Genuine ten-actor production, trait-use state, awareness/initiative, the other selected class mechanics and the complete Campfire scenario remain implementation work; this document does not supply their acceptance.

## Historical review close and owner hold

The independent final document review passed: the intake records preserve source, authored-design, static-inspection and runtime-acceptance distinctions and do not resolve the pending procedures by assumption. No tests were run for this documentation-only intake.

GPT's visible interim response acknowledged the Overwatch conflict and said it would retain `1d8+3` if the cited accepted decision/runtime matched, leaving ordinary crossbow attacks at `1d10+3`. This was an interim acknowledgment, not a final new policy or implementation acceptance. The owner subsequently began a Soldier-bolt discussion in that same GPT chat. Codex did not interrupt that discussion to obtain a final disposition.

The owner then directed: “hold off when you finish this before you implement things. I am double checking some math and dynamics”. Intake review completed and implementation paused at that point. The later “Now continue with the slice” resumes the work and supersedes this historical hold. The current amendment and scoped source dispositions are recorded above; neither this resumption nor the source reconciliation is gameplay acceptance.
