# Soldier Sniper Shot rule decisions

**Status: owner-authorized design amendment; Codex concurrence for implementation. No runtime, gameplay, balance, Unity or delivery acceptance is asserted by this record.**

## Authority and concurrence

The owner directed class-wide implementation, an operational Soldier-class update and Engine delivery/report-back in the existing Unity Rules Engine Development Part 3 chat. The owner separately confirmed physical ammunition effects on every compatible shot and Bleed 1 at each of two future target starts, refreshing instead of stacking. The original Campfire packet is preserved as historical input where amended.

Codex concurs with the exact `SOLDIER_SNIPER_SHOT_V1` design below: automatic Soldier-1 acquisition with no selection credit and retention across all Soldier paths; one Action plus one Bonus Action plus one physical projectile; d12 base replacement and actual Dexterity once; native pre-reveal target-relative concealment with exact 23/20 integer damage and type allocation; versioned Standard/Bleed/Crush effects; explicit two-tick Bleed arbitration/cures; and preservation of old source, save, replay and ammunition behavior. This concurrence authorizes the scoped implementation under the standing owner delegation. It does not certify that any of these new paths have executed.

Ordinary repeating-crossbow attacks retain d10 and accepted Overwatch retains d8. The new d12 belongs only to Sniper Shot. The new physical tip modifier applies to each compatible individual projectile hit, including Warning Shot without granting Dexterity damage. Ammo-consuming save/zone procedures remain outside this individual-hit amendment. No source-book line or original class-source hash is assigned to the new feature.

## Shot evidence boundary agreed during implementation

GPT Part 3 response `a5ce8e8d-a580-5b72-8624-7cd116b961d7` (2026-12-03), with Codex concurrence, binds visual firing evidence to the exact existing `ObservationRules.DirectSightAt` predicate. Capture and apply observer-specific evidence at the firing checkpoint inside the successful candidate transaction, before damage, death, blindness or movement can change perception. A fired miss can provide evidence; rejection, rollback and duplicate submission cannot. No knowledge propagates to allies. Existing Search knowledge or an Invisible revelation latch does not establish perception of this shot. Do not reconstruct a firing location from later state.

The existing direct-sight predicate already ignores Hidden. This bounded binding consequently does **not** supply a missing exposure/hearing/projectile-trail channel for a genuinely hidden shooter. Preserve that unsupported capability explicitly; never reveal the shooter unconditionally to its target, a blind/unaware observer, or through an obstruction. This agreement is an implementation disposition based on the pinned existing observation sources, not runtime acceptance. Sniper eligibility remains captured before firing evidence. The later proposed damage scaling at Soldier levels 5/11/17 is not part of the approved fixed-d12 amendment.

## Provenance and operational locations

- Input: `Decennium_Descent_Soldier_Sniper_Shot_Codex_Handoff.zip`; SHA256 `738069bad07e432ea4c5e6bf631a8b11dc9b8596e076d7dbf7dfdc7f3c27732f`.
- Exact amendment member: `Soldier_Sniper_Shot_Class_Amendment.md`; SHA256 `cb4af0a8b99540d7ddb646a76c29e3bd344dfc36431d5fb945eea83ed1ef106f`.
- Source baseline: `46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4`; inspected technical baseline: `f94a9b584ff2b29f9ef5f04acda1abbe2abf0167`; working parent at source update: `fea0e2cc1f5fe57d3482398c996c317640022f70`. These are provenance pins, not permission to reset newer work.
- Operational guide: `DescentReviewChanges/ReviewBible/docs/mechanics/classes/soldier.md`.
- Normalized operational data: `DescentReviewChanges/ReviewBible/data/public/class_playtests/soldier.json`. Stable new feature: `soldier.base.sniper-shot`; rule version: `SOLDIER_SNIPER_SHOT_V1`; new Bleed identity: `ammunition.bleed.v1`, family `family.bleeding`.
- Existing 49 card records and their prerequisites stay intact and indexed in their previous order; the new automatic card is appended. The Soldier-1 schedule keeps four selected Base cards and minimum two active selections, in addition to the automatic grant. Later selection and ASI/feat entitlements do not change.
- Preserved `data/playtest/class_sources/soldier.json`, original books, frozen evidence and historical profiles are not amended. Operational ReviewBible changes are not promotion to main or approval of other provisional content.

