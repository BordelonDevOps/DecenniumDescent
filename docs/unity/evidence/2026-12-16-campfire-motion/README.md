# Campfire Ambush · motion and combat feedback

Part 12 is confined to the Source134 TEST_ONLY Unity laboratory. [Implementation](https://github.com/BordelonDevOps/DecenniumDescent/commit/1d47f49ac6d5798f95f69987001da17f0eed0f52) follows [Part 11](https://github.com/BordelonDevOps/DecenniumDescent/commit/d168413eea312e27ef9173e02203a1628b4aaef4). [Review record](ACCEPTANCE.json) and [source and evidence hashes](SOURCE.json) identify the review scope. The simulation still owns movement, outcomes, visibility, resources and equipment. No new grants, ability rules, AI, save changes or production authority.

## See the change

[Before and after, side by side](Comparison.mp4) follows the same Thief through four steps and the first attack. [Old result](BeforeContact.jpg) · [New result](Contact.jpg) · [Recovery](Recovery.jpg) · [Cleric radiant damage](Radiant.jpg).

| Fresh Play Mode sample | Part 11 | Part 12 |
| --- | ---: | ---: |
| Frames from r2 through r76 | 725 | 722 |
| Seconds recorded | 45.46 | 44.58 |
| Distance remaining when r44 was first sampled, world units | 3.3064 | 0.0000 |
| Distance remaining when the result appeared | 2.2661 | 0.0000 |
| First turn, degrees | 90 → 45 | 90 → 61.72 → 51.21 → 47.31 → 45.86 → 45.32 |
| Largest orthographic size change between samples, r40–44 | 2.145 | 0.537 |
| First r44 sample to first released result, ms | 252.15 | 243.22 |

The Thief moved from (12.9, 0) to (17.2, 8.6) in the x,z plane. One cell spans 2.15 units. Follow starts from a visible approach. The previous maximum speed left the model behind the simulation. Part 12 eases within each confirmed step, retargets from the displayed root and smooths the bearing separately. It neither queues future movement nor blocks input during follow-through. The first roll remains a miss. Both captures sample the existing 245 ms presentation cue at Editor cadence. The small measured timing difference includes polling and capture jitter.

[Before](Before.tsv) and [after](After.tsv) give original Editor timestamps, revision, visible subject, root, hip height, both ankle heights, right wrist in actor space, camera and pending impact per sample. [Motion summary](MOTION.json) includes the full sequence and movie digests. Sequence digest means SHA-256 of the concatenated lowercase hex JPEG hashes in TSV order. The paired 1280×720 sessions started from fresh preparation. The recorder was added to the Part 11 runtime for the baseline, before the presentation edits. The short silent H.264 comparison aligns the first r40 samples, scales each side to 960×540 and holds the latest recorded frame on a 30 Hz output clock, with the shorter side held at the end. No generated intermediate poses. The original sequences and full-length movies remain local under engine/artifacts/campfire-motion-study to limit Git storage.

## Observations

- [Poison choice](Coat.jpg), [Hide attempt](Sneak.jpg), [observed target](Preview.jpg), [turn](Turn.jpg), [Soldier](Soldier.jpg). The recording shows one visible opponent during preview and six by contact. It uses registered controls plus scripted movement and preview calls. The preview cancels before Auto Party continues. No historical save or existing player session was used.
- Left and right ankle heights across r40–43 were 0.0793–0.2044 and 0.0793–0.1985. The Thief's local right wrist Z changed from 0.2579 to 0.6362 at the first released result, then to 0.2919 at 861 ms. This samples extension and recovery. It does not measure sole slip continuously. The largest **actor** step between captured positions increased from 0.353 to 0.819 units as the model caught up within each committed step. The review called this camera displacement. For clarity, the maximum sampled horizontal **camera** displacement was 4.522 then 1.351 units, computed separately from consecutive camX and camZ pairs over r40–44.
- [Fresh lineup](Cast.png) and [prepared lineup](Prepared.png) show hand and prop alignment. The Soldier begins with shield visible. A second fresh run took the explicit equipment choice to r10 and verified the shield was off and the held model visible. Four party meshes and four observed enemy meshes passed finite bounds checks. Stance and gear checks do not establish every animation route.
- [Compact](Compact.png) and [wide](Wide.png) preparation layouts supplement the in-motion HUD. The r44 miss arcs clear of the target panel. The Cleric's r72 result displays 9 radiant HP lost as the target changes from 68 to 59. The longer bars use a slim scroll grip. The preview strip can cover part of the floor ring and distant figures can cross the top HUD. Individual finger, clothing and accessory intersections remain possible.

## Cost and gameplay checks

| Editor measurement, median / p95 milliseconds | Part 11 | Part 12 |
| --- | ---: | ---: |
| Pose update, all ten visible, r44 | 0.11823 / 0.13999 | 0.12334 / 0.13433 |
| Render plus blocking pixel read, r0 | 9.446 / 11.316 | 9.657 / 10.112 |
| Render plus blocking pixel read, r44 | 9.625 / 10.080 | 9.931 / 10.369 |

[Editor log extracts](PLAYMODE.txt) · [Previous render run](../2026-12-16-campfire-characters/PLAYMODE.txt) · [Paired pose probe](PoseProbe.cs.txt).

The temporary Editor-only probe bound the renamed prior motion implementation to the same rigs at r44. It alternated run order for 81 batches of eight calls per implementation after warmup. Each sample is a per-call mean within a batch, on the same stationary roots. This isolates pose CPU cost without advancing the gameplay clock. The probe was removed before the build. The separate camera and pixel read study used 21 measurements per scene on D3D11 at 1280×720 with the recorder off. The render medians rose 0.211 and 0.306 ms. These short, separate runs include system noise. No claims about standalone frame rate, loading or latency.

[Package checks](PACKAGE.json) · [Focused foundation case](FOUNDATION.json) · [Editor compilation](UNITY_COMPILATION.json) · [Temporary build runner](BatchRunner.cs.txt) · [Windows build](BUILD_RESULT.json) · [Player hashes](PLAYER_MANIFEST.json).

[Poison HUD](HUD_POISON.txt) and [party HUD](HUD_CHECK.txt) cover the picker, explicit preparation, busy takeover, entry, Hide, approach and automated victory. [Five fresh paths](POISONS.json) and [party replay](AUTO.json) use rebuilt managed assemblies. Both party runs match the retained 530-revision victory trace and terminal digest. The motion recording covers only the opening, through r76.

## Scope and reproduction

Use Unity 6000.3.28f1 on the TEST_ONLY laboratory project. For the fresh sequence, use batch mode with D3D11 and `-executeMethod CampfireFieldCapture.Start -campfireMotion`. Omit `-quit` and `-nographics`. For the comparison use the identical Editor recorder with Part 11 runtime and add `-campfireBaseline`. Omit both motion switches for the normal field probe. Use a separate fresh run with `-campfireGearStudy` for the prepared lineup. Read frame count from the TSV when rerunning in an existing folder. Runtime changes are presentation only.

The Windows development player was built to a new directory. No second playable instance was started. Physical pointer interaction, live standalone playback, uninterrupted foot locking, every camera angle, and every animation including ranged release, criticals, healing and defeat were not verified visually. Original class gestures, the existing rigs and the artwork remain a prototype. No claim of commercial art parity or production engine completion.
