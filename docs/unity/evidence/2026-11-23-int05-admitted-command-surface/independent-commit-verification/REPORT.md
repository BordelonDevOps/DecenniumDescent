# INT-05 exact-commit verification

Review date: November 30, 2026. Review scope: the four explicitly delivered commits in this visible Part 3 window, through `d8662837546adfa840d87823d790aeabfc948de7`. The question about including the entire earlier INT-05 history remains unanswered. Earlier INT-05 commits were consulted as dependencies, not comprehensively reviewed. This is an independent delivery verification, not final INT-05 module acceptance.

## Result

No implementation/claim discrepancy was found in the inspected changes or reproduced focused checks. Each exact revision compiled successfully and passed its one build case plus nine same-build focused cases and its package validation. All twelve reviewer commands (four build/test, four focused, four package) returned actual exit 0. These are 40 case executions across four builds, not 40 distinct test names.

| Exact commit | Changed files | Delivered behavior checked | Source files bound to retained and fresh build | Fresh execution | Package |
| --- | ---: | --- | ---: | --- | --- |
| `79faa9661c61f5a6dbc6b8e41b565d75108e8176` | 27 | SelectCombatStance and EncounterDash facts | 508 | 1 + 9 PASS | PASS |
| `33e22ff80d1ae68447f5b09ec491a06aa666f224` | 22 | EndRegularTurn and TearExposedSeal facts | 509 | 1 + 9 PASS | PASS |
| `2ffc66195f50e2f24a176329926eb9e4b3a9fd09` | 23 | AttackClub and AttackCreatureFeature facts | 511 | 1 + 9 PASS | PASS |
| `d8662837546adfa840d87823d790aeabfc948de7` | 16 | TacticalStep and RespondPress facts | 513 | 1 + 9 PASS | PASS |

The exact parent chain is f02ba53a → 79faa9661 → 33e22ff80 → 2ffc6619 → d8662837. Commits were retrieved from origin and inspected in separate detached worktrees. All four review worktrees remained clean. No source, acceptance record, backlog, branch, or remote was changed by this review.

## Inspection performed

- Read the actual diffs, scoped engineering instructions, current direction and INT-05 contract/acceptance precedence.
- Inspected assessment wrappers and the tactical, boundary, attack, DTO and test changes, including current rights, exact receipt joins, temporal distinctions, typed values, owning condition-read scope, immutable lists and conditional obligations.
- Independently verified every manifest-listed file hash (18 tactical, 14 boundary, 13 attack, 7 movement), source pin, metadata pin and dependency pin against exact Git blobs. Dependency pin counts were 25, 45, 50 and 55 respectively.
- Independently verified every retained final build and focused source hash against its exact commit: 508/508, 509/509, 511/511 and 513/513. The fresh compilations used these same source bytes; path-separator differences were normalized only for matching names.
- Reconciled ordered C# operation field arrays, normalized types/cardinality/temporal meaning, and source registry bindings: 40 definitions/63 references for stance+Dash; 84/113 for turn+seal; 78/156 for the two attacks; 72/141 for movement/Press (69 TacticalStep keys and 72 RespondPress keys). Each attack has 78 registered keys. Code/List condition representation follows the accepted normalization, not the historical raw CodeList label.
- Reproduced all reported unchanged-method comparisons: 16 tactical, 26 boundary, 32 attack and 44 movement. Native-origin comparisons used the pinned contract origin where specified. Other comparisons used the immediate parent. Whitespace and the documented public-to-private assessment renaming were normalized only where relevant.
- Git diffs contain no changes to Runtime/Core or Runtime/Persistence in these four increments. The inspected gameplay submission, mutation, permission and native policy methods remain unchanged. This supports the bounded unchanged-executor/save/rule claim; it is not full engine qualification.
- Reconstructed retained earlier source candidates from their reverse patches. Verified the tactical executed failure's 508 entries, boundary initial failure's 509 entries, and each of the attack initial, corrected-Club and initial-Sanctuary builds' 511 entries. No source-hash mismatch was found. The two tactical compiler failures have no complete emitted inventory, as their manifest explicitly states.

