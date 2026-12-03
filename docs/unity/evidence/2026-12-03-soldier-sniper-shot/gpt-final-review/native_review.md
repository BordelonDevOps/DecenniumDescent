# Independent native source review — Soldier Sniper/ammunition

Reviewed the extracted exact-source packet, against `docs/unity/SOLDIER_SNIPER_SHOT_RULE_DECISIONS.md` and its retained owner amendment. This is source inspection, not independently executed compilation, gameplay, regression, or Unity qualification.

**Disposition:** no concrete native source blocker found within the increment's explicitly bounded source-built Soldier/repeating-crossbow lane. This does not establish generalized character/weapon/target composition or the intended Campfire encounter.

## Inspected implementation

- `SoldierSniperShot.cs`: automatic Soldier-1 grant and explicit versioned content selection; actual loaded-lot tip; actual worn Plate predicate; quotient/remainder concealment bonus; deterministic typed-allocation helper; observer-specific firing checkpoint; successful-hit ammunition rider endpoint.
- `SharedWorldRangedCombat.cs` (especially 722–907): native assessment order, exact owned Bonus Action entitlement, native Action and loaded ammunition checks, pre-shot target-relative unseen entitlement, d12/2d12 Sniper, ordinary d10, Warning no DEX, one physical projectile, miss handling, actual payment and typed damage.
- `SharedOverwatchExecution.cs` (122–270): actual pending shot and Reaction, actual loaded projectile, d8/2d8 preserved, no Sniper bonus, independently pending existing rider election, new-content amendment and historical RNG-layout preservation.
- `AmmunitionBleedRules.cs`, `SharedPeriodicRider.cs` (125–240), `PeriodicRiderRecords.cs` (190–230): fixed 1 damage on two future target starts, refresh without stacking, provenance retention, d4-family precedence, consuming losing/suppressed/immune due ticks, positive-potential healing and Medicine hooks, explicit content gating.
- `SharedCommandStep.cs` (15–42): Sniper joins the existing paid Action receipt predicate, including native command decoding, actor, historical encounter, exact turn and revision window.
- `RangedCombatRecords.cs`, `RangedCombatCodec.cs`: stable profile and amendment identity, per-shot damage arithmetic, version-gated serialized amendment, quantity conservation, no reinterpretation of old projectile profiles.
- `SoldierOverwatchCompositionV1.cs`, relevant `TestOnlySharedWorldPolicy.cs` initial/validation seams, `CharacterAdvancementRecords.cs` grant/loadout validation: opt-in composition and unchanged legacy profile lanes.
- `ObservationRules.cs` (188 onward): exact direct-sight observer requirements used by the firing checkpoint.
- Tests inspected for source-backed versus detached scope: `SoldierSniperShotCases.cs`, `SoldierFiringEvidenceCases.cs`, `AmmunitionBleedCases.cs`.

## Source conclusions

1. The actual attack retains d12 for Sniper, d10 for ordinary/Warning/Covering, and d8 for Overwatch. Criticals add the second base damage die while flat DEX/ammunition/other modifiers remain once. Warning explicitly suppresses DEX. A legal miss still pays the real Action, Bonus Action (Sniper), and loaded projectile; it does not roll damage or apply Bleed.
2. The Sniper entitlement is captured before firing evidence and damage. The underlying unseen predicate is retained independently of advantage cancellation. Its initial-damage bonus is applied before native typed defenses. The currently integrated packet is piercing only; the multi-type integer-allocation helper is not itself a genuine multi-type producer.
3. Firing evidence is a per-observer `DirectSightAt` checkpoint, before damage. It neither grants a blind/unaware observer sight nor uses stale location knowledge to make an Invisible shooter visible. A miss can provide evidence. The source and tests deliberately retain the genuine hidden-shooter exposure/hearing channel gap.
4. Special ammunition is bound to the first actual loaded lot and persists its modifier in the damage amendment. Crush checks actual worn Plate rather than AC or ancestry. The positive Plate gameplay producer is still absent and properly carried.
5. Ammunition Bleed is separate from the older Overwatch d4 source. The existing family arbitration picks d4 over fixed 1, without stacking the two; each due record still consumes its tick. Refresh preserves prior identity/history while appending the refreshing hit event and shooter/revision. Medicine and magical-healing hooks have isolated controls; they do not establish a genuine mixed Soldier/Cleric cure route.
6. New behavior is selected by explicit opt-in policy state and a distinct content fingerprint. The codec writes new amendment fields only for that content; old ammunition profiles retain zero extra tip modifier and old layouts. New initialization adds the automatic feature separately from selected-card quotas.

## Important carried boundary

`SharedWorldRangedCombat.cs` still requires one actual weapon, an authored weapon/target lane and authored actor/target positions (approximately 738–774). This is a real finite native implementation, but is not arbitrary four-PC/six-enemy combat composition. The subsequent Campfire work must replace those selected-lane restrictions with source-qualified shared actor/weapon/target bindings and qualify those operations, not duplicate the damage rules in Unity or relabel the old fixture.

Other retained limits: exact Campfire level-4 build; Hero-path runtime; true hidden exposure; positive Plate acquisition/donning; genuine mixed class cure; wider target-protection combinations; actual carrying; bestiary Heavy Blow/Prepared Ground; full fight/history; Unity integration.

No source edits or full regression performed during this review. Root review separately covers packet hashes, actual recorded results, public APIs/authority and final bounded acceptance.
