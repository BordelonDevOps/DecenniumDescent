# INT-05 observation increment verification

November 30, 2026. Exact commit `60ddf4adb530ff21ceb1d94d311c7df55cf2efd3`, immediate parent `ed6c4e758b7d07239c626f4f704f9e094d778e67`. Bounded independent review in the existing visible Part 3 window. This supplements prior reports without replacing them; earlier-history review scope remains unanswered.

## Result

No code/runtime discrepancy found in the inspected increment and reproduced checks. One historical evidence-pin distinction is recorded below: the static review's named-cases pin identifies the earlier focused list, not the currently committed list. The final manifest and qualified reports are consistent.

Fresh build **1/1 PASS**, same-binary focused **7/7 PASS**, package **PASS**, with all three actual process exits **0**. These are eight passing cases on this fresh build. All processes started with `POWERSHELL_TELEMETRY_OPTOUT=1`; no telemetry rejection occurred in this review. PowerShell 7.6.9 / .NET 10.0.14 and repository C# 9 headless settings were used. Fresh reports and the four freshly checked DLL hashes are included; producer binaries are not substituted for them.

## Actual inspection and binding

- Fetched exact commit from origin/Engine; parent verified. Exactly 51 changed files. Separate detached review checkout remained tracked-clean. No project source, acceptance, backlog, branch or remote was changed.
- Verified all 20 manifest-listed hashes and 66 source/meta/dependency pins (5 + 2 + 59) against exact Git blobs.
- Verified ordered Hide/Search/CancelExplorationHide/CancelExplorationSearch arrays of 52/62/37/32 fields, their types/cardinality/temporal bindings and registry keys. The four routes use 72 distinct definitions, including 36 additions, across 183 references. Combined source counts are 21 routes, 238 unique definitions and 1271 references.
- Independently reproduced 62 method/file/bounded integration comparisons and reconciled five new enum factories against all seven consuming definition families. OfSearchOutcome matches the accepted bare `ObservationActionOutcome` family and rejects values other than SearchFound/SearchNoFinding.
- Retained qualified build/focused source hashes and fresh build hashes all match 521/521 exact committed compiler inputs. The package has 525 C# sources, with four unchanged Unity/editor-only files excluded from compilation. No Runtime/Core or Runtime/Persistence file changed; inspected native rule, save and host authority behavior remains unchanged.
- All 21 files from the previously delivered travel verification ZIP match the committed import byte-for-byte, including its separately retained telemetry-blocked attempt.
- All three freshly generated ordinary/empty-Search/guided-Search predecessor saves match the committed artifacts byte-for-byte.

## Behavior inspected and executed

Ordinary attempt projection uses the existing pure Hide/Search view constructors. Exact own start or cancellation entitlement is checked separately from the ending command identity; public status/time/revision can survive when an operator owns the clock completion. Foreign ending command ID and cause remain withheld. Ordinary current knowledge is independently projected before retained tactical-action lookup.

Tactical history binds the accepted own receipt to the observed encounter ordinal/actor/turn and then requires its exact action revision/kind/ID. Missing required committed ordinary or tactical history throws into technical projection failure rather than becoming NotApplicable. Hide exposes constant recorded-action history without hidden roll/observer distinctions. Guidance on Hide is unconditionally Withheld both in normal projection and the generic technical fallback.

Search exposes only its two accepted public outcomes. Found identity requires separately authorized current knowledge/visibility; tactical evidence kind/time is not fabricated. Guidance consumption is joined to the actor's own requested effect and exact Search action/check/command/revision. Current known-location instances use already filtered native views and public ordinals.

The due-check descriptor requires the currently pending ordinary attempt and its exact own accepted start receipt. Fresh starts, completed/cancelled attempts and tactical actions do not receive it. Both cancellation routes explicitly retain empty descriptor arrays.

Fresh tactical execution covered an empty Search with requested Guidance but no use or RNG advance, actual Hide with fixed Guidance withholding, and a guided Search with exact recorded consumption. Restored continuation, state/fact parity and duplicate behavior passed. Fresh ordinary execution built the genuine 90-command prefix, checked Companion (4,3) and Hero (1,3), walked through the corrected route, and exercised completion and cancellation on restored pairs, foreign operator end-cause withholding, duplicate/stale/revoked access and read purity. Remaining focused cases exercised travel, public partial movement, decision ownership, read guard, condition scope and canonical comparison.

Malformed-record and direct fallback probes are deliberately detached controls. They do not establish reachable corrupt saves or gameplay exploits.

## Retained failures and reconstruction

Both retained failures were executed test failures after successful compilation, not zero-test compile failures.

| Candidate | Retained outcome | Source reconstruction |
| --- | --- | --- |
| Initial | Ordinary setup case 0 PASS / 1 FAIL: incorrect expected Companion coordinate | 525/525 inventory; 521/521 compiler hashes |
| Corrected before family fix | Ordinary case PASS; focused 6 PASS / 1 FAIL: Search outcome ProjectionUnavailable | 525/525 inventory; 521/521 compiler hashes |
| Qualified | Tactical build case PASS; focused 7 PASS | 525/525 inventory; 521/521 compiler hashes |

The reverse patches reconstruct exact bytes, including the DTO file's mixed LF/CRLF endings. The first route correction follows the retained actual public-prefix diagnostic rather than editing gameplay state. The later correction changes the Search outcome factory family from `typeof(ObservationActionOutcome).FullName` to `nameof(ObservationActionOutcome)`. Earlier passing cases stay bound to their earlier sources; they are not counted as qualified passes. Original failed candidates were inspected/reconstructed, not freshly executed.

## Historical case-list pin

`review.json` includes an evidence pin for the producer-local `observation-facts/named-cases.json`: 465 bytes, SHA-256 `399410aed6911d5b744c48887dac2dfaca498e61678b990a4324358e65f38bc7`. It exactly reconstructs from the earlier failed focused report's seven requested names, with tactical observation first.

The committed `named-cases.json` is the final list: 462 bytes, SHA-256 `224525a804d8bcb3d620a96728bcbfe0dc5be41bbdc6f176c29be4bdb8b97219`, with ordinary observation first because tactical observation became the qualified build case. It matches the final focused report and is correctly hashed in MANIFEST.json. This pin must therefore be read as historical, not as verification of the current named file. Explicitly labeling it historical would remove ambiguity; it does not require C# changes or invalidate the fresh eight-case result. The exact earlier list reconstruction and comparison are included.

## Limits

Original producer DLLs and source-ZIP bytes were not independently rehashed. Nine producer-local evidence pins match retained copies; the earlier case-list pin reconstructs exactly as described; three original source archives remain unavailable. Inventory reconstruction verifies source content, not original ZIP container bytes. Original process exits remain producer claims; the three fresh exit-0 results were observed directly.

Ordinary history after later stage closure, all interruption sources, alternate-anchor Hide, all visibility/revocation combinations and every selected observation profile remain unexhausted. Remaining INT-05 facts, complete feasibility/disclosure, descriptions/discovery/choices, detailed execution results/console and final frozen qualification/acceptance stay open. No new approval gate, successor, Unity integration or full-module acceptance is asserted.
