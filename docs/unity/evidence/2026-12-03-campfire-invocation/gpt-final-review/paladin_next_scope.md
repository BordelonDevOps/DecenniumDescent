# Next selected Paladin dependency: source mapping and bounded acceptance

This is a source-only recommendation for the already-selected Campfire Paladin, following actual acceptance/publication of Invocation candidate `ecb3c9d4388c726cd7ddb2cdc4b30cd4198ad439`. It is not implementation or runtime acceptance. No code, compiler, gameplay or tests were executed or changed.

## Existing character and authority

The actual character is Mountain Dwarf Paladin4, Mercy Oath, Defense style, STR18/CHA14: **S1, M2, PB2, RP4 and a separate Lay on Hands pool20**. These are immutable source/grant plus explicitly authored current allocations, not funding caused by opening a new profile. See packet `authority/input-1/Decennium_Descent_Campfire_Character_and_Enemy_Builds.md:43–95`, `authority/paladin/paladin.md:22–48`, and final `Laboratory/Model/CampfireSourceRosterContent.cs:67–72,517–520`.

All three requested consumers are already actually granted, rather than newly selected. The next **smallest native increment is Lay on Hands**, then actual Merciful Smite, then the selected Blessing of the Meek Oath spell and its real strain/entitlement consumer. They can share carefully versioned infrastructure, but must not be relabeled as each other or as Cleric Rites. The existing future completion path still includes other selected abilities and genuine Thief poison to Cleric cure; these three do not complete the full encounter.

## Exact operational bindings

| Consumer | Source-set behavior at this Paladin4 | Dependencies and exclusions |
|---|---|---|
| Lay on Hands | Action; one living creature touched; choose1–4 actual pool points, heal1HP/point before normal recovery restrictions/cap; separate finite pool20 | No RP, no spell Dissonance, no healing→RP conversion or refill. Dead/Wounds excluded. Genuine normal0HP living recovery uses shared life rules. |
| Lay on Hands alternate | Action; spend exactly5 pool points to end Poisoned **or** allow one immediate save against an existing disease which permits saves | Not5HP healing and not blocked by the4-point ordinary-heal ceiling. The existing pinned build expressly clarifies this at line73; this is not a new level4 exception. No disease, cure target, damage or save is fabricated. |
| Merciful Smite | After an eligible actual own-regular-turn melee weapon hit, choose1RP for1d6 radiant or2RP for2d8; critical2d6/4d8. One paid Smite total per actual round | Does not grant a second attack/Action, duplicate baseSmite, consume a generic Reaction, add CHA/STR again or produce spell Dissonance. No off-turn level7 reactive grant at level4. |
| Merciful healing | After actual radiant Smite damage, pool=`min(3,floor(actual radiant damage dealt/2))`; divide among up to3 legal living allies within10ft of Paladin | Apply normal independent restrictions/caps. Do not use weapon damage, pre-defense roll or overkill speculation as an extra source. No Wound/death removal, further Smite or healing-copy chain. Source allies include self unless explicitly OTHER. |
| Blessing of the Meek | Rank1 Oath spell; Action; printed2RP; one legal living ally within30ft;2d6+2 normal healing | If that target's HP **before this healing** is strictly below half its effective maximum, grant+2AC until start of caster's next regular turn. No requirement of positive healing is printed for that pre-state AC condition. No concentration is printed. No resurrection/Wound removal. |

Source locations: `paladin.md:98–106` (Lay on Hands), `:28,42,417–427` (Smite), `:478–492` (Blessing). The accepted build repeats actual level4 numbers at`:71–74`. Shared targets, costs, normal healing, stacking and copy limits are in `CLASS_PLAYTEST_RULES.md:11,15,23,25,33–37`.

## Required mechanics and honest pending choices

**Lay on Hands first.** Reuse actual living-target/perception/LoE and ordinary touch rules, actual Action, shared healing/cure/life and the source-owned pool. Extend typed paid-producer Mercy provenance with the real Lay on Hands producer; ordinary positive pool healing may qualify the already-selected Aura under its existing source/recipient/calendar/round allowance. Cure-only spends do not invent a positive HP trigger. Do not route it through Rite, Ground, Radiance or Faith's Rite-healing code. The source says touch, but does not independently assign ordinary-spell V/S/F components or a weapon-handling exemption; do not invent those costs.

**Merciful Smite next.** Its election is after a real hit. A safe native contract freezes that exact attack/critical/owner/turn/reach/custody result, permits decline or lawful price, pays once and resumes the original transaction without another attack roll. Choosing recipients/allocation after actual radiant damage requires a deterministic retained choice when the allocation is not supplied at an earlier lawfully information-safe point. It must coexist with KO/drop/reaction timing and survive pending-state save/restore. No automatic max-cost Smite, auto-recipient choice or free hidden information should replace an actual election.

The maximum3 is the Smite-derived pool, not permission to heal each of three targets for3. Normal target caps do not refund the paid RP or create redistributed surplus without a defined legal allocation. Negative/missing recipients, duplicate targets, stale attack choices, repeated resolution and unrelated-hit replay must fail atomically. Preserve the existing damage attribution needed to distinguish actual radiant Smite damage from the weapon packet and avoid applying a shared damage defense twice through careless composition.

**Smite/Aura interaction recommendation (new narrow cross-producer completion for the root to adopt, not a claim of prior runtime acceptance):** the prohibition is on further Smite/healing-copy effects. Aura of Mercy's fixedS separate normal recovery is not a percentage copy of the damage. A positive actual primary Smite-healing allocation therefore remains a finite/paid original heal eligible for the existing Mercy allowance, while the Smite copy and Mercy recovery cannot recursively generate another Smite, percentage-copy or another Mercy settlement. Keep the Smite-generated budget≤3 before this independently qualified rider. If implemented, record this exact interpretation rather than silently inventing a new loop.

