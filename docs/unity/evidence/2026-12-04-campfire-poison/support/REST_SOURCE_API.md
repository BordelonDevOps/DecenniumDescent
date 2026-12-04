# Thief preparation: rest and shared-state API inventory

Read-only source/API investigation against accepted Engine `8c96434e30419ffcc07876c2e2103798643b8b46`. No code changes, test execution, simulation execution, or new gameplay acceptance. This document is a proposal for explicit GPT/Codex operational concurrence, not recovered authority for the missing bindings.

## Established scope and physical facts

The accepted next scope is `docs/unity/evidence/2026-12-03-campfire-blessing/gpt-final-review/blessing_next_poison_scope.md:21-29`. Canonical authority is `46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4`: known Tier-I preparation with the actual kit during a real long rest, level-4 cap three, no ordinary RP/gold/DC15 charge, no stock at genesis, no stockpiling/sale. The first selected output is one each Bloodleech, Crippler and Venombite in the three actual empty vials. Stored-dose expiry is not specified. A completed eight-hour Rest Watch and relevant supplies/safety/rest debt remain required; the preparation completion/interruption/cadence binding needs explicit concurrence.

`Laboratory/Model/CampfireSourceRosterContent.cs:171-188,335-339,429-478` already supplies:

- `camp.party.thief.poisoner-s-kit.1`: carried 2 lb; three carried `camp.party.thief.glass-vial.1/.2/.3`, 0.1 lb each. Vials are physical portable equipment, not existing water vessels or content rows.
- `camp.party.thief.rations-1-day.1.food`: actual shared ResourceLot/InventoryLot, 10 food-pound, owned by Thief and cached at `ground.0.0`.
- `camp.party.thief.waterskin.1.water`: actual shared ResourceLot/InventoryLot, 4 water-pint, plus WaterVessel/VesselContent identity, cached at `ground.0.0`.
- Four known formula declarations, prepared capacity three, actual prepared quantity zero. No reagent lot or quantified poison recipe exists.

The ground food/water are real consumables, not merely allocation descriptions. They are not reagents. They do not by themselves prove an admitted sufficient provisioning plan, access from the Thief's current `(3,0)` position, or eight-hour qualification. The approved dose content mass is 0.02 lb, separate from the empty vial and kit: 23.5 -> 23.56 lb carried after genuine preparation.

All paths below share prefix `engine/com.decennium.foundation/` unless otherwise stated.

## Existing reusable machinery and restrictions

| Seam | Actual capability and present restriction |
|---|---|
| `Runtime/Core/WorldScheduleRecord.cs:9-48,123-128` | One elapsed rational calendar, analytical skipped empty intervals, latest-start and cursor validation; no bank of skipped Actions. No fixed origin-zero requirement in generic validation. Preserve accepted authored origin zero rather than resetting it. |
| `Laboratory/Model/TestOnlySharedWorldPolicy.cs:518-615,710-779`; `RefreshIntervals:407-416` | Central `AdvanceToFailureV1` processes actual elapsed time, work, conditions, due boundaries and calendar intervals. Empty stationary living intervals can advance analytically; combat/traversal/dying states force needed boundaries. Do not directly assign RuleClock. |
| `Laboratory/Model/SharedWorldCombatPolicy.cs:256-293` | Existing encounter entry rejects active rest, creates its first FixedEncounter at the current shared ProcessedSlot, and does not replay starts. It can enter after an actual eight-hour pre-encounter advance without a new epoch. |
| `Runtime/Core/ExpeditionProvisioningRecords.cs:151-182` | Immutable generic RestIntervalRecord identifies actor/site/start/scheduled eight-hour end/completion or interruption and revision. Existing exact-boundary interruption exception is old-Cleric-specific. Global rest arrays are schema/profile guarded, not available by simply populating them in source base61. |
| `Runtime/Core/WorkLedger.cs:140,183` | Actual worker occupancy reservation and cancellation preserve elapsed occupancy while releasing future claims. Use this real ledger for the rest interval; no fabricated work receipt. |
| `Runtime/Core/WorldActivityRecord.cs:447-466` | Existing RestOccupancy exclusions stop rest being counted as strenuous labor. New source-rest occupancy needs its own narrowly selected recognition. |
| `Laboratory/Model/SharedRestDebt.cs:14-83,109-138,182-251,268-305` | Explicit finite site facts, safe/qualifying distinctions, prospective Rest Watch assignment, no overlap, full duration, interruption, missed-rest and debt ordering. The selected profile requires legacy daily provisioning and schemas; it cannot be enabled wholesale for this roster. |
| `Laboratory/Model/SharedDailyProvisioning.cs:27-42,305-344` | Canonical 24-hour settlement, 2 lb food/8 pints water per ordinary recipient/day, actual lot/consumption provenance. Its selected fixture permits only the two legacy identities, not this party. Rations existing in inventory do not enroll a recipient. |
| `Laboratory/Model/SharedStrainRecovery.cs:168-249` | Actual rest-debt, provisioning-block, secure-site and last-beneficial-rest gates, with once-per-24-hour beneficial-rest timing. Do not award its unrelated Strain recovery or old class refills. |
| `Laboratory/Model/SharedExpeditionPressure.cs:14-97`; `Runtime/Core/ExpeditionPressureRecords.cs:16-34` | Pressure requires admitted route/site/exposure/cohort facts. Old one-member/two-member cohort fixtures cannot truthfully stand in for this four-PC camp. |
| `Laboratory/Model/SharedClericLongRest.cs:48-75,126-147,174-235` | Useful ordering pattern: actual worker occupancy, invalidations before completion, completion tied to shared rest settlement, then benefits. Its actor, earned class, site, historical closure and refill predicates are fixed old-Cleric authority; do not call its factory or create its records for Thief. |

