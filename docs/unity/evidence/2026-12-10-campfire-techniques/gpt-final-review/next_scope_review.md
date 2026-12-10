# Source127 following native dependency recommendation

Candidate inspected: `f7bba63781b4b03a73b9c08d17e0f0d8b38946d9`.

This is a source-only recommendation to the coordinating reviewer. It does not independently accept source127 or begin successor work. After actual acceptance, concurrence and verified publication of source127, the smallest coherent next selected-mechanics boundary is **the actual Soldier's Tactical Reposition**, using the existing native activation and step pipeline.

## Why this boundary

`CampfireSourceRosterContent.cs:80–84` records `soldier.base.tactical-reposition` as the actual level2 selection. The same immutable build selects Tactical Assessment and Suppression Fire at level3, but those are separate procedures. `CampfireSourceScenario.cs:106–122` currently admits ordinary tactical movement, Command Step, source Overwatch and the paired techniques; it does not admit `ActivateTacticalReposition` or `TacticalRepositionStep`. A declaration and an inherited handler are not evidence that this real Soldier can use the selected ability.

Tactical Reposition is the narrowest next completion because its source and existing procedure are already explicit, and it reuses the actual shared movement, Bonus Action, recharge, physical carrying and response machinery. It need not be bundled with all remaining Commander buttons or delayed for a new general enemy/observer system.

## Recovered source and already-adopted procedure

- Pinned `authority/09/.../classes/soldier.md:201–209`: Bonus Action, self, Recharge2; move up to half Speed without opportunity attacks, open route, no teleport, escaping restraints or attacks.
- `authority/04/.../CLASS_PLAYTEST_RULES.md:7`: one tile is5ft and fractions round down unless specified. This resolves the existing burdened Soldier's15ft walking Speed to a **7ft** Reposition allowance, not7.5 or10; one ordinary-cost5ft step fits and a second does not. No new rounding ruling is needed.
- The accepted `docs/unity/CHARACTER_ADVANCEMENT_RULE_DECISIONS.md` is already present in the candidate Git tree, exact blob `3a8cdfcf83072f02a9b08fa457d354e42f4ac12b`, SHA256 `6a53f8cfb9ac6e197c38b4b73c082f36bfbc8f4791893e8ca0abd97b8f3d41e9` (4,969 bytes). Its “Prototype policies adopted for this slice” explicitly fixes own regular tactical turn, paid Bonus Action plus Recharge2, a separate half-current-walking-Speed route budget, terrain costs against that budget, ordinary movement unchanged, no OA, **Press still possible**, per-step route revalidation, and unused budget ending at turn/combat end. Those accepted movement semantics should be reused; the earlier fixed advancement fixture does not supply this Campfire actor's grant/history.
- `SharedCharacterAdvancement.cs:368–405` contains existing pure eligibility, native activation and separate budget handling. Activation currently calls `runtime.Activate(..., speed/2)`; the class rounding rule agrees with that integer operation for the admitted nonnegative speed.
- `CharacterAdvancementRecords.cs:68–89` contains the independent Recharge2/turn/budget state and owner-Start refresh; activating/spending Reposition preserves Warning/Covering/Assessment/Suppression counters.
- `TacticalMovementPolicy.cs:52–85,143–169,177–194,298` contains shared route/occupancy/condition checks, its no-OA classification, budget cost and actual completed movement. The ability's OA exemption is not an exemption from Press, physical blockers, conditions or every other event window.

## Concrete next scope and acceptance

