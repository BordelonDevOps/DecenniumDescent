# Blessing admission, components and authority review

Candidate: `4fff0699c3826b78ee124cefe38765091a9d7a89`.
Published prerequisite: `8030d44b4786592b2d6a46e73427e61f1b576e54`.
Reviewed packet: `campfire_blessing_review`.

**Disposition: no confirmed source blocker in the delegated admission/component/payment/authority/read scope.** This is a bounded independent static inspection, not a new test run, full acceptance verdict, or an assertion that every compiler input was reviewed. The coordinating reviewer retains the integrated verdict and separately reviews effect, integrity and persistence semantics.

## Binding and isolation

The module records component decision `19ca3146-c5c6-58fa-8e72-b24b5953628b` and activity decision `5cf78503-e5ea-5c2e-9de9-76d179f04823` as explicit bounded completions. I read the retained actual responses, module and candidate diff. The source Oath catalog grants this named spell at Paladin 3 (`authority/paladin-oaths/PALADIN_OATHS_AND_OATHBREAKERS.md:60–65`).

`SourceCampfireBlessing.cs:15–23` requires a fresh actual source-Smite policy and creates a distinct selected fingerprint; `CampfireSourceScenario.cs:31–32,90–91,95–110` supplies the explicit successor, source envelope and one additional admitted command kind. `CampfireBlessingProfile.cs:15–17` checks the real source-build automatic Paladin grant; `:38–50` restricts CastKnownSpell to the exact Blessing ID, target/focus IDs and no foreign or optional elections. `SpellCastingProfile.cs:82–98` dispatches that payload only for the selected new profile, leaving old ordinary spell gates in place. Profile validation at `CampfireBlessingProfile.cs:78–85` explicitly rejects a fabricated legacy Cleric envelope.

## Actual components, target and turn

- `SourceCampfireBlessing.cs:29–52` requires the selected envelope and grant, actual encounter/schedule, no pending choices, exact processed own regular turn, condition-boundary processing, capable actor, unspent permitted Action, stationary access and established stance. No resolver, RNG, preparation or equipment handling is used by this guard.
- V uses actual `View(...).BlocksAudibleFeatures` at `:54`, independent of focus or hand status. The inspected mechanical test at `CampfireBlessingMechanicalCases.cs:43–51` differentiates Silenced rejection from Deafened and checks no early payment/RNG mutation; this is an arranged control, not an earned producer.
- F is the precise issued amulet ID/profile, with current matching owner and custodian, no parent container, actual carried-one-hand or worn-zero-hand placement, accessibility and no pending claim (`SourceCampfireBlessing.cs:55–61`). A merely accessible pack item cannot pass the required empty ParentId and held/worn predicate.
- S is independent at `:62–63`. `SourceMeleeWeaponHandling.cs:42–54` counts actual melee grips, crossbow grips, other held objects and worn shields. Worn amulet supplies no exception. A truly held single-hand focus is allowed to supply S when ordinary free hands are exactly zero; negative availability remains rejected. This matches `EQUIPMENT_ACQUISITION_PLAYTEST.md:42–48`: a focus-only hand may supply S, whereas a shield/weapon/other restriction cannot be waived. The code does not auto-stow a sword, auto-doff a shield or produce a third hand.
- Target is an actual living encounter ally (self qualifies through the existing ally rule), not an arbitrary living enemy: `SourceCampfireBlessing.cs:64–75`. Creature recipient qualification is checked; range is at most 30 feet; existing observation-enabled line-of-effect and sight are preserved. The accepted exposed calibration is not silently converted into a different geometry system. Unsupported active periodic interactions explicitly refuse at `:76–78`.

This satisfies the admitted actual level-4 Paladin and issued-amulet boundary. It is not a general anatomy, arbitrary focus, concealed worn-symbol, transformed-body or new equipment-use implementation.

## Authority before receipt recognition

`Simulation.cs:1428–1434` validates exact payload then current recipient control and actual focus-owner inventory authority. Actor control remains required at `:1526–1531`. These checks are in `AssessCommandAndAuthorityV1`, before principal/ID/fingerprint receipt lookup in `AssessCommandAfterAuthorityV1` (`:1683–1691`).

