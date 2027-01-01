# Campfire input, HUD and enemy turns

Build07 is a TEST_ONLY Campfire development player on Engine. The [ten source files](source.json) are relative to [Build06](../2027-01-01-campfire-movement-response/README.md) at `9d237f55d011a938716ca56db15e9f66d121bee4`. Combat rules, path costs, enemy choices, reactions, probabilities, RNG, admission, save format and replay validation retain their existing authority.

## Changes a player can see

* The party portraits, unchanged initiative slots and quick-action controls can stay on screen through an update. Each refresh still checks who is visible and whose turn it is. It updates health, protection, targeting, condition, selection, available actions and counts from current data. Clicks look up the actor or action kind again. The HUD discards incompatible controls when the layout, actor, mode or actions change.
* On a normal ground move in combat, the selected character can start crossing to a cell once the simulation has committed and charged for that step. Previously combat movement waited for the HUD to finish preparing options. The early visual update is limited to the matching worker, session, actor, command, receipt, revision, endpoint and living, visible character. An interrupt, hazard or hit takes the ordinary presentation path. This handoff cannot issue a second command, reveal a new enemy, enable input or advance the HUD.
* World synchronization reuses known positions for the duration of one update. Direct sight is still evaluated per enemy. Outcome and history checks use the published state where possible. The session still owns the final decision about the legacy limit.
* The Campfire continuation writer uses a per-encode short-text buffer, the occupied portion of its stream and an output sized to the framed payload. This reduces temporary allocations during combat. Canonical bytes, UTF-8 checks, frame lengths, integrity checks and all read paths stay in place. No migration is required.

## Matched movement in Unity

[The same route driver](play-mode/q3/PaidProbe.cs.txt) ran in separate, fresh Editor processes using D3D11. All 30 candidate checks passed. All nine [save endpoints](play-mode/saves.json) match Build06 byte for byte. There was no premature translation or lost corner in the six completed staging routes. The ordinary tactical route stopped for the same reaction at r146 in cell (6,9). The cancelled route consumed one step. A separate right-click cancelled queued Auto after the second committed step.

| Time from input, ms | Build06 | Build07 |
| --- | ---: | ---: |
| Tactical start over 0.01 world unit | 288.35 | 157.52 |
| Tactical first cell on HUD | 263.71 | 195.97 |
| Setup first foot over 0.01, median | 171.26 | 145.78 |
| Setup first root over 0.01, median | 337.04 | 324.52 |
| Setup first cell on HUD, median | 408.79 | 372.56 |
| Setup first cell on HUD, worst | 460.94 | 517.83 |

The [six setup routes](play-mode/measures.json) exclude warm-up and cancellation. At a much smaller displacement threshold of 0.000215 the median first root sample barely changed, from 306.55 to 307.69 ms. The Cleric and second Thief trial both had slower starts and slower HUD updates. The Soldier and Paladin moved sooner. The [separate warm-up](play-mode/comparison-q3.json) also started more slowly. The camera, animation rig and actual movement costs were held constant. Ankle motion is a pose measurement, not proof of ground contact.

## Full Unity fight on seed 1

Two separate [Editor fights](combat/comparison-q3fight.json) used the same driver. Each started with a fresh encounter, followed 124 legal preparation receipts, switched on Auto Party through the HUD, selected the two Paladin opening options and resumed Auto. Both ended in victory in round 16. The Paladin dropped at r444 and the Cleric used Trauma Response at r455. The Paladin, Cleric, Soldier and Thief finished at 16, 25, 40 and 35 HP. All six Deep Dwarves were dead.

The 508 observed commands (r125 through r632), turn order, targets, pending responses, RNG and party positions and HP matched at every recorded revision. The opening and terminal saves matched byte for byte. A strict terminal load and an independent replay from fresh state using player receipts and newly computed enemy moves reproduced the terminal bytes. Terminal SHA-256 was `59b6f9653a9473c9145fc6ea162157c45331c00a10d63d910d210577606409a3`.

The [frame comparison](combat/frame-comparison.json) reports median / p95 / worst in milliseconds unless a row specifies counts. The enemy-active sample counts every frame where a dwarf is the displayed active actor. The publication sample instead uses the frame interval immediately following each of 211 enemy command publications, verifying the revision for each one. A command can change the active actor, so these populations differ. Command times include work on a background thread and do not measure how long rendering froze.

