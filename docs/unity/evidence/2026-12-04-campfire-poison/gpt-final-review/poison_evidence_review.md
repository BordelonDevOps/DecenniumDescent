# Campfire poison retained-evidence review

Candidate: `67dc37f96fe6411e09d69b0e12a4dbd72bfb0ae8`  
Review date: 2026-12-10  
Disposition within this subreview: **No confirmed evidence-accounting blocker in the inspected scope.** This is an evidence subreview, not an independent runtime or overall module acceptance verdict.

## Inspection method and limits

I read the supplied summary, operational/module descriptions, terminal evidence, final and earlier execution reports, review addendum, selected test bodies, the candidate-3/final compiler archives, and actual retained final DLL and save payloads. I independently compared report inventories, test-name sets, source deltas, final DLL hashes and the five final saves. I did **not** compile, execute a DLL, invoke the save decoder, run tests, run supplied scripts, use Unity, or observe the prior execution processes. Exit information below is verified as retained, source-bound report/terminal content; it is not fresh reviewer execution. The parent review separately owns complete outer/inner manifest verification, Git/bundle verification, full source authority binding and runtime review.

The selected retained archive is `retained-evidence/retained-evidence-run-20261204T072250742Z-a93b4d4a.zip`, SHA256 `3f3b4a9eddf66b71a1ce3f5f7843db062dec8f961bde505e5d5114da288fec9d`. References to run files below are its actual `engine/artifacts/campfire-poison/` members. Copies under the documentation hierarchy were not counted as additional executions.

## Final-build accounting

The final build is `run-20261204T072250742Z-a93b4d4a`, with `inputs-20261204T072235998618Z/compiler-inputs.zip`. Its direct report states headless C# 9 compilation PASS, 732 compiler inputs and one passing case. That case is `campfire_poison_genuine_bloodleech_magic_cure_and_labeled_immunity_control`; it is counted once within the nine focused cases.

| Evidence | Actual retained result | Retained terminal |
|---|---|---|
| Final compile/direct case | Compilation PASS; 1/1 | `c16b02`, exit 0 |
| Final separate focused report | 8/8, disjoint from direct case | `c18559`, exit 0 |
| Final affected compatibility | 39/39 | `d3fc3c`, exit 0 |
| Earlier candidate-3 compatibility | 40/40; only one case relied on beyond final selection | `7c4786`, exit 0 |
| Final old-save codec check | 51/51 byte-equal | `de583a`, exit 0 |
| Final static package check | PASS, 18 checks | `a2986c`, exit 0 |
| Source binding verification | 34 compiled bindings plus 6 additional supplemental authorities, no reported mismatches | `84c24a`, exit 0 |

The final focused, compatibility and old-save reports contain the same full 732-entry source-hash array as the final direct build report. The final focused and compatibility reports pin the same four binaries. I rehashed their actual retained bytes:

| Assembly | Bytes | SHA256 |
|---|---:|---|
| Core | 1,983,488 | `ec23d5845963bed6aa4bda493c5e1a6c25f5f867a91f18a571ddc59414c772d6` |
| Persistence | 368,128 | `8b287bdd6d15fc66e402f8fc3164ca4d0b3374e94e2f2944ac7cc2df5fd27444` |
| LabModel | 4,438,016 | `f1684b9c3ed4986d3cb8eba6a549a1c2fe38aaaddeee4297fef18acaced873d8` |
| HeadlessTests | 4,706,816 | `1b807a35366cb353e7adf7bfd6aca66e5214e4575a3fb802be4d75a93334df70` |

The final static report is explicitly package-structure validation, not Unity import, compilation or release validation. Its 761 package assets/761 unique GUIDs are separate from 732 compiled C# inputs. The source-authority accounting is 34 compiled labels plus nine supplemental labels, three overlapping: six additional sources, not 43 distinct sources. The source review parent must judge the authority bytes themselves.

## Earlier-build compatibility reuse

The final compatibility case set is an exact 39-case subset of candidate 3's 40. The only case not executed on the final DLLs is:

`mgt03_long_rest_genuine_first_funding_and_paid_continuation`

Thus the accurate count is **39 final-source compatibility cases plus one explicitly retained earlier-build case: 40 distinct cases overall**. The 79 passing compatibility executions are overlapping runs, not 79 distinct cases or 40 cases on the final binaries.

I independently compared all members of candidate 3 and final compiler archives. Both contain 732 source entries; exactly these three differ:

- `Laboratory/Model/SharedTypedDamage.cs`
- `Tests/EditMode/CampfirePoisonMechanicalCases.cs`
- `Tests/EditMode/CampfirePoisonRecipeCases.cs`

The sole runtime delta replaces Ferry-only condition-prefix retention with `s.FerryWraith != null || CampfirePoisonProfile.IsSelected(s)`, and uses that boolean for the same retained prefix fields. `CampfirePoisonProfile.IsSelected` requires a non-null Campfire genesis and the poison-specific fingerprint. The retained older-rest test's unchanged factory is `ConnectedExpeditionSession.StartWithClericLongRest(...)`, not a source125 factory; the new conjunct remains false on that route. The two changed test files are poison-only test bodies, not the older-rest case or its helpers.

This is a concrete, bounded source basis for retaining the old result without rerunning that unchanged case. It is not proof that the final DLLs executed it, not blanket portability of candidate-3 results, and not permission to transfer any failed or changed poison test. The report preserves candidate 3's distinct DLL identities and lists all three changed sources. I found no evidence-accounting reason to require a broad unaffected regression rerun solely for this one reuse.

