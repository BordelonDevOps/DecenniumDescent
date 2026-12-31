# Campfire controls acceptance | 31 December 2026

[Unity Rules Engine Development Part 4](https://chatgpt.com/g/g-p-67f17555a8dc8191a2b5b81e6d8adc12-dungeon-crawler/c/6b208bf0-9720-83e9-8539-f15169e5a97b) accepted Relay c3 for TEST_ONLY publication. Codex agreed with this scope. The accepted sequence is the exact 11 source files followed by the retained evidence on Engine.

| Item | Identifier |
| --- | --- |
| Source commit | `4a67f00bbaf006d8b4cda770e24f6ce66cd332b5` |
| Reviewed ZIP SHA-256 | `8aa51cc8b829a98eda8fb6e4df84045c495a98fc638ce5b079acef83db371081` |
| Source inventory SHA-256 | `04fd162c8f93ca060e552508e8170e09fee1c1dbebfc12652eb720427c15b520` |
| Binary full-index diff SHA-256 | `278b29347f4b193de6099b7a6999f2e5c3094e7a8fe4995914d0fc54daf8f965` |

GPT verified the ZIP, all 94 [manifest entries](review-hashes.json), source identity, Play Mode results and replay records, and independently recalculated the timing statistics. Codex ran Unity and the Windows player. GPT reviewed the files without rerunning the executables. Codex compared the implementation commit diff with the reviewed patch byte for byte.

Acceptance covers manual control, targeting, cancellation, feedback and measured preview work in the Campfire presentation. Combat mechanics, guide priorities, classes, RNG, saves and production authority remain unchanged. The [test notes](README.md) retain the automation limits, startup diagnostics, shutdown watchdog, workload variation and timing regressions. The full historical replay used Build02, with matching simulation assembly hashes and a direct current-profile pass on Build03.

In the packet manifest, `source/` corresponds to the implementation commit's `engine/` directory. The `evidence/` prefix maps to this directory. The manifest and this review record were added after review. The patch can be reproduced from the repository root with `git diff --binary --full-index 874ee9fb1764d706aa0918b2923c074a647efa8e 4a67f00bbaf006d8b4cda770e24f6ce66cd332b5 -- engine/com.decennium.foundation/Laboratory/Unity`.
