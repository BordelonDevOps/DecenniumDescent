# Campfire source125 persistence, authority and history review

Candidate: `67dc37f96fe6411e09d69b0e12a4dbd72bfb0ae8`  
Published predecessor: `8c96434e30419ffcc07876c2e2103798643b8b46`  
Review date: 2026-12-10

**Disposition within this review scope: no confirmed source, authority or persistence blocker.** This is a source/diff and retained-test-source review, not fresh compilation, gameplay execution or a whole-module verdict. No supplied script or assembly was executed. The review did not contribute to this candidate's implementation.

## Isolation and wire representation

`Simulation.cs` appends the three command kinds, the optional `PoisonApply` DTO/fingerprint suffix, the new immutable envelope and wire number 125. Existing enum members keep their ordinal values. `CampfirePoisonProfile.PayloadConstraintV1` (31–43) rejects the payload on every other kind or profile and rejects mixed payloads. `CommandHistory.cs` (45–50, 209–215) recognizes exactly the eight-field `poison-apply-v1` form for `ApplyPreparedPoison`; reconstructing the command must match the complete original fingerprint. It does not reinterpret an old receipt as the new operation.

`SnapshotCodec.cs` writes the new marker/tail only for the selected source125 profile, reads that tail only for wire125, still maps the Campfire wires to underlying advancement schema61, validates the decoded snapshot and rejects both trailing bytes and a wire/profile mismatch. Existing prior Campfire layer layouts are reused without replacing their bytes. `SourcePoisonCodec.cs` was read in full: write/read orders correspond for preparation, dose, coating, attack, save, application, consumption, critical healing and tick records. Counts are bounded, booleans use the strict existing reader, and all records re-enter constructor validation.

`CampfirePoisonProfile.Validate` (48–61) makes the envelope equivalent to the selected fingerprint, requires TEST_ONLY, actual source-built Thief4/DEX18, original calendar origin and ten scheduled actors, real poisoncraft/apply grants, three known formulas and preparation capacity. An old profile with a new envelope is invalid; a source125 fingerprint without that envelope is invalid. `Snapshot.Copy` shares the immutable record safely; contained arrays are copied into read-only collections by constructors, and mutation methods replace the envelope.

## Actual provenance and state joins

The preparation records retain the actual actor/site/kit/vials/worker/supplies/food/water and beginning/ending command identities. Validation (63–93) joins those records to decoded original receipts, exact 0-to-28800 worker occupation or actual interrupted truncation, issued source assets and exactly three completed-rest outputs. A zero-time cancellation cannot retain occupation. Any elapsed interruption or completion closes this bounded initial preparation sequence. The supply fact is a finite identity, not an unbounded reagent quantity.

Presence is persisted as an authored encounter-entry cause. Validation (94–99) requires the actual `BeginFixedEncounter` receipt, original encounter start revision and corresponding absolute calendar time. A pre-entry state must have no encounter, no combat inventory mode, no coating and no clock beyond the initial Watch. Coatings (100–113) retain original dose, original issued dagger/shortsword, actual own turn, command and timestamp. Their source-bound identities survive depletion; a consumed dose is not deleted and recreated as anonymous stock.

The effect record constructors and `SourcePoisonValidation.ValidateEffects` retain and join the original actual melee attack, coating, dose, wielder, target, weapon, hit/critical, remaining attempts, settlement command, poison save and RNG. Each coating permits two attempts, including a miss; an exhausted coating's cause must be its actual second attempt. Every matching recorded attack during the active coating interval must have an attempt record. Save constructors reconstruct the native d20 stream and selected value. Validation joins each save to its attack's completed damage RNG, source-qualified actor facts, one Aura record and the exact failed-save application. Application/consumption/tick/healing identities are unique and bounded.

`SourcePoisonValidation` also validates typed Bloodleech critical recovery and Mercy joins; a critical heal requires the actual failed-save critical Bloodleech attempt, original dose and post-save RNG. The per-dose uniqueness guard prevents manufacturing multiple critical-recovery entitlements. Magical-healing cure events are accepted only when joined to the actual supported healing producer, recipient, command/revision and positive raw potential; the nonmagical Bloodleech base is not silently treated as spell healing.

