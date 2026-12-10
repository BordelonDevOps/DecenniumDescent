# Campfire Ambush play guide

Launch `engine/artifacts/campfire-playable/Windows/CampfireAmbush.exe`. Keep the executable beside its `CampfireAmbush_Data` folder and the other files in `Windows`; copying the executable alone is insufficient. Use **Restart** for a fresh encounter if an earlier played state is displayed.

The scene presents four level-4 companions—Paladin, Cleric, Soldier and Thief—against six separate CR 2 Deep Dwarves. It runs the accepted source-built native **128** profile (`CreateRepositionPolicy`) through a **TEST_ONLY** Unity host. This is an exposed encounter: the party and enemies begin in the established tactical state, without a surprise or stealth opening. The current workspace also compiles preserved, unaccepted source129 Tactical Assessment code, but this scene selects source128; this is not an exact accepted-source128-only checkout.

## Current requested layout and controls

The latest reference-led HUD places four original class-crest cards at the bottom left, the selected companion's actual HP/resources along the bottom rail, and available icons in **Weapons / Common / Class** groups. A compact strip shows round and turn. Hovering a character shows its actual name, HP and applicable status at the top. The large permanent command panel is replaced by a contextual choice tray: it opens for an ability, a target, or a required response/stance. No hit percentage or unavailable ability is invented.

The current layout and routed-movement revision has an actual Editor probe recorded below. Earlier successful probes retain their own source/build identities; neither proves every shortcut or complete scenario behavior. The owned level-four kit is incomplete: see the [level-4 capability audit](LEVEL4_CAPABILITY_AUDIT.md). A missing icon can reflect a missing producer or the current native conditions; the bar is not a complete class catalogue.

- Click a party crest or companion to inspect and select them. Selection does not grant a turn or bypass the actual responder.
- Hover an icon for its name and explanation. Click it to open actual choices; selecting the icon spends nothing. Choose the intended target/variant explicitly.
- Click a reachable, free ground destination to request a route. The driver submits fresh available native `TacticalStep` commands, one at a time, paying their existing costs and rechecking the current state. It does not grant extra movement, free handling or a new movement rule.
- Click an enemy to approach a legal attack position when movement is needed and available, then open the actual attack choices. Approach is not an automatic attack: weapon, ability, grip, knockout handling and Press remain explicit choices.
- **Right-click** or **Escape** cancels a route. Manual selection, Save/Load/Restart and a different ordinary action also cancel it. Required reactions pause movement rather than being silently answered; their real continuations remain required.
- Resolve **Response required** and stance choices before continuing. The first Paladin turn offers Mercy beneficiaries; selecting nobody is an explicit available choice. The actual responder remains visible even while inspecting another companion.
- Use **End turn** when ready. **Auto enemy turns** is enabled initially; enemies choose admitted native commands, including their printed Heavy Blow.
- **Save** writes the native snapshot; **Load** restores it. **Restart** begins a fresh scenario. Save/Load uses `DecenniumTestOnly/campfire-source-v1.ddsave` beneath Unity's persistent-data folder.

Smooth movement and the **Run** animation are cosmetic interpolation between committed native positions, not a Dash/Run ability or additional movement allowance. Geometry, occupancy, action costs, resources, reactions and pending choices remain simulation-owned. The Soldier's repeating crossbow starts empty; follow its available handling and reload commands before firing.

## Controls

| Input | Action |
| --- | --- |
| Left-click free reachable ground | Request a route using currently legal native steps |
| Left-click enemy | Approach when needed/possible, then choose the actual attack |
| Hover character | Show actual target name, HP and status |
| Right-click / Escape | Cancel route |
| 1–4 | Select Paladin, Cleric, Soldier or Thief |
| Middle-mouse drag / W/A/S/D | Pan camera |
| Q/E | Rotate camera |
| F | Focus selected companion |
| Mouse wheel over the world | Zoom |
| Space | Submit an available End turn command |

Historical mouse interaction was checked in the earlier scene and standalone build. The earlier icon probe verified that enemy attack selection and action-icon filtering preserve native state, rendering six distinct target choices and twelve native weapon variants. Those observations predate the reference-layout/route changes. A synthetic `2` key attempt did not change selection and remains a failed keyboard attempt, not passing evidence for these controls.

## Floating combat feedback

Hit/miss labels and actual amounts arc above the affected character. The latest owner direction also requires a consistent palette for all named elements and larger orange criticals. **Fire is pure red (`#FF0000`)**. An actual recorded critical uses an orange **CRITICAL** header and amount (`#FF9A32`); the amount is size 84 versus normal 64, with a size-42 header. The smaller damage-type caption keeps its element color. These are presentation sizes, not damage multipliers.

Numbers describe committed changes, not rolled damage. **−7 HP** means seven actual hit points lost; **+2 HP** is the actual gain after limits. **TEMP** is shown separately for temporary hit points. Damage absorption is labeled only when the native damage record accounts for it; otherwise the text stays **HP LOSS** or **TEMP HP LOSS**.

