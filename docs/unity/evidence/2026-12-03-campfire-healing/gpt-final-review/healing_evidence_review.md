# Campfire Healing evidence and test-source review

Disposition: **NO CONFIRMED EVIDENCE BLOCKER IN THE BOUNDED INCREMENT**.

Implementation under review: `1d9144ddef41a23f6eb5232e3068beebf651d05f`; published prerequisite `5ba741f7a20416004012f4b72d3caed50b66a65f`. This report independently inspects supplied artifacts and test source; it does not execute the compiler, gameplay DLLs, tests, codec or Unity. Fresh work here consists of Python byte/hash/JSON/ZIP verification and a limited source-derived binary-header/receipt parser. Git-object verification is separately assigned to the parent reviewer.

## Artifact verification

- Final compiler archive contains exactly 673 unique files. Every member size/SHA256 agrees with the final raw inventory; final compilation, focused and compatibility report source-hash lists independently match all 673 entries.
- Actual four supplied DLL bytes match both selected execution reports and qualification summary. Core `480bfacf6eb88d78e6761e28a5bbf4bb989019f09a1c42848cfcb14282987035`; Persistence `701597414210d03e6b87a5b9bc8acf94e1904e32a3941f6a8614a43d49b82fe7`; LabModel `7ec43ab75a4cf2c7eb66db5e286c5b446d1faf2f8c3a5675c87a5a59a52af2f3`; HeadlessTests `2837c4fb1d16b2383a1cde02a7d01ffa304765b93a89b2d0945fac4d07b9f855`.
- The final focused report has 11 unique passing names. Compatibility has 54 unique passing names, disjoint from those 11. Each report exactly matches its `started.json` selected list and incremental `cases.jsonl` result rows. Both started reports pin the included `Run-Focused.ps1` bytes. The direct compilation case is already one of the 11 and is not a twelfth distinct case.
- Final run: `run-20261204T013340542Z-c9eb9eb4`. Retained structured terminal evidence records exit0 for final compilation/direct, focused, compatibility, package validation and old-save codec checking. I did not witness or rerun these original processes. The retained reports agree with those terminal records. Core compilation log contains an informational CS9236 lambda-binding diagnostic, not an error; the other three logs are empty.
- All 295 selected save-artifact sizes/hashes match supplied bytes: 284 belong to affected compatibility and 11 to new focused cases. This is not 295 genuine histories; earlier-profile and negative-control artifacts are present and correctly limited.
- Sixteen separate accepted input saves match their original hashes and recorded re-encoding hashes: five wire117, five wire118, four wire29, one105, one114. `Check-LegacySaves.ps1` correctly describes this as codec shape/byte compatibility, not newly executing all historical campaigns.
- All 34 supplied authority copies match their source-binding expected hashes. This checks packet bytes against the declared hashes, not independent remote publication.
- Reviewed source pins from the three retained reviews match the final extracted source: 10 root-integration rows,18 Core rows and17 effects rows. Two additional effects rows concern noncompiler supporting sources. Reviewer contribution/execution limits are explicitly retained; I have not converted the earlier reviews into final runtime execution.

## Five-mode execution evidence

For each scenario, all five supplied final save files are byte-for-byte identical, not merely equal after normalization:

| Scenario | Files | Bytes each | SHA256 |
|---|---:|---:|---|
| Dying recovery | 5 | 141840 | `e714b610f3d4d1fc3ab53cf48ef05d2347d8cca52f0a357f81f14304eeed2e75` |
| Stable recovery | 5 | 141668 | `3a7254988553b5cbce6275a60c0d9356985445df40bd70f84279e900eac235fc` |

A limited parser independently derived from `SnapshotCodec.cs:34–47` reads wire119, ten actor records, revision138 and138 receipts with contiguous revisions1..138 in each scenario. The embedded SHA256 checksum matches. The final three receipts are standing, actual longsword pickup, and actual melee attack. This parser does not substitute for semantic full-snapshot decoding or strict replay.

`CampfireHealingContinuationCases.cs:30–93` actually constructs the injury route from the fresh selected factory, invokes native Heavy Blow and pending KO choice, and runs five modes: fresh; restored genesis; restored genuine pending knockout; exact retry after every command; restore after every command. Assertions require actual Dying death-save processing or Stable state, no unconscious-owner Mercy softlock, paid Rite revival, unchanged Wounds/Prone/dropped-weapon obligations, then standing/pickup/continued melee. Expected final canonical bytes are compared in each mode. The 138 count is also independently corroborated by retained receipt headers; the source minimum-count assertion alone is looser (`>=49`).

