# Build14 R1 publication review

On 2027-01-02 UTC, [Unity Rules Engine Development Part 4](https://chatgpt.com/g/g-p-67f17555a8dc8191a2b5b81e6d8adc12-dungeon-crawler/c/6b208bf0-9720-83e9-8539-f15169e5a97b) returned **ACCEPT** for bounded TEST_ONLY publication to Engine. Codex concurs. The decision covers the reviewed implementation and a separate evidence commit by normal fast-forward. It does not grant production authority, certify balance or sign off the entire demo.

| Item | Identifier |
| --- | --- |
| Parent | `27ed7de5dc9d86f5f3dfa7f53ca54795ec570bb9` |
| Reviewed implementation | `30bba7cac9be0e9ee66bce3b0e0721cce5edbd09` |
| Campfire-Build14-R1-review.zip SHA-256 | `d3cf457fa084fa9726b2db78f757d90c0a616fca8c7e4356a1554eb4f6b60402` |
| Full-index binary patch SHA-256 | `aace8f3cf4ff27e7e6e503ad901531477850c1a7dbaf73ecb1cc5ba03e01cbe1` |
| Source inventory SHA-256 | `69592a7bf83cd6a557ae808f03935aeaa9bd6dfeabf6cfdf934d062cea3d7938` |
| Review manifest SHA-256 | `b02d9ff5cd1bd4d137105dbeee69dcbb6ee6f20a04ca2ba5546e7ef577634e55` |

The reviewer checked the archive, the patch, all 68 manifest entries and patch application to the 11 parent files. GPT also recalculated the timing summaries and inspected the supplied results. Codex built and ran Unity and Windows locally. GPT did not independently run them.

GPT found no concrete blocker in observation handling, relocation, Mercy visibility, safe route selection, explicit consent for changed hazardous routes, stale or passive aim, or the legal healing choices. Codex verified the staged and committed patch bytes against the review archive. The [manifest](review-hashes.json) retains the original archive paths. The files under its evidence prefix appear here with that prefix removed.

The [manual session](MANUAL.md) records a fresh seed 1 victory in round 14 with Auto Party off. The automated checks cover 53 focused cases, six Unity Edit Mode cases, 31 strict historical save comparisons, four HUD saves and 48 infiltration stages. The [Windows report](windows/windows.json) identifies which checks used the compiled assemblies outside the player. The timing log is separate from the replay controls.

The review leaves keyboard verification, the difference between approach and in-range attack confirmation, occasional missed clicks near overlays and command latency open for further work. The highest observed player-side change took 616.2 ms.
