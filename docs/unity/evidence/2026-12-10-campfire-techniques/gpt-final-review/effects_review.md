# Source127 technique effects and consumer review

Candidate: `f7bba63781b4b03a73b9c08d17e0f0d8b38946d9`. Predecessor: `2dae9a2c42d47363c4643bed1d7818f28ad6bf8a`.

**Component disposition: no confirmed effect-lifecycle or test-design blocker in the inspected scope.** The parent reviewer owns the final bounded verdict and complete packet/Git/report verification. This is not independent acceptance of the whole module.

## Method and controlling source

I read the exact new source diff, the inherited effect/attack consumers used by this new profile, the three new test files relevant to damage, lifecycle and component controls, and the actual authority text. No supplied script, compiler, DLL, native test, save decoder/replay or Unity process was executed. Test PASS claims remain retained evidence inspected by the parent; this report evaluates the source and assertion design, not fresh execution.

The controlling `authority/operational/SOLDIER_TACTICAL_TECHNIQUE_RULE_DECISIONS.md` explicitly settles independent Recharge2, miss payment, Warning's weapon-die-only hit and next-attack disadvantage, Covering's -2 against an ally other than the applying Soldier, replacement without stacking, hit effects even at zero damage/zero HP/death, attack-time capture/consumption including misses/cancellation, and exact future markers. The selected Soldier card text supplies Covering's next-owner-Start and Warning's next-target-End endpoint. The later `SOLDIER_SNIPER_SHOT_RULE_DECISIONS.md:105–115` adds the actual physical ammunition modifier once to both procedures while retaining Warning's no-DEX restriction. It does not grant Warning Aggressive damage, Sniper concealment damage or a d8 Overwatch die.

Paths below are relative to `source/com.decennium.foundation/`; line anchors are current extracted source coordinates.

## Effect and damage findings

| Obligation | Source inspection |
| --- | --- |
| Covering qualifying victim | `Laboratory/Model/SoldierTacticalFeatures.cs:25–32` selects only an active effect whose affected actor is the attacker, whose attack victim is an actual ally of the recorded Soldier, and whose victim differs from that Soldier. Attacking the Soldier or another nonqualifying victim does not select/consume it. The numeric penalty is exactly2, not2 per record. |
| Warning next attack | The same method selects all active Warning records on the attacker regardless of attack victim. Their disadvantage is a single boolean and all selected record IDs are retained for consumption. Existing advantage/disadvantage cancellation remains in the ordinary attack rules. |
| Actual capture and consumption | `SoldierTacticalFeatures.cs:57–70` captures selected IDs, marks them Consumed using the actual attack revision/ID and appends the corresponding audit. `SharedWorldRangedCombat.cs:909` calls this in execution immediately before resolving the actual attack; melee/Heavy Blow uses `TestOnlyClubAttackPolicy.cs:403–408,459`, and Overwatch uses `SharedOverwatchExecution.cs:167–185,233`. Querying effects is separate and nonmutating. The real missed/declined paths are covered by new test assertions. |
| Hit application, replacement and life ordering | `SharedWorldRangedCombat.cs:945–955` first applies resolved life and appends the actual ranged attack, then applies the hit effect without an additional positive-damage/alive check. `SoldierTacticalFeatures.cs:75–90` replaces all prior active Covering records for that target, regardless of earlier source, and preserves replacement identity; Warning records remain independent. The new source profile reuses this existing accepted procedure rather than inventing a second damage hit or life event. |
| Expiry | `SoldierTacticalFeatures.cs:37–43,85–87` uses the strictly future applicable regular Start: Covering expires at its source's Start, Warning at the target's End for that future slot. `:101–110,131–139` resolves those exact markers. A currently running target turn is not incorrectly treated as the next future turn. |
| Recharge | `SoldierTacticalFeatures.cs:93–98` starts only the elected card's counter; `SharedWorldRangedCombat.cs:955` does so on legal hit or miss. `SharedCharacterAdvancement.cs:222–244` advances the actual feature runtime by elapsed owner Starts. In the new genuine test, one card can be used while the other still has1 remaining, and the two counters expire separately. |
| Correct d10 and flat components | `SharedWorldRangedCombat.cs:911–941` uses d10 for these techniques, two dice on critical through the accepted shot resolver. Warning explicitly sets DEX/Aggressive damage to0; Covering uses actual DEX and lawful Aggressive. The physical projectile modifier is applied once, and concealment is set only for Sniper. These facts are retained separately in `RangedDamageAmendment`, not inferred later. |
| Actual Wound identity | `SharedWorldRangedCombat.cs:930–938` passes the real ranged attack ID to source melee-profile Aura/life resolution, with `melee:false` and OrdinaryOutcome. No elective melee KO prompt is invented. The new terminal technique test checks this actual cause against the resulting Wound/Aura record. |

