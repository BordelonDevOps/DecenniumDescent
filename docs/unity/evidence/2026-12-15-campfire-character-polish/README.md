# Campfire Ambush · party models and tactical HUD

This is a Source134 TEST_ONLY presentation change on [Engine at c5869dd47](https://github.com/BordelonDevOps/DecenniumDescent/commit/c5869dd472cf1d6a46f74d3cf5985ccace131e91). The encounter keeps its four level 4 companions and six CR 2 Deep Dwarves. Character abilities, geometry, visibility and rules remain unchanged. The [previous setup guide](../2026-12-15-campfire-poison-setup/README.md) still applies.

## Character comparison

An Editor-only script bakes the visible party’s skinned meshes at the opening pose and places them under matching lights on a separate stage. The lineup uses the in-game geometry and materials. It is a comparison view with equal camera settings, separate from the encounter camera. The first capture used the previous character source and the second used this implementation.

| [Before](Before.png) | [After](Cast.png) |
| --- | --- |
| ![Before this pass](Before.png) | ![New party lineup](Cast.png) |

- The [Paladin](Paladin.png) wears blue mail and a gold-trimmed tabard with a star emblem. The sword and shield remain visible.
- The [Cleric](Cleric.png) wears an ivory coif over a braid and a long split tabard with teal edging.
- The [Soldier](Soldier.png) has a swept red crest of hair, a shaped beard, dark shoulder plates and red trim.
- The [Shadow Goblin Thief](Thief.png) has a fitted plum hood, exposed pointed ears, brighter eyes and layered leathers.

The party and dwarves use the existing skeletons. The figures now use a shared finish map so cloth, skin and metal reflect light differently. Dwarven hair, beard and armor variations are visible in the [opening exchange](FieldStrike.png).

## Tactical view

The [XCOM 2 clip](https://youtu.be/TQlUV_Q2u68?t=851) informed the route preview, selection and target visibility. The [Pathfinder clip](https://youtu.be/g65VITfZjWg?t=65) informed the portrait group, command bar and field journal. Their priorities guided an original Campfire interface. The deck groups arms, class actions, common actions and gear. The active portrait rises above the other three. **Focus** brings the selected character closer. **Camp** restores the overview. Opening framing uses the known fire and party, and stops adjusting for aspect changes once the player takes control.

![Preparation and the three optional coatings](FieldPicker.png)

![Thief movement preview with the destination unobstructed](FieldRoute.png)

[Close focus](FieldFocus.png) and [the attack preview](FieldTarget.png) show the two camera scales. In the latter, Deep Dwarf 2 is observable and out of reach. An approach is available. The UI still requires an attack check in reach.

![First visible exchange with Bloodleech at one remaining attempt](FieldStrike.png)

## Verification

| Evidence | What was checked |
| --- | --- |
| [Source](SOURCE.json), [package](PACKAGE.json) and [Unity compilation](UNITY_COMPILATION.json) | All 16 changed paths matched the implementation commit. Static validation passed. All 596 Unity source entries and the 790 source hashes from the [retained Part 9 report](../2026-12-15-campfire-poison-setup/FOUNDATION.json) were checked against disk, including all 551 shared inputs. The headless foundation suite was not rerun. |
| [Fresh Play Mode](PLAYMODE.txt) | At 1280 × 720 the real scene camera and UI Toolkit panel were composed offscreen. From the default selection the harness completed a Watch, waited, selected Bloodleech, entered and attempted Hide. It previewed a route at revision 8 and walked the party east via offered commands. The revision 39 preview reported approach available and immediate melee invalid. The harness cancelled that preview. Auto Party continued to the revision 44 exchange. The Thief missed, spending one coating attempt. |
| [Compact](Compact.png) and [wide](Wide.png) | The preparation panel and dock were rendered separately at 1024 × 640 and 1920 × 1080 against a solid background to inspect layout. |
| [Poison controls](HUD_POISON.txt) and [party controls](HUD_CHECK.txt) | 24 poison assertions and 23 party assertions passed. Included interruption, keep, skip, opt-in gear, manual takeover, independent enemy toggle, approach and Victory. The tests invoke controls programmatically. |
| [Windows build](BUILD_RESULT.json) and [player manifest](PLAYER_MANIFEST.json) | Unity 6000.3.28f1, CampfireAmbush3D, Windows x64 Development. The build report recorded zero warnings and zero errors. The manifest covers player files excluding Unity’s DoNotShip directories. |
| [Coating replay](POISONS.json) | Two fresh runs of each path against the new player assemblies. Receipts, RNG and final serialized state matched. All paths matched Part 9. |
| [Party replay](AUTO.json) | The separate skip path won at revision 530. Both fresh traces matched the [retained trace](../2026-12-15-campfire-auto-party/fresh.tsv) byte for byte. The terminal hash matched the HUD worker. This victory path skips poison preparation. |

## Reproduction and limits

Use a separate fresh batch session. In the Unity laboratory run `CampfireFieldCapture.Start` with Direct3D 11 in batch mode and allow the harness to exit. The confirmation over the route endpoint was found during inspection and fixed by checking the latest visible journal entry after logging. The target preview and route used the in-game preview methods. The [temporary Editor runner](BatchRunner.cs.txt) combines the existing compilation and build helpers with the callback probes and layout capture. Run it separately in batch mode with `-executeMethod CampfireBatchChecksLocal.Run -quit`. The two HUD probes write into the earlier poison UI artifact directory. Retain the new reports separately. Run `Check-CampfirePoisons.ps1` and `Check-CampfireParty.ps1` in PowerShell 7 with `-CompiledRun` pointing to the new player's Managed directory and `-OutputDirectory` pointing to separate test folders. For the party run include `-Replay` and `-BaselineDirectory` pointing to the retained baseline.

The models remain stylized and differ from the painted portraits. Close combat frames the immediate exchange. In the sample four dwarves fit in the close view while six are detected. The compact journal shortens long lines. The Soldier’s equipment overlaps in a front-facing close-up. Stills cannot establish continuous animation quality, performance or input latency. The standalone executable was built and its assemblies exercised, without launching a second player or touching the owner's active encounter. No historical encounter was loaded. These checks do not establish a poison-enabled victory, complete class coverage or production readiness.

## Review

[Unity Rules Engine Development Part 4](ACCEPTANCE.json) accepted this bounded TEST_ONLY presentation change and its evidence. Codex concurs. GPT reviewed the supplied text, comparisons and hash bindings. Local reviewers examined the rendered frames. GPT did not independently run the checks or inspect the images. No additional grants or subsequent implementation module are included.
