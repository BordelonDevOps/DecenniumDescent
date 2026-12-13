# Campfire presentation refinement — 2026-12-12

This is a presentation-only refinement of the accepted source133 Campfire demo. **Owner visual acceptance remains OPEN.** GPT has now accepted this bounded increment; see [FINAL_ACCEPTANCE.md](FINAL_ACCEPTANCE.md). These results do not claim a completed battle or new native rules. Existing source131/132/133 qualification and saved evidence remain intact.

The current change comprises nine files under `engine/com.decennium.foundation/Laboratory/Unity/`: `CampfireAbilityTargeting.cs`, `CampfireAmbush.uss`, `CampfireAmbushView.cs`, `CampfireApproachControls.cs`, `CampfireHudLayout.cs`, `CampfirePointAndClick.cs`, `CampfireSoldierReadiness.cs`, `CampfireTacticalWorld.cs`, and `CampfireWaystationPresentation.cs`. They refine camera framing and manual pan, cursor route/target feedback, action costs, party/resource readability, and preparation controls. Core, Persistence and LabModel gameplay rules are unchanged by this refinement.

The design references and inspected video timestamps are retained in [Campfire UI visual references](../../CAMPFIRE_UI_VISUAL_REFERENCES.md). They guide original presentation; they do not supply game mechanics, imported assets, or evidence of owner approval.

## Intended controls

- Select a companion with its portrait, a visible party model, or keys **1–4**. Selection inspects that companion; it does not grant a turn or spend an action.
- Hover free ground for a prospective route and destination hint; click to request movement. The driver reacquires actual native options for every step and stops for movement limits or required responses. Hidden enemies are not exposed by target previews.
- Select an ability, inspect its actual target/choice and displayed cost, then confirm a lawful target. Green indicates a currently admitted target; amber indicates a conditional melee approach; red indicates an unavailable target. Approaching does not guarantee an attack. An opening declaration is followed by initiative, with attack costs paid only when the attack is lawful on the actor's turn.
- Use **W/A/S/D** or middle-mouse drag to pan, **Q/E** to rotate, and the wheel to zoom. **F** or a portrait double-click explicitly focuses the selected companion. Manual pan takes control of the displayed camera position; selection does not continuously follow or recenter it.
- **Escape/right-click** clears current targeting or navigation intent through the existing controls. The existing menu and preparation-cancellation behavior remains authoritative. End Turn (or **Space**, when a current End command exists) submits the admitted native command. Soldier Reload exposes actual magazine/reserve and preparation requirements.

## Retained results and their limits

| Evidence | Observed result and scope |
|---|---|
| [REFINEMENT_PROBE.json](REFINEMENT_PROBE.json) | **PASS — 146 checks, one actual View command**, source133 at 1260×709. A genuine BeginCampfireApproach is followed by pure preview checks, including active-route preservation, hidden-enemy rejection, cursor bounds/width/picking, all four party cards, and each companion's resource rows/text. The probe preserves exact native bytes/RNG during presentation reads and restores the original session/camera. It suspends the cosmetic World update while inspecting layout; it is an Editor API probe, not a physical mouse or route-execution claim. |
| [targeting/report.json](targeting/report.json) | **PASS — 27 checks** on genuine prepared **legacy source132** sessions. Arranged View/reticle calls verify amber conditional approach, red invalid target, green actual Divine Smite, no native mutation from hover, and exact equality with the same admitted native command. Owner saves are unchanged. [Smite screenshot](targeting/smite-green.png); [approach screenshot](targeting/approach-amber.png). This is not source133 targeting coverage or physical mouse evidence. |
| [UNITY_COMPILATION.json](UNITY_COMPILATION.json) | Current final Unity assembly/DLL hashes and exact compiled source bindings, after the resource-row, cursor-width and wheel-input fixes. The eight C# files in this presentation delta match the recorded UnityLaboratory inputs; USS is separately hash-bound in the retention manifest. |
| [UNITY_EDITMODE.json](UNITY_EDITMODE.json) | **3/3 PASS** on the final Unity compilation: source host/restoration, living zero-HP continuation/restoration, and the downed-display classifier. This is a bounded host integration gate. |
| [NATIVE_COMPATIBILITY.json](NATIVE_COMPATIBILITY.json) | **1/1 PASS**, `campfire_approach_preparation_lifecycle`, run `run-20261213T042330969Z-2e880f53`. This compile/report predates the final presentation-only View/USS resource-row adjustment; it qualifies its recorded native inputs, not every final presentation file. |
| [PACKAGE_VALIDATION.json](PACKAGE_VALIDATION.json) | **PASS**, static run `static-20261213T042252605Z-154f020c`. This also predates the final View/USS adjustment. It is the recorded package/source-boundary check, not a later player build or fresh full-suite run. |