This increment minimally changes source grant admission and profile routing; the reviewed lifecycle procedures are the already accepted shared implementation. Their reuse is legitimate only with the new actual source subjects and exact current records, which the added tests inspect. I do not generalize this review to arbitrary classes, weapons, factions, or unavailable enemy ranged abilities.

## Genuine new test routes

`Tests/EditMode/CampfireTechniquesCases.cs:11–47` builds through the real initial preparation, clock advance, shield doff/drop and later paid reload. Every route command is queried/assessed before actual submission and compares canonical bytes unchanged; technique cost assertions name the actual next loaded lot. The selected RNG seed is an explicit initial input, with later state and outcomes earned through commands; there is no mid-history seed/state edit.

`CampfireTechniquesCases.cs:53–75` checks each technique at natural1/18/20, one Action and one loaded projectile, separate counters, retained Bonus Action, d10/2d10, DEX3 versus0, Aggressive2 versus0, Standard2 once, no Sniper concealment, no damage/effect on miss, and duplicate stability. The expected Covering flat7 and Warning flat2 follow the accepted selected Aggressive/Standard source facts.

`CampfireTechniquesCases.cs:77–99` restores a genuine active Covering/recharge checkpoint, verifies expiry at the next Soldier Start and counter2→1, proves Covering refusal while Warning remains available, preserves Warning through target Start, expires it at target End, and checks separate subsequent recharge values. This is real current-profile time advancement, not the detached skipped-Start calculation.

`CampfireTechniquesContinuationCases.cs:45–102` earns Covering on one Deep Dwarf, then shows a real Heavy Blow against the Soldier at its normal modifier5 without consumption. A real Cleric departure captures that enemy's OA; declining preserves rider and Reaction. A later legal departure produces an accepted natural-one miss at modifier3, consumes the rider, and binds its actual attack ID/audit. Warning then hits a different real enemy. The Thief genuinely drops Prone and the enemy makes an adjacent melee attack: both raw advantage and Warning disadvantage are present, they cancel to one natural-one die, and the missed attack consumes Warning. The final route retains three loaded/25 reserve bolts and both counters at0. Its five-mode helper restores the actual pending OA with active effect/recharge and tests retries/restoration without claiming five independent campaign scenarios.

`CampfireTechniquesContinuationCases.cs:104–132` explicitly preserves the live Overwatch ally-attack guard: rejected hostile attack leaves Covering active, an actual movement occurrence and lawful Overwatch decline forfeit that interval, and the subsequent permitted attack consumes Covering. A separate earned four-Sniper-plus-Covering route reaches zero HP with an actual ranged Wound/Aura cause, applies the hit effect at zero HP, spends its fifth loaded bolt, and strictly restores. This is a zero-HP witness, not proof of every death/defense outcome.

## Component controls and carried limits

`CampfireTechniquesMechanicalCases.cs:14–65` is honest about its limits:

- A detached change to an existing creature's piercing immunity runs the actual legal native attack resolver and proves positive raw damage reduced to0 still applies Covering, pays the bolt/Action and leaves HP unchanged. It is not a valid changed-defense campaign save.
- The single Soldier cannot earn overlapping replacement/combined effects before the actual Action/recharge/expiry endpoints. Existing internal component calls therefore stage successive Covering and two Warning applications. The assertions prove exact replacement, one -2 penalty, no Covering on the applying Soldier, and one eligible attack checkpoint consuming both Warning sources plus Covering. They do not supply actual hit receipts or supported history for those arrangements.
- The skipped-Start check calls the existing runtime arithmetic with two elapsed Starts on a copy. It is not a genuine outside-combat clock producer, incapacitated-campaign witness or new rest grant.

The current enemies have no ranged/Overwatch grants, so their downstream ranged/OW consumers cannot be freshly exercised as source127 enemy campaigns. Their shared source linkage and older compatible evidence remain distinct from the genuine Heavy Blow/OA consumer paths. Differentiated inventory-owner authority is outside this component's assignment and is separately reviewed by the parent/runtime reviewer.

No additional mechanics or unearned histories are needed to accept these bounded effect claims. Ally-attack/reveal Overwatch, Staggered displacement, full Commander/action bar, approach/awareness/initiative, full fight and Unity remain open. The component controls do not close those gaps.
