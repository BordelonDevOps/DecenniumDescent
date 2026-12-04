# Merciful Smite 123 — retained-evidence and test-source review

**Disposition: NO CONFIRMED EVIDENCE BLOCKER IN THE BOUNDED INCREMENT.**

Candidate `c31870916b2f1aba9b601805fe55840341edb688`; published predecessor `32f7b616f8bbaa53c9f6fa89ca935f6f581885d2`; final build `run-20261204T050633808Z-7546f5e1`.

This reviewer inspected the initial documents, module/concurrence, three static reviews, all four new test sources and relevant shared helpers, compiler inventories/archives, binaries, individual execution records, retained terminal observations and actual save artifacts. Fresh actions were limited to JSON/ZIP/hash/diff/header checks. No supplied script, C# build, DLL, gameplay/test, semantic native decoder or replay was executed. The main reviewer owns the separate raw-Git/authority/outer-manifest and runtime-mechanics audits.

## Exact candidates and correction history

All three compiler archives contain exactly708 distinct inputs with valid CRCs and exact agreement with every corresponding source-inventory size and SHA256:

| Freeze | Archive SHA256 | Retained result |
| --- | --- | --- |
| `inputs-20261204T045647210522Z` | `a317f937d00da2cad17de2fc647fd550ef331dbbd036e0b79eafd349fb805437` | Test compilation FAIL, 0/0 executed tests, exit1 |
| `inputs-20261204T045849538308Z` | `adb464017f63a199eee94ea6ccf76e6b92cb7d4a88d8405724137d32ec3c4935` | Direct1/1, focused6/7 with integrity FAIL, compatibility20/20 |
| `inputs-20261204T050620813037Z` | `0a5bf0882db38afe56e0d98e66d7134157b3c430394320424b9f2ad9d7cf04df` | Fresh final compilation/direct/focused/compatibility PASS |

The first-to-second archive changes only `CampfireSmiteCases.cs`, replacing the nonexistent `CombatAttackRoll.Natural` accessor with actual `Selected`. The second-to-final changes only `CampfireSmiteIntegrityCases.cs`: correcting the supposed radiant-history removal to remove the actual nested paid `CombatDamageRoll.Smite` component and adding an explicit guard against byte-identical malformed controls. **All runtime inputs are byte-identical across the three archives.** This does not transfer earlier passes: the final candidate independently reran all selected tests.

The failed compile report correctly records zero tests and omits normal post-compilation source-hash results; its separate frozen inventory/archive, compiler error and exit1 remain retained. The second candidate's reports bind its own708-input inventory. Its focused failure is preserved as FAIL6/7 and actual exit1, with the original message about the intended removal being accepted. Its earlier20/20 compatibility pass remains separate. All33 separately retained earlier-candidate save artifacts match their listed lengths/hashes.

The final negative helper's no-op assertion sits outside the narrow `ArgumentException`/`InvalidDataException` catches; a byte-identical control cannot be counted as rejection. The corrected mutation reconstructs a structurally ordinary weapon-only damage record and replaces the actual matching nested attack. It no longer edits an unrelated global typed-damage collection. The final retained integrity summary lists eleven rejected controls including this exact nested-record removal.

## Final binary and execution binding

All final assembly bytes match the summary and both final worker report/start records:

| Assembly | Bytes | SHA256 |
| --- | ---: | --- |
| Core | 1,887,744 | `5c7ae7e630055ad1f31c26c2cd9f56240e44a9a0b437a8684d2a5282b47c9e73` |
| Persistence | 355,328 | `68be026945d284062e72157524fc1084df5e1c626cd126ddbc74d146e6ae64bf` |
| LabModel | 4,375,552 | `a882180e65b6f108e8057bb717ee438a5dd5c6eae949225196978f679bd5cd79` |
| HeadlessTests | 4,616,192 | `e468692c0af877030f2137dcdca5a14d513a7cbea998cd58f26917fb911df4ac` |

Every final direct/focused/compatibility source-hash list agrees with the final708-input archive. Focused and compatibility selections exactly match `started.json`, `cases.jsonl` and `results.json`; runner hashes match the supplied `Run-Focused.ps1` without executing it. The seven focused and twenty compatibility names are disjoint: **27 distinct selected cases**. The direct case is included in the seven, not an additional eighth.

| Selection | Result | Retained terminal |
| --- | --- | --- |
| Direct build case | 1/1 PASS | `c96dec`, exit0 |
| Focused | 7/7 PASS | `6e9770`, exit0 |
| Affected compatibility | 20/20 PASS | `e6b175`, exit0 |
| Older save-byte verification | 41/41 PASS | `5b3822`, exit0 |
| Static package | PASS | `c51791`, exit0 |
| Authority binding checks | 34 compiled +3 supplemental PASS | `9cc18d`, exit0 |

Final focused completion is `2026-12-04T05:08:27.3589143Z`; compatibility completion is `05:09:04.7127350Z`. These are actual retained terminal reports, not running snapshots or newly witnessed processes. The Core compile log contains informational `CS9236` for an existing `SourceMeleeRecords` lambda; the other final logs are empty. No performance result is inferred from that diagnostic.

## Saves and five complete modes

All **33 final save artifacts** match exact recorded lengths/hashes:10 focused and23 compatibility outputs. All44 indexed retained reports/logs/control texts also match. These are not33 independent campaign histories.