The final copies of the two API reports come from `refinement-20261213T043918088Z` and `targeting-polish-20261213T043921710Z`. The refinement report's World source hash matches the final wheel correction and current Unity source/DLL binding. The earlier reports remain at their original artifact paths; their hashes are recorded as superseded bindings in the retention manifest.

The coordinator additionally performed an **actual Editor mouse smoke** on source133. Starting from a loaded genuine headless before-Smite checkpoint, the coordinator observed wheel zoom-out/zoom-in and portrait double-click focus, then physically clicked **Choose opening target** and **Deep Dwarf 2**. Native readback showed the paid Divine Smite reducing that target from **68 to 57 HP**, Conviction from **5 to 4**, and spending the Cleric's Action. This is a genuine headless history prefix followed by an observed Editor mouse suffix; no owner save-slot writes or standalone-player execution are claimed for this smoke.

[Source133 targeting](SOURCE133_TARGETING.png) was captured **before the final wheel-only correction**. [Paid Smite click](SOURCE133_SMITE_CLICK.png) and [close focus](SOURCE133_CLOSE_FOCUS.png) are from the **final wheel-corrected revision**. The correction follows the installed Input System 1.20 default normalized wheel input: the prior `×0.009` gain was almost inert; the new gain is `×0.8`, with `/120` normalization only for an explicitly selected Windows platform-specific range. It changes camera presentation, not native state or action costs. The two API probes do not themselves establish physical mouse behavior; the coordinator's observation supplies that separate evidence.

The coordinator owns the final rebuilt player, current commit binding and any further Windows delivery record. Those records will be added separately; the observed Editor smoke does not substitute for owner visual acceptance.

[RETENTION_MANIFEST.json](RETENTION_MANIFEST.json) records original artifact paths, copied byte counts/SHA256 hashes, and the nine current presentation-source hashes. Original reports, screenshots and accepted native evidence were not overwritten. Build/delivery evidence can be added separately without relabeling these narrower checks or closing owner visual acceptance.

## Final player and visual inspection

[BUILD_RESULT.json](BUILD_RESULT.json) records the final Windows Development Player: **Succeeded, zero build errors and warnings**, 200,106,495 bytes. [PLAYER_BINDING.json](PLAYER_BINDING.json) binds its executable, Unity runtime, Decennium DLLs and final presentation sources. Local player: `engine/artifacts/campfire-refinement/player-20261213T044355Z/CampfireAmbush.exe`. Generated player binaries remain local artifacts.

The coordinator launched that exact player at 1024×768 and physically selected Paladin, Cleric and Soldier. Portraits, resource rows, the Reload0/5 control and30 reserve were visible and readable. The compact glyph rule had enlarged portrait crests; final USS restores15px crests and prevents SELECTED wrapping. This stylesheet-only correction follows the API reports; the final player smoke covers it. Native source and compiled C# inputs did not change afterward. The owned player was closed; the Unity Editor was reopened in fresh preparation for the owner. No save slot was written.

[Preparation](SOURCE133_PREPARATION.png), [targeting](SOURCE133_TARGETING.png), [paid mouse-click Smite](SOURCE133_SMITE_CLICK.png), and [close focus](SOURCE133_CLOSE_FOCUS.png) retain observed frames. The targeting image predates the wheel sensitivity correction; the other combat images include it. The preparation image includes final USS. The mouse smoke used a genuine retained source133 before-Smite checkpoint followed by actual UI input, not a fabricated combat state.

[VISUAL_AUDIT.json](VISUAL_AUDIT.json) records active rendering and camera state. No Default-Material references or white HUD panels were found. The flame's white startColor is intentional: the enabled colorOverLifetime gradient supplies yellow/orange/red fire color (CampfireTacticalWorld.cs). Portrait and icon tints preserve their artwork. [UNITY_CONSOLE.json](UNITY_CONSOLE.json) distinguishes historic pipeline error counters from current groundTruth: zero current errors, no compilation failure. The player log retains a URP shadow-atlas downscaling warning; it is not a build failure.

Coordinator score for this bounded placeholder demo, not owner approval or AAA art completion:

palette discipline: 3/5 — gold/charcoal HUD, earth/green terrain, warm hearth; no default material/panel flags.
style uniformity: 3/5 — consistent original HUD and existing stylized models; environment art remains simple.
lighting depth: 3/5 — localized warm campfire separates from cool terrain; broad scene lighting still needs later art work.
silhouette: 3/5 — equipped characters and selected rings remain distinguishable at the closer camera; models remain placeholders.
UI intentionality: 3/5 — aligned portraits, stable icons, separate budget/resource rows and compact Reload.
feedback visibility: 3/5 — cursor target and cost, native HP change and spent-resource states visibly respond to the actual click.

Fix passes corrected cursor-hint width, Cleric resource collisions, normalized mouse-wheel sensitivity and compact portrait crest sizing. Owner visual acceptance remains **OPEN**. No successor module, Feint or native qualification restart.
