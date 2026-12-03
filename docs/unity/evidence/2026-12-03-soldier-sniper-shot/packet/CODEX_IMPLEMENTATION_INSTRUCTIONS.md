# Codex task — class-wide Soldier Sniper Shot

Owner direction: implement the approved Sniper Shot class-wide, write it into the Soldier class, push the implementation, and report back to GPT in this existing Part 3 window. This is authorized work, not a request for another planning gate. Retain the original handoff and all intervening corrections as history.

Read `Soldier_Sniper_Shot_Class_Amendment.md` as the exact new rule. Important owner follow-up: **all compatible shots receive the new physical ammunition effects; Bleed ticks 1 damage at each of the next two target starts and refreshes rather than stacks**. The old generic-melee Campfire bootstrap remains technical history, not a substitute for the actual source-built party/bestiary encounter.

## Deliver the actual feature

1. Read current repository/Engine guidance and local work before editing. Last inspected Engine source in this packet is `f94a9b584ff2b29f9ef5f04acda1abbe2abf0167`; content sources are pinned at `46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4`. These are inspection pins, not permission to reset newer work. Record current HEAD, scope and input hashes.
2. Record the owner amendment and your exact concurrence. Build the automatic Soldier-1 grant and chronological/source identity before runtime substitution. It must survive Commander and all Soldier Hero paths without replacing selected cards. Update the operational class Markdown and normalized JSON; preserve original-source JSON/book bytes.
3. Map support to existing shared C# character grants, ranged attack, actual Action/Bonus Action ledgers, magazine/lot inventory, perception, damage/life, condition lifecycle, command/receipt and persistence seams. Implement missing support there. Do not rename a numeric fixture as a real Soldier, make a UI-only ability, or duplicate rules in Unity.
4. Add the deterministic command/typed request, pure assessment, descriptions/discovery, detailed result/history and console support appropriate to the new ability. Keep authorized denial/disclosure separate from hidden state. Technical assessment failure must remain explicit, not silently remove an option or report an ordinary game denial. Do not rewrite frozen INT-05 counts/acceptance as though this new command was always among its original 80 kinds.
5. Implement one Action + one Bonus Action + one actual projectile, a d12 base replacement, actual DEX once, actual ammunition and applicable bonuses, pre-reveal target-relative concealment, exact 15% rounding/type allocation and normal defenses. No free accuracy, free reload, stacked active techniques, new Reaction or bonus projectile.
6. Implement Standard +2, Bleed +3 plus its two refresh-only 1-damage ticks, and Crush +5 only against actual Plate/+0 otherwise as **versioned physical ammunition effects**. Ordinary, Overwatch, Sniper, Covering Fire and individual Warning Shot projectile attacks use them once; preserve their own base dice and other exclusions. Do not infer save/zone-ammunition semantics from ammunition expense alone. Register the new Bleed identity/family and explicit DC 10 Medicine/positive-potential magical-healing endpoints from the amendment. Extend the existing one-d4/one-tick periodic processor for fixed damage, two ticks and strongest-expected-damage selection at each due marker. Preserve old outcomes/RNG. Bring back only a concrete conflict with the stated lifecycle.
7. Preserve the actual five-bolt magazine and Campfire 30-total stock (5 loaded, 25 reserve); no free special-tip allocation. Retain old-profile legacy ammunition/damage and saves without automatic migration. If new persisted fields/content profile are needed, version them explicitly with strict validation and byte/replay checks.
8. Wire the existing Unity presentation to the same command/assessment/result. The class action bar must show Sniper Shot with both costs and real loaded ammunition, ordinary/Overwatch/Sniper damage distinctions, actual legal targeting and truthful unavailable reasons. Previews obey observation rights; no hidden plate, condition, position or probability disclosure. Native unsupported branches remain identified until implemented, never cosmetic success.

## Required focused evidence

Use genuine source-built Soldier gameplay where the feature depends on class construction. Isolated integrity/privacy/math controls may supplement it, labeled as such. Do not substitute a later-class fixture or forged save for a genuine producer.