The packet does not include the generated five-path summary text; it includes the passing case report, exact test source, ten actual final saves and their receipts, which provide the substantive evidence above. This omission does not contradict or block the bounded claim.

## Meaningful focused assertions inspected

- `CampfireHealingCases.cs:24–37,94–134`: owning query/assessment purity, exact one Action/two RP cost, actual native injury and shared d8+4 result, original RNG progression, three separate riders, no extra resource spending or manufactured Bishop history, authority before retries, conflict denial and strict restored continuation.
- `CampfireHealingCases.cs:136–169`: four genuinely paid full-health Rites reduce RP9→1 with no positive-gain riders; positive-base capped healing consumes a retained zero-gain Mercy record and survives strict restore.
- `CampfireHealingCases.cs:171–216`: real selected recipient at/away from Mercy radius; genuine movement and OA declines; own-heal; actual20ft Rite while15ft Faith is unqualified. No beyond30ft positive/negative execution is represented.
- `CampfireHealingContinuationCases.cs:95–134`: no genesis selection; genuine pending owner start; pure zero-to-three selection discovery; wrong authority and hostile target denial; zero-cost empty choice; exact retry/conflict/revocation; later actual round; unchanged117/118 factory behavior.
- `CampfireHealingIntegrityCases.cs`: seven labeled malformed inputs (die/RP/consumption deletion/round/pending deletion/invented start/pending round) must fail encode or strict selected Simulation restoration; genuine live state must remain unchanged. Genuine self Rite then five movement steps and actual OA decline preserves the consumed ledger through15ft exit/5ft reentry and strict restore. It does not execute a second paid Rite that turn.
- `CampfireHealingMechanicalCases.cs`: named Frightened/Poisoned, suppressed/protected/other conditions, capped cure, separate Corrupted adjustment and six necrotic damage controls are clearly arranged component inputs. The cure path calls the actual selected resolver over a copied state, checks real payment and source-qualified cure behavior, but never labels that edited state a supported earned campaign. Necrotic controls verify competing Shield Trained DR, resistance rounding, once-per-round consumption and independent healing/damage allowances, without asserting a genuine necrotic producer.

## Preserved failures and limits

The first package GUID failure, first compiled candidate0/1 and focused0/10, and second candidate focused9/11 are retained as failures. The final raw source archive differs from candidate02 only in `CampfireHealingIntegrityCases.cs` and `CampfireHealingMechanicalCases.cs`; all other671 inputs match. Final results are actually rerun, not transferred. The optional final blank-line whitespace issue has no semantic test/runtime effect and is left in the tested source.

There is no claimed fresh1813-case full regression, Unity compilation/execution/build, all-profile equivalence, actual beyond30ft control, second same-turn paid Rite, source-built Ground, genuine condition/necrotic producer or full-fight qualification. Immunity/stronger-than1 DR branches are not new positive native gameplay witnesses in these six necrotic controls. Genuine Thief preparation/poison→Cleric cure remains an explicit later requirement, with other producer gaps retained.

Overall, the retained evidence supports bounded source-healing/Mercy qualification as reported. This evidence review supplies no whole-engine, whole-class, full-fight or Unity acceptance.

## File pins inspected

- `CampfireHealingCases.cs`: `ab48a7b2cc91c9cf47633247b64907c20a0b798aca9601944061bda824589ec9`.
- `CampfireHealingContinuationCases.cs`: `9241b95bcc068a61f28e4c35faed28eeb8c6e8cc5dff05fa308097e369dbaccc`.
- `CampfireHealingIntegrityCases.cs`: `08e28293664405c7a4d321016ae9ed5aa2a0154a9b9590d5e8949538edda1a4d`.
- `CampfireHealingMechanicalCases.cs`: `b6b76745dcac3d5a97817bc4bfa9cff455913df3595611699512f642beffd7d0`.
- `evidence/README.md`: `af22a57f4bff2258e87dade3c3b766957f3905a21202ee3b9e9c4a015c7317ba`.
- `evidence/MODULE_DEFINITION.md`: `f3c438e4f4aed575e760beb1ce516051a0f6522f645c5f7e770151ddb28ef353`.
- `evidence/GPT_SOURCE_API_CONCURRENCE.json`: `4ada5c10c5bb42a2d2bdc075e2beeab9f4b384417990d77074743b2d4d037de9`.
- `evidence/QUALIFICATION_SUMMARY.json`: `295d3d2a872619a3a81a2d469a7250a639243325be3d06488b42694c1ff8b24b`.
- `evidence/TERMINAL_EVIDENCE.json`: `81d356e75dcfe8749b214fc1c9efe80d86f5f7d7b9f2b3e1cabf9a8a486c0999`.