## Minimal proposed pre-encounter state and chronology

Use a separately selected successor profile/envelope, preserving accepted117-124 factories and bytes. Retain the same ten ActorState/character/life/equipment identities. Add one immutable authored preparation-context fact and real rest history, rather than another character simulation or an artificial encounter.

The context must identify an actual secured preparation site and a bounded pre-encounter phase. It must explicitly declare local presence: the four party actors belong to the preparation site, while the six existing creature identities and their encounter positions belong to the not-yet-entered encounter site. Current coordinates must not imply visible hostile creatures share the safe berth. Source geometry, target access, observation/public discovery and command admission must respect that explicit phase/location membership; a bare Safe=true or InventoryCombat=false is insufficient. The later entry is an explicit authored scenario transition, not a claim that travel/stealth/ambush or a safe-route producer has executed. Exact site/location IDs, membership and transition meaning require GPT concurrence.

Proposed record responsibilities (names illustrative, not a frozen API):

1. Preparation context: source/concurrence binding, phase, secured SiteId, actual party presence, encounter-presence boundary, actual referenced kit/vial/supply identities, finite availability declaration, initial debt/beneficial-rest facts. A reference to ordinary supplies is not a numeric reagent lot.
2. Rest attempt: actual initiating command/revision/actor/site, real Start and Due=Start+28800, exact recipes/vials, matching WorkLedger worker-occupancy ID, interruption/completion causal command/revision, eligibility evidence and preparation output identities. Reuse generic immutable RestIntervalRecord where structurally valid, nested in the new envelope if this avoids admitting legacy global rest machinery.
3. Prepared content: one actual dose identity -> recipe -> existing vial -> actual completed rest, quantity one and content mass0.02 lb, with current custody/carried-cap queries. Never add a genesis allocation or silently refill on restore.

Start only in the genuinely secured pre-encounter phase, with actual Thief/kit/vials authority and no overlapping work/travel/mandatory choice. Use the central shared advance to reach completion, with the new rest's next-boundary and invalidation hooks. Completion alone emits the three selected contents, once, after qualifying safety/supplies/debt/cadence and actual interval evidence. An interruption emits no doses. Actual owner/access/phase changes must invalidate or be lawfully rejected; the exact interruption set and same-time ordering need explicit concurrence. Preparation imports no HP/RP/Conviction/HD recovery.

Keep `camp.source-calendar`, origin0 and the fixed ten-actor order. A real 0 -> 28800 second advance reaches ProcessedSlot48000, an actual Paladin slot, with each actor's truthful latest start. Existing `EnterCalendarCombatFailureV1` can create the encounter at slot48000. No reset, fabricated 48000 turn receipts, or free stock at encounter entry is necessary. `SourceCampfireBlessing.cs:155-180` skips idle zero-strain/no-activity intervals, so this fresh pre-encounter rest does not generate4800 casting-End rows. However its nonzero/activity End validator currently requires an actual owner EndRegularTurn receipt (`CampfireBlessingProfile.cs:124-140`): this proposal does not extend to post-combat rest or advancing previously active magical histories without separate work.

## Precise outstanding operational bindings

- **Safety and phase:** exact secured site, actual rest position and supply access, party versus encounter local presence, pressure/exposure facts, and how the authored transition activates encounter presence. Existing live5x5 placement does not prove these facts.
- **Rest qualification:** completion-only output; interruption causes and tied-boundary ordering; prospective Watch selection; first-rest debt and prior-benefit state; once-per24h preparation cadence. Source says long rest, not that every interrupted/complete interval grants stock.
- **Supplies:** actual issued food and water identities are known, but no quantified reagent recipe or actual reagent item exists. Do not rename food/water as poison ingredients, create an anonymous infinite lot, or add a price. Decide whether an explicit finite ordinary-adventuring-supplies availability fact is an acceptable bounded operational input and what depletes it. Keep any missing quantity binding explicit.
- **Provisioning:** the first0->28800 interval crosses no canonical24-hour settlement. Do not invent prorated food/water consumption, manufacture a full-day sufficient plan from one4-pint waterskin, or silently claim daily provisioning is implemented for this party. Determine the exact bounded supplied-rest qualification and whether execution is capped before any unsupported daily endpoint.
- **Repeated preparation:** cap counts existing prepared stock; no automatic disposal, sale, free refill or unspecified uncoated-dose expiry. The first genuine preparation is sufficient for the agreed encounter dependency; any repeat/admission limitation must be explicit rather than invented as a rule.

The smallest safe scope is the first genuinely qualified pre-encounter rest and actual dose lifecycle with strict phase/history/projection/authority validation, retaining unsupported broader rest/provisioning/travel behavior explicitly. Actual next checks must demonstrate whole versus split and restored advancement, interruption/no-output, retry/no-duplicate, occupied worker/custody failures, exact content mass and old-save bytes. These are recommendations, not tests executed by this investigation.
