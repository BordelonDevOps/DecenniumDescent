# Soldier Sniper/ammunition evidence audit

**Result: PASS for the inspected evidence consistency and exact-source binding. No concrete evidence contradiction found.** This is a bounded archive/report audit, not a fresh native execution or final gameplay verdict.

Candidate: `run-20261203T192953559Z-a64e347d`. Commit: `1cf42894bb48cf39acaf8a6553c6ca612b65387e`.

## Independent checks performed

| Evidence | Audit result |
|---|---|
| Attached archive | 6,712,972 bytes; SHA256 `d1de2b80150529e398c6b23144658ef46b8db871c5c873ed7bf23edbd9a31b22`; 74 members. |
| Manifest | All 73 listed member hashes and sizes match actual archive bytes; extracted copies match. |
| Compiler inputs | All 643 nested source bytes match the final build inventory and extracted source. |
| Exact Git binding | Independently calculated Git blob identities for all 643 compiler inputs and 53 additional tracked packet files match the exact commit tree (696 identities). Of these, 637 locally available blob objects also match byte-for-byte. The partial clone lacked 59 objects; none was fetched or written. |
| Final binary identity | Four actual packaged assemblies match the qualification inventory. Focused, five-path and all four regression reports pin these same four DLL hashes and all 643 source hashes. |
| Focused execution evidence | 26 passing case rows: 16 non-isolated names and 10 explicitly isolated controls. |
| Full regression evidence | 1,813 unique passing rows, exact shards 454/453/453/453, no missing or duplicate names. Source registration reconstruction yields the identical set: 1,770 literal Add calls + 41 dictionary entries + two explicitly derived variants. Sorted-name modulo-four partition agrees with all shard selections. |
| Retained terminal observations | Four regression worker records report exit 0. Final report completion is `2026-12-03T22:13:25.7296004Z`. These are inspected historical observations, not terminals witnessed in this review. |
| Five paths | Native, typed, console, file-restore+typed and file-restore+console report 53 checks. Script inspection accounts for 9 checks per path plus four committed-state and four continued-state comparisons. All five archived continued saves are byte-identical: 16,661 bytes, SHA256 `d3609266c454fb44ee2f228fb823572b6706eb64703c85062468415783a0d500`. |
| Shot report | All paths agree: attack 18; d12 result 6; DEX 0; Bleed ammunition 3; Aggressive 2; initial piercing damage 11; one Action, one Bonus Action and one projectile. The continuation checks two actual future-start Bleed points. |
| Static package | Retained final report PASS and qualification/report/save pins match. |

The final build's one selected case also appears among the focused 26 and full 1,813. It is not additional distinct test coverage.

## Retained failures and superseded evidence

The earlier constructor setup failure, zero-test inaccessible-Fingerprint compilation failure, firing/Overwatch test failures, earlier passing candidates, and actual old-build four-way inventory-authority bypass reproduction remain separately identified. The superseded regression has explicit interruptions and no per-case terminal journal; directory creation is not counted as passing tests. No earlier result was needed to fill a missing final-candidate case.

The Windows long-path collection failure and its extended-path-only correction remain distinct. The correction reads the same previously produced save; it does not claim another native execution. Original pre-fix DLL bytes were not included, so the old-build bypass reproduction was checked as retained reports and pins, not independently rehashed or rerun.

## Inspection limits

No compilation, gameplay test, regression worker, Unity Editor, Play Mode or player build was run by this auditor. `FoundationCases.Names()` was not executed; its registration source was reconciled against all reported names. The source-proven dynamic two-case registration was resolved explicitly, not approximated by a regex-only case count.

Five-path coverage is the genuine existing Soldier-1 builder, authored Bleed stock, lawful preparation, one shot and two future starts. It does not establish the exact Campfire level-4 build, complete encounter, full acquisition route or every listed isolated boundary as a genuine producer.

The existing `engine/tools/ConnectedExpeditionV1.ps1` transport is hash-pinned by the five-path report but not contained in this packet; its exact Git object is available for the parent review. Remote ref, index and worktree cleanliness require the parent's separate inspection.

Machine-readable details: `evidence_audit.json`; prior candidate report classification: `prior_reports_audit.json`; exact registered/report name list: `regression_names.txt`.
