# Campfire movement acceptance | 31 December 2026

[Unity Rules Engine Development Part 4](https://chatgpt.com/g/g-p-67f17555a8dc8191a2b5b81e6d8adc12-dungeon-crawler/c/6b208bf0-9720-83e9-8539-f15169e5a97b) accepted Stride C7 for TEST_ONLY publication on Engine. Codex agreed to the same scope. The approved sequence is four reviewed source files followed by a separate evidence commit on the branch.

| Item | Identifier |
| --- | --- |
| Parent | `188b71fc70c5f5762a7483a75e64e58706e17d41` |
| Implementation | `142be915e825602dc4d09301fae3e6cf9fe3d384` |
| Review ZIP SHA-256 | `1ab4941ac9d163dfd5141d3d7aa0eec23926a0fd5ffdaa26d83cd0051ab860a0` |
| Source inventory SHA-256 | `7d4a3d13ca80b47b6c496c7e0168952616fdc038ea906e99c10c62e9e6cd2276` |
| Full-index binary diff SHA-256 | `201fcf44268879e246f572090c0d9a281b07f61b7fb9692ef733ac19b6076729` |

GPT checked the ZIP and its 139 [manifest entries](review-hashes.json), the four sources, the reversible patch and five close-ups. GPT reran the movement and ankle calculations, checked 30 Play Mode assertions and reviewed 31 replay records covering 8,343 receipts and 5,099 combat rows. Codex ran the Unity Editor and Windows player. GPT reviewed the records without launching those applications. The implementation commit's binary diff matched the submitted patch byte for byte.

Acceptance covers smoother ordinary travel, turns, arrival and marker visibility. The simulation rules, saves, RNG and production authority remain unchanged. The [test notes](README.md) retain the earlier failures and the limits of the measured improvement. First displacement still takes 312–652 ms on the six staging routes. The Cleric's running foot drift and the Paladin's interrupted recovery warrant more work. Distinct class movement and sustained combat through repeated actions and reactions require further evaluation before judging the full animation system.

In the manifest, `source/` maps to the implementation commit’s `engine/` tree and `evidence/` maps here. The five `visual/` stills were reviewed in the packet and retained locally. The two records added after review are this file and the copied manifest. Reproduce the patch at repository root with `git diff --binary --full-index 188b71fc70c5f5762a7483a75e64e58706e17d41 142be915e825602dc4d09301fae3e6cf9fe3d384`.
