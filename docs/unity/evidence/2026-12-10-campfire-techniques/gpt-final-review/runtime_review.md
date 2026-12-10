# Source127 runtime/source review

Candidate: `f7bba63781b4b03a73b9c08d17e0f0d8b38946d9`. Predecessor: `2dae9a2c42d47363c4643bed1d7818f28ad6bf8a`.

**Component disposition: no confirmed blocker in the inspected source grant, weapon/custody/payment, pure-read and native attack paths.** This is a bounded component review; the parent reviewer owns the overall acceptance and archive/Git/evidence reconciliation.

## Method and limits

I inspected the exact parent-to-candidate runtime diff, relevant unchanged native handlers, new profile and tests, the actual Soldier card/operational authorities, and the later ammunition amendment. I did not compile, execute assemblies/tests or supplied scripts, decode/replay saves, or run Unity. Tests described here are inspected test bodies and retained evidence, not fresh execution. I did not author candidate implementation.

Source paths below are relative to `source/com.decennium.foundation/` and anchors refer to the submitted source, not historical diagnostic origins.

## Source-qualified behavior

- `CampfireTechniquesProfile.cs:22–24` requires the actual Soldier actor, the specific selected card, class Soldier/level1, `SourceBuildSelection`, and `CampfireGenesisProfile.ValidGrant`. It does not promote an automatic grant or import the legacy tactical fixture. `SourceCampfireTechniques.cs:10–23` requires the existing fresh Overwatch successor, fingerprints the pinned references and actual paired scope, and leaves the old factory available. `CampfireSourceScenario.cs:264–269` offers only the selected pair for the actual source Soldier against the six actual enemy identities.
- The controlling accepted `authority/operational/SOLDIER_TACTICAL_TECHNIQUE_RULE_DECISIONS.md` requires separate selected cards, Action/loaded projectile, independent Recharge2, legal-miss payment, source-specific target/expiry/consumption, and zero-damage/death hit riders. The later `SOLDIER_SNIPER_SHOT_RULE_DECISIONS.md` explicitly adds actual ammunition once to both techniques while retaining Warning's no-DEX expression. The candidate does not silently revert that amendment or change d8 Overwatch/d12 Sniper.
- `SharedWorldRangedCombat.cs:771–876` reuses the existing pure legality path. It checks current actor/turn, pending priority, Action/capability, exact actual crossbow, custody/held-items, available magazine, selected feature/recharge, hostile actual target, stance, history capacity, two hands, physical attack eligibility, source-derived ability/AC, actual range and visibility/line-of-effect, and real projectile/poison capacity. The old authored-lane predicate remains for legacy fixtures; source127 uses the real source actors and coordinates in the explicitly exposed calibration. This does not claim general earned scouting/cover/awareness.
- The new grant branch at `SharedWorldRangedCombat.cs:809–815` is selected-profile-specific. Other profiles retain the old InitialClassSelection check. Normal range and Warning's visible60ft requirement remain distinct (`:838–840`). Covering requires the accepted perceived-target contract. No hidden-target or arbitrary ally attack route is added.
- `CampfireTechniquesProfile.InventoryOwners` (`:25–43`) retains the real Soldier claim, current weapon owner, finite original stock, current first-loaded lot, linked physical items and their parent owners. `SharedToolRepair.cs:42` selects this only for source127's two commands. `Simulation.cs:1592–1595` enforces the claims, and `:1757–1761` performs current preflight before returning a matching receipt. The new shape check (`Simulation.cs:1392`, profile `:45–55`) prevents payload-family pollution and a substituted weapon before native execution.

## Actual payment and damage

`SharedWorldRangedCombat.cs:536–546` quotes exactly one Action and the actual first loaded projectile for either technique. The bonus-action cost remains specific to Sniper. Public query enters Core preflight (`Simulation.cs:1808–1825`) before the policy quote.

`SharedWorldRangedCombat.cs:897–960` uses the original native transaction:

