# Campfire source125 preparation and admission review

Candidate: `67dc37f96fe6411e09d69b0e12a4dbd72bfb0ae8`  
Published predecessor: `8c96434e30419ffcc07876c2e2103798643b8b46`  
Review date: 2026-12-10

**Finding: no confirmed blocker in the inspected preparation, physical claims, locality, admission and authority scope.** This is a source-inspection contribution to the bounded final review, not an independent whole-increment acceptance or a full-fight verdict.

## Inspection method and limits

I inspected the submitted source, relevant integration changes, module/operational contract, and preparation/authority test implementations. I did not compile, execute the DLLs, run the submitted scripts, rerun gameplay tests, or independently reproduce the reported runtime outcomes. File hashes below were freshly calculated from the extracted packet. The main reviewer separately handles archive/Git binding and retained terminal evidence.

The inspected implementation matches the bounded initial-Watch completion rather than presenting a general rest system. This review does not establish arbitrary safe-site assessment, later rest cadence/restarts, quantified reagents, general travel, pressure simulation, projectile poison, encounter closure, Unity presentation, or overall game completion. Poison effect math and lifecycle beyond preparation/coating admission are assigned to the separate effect review.

## Source conclusions

Paths below are relative to `source/com.decennium.foundation/` unless otherwise stated. Line anchors refer to the submitted source, not historical diagnostic-origin coordinates.

| Concern | Source inspected | Result |
|---|---|---|
| Distinct opt-in boundary | `Laboratory/Model/SourceCampfirePoison.cs:18`; `Runtime/Core/CampfirePoisonProfile.cs:18` | Initialization requires the fresh source Blessing profile. The distinct source125 fingerprint/envelope does not silently enroll older source factories. |
| Initial Watch only | `Laboratory/Model/SourceCampfirePoison.cs:92`; `Runtime/Core/SourcePoisonRecords.cs:14` | A new attempt requires clock zero, the selected site, finite supplies still available, no active attempt, and the actual bounded eligibility. The attempt records start zero/end 28800 rather than resetting the calendar. |
| Eligible secured staging phase | `Laboratory/Model/SourceCampfirePoison.cs:36`; `Laboratory/Model/SharedCommandAssessmentV1.cs:724` | Pre-entry admitted operations are preparation, its interruption, authorized advancement, and entry when no attempt is active. Other voluntary gameplay and nonlocal enemy commands are refused before their normal resolver. `InventoryCombat == false` alone is not treated as safety. |
| Enemy locality | `Runtime/Core/CampfirePoisonProfile.cs:28`; `Laboratory/Model/ConditionCombatPolicy.cs:41`; `Laboratory/Model/ObservationRules.cs:105`; `Laboratory/Model/ObservationGeometry.cs:193` | All ten actor records remain, but nonlocal enemies are excluded by explicit phase/locality checks from inspected sight/known-location/actor-to-actor line-of-effect paths and source discovery. Existing tactical coordinates do not themselves admit an enemy action or encounter interaction during preparation. |
| Pristine-only benefit | `Laboratory/Model/SourceCampfirePoison.cs:47` | The bounded eligibility rejects active encounter/travel, injured/temporary-HP/linked-injury/death/stability states, spent pools/Hit Dice, existing source activity histories and condition applications. Pre-entry command restriction and strict genesis/history validation constrain reachable preparation to the authored start; this is not a general arbitrary-state rest predicate. |
| Real physical claims | `Laboratory/Model/SourceCampfirePoison.cs:75`; `Laboratory/Model/SourceCampfirePoison.cs:145`; `Runtime/Core/CampfirePoisonProfile.cs:23`; `Laboratory/Model/PortableEquipment.cs:200` | The worker receives a real WorkLedger interval; the exact issued kit and three vials receive active-attempt claims through the shared pending-claim path, including descendant checks. They are not fictional resource quantities. New work-occupancy recognition is limited to the actual source125 attempt identity. |
| Food/water and finite supplies | `Laboratory/Model/SourceCampfirePoison.cs:59`; `Runtime/Core/CampfirePoisonProfile.cs:63` | The real owned/custodied accessible lots are checked separately from the actor-bound finite supplies fact. Completion records consume that fact once. No ration-to-poison conversion or per-eight-hour nutrition debit is added. This does not establish daily hydration or reagent quantity accounting. |
| Clock, completion and output | `Laboratory/Model/SourceCampfirePoison.cs:107`; `Laboratory/Model/TestOnlySharedWorldPolicy.cs:531`; `Laboratory/Model/TestOnlySharedWorldPolicy.cs:872`; `Laboratory/Model/SourceCampfirePoison.cs:163` | Only authorized positive advancement with an active attempt, current access and endpoint at most 28800 is admitted. The actual shared clock reaches the due boundary. No dose appears until completed status; completion creates exactly the three selected recipes bound to actual kit/vials/attempt/cause/time. Each content mass is 1/50 pound. |
| Cancellation and later entry | `Runtime/Core/SourcePoisonRecords.cs:123`; `Laboratory/Model/SourceCampfirePoison.cs:163`; `Laboratory/Model/SharedWorldCombatPolicy.cs:258` | Zero-time cancellation releases claims and permits a fresh attempt ID. Elapsed interruption awards nothing and closes preparation. Entry is blocked during an active attempt, records its real command/revision/time, preserves calendar origin/cursor, and permanently closes this preparation window. |
| Current authority before retry | `Runtime/Core/Simulation.cs:1388`; `Runtime/Core/Simulation.cs:1704`; `Runtime/Core/Simulation.cs:1744` | Preparation/coating require current Thief control and actual inventory-owner permission. The dedicated clock principal and capability are checked. These checks precede matching-receipt recognition in admission and execution; retry is not a bypass. |
| Coating physical prerequisites | `Laboratory/Model/SourceCampfirePoison.cs:117` | A dose must be real and unconsumed in its accessible owned/custodied vial; weapon must be actual owned/custodied held source melee equipment with readiness and life-held-item consistency; one usable free hand and actual current-turn Bonus Action are required. Existing coating, pending decisions and storage/history bounds are explicit. |
| Restore provenance | `Runtime/Core/CampfirePoisonProfile.cs:48` | The inspected validator cross-links preparation status, actual worker occupancy, start/end receipts, exact output set, phase entry and coating receipts. Completed/restored state derives consumed supplies and beneficial completion from immutable attempt history rather than a resettable independent flag. |

