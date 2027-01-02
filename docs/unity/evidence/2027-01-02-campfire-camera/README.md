# Build16 • planning the Campfire ambush

The player can inspect the campsite and keep an aim without issuing a command. This is a TEST_ONLY Unity presentation change for Engine, based on Build15 at `f44d801d10eb4b60e88155faf817e213ac223a01`. No native simulation, save format, character data, RNG or campaign authority changed.

## Playing

- Pan with WASD or middle drag. Rotate with Q/E or the small left and right camera controls. The wheel zooms toward the ground under the cursor.
- Taking the camera clears the automatic destination and turns off Follow combat. The view stays yours, even across turns. Resume from Free cam or use the menu. Focus or F frames your actor. Camp frames the party and the contacts the scenario permits.
- Select an attack and aim. While a valid aim is held, Target or T centers the subject without spending the action. An area aim keeps its cell. Click a new target to switch. Confirm on the actual intended target when the forecast is current. Cancel with right-click, Esc or Cancel. A held ring is never an attack order.

## Design and safety

The owner’s [gameplay reference](https://www.youtube.com/watch?v=UXYTZcUjIWs&t=3252s) shows the camera scouting ahead of a character with action choices still available. The [day camp](https://bg3.wiki/wiki/File:Campsite_Wilderness.png) and [night camp](https://bg3.wiki/wiki/File:Camp.jpg) informed the use of distinct shelter silhouettes, low clusters of gear and an open hearth. The tents, guy ropes, folded bedding, provisions and cookware are original runtime meshes. They share material batches and introduce no new colliders, game cells, cover, loot, hazards or concealment.

A bookmark belongs to the same presentation snapshot, options list, revision, acting character, target kind, mode and unit or exact ground coordinates. It is discarded on replacement, cancellation and interruption. Scouting, visibility, fire consent, mandatory responses and the real command picker still govern. Moving the camera discards the old pointer forecast. Camera HUD clicks do not submit world commands. Clicking mid-ease stops on the displayed pose. No command is queued to execute after travel.

The original review conversation agreed on manual camera ownership, independent target intent and current authorization, visual-only art, cancellation and replay regression. Independent source review of the pilot caught rapid re-clicks, camera easing stealing a click and out-of-reach retargeting. The final candidate addresses those paths.

## Evidence and reproducibility

- The source manifest lists the runtime package changes and the separate Unity host test path. The repository path manifest maps each file to the reviewed bytes. The full-index patch covers 13 files on the parent. The host scene and project input come from the same isolated Unity 6000.3.28f1 project used for Build15. Generated player binaries and caches stay local.
- `Validate-Package.ps1` ran on both the pilot and the final package. `Test-Foundation.ps1 -CaseName duplicate_is_idempotent` and 53 focused cases ran once on the pilot. The final check recomputed all 888 native source hashes and matched the four compiled assembly digests, the exact control list, runner and case results. These C# cases cover the shared simulation, not the Unity camera. The actual changed Unity host, presentation and tests were compiled and exercised separately.
- `pilots/Pilot16` retains the preliminary host tests. The pilot Windows build passed and was inspected at 1024 × 640. Its automated Windows replay pass was deferred to the final player. Evidence for the final candidate is kept separately.
- To reproduce the live check, launch the Windows Development player on fresh seed 1. Optional flags `-campfireTiming -campfireCameraStills` capture up to twelve settled camera views in the game's local test captures folder and log the pose and aim-held flag. Image capture can perturb frame times. These samples test interaction, not a frame-rate or hardware latency target.
