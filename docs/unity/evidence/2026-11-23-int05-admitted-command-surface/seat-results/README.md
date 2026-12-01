# INT-05 seat submission results and receipt explanations

SubmitCommandV1 executes exactly once through the existing seat carrier and returns its exact legacy outcome, actual native and receipt revisions, authorized retained/current facts, and supported immediate clock, ledger and travel-edge observations. ExplainResultV1 revalidates the current seat and exact transaction grant before Core receipt recognition. It neither reassesses native eligibility nor replays or changes the original command revision. Original interval fields absent from saves are explicitly NotRetained where implemented. Duplicate requests report no new interval.

The existing fact-family dispatcher is extracted without changing its predicates or its assessment callers. Result projection runs in the native owning condition-read scope under the same session gate. An optional projection failure preserves actual commit/duplicate and receipt metadata. Historical receipt access does not restore a revoked seat or grant inventory/target visibility.

This is an incremental implementation: unimplemented interval fields are explicit ProjectionUnavailable defects. Actual cost is not inferred from a ledger difference across refreshes, and edge disappearance is not reported as native travel completion. No gameplay predicate, persistence format, RNG or production authority changes.

Candidate02 compiles619 sources with warnings as errors. Five distinct current cases plus package validation pass. Two new checks cover genuine106-command current/legacy parity, actual interval observations, immutable results, old-receipt explanation after state changes, duplicate avoidance, strict restore and deterministic quality continuation, authority-before-history, stale observations, conflicts and post-commit projection faults. Three unchanged affected checks pass both current and predecessor617-source builds; saved states are compared byte for byte by the collector.

Candidate01 failed compilation before discovering tests: the extracted dispatcher was declared static while four existing family projectors are instance methods. Candidate02 preserves their existing ownership by making only the dispatcher and its caller instance methods. Original failure, source inventories and reverse patches are retained. Independent static review scope and pins are in INDEPENDENT_REVIEW.json; it ran no tests.

## Remaining work

- Public seat and operator result/explanation endpoints are implemented incrementally. Trusted defender/automatic public results and console remain open.
- Immediate seat support currently covers authorized actual clocks, ledgers and surviving travel edges. Other registered per-family immediate fields explicitly report ProjectionUnavailable until implemented, including actual cost and native travel-completion events. This is not complete result coverage.
- Only actual Core preflight failure origins are captured; resolver/continuation/commit-validation origins remain required. No fresh assessment or token inference supplies an execution result.
- Detached read-publication fault injection is an infrastructure control, not a gameplay reachability claim.
- Predecessor comparison is bounded to three unchanged cases. Full final regression, five paths, all-profile/purity/performance qualification and final GPT acceptance remain open. No successor or Unity.
