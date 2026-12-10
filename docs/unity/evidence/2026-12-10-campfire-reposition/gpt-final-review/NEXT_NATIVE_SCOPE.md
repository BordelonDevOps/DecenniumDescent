# Immediate next native scope — selected Tactical Assessment

**Disposition: approved bounded source/API successor, after source128 concurrence, normal publication and independent Engine-SHA report.**

Accepted source128 candidate: `27eac950b43d93c7982ba21b9ba5a9969cd31a59`. This is the coordinating reviewer's adopted scope, not runtime acceptance of unimplemented Tactical Assessment. Implement Tactical Assessment alone; preserve128 and older profiles/saves. The recovered rules and new-host physical/disclosure bindings below are expressly concurred with. No additional planning gate is needed for these settled bindings; bring back only a concrete unresolved source/API conflict.

## Recovered authority

- The immutable source build selects `soldier.arch.tactical-assessment` at Soldier3: `CampfireSourceRosterContent.cs:79–84`. Preserve that actual source selection; no old advancement fixture, milestone or equipment grant is needed.
- Pinned Soldier Markdown331–339 and JSON `/cards/16` give Bonus Action, one visible enemy within60ft, Recharge3, current armor category/cover and one ally's next+1 attack. There is no weapon, ammunition, free-hand, Action, Reaction, RP or invented verbal component cost.
- Existing adopted `docs/unity/SOLDIER_LEVEL3_RULE_DECISIONS.md:36–41` explicitly requires paid-only armor/cover disclosure, actual shared Bonus Action, owner-Start Recharge3, first actual qualifying attack including reactions, and expiry through the applying Soldier's next regular-turn End. The exact candidate Git document is retained at `reference/SOLDIER_LEVEL3_RULE_DECISIONS.md`, SHA256 `c1b8cf2b4fb6f2bcd8014e22edec2d4e83b71c0cc9216aa59c51874ac6f8b3e3` (10,987bytes).
- Existing native convention requires a **distinct ally**, not self: `SharedWorldRangedCombat.cs:588–589` selects the real tactical relationship and `TacticalAssessmentRecord` rejects equal source/ally/enemy identities. Preserve it; do not import a different class's self-as-ally behavior.
- Existing `SoldierTacticalFeatures.cs:24–32,57–70,101–119` supplies nonstacking+1, exact ally/enemy selection, actual-attack consumption and next-owner-End expiry. The record is a retained paid observation plus a consumable attack benefit, not a continuously refreshed view.

## Narrow physical category and geometry disposition

**Concur with `unarmored` for these actual six source-built Deep Dwarves only when the full current authoritative equipment state confirms no worn armor.** The accepted exact allocations at `CampfireSourceRosterContent.cs:190–201` give each a two-handed warhammer and ordinary worn clothes, not body armor. Clothes do not become armor. This is an observation of the encounter's actual physical equipment, not an explanation or recalculation of their printed AC13 and not a species-wide claim. Printed AC remains13; no natural armor, DEX formula, vulnerability or Plate is inferred.

Use current real placement/custody and applicable authoritative worn-body/equipment records. Do not equate an empty *public projection* or absent category mapping with authoritative absence. If actual armor exists but its category is not bound, return explicit unavailable/protected status before payment; do not report `unarmored`, silently map to `heavy` or create a new taxonomy. The existing `unarmored`/`heavy` record representation suffices for the admitted six current enemies. Shield status is not a substitute for body armor category or an excuse to publish more equipment details.

**Concur with `HasCover=false` in this expressly exposed calibration, from the actual assessing Soldier's position at activation.** The source host already passes `CombatCover.None` for its real ranged subjects (`SharedWorldRangedCombat.cs:868`). Bind the observation to that selected no-cover domain and actual range/sight, rather than copying a legacy fixture's `TargetCover`, using general visibility as proof of no cover, or importing bestiary habitat prose. Blocked ground at(2,1) alone is not an authored cover wall. Do not claim a positive-cover producer or earned camp awareness. A later host without sufficient cover authority must remain unbound until its own source geometry is implemented.

## Paid information and read authority

The accepted paid-only rule is substantive. Query, description, discovery and native assessment may report ordinary legal candidates, Bonus Action cost and authorized own recharge/eligibility; they must not export the target's armor category/cover through facts, diagnostic wording, option IDs/order or an unpaid callback. Where unsupported hidden category state prevents admission, keep the cause protected. Existing independently public observations keep their existing authority; this ability does not broaden them.

On successful commitment, retain the actual armor/cover result in the paid assessment record, bound to the command, source actor, enemy, chosen ally, committed revision and activation position/context. A bounded owning result/read adapter may return those two paid observations to the currently authorized observer/controller of the assessing Soldier, using the existing owning-read/current-grant pattern. Exact-receipt access must be checked against current authority before recognition/disclosure. A trusted command grant or raw diagnostic `Snapshot` is not itself a player observation right. Selecting an ally grants the attack benefit; it does not grant every observer a read of the Soldier's learned facts or the enemy's private inventory.

