# Source133 preparation, approach and rolled opening

GPT response: `397e63e7-e190-5f3e-bd23-3d6bfd867e0e`

Review chat: https://chatgpt.com/g/g-p-67f17555a8dc8191a2b5b81e6d8adc12-dungeon-crawler/c/6afc835f-7e18-83e9-abab-c586b2dcc107

This records source/API concurrence, not implementation or runtime acceptance.

+**Concur: proceed with source133/D7, inheriting accepted132, to deliver preparation → approach → detection → rolled entry in Unity.** Keep129/130 parked. Feint and further cosmetic work are not prerequisites.

I checked the retained agreement at `615278808`; its SHA256 matches your supplied `3005c8df…`. This is source/API concurrence, not runtime acceptance.

**Ordinary timing: adopt these exact bounded bindings.** Use the actors’ existing `WorldIntervals`; do not create duplicate budgets.

| Operation | Binding for133 |
|---|---|
| Accessible pickup/drop/draw/stow and supported ordinary container handling | **One active second**, preserving actual access, custody and hands. Do not impose six seconds universally. |
| Shield don/doff | Preserve its specific **Action** requirement. Adopt a stationary **six-second ordinary activity**. |
| Reload | **Action**, stationary six-second activity, actual held crossbow, accessible ammunition and usable loading hand. Reserve inputs; transfer ammunition only at completion. |
| Apply Poison | **Bonus Action**, stationary six-second activity, actual held weapon, accessible prepared dose and free hand. No additional Action. Consume/apply at completion; coating lifetime starts then. |
| Hide | Preserve the established pending lifecycle: begin at the actor’s actual Start, pay Action, complete at next own Start, then evaluate eligibility and roll once where required. Movement requires completion or cancellation. No ordinary Bonus Action shortcut is granted here. |
| Search | Explicitly adopt the same **Action + stationary full six-second interval** for this source-built profile. Name a candidate location and resolve at completion. This duration is an operational completion, not something inferred merely from tactical “Action.” |

For the newly completed six-second procedures, use **own Start → next own Start**. Cancellation/interruption retains the spent allowance and elapsed time, releases reservations, and grants no completed reload, coating, Hide or Search result. Normal calendar refresh remains legitimate; entering combat supplies no extra refresh.

The one-second handling rule is already explicit in [Inventory decisions, lines18–20](https://github.com/BordelonDevOps/DecenniumDescent/blob/615278808e3bfce3925258d2090c019958cd501f/docs/unity/INVENTORY_RULE_DECISIONS.md#L18). Existing ordinary Search supplies a full-interval precedent but currently requires an off-calendar actor; adapt it to the actual Campfire calendar instead of borrowing that identity. [Existing Search implementation](https://github.com/BordelonDevOps/DecenniumDescent/blob/615278808e3bfce3925258d2090c019958cd501f/engine/com.decennium.foundation/Laboratory/Model/SharedExplorationSearch.cs#L65)

**Overwatch stays combat-turn-only in this successor.** Its printed Bonus Action designation/next-regular-Start expiry does not establish an implemented ordinary designation-and-entry procedure. This is an implementation boundary, not a universal canon prohibition.

Before combat, Soldier preparation is real handling, reload, readiness and positioning. Show:

> **Overwatch — available on your combat turn. Prepare and load your crossbow before combat.**

After entry, retain Bonus Action designation, Reaction/projectile payment and actual expiry. The new ruins must replace the old exposed5×5 visibility assumption with actual footprint visibility/range and per-shot perception/line of effect. Preserve the existing unsupported ally-attack protection; do not silently discard newly reachable reveal triggers. [Current Overwatch admission and geometry](https://github.com/BordelonDevOps/DecenniumDescent/blob/615278808e3bfce3925258d2090c019958cd501f/engine/com.decennium.foundation/Laboratory/Model/SourceCampfireOverwatch.cs#L43)

**Approve the15×13 normal-light stone/ruin map and enterable hearth at(8,8) as133 scenario facts.** Preserve131/132’s(3,3). Bind support, movement blockers, sight blockers, effect blockers, cover, locality, initial positions and observer/search ranges explicitly in fingerprinted content. Stone artwork supplies none of these automatically.

Use the adopted ordinary dwarf senses and passive11. No facing, Darkvision, hearing alarm, darkness benefit or passive Prepared Ground bonus. Prepared Ground remains false unless the complete fortified occupied-lair/familiarity predicate is actually bound. Hidden and threat awareness remain per observer; reacquiring concealment does not erase earlier threat awareness.

There are **two concrete integration seams to resolve within this module**:

1. **Fractional detection and entry.** Current observation can retain partial-path evidence, but it does not itself stop advancement at the first threat event. Current fixed entry rejects unfinished traversal. Add the native detection boundary and persist the exact triggering position/time/expenditure. Tactical targeting and continuation must honor that position; retaining a fractional record while attacks use the old integer anchor is insufficient. Do not finish the edge, snap, refund movement or defer detection until arrival. This is required implementation of the settled contract, not a new initiative ruling.

2. **Fire before encounter.** Accepted131 explicitly excludes ordinary-world approach timing. Merely moving its footprint does not authorize ordinary hazard occurrences. For this finite scene, the smallest solution is **actual, geometry-proved detection before hearth contact on every admitted approach**, followed by the existing tactical fire procedure. The hearth remains enterable. If a legal undetected route can reach it, that needs an explicit ordinary occurrence/cadence binding; do not silently remove the tactical guards or leave reachable fire harmless. [Accepted fire decision](https://github.com/BordelonDevOps/DecenniumDescent/blob/615278808e3bfce3925258d2090c019958cd501f/docs/unity/evidence/2026-12-10-campfire-fire/GPT_SCENARIO_DECISION.md#L11)

**Implementation order is now concrete:** labeled Reload/readiness in parallel; ordinary preparation and positioning; observation/detection with exact handoff; existing agreed initiative/ties/surprise/opening intent; then integrated Windows-player qualification.

Completion must demonstrate lawful5/25 loading, real Hidden/exposure, detection interrupting movement, a concealed declaration with the initiator sometimes losing initiative, one correctly paid opener, and deterministic restore through pending work/detection/ties/opening. Include actual map-aware combat continuation, hearth behavior and unchanged older saves. Preserve132 Smite/shared Conviction and existing history-capacity refusals.

Proceed directly with this playable implementation. No129 acceptance, Feint module, whole-engine restart or additional planning gate is required.