The same ordering is preserved by native execution (`:1721–1726`), query (`:1676–1680,1772–1783`) and pure assessment (`NativeCommandAssessmentV1.cs:141–157`). Thus an earlier accepted receipt does not bypass revoked current actor, recipient or focus-inventory authority. Exact authorized retries return the retained commit before a new candidate, payment, roll or activity is created.

## Payment, pure reads and atomic refusal

`SourceCampfireBlessing.cs:79–96` checks actual CHA/PB-derived block/surcharge, validated real RP pool, exact cost and finite recording capacity before native changes. Resolver `:100–123` repeats the guard, then draws the two d6 values, pays the real Action and `2 + surcharge` RP and applies the original healing. There is no extra component Action, costly material, stock grant or automatic handling. Native failure runs against the copy; `Simulation.cs:1726–1769` keeps original state until successful validation/commit. A later failure, including a full activity ledger or validation failure, cannot publish a partially paid state.

`SourceBlessingCosts` reports that same Action and current surcharge (`SourceCampfireBlessing.cs:190–195`). The main source query path runs `WorldOpeningConstraintV1`/actual initial guard (`CampfireSourceScenario.cs:112–125`) and only attaches costs when available (`SharedWorldRangedCombat.cs:312–340`). The exact selected initial assessment uses the same guard (`SharedCommandAssessmentV1.cs:298–300`); it does not resolve, consume RNG or simulate a candidate.

Discovery (`SourceCampfireBlessing.cs:196–208`) is confined to actual grant/current turn, current focus-owner inventory authority and controlled target IDs in ordinal order, then reuses the actual guard. `CampfireSourceScenario.cs:179–200` preserves Smite/Mercy/pending priority; outer `Simulation.DiscoverCommands` checks actor authority and runs Core query again for each generated request (`Simulation.cs:1791–1804`).

## Paid activity integration reviewed at the admission boundary

`SourceCampfireSmite.cs:65–95` records activity only for a genuinely paid election and binds the marker to the retained offered actor/calendar/turn; the preceding stale-election checks require that to remain the actual current election turn. The marker is not added for decline or later KO/allocation.

`SourceCampfireLayOnHands.cs:91–114` records committed healing or cleanse activity after real Action/pool payment, independently of actual gain. Blessing records its own activity at `SourceCampfireBlessing.cs:130–151`, and duplicates do not execute this code. No passive Mercy selection/aura path was given an activity call in this delta. Detailed strain/expiry reconstruction remains the coordinating review's scope.

## Evidence inspected and limits

I inspected the test implementation `CampfireBlessingCases.cs:95–118`: sword/shield rejection followed by real sword stow; missing/wrong focus, extra elections, enemy recipient, recipient-control and inventory-authority refusals; four-party-target pure discovery; genuine worn-focus cast and restore; duplicate/conflict/current-authority controls. I read the component mechanical control described above. I did not compile, execute tests, replay saves, inspect every one of 718 inputs, independently verify all retained reports/DLLs, or rerun old qualification.

The new focused source I inspected explicitly proves the **worn amulet plus lawful free hand** route; I found no new positive gameplay witness for the alternative held-focus/S-sharing branch. That branch was statically checked, not promoted to an executed witness. Beyond-30-foot, high-strain, transformed-anatomy and condition-producer limits remain as recorded. No whole-class, full Campfire, Unity, production or engine-completion conclusion follows.

An adjacent nonblocking observation was forwarded to the coordinating reviewer: `SharedCommandAssessmentV1.cs:206–207` checks next-caster-Start representability for every Blessing whereas resolver `SourceCampfireBlessing.cs:125–129` constructs that deadline only below half HP. I established no reachable overflow in this fixed finite profile and did not classify this as a concrete bounded blocker.

## Raw SHA256 pins of inspected inputs

These are hashes freshly computed from local raw packet bytes, not claims of a new remote Git audit.