| Measure | Build06 | Build07 |
| --- | ---: | ---: |
| Time to victory, seconds | 396.76 | 372.18 |
| Time to last commit, seconds | 395.57 | 371.00 |
| All captured frames | 11.54 / 20.90 / 479.71 | 11.45 / 18.49 / 249.49 |
| All frames over 100 / 250 ms, count | 45 / 7 | 10 / 0 |
| Enemy active | 11.59 / 23.15 / 479.71 | 11.48 / 19.19 / 249.49 |
| Enemy active over 100 / 250 ms, count | 26 / 5 | 6 / 0 |
| Enemy publication frame | 48.48 / 93.02 / 479.71 | 32.95 / 61.33 / 123.27 |
| Enemy publication over 100 / 250 ms, count | 8 / 2 | 2 / 0 |
| Enemy UI work | 20.80 / 43.60 / 72.90 | 12.40 / 24.80 / 38.40 |
| Enemy option preparation | 2.10 / 101.30 / 298.20 | 1.80 / 107.70 / 439.20 |
| Enemy command execution | 206.40 / 414.00 / 753.80 | 175.30 / 274.30 / 435.10 |
| Enemy command through publication | 262.80 / 486.20 / 1110.50 | 205.30 / 373.40 / 604.90 |

The slowest Build07 frame occurred 12 frames after r176, while dwarf 03 was active. This timing alone does not identify the cause. The longest preparation of options following an enemy command increased to 439.2 ms after EndRegularTurn at r150. The frame and dispatch figures measure different parts of the delay.

The 3D fight ran in automated Unity Editor Play Mode at normal pacing in a separate process. There were no concurrent Unity builds during the timed runs. A below-normal priority shared test process ran during part of the candidate fight. These measurements do not cover controller input latency, a standalone Windows playthrough or additional fresh seeds.

## HUD and interruption checks

The [Q1 pilot and Q3 candidate](hud/comparison-h3.json) have identical 85-row view traces over 44 successive commands, four impact windows, all four portraits, collapsed and expanded menus, focus, pending choices and a legal r122 Backstab target followed by cancellation. The h0 control harness assumed an aimable dwarf at r6 before any target was visible and expected initiative HP to change before impact. Both failed assumptions and the eight mismatch observations are retained. We then reran the corrected test on [Build06](hud/comparison-h0b.json) with the exact Build07 probe. All 85 rows matched Build07. It checks held values until contact and updated values on release.

[Gate](play-mode/q3Gate/summary.json) logged 24 passing assertions including one vacuous prior-worker check in the first trial. Subsequent trials supplied real previous workers. [Edge](play-mode/q3Edge/summary.json) passed 74 checks including worker and projection failure, queued Auto before and after payment, visibility changes, cancellation, duplicate consumption, replacement and pending responses. These two instrumented tests deliberately held publication. During the [tactical hold](play-mode/q3Edge/tactical-events.tsv), the step at r144 committed before motion. Cancellation discarded the rest of the route. At r145, queued automation waited for ordinary publication. At r146 no early movement or payment fired and the same reaction was pending at (6,9). Injected delays are excluded from normal timing.

Two further tactical checks used the same held-publication hooks. In the [first attempt](play-mode/q3Sight/play.txt) the Thief changed actual sight, but the Paladin triggered an opportunity response before entering the fire. The test incorrectly expected immediate arrival, causing two failed assertions. The Paladin remained at (7,7) with 40 HP, with no early translation. The local directory in the failure trace was shortened.

The [second test](play-mode/q3Sight2/sight.tsv) passed all 18 assertions. The Thief moved from (3,5) to (4,5) at r37. The visible set changed from one dwarf to four. Only the paid allied figure moved during the hold. All six enemy rigs and the HUD retained the original visibility until publication. In a separate fresh setup the Paladin used a legal Disengage before entering (8,8) at r144. HP fell from 40 to 39 and motion waited until publication. Separate synthetic checks on detached copies rejected early movement for HP loss, temporary HP loss and fire with unchanged HP. Those checks made no edits to either live session.

## Separating HUD work from serialization

The [three diagnostic passes](profile/comparison.json) used identical instrumented Unity drivers. P0 is Build06, P1 is the Q1 presentation and model pilot, and P3 is the combined Q3 candidate. All three matched the same 42 combat commands from r212 to r253 and four save endpoints. Q3 also clears obsolete action references when replacing layouts and keeps the initiative snapshot off the public visual element. The difference between P1 and P3 cannot be attributed exclusively to serialization.