Retries and authorized historical reads return the **recorded observation at its paid revision**, not freshly inspected armor or cover presented as current. The modifier's consumption/expiry does not authorize refreshing the informational result. Do not require a second payment merely to read an authorized retained result, and do not rerun target visibility/native eligibility on exact retry. Current authority/read revision and original receipt revision remain separate. No extra enemy inventory-control claim is required merely to learn the two facts through this legally paid ability; no equipment is handled.

A record existing only in an unrestricted diagnostic snapshot is insufficient evidence of the paid player-facing read boundary. Qualify the actual protected result/read surface used by the source host, without adding a broad new observation system or a second authoritative ledger.

## Concrete successor scope and acceptance

1. Use a distinct source successor with exact Soldier3 `SourceBuildSelection`/`ValidGrant`, admitted `TacticalAssessment`, actual current regular turn and existing native permission/pending/condition checks. Preserve source128 and older factories/layouts. Reuse the existing `Combat.WeaponId` convention solely as the selected distinct ally ID; it is not a weapon handling requirement.
2. Spend shared Bonus Action1 and start independent Recharge3 on commitment. No Action/Reaction/RP/ammunition payment, free hand, projectile or extra actor turn is added. Genuine conflicts with Reposition/Overwatch/Sniper Bonus Action and independent technique counters must remain correct. Exact retries neither repay nor refresh.
3. Execute at least two genuine enemy/ally pairs across actual turns. The chosen ally's first actual attack on the exact enemy receives+1, including hit/miss and a reachable lawful OA/reaction. Wrong ally, wrong target, rejected request, query and decline preserve the record; attempted-roll capture consumes it. Preserve existing nonstacking capture. Actual allies retain their own custody/payment/authority and all their other hit/condition/Smite/poison procedures. Do not invent a ranged ally or extra Action to manufacture a consumer.
4. Demonstrate actual owner Starts3→2→1→0, exact next-owner-End benefit expiry (not the enemy's Start/End), active record/recharge restoration and continuing play. In a pending attack, the retained real attack identity remains the consumer; no reroll or duplicate consumption on continuation/retry.
5. Test paid-only facts, current authority before receipt reads/retries, unauthorized/stale/conflicting requests, pure reads with zero prohibited calls, atomic refusal, and malformed paid-result/ally/enemy/expiry/consumer/recharge histories. Exact armor/cover at the historical observation must be validated through the actual canonical policy replay, not current equipment substituted for historical equipment.
6. Run five complete matching modes on a genuine paid-observation/ally-consumer/recharge/continuation route, affected Bonus Action/tactical-effect/OA/Overwatch/class-state checks and applicable older saves. Positive cover, unsupported armor categories and multi-assessment overlap remain explicitly mechanical/source-only if no lawful current producer exists. No automatic full1813/TAC10/INT05 restart.

## One concrete future-source correction: Suppression scaling

`retained/NEXT_DEPENDENCY_CANDIDATE.md` says the current level4 character would deal4d6 under the printed `S d6` rule. That is **not an unambiguous consequence of the pinned common source**:

- `CLASS_PLAYTEST_RULES.md:7` defines **S=1/2/3/4 at class levels1/5/11/17**. The Soldier card371 says `S d6`.
- The already-adopted older `SOLDIER_LEVEL3_RULE_DECISIONS.md:46` instead says S means **Soldier level**, and51 explicitly binds the old level3 fixture to3d6. The existing handler implements that accepted older procedure.

These are conflicting definitions. Preserve the accepted historical fixture/bytes and record this exact conflict in the future Suppression source/API review; do not silently rewrite old3d6 to1d6, or treat this Tactical Assessment concurrence as approval of a new source-built4d6 lane. Correct the candidate note's assertion to an explicitly unresolved source/accepted-policy reconciliation before Suppression implementation. This is a documentation/scope correction, with no Reposition runtime or qualification change.

Suppression area placement, multi-target perception/cover/order and three-bolt save/zone ammunition effects remain separate too. The individual-hit ammunition amendment explicitly excludes multiplying tip bonuses by ammunition cost. No Suppression runtime is authorized by this Tactical Assessment disposition.


## Handoff boundary

The proposal's Suppression scaling assertion must be qualified as described above in the accepted next-scope/handoff documentation; retain the original note as evidence. No change to source128 runtime, tests or retained qualification is required. Tactical Assessment implementation can proceed after the usual publication/report prerequisite. Suppression is not enabled or accepted by this disposition.

Genuine positive armor/cover, ranged-ally and overlapping-assessment histories must not be fabricated when the actual subjects cannot produce them. Record source-only/component/older-profile evidence separately. Require exact same-build focused/five-mode/affected compatibility and applicable older-byte checks for the new implementation; preserve every earlier acceptance without a default broad restart. Native full-fight qualification still precedes model/camera/UI integration.
