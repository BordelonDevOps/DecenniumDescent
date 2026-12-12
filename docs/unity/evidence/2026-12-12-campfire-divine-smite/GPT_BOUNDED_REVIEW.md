# Campfire Divine Smite — bounded source and evidence review

Reviewed candidate: `99ea180e34f883fbf3620a4433ccc53ce9aca505`.
Accepted predecessor: `e030dec0b7420ecf466b188316df7b035de5aca0`.
Review date: 2026-12-12.
Contract: eac2502e-65ea-59f2-bca5-6a17ab05732c and activity clarification87125da6-ace5-5cae-8df5-b1abc5c8472f.

**Disposition: REVIEW COMPLETE — NO ADDITIONAL BLOCKER FOUND; FINAL MODULE ACCEPTANCE OPEN PENDING STANDALONE INTERACTIVE SMOKE.**

This is an actual read-only review of the candidate code and retained evidence, not a fresh execution claim. Native and Editor findings below are complete for this bounded review. No concrete source, authority, resource, persistence or presentation defect requiring correction was found. The already-declared standalone interaction check remains open. This response does not authorize starting Feint or claim full Campfire completion.

## Source findings

- Divine Smite is owned by the actual source-built Cleric through the selected card. Its native admission checks current turn, pending choices, condition/body availability, actual Action, finite Conviction, local enemy, perception, known location, line of effect and60ft cap. Assessment uses legality queries without attack/damage RNG.
- The ranged nonweapon completion is implemented. The close-hostile test uses the hostile seeing the Cleric. Prone, Dodge and applicable condition modifiers use the owning ranged calculation. No weapon/ammunition/focus/free-hand condition, Aggressive weapon bonus, Focused spell bonus, Paladin offer or ordinary spell cost was introduced.
- Actual resolution pays Action and Conviction1 on a committed miss as well as a hit. It records one attack, one/two d8 plus actual WIS effect modifier, one owned radiant defense result and one life/Wound event. Applicable Aura/poison saving-throw modifiers, zero-HP/death and held-item consequences retain the actual new attack cause. Ranged ordinary outcome supplies no elective knockout.
- The shared Conviction validator merges Smite1 and Invocation2 debits chronologically and validates each before/after value against the same finite resource. The old Invocation-only formulas remain selected for older profiles.
- Each paid Smite has an immutable own-turn MagicalClassAbility record joined to its command, receipt revision, clock and SpellTurnIdentity. Global casting arrays remain empty; Paladin strain stays separate. This implements activity provenance, not a positive-strain Cleric cooling consumer.
- Wire132/D6 extends the inherited131/D5 envelope. Existing source131 and older selectors/layouts remain. Strict source-host restoration validates control/principal/command kinds, replays the actual receipts and compares the entire canonical encoded state. Constructor checks and canonical replay have distinct jobs; the retained integrity tests do not claim exhaustive decoder fuzzing.
- The persistent owned UI card shows actual shared Conviction and availability, and enemy targeting selects a fresh native-admitted command. Accepted cancellation of previous aim/navigation remains. Feedback consumes the new native attack/life record, displays genuine miss/critical/radiant outcomes, accounts for HP/TEMP once and clears rather than replays effects on state replacement. The new game selects132 with a distinct save filename; loading an older save retains its original profile.

Primary implementation inspected includes SourceCampfireDivineSmite, CampfireDivineSmiteProfile, SourceDivineSmiteRecords/Codec, Invocation profile changes, SharedTypedDamage, Simulation/schema/dispatch, tactical/Aura/poison joins, the source session/catalog and the changed Unity targeting/feedback/view files. Relevant existing ranged, condition, life, restoration and source-grant context was also inspected.

## Independent identity and retention checks

The reviewer retrieved70 exact changed files from the candidate Git objects. The three submitted archives pass CRC checks and match their committed delivery hashes:

| Archive | Bytes | SHA256 |
|---|---:|---|
| CHANGED_AND_PRESENTATION_SOURCE.zip |220781|c23e6b2d95234b85cca49eefbbb7219c30d88a88dbd5480dea6f3215dc7ef7ad|
| NATIVE_EVIDENCE.zip |14748898|20e4143a76c9a5cd461663985864f0a3d7124016dfed55c7a42cad8c81d6202c|
| UNITY_EVIDENCE.zip |3222137|a95f0adcddef634cfd780dafaeae7dfdbb686c34ee89ab2524c8fd3383ec8676|