The complete received rule text follows. Its statements about pending implementation and inspection describe the authoring handoff; actual implementation evidence must identify its own source/build/profile and outcomes separately.

---

# Soldier — Sniper Shot and ammunition amendment

Date: 2026-12-03. Rule amendment: `SOLDIER_SNIPER_SHOT_V1`.

Status: owner-authorized class-wide design and implementation instruction. This is new Decennium Descent content, not recovered wording from the original rulebook. Runtime implementation, native execution, balance testing and delivery are not claimed by this document.

## Authority and scope

The owner specified an Action plus Bonus Action shot dealing `1d12 + Dexterity modifier + ammunition + applicable additional bonus damage`, with a 15% bonus for a concealed **shooter**. The owner then directed class-wide implementation and a Codex implementation/class-update/push/report-back handoff. In the follow-up decisions the owner explicitly selected:

- New bolt bonuses apply to **every compatible shot**, including ordinary attacks and Overwatch.
- Bleed deals **1 damage at the start of each of the target's next two turns**; subsequent Bleed-bolt hits refresh, rather than stack, this effect.

The automatic level-1 grant, exact integer rounding, damage-type allocation and the operational bindings below are explicit implementation dispositions for this amendment. They are not assertions that the original book already contained Sniper Shot. Codex should record concurrence and implement under the existing delegated workflow, bringing back only a concrete unresolved source conflict.

This amends the Soldier class across characters and later class paths, not merely the Campfire Soldier. It neither changes the other three selected player builds nor the six printed CR 2 Deep Dwarves. It grants no free ambush, surprise, extra turn or accuracy bonus.

## Class text to add

### Sniper Shot

**Soldier level 1 · Automatic Base feature · `soldier.base.sniper-shot`**

| Property | Rule |
|---|---|
| Activation | Action **and** Bonus Action together, during your own legal action opportunity |
| Cost | One actual compatible arrow or bolt; a repeating crossbow spends its next loaded bolt |
| Target | One legal target for the wielded ranged weapon |
| Range | The weapon's existing normal and long range; normal penalties and targeting restrictions apply |
| Duration | Instantaneous attack; any ammunition rider retains its own duration |
| Frequency | Limited by the actual Action, Bonus Action and ammunition available; no added recharge |

Take a deliberate ranged shot. Make **one ranged weapon attack** using Dexterity and your applicable proficiency and attack modifiers. On a hit, replace the weapon's ordinary base damage die with **1d12**, then add your Dexterity modifier once, the fired ammunition's applicable damage modifier, and other damage bonuses that legally apply to this attack.

If you are concealed from this target under the game's actual pre-attack perception rules, increase the attack's total initial damage by **15%, rounded down, before damage reduction, resistance or immunity**. Determine concealment before the shot reveals your position. Cover by itself does not grant this bonus. Later bleeding ticks and other separately resolved damage are not increased.

A critical hit doubles eligible attack damage dice: the Sniper Shot base becomes **2d12**. Dexterity and flat ammunition/other bonuses are still added once. Apply the concealment increase afterward. The shot does not also make an ordinary Attack, spend extra ammunition for imaginary shots, or become an Overwatch/Ready/opportunity attack.

You retain Sniper Shot through Commander and all subsequent Soldier paths. It consumes no selected class card, replaces no existing selection, and changes no ASI/feat entitlement. Other classes do not acquire Sniper Shot merely by holding a crossbow.

### Ammunition interaction

These are physical ammunition effects, not additional Dexterity modifiers. Add a qualifying ammunition bonus once to each actual compatible projectile hit, whatever class legally fires it. They do not grant proficiency or make an otherwise illegal attack legal.

