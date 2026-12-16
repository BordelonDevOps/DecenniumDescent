# Campfire Ambush · faces, costumes and equipment poses

[Implementation c781ebb6f](https://github.com/BordelonDevOps/DecenniumDescent/commit/c781ebb6fa0963b6f0ca95174f94af6f7c67e059) on Engine updates the existing Source134 TEST_ONLY models. The ten supplied rigs retain their hierarchy, inventory visibility, actions, movement authority and pick volumes. The scenario remains the four level 4 companions against six CR 2 Deep Dwarves.

## Opening party

| [Previous](Before.png) | [Refined](Cast.png) |
| --- | --- |
| ![Earlier party](Before.png) | ![New party](Cast.png) |

The gallery bakes visible live meshes into an isolated, temporary stage. It uses the same lighting, front camera angle, resolution and fitting method for both passes. Silhouettes determine the final scale. Compare the [earlier rear view](BeforeRear.png) with the [current one](Rear.png) to see the cloak patterns from above.

- [Paladin](Paladin.png) has swept hair, a tapered beard, layered blue armor and gold trim.
- [Cleric](Cleric.png) has a sculpted profile, ivory hood, braid and overlapping teal and ivory plates.
- [Soldier](Soldier.png) has a braided beard and red shield. When both props are visible the hands stay apart. After the approved equipment change the hands ease into the prepared pose.
- [Thief](Thief.png) keeps the Shadow Goblin silhouette, pointed ears, fine hood edging and fitted dark leathers.

![Party after the optional equipment preparation](Prepared.png)

In two separate fresh Editor runs, the opening pose showed the Soldier's shield and held prop. The equipment study chose Skip, opened the existing gear consent dialog and invoked the opt-in callback. Revision 10 confirmed five bolts, no shield renderer and a visible held prop. The [test log](PLAYMODE.txt) includes both assertions. No save slot was loaded.

## In the encounter

![First east step during the approach](FieldStep.png)

The fresh Watch and Bloodleech path ran through the Hide attempt, an eastward step and detection. The [target preview](FieldTarget.png) showed an available approach to Deep Dwarf 2 at revision 39. The harness cancelled that preview. Auto Party continued to a [visible exchange](FieldStrike.png) at revision 44. The miss spent one coating attempt. The camera and UI Toolkit panel were rendered offscreen at 1280 × 720.

![Four observed Deep Dwarves](Dwarves.png)

The Editor gallery sampled the first four visible enemy health flags allowed by the current observation check, including [Deep Dwarf 2](DeepDwarf2.png) and [Deep Dwarf 3](DeepDwarf3.png). It does not activate hidden models.

## Rendering cost

| Opening body | Previous vertices | Current vertices | Visible mesh parts, both runs | Current distinct materials across visible parts |
| --- | ---: | ---: | ---: | ---: |
| Paladin | 8,984 | 15,669 | 4 | 3 |
| Cleric | 7,728 | 13,089 | 4 | 5 |
| Soldier | 8,621 | 15,560 | 5 | 8 |
| Thief | 6,753 | 12,008 | 4 | 5 |

The party total rose from 32,086 to 56,326 body vertices. The bodies still use one shared material. The new Soldier shield uses that same material. The opening baseline recorded mesh parts and vertex counts only. The shared color texture grew from 32 × 40 to 96 × 3840 RGBA32. The baked value and texture grain follow the existing bones. There is no per-frame texture generation.

| Scene render with blocking pixel read | Previous median / p95 | Current median / p95 |
| --- | ---: | ---: |
| Opening | 9.465 / 10.765 ms | 9.446 / 11.316 ms |
| First visible exchange | 8.813 / 9.133 ms | 9.625 / 10.080 ms |

One Direct3D 11 Editor run per version. Each sample used the same 1280 × 720 scene target, four warmups and 21 timed renders with a blocking read of one pixel. The comparison includes synchronization overhead. The combat median increased by 0.812 ms (9.2%) in this sample. This does not estimate standalone frame rate, startup time or input latency.

## Checks and reproduction

| Evidence | Scope |
| --- | --- |
| [Source bindings](SOURCE.json) and [Unity compilation](UNITY_COMPILATION.json) | Exact seven changed files. Checked all 596 Unity source entries and 790 headless source hashes. The 551 shared entries agree. |
| [Package](PACKAGE.json) and [focused test](FOUNDATION.json) | Static package structure and one fresh ordinary Watch and poison case. No full engine regression claim. |
| [Poison UI](HUD_POISON.txt) and [party UI](HUD_CHECK.txt) | 24 and 23 checks respectively, including takeover, opt-in gear handling, fresh approach, and the skip path to victory. |
| [Windows build](BUILD_RESULT.json) and [manifest](PLAYER_MANIFEST.json) | Unity 6000.3.28f1, CampfireAmbush3D, Win64 Development, zero build errors or warnings. The Core, Persistence and LabModel DLLs match the previous build. The manifest excludes the DoNotShip folders. |
| [Coating comparisons](POISONS.json) and [party replay](AUTO.json) | Five paths repeated twice against the new player assemblies. The separate skip path won twice at revision 530 and matched the [retained trace](../2026-12-15-campfire-auto-party/fresh.tsv) and HUD terminal hash. |

Use isolated batch runs with `-force-d3d11 -executeMethod CampfireFieldCapture.Start`, first with `-campfireGearStudy`, then without. The harness exits itself. Capture outputs go to `engine/artifacts/campfire-polish`. The earlier comparison used the parent runtime source with the measurement harness. The [temporary batch runner](BatchRunner.cs.txt) combines the existing compilation and Windows build helpers and invokes the two HUD probes. Run separately with `-executeMethod CampfireBatchChecksLocal.Run -quit`. Run `Validate-Package.ps1` and `Test-Foundation.ps1 -CaseName campfire_approach_real_watch_and_ordinary_poison` in PowerShell 7. Run the two Campfire managed checks against the player Managed folder using the [previous procedure](../2026-12-15-campfire-character-polish/README.md).

## Limits

Local reviewers inspected the frames. The rear angle shows the Paladin's arrow tips projected over the hair and an uneven teal edge below the Cleric's hood. The upper-left controls partly cover the Soldier while focused on the Thief. Dwarves have distinct faces and colors but similar resting stances. These stylized models remain simpler than the portraits. The captures sample poses and cannot rule out clipping throughout animation. The player's live session stayed untouched. Physical pointer interaction, standalone performance, a poison-enabled victory, complete class coverage and production readiness are outside this result.

## Review

[Unity Rules Engine Development Part 4](ACCEPTANCE.json) accepted this TEST_ONLY character refinement and its evidence for publication. Codex concurs. GPT reviewed the supplied descriptions, results, hashes and local visual inspection findings. GPT did not inspect the images directly or run the tests. No successor was started.