1. **Real source owner.** Admit only the actual Soldier's chronological `SourceBuildSelection`, genuine current actor/turn and current control. Do not manufacture the old Soldier1→2 milestone, fixture entitlement or another character build. Use a distinct successor profile with source127 and older bytes/factories preserved.
2. **Activation and costs.** A successful own-turn activation spends the actual shared Bonus Action once and starts only its Recharge2; no Action, Reaction, RP, ammunition, free hand, weapon draw or spell component is invented. Rejected requests pay nothing. Exact retries must not grant another allowance or restart recharge. Check competition with the already-real Overwatch designation/Sniper Bonus Action and maintain independent Warning/Covering recharges.
3. **Actual route and allowance.** Use the actual load/Speed at activation and the established rounded-half budget, not an assumed30ft character. Qualify the burdened15→7 case, one5ft step, remaining2 and second-step refusal. An additional unburdened route may be used only if actual supported handling lawfully changes carried load; do not edit inventory or Speed to create it. Charge only completed steps against the special budget, preserve ordinary movement and actual traveled distance, and maintain actual equipment/position/observation and movement-sensitive class state.
4. **No-OA without universal immunity.** Earn a genuine ordinary departure that would otherwise offer an enemy OA, then demonstrate Reposition completes without creating/spending that OA. Retain route revalidation, blocked/occupied/corner/refusal behavior and actual condition/body restrictions. Preserve Press and post-step event processing. If a genuine source-permitted Press follow can be produced with current subjects, qualify its pending restore and continuation; otherwise explicitly retain that positive-producer gap and the actual earlier-profile evidence instead of inventing an enemy Press grant. Current enemies also have no ranged/Overwatch entitlement; do not manufacture one to claim a source127/128 hostile OW producer.
5. **Lifetime and recharge.** Demonstrate actual owner Starts reduce2→1→0, unused budget ends at own End, and saved/restored state neither restores spent budget nor accelerates recharge. No encounter exit/reset is enabled just to test this ability; the current unavailable closure remains. Keep any skipped-Start arithmetic or unreachable condition combination labeled as component evidence.
6. **Owning reads and persistence.** Pure query/discovery/assessment must expose exact actual costs/remaining allowance without resolver/RNG attempts. Test current authority before matching retries, stale/conflicting commands, atomic refusals, meaningful malformed activation/move/recharge histories and actual active-budget/pending-continuation checkpoints. Run five complete matching modes on a genuine preparation/activation/movement/recharge/continued-play route, affected movement/Press/OA/Bonus Action/Overwatch/technique/class-state checks and applicable older codec saves. No automatic full1813/TAC-10/INT-05 restart follows.

No new procedure decision is required for the basic Reposition activation/rounded budget/no-OA/Press boundary recovered above. A concrete source/API mismatch found while binding the actual host should be brought back narrowly rather than silently changing the procedure.

## Remaining selected ledger and concrete future seams

This recommendation does not mark other selected features complete or reduce scope:

- **Tactical Assessment** remains selected and unadmitted. Soldier source331–339 gives Bonus Action, visible enemy≤60ft, Recharge3, current armor category/cover and one ally's next+1 attack. Its old `SharedWorldRangedCombat.cs:562–595` still derives category/cover from fixed fixture geometry. The actual Deep Dwarf's AC13 must not be relabeled as plate/armor; source equipment and independent public category/cover authority must control that later adapter. Preserve its already-accepted expiry/selection semantics where recovered; do not invent hidden stats.
- **Suppression Fire** remains selected and unadmitted. Source363–371 is Action/three ammunition, up to three perceived enemies, DEX saves, S d6 piercing and failed-save slow, with no attack roll/on-hit procs. The later ammunition amendment at `authority/43/.../SOLDIER_SNIPER_SHOT_RULE_DECISIONS.md:115` explicitly excludes pretending a multi-bolt save/zone procedure is several individual projectile hits. Its exact projectile/effect binding must be settled before enabling that lane; do not add three tip bonuses or infer the individual-hit amendment covers it.
- **Steady Aim** is selected; the card at137–145 ignores half-cover AC only. The exposed calibration has no earned cover producer, so current absence of a half-cover witness must stay explicit. No walls/allies/full-cover exception is invented.
- **Overwatch** ally-attack/reveal producers and exact occurrence checkpoints, Staggered displacement and other retained limits remain prerequisites before complete Overwatch/full-fight qualification.
- The fixed other three builds still require their remaining selected actives/spells and relevant ancestry/scouting capabilities. Native approach/awareness/initiative/Prepared Ground, outcomes/withdrawal/history bounds and full fight remain after the required selected mechanics. Models/camera/UI, observed standalone Unity and later co-op are not authorized by this source recommendation.

## Review and execution limits

I read the current roster/whitelist, named source cards, class rounding rule, exact existing advancement decision and relevant native implementations. I did not compile, run tests/DLLs, execute supplied scripts, decode/replay saves, edit runtime or run Unity. This report is an informed next-scope proposal, not fresh gameplay qualification or an independent source127 verdict.

Freshly hashed inspected inputs:

| Input | SHA256 |
| --- | --- |
| Soldier source Markdown | `d9790b1d7a60afd9aca16dad0408b73e7e053a7f40492a73b5c314ef0d1fa91d` |
| CLASS_PLAYTEST_RULES.md | `adb2f4752b45dc70ce792a675bb30dda362aab5056588061bcde3ba31c4c8a81` |
| CampfireSourceRosterContent.cs | `d530d07ed0f132ec7f9fc38637990b765329cff40af67706196fbd63e08a6b52` |
| CampfireSourceScenario.cs | `0da4c3bc4c1ed3b0b05e04041b8e94d90436324df1d7dbbfdcc914f89f6c4438` |
| SharedCharacterAdvancement.cs | `e5b2125b6b4babebd3173185653b5419e95241ee5197c0b71067fc658b7928df` |
| TacticalMovementPolicy.cs | `c6e62e590f9c2c3be3cc88b94ea0355ff6a7e66c190c2ffe787786e37941845f` |
