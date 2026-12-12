# Campfire Divine Smite — bounded implementation contract

Date: 2026-12-12. Disposition: SOURCE/API SCOPE CONCURRED; implementation may begin. This is not runtime acceptance.

Accepted publication prerequisite: `e030dec0b7420ecf466b188316df7b035de5aca0`. Preserve accepted source131 fire and UI behavior. Implement Divine Smite as the next single increment, including its usable Unity action. Thief Feint follows after bounded acceptance. Source129 and source130 stay parked; neither is a dependency of this work.

## 1. Source identity and already-owned grant

Canonical pin: `46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4`.

- [Cleric card](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/classes/cleric.md#L276): `cleric.base.divine-smite`, selected Base card, minimum Cleric1; lines278–284. Normalized `data/public/class_playtests/cleric.json`, `/cards/11`, agrees.
- [Cleric engine](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/classes/cleric.md#L20): Wisdom technique attack, S/M, separate Conviction, costs and vent, lines20–28; capacity clarification42 and Conviction Pool88–100.
- [Shared class rules](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/CLASS_PLAYTEST_RULES.md#L7): attack/critical/payment7–11, targeting23, defenses33, technique/spell distinction47 and magical activity49.
- [Core resolution](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/CORE_RESOLUTION_PLAYTEST.md#L25): attack25–27, one damage event35–48 and zero-HP/condition consequences52 onward.
- [Combat action rules](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/COMBAT_ACTION_PLAYTEST.md#L117): stance categories119/122; grid164; perception/cover168 and close-hostile ranged predicate170. This file's bytes also match accepted publication e030dec0b.
- [Class resource reference](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/playtest/CLASS_RESOURCE_REFERENCE.md#L51): Conviction persistence, beneficial-rest recovery and vent51–55.

At accepted e030dec0b, `CampfireSourceRosterContent.cs:74` already selects this card at Cleric1; line77 establishes the actual level4 WIS18. Initial allocations246/249 bind current Conviction5 and this capability. This increment implements that owned selection; it does not grant Divine Smite to every Cleric or alter the build.

## 2. Exact action contract

| Property | Binding |
|---|---|
| Activation | One actual available Action and 1 current, actor-owned Conviction. Ordinary own-turn command in this bounded host; no new Ready/off-turn channel. |
| Frequency | At will while lawful Action and Conviction remain. No recharge, once-round token or new cooldown. |
| Target | One actual enemy, local and legally perceived, at inclusive maximum60ft, with clear line of effect. Total cover blocks. Resolve current relationship, perception, position and defenses natively; public/UI selection supplies none of these rights. No ally/self, ground, object or corpse-target mode is added. Living zero-HP targets retain existing native life/attack legality. |
| Attack | d20 + actual PB + actual WIS modifier against current AC and legal cover. This build's baseline is +6, not a hardcoded class-wide constant. |
| Hit/miss | Meeting AC hits; natural1 misses, natural20 hits critically. Beating AC by10 is not a critical. Normal advantage/disadvantage cancellation and applicable condition critical-on-hit rules remain. |
| Damage | S d8 + M radiant, one event. Here S1/M4 gives1d8+4; critical2d8+4. Flat4 is applied once. No separate saving throw for the attack. |
| Payment | A legal committed miss pays Action and Conviction. Invalid requests pay/draw nothing; technical transaction failure rolls back. Matching retries produce no second payment, roll or occurrence. |
| Components | No printed V/S/F, focus, weapon, ammunition, loading or free-hand requirement. Do not import the mace, crossbow or spell component procedures. Actual general body/action/condition restrictions still apply. |
| Spell/resource behavior | No RP, rank, Overcast, Counterspell channel, automatic Dissonance or Refrain modification. A one-Conviction Smite does not vent and cannot be summed with separate expenditures to qualify a vent. A committed Smite is active magical-class activity for its own turn, including a miss, and prevents that turn's idle cooling without resetting Refrain. |
| Owned modifiers | Radiance's healing-Rite rider does not apply. Judgment/Judging Light/Flame/Sanctified Reprisal are not granted. Aggressive's weapon damage and Focused's spell bonus do not apply. Other genuinely applicable general conditions/defenses retain their source predicates. |

### Explicit narrow completion: ranged, nonweapon technique

Concur with the proposed classification. The card says “Cleric technique attack”; it does not explicitly state ranged. For source132, classify this as a **ranged nonweapon divine technique attack**, not an ordinary spell or Paladin Smite.

Use existing owning perception, line-of-effect, cover, Prone, Dodge, condition and close-hostile attack predicates. The close-hostile disadvantage test is an actual non-Incapacitated hostile within5ft **that can see the Cleric**; the Cleric need not see that hostile. Keep target knowledge, seeing and line of effect distinct. Known identity alone does not bypass the card's perceive-target requirement. Preserve the current exposed arena's actual no-cover/obstruction facts; do not initialize fictional awareness or import parked approach geometry.

The60ft limit is the entire range: no long-range band, weapon proficiency, ammunition requirement, weapon riders or melee knockout offer. Existing adjacent Unconscious/Paralyzed critical-if-hit rules are not erased merely because this attack is ranged. No guessed-target or newly fabricated sensory channel is added.

## 3. Shared resource and native settlement

The Cleric's existing maximum/current genesis Conviction is5: base maximum3 plus the already-selected Conviction Pool2, with the accepted separate authored initial allocation. Do not refill on enabling this module, encounter entry, open, load or restore. The same current pool pays Invocation2 and Smite1.

Source rules allow1 spent Conviction from a genuinely beneficial completed short rest, and full recovery from a genuinely beneficial completed long rest. This module adds neither recovery producer nor Sacred Chant/Sermon generation. The bounded poison-preparation Watch remains its accepted no-unrelated-refill procedure.

Two implementation dependencies are confirmed from accepted source:

1. `Runtime/Core/CampfireInvocationProfile.cs:88,107` assumes only Invocation debits. In the successor only, validate actual Smite and Invocation receipts chronologically against the same resource row, each retained before/after amount and final balance. Reject missing, duplicate, reordered, unowned or inconsistent debits; preserve the older profile's formulas/layout/bytes. Aggregate balance alone is insufficient.
2. `Laboratory/Model/SharedTypedDamage.cs:13` rejects radiant, while its existing radiant exception requires a real Paladin Smite offer. Add a source132-owned radiant settlement entry with an actual Divine Smite attack/event identity. Do not fabricate that offer, a crossbow shot, ordinary spell or weapon history. Reuse compatible pure arithmetic and the owning life/Wound path, including actual defense order, temporary HP, Wound save/Aura/poison save modifiers, zero-HP/death and equipment consequences. Resolve one event, with `melee=false`/ordinary outcome and no elective knockout. Record actual raw/resolved/absorbed/HP amounts separately.

Use the reported-unused wire132, marker0xD6 and `UseDivineSmite` as the distinct opt-in source131 successor, confirming collision freedom against the implementation checkout. Preserve source129/130 reservations. Inherit accepted source131 contact fire, calendar capacity refusal and UI fixes. Preserve old factories and original save semantics; loading a131 save does not silently grant132 behavior or refill resources.

## 4. UI is part of this increment

Provide a persistent owned Divine Smite icon/card with Action,1 Conviction,60ft, base1d8+4 radiant and current availability reason. Selecting it cancels previous aim/navigation. Hover is read-only; enemy click submits one fresh native-admitted command for that target. Off-turn selection does not grant a turn. No automatic movement, payment or target selection is required for this ranged action.

The new retained technique outcome must drive miss, hit, critical, HP/TEMP and radiant feedback. The existing radiant palette alone is insufficient to prove attack result or damage attribution. Preserve orange critical emphasis with radiant caption, neutral handling of unknown information, deduplication, and no damage/cast popups on load/restore or rejected/retried requests. Display real Conviction shared with Invocation; do not show an invented cooldown. No production VFX or new art dependency.

## 5. Bounded completion evidence

- One frozen candidate: compilation, focused native/Unity checks and affected compatibility, with exact source/DLL identities and genuine versus component evidence distinguished.
- Genuine source-built Cleric uses against real roster enemies: paid hit, miss and critical; correct Action/Conviction, RP unchanged, no recharge, lawful conditions and single life/Wound event. Include a genuine zero-HP/Wound continuation retaining the new attack identity. Preserve relevant current-authority-before-retry, conflict/atomic denial and pure read behavior.
- Interleave actual Smite and Invocation in both orders across legal turns and recharge. Prove intermediate/final balances, exact restore, exhaustion and refusal with no extra debit. No extra resources or Actions to make the witness work.
- Five deterministic modes of one connected route: fresh; restored genesis; restored earned intermediate shared-resource state; exact retry each command; restore each command. Compare canonical continued states and current authoritative results. Retain explicit malformed history controls for attack/resource/receipt joins.
- Exercise available genuine target/condition cases; label bounded controls for unavailable60ft/obstruction/defense cases. The small arena need not be replaced merely to pretend every range or immunity branch was earned. Unsupported sensory and approach producers stay explicit.
- Re-encode actual retained131 saves and selected affected earlier saves byte-for-byte. Exercise inherited fire entry/restore, Invocation/Rite and relevant melee/ranged/UI paths on the changed candidate. Reuse unchanged evidence only with explicit source/build attribution; no whole-engine/TAC10/INT05/full1813 restart.
- Actual Unity: select the Cleric's icon, target a real Deep Dwarf and resolve a paid offensive action; verify enemy targeting, displayed resource depletion, truthful miss/hit/critical feedback from native occurrences, switching/canceling aim, exhausted/off-turn state, and save/load without duplicated effects. Separate actual mouse evidence from scripted public-View checks. Retain current Editor compilation and Development player build/smoke results for the delivered slice.

No other class ability is a prerequisite of this increment. After its bounded acceptance, proceed to the selected Thief Feint scope. Full fight, encounter closure, approach/initiative, parked129/130 and wider class coverage remain open without blocking this owned offensive action.

## Inspection limits

Read-only source/API conference. Canonical raw Git sources and accepted current grant/resource/settlement/UI seams were inspected. No native tests, Unity session, player build or new implementation was executed or accepted here. The attached bindings identify inspected source bytes; the proposed ranged classification is expressly distinguished from recovered card text.
