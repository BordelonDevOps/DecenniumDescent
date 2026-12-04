# Campfire melee — independent evidence audit

Runtime implementation: `d61284164eef936329cd2fe7ece2f0e53e206009`. Packaging head: `e0240b10614395c46adc08efd7fab8d834b60558`. Published prerequisite: `680643d9e8406412dc54fd1c9a01c935bb46ce93`.

**Evidence disposition: PASS; no remaining evidence blocker found.** This is archive/source/report reconciliation, not native execution or the combined gameplay-source acceptance verdict.

- The supplied archive is exactly 18,049,153 bytes, SHA256 `196ae4df1a6441d020813fd28474ed35ba30e5a5ad657d96d037aefc3c4220ed`. All 193 unique members, 192 manifest pins, extracted bytes and ZIP CRCs pass.
- All four compiler archives match their own complete per-file inventories and whole-archive hashes: 657, 660, 661 and final 662 inputs. The final archive hash is `7db618985d901166569a415389b502fcbdb15dd2ab9cfb2eee48270353c1a721`. Final compilation, focused, compatibility and legacy-codec reports all contain the identical 662-source inventory. The parent reviewer independently matched all final bytes to actual candidate Git tree blobs.
- All 34 authority copies match the bindings parsed from compiled `CampfireSourceRosterContent.cs`. Their computed Git blob identities independently match the exact pinned revision/path tree entries, as well as the retained binding report. This verifies identity; it is not substantive review of every authority paragraph.
- The four actual supplied DLL byte hashes match the qualification summary and both final focused/compatibility reports.
- Final compilation reports PASS with one Command Step case. That exact case is included in the focused **17/17**, not an eighteenth distinct case. The **165/165** affected compatibility names are disjoint. JSONL completions exactly match both terminal case reports. Final retained compilation/focused/compatibility/static/legacy-codec execution records each state actual exit 0. These are inspected producer observations, not fresh reviewer executions.
- All **78 saved artifacts** match their exact summary size/hash. Five complete-mode outputs are byte-identical, 127,042 bytes, SHA256 `f750e87cb9d6492f2146002d43a9da2ce3e6853f140b1e71d3f054ccc4b6b095`. The five-mode/49-command/ten-attacker claim still depends on the actual test-body inspection assigned separately; hashing five equal outputs alone would not prove route execution.
- The 78 files include deliberately forged negative-control saves from existing compatibility cases. They must remain described as saved artifacts, not 78 genuine supported gameplay histories. The user and summary use the appropriately bounded wording.
- All **11 accepted input-save bytes** match the current codec report, its unchanged original/current hashes, and earlier supplied review-packet copies. Five are the accepted wire117 outputs. Codec re-encoding is not a fresh gameplay replay of those inputs.
- Original compilation/test failures remain separately bound to their own archives and inventories. The first failed test compile, second candidate's 4/14, third candidate's 14/16, and diagnostic-only Command Step investigation are retained. Final source, results and exits are independently present; no transferred pass was found.
- The producer's static review correctly discloses authorship of class-effect code and reports compatibility still running at its earlier review timestamp. The later terminal 165/165 report and exit record resolve that temporal limit; the earlier review is not itself evidence that compatibility had already completed.

## Identity wording

`README_FOR_GPT.md` and `MANIFEST.json` use packaging head `e024...` under an “implementation” label. The owner explicitly distinguishes runtime `d612...` from packaging-only `e024...`, and the parent verified the exact chain and identical engine trees. This is not a code/source mismatch or new acceptance blocker. Final acceptance should state both identities precisely and preserve the historical packet wording.

## Limits

No fresh C# compilation, DLL/codec/gameplay execution, full regression or Unity work was performed by this auditor. The prior 1,813-suite result is not promoted to this candidate. Producer checkout cleanliness was not directly observed. Git candidate identity and source contents were checked separately from that claim. The audit is not a broad source, security, performance or full-fight verdict.

`evidence_audit.json` retains the exact checked DLLs, case names, raw-save bindings, historical candidate outcomes and scope. `evidence_audit.py` is the independent verification procedure; its paths refer to this review workspace.