## Fresh execution performed

Used the repository's unchanged Test-Foundation.ps1 with C# 9, warnings as errors and the TEST_ONLY/HEADLESS_TESTS defines. Runtime: PowerShell 7.6.9 and .NET 10.0.14 on Linux. The producing reports used the same PowerShell/.NET version on Windows. Each build's nine focused names were taken from that revision's retained focused.json and executed against that fresh build's four loaded assemblies. Raw reports, exact case names, errors, source hashes and new assembly hashes are included under fresh/.

The reproduced cases exercise actual stance selection/expiry and restore, owning pending-decision separation, qualified companion Dash payment/history, real turn ending with owning conditions, actual physical seal tear/retry, Club hit/Press/expiry/later-turn history, saved Claw, Sanctuary pending-to-forgo/retarget and equality to the retained qualified outcome bytes. They also cover affected prior operator/defender reads, duplicate/stale/revoked access, read guards, owner/generation isolation and condition-scope cleanup. The attack cases' detached privacy/missing-record probes remain detached controls; they do not prove executable gameplay reachability.

The original scope correction is present: AttachTacticalFactsV1 enters ConditionResolutionScope.EnterRead inside the owning read context. End does not relabel old stance selection as its own history. Presence requires a matching own use receipt and named recharge; missing required recharge/activity records fail projection. Attack Press visibility does not acquire the physical weapon inventory permission. Missing attack history requires an exact Sanctuary admission before it can be classified as a blocked request. Protected target life remains withheld in technical fallback, and resolved Sanctuary target disclosure is separately evaluated from original target disclosure.

## Additional movement/Press delivery

The later `d8662837` delivery was inspected after the original three, preserving their verification. The claim of 16 files is exact. All five changed-source pins, two metadata pins and 55 dependency pins match (62 total); all 44 method comparisons match. The new movement projector runs before the shared attack projector, preserving the separate Press-specific lookup. No previous gameplay policy or persistence source is changed.

The fresh movement case proves actual public TacticalStep suspension for an opponent reaction, later completion through another principal, original geometry, native five-foot payment, withheld foreign resolving command identity, duplicate/stale/revoked controls and restore parity. The Press case uses the exact retained qualified pending save and executes both decline and follow on restored pairs. It verifies the child through ParentPressOffer and identifies the provoking move independently, preserves Reaction and ordinary movement, and checks actual Press entitlement use and deterministic continuation.

Source inspection confirms pending moves produce no paid-cost/terminal-result value. Accepted offers are not treated as proof of a child: the projector looks for an actual child and checks its kind/actor. Each disclosed causal command identity is obtained from a same-principal receipt. Repeated offer rows are filtered by permission before public ordinals are assigned. This inspection supports the implementation claim, but does not close the explicitly unexecuted Accepted-but-deferred, nested reaction/knockout, multiple-authorized-offer, replacement/expiry or wider privacy branches.

## Verification limits

This review verifies the bounded delivered increments, not every reachable state of INT-05. Existing open execution branches remain open: repeated nonempty life events/dying boundaries; actual named Presence recharge; positive/expired/replacement Dash locks; pending and later knockout choices; foreign resolving causes; actual weapon-custody changes and wider reachable privacy combinations. Other fact routes, complete feasibility/disclosure, discovery/choices, detailed results/console, final frozen full regression/five paths/performance and final module acceptance remain incomplete.

Original producing-machine DLLs and source ZIPs are described as locally retained and are not present in these pushed evidence directories. I therefore did not independently rehash those original binary/archive bytes or rerun the original DLL purity diagnostic. Its retained report states equal before/after canonical SHA-256 and 63 unavailable fields; source inspection and the retained failed-build source reconstruction support the described correction, but reading that report is not a fresh original-DLL execution. New builds and their new assembly hashes are included here, and are not presented as the original binaries. Likewise, the old process exits are retained report claims; the twelve new exit-0 results were observed directly.

No final frozen qualification was started or substituted, no prior accepted module was reopened, and no successor or Unity work was performed. This report introduces no approval gate.
