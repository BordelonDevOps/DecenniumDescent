# Soldier r1 review

On 2026-12-29, Unity Rules Engine Development Part 4 accepted the **r1 TEST_ONLY Soldier refinement** for a normal fast-forward to Engine, with implementation and evidence in separate commits. Codex concurs within those limits. The reviewed [implementation](https://github.com/BordelonDevOps/DecenniumDescent/commit/04950b1005c5ae04e5548129a659f83ce59f63a5) follows `906c4c7ffe21201afc42c2f164cd012188c1ca19`.

The reviewer verified the final archive digest, 196 manifest entries and 17 source hashes. The only game change since preliminary review was the current Overwatch interval lookup. The reviewer recomputed all three statistical reports from the retained traces and checked 98 strict replay entries, 24 historical continuation records, focused results, Overwatch restores and Windows evidence. Codex ran the Unity and Windows checks locally. GPT reviewed those results without running the applications.

The accepted improvement is battlefield support at range. The evidence does not show substantial direct absorption by the Soldier. The Paladin remained the main target and faced more attacks. Ammunition exhaustion and the lower observed hit rate are tuning concerns. No further class, canon change or production readiness was approved.

## Evidence identity

[Review hashes](review-hashes.json) links the preliminary and final archives to the implementation, patch and original evidence. The published test drivers omit trailing padding. [Raw formatting](drivers/raw-format.json) records the original zero-based lines and file hashes needed to reconstruct them. Trace TSV files retain their original bytes. The final columns of [strict.tsv](replay/strict.tsv) can be empty, so the trailing delimiters are significant. [Runs](runs.json) records original and published log hashes where private local paths were replaced. The Windows executable, images, original logs and save files remain local.