| Packet-relative file | SHA256 |
|---|---|
| `evidence/MODULE_DEFINITION.md` | `ddfcdee4a2c21bf556f59e7701e06add8fb5c63dd74572faa7bf5a8a990b16ed` |
| `evidence/GPT_COMPONENT_ACTIVITY_CONCURRENCE.json` | `3c7850b30a4319c749bae49f115ec108f716386c8805cdfbe63b624b52a299d6` |
| `git/candidate.diff` | `145c4c04662bc7f7d08d983aa3205159f90a304b87af76857715ada5c9fc4e8d` |
| `source/com.decennium.foundation/Laboratory/Model/SourceCampfireBlessing.cs` | `9a91f63dc96aeacf58311453c3520ef08ba9e72f56620ec60d95f0f7272fba7c` |
| `source/com.decennium.foundation/Runtime/Core/CampfireBlessingProfile.cs` | `08968cd558fd6ea1ce351e12ed09b30ee29bac838847f9524c3f5d4d91b35713` |
| `source/com.decennium.foundation/Runtime/Core/Simulation.cs` | `cd8b724d8f0db5b256534170b59f3f61cc1929d70158bca64439fe992204df4e` |
| `source/com.decennium.foundation/Runtime/Core/NativeCommandAssessmentV1.cs` | `3609faec564cef85849443247f1f0cf91509420b59d11c13e3a644e20b37d4dd` |
| `source/com.decennium.foundation/Runtime/Core/SpellCastingProfile.cs` | `8511bd629e183d2a54e3b31e14aff8ddc7193d7a968c611ce992e99327b1643c` |
| `source/com.decennium.foundation/Laboratory/Model/CampfireSourceScenario.cs` | `73e8b485c1c631d63df0861f0e9777639ac4d4e14bbce9bc187f8e8137650537` |
| `source/com.decennium.foundation/Laboratory/Model/SharedCommandAssessmentV1.cs` | `be08ef8fb351b0ae4c24e45276ad66283782d3a9e8ecf692d3a7e7b006405122` |
| `source/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs` | `997a414883b0fa5b5955c9cd7e041cb1ffe38db009e6bceeaa71dd080e26e822` |
| `source/com.decennium.foundation/Laboratory/Model/SharedWorldCommandQueries.cs` | `7b6ae9072a7933a0b0b61a41d5fd7f6752b19a72f941d8c5a17be0bb7c884d8a` |
| `source/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs` | `fb8fd99264908e82263ae4ad19dd50f29ebd4f6199cd40182e229d7742c88e0b` |
| `source/com.decennium.foundation/Laboratory/Model/SourceMeleeWeaponHandling.cs` | `8304946ab3c9b8df3715268fc85c8baf0e9e4e7c3551412f86269f9c141efa60` |
| `source/com.decennium.foundation/Laboratory/Model/PortableEquipment.cs` | `7d559b887c27308600f0de6c7db1270bf0b4578f81478f340fb8881165f159ca` |
| `source/com.decennium.foundation/Laboratory/Model/SourceCampfireSmite.cs` | `c5c690e6ed1bafa1e11e12156ad231953c66115474b54a2ee0608f8ada03fa46` |
| `source/com.decennium.foundation/Laboratory/Model/SourceCampfireLayOnHands.cs` | `05ce7e17df3b7bc081e0b5bd177e2d2980c1a878c2718f94a5be10a91d08c868` |
| `source/com.decennium.foundation/Tests/EditMode/CampfireBlessingCases.cs` | `78d7c5c2f062cc106c2ad64bccdaa01cd419c09cb854f6c20ef8930a570950d5` |
| `source/com.decennium.foundation/Tests/EditMode/CampfireBlessingMechanicalCases.cs` | `2ccfec53c386750b0a5174a59896ea13888b7b3d38f0db0f7bdf80885e2f9735` |
| `authority/equipment-acquisition/EQUIPMENT_ACQUISITION_PLAYTEST.md` | `406c68622102b444c6afb005e2d50cfd75171fe8d90db36a06d02df2d67bf27d` |
| `authority/body-equipment/BODY_EQUIPMENT_PLAYTEST.md` | `d93f9cb0ec8a8398560511f23029d38d9b9a8b901e816373579c8f72b0bec1f3` |
| `authority/paladin-oaths/PALADIN_OATHS_AND_OATHBREAKERS.md` | `9fcb83a9d7845ca8e6baddde03a82bdf0584a1493c6fb1434a1922a7e254b65a` |
