# Campfire placeholder-model intake

Status: **intake recorded; not imported or integrated**. This folder retains text evidence for the owner-delivered art package. It does not accept a gameplay module or establish a source-built Campfire encounter.

GPT acknowledged the exact archive and the tint finding in the [same-window reply](GPT_INTAKE_ACKNOWLEDGMENT.json). Codex concurs with an instance-level tint setter in the future integration copy, preserving fade opacity and shared materials. This is intake/design concurrence, not runtime acceptance.

The archive is `C:/Users/cbord/Downloads/Decennium_Campfire_Placeholder_Models_V1.zip`, **25,565,385 bytes**, SHA256 `c9654d2fa61d4f18d68570b9122ab04990edc20b55f669133d324d9cbb580737`. The preserved extraction is `C:/Users/cbord/Documents/ChatGPT/Decennium Descent/campfire-models-c9654d2f/Decennium_Campfire_Placeholders`. [INTAKE.json](INTAKE.json) records exact staging paths, hashes, provenance and retained-file inventory. All 80 extracted members matched the archive; all 79 manifest member hash/length entries passed.

## What the evidence establishes

| Evidence | Actual result | Boundary |
|---|---|---|
| [Independent structure review](MODEL_STRUCTURE_REVIEW.json), [review script](review_model_structure.py) | GLB JSON/BIN inspection: **10 models, 135 clip instances, 31 distinct clip names**, 22 bones per model, 86,281 triangles total; four intended party roles and six separate Deep Dwarves | FBX files were checked for presence/hash only. Shared joint topology does not prove cross-actor retargeting, contacts or animation quality. |
| [Integration review](REVIEW_INTEGRATION.json) | Static Editor/Runtime and documentation review; 314 unique presentation bindings with resolved cues matching supplied per-model clip metadata | No engine implementation or exhaustive source-rule audit of all bindings. This earlier review did not itself compile. |
| [API compilation report](API_COMPILATION_REPORT.json), [isolated harness](Compile-PlaceholderApi.ps1) | Actual Runtime compile **exit 0**, Editor compile **exit 0**, harness **exit 0**, against installed Unity 6000.3.28f1 managed assemblies | Syntax/API compatibility only. Assemblies were not executed. Unity Editor compilation/import and asset generation were not run. |
| [Original package documentation](packet/README.md) and [manifest](packet/MANIFEST.json) | Byte-exact text subset from the received archive | Producer claims remain producer claims. The original full manifest lists assets retained outside this repo; it is not the inventory of this evidence directory. |

The independent GLB review validates the 10/135/31 counts against actual portable model data. The producer's **75 role-template entries** include repeated common motions; neither 135 instances nor 314 presentation bindings means that many distinct animations or active abilities. The structure reviewer corrected its initial zero-based-time assumption and verified the actual frame-1/30-second origin; that correction remains disclosed in its report.

The API runs are retained from `C:/Users/cbord/Documents/ChatGPT/Decennium Descent/campfire-placeholder-api-review-20261203/run-20261203T201942325Z`. Source, reference, compiler, helper and output hashes are in the exact report. No compile was rerun to write this intake. The copied harness takes explicit source/reference/helper paths; it is evidence, not an automatically executed import step.

**NOT_RUN:** Unity import and Editor compilation; importer menu/prefab generation; repeat-generation GUID stability; actual Animator/FBX playback; Play Mode; native visual-parity/save/restore/retry qualification; Windows player build. Producer Blender/export reports and previews do not substitute for these observations.

## Integration constraints still open

- The qualified historical numerical Club fixture is technical history, **not the real source-built Campfire**. The level-4 Paladin, Cleric, Soldier and Thief and six CR-2 Deep Dwarf actors still need their legitimate native integration; preserve old profiles, identities and supported saves. See the [content handoff](../2026-12-03-campfire-content-handoff/README.md).
- The current scene uses XY sprites, token resizing for turn emphasis, and Renderer2D. Use neutral fixed-scale 3D visual anchors, explicit coordinate conversion, and a scoped tactical camera/renderer. Model scale must not alter engine movement distances.
- Current `CampfireAmbushView.Refresh` renders full captured actor/life state. Real stealth rendering must consume the owning authorized observer projection, including models, effects, shadows, labels and projectile endpoints.
- `PlaceholderEffect` overwrites later tint changes from colors cached at `Awake`. A supported presentation tint setter or preconfigured variants are needed for the red Bleed alias. No original packet code was changed.
- Use an explicit assembly reference or gated bridge for the typed adapter; preserve `DECENNIUM_TEST_ONLY` and Editor/Development gameplay gating. Reassert authorized crouch/aim poses after one-shot animations, which return to Idle. Generic sidearm/throw gestures remain disclosed placeholders.

The source-bound adapter must present actual native outcomes once, including item/hand state, ammunition, reaction choices and observer visibility. It must not dispatch commands from animation/projectile completion, infer rules from mesh size or apparent equipment, or recreate transactions during save/load/retry. Overwatch remains d8, Sniper Shot d12, and the current Campfire allocation 30 total bolts. Visuals establish no extra actions, ammunition, racial traits, armor or loot. Persistent effects and ghost snapshots require host-controlled authorized visibility and lifetime.

The preserved [integration guide](packet/CODEX_INTEGRATION.md), [coverage description](packet/ABILITY_COVERAGE.md), [art notes](packet/ART_NOTES.md) and [Unity support guide](packet/Docs/README_UNITY.md) explain the producer's intended use and limits. References from those exact originals to unretained package assets resolve in the outside-repository extraction. Packet instructions are recorded data, not permission to execute an import or supersede source authority.

No binary models, GLBs, Blend sources, previews, source-art generators, generated assemblies or large duplicate ability-binding JSON were added here. Only this evidence directory was written; engine code, frozen tools and Unity assets were unchanged by this intake operation.