| New ammunition profile | Initial-hit modifier | Additional effect |
|---|---:|---|
| Standard-tipped | +2 | None |
| Bleed | +3 | On a legal hit, apply the Bleed-ammunition effect described below, subject to its actual condition/immunity rules |
| Crush | +5 against a target actually wearing Plate; +0 otherwise | Does not bypass AC, cover, resistance or damage reduction |

The Bleed +3 is the previously proposed **ammunition** amount. Dexterity is a separate actual character modifier and is never hard-coded to +3. The approved formula therefore gives a DEX +3 Soldier using a Bleed bolt `1d12 + 3 DEX + 3 ammunition`, before other applicable bonuses. This explicit separation prevents counting Dexterity twice or disguising it as ammunition damage.

The flat tip modifier has the fired projectile's existing direct damage type. The name Crush does not itself convert piercing damage to bludgeoning. Plate means the actual worn Plate armor profile (or a separately explicit equivalent), not any heavy armor, high AC, natural armor, shield, class label or cosmetic mesh. The selected Deep Dwarves have no newly granted Plate and receive no Crush +5 merely because they are dwarves.

#### Bleed ammunition

Register a distinct stable effect such as `ammunition.bleed.v1`. After application, deal **1 piercing damage at each of the next two future regular starts of the affected target**, then end it. The current turn's already-passed start is not a tick; bonus/extra turns do not create extra regular starts. Use existing native start-event ordering and condition-family/immunity/suppression rules, with exact source binding. An encounter transition, save/load or interface refresh is not a tick or reset.

A later qualifying Bleed-ammunition hit refreshes the one active ammunition effect to two future ticks. It neither adds a concurrent copy nor increases a tick above 1. This applies across shooters. Retain already-resolved tick history; the refresh records its own actual hit cause. Misses do not apply or refresh it. The effect is not critically doubled or amplified by Sniper Shot's 15% bonus. Its actual damage still goes through the native defenses/life rules.

This is not the existing Soldier Overwatch d4 Bleed rider, generic poison, or a Thief dose. Sniper Shot does not acquire an Overwatch rider. Register the new ammunition effect under `family.bleeding` without generating a second generic Bleeding instance.

At each identical target marker, use the accepted family rule: highest expected unmitigated damage wins, then earliest application, then existing stable tie-breaking. All due groups consume their due tick, including losers. Consequently an eligible Overwatch d4 beats the ammunition's fixed 1 at the same start: do not deal d4+1. The ammunition can still have its second future tick. An initial family immunity prevents application; later suppression/immunity preserves the clock but prevents active effects. Damage-type defenses apply after family selection. Fixed 1 damage does not itself draw a damage die, although native damage consequences may have their own legitimate RNG.

For completeness, explicitly bind these ordinary cure endpoints to the **new** ammunition profile: an Action and DC 10 Wisdom (Medicine) check by the target or an adjacent helper can end one eligible present ammunition-Bleed record selected before rolling; a legal magical healing event with positive healing potential ends the recipient's eligible ammunition-Bleed records even when actual HP gain is zero. Existing precise cure target/presence/authority restrictions apply, including to suppressed records. This is a declared operational completion, not a property inherited from the Bleeding family and not a global heal-cures-all rule. Do not borrow the firing Soldier's class DC or add these permissions to other records.

Outside initiative, preserve the accepted periodic clock: one due step per complete six elapsed seconds, with no duplicate ticks on entering/leaving initiative. Keep the exact scheduled future markers when carrying the effect across a transition; do not reset its two ticks at encounter entry. Application requires a legal hit and a surviving target, not an invented positive-HP-damage threshold. Source immunity and actual hit-effect rules still govern.

Concrete native support gap found during source inspection: `SharedPeriodicRider.ProcessPeriodicRiderMarker` at the inspected Engine pin selects the earliest eligible record and draws d4, which was sufficient for its existing equal-die profiles. It must be extended for the new profile's fixed 1, two due ticks, cross-shooter refresh and expected-damage arbitration. Merely constructing a record with two remaining ticks is insufficient. Preserve older profiles' exact outcomes and RNG consumption.

