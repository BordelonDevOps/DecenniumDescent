# Campfire flank review

On 2026-12-30 [Unity Rules Engine Development Part 4](https://chatgpt.com/g/g-p-67f17555a8dc8191a2b5b81e6d8adc12-dungeon-crawler/c/6b208bf0-9720-83e9-8539-f15169e5a97b) accepted the TEST_ONLY z1 change on `e2fca26582fcffc97dce196a533e241aa0c55c46` for a normal fast-forward to Engine, with a separate evidence commit. Codex agrees. The exact 16 implementation files are in `551e3514d5883243d81537d1c6afa9f4dbbeefce`.

GPT checked all 247 archive entries, the revised source, both comparisons, the defensive moves, the Command Step refusal, historical stalled encounter, adverse pilots and packaged replay records. GPT recomputed the metrics from the retained traces. Codex ran Unity and Windows. This review covers the automated Campfire party guide on the fixed sample. Production rules, general balance, manual controls, the full regression suite and other modules remain outside the decision.

All eight standard fights ended in victory. The Paladin finished standing in seven, up from six. The Thief scored 30 isolated watch hits, up from 10. Party HP loss outside the Paladin stayed at 220. The [full comparison](README.md) includes the Paladin death in seed 1, the higher number of distant Thief melee turns, fewer Soldier Overwatch rolls and the placeholder crossbow visible during dagger combat. The [stalled branch](stall.json) ended in defeat after the Soldier used his dagger. That branch is separate from the standard starts.

## Traceability

The reviewer received `CampfireFlankFinal01.zip` with SHA-256 `0d9782e6d9c2f402e244b0d1f8f5c17d00cd33272d6fc8f44c1729fb65a90148`. [Review hashes](review-hashes.json) identify the revised source precheck, patch, archive, evidence and images. The first candidate was withdrawn after the [seed 9 pilot](pilots/I/seed9.tsv). The second source review and final review covered the same revised patch.

[Driver formatting](drivers/raw-format.json) preserves original lines by zero-based index and raw hashes where trailing padding was removed for Git. Windows inventory bytes and empty final TSV columns are retained. The Windows binary, actual saves and screenshots stay local.
