# Campfire Ambush • Firing line and combat HUD

[Watch the Sniper Shot](SniperShot.mp4) · [Preparation](Preparation.png) · [Aim](Aim.png) · [Impact](Impact.png) · [1024 before](Before1024.png) · [1024 after](After1024.png)

The [implementation](SOURCE.json) is a presentation change to the c1 TEST_ONLY playtest on Engine. The action list still comes from the session. No combat predicates, authority, level data, bestiary stats, simulation geometry, saves, AI or gameplay RNG changed. This review covers one increment of the playable demo.

## What the player can see

* In combat, the acting hero and visible living enemies get priority over distant companions. A restored combat scene can choose a clearer angle. Live turns preserve the bearing and manual controls. **Camp** still shows the overview and **Focus** still follows the selected actor. A distant ally can be outside the tighter view.
* The Soldier's firing view holds through the tested impact. The aim card avoids active displayed figures where space permits. The name, ring and forecast transfer together on the switching frame. A fast click still waits for a second click when a matching forecast has not yet been shown.
* The HUD groups actions under arms, class, common actions and gear. All 19 distinct Soldier buttons and glyphs passed clipping and overlap checks with zero scroll at 1024×640, 1440×810 and 1600×900 in both ready and aiming states. On narrower displays the existing scrolling layout remains available. Combat shows the newest event and shot shortcut. The full history remains available through **Combat log**.
* The ground, stone faces, undergrowth, canvas and hearth have new visual detail. Scouted actors remain fixed briefing figures. Neither shot placement nor combat framing uses undisclosed actor positions.

## Observations

[Play Mode](PLAY.txt) used an isolated copy of the scripted revision 54 Soldier turn and fresh Preparation. The 75% Sniper Shot hit Deep Dwarf 1 on 19 + 5 and dealt 18 piercing damage. The magazine went from 10 to 9 and revision advanced once. The clip holds the aim and impact screens around 21 sampled world frames. The HUD is absent during the world-only portion. Seven frames show the bolt. It is silent and was encoded from actual render targets. No physical-input or frame-rate claim follows from the video.

| Measurement | [Earlier build source](BASELINE.txt) | [Revised](PLAY.txt) |
| --- | ---: | ---: |
| Soldier height at 1024×640 | 35.94 px | 59.78 px |
| Soldier height at 1440×810 | 50.85 px | 92.14 px |
| Soldier and foes clear of the action dock and targeting strip at 1024×640 | 6/7 | 7/7 |
| Same check at 1280×720, 1440×810 and 1920×1080 | 7/7 each | 7/7 each |
| Editor camera render call median at 1440×810 | 10.504 ms | 11.989 ms |
| Editor camera render call p95 | 17.204 ms | 15.979 ms |

The revised 1440×810 impact also framed all seven figures. The probe projects displayed mesh vertices and active HP lines. Its bounds check excludes occlusion by other models and does not establish framing for every formation. Captures were inspected separately. An early probe used the wrong skinned-mesh scale and failed its 1920 panel conversion. Both runs here use the corrected projection. The final probe also measures after impact.

The timing sample comprises 5 warmups and 30 Camera.Render calls in Editor Play Mode, without readback, encoding or HUD composition. Driver stalls are possible. The median rose and the p95 fell. The isolated baseline project logged a Visual Scripting YamlDotNet path error and a Burst assembly-resolution diagnostic for UnityPipeline.Microsoft.CodeAnalysis. Both scene probes finished. These timings do not establish a speed improvement, GPU time, load time or Windows frame rate.

## Retained checks

* [63 input checks](SCENE.txt) and [37 render checks](PLAY.txt) used virtual devices. The input runner tested the held prompt, same-frame name and ring transfer, rapid target and mode changes, revision replacement, the visible ground ring, scouted exclusions and log shielding. Its 1440 screenshots use mapped pointer coordinates. The field probe is the source of the gameplay images above.
* [564 HUD assertions](HUD.json) include [Overwatch, turn-limit review and a supported seed-1 Mercy decision](HUD_SOLDIER.txt), [protective reactions](HUD_PROTECTIVE.txt), [Bolstering Presence](HUD_GUARDIAN.txt), [poison](HUD_POISON.txt), [healing and ambush attacks](HUD_OPENING.txt), and [victory with terminal save equality](HUD_CHECK.txt). The [Mercy prompt](mercy1024.png) is a supported earlier source-host case, separate from the c1 fixture.
* [Source manifest](SOURCE.json), [Unity compilation](UNITY_COMPILATION.json), [static validation](PACKAGE.json), [native compilation](FOUNDATION.json), [28 focused cases](FOCUSED.json), [Windows build](BUILD_RESULT.json), [shot details](SHOT_REVIEW.json), [packaged comparisons](PARITY.json), [render hashes](RENDERS.json) and [review scope](ACCEPTANCE.json) retain the checks and limitations.

## Reproduction

Follow the [preceding setup](../2026-12-20-campfire-aim/README.md) for the nine scripted inputs and supporting suites. Use `engine/artifacts/campfire-polish-pass` for this run, with the nine files under `inputs`. Copy the retained Scene, Visual and Build PowerShell files as `capture.ps1`, `visual.ps1` and `build.ps1`, and the corresponding C# text files as `capture.cs.txt`, `visual.cs.txt` and `batch.cs.txt`. Use separate logs, a closed Editor and PowerShell 7 from `engine`. The wrappers stage temporary source for each run. Keep the player builds and fixture bytes local.

```powershell
$f='artifacts/campfire-polish-pass'
& "$f/capture.ps1" -Name pointer
& "$f/visual.ps1" -Name field -TimeoutSeconds 490
& ./tools/Validate-Package.ps1 -ResultsRoot "$f/package"
& "$f/build.ps1" -Name final01
```

Use the [prior four packaged commands](../2026-12-20-campfire-aim/README.md) with this output root and the [unchanged comparison script](../2026-12-20-campfire-aim/Compare.ps1.txt). The comparison ignores elapsed seconds only in ShotReview. To repeat the baseline visual test, run the visual probe against the prior commit in an isolated project with the same scene, settings, inputs and package versions. Use a short Windows path to avoid package path-length issues.
