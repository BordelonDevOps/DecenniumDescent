# Build09 J1 review and publication

On 1 January 2027, GPT reviewed the attached archives in [Unity Rules Engine Development Part 4](https://chatgpt.com/g/g-p-67f17555a8dc8191a2b5b81e6d8adc12-dungeon-crawler/c/6b208bf0-9720-83e9-8539-f15169e5a97b).

## Decision

**ACCEPT — Build09 J1.** GPT approved the exact eight-file TEST_ONLY improvement followed by a separate evidence and acceptance commit for a normal fast-forward to Engine. Codex concurs. No blocking defect was identified.

GPT independently verified the archive digest, all 247 manifest entries and the preliminary source patch, executed the four analysis scripts, compared the 508 combat records apart from timing and frame numbers and checked the 31-save table and 85 HUD views against Build08. The review cleared receipt isolation, malformed history, pointer behavior after rotation, loss of sight, cancellation, Auto Party handoff and movement payment. The pointer listener correction was confined to the probe. The reviewer used the retained evidence and did not independently execute Unity or the Windows player.

## Reviewed source and results

- Parent `37f6897ae8da83d566384051c88b47bde395bcec`
- Implementation `5264bf5c6c764287a45d5788aa2e1019cad027fa`
- Preliminary source packet SHA-256 `22ffedcff87a788159eabc9a4e40c7e216c3bd9789099f86d5612b2aba23542c`
- Final archive `Campfire-Build09-J1-review.zip` SHA-256 `3d18d4a652fd435c2018bc6119b650e236799ae5c4f197ffa6b9da1298a2dbaa`
- [Source inventory](source.json) SHA-256 `6fe4bc1d422a9a82fcac40f0f2019db13cb89353c59a16947e7e743cc8589a62`
- Full-index patch SHA-256 `35241cd4e59227a9c497287a59c8cd64567da2a34b2726556250e61f21a2b214`
- [Review manifest](review-hashes.json) lists the eight C# files, full-index patch and source inventory, 232 evidence entries and five local review images. The evidence paths are relative to this folder after removing the archive's `evidence/` prefix. The review record and manifest were added after the decision. Visuals, saves, compiled player and ZIP are outside Git.

GPT's preliminary source review allowed testing to proceed and held publication for verification. The final submission included the [test report](README.md), source, matched timing samples, malformed receipt and codec checks, visibility and HUD controls, the failed and corrected pointer observations, Unity routes, fresh combat and independent replay, and Windows build and compatibility evidence. Codex verified the exact staged implementation and the evidence bytes against the reviewed archive. The Unity Editor fight was automated. A separate fresh Windows launch was visually checked at preparation.

## Limits and follow-up

This is a bounded Campfire TEST_ONLY responsiveness change. Existing authority boundaries, movement payment, gameplay, RNG and save format remain in effect. Shared receipt copying must track any future receipt fields. Keep the dense revision proof local to validation, the existing fallback for malformed histories and current sight checks before actor presentation.

Enemy command-through-publication p95 remained above 300 ms. The enemy native p95 and party option p95 rose. Ordinary staging had two Paladin frames over 100 ms. Three Thief reversals still needed about 300 ms to translate after command notification. Across the full fight, command update frames over 50 ms fell from 67 to 18. The count outside those frames rose from 12 to 49, including seven over 100 ms. Total time above the 50 ms threshold increased. The worst was 190.77 ms. The paired runs identify a risk and cannot prove cause. Single-seed Editor timings do not establish general performance across hardware, seeds or the packaged game.

GPT identified the hitches between command publications and the enemy p95 target as material follow-up work. Investigate the r300 and r351–366 spikes with matched traces of rendering, allocation, collection and worker activity before attributing a cause. This decision covers Build09 J1 only. Performance qualification and production readiness remain open.