1. Establish a legal real grip, retain firing evidence, and capture/consume applicable attack modifiers at the admitted roll boundary.
2. Resolve the ordinary d10 attack (2d10 on a critical) through `RepeatingCrossbowShotRules.Resolve`. Native assessment instead uses `CheckLegality` (`:869`) and does not roll.
3. Consume exactly one loaded lot entry. On a hit, Covering receives actual DEX, lawful Aggressive and the actual projectile modifier. Warning receives no DEX/Aggressive, but does receive its physical ammunition modifier once. Sniper concealment eligibility is explicitly set only for Sniper (`:874`); neither technique borrows it.
4. Apply the native typed piercing defense/life/Wound sequence, using the actual ranged attack ID for the source profile (`:937`). There is no melee knockout election.
5. Record the actual shot/amendment, apply the hit effect even at zero effective damage, start only the chosen technique's recharge, spend Action and settle existing projectile consequences. Legal misses still pay/start recharge; they do not roll damage or apply hit riders. Candidate rollback remains the ordinary Core atomic transaction if later validation fails.

`SoldierTacticalFeatures.cs:25–32,57–99` remains the existing shared modifier/capture/hit/recharge implementation: qualifying Covering targets differ from the source Soldier and are actual allies; Warning applies to the next actual attack; consumption precedes the roll, including misses/cancellation; hit replacement is not numerical stacking. This review does not turn source inspection of all consumers into genuine enemy ranged/Overwatch execution evidence.

## Overwatch and selected scope are preserved

`SharedWorldRangedCombat.cs:776` keeps the existing unavailable ally-attack-trigger guard before payment. Its inherited `SourceOverwatchAttackTriggerUnavailable` checks the live actual designation, available interval/Reaction, actual hostile attacker and allied victim, real weapon/hands/loaded ammunition/capability/range. The source127 successor remains within the inherited selected Overwatch profile, so admission of these two cards does not disable the guard. The reported genuine decline is a lawful way to remove the live eligible interval before a later attack; it is not a bypass.

Only the two command kinds are admitted in the new source whitelist. The older suppression/assessment and other selected procedures are not accidentally enabled by the query branch. This increment does not complete the Commander or missing Overwatch trigger channels.

## Relevant inspected test boundaries

- `CampfireTechniquesCases.cs:11–21` queries and natively assesses each route command before execution, requires unchanged canonical bytes, and checks exact Action/projectile costs for techniques. The load helper at `:34–48` uses the real initial Watch, entry, shield doff/drop, paid reload, real turns and finite30stock.
- The hit/critical/miss matrix (`:53–75`) uses genuine commands and explicitly checks natural1/18/20, one spent bolt, Action, bonus action retained, independent recharge, d10/2d10, Covering DEX3/Aggressive2/Standard2 and Warning Standard2 only. Exact retries leave bytes unchanged.
- `CampfireTechniquesIntegrityCases.cs:13–43` checks discovery of both kinds against all six actual enemies, pure read bytes, current actor/inventory refusal before and after matching receipts, invalid weapon/ally/payload/conflict, wrong turn/Action, earned empty magazine and genuine custody loss. It tests the actual shared owner claim; independently owned differentiated carriers remain source-inspected only, as disclosed.
- The actual expiry/recharge test (`CampfireTechniquesCases.cs:77–97`) restores active Covering, checks source-next-Start expiry, independent counters, Warning surviving target Start and ending at the exact future target End, and real second-owner-Start readiness.

Same-target replacement, simultaneous Covering/Warning, detached piercing immunity and skipped-Start arithmetic remain component controls rather than one-Soldier earned histories. No different ownership, extra enemy ranged ability, extra Action, free ammunition, general rest or broader awareness producer is inferred from them.

## Remaining limits

No runtime/source blocker was found in this assigned scope. The parent review separately evaluates persistence/history validation and exact report accounting. Preserve movement-only Overwatch, missing ally-attack/reveal occurrence producers, Staggered displacement, other selected mechanics, exposure/calibration limits and full-fight/Unity boundaries. This review alone is not broad whole-engine qualification.