| Area | Minimum concrete verification |
|---|---|
| Acquisition | Soldier 1 automatic grant; Campfire Soldier 4 retains all chosen cards; data/progression retention through Commander/Hero; non-Soldier denied; no forged feature or advanced-card access |
| Costs | Both allowances available succeeds; either spent/forbidden fails atomically; miss pays both plus one projectile; no conversion to an extra ordinary attack |
| Ammo | Each tip from actual loaded inventory; five-shot magazine; actual reload; reserve/magazine/expended conservation; wrong family/empty/unauthorized item rejected |
| Damage | d12 replaces d10; DEX added once including zero/negative cases; critical 2d12 and only eligible extra dice; flat modifiers once; known exact expected values |
| Concealment | Genuine hidden shooter, visible shooter, only target hidden, cover without concealment, reveal-after-shot, Invisible exception, and canceled advantage with independently true concealment |
| Rounding/types | Exact 23/20 total, boundary values, mixed-type remainder allocation, no duplicated flat DR, resistance/immunity, no delayed-tick scaling; safe numeric failure |
| Bolt effects | Standard +2; Bleed +3 plus two actual future regular starts; refresh before/after first tick including another shooter; no miss application; no extra-turn/save/load/reset tick; arbitration against actual Overwatch d4, loser tick consumption, immunity/suppression/cures, no fixed-tick damage RNG; Crush actual Plate vs chain mail/natural AC/non-Plate |
| Existing attacks | Ordinary d10, Overwatch d8, Warning Shot's no-DEX rule, Covering Fire and actual new ammo; unchanged old-version records; distinct Overwatch d4 Bleed and class riders with native arbitration |
| State/results | Exact retry spends no resources/RNG; stale/conflicting/unauthorized requests mutate nothing; actual result decomposition; truthful historical retention, no reconstructed interval |
| Saves | Before shot, after committed shot, magazine order and pending Bleed tick strict restore/replay; canonical continuation equality; old accepted profile save/replay compatibility |
| Read APIs | Owning read scope, repeated reads unchanged, no prohibited calls, exact current authority and protected diagnostics, deterministic typed/console results |
| Unity | Current-source compile/build; observed native Sniper use and actual ammunition/cost/status display, if delivered as playable; do not describe headless checks as Unity execution |

Run appropriate affected ranged/Overwatch, class-grant, condition, inventory, persistence, authority and package/build checks. A broad rerun must be justified by the changed scope or a failure, not by a routine new approval ritual. Existing INT-05 acceptance is not reopened. Do not claim class-wide runtime completeness merely because one Campfire attack passed; list actual supported profiles and any concrete remaining dependency.

## Evidence, push and report here

Keep failed runs, earlier source versions and corrected results separately bound. Reconcile final source inventory, actual compiler-input hashes, binary identities, named cases, terminal exits and saved-state comparisons. Distinguish static review from execution and isolated probes from genuine gameplay. These authoring-packet arithmetic checks are not engine tests.

When the scoped implementation and required checks are complete, commit and push **Engine** as the owner requested, without merging main. Verify the exact remote branch SHA. Do not commit generated Unity caches, build binaries or large local logs merely to claim delivery; retain their identities and relevant reproducible evidence under existing project practice.

Report back in this same Part 3 window with:

1. Exact commit, parent and remotely verified Engine SHA; changed-file count and tracked cleanliness.
2. Updated class card/data/source-amendment paths and stable ability/ammunition/content IDs.
3. Implemented native seams and applicable profiles, plus actual supported weapon/ammunition families.
4. Final build/test/package outcomes and observed exits, source/binary bindings and failed-run retention.
5. At least one genuine source-built Soldier Sniper result showing Action, Bonus Action, projectile, roll, DEX, tip, additional bonuses, concealment/rounding and final defenses; a second branch for Bleed lifecycle and one for Plate discrimination.
6. Strict-save/replay/retry evidence and unchanged old-version ordinary/Overwatch results.
7. Actual Unity evidence if performed, and any unexecuted branch or implementation limit.

GPT will review the concrete report and flag actual contradictions. A pushed implementation is not automatically a balance verdict, full Campfire-fight acceptance, whole-engine acceptance or production promotion. No co-op, new classes, enemy rebalance, unrelated mechanics or storage/Support work belongs to this task.