The shared work-validator changes are narrowly attributed: `HuntingTrapRecords`, `PortableEquipmentRecords` and `WorldActivityRecord` exclude only a `CampfirePoisonProfile.RestOccupancy` interval with exact attempt/worker/job identity. The selected profile and detailed preparation validation still apply. These changes do not turn arbitrary work intervals into accepted poison work. Fixed portable-item mass adds actual unconsumed contents only under the selected profile; the older-profile contribution is zero.

## Authority, replay and transaction boundaries

`Simulation.AssessCommandAndAuthorityV1` checks the new preparation/coating shape and current actor/inventory authority before `AssessCommandAfterAuthorityV1` looks for a matching receipt (1704–1719), and before `Execute` can return Duplicate (1744–1753). The dedicated preparation-clock principal is restricted to AdvanceClock, which also requires current clock permission and control of the actual Thief. Preparation checks actual kit/vial owners; coating checks actual weapon and dose-vial owners. Medicine-cure control checks the actual affected patient's current authority. Missing or invalid physical assets are still rejected by native eligibility; they do not authorize a new command through the receipt path.

Source restoration checks recorded principal roles and admitted command kinds in `CampfireSourceScenario.ValidateSourceCampfire` (256–269). `Simulation` checks shape/fingerprint/scope, then policy validation. `TestOnlySharedWorldPolicy.ReconstructCanonicalHistory` (1531–1559) rebuilds from the exact selected Initial state, decodes every receipt, resolves it in revision order and compares the entire encoded result with the supplied snapshot. Therefore structural checks are not a substitute for complete causal verification: changing a retained condition, cure, payment, seed, component or allocation while keeping valid primitive shapes still has to reproduce from original receipts. The verified-charter shortcut is not newly enabled for this Campfire profile.

Fresh execution resolves into a copied candidate; Core restores the prior receipt list plus the actual submitted receipt, rejects clock reversal, validates the candidate and only then commits. Exceptions/refusals discard the copied changes. This supports atomic refusal rather than preserving an attempted half-consumption.

## Pending damage and retained test limits

The poison attempt is captured once from the actual melee attack. The inspected source calls `ResolveAfterMelee` only after the nonpending life result; pending KO leaves the attempt pending. `TestOnlyClubAttackPolicy.CompleteFailureV1` (568–586) reconstructs and checks the immutable damage continuation, completes the actual life choice, replaces the original attack with its resolved form, then calls poison settlement using that same attack. `SourcePoisonApplications.cs` (9–55) refuses mismatched/already-resolved attempts, omits the save after actual death, draws against a living target only and records the original attack plus actual later settlement cause. It does not redraw the hit or weapon damage.

The new `CampfirePoisonIntegrityCases.cs` was read in full. It includes current-authority-before-retry controls, dose/hand eligibility, pure discovery/query/assessment, strict restoration, command-ID conflict, and **11** malformed history controls. Its helper explicitly rejects no-op corruptions and checks that the genuine simulation remains byte-identical. The negatives cover removed outputs/rest/coating/attempt/save/application/cure, backdated contents, invented save modifier, extended expiry and forged entry cause. It also checks all eight older source factories 117–124 and rejects loading source125 into them. Those are substantive assertions, not evidence that I executed them.

`CampfirePoisonRecipeCases.cs` contains an actual pending-OA save/restore plus duplicate check. In the inspected new test sources, I did **not** identify a poison-bearing pending-KO restore/Stable-or-Dead witness. The pending-KO ordering is source-supported here; do not promote it to a newly executed poison-specific history on this review's authority. This is a coverage distinction, not a demonstrated implementation failure. General old KO compatibility passes do not alone prove a new poison-bearing KO route.

The parent's evidence audit should determine terminal pass counts, exact older-save inventory, final source binding, five-mode identity and the explicitly reused older-rest compatibility case. This review does not turn retained reports into fresh execution or broaden source125 into general rest, projectiles, quantified reagents, Unity or complete encounter qualification.

