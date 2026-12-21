# Campfire motion, targeting and Soldier reactions

This is a TEST_ONLY Campfire presentation increment on Engine. The preceding checkpoint was e2e0aa5e0. The two implementation commits are listed in INITIAL_SOURCE.json and SOURCE.json. All changes are confined to Unity presentation, an original six-portrait atlas with import settings, and the Soldier HUD test. Core rules, command availability, RNG, save schema, encounter setup, opponent ratings and party automation are unchanged. Production, full demo, balance and successor approval remain out of scope.

## One visible playtest

LIVE_EDITOR.json records a fresh visible Unity Game view run with the geometry fix in place, before the final journal label and initial Overwatch offer centering. No player slot was read or written. A one-shot local harness started the fresh scene, skipped poison, chose Soldier and routed six steps to (8,3). The operator selected the Thief, attempted Hide, approached via the rocks, targeted Deep Dwarf 3 and confirmed a Guarded opening. It missed. Auto Party continued from that result.

The Soldier hit four of six shots for 44 damage after defense. The first two were normal shots at 65% and 75%. The following four showed 56.25% with an enemy within 5 ft. The lower of two d20s was used each time. The round 6 hit rolled 15 and 19, kept 15, added 5 and dealt 10 + 3 DEX + 2 bolt for 15. The journal shortcut still showed round 6 in later rounds. The revised text identifies it as the last shot.

In the late fight the Cleric was the only party member standing and repeatedly moved through the gap in the rocks. The round 26 result was **Turn limit reached — Encounter unresolved.** The Cleric had 22/35 HP, the Soldier was stable and the Paladin and Thief were fallen. No victory, defeat or balance inference is assigned to that run. The attempt to inspect the shortcut mid-automation did not visibly open the log at that point. Review combat log worked at the end, including scrolling all six shots.

## What to inspect

[Campfire.mp4](Campfire.mp4) combines separate Unity Play Mode probes, in the order Soldier staging, Thief Backstab, Sniper Shot, Overwatch and Paladin Interpose. Each sequence holds the actual HUD before and after the action for 1.6 and 1.7 seconds. Motion is sampled world-camera output without HUD composition, timed from LateUpdate and encoded at 30 fps. Movement frames are upscaled from 1152×648 to 1440×810. These are separate test situations. The successful Backstab and packaged victory come from different runs than the live miss. [EarlyWalk.mp4](EarlyWalk.mp4) is an earlier development sample on the same route.

- [Fire.png](Fire.png) and [Fractional.png](Fractional.png) show fire and movement limits. Hover did not consume a step or change serialized state.
- [Aim.png](Aim.png) and [Impact.png](Impact.png) show the Soldier targeting and resolving a 75% normal shot. [Compact.png](Compact.png) covers the narrow view.
- [Offer.png](Offer.png), [Overwatch.png](Overwatch.png) and [Effects.png](Effects.png) separate Fire/Hold from the later native effect choices. Attempt Push accounts for resistance. No placeholder destination is shown.
- [Paused.png](Paused.png) and [Interpose.png](Interpose.png) show pending protection and the response. [Backstab.png](Backstab.png) shows the isolated successful opener.

## Scope of evidence

The initial build at 5d46bdb8c is recorded in INITIAL_*.json. SCENE.txt covers 74 pointer checks plus completion with a virtual mouse. These include targeting, cancellation, switching, wheel ownership, an off-center zoom anchor with 0.000 px measured peak drift on the sampled plane and no payment on hover. PLAY.txt records 66 scene checks plus completion. Seven disclosed figures were framed in each sampled targeting view from 1024×640 through 1920×1080. Six individual Deep Dwarf portraits come from a new image-generated atlas. Opponents outside the authorized projection are still withheld. For the r54 Sniper example the shot spent one bolt and inflicted 18 after defense. Of 44 sampled frames, 14 showed the bolt.

The six-step Soldier route covered 12.9 Unity units. Stationary gaps at least 50 ms fell from seven in EARLY.txt to one in PLAY.txt, a 295 ms corner pause. Click to destination changed from 3.893 s to 3.475 s, while first visible displacement regressed from 274 to 316 ms. The early sample is a work-in-progress reference. Compare EarlyWalk.csv and Movement.csv. The Editor Camera.Render CPU sample at 1440×810 after five warmups had a median of 9.494 ms, p95 of 11.907 ms and maximum of 28.338 ms across 30 submissions. The prior field checkpoint recorded 11.989, 15.979 and 19.383 ms respectively. Driver stalls are possible. The sample excludes HUD composition, readback and encoding. These measurements establish neither a general speedup nor player FPS. Higher-resolution ground dressing has a memory cost. Character models, timing and motion remain provisional.

