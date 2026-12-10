# Source126 persistence, authority and history review

Candidate: `eadfabe2db11f4158a3b19ea2fa76e4bed817d72`  
Reviewed predecessor binding: `31609f830063bcea1bb65451e97edeb481f8a8da`  
Review date: 2026-12-10

## Disposition

**No confirmed persistence, current-authority, or retained-history blocker found within this review.** This is a component source review for the parent's bounded final disposition, not a separate whole-module acceptance. Source126 remains movement-only Overwatch in the exposed TEST_ONLY arena. This review does not qualify ally-attack/reveal, full-fight, general history capacity, Unity, or production.

## Method and execution limits

I inspected the exact extracted candidate diff, the new Core profile, relevant shared Core and codec changes, source factory/command routing, current inventory-claim routing, canonical replay, and the new integrity and continuation test sources. I read the module definition, operational decisions and compatibility reuse disposition. Fresh SHA256 values for 19 inspected input files are provided in `persistence_review_pins.json`.

**No native test, compiler, DLL, provided script, bundle checkout, or Unity process was executed by this reviewer.** Test outcomes remain retained execution evidence supplied with the candidate. The parent review separately reconciles packet, Git and execution-report identities. I did not author or modify candidate implementation or tests.

## Inspected source conclusions

| Area | Exact source anchors | Conclusion |
|---|---|---|
| Explicit profile and grant | `Runtime/Core/CampfireOverwatchProfile.cs:14`, `:27`, `:84` | Profile selection requires actual Campfire genesis and the source126 prefix. Ownership binds the actual Soldier, source automatic grant, valid genesis grant provenance, actual crossbow and original Standard lot. It does not substitute the older selected-card Overwatch grant. |
| Wire isolation | `Runtime/Core/Simulation.cs:198`, `:412`; `Runtime/Core/CampfirePoisonProfile.cs:17`; `Runtime/Persistence/SnapshotCodec.cs:235`, `:292`, `:502`, `:540`, `:542` | Wire126 is a distinct dispatch over in-memory schema61, carries inherited source layers, and appends its explicit `0xD0` marker. Older wire branches retain their layouts. Decode rejects extra bytes and mismatched validated wire identity. Existing immutable Overwatch record layouts are reused. |
| Current authority before retries | `Runtime/Core/Simulation.cs:1558`, `:1588`, `:1711`, `:1733`, `:1753`; `Laboratory/Model/SharedToolRepair.cs:42`; `Runtime/Core/CampfireOverwatchProfile.cs:41` | Actor control and current inventory-owner claims run before receipt recognition on the relevant execution/read paths. New command claims include actual current crossbow/physical equipment/ammunition owners and the source Soldier owner. A historical accepted receipt does not exempt a later retry from those current permissions. |
| Exact command shape | `Runtime/Core/CampfireOverwatchProfile.cs:51`; `Runtime/Core/Simulation.cs:1390`; `Laboratory/Model/SourceCampfireOverwatch.cs:125` | The additional three command kinds are restricted to the actual Soldier and expected designation/response/rider payload shapes. Native constraints require actual pending identity, actual current turn, priority and usable payment/weapon state. |
| Retained payment and occurrence | `Runtime/Core/CampfireOverwatchProfile.cs:95`, `:110`, `:116`, `:123`, `:133`; `Runtime/Core/OverwatchExecutionRecords.cs:120` | Zones, completed movements, offers, accepted/declined receipts, attacks, current interval use and rider elections are joined. Accepted shots must use actual crossbow/Standard ammunition and d8 hit dice (two on critical). Per-interval accepted/declined usage must agree with retained shot state. |
| Source Aura and poison modifier history | `Runtime/Core/CampfireOverwatchProfile.cs:64`, `:144`; `Runtime/Core/SourceMeleeRecords.cs:209`; `Runtime/Core/SourcePoisonValidation.cs:112` | New Push and Overwatch tick Aura causes join actual retained attacks/receipts or periodic tick events. The Venombite next-save consumption extension accepts the new Push cause only through that exact source126 validator, retaining the target/revision relation. |
| Full strict replay | `Laboratory/Model/CampfireSourceScenario.cs:267`; `Laboratory/Model/TestOnlySharedWorldPolicy.cs:1531` | Source validation checks profile, actual receipt role/actor and admitted command history, then reconstructs from `Initial()` and byte-compares the entire encoded state. This is a necessary part of integrity; structural record validation alone is not represented as exhaustive provenance proof. |
| Compacted historical records | `Laboratory/Model/SharedOverwatchDesignation.cs:111`; `Runtime/Core/CampfireOverwatchProfile.cs:27`, `:64` | The current and immediately preceding intervals are retained; old designations/offers/rider choices are compacted together. Receipt/attack-based deterministic rider identities support those historical records, with full canonical replay checking the complete outcome. I found no new relaxation permitting a changed paid history to be accepted merely because an old choice was compacted. |
| Atomic failure and exact receipt | `Runtime/Core/Simulation.cs:1758` | Native work is performed against the copied candidate; failure does not install the candidate. The actual submitted receipt history is bound before validation. This review found no new profile-specific retry/payment bypass. |

All anchors above refer to current extracted candidate line numbers, not preserved native diagnostic source coordinates.

## Inspected test coverage

`Tests/EditMode/CampfireOverwatchIntegrityCases.cs:13` contains genuine source-loaded query/discovery purity, actual current actor/inventory authority, exact retry, pending response/rider, and refusal controls. The revoked-permission assertions occur after actual matching successful receipts. The detached dead-target and missing-owning-journal Staggered cases are correctly component/negative controls, not positive campaign histories.

The malformed-state case at `CampfireOverwatchIntegrityCases.cs:90` rejects nine material corruptions through decode plus `Simulation` strict history validation: missing offer, changed move target, missing zone, erased paid shot, refunded Reaction, refunded interval, missing pending rider, erased selected Bleed, and retained Bleed without the election. The helper rejects accidental byte-identical mutations and confirms the live valid session was not changed. It also checks old wire125 genesis bytes and rejects restoring126 through the125 factory.

`Tests/EditMode/CampfireOverwatchContinuationCases.cs:11` preserves a genuine completed-movement pending response and an actual post-hit pending rider. It restores the rider state, applies Snare/Bleed against two actual targets, and continues to the real periodic tick. These source assertions support the advertised pending-state coverage; I did not independently execute them or turn their retained PASS reports into fresh execution claims.

## Compatibility accounting

`evidence/support/COMPATIBILITY_REUSE_DISPOSITION.json` explicitly retains the 20 compatibility cases and 56 older-save byte paths on candidate4 (`run-20261210T143138587Z-fa0199d2`), not on final candidate5 (`run-20261210T144157652Z-f971d60e`). Its nine-file delta lists only Laboratory/test changes and states Core/Persistence compiler inputs are identical. This review's codec and Core conclusions are consistent with that declared reuse boundary. The final report must continue to disclose the earlier build identity; it must not state those checks were rerun on final DLLs or combine them into extra distinct cases.

The fresh 19-file pin list is an audit aid. It is not an independent proof of all740 compiler-input Git bindings, all older save bytes, or the complete source-difference archive; those belong to the parent evidence reconciliation.

## Carried limits

No confirmed blocker is raised by this component review. Retain the unavailable ally-attack/reveal trigger channels, static-only Staggered coverage, bounded current actors/loadout/arena, older-build compatibility attribution, and no fresh-runtime-execution disclaimer. Acceptance of these persistence and history changes does not complete Overwatch or the Campfire encounter.