### Covered attacks and preserved weapon dice

| Attack using the new physical ammunition | Damage expression before other modifiers and defenses |
|---|---|
| Ordinary repeating-crossbow hit | `1d10 + DEX + ammunition` |
| Repeating-crossbow Overwatch hit | `1d8 + DEX + ammunition` |
| Sniper Shot hit | `1d12 + DEX + ammunition` |
| Covering Fire | Its existing ordinary weapon-attack expression, plus the actual ammunition modifier once |
| Warning Shot | Its existing weapon-die expression, plus the actual ammunition modifier once; it still does not gain DEX damage |

The ammunition addition to Warning Shot is an explicit consequence of the owner's new every-compatible-shot rule. Do not quietly change its base die, accuracy, recharge or control effect. Overwatch still has its actual Reaction/designation/one-shot rules, its d8 override, and its separately chosen rider. Its initial ammunition damage does not turn it into a Sniper Shot.

Here, a compatible shot means an actual individual ranged weapon attack using that physical projectile. Spending several bolts to fuel a separate save/zone procedure does not create several projectile hits. Do not multiply the modifier by the ammunition expense of Suppression Fire or relabel a special Net Bolt as ordinary ammunition. Preserve such procedures until their own exact projectile/effect binding is specified; do not claim them covered by this individual-hit amendment.

No fire, frost, explosive, silver damage bonus, additional poison or other unchosen tip is added by this amendment.

## Exact resolution rules

1. Validate the actual controller, class grant, command/current revision, turn/action opportunity, target legality, range, line of effect, weapon/grip, ammunition and both allowances through native shared C#. An invalid attempt pays nothing and consumes no RNG. No Unity-side alternate calculation is permitted.
2. Capture the native pre-attack shooter-to-target concealment entitlement. Use the actual underlying unseen-attacker/Hidden predicates and their exceptions, not the final advantage flag. Another disadvantage can cancel attack advantage without changing a separately true concealment entitlement. Generic advantage, owning the actor, a dark UI, an unseen target, or ordinary cover is insufficient. Respect the existing known-position Invisible exception rather than giving every invisible actor a permanent bonus.
3. Make one normal attack roll. No proposed +2 Sniper accuracy bonus is adopted. One committed legal shot spends one Action, one Bonus Action and one actual projectile on a hit or a miss, atomically. A duplicate returns the prior result without payment or a second roll. Existing native rollback/refusal behavior remains authoritative.
4. Build the initial attack damage using the d12 replacement, actual DEX once, applicable ammunition and separately entitled bonuses. Apply critical treatment to eligible dice before the 15% step. Do not add the ordinary d10 as another base die, grant Sneak Attack merely from concealment, or combine independent active techniques into one shot.
5. For a concealed shot let `D` be total eligible initial damage after normal native damage-floor handling and before defenses. Add `floor(3 × D / 20)` once, equivalently `floor(23 × D / 20)` total. Use exact checked integer/rational arithmetic, not binary floating-point percentage rounding. An unrepresentable result is handled through the established atomic failure path, never wraparound.
6. Preserve types if a legitimate initial bonus uses another damage type. Group eligible initial damage by canonical type. Give each type `floor(3 × D[type] / 20)` bonus, then distribute the remaining points needed to equal `floor(3 × sum(D[type]) / 20)` by descending fractional remainder; ties use ordinal canonical damage-type ID. Record these additions as Sniper Shot's bonus to the existing attack, not new hits. This prevents per-type rounding from changing the owner's total and avoids applying flat DR repeatedly merely because the new bonus has its own provenance record.
7. Apply existing defenses and life consequences to the resulting typed attack. Separate save-triggered exposures, later ticks, copied attacks and subsequent explosions are not silently folded into this initial damage packet. Afterwards apply the native reveal and eligible hit-effect lifecycle in its established order.

