# Actual GPT scope concurrence

Response `eac2502e-65ea-59f2-bca5-6a17ab05732c`, 2026-12-12. Codex concurs. This is implementation scope, not runtime acceptance.

**Concur: begin source132 Divine Smite, including its usable Unity action. Thief Feint follows after bounded acceptance.** Source129/130 remain parked. This settles the implementation contract; it is not runtime acceptance.

I verified the pinned [Cleric card and engine](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/classes/cleric.md#L276) and accepted roster selection.

| Binding | Agreed behavior |
|---|---|
| Identity | `cleric.base.divine-smite`, already selected by this Cleric |
| Cost | **Action +1 Conviction**, including a committed miss |
| Target | One actual enemy, perceived and within **60ft**, with clear line of effect; total cover blocks |
| Attack | Actual PB + WIS: **+6** for this character |
| Damage | **1d8+4 radiant**; critical **2d8+4**, one damage event |
| Critical | Natural1 misses; natural20 hits critically. Preserve applicable condition-driven criticals |
| Frequency | **At will; no recharge**, subject to Action and finite Conviction |
| Dependencies | No weapon, ammunition, focus, free-hand or V/S/F requirement; no RP, spell rank, Overcast or Paladin offer |

**I explicitly approve the proposed ranged, nonweapon technique classification as a bounded completion.** It is not wording recovered from the card. Apply existing Prone, Dodge, cover and condition predicates. Close-hostile disadvantage specifically requires a non-Incapacitated hostile within5ft **that can see the Cleric**—not the reverse. There is no long-range band or elective melee knockout.

Aggressive’s weapon bonus and Focused’s spell bonus do not apply. Radiance’s healing-Rite specialization does not augment this attack. The [shared combat rules](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/COMBAT_ACTION_PLAYTEST.md#L117) establish those distinctions.

The existing actor-owned Conviction pool starts at **5**, shared with Invocation. No refill on entry, loading or enabling132. Canonical beneficial-rest recovery remains unchanged; this increment adds no rest or generator. Smite neither adds spell Dissonance nor vents it, and counts as active magical-class activity for its turn without resetting Refrain.

Both implementation hazards are confirmed:

- **Conviction:** replace the successor’s Invocation-only accounting with chronological Smite/Invocation debit validation, including every retained before/after balance. Preserve older-profile validation and bytes.
- **Radiant settlement:** use a source132-owned Divine Smite attack/event record. Reuse applicable defense and life/Wound machinery without manufacturing Paladin, weapon or spell history.

Use the proposed **wire132 / marker0xD6 / `UseDivineSmite`**, confirming collision freedom in the implementation checkout. Inherit source131 fire and accepted UI corrections; old131 saves retain their original semantics.

Completion requires genuine hit/miss/critical and exhaustion evidence, interleaved Smite/Invocation spending, authoritative retries and atomic denials, five deterministic connected modes, source131 save compatibility and affected checks. Label unavailable geometry/defense witnesses as component controls; no broad qualification restart.

The Unity icon must support actual enemy targeting and display current Conviction, costs and availability. Native records must drive radiant hit/miss/critical and HP/TEMP feedback, with no duplicate effects from retries or loading. Actual Unity use and the delivered player build belong in this increment.

**Inspection limits:** source inspection only; no new gameplay, Unity execution or build performed here.

:chatgpt-content-reference{index="0"}[Campfire_Divine_Smite_Source132_Contract.md](sandbox:/workspace/scratch/d6e493f47afd/Campfire_Divine_Smite_Source132_Contract.md)  
:chatgpt-content-reference{index="1"}[Campfire_Divine_Smite_Source132_Contract.zip](sandbox:/workspace/scratch/d6e493f47afd/Campfire_Divine_Smite_Source132_Contract.zip) — contract, exact source bindings and disposition, with manifest.

## Activity clarification

Response `87125da6-ace5-5cae-8df5-b1abc5c8472f`, 2026-12-12. Codex concurs.

**Concur. No new Cleric End-turn cooling consumer is required for this bounded source132 increment.**

The accepted source fixes initial Cleric Dissonance at zero and only permits Invocation to reduce it toward zero. Smite adds none, so there is no reachable positive value for an End consumer to change. This follows [SourceInvocationRecords](https://github.com/BordelonDevOps/DecenniumDescent/blob/e030dec0b7420ecf466b188316df7b035de5aca0/engine/com.decennium.foundation/Runtime/Core/SourceInvocationRecords.cs#L71) and its existing validation.

Retain the proposed activity evidence with these bindings:

- One `MagicalClassAbility` record per **committed, paid Smite**, including misses, bound to its exact command, receipt revision, actor, clock and actual own-turn `SpellTurnIdentity`.
- No record from reads, rejection, rollback or duplicate retry. Strict restoration must reject missing, duplicated or mismatched activity evidence.
- Keep it inside the source132-owned envelope. Preserve the global casting-array restrictions and Paladin’s separate strain timeline.
- Expose Smite’s contribution to the owning actor/turn activity predicate; do not present it as an exhaustive replacement for other Cleric magical producers.

The genuine **Smite → Cleric End** route should prove correct activity attribution, unchanged zero Dissonance and persistence/retry behavior. **Zero remaining zero does not prove that cooling was suppressed.** Report positive-strain cooling suppression as an unqualified integration limit; any arranged component check remains labeled accordingly.

Before a future module admits positive Cleric Dissonance, it must connect the actual End consumer to all applicable Cleric activity producers. That future obligation does not block this offensive ability.

Continue source132 under this clarification. This is source/API concurrence, with no new execution or runtime acceptance claimed.