## Test-source inspection

`Tests/EditMode/CampfirePoisonCases.cs:104` explicitly checks zero-dose genesis, initial nonlocal enemy visibility/command rejection, actual worker/kit/vial claims, entry refusal while active, zero-time cancel/fresh restart, elapsed interruption with no output/restart, partial preparation, exact 28800 clock/48000 cursor, unchanged RNG, exact three output/mass/provenance, no ration conversion or unrelated RP restoration, duplicate completion and strict restoration.

`Tests/EditMode/CampfirePoisonIntegrityCases.cs:14` checks preparation/coating authority both before execution and on matching retries, a revoked clock capability, exact owned physical hand restrictions, read-only discovery/query/assessment, ID conflict, strict restore, removal/backdating of preparation outputs, erased completion/coating provenance, invented phase entry, and older source factories remaining without the new envelope. These are test implementation observations; I did not execute those cases.

The internal visibility reflection probe is explicitly labeled as an owning component check. It is not evidence that every possible public presentation API has been exhaustively exercised for the staging phase. The bounded profile still intentionally retains all ten records; this review does not demand erasing the retained authored staging data.

## Retained limits

- One eligible initial scheduled Watch; no elapsed interruption restart or later beneficial rest is authorized by this implementation.
- Finite ordinary-supplies availability is the agreed bounded profile fact; its quantitative reagent system remains unresolved.
- Preparation does not add general HP, RP, Conviction, Hit Dice or other-class recovery.
- Supported initial preparation and encounter-entry histories are distinct from a complete encounter or from actual scouting/awareness/initiative.
- No broader acceptance follows from the reviewed code or the supplied passing-report claims.