## Inspected-source SHA256 pins

Paths are relative to `source/com.decennium.foundation/` in the submitted packet. These hashes were freshly computed from the reviewed local bytes; parent review independently handles candidate Git/blob binding.

| Source | SHA256 |
|---|---|
| `Runtime/Core/CampfirePoisonProfile.cs` | `5f087c20b1409e5b2de8666cb48a1dcb65796b9abc9fb545c24ddf854eb48b6d` |
| `Runtime/Core/SourcePoisonRecords.cs` | `b01f20ae06f3fd52630cb8a3c60a3e32a3e1f4c5eea25b804a033ee545f9d566` |
| `Runtime/Core/SourcePoisonEffectRecords.cs` | `e5e4cb7a46fc03138a9b060a252b15dea1600258047f66d02dc4de95a07aa947` |
| `Runtime/Core/SourcePoisonValidation.cs` | `c9d5b1abadf77cf012a2c76877a3025f45e43183a124159529cfc1093202fe3a` |
| `Runtime/Persistence/SourcePoisonCodec.cs` | `f916475d8e68da0aad5af87673702f839a0fae62a7a95d71fe0c19498c8af984` |
| `Runtime/Persistence/SnapshotCodec.cs` | `b7e1f429db1c5e0df71278b4321f7cfd18911741ab1e2393a797af3c0930bbb0` |
| `Runtime/Core/Simulation.cs` | `544ade64796dc05cd160a5cb2cfba695ff64bdd3f5b04bf48885e895cf54203a` |
| `Runtime/Core/CommandHistory.cs` | `b200970c0e0a60dbd8129d629b69221b2bd8322cd1474e07b45db84f8565ee34` |
| `Runtime/Core/SourceMeleeRecords.cs` | `63aa9d49cce1716a81c5ec7a1eb8a94f64f0c828fc9542ad8552d3f039e1c48c` |
| `Runtime/Core/SourceMercyRecords.cs` | `9001d1688f6fd026dae036acd22ae1337e3579ca3a090bd811886dc4e94beaa2` |
| `Runtime/Core/CampfireHealingProfile.cs` | `c5591c73c60391c6846cffb6ba63df28ea2965757ffd6bf82c90c4c8385cb3fd` |
| `Runtime/Core/HuntingTrapRecords.cs` | `85789f6569944ef0eee11634822b7feada4548c8fae0493077c0f23373c99558` |
| `Runtime/Core/PortableEquipmentRecords.cs` | `c9cc4c15042ee2e2e0e59a6904f70568d3832aa00dfd3bdb376e545f2edda305` |
| `Runtime/Core/WorldActivityRecord.cs` | `8903e1425d6145c79a8714053c16160a2f3406f8cbde5acf9daa12aad58c31a0` |
| `Laboratory/Model/CampfireSourceScenario.cs` | `207134f97daaa958b1b0325291f419fd009c08bf0589ef13f8b9917a7afc52c4` |
| `Laboratory/Model/TestOnlySharedWorldPolicy.cs` | `d7d5bdf84521ae937f32fdf4ec99a71cff3ef9a33d9efebc95779e2ae57ebacc` |
| `Laboratory/Model/TestOnlyClubAttackPolicy.cs` | `af5db09dd331d5c4c30c8a26d196596e4c4ca63f5e8426f859cdc36b991a3fdb` |
| `Laboratory/Model/SourcePoisonRules.cs` | `b8282baf288d50733e6e258e1e451833dc96c01bbaff3a41db0f28c38ec36a9b` |
| `Laboratory/Model/SourcePoisonApplications.cs` | `8727eec75a40c825eb34675c9f13f7bd5b0ed22615dbc991ce38a3dca399dcdd` |
| `Tests/EditMode/CampfirePoisonIntegrityCases.cs` | `812d1b3fca769e9b1559bf20686833d8d0db5eb9414ab60b54a46784317ed722` |
| `Tests/EditMode/CampfirePoisonRecipeCases.cs` | `0e18f1211fb451f3a07c16ff8d2d73c548f2568fba214765aa62e690cd568570` |
