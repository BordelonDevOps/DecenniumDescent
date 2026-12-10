# Review candidate only: source-built Tactical Assessment

Recommend **Tactical Assessment alone after actual source128 acceptance, normal publication and remote confirmation**. This is a proposed dependency for GPT review, not implementation authorization or an acceptance claim. Source128 is still under qualification when this note is written. Suppression Fire remains a separate later procedure with concrete unresolved bindings.

## Authority and exact scope

- `CampfireSourceRosterContent.cs:79–84` already records Soldier4/Commander, with level3 `soldier.arch.tactical-assessment` and `soldier.arch.suppression-fire` as genuine selections. No replacement build, milestone or equipment grant is needed.
- Pinned `DescentReviewChanges/ReviewBible/data/public/class_playtests/soldier.json`, revision `46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4`, `/cards/16`: Bonus Action, one visible enemy within60ft, Recharge3; learn current armor category and whether it has cover; choose one ally whose next attack against that enemy gains+1. No hidden statistics or invented vulnerability.
- `docs/unity/SOLDIER_LEVEL3_RULE_DECISIONS.md`, “Tactical Assessment,” already fixes **paid activation only** disclosure, shared Bonus Action, each owner-Start recharge, capture/consumption on the chosen ally's first actual attack (hit or miss, including admitted reactions), and expiry at the applying Soldier's next regular-turn End. Preserve the established distinct-ally convention; do not transfer the old advancement fixture's actor/history.
- The source127 review's `NEXT_NATIVE_SCOPE.md` already carries this dependency and its actual armor/cover requirement. Source128's following-scope section identifies the same seam. The proposed increment completes neither the Commander nor the encounter.

## Smallest native adaptation

Reuse `CommandKind.TacticalAssessment` and the existing `CombatRequest` convention: target is the enemy; `Combat.WeaponId` carries the selected ally ID, not a weapon purchase or hand requirement. Add an explicitly versioned successor factory over accepted128 only after approval.

`SharedWorldRangedCombat.cs:569–603` owns pure admission but currently requires `rangedCombat`, fixed shooter/target IDs, old SelectedCard provenance and fixture cover. Replace only the new source profile branch with exact level3 SourceBuildSelection/ValidGrant, actual current visibility/range/alliance, and authoritative current armor/cover. The existing native resolver at728–738 pays the shared Bonus Action, sets independent Recharge3 and appends `TacticalAssessmentRecord` with exact expiry. Existing `SoldierTacticalFeatures.ForAttack`, `CaptureAndConsumeFailureV1` and `ExpireEndMarkers` already deliver the nonstacking+1, attempted-roll consumption and expiry across native attack paths. Existing Core record, runtime counter, tactical audit and codec are reusable; add source-specific paid-history validation rather than a second effect ledger.

Source factory/whitelist/discovery and pure query must expose BA1 only. Keep the paid result's armor/cover behind current authorized access; command assessment and discovery must not return those facts before payment. Preserve live Overwatch guards and current-authority-before-retry behavior.

## Concrete limitations and narrow choices

The six actual Deep Dwarves have printed AC13, but their bestiary stat block does **not** identify an armor type. Do not infer plate, leather or natural armor from13. Their accepted exact physical allocations contain weapons and no worn armor; an `unarmored` observation can describe that actual current equipment state if GPT agrees this is the intended category binding, while printed AC remains unchanged. Unknown/unbound equipment categories must remain explicit, not guessed. `TacticalAssessmentRecord` currently accepts only `unarmored`/`heavy`; no new general armor taxonomy is needed for this exact roster.

The exposed calibration supplies no genuine positive-cover producer. Current source ranged queries explicitly use `CombatCover.None`; retain that authored geometry authority and distinguish it from general visibility. A positive-cover category, concealment-changing observation, or unsupported armor case is mechanical/source-only unless an actual producer is admitted. The paid observation/result read contract needs explicit protected-field treatment; existing diagnostic Snapshot access is not player observation permission.

Suppression Fire `/cards/18` requires its own source/API checkpoint: the accepted old fixture has one fixed3x3 footprint and one target, not source-selected multi-target placement. The later `SOLDIER_SNIPER_SHOT_RULE_DECISIONS.md:115` expressly does not bind three-bolt save/zone spending to three individual ammunition hits. Resolve area placement/perception/cover/multiple-target ordering and ammunition-effect semantics before enabling it; no assumed three-times Standard bonus. Its level4 scaling would be4d6 only under the already printed S-d6 rule, not the old fixture's3d6.

## Proposed acceptance

1. Real Soldier selects at least two actual enemy/ally pairs over genuine turns; no ammunition/Action/Reaction spent by assessment. Shared BA competition and separate Recharge3 run3→2→1→0.
2. Paid facts match actual equipment and cover. Unpaid pure reads disclose no category/cover, draw no RNG, invoke no resolver and mutate no state.
3. Actual chosen ally consumes+1 on hit or miss against the exact enemy; wrong ally/enemy and rejected/declined attacks preserve it. Qualify normal melee and a reachable reaction; retain unavailable ranged-ally/overlap cases honestly.
4. Exact next-owner-End expiry, active-effect/recharge saves, current authority before retries, conflicts/stale requests and atomic refusals; malformed paid-result/consumer/recharge history rejection through structural validation and canonical replay.
5. Five complete equal execution modes plus focused affected tactical/BonusAction/reaction/Overwatch/class-state compatibility and older codec equality. No broad1813/TAC10/INT05 restart, next-card implementation or Unity work.

Read-only preparation only: no runtime edits, compiler or tests executed for this recommendation.