## Fresh source pins

SHA256 values below identify the exact inspected extracted bytes. Integration/test files were inspected in relevant portions; these pins do not imply a full audit of every pre-existing line.

| File | SHA256 |
|---|---|
| `evidence/MODULE_DEFINITION.md` | `5f6f85e299d017cfb87e3870fe3f4b176c7a891ae0c217553c03f099817bd6f4` |
| `evidence/OPERATIONAL_DECISIONS.md` | `8f7454e9d626e68ea3ee9c7fa2c4b11efe194b1772e06fea3fbfff0832cce45d` |
| `source/com.decennium.foundation/Laboratory/Model/SourceCampfirePoison.cs` | `c99a1aacd8fc118d71a80eca3c6930e0a53a289273d53b1a2f25a69bd482eb64` |
| `source/com.decennium.foundation/Runtime/Core/CampfirePoisonProfile.cs` | `5f087c20b1409e5b2de8666cb48a1dcb65796b9abc9fb545c24ddf854eb48b6d` |
| `source/com.decennium.foundation/Runtime/Core/SourcePoisonRecords.cs` | `b01f20ae06f3fd52630cb8a3c60a3e32a3e1f4c5eea25b804a033ee545f9d566` |
| `source/com.decennium.foundation/Laboratory/Model/CampfireSourceScenario.cs` | `207134f97daaa958b1b0325291f419fd009c08bf0589ef13f8b9917a7afc52c4` |
| `source/com.decennium.foundation/Laboratory/Model/SharedCommandAssessmentV1.cs` | `7611e75d8b76465d49e5d8301fa69558bac64693f7b930905a5a51dfb95dac80` |
| `source/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs` | `d7d5bdf84521ae937f32fdf4ec99a71cff3ef9a33d9efebc95779e2ae57ebacc` |
| `source/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs` | `0d1751be6737e520281a09bab6640ae54a68067456260252d0da4b25587d4b56` |
| `source/com.decennium.foundation/Runtime/Core/Simulation.cs` | `544ade64796dc05cd160a5cb2cfba695ff64bdd3f5b04bf48885e895cf54203a` |
| `source/com.decennium.foundation/Laboratory/Model/PortableEquipment.cs` | `1e05e2004f97097fb1e7e3f005ae6b5e49ee5d3cb43b7e7817a27470bb8df512` |
| `source/com.decennium.foundation/Runtime/Core/PortableEquipmentRecords.cs` | `c9cc4c15042ee2e2e0e59a6904f70568d3832aa00dfd3bdb376e545f2edda305` |
| `source/com.decennium.foundation/Runtime/Core/WorldActivityRecord.cs` | `8903e1425d6145c79a8714053c16160a2f3406f8cbde5acf9daa12aad58c31a0` |
| `source/com.decennium.foundation/Laboratory/Model/ConditionCombatPolicy.cs` | `f1a34b73dd39814e62f3a38cff90679c0899668d053021ce7c2a1c406448d352` |
| `source/com.decennium.foundation/Laboratory/Model/ObservationGeometry.cs` | `eb2356708d8df3bedf9ee0e20c9f8adbc7d12d974ca46ba1bcce24b585155e74` |
| `source/com.decennium.foundation/Laboratory/Model/ObservationRules.cs` | `7633272b48c9e807cab3905bd5c389e5711ddf6916ea253b92e810ea14c9fab0` |
| `source/com.decennium.foundation/Tests/EditMode/CampfirePoisonCases.cs` | `32bfffb1d82d3baa098d2273948291a7f4e96125b1bb7e57c850b824bbe4928d` |
| `source/com.decennium.foundation/Tests/EditMode/CampfirePoisonIntegrityCases.cs` | `812d1b3fca769e9b1559bf20686833d8d0db5eb9414ab60b54a46784317ed722` |