The five complete final saves are byte-identical: **136,513 bytes**, SHA256 `02c3d189b1781c56117d192510d04f93318970b5dab98f77c4809df6d79f7cbb`. Independent bounded binary parsing verifies DDF1/wire123, ten actors, revision80, exactly80 contiguous receipt revisions and valid trailing SHA256 payload checksums in each file. This is structural corroboration, not native reachability execution.

The source test actually implements fresh genesis, strict-restored genesis, restoration at the genuine pending-hit checkpoint, exact retry after every command, and restore after every command. Each compares its final canonical bytes against the completed original route. That route earns two injuries through real Heavy Blows, executes a normal paid Smite and three-recipient allocation, executes a real same-round Cleric Rite, then a later critical paid Smite, positive capped allocation/zero extra Mercy, RP exhaustion and another actual attack. No injury/resource state or extra Action is fabricated in this route.

All **41 accepted older input files** match their declared original/current-codec hashes, lengths and wire headers. Distribution:105×1,114×1,29×4,117×5,118×5,119×10,120×5,121×5,122×5. The five122 inputs are distinct retained Dying-route path identities with equal bytes, correctly kept as five inputs. Retained codec byte equality is not a new execution of those older full campaigns. The new integrity test also keeps factories117–122 separate and rejects adopting the123 history under them.

## Test meaning and coverage boundaries

1. **Actual normal/critical/decline and costs.** Six genuine combinations exercise natural18/20 with0/1/2RP elections. An actual hit offer retains the real selected attack roll and critical state, spent original Action, unchanged target HP and no early damage record. Decline creates no radiant component or healing choice. Paid paths independently calculate expected contiguous weapon/radiant dice, critical doubling, finite RP and final combined damage. Full-HP allocation creates no Mercy. Exact retry does not redraw or repay, and a further ordinary attack cannot use another Action. No spell strain or Lay on Hands pool is borrowed.
2. **Authority/discovery/atomic denials.** Pending election exposes exactly decline/1/2RP choices; actual queries and native assessments agree without mutation. Missing actor or weapon inventory authority rejects. Allocation requires authorized recipients and exact total positive shares; empty, partial and hostile allocations reject. Discovery enumerates the finite full-budget combinations and verifies unique command allocations. Current recipient/inventory authority remains checked before exact retries, and conflicting election/allocation payloads reject. Paid/allocation state restores byte-stably.
3. **Genuine complete continuation.** Actual seed selection chooses initial RNG inputs only. Two actual Heavy Blows create injuries, a normal Smite shares total3 among three recipients with a full-HP wasted share, and two independent Mercy bonuses follow positive base gains. Actual same-round Cleric Rite does not reset those allowances. Later critical2RP Smite rolls four d8 radiant dice; primary3 caps to2 and separately capped Mercy0 still consumes its allowance. After RP reaches0, the next actual attack settles without another paid offer.
4. **Composite KO and physical continuity.** Repeated actual weapon attacks set a target whose weapon-only component would not cross0HP; elected radiant causes the aggregate KO boundary. Pending KO retains unset actual attribution, original HP/held hammer and no healing allocation. Restored actual Stable/Dead elections preserve both dice components, settle actual radiant credit, set the native enemy outcome, drop its hammer and then allow full allocation. Exact retries and paired restored continuation remain byte-equal.
5. **Zero budget/off-turn exclusion.** A real radiant1 hit produces budget0, no healing choice and no Mercy. A genuine later own Paladin opportunity attack hits off-turn without creating level7 reactive Smite. Reopening the consumed earlier offer or inventing an election for that OA rejects. This is not evidence of a second eligible own-turn attack; the test explicitly preserves that limitation.
6. **Mechanical arithmetic/conditions.** Generic/type flat reductions, resistance/immunity, TempHP, overkill/prevention counters are constructed DTO controls, not new native creature histories. Corrupted is deliberately arranged after actual paid damage and passed to the component resolver, preserving the genuine original simulation. The actual Deep Dwarves have none of the invented defense grants. No genuine defense/condition producer is claimed.
7. **Eleven integrity controls.** Missing frozen offer, changed round, removed payment, RP refund, wrong payment predecessor, duplicate election, missing nested Smite/radiant total, removed allocation, partial allocation, erased Mercy and producer relabeling reject. Rejection may occur during construction/encoding or selected-policy restoration; the test does not claim every malformed record reached native replay. Its no-op guard prevents the previous false corruption from silently counting as a passing negative.

The successful-command helper verifies pure query/native assessment before commit and checks exact election/allocation costs. Rejected requests compare unchanged canonical bytes. These support the stated purity/atomicity evidence; they are not exhaustive transitive purity, observer noninterference or all-profile qualification.

## Independent-review status and carried limits

The supplied static reviews disclose component authorship and explicitly exclude self-authored areas from their independent verdicts. They record three pre-freeze corrections: source `paladin-oaths` binding, the actual query early-return cost path and actual RP storage. They do not claim execution. All33 reviewed C# file occurrences available in the compiler extraction match final source pins; metadata and external source decisions are covered by the main reviewer's broader binding audit.

No contradiction was found between the packet's bounded claims and its retained evidence. The full1,813 regression was not restarted. Positive generic/type defense, immunity, prevention and Corrupted combinations remain mechanical. No second own-turn Action, higher-level reactive Smite, additional selected consumer, full fight, encounter closure/withdrawal/history-capacity solution, ambush/initiative, Unity, production or whole-engine acceptance is established. Blessing's component binding and the genuine Thief poison→Cleric cure witness remain open as documented. Prior accepted qualification stays separate.