| Color | Meaning when identified |
| --- | --- |
| Green | Actual HP recovery |
| Coral / amber / copper | Slashing / piercing / bludgeoning |
| Gold | Radiant |
| Pure red | Fire |
| Violet / magenta | Necrotic / corruption |
| Lime / mint | Poison / acid |
| Blue | Temporary-HP change |
| Muted gray | Miss |
| Neutral ivory | HP loss without safely attributable single type, or combined components |
| Icy blue / bright yellow | Cold / lightning — named presentation palette only |
| Purple / pink / pale lavender | Thunder / psychic / force — named presentation palette only |

The cold, lightning, thunder, psychic and force color entries are future presentation vocabulary; they do **not** add source128 damage mechanics, spells or abilities. The retained live arc witness is slashing, not a demonstration of every element or a critical. Text accompanies colors, and a settled Smite can name its actual weapon/radiant components under one total HP change. Save, Load, Restart, rejected commands and unchanged exact retries do not create new combat numbers.

The actual `play-probe-20261210T185203457Z.json` passed **82 checks, 39 commands including 25 enemy commands**, across frames **1→577**. It retained three timestamped hit images: `.hit.png`, `.hit-arc-600.png`, and `.hit-arc-1200.png`. Requested capture ages were **0.1 / 0.6 / 1.2 seconds**; recorded actual ages were approximately **0.3445 / 0.6251 / 1.2448 seconds**, at frames **66 / 76 / 95**. They show lateral sweep, ascent and slowing rise near the apex. These three samples do **not** prove the complete post-apex descent. The report also binds the genuine two-step route, explicit attack choices, actual −7 HP slashing result and exact public-control save/restore; Load/Restart added no popup.

## Current bounded correction checks

The corrected presentation probe `presentation-regression-20261210T192749595Z.json` passed **265 checks**, with **13 genuine native setup commands and two actual View response commits**. It loads two different supported saves at the same revision, checks the actual rendered state and legal markers, and executes an explicit Command Step accept and decline after restoring the pending offer. Each result matches the same command submitted to a restored native session byte for byte. These are API-driven Play Mode checks, not mouse-click evidence. The retained 1101×510 image shows distinct decline and destination labels.

The corrected main probe `play-probe-20261210T192802689Z.json` passed **82 checks and 39 commands, including 25 enemy commands**, with actual routed movement, attack/arc feedback and exact Save/Load restoration. Three actual Unity Edit Mode host tests passed, including genuine first-downed-actor continuation and exact restore; labeled classifier controls keep downed/dead summaries nonterminal. The longer all-party-down route remains unqualified after a later PolicyFailure, so this is not full-fight proof. Current Unity compile and final Console checks are clean. The corrected Windows Development build succeeded at **191,845,879 bytes, zero errors and zero warnings**; the coordinator observed fresh startup with all ten models and the HUD. This standalone check is startup-only, while the detailed response/restore/arc tests are Editor evidence. See the [correction supplement](review-fixes/README.md) for exact artifacts and limits.

Tactical Reposition uses its listed native destination choices and separate allowance. Ordinary highlighted-ground point-click routing continues to use TacticalStep; it does not silently spend Reposition movement.

## Presentation limits and retained evidence

The supplied models and animations are placeholders. The Soldier has no held-dagger mesh or authored melee-strike clip; its generic command cue does not establish an attack mechanic. The Thief lacks a separate held-dagger mesh, and its combined stowed-dagger mesh cannot display only one remaining dagger. Dropped equipment is hidden on the body and has no dedicated ground mesh. Unconscious characters use a visual tilt; the Death clip is reserved for actual death. Contact, grips and generic animation aliases remain rough.

Trees, fire, bedrolls, chest, ground texture and surrounding rocks are cosmetic. They grant no inventory, cover, damage or other rule. The established blocked native cell remains blocked.

The earlier icon/vertical-feedback Editor probe passed **39 commands, including 25 enemy commands**, with ten instantiated/rendered models, exact snapshot-byte restoration, and a real **−7 HP · SLASHING** popup. Load and Restart added no popups; Restart left a fresh encounter. Its screenshots show the earlier icons and colored feedback, and its Unity compilation/Console checks reported no errors or warnings. Later reference-layout, routed movement and arcing/fire-red feedback must be bound to their own final reports. Earlier build identities remain in `PRE_ICON_DELIVERY_VERIFICATION.json`. These checks do not establish the complete owned level-four kit, full engine coverage or a finished campaign.

The retained pre-correction Windows build succeeded at **191,842,495 bytes, 0 errors and 0 warnings**. The separately observed pre-size-adjustment player had the same reported total byte count, but its historical executable/binary hashes were not captured. That observation retains the feedback source hash and source-size version only; it does not establish either binary equality or a different executable hash. See `WINDOWS_MANUAL_ARC_PRE_SIZE.json` and the [bounded correction supplement](review-fixes/README.md). The corrected Player is separately bound to its actual build/startup results above.

The owner's actual ambush request now has a retained GPT/Codex source/API conference; **precombat setup is not implemented**, and actual map/awareness bindings remain separate from this presentation correction. The current prototype remains an exposed encounter, with the incomplete owned level-four kit documented in the [capability audit](LEVEL4_CAPABILITY_AUDIT.md). This is not a claim that the full campfire ambush or full class kits are ready.