INTERRUPT.txt covers 27 checks plus completion in a separate Unity Play Mode probe. A genuine Thief step at r79 triggered an opportunity response at r80 and Interpose at r81. During the pause the position and serialized state remained stable. Right click cancelled the route and left the mandatory decision intact. Interpose then finished only the pending move to (9,5) at r82. The control continued to (9,4) at r83. Both branches settled without a further step.

RIDER_RESULTS.json covers three choices from two Commander paths, twelve independent executions and 26 unchanged duplicate retries. A Push save of 4 + 1 against DC 13 moved the target 5 ft. A 13 + 1 resisted. The scope is immediate resolution. Subsequent periodic damage and effect expiry were not requalified by this probe.

## Final verification

The second implementation commit changes only the HUD and its tests. The final package, compilation and player records are PACKAGE.json, UNITY_COMPILATION.json and BUILD_RESULT.json. SOURCE.json binds the source hashes and file counts. The compilation manifest includes the temporary batch harness represented by UnityBatch.cs.txt. The 28 focused runtime checks and the broader headless source inventory predate the last display-only changes. All 812 headless hashes still match. HUD.json contains 612 passed checks across ten reports. The Soldier report includes all three response buttons and one native receipt per selection at the existing shot cost.

EXTRAS.txt records 74 checks plus completion in ten final Play Mode cases covering Overwatch, Interpose, Backstab, defeat and the unresolved limit at 1024×640 and 1440×810. The compact offer test reserves the journal's layout by removing its quiet class temporarily. It adds no history. The compact contact test uses the actual journal after damage. The attack results, pending effects and controls came from the native session. The retained screenshots in RENDERS.json have SHA-256 hashes. The reel is a viewing aid. The raw text, native records, and checks describe what was measured.

PARITY.json compares the new packaged assemblies with the earlier Commander and shot baselines. All four reports, 12 checkpoints, seven traces, two complete replays and eight shot branches matched. Only elapsed seconds in the shot report are omitted from comparison. The deterministic victory in round 14 and defeat in round 18 are independent of the visible Editor test. No equivalence between a headless replay and an operator playing the Windows interface is claimed.

## Reproduction

Use Unity 6000.3.28f1 and PowerShell 7 from engine. Follow the [prior input setup](../2026-12-20-campfire-aim/README.md) for the nine generated inputs and supporting suites, with the inputs in artifacts/campfire-cinematic/inputs. FIXTURES.json gives the additional paths and hashes under artifacts. Regeneration requires those local predecessor fixtures or their generation runs. They are not personal save slots. Keep player binaries and generated saves outside Git.

Use a separate empty artifacts/campfire-cinematic directory. Copy the named text harnesses from here into that directory, restoring the extensions. Scene becomes capture.ps1 and capture.cs.txt, Build becomes build.ps1 and UnityBatch becomes batch.cs.txt. Use matching lowercase names for visual, interrupt, extras, rider-find, rider-verify and encode. Use the unchanged [Compare.ps1](../2026-12-20-campfire-aim/Compare.ps1.txt). The Editor must be closed for the batch harnesses, which stage and then remove one local source file. The visible operator harness is optional and separate. The original early movement sample is retained for comparison only.

```powershell
$f='artifacts/campfire-cinematic'
& "$f/capture.ps1" -Name pointer
& "$f/visual.ps1" -Name field -TimeoutSeconds 490
& "$f/interrupt.ps1" -Name run01 -TimeoutSeconds 420
& "$f/rider-find.ps1"
& "$f/rider-verify.ps1"
& ./tools/Validate-Package.ps1 -ResultsRoot "$f/package"
& "$f/build.ps1" -Name final03
& "$f/extras.ps1" -Name run03 -TimeoutSeconds 420
& "$f/encode.ps1" -Extras run03
```

Run the [four packaged checks](../2026-12-20-campfire-aim/README.md) against the new Managed directory, writing victory, volley, windows and shots under this root, then run compare.ps1 with -Root $f. Encode requires a local ffmpeg executable. Use -Encoder to specify it explicitly. Reuse the initial commit for the original movement and pointer checks and the final commit for the labeled HUD and final package.

The standalone Windows development player was opened with Auto Party off at zero time in fresh preparation. Four heroes and six scouted opponents were visible. Mouse clicks opened and closed the journal. Automated L and Escape presses had no visible effect. Physical keyboard input remains unqualified. Concurrent verification activity excludes the standalone launch as a timing benchmark. The compact response panel can partially cover the foreground Soldier while keeping the response controls, journal and damage number separate. GPT reviewed the supplied results and approved only the two implementation commits and subsequent evidence on Engine. See REVIEW.json.