## Five-mode route and cure witness

I inspected `Tests/EditMode/CampfirePoisonContinuationCases.cs`, especially the actual route and the mode loop at lines 28–70. It first earns preparation and the adverse-ally injury/poison through commands, records a real partial-preparation checkpoint, pays the positive Rite cure, then continues a later attack using the remaining coating attempt. The route asserts actual weapon damage 5, Cleric HP 30, failed CON save with CON 3 plus qualified Faith 1 against DC 14, and no invented Sneak dice. The positive Rite assertion preserves original base gain 5, the exact ended Poisoned component, capped Radiance extra gain 0, real RP expenditure and the surviving coating identity.

The mode loop executes fresh, restored zero-dose genesis, restored actual partial preparation, exact retry after every command, and restore after every command. It compares canonical bytes for each result. The restored-partial mode deliberately executes only the suffix after its genuine prefix; this is one 41-command history represented in five complete modes, not five unrelated 41-command campaigns or 205 new distinct commands.

I independently read all five `campfire-poison-path-{0..4}.ddsave` payloads. Each is **128,063 bytes** with SHA256:

`b57cfef3ae8436f749aa3d4b3c0194f2eea013bc30d4eaea6fed417c4dcef706`

The retained path report states 41 commands. It agrees with the test's written command-count output and these actual final save payloads. I did not decode or replay them in this review.

The separate `campfire_poison_genuine_zero_gain_invocation_and_rite_distinction` body continues the earned Venombite checkpoint through actual LoH 4 plus Mercy 1 to restore full HP while Poisoned remains. It then branches from that same genuine checkpoint: paid Invocation cures with zero primary gain; paid zero-gain Rite and the no-cure election preserve Poisoned until actual expiry. This case is present and passing in the final focused report. These assertions support closure of the previously required genuine poison-to-Cleric-cure witness within this finite source125 arena. They do not make the adverse ally attack intended encounter behavior.

## Older saves and original failures

The final old-save report is explicitly codec-only shape validation/re-encoding, **not fresh gameplay continuation**. It pins the final Core/Persistence hashes above, the final source array, 51 unique input paths and 51 equal original/re-encoded hashes. The wire distribution is: 29 ×4; 105 ×1; 114 ×1; 117 ×5; 118 ×5; 119 ×10; and 120/121/122/123/124 ×5 each. The five route outputs are separately verified; no count of retained save artifacts is interpreted as a campaign count.

All five candidates remain separately represented:

| Candidate/run suffix | Retained status and reason |
|---|---|
| 1 `065958742Z-dd4eef8f` | Compilation FAIL, 0 tests; direct internal `CanSee` access; no passing Tests DLL claim |
| 2 `070230656Z-9ffbde35` | Compilation PASS, direct case 0/1; actual BeginPoisonPreparation refused InvalidResult; missing shared work attribution |
| 3 `070858948Z-a2a4bbda` | Direct PASS; focused 4/8, with Bloodleech owning-condition prefix failure and three out-of-range initial Mercy setup failures; compatibility 40/40 separate |
| 4 `071617605Z-1dcdaf37` | Direct immunity-control case 0/1; three recipe cases PASS separately; detached control edited wrong owning representation |
| 5 `072250742Z-a93b4d4a` | Final direct 1/1 plus separate focused 8/8 and compatibility 39/39 |

The final qualification review addendum explicitly acknowledges the earlier review's missed Mercy geometry and immunity-control setup mistakes, as well as its contributor authorship limits. It does not claim independent test execution. The journal immunity manipulation remains labeled detached/mechanical despite occurring after a genuine prefix. The packet's stated corrected-source qualification does not erase these earlier failures.

## Selected audit pins

| Retained report | SHA256 |
|---|---|
| Final direct `results.json` | `5b65d90322a88bbaff2d0a2b38a3294d3bb3a952777413acc937b368551a74ca` |
| Final focused `focused-20261204T072412677Z/results.json` | `9d2e69eb8227dd54c4a89a24d69fcf4ec6c204532459bf72792de71a703fff38` |
| Final compatibility `compatibility-20261204T072412702Z/results.json` | `d33e7a3d38e2cd1f2deebe893efa1074daaa8b2653a0d46063ce79ae26a74df0` |
| Earlier candidate-3 compatibility | `03ac0b79e59177ca6e26f68e7d05495db6bffaac05ee6e34ea17e00d5308dc40` |
| Final old-save compatibility | `aca4ac64eea8a087b2966bbb3765a4efefee138d61ece72ef35ce6b379d5fbbd` |
| Final static report | `2a47ab222846be86d4f3bf289aa7bac90fce6718764391ff0043e34b410a3b1d` |
| Final compiler-input archive | `26da5f8cbca7cace4086d575190f749bdbc38b509f2f27343986e2892c610f08` |

## Carried limits

No fresh reviewer execution, full regression, Unity Editor/Play Mode/player build, general rest, later preparation restart, quantified reagent economy, projectile poison, arbitrary recipient/weapon/profile generalization, complete encounter, history capacity qualification, or production/whole-engine acceptance follows from these reports. Mechanical immunity/arranged-condition controls retain their labels. The 77 final and 126 earlier-candidate save-artifact entries in the summary include checkpoints/control/compatibility material, not that many genuine campaigns. Broader source correctness and final bounded acceptance remain the parent review's responsibility.