| Diagnostic | P0 | P1 | P3 |
| --- | ---: | ---: | ---: |
| Tactical movement over 0.01 world unit, ms | 309.1 | 176.5 | 179.7 |
| Same first tactical HUD update, ms | 282.4 | 249.2 | 289.8 |
| Refresh median / p95, ms | 14.50 / 33.55 | 5.94 / 14.23 | 6.99 / 14.25 |
| Publication frame median / p95, ms | 47.34 / 92.02 | 33.16 / 61.17 | 32.79 / 56.33 |
| All combat frames, maximum ms | 119.51 | 180.77 | 132.5 |
| Allocated in combat window, MB | 999.74 | 952.00 | 807.00 |
| Collection count delta | 6 | 6 | 5 |
| GC.Collect marker total, ms | 119.5 | 118.6 | 99.4 |
| Incremental GC marker total, ms | 167.3 | 295.3 | 409.6 |

The tactical HUD publication itself was slower in P3 than P0 in this diagnostic. Incremental GC marker time also increased, with the maximum rising from 10.8 to 33.7 ms. The worst P3 frame in this window was outside a publication at r232. The extreme pauses in the previous full fight did not recur in the P0 sample either. Recorder markers can overlap and arrive late. They are not additive pause times. The profile includes its own overhead and background jobs varied between passes. The profile arrays use count, lower median, nearest-rank p95, maximum and sum.

A [separate baseline attribution](encoder/profile.json) found that decoding and encoding took about 35% and 20% respectively of the measured time over twelve sampled steps. Enemy choice accounted for under 1%. Decoding remains fully checked. The [independent encoder trial](encoder/METHOD.md) isolated the two persistence files against the parent. At r632, median allocations per complete encode fell from 5,977,904 to 4,303,440 bytes. Median time there went from 35.93 to 36.53 ms. Across 144 framed encodes per arm, generation 2 collections fell from 43 to 17 and process-wide pause totals fell from 223 to 177 ms. These are .NET measurements on a shared host. They do not establish uniform speed improvements or explain individual Unity frames.

[Encoder results](encoder/summary.json) include seven byte-identical saves, the legacy case, empty and Unicode text, invalid inputs, 13 frame sizes with unused buffer space and 28 malformed-save rejections. [Seed 9](encoder/long.log) replayed and continued from r1079 to r1080, with turn starts increasing from 513 to 514. This long-history probe was separate from the Windows save panel.

## Build and scope

[Package and shared checks](validation.json) cover 19 static checks, 1,889 package inputs, shared compilation with 886 inputs and 67 focused cases. [Revisions](revisions) records the Q1 pilot and Q2 intermediate hashes. A local name collision in Q2 was resolved before Q3 qualification.

[Windows Build07](windows/windows.json) was built with Unity 6000.3.28f1 for 64-bit Windows. The report has zero errors and warnings, with 670 compiled input paths. Only LabModel, Persistence and UnityLaboratory changed among the game assemblies. Fresh D3D11 batch starts on seeds [1](windows/smoke-1.json) and [14](windows/smoke.json) recorded no restore marker. A separate run using the built assemblies matched the prior [strict replay table](windows/recent/strict.tsv) byte for byte across 31 saves, 8,343 receipts and 5,099 rows on seeds 1, 2, 3, 4, 9, 14, 19 and 816. Two of these saves exceeded 256 turn starts. Four HUD saves and nine disclosure checks ran separately. Only seed 1 received a complete new Unity fight in this pass.

## Reading and repeating the trials

Run `python drivers/recalculate.py` and `python combat/intervals.py` here to recalculate timings from the retained samples. The first script also uses the sibling Build06 route evidence. The second uses one interval per Unity frame, excluding duplicate rows for other characters. All ordinary comparisons use the usual median and nearest-rank p95. With only six routes, the p95 is the maximum. One run per build on a shared Windows machine cannot establish a hardware-independent performance guarantee.

The [Unity run inventory](unity-runs-q3.json) describes the source overlays. The [launchers](drivers) document the local trial setup. Use a disposable sibling UnityLaboratory copy named P, its original ProjectSettings.asset as project.template, the matching source tree in a named subdirectory, the corresponding *Probe.cs.txt driver and [staging commands](combat/cold-stage.tsv) at the scratch root. Each launch gets a separate product identity and temporary directory. Apply the corresponding instrumentation patch only to scratch copies for the profile, gate or edge trials. Keep the ordinary routes, HUD checks and battle free of these patches. Use a new trial label and specify the correct source directory. The extra drivers run only in the scratch project.

Raw editor logs, large per-character frame dumps, binaries, saves and screenshots remain outside Git. The summaries retain hashes of the raw local files. For the two early failed test attempts (h0 and q3Sight), the local machine path in the retained play.txt stack trace is shortened. Their raw hashes accordingly differ from the portable files. The review manifest covers the portable bytes. The full postprocessing scripts require the original local trial layout and raw inputs. The reduced interval and movement scripts above work from the repository. The isolated Editor logged the SearchDatabase initialization diagnostic also seen on the control. It continued to the terminal checks and replay.
