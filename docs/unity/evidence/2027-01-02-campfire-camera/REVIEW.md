# Build16 R1 publication review

**ACCEPT** for the exact 13-file TEST_ONLY camera and campsite change on Engine, followed by a separate evidence commit and a normal fast-forward push. Codex agrees with the [Unity Rules Engine Development Part 4 review](https://chatgpt.com/g/g-p-67f17555a8dc8191a2b5b81e6d8adc12-dungeon-crawler/c/6b208bf0-9720-83e9-8539-f15169e5a97b) in the existing project conversation.

| Record | Identifier |
| --- | --- |
| Parent | `f44d801d10eb4b60e88155faf817e213ac223a01` |
| Implementation | `e84e7a318b3f957ce5942d2dc50a86b780075148` |
| Review archive SHA-256 | `d2a5e7bab52d4e380c7d38156deecc264e90ed6f5ac0b67af549af1c5420a957` |
| Manifest SHA-256 | `ecf44583d40bb3eead0777479f3694a5d191738da8e3c50962958f23f7e83f98` |
| Full-index patch SHA-256 | `ff28c2636cb16d53ad841a3e2bf8e761a1fdf58f081a9aacc9289eef3c514d81` |
| Source inventory SHA-256 | `7899ef16858f5afd6f5e109ae679c63cf41d10a3af84d8a889991b5f9c619179` |

GPT verified the archive digest, all 68 manifest entries and the complete patch against the parent. It checked manual camera control, retargeting, cancellation, fresh eligibility and forecast checks, and the boundary between visual campsite props and gameplay. It inspected the 15 passing Unity Edit Mode tests, Windows build results and 31 strict save comparisons with 5,099 matching rows. Codex ran Unity locally. GPT reviewed the supplied sources and recalculated evidence checks without running Unity.

The [manifest](review-hashes.json) uses the original archive layout. The paths under `evidence/` are relative to this directory. The source commit and the full-index diff against its parent retain the reviewed implementation. The executable, generated caches and raw images remain local.

The reviewer visually inspected five inline images and flagged a difference between the chat uploads and the original image hashes. Codex rechecked all 13 local PNGs against the [capture inventory](camera-trace.json). All matched. A separate ZIP of original views 3, 4, 5, 8 and 12 has SHA-256 `8514dc838db0d6ad818fb5a464a4e92bda6dbd494f4f8a23a086f861ecdf4705`. Inline previews are illustrative only.

No concrete publication blocker was identified. The [manual session](MANUAL.md) reached early round two. Physical key holds and middle drag still need live device checks. The shutdown ComputeBuffer disposal warning remains open. This acceptance covers the tested camera and environment changes only. Complete demo readiness and production qualification remain open.