**Blessing last.** It is the first requested actual Oath-spell consumer, so the real source-built Paladin needs its own casting/strain/Refrain and consumption provenance. Reuse ordinary spell sequencing and rank1 rules; printed2RP is the card's base price, not a waiver of genuine existing strain rules. Source Dissonance limit is6 for PB2/CHA2; the protected direct-melee-hit entitlement reduces only the next qualifying Oath spell's Dissonance by1, floor0, before its actual deadline. It does not reduceRP, reset Refrain, stack or vent old Dissonance. Current `SourceMeleeClassRules.cs:62–82` establishes historical direct-hit entitlement but has no spell-consumption record yet; new consumption must prevent repeatedly spending one historical hit. Lawful direct opportunity hits can establish the entitlement, but level4 Smite itself remains limited to its own regular-turn trigger. Preserve actual same-name Refrain ordering, source-owned spell identity, original cast causes and pending/counter behavior only where the actual admitted profile supplies such consumers.

Blessing's timed+2AC must use the original owner's nextStart, exact pre-heal threshold and existing strongest same-stat bonus/expiry rules. It does not grant concentration merely because it is an Oath spell: the card is an instantaneous heal plus finite AC benefit, not a sustained zone. Its finite paid positive original healing can qualify Mercy under the same shared allowance, never Ground or Rite-only riders.

## One actual missing binding before Blessing's component path

The inspected Blessing card and normalized `paladin.json:777–813` supply action/cost/rank/target/duration/effect, **but no V/S/F component declaration**. `SPELL_INTEGRATION_RULES.md:33–39,76–78` requires actual components and defines their meanings; it does not set a blanket V/S/F default for every Oath card. The Campfire equipment paragraph at build`:95` says what to do **for an S-component spell**, not that this particular spell has S. A worn holy symbol is not a third hand or a universal gesture waiver.

Consequently do not silently copy a namesake spell, append V/S/F, impose unstated costly materials or infer a free-hand exemption. Before enabling Blessing's component-dependent path, recover an exact accepted binding or record a narrow explicit completion under the owner's delegated source/API process. This does not block the present Invocation verdict or starting the fully specified Lay on Hands dependency. Missing component metadata must not be presented as already source-set. No wider redesign or milestone gate follows from this one finite mapping.

## Concrete next acceptance

For the immediate Lay on Hands increment: actual source grants and pool20; genuine legal touch payments and positive/capped/zero healing; actual Dying/Stable recovery as reachable; independent5-point Poisoned/disease-save alternatives where real subjects exist, with absent producers still labeled mechanical; positive Mercy versus zero/cure-only exclusion; source pools and PaladinRP kept separate; no strain or borrowed clerical riders; current actor/recipient authority before retries; pure query/discovery/assessment; exact retries/conflicts/rollback; pending Mercy and healing histories restore/replay correctly; forged pool/payment/recipient/cure/allowance state rejects; older wire121 and prior saves remain byte-identical. Retain genuine multicommand paths, exact compiler/DLL/source/report bindings and affected compatibility, not an unnecessary restart of accepted full-engine suites.

For Smite and Blessing when reached, add genuine paid source-specific producers and elections, exact sharedRP exhaustion across the two, damage/critical/radiant-only healing math, actor/recipient bounds, mandatory consumer effects and pending-state restores. Blessing must demonstrate its actual primed and unprimed strain behavior, entitlement consumption/expiry, true pre-state half-HP AC boundary and original timed expiry. Mechanical protection/cure combinations remain honest supplements. Neither this next scope nor its component controls waive the mandatory genuine Thief preparation→Poisoned→actual Cleric cure witness or full-fight/history/Unity qualification.

## Raw inspected pins

| Packet path | SHA256 |
|---|---|
| `authority/paladin/paladin.md` | `8a38c2bcbf982575ea7e7464794b7fcd8be5caa3b732f56d7cda4b8b2ed3825c` |
| `authority/input-7/paladin.json` | `f028a253a1a08dd17e42a2abbcd3d7f7a484ea9d8255c934339bdf1739ae8e09` |
| `authority/input-1/Decennium_Descent_Campfire_Character_and_Enemy_Builds.md` | `4bf42dd703098c4586a8c7a98f669d992152c1b42f0bb33b4af830fb843e194f` |
| `authority/input-0/Campfire_Build_Manifest.json` | `a5f58ef774330d83eacafcf5bc7399004182bf2303b134ef3e1d6f9273e0a1c6` |
| `authority/class-rules/CLASS_PLAYTEST_RULES.md` | `adb2f4752b45dc70ce792a675bb30dda362aab5056588061bcde3ba31c4c8a81` |
| `authority/spell-integration/SPELL_INTEGRATION_RULES.md` | `55f486de8d38a6734f8f0f2f62066401504f5b1311ebe66693175876b3f7aa6d` |
| `source/com.decennium.foundation/Laboratory/Model/CampfireSourceRosterContent.cs` | `d530d07ed0f132ec7f9fc38637990b765329cff40af67706196fbd63e08a6b52` |
| `source/com.decennium.foundation/Laboratory/Model/SourceMeleeClassRules.cs` | `4d43dd50a20560a07c343d792bfced77f7d05ed55439e8a28fc8afe1c8c39908` |