Examples without additional bonuses or defenses: a base roll 10, DEX +3 and Standard +2 gives 15, or **17** when concealed. The same roll with Bleed +3 gives 16, or **18**, followed by the separate two 1-damage ticks. Crush against actual Plate gives 18, or **20**; against non-Plate it gives 13, or **14**. Those examples use the current level-4 Soldier's DEX; they are not fixed class-wide modifiers.

## Terrain and concealment

Use Decennium's already written cover/sight rules, which match the requested 5e cover values: half cover gives +2 AC/DEX saves, three-quarters +5, strongest cover only, and total cover blocks direct targeting through it. Existing Steady Aim ignores only the specific cover penalty its source allows. It does not ignore total cover or grant sight. Elevation has no newly invented flat attack/damage bonus.

Keep sight, known position and line of effect separate. The amendment does not replace Decennium's Hide/Search, surprise, perception, initiative or Invisible exception with the rest of D&D's rules. The 15% is an explicit new Decennium feature, not a 5e terrain bonus.

## Physical inventory and compatibility

- Store the real tip/profile on the arrow or bolt lot and retain its provenance through loading, firing, recovery and restore. A repeating crossbow fires the actual next loaded projectile. A menu selection cannot swap a loaded Standard into an unloaded Bleed/Crush bolt for free.
- Preserve the five-bolt magazine and legal reload cost/hand requirements. Empty magazines do not fire or replenish themselves. Arrows are not crossbow bolts; every weapon retains actual compatibility.
- The Campfire allowance stays **30 total**, initially **5 loaded + 25 reserve** after real preparation. Do not interpret it as 30 reserve plus five. This changes no general Soldier starting-package quantity.
- In the absence of a separate authored special-tip allocation, keep those 30 as Standard-tipped under the new content version. Do not manufacture free Bleed/Crush stock or assign an unapproved 20/5/5 mix. Special ammunition needs actual acquisition/encounter inventory. This amendment fixes combat effects; it does not invent prices, recipes or a shop economy.
- Preserve source-defined physical mass and container constraints. Thirty ordinary-size bolts total 2.25 lb at the reviewed unit mass; changed material/shape needs its own physical binding. Do not silently remove mass to fit the character's Load.
- Introduce an explicit rule/content version for the new grant and ammunition behavior. Historical ordinary bolts and accepted d8 Overwatch receipts in old profiles retain their previous damage. Do not rewrite saved fingerprints, replay old receipts under the new +2, repair old saves on load, or alter accepted source evidence.

## Source updates

On Engine, add this amendment to the applicable decisions/source-authority records and update the current operational Soldier guide and normalized class data together:

- `DescentReviewChanges/ReviewBible/docs/mechanics/classes/soldier.md`: engine text, ability card, automatic level-1 grant and worked example.
- `DescentReviewChanges/ReviewBible/data/public/class_playtests/soldier.json`: stable feature ID, automatic acquisition, current engine/card/schedule/example data. Preserve all existing selected cards and prerequisites. Do not count the automatic feature toward the four required selections or their two-active minimum.
- Relevant current equipment/ammunition operational records and implementation bindings: explicit new tip identities, scope and rule version; preserve unmodified historical source inputs.

Do **not** insert this new ability into `data/playtest/class_sources/soldier.json` as though it came from a book line. That file preserves original wording and hashes. Do not overwrite the original uploaded rulebook or the byte-preserved Campfire handoff. Add an owner-amendment provenance entry rather than fabricating a historical citation. Do not promote all of the provisional class/bestiary proposals or merge Engine into main.

## Inspection limits

This handoff was checked against pinned Soldier/class/action/equipment sources and the accepted repeating-crossbow/Overwatch decisions. The arithmetic examples and payload hashes are independently checked authoring evidence. No native implementation, C# build, gameplay test, Unity run, repository commit or push is claimed here. Codex owns those implementation and delivery steps and must report their actual outcomes in this same Part 3 window.