- All27 delivery-manifest payload bindings and137 native-artifact bindings matched available bytes.
- All55 source/presentation manifest paths matched their hashes; unchanged context was checked against the exact candidate Git blobs where necessary.
- Both nested input archives pass CRC. All765 final compiler-input hashes match their archived bytes and the exact candidate Git blob identities.
- Initial and final source sets have identical membership and differ only in CampfireDivineSmiteCases.cs and CampfireDivineSmiteIntegrityCases.cs. All three runtime DLL pairs are byte-identical. The final Tests DLL is distinct and is not relabeled as the original build.
- The reported9 Unity assembly source inventories contain551 entries; their source hashes match the candidate bytes. This checks the recorded source bindings, not an independent Unity compilation or a new inspection of a running Editor.

## Retained execution evidence

| Evidence | Reviewed result and attribution |
|---|---|
| Final focused selection |7 distinct groups PASS, actual retained exit0, final Tests DLL plus the three unchanged runtime DLLs. The direct group is included, not additional.|
| Affected selection |10 groups PASS on the earlier Tests DLL with those same three runtime DLLs; this attribution is preserved.|
| Older source131 inputs |3 actual prior saves passed codec and strict-host roundtrip unchanged on the retained runtime.|
| Invocation-first route |93 commands in each of5 modes; all terminal saves132190bytes, SHA256 `9e28159ec50248d78a8a250bf69e918ea1e1ebaeb64382a04c261c4271877a7f`.|
| Smite-first route |93 commands in each of5 modes; all terminal saves132186bytes, SHA256 `67191d831bd6295a3c1411cde86ea7ebb80fd580f95dc7ff7392be8d5c0f5dee`.|
| Unity public View |54 retained checks: paid hit/miss/critical, targeting/cancellation, finite exhaustion, native equality and save/restore. Explicit-seed controls are distinguished from fixed-seed public Save/Load.|
| Inherited Unity checks |Source132 fire101 checks; source128 target-intent19 checks, accurately identified as different profile evidence.|
| Separate Editor mouse witness |Retained readback reports one UseDivineSmite, Deep Dwarf1 HP loss5, Conviction5→4 and exact equality with independent same-command native execution. Physical mouse operation is the operator's observed report; the reviewer inspected its source/readback/screenshot rather than witnessing that interaction live.|
| Player build |Recorded Succeeded,0errors/0warnings,191948099 reported bytes, with binary inventory. Launch is reported; standalone interaction remains unperformed/pending in this submission.|

The connected paths actually mix three Smite expenditures with one Invocation expenditure, check intermediate balances/exhaustion and use all five declared continuation modes. Separate genuine evidence covers five-Smite exhaustion and earned Sniper injuries followed by Divine Smite's actual zero-HP/Wound/death/drop outcome with its new cause identity. Source inspection agrees with those report meanings.

Original runner/test failures, the two test-only corrections and independent-review authorship limits remain retained. No passing result was silently promoted across changed runtime bytes. The critical screenshot was inspected and visibly shows orange CRITICAL/HP feedback with the RADIANT caption and current Conviction.

## Remaining check for final acceptance

After the owner handles the Windows prompt, complete a small interactive smoke on the exact inventoried Development Player: select the Cleric on a lawful turn, select Divine Smite, click a real enemy, observe one native-paid action/outcome and correct Conviction/feedback, then verify save/load/continued interaction without duplicate effects. Retain the actual build identity and observations. A Player hit is sufficient for this smoke; the already-reviewed native/Editor critical and miss cases do not need to be recreated solely to duplicate coverage.

This is the existing delivery requirement, not a new native prerequisite or a requirement to grant firewall/network permissions. If tested code and build bytes remain unchanged, no broad native rerun or restart of accepted qualifications is indicated. Submit the bounded Player evidence for final closure. If that smoke finds a defect, review the actual correction and affected checks.

## Limits retained

Positive Cleric Dissonance remains unreachable. Paid activity attribution plus zero→zero End/persistence does not prove positive-strain idle-cooling suppression. Range/cover/defense and unsupported-condition controls remain explicitly mechanical. Unity NUnit Edit Mode was not run. No source129/130 activation, new recovery/generator, complete kit, approach/initiative, complete fight/closure, production or whole-engine acceptance is inferred. Feint remains the following dependency after actual bounded module acceptance.

The reviewer performed source/diff/test-body inspection, report/terminal reconciliation, archive/hash/Git-blob checks and screenshot inspection. No supplied script, C# assembly, gameplay test, Unity Editor or Windows Player was executed by the reviewer. No original evidence, repository source or acceptance record was modified.
