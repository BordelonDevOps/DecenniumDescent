# Codex integration — Campfire placeholder assets

Integrate these visuals into the current Campfire proof of concept without replacing its shared-C# mechanics or accepted state. This is a presentation package and an integration checklist, not a claim of a completed encounter or passed Unity build.

## 1. Inspect before importing

Read `README.md`, `ABILITY_COVERAGE.md`, `ability_visuals.json` and `README_UNITY.md`. Inspect a `.blend` source in Blender and the supplied previews. The authored role lists contain 31 distinct clip names, 75 role-template entries and 135 ten-model clip instances; individual export metadata/report hashes determine which exact generated files are being integrated. Do not substitute a count for checking an artifact.

The intended models are Paladin, Cleric, Soldier, Thief and DeepDwarf01–06. Their handoff/content identifiers are C01–C04 and camp.deep-dwarf.01–06 respectively. These labels do not assert the actual native actor IDs in the current checkout. Map each model to the correct existing native actor ID, preserving receipt/save provenance; do not rename historical identities to fit the asset labels. Their provisional proportions and colors are visual choices, not authoritative hitboxes, species abilities or inventory records.

## 2. Import the isolated asset subtree

1. Preserve the existing project and native actor objects. Copy only `Assets/DecenniumPlaceholders` into `UnityLaboratory/Assets` (or its actual project `Assets` directory). If Editor/Runtime are supplied separately, copy them inside that asset root beside Models.
2. Keep `.blend`, PortableGLB, generator scripts and report/preview material outside `Assets` unless a separately chosen workflow requires them. Avoid duplicate imports from both Blend and FBX.
3. Open Unity 6000.3.28f1 with the intended URP 17.3 configuration. Wait for imports and compile; address actual console errors before generating prefabs.
4. Run **Decennium → Placeholders → Build Prefabs**. It creates owned assets under `Assets/DecenniumPlaceholders/Generated`; this directory is reproducible output. Put custom materials/controllers elsewhere before editing them.
5. Run the menu again and check that actor references remain stable and controller states are not duplicated. The generator preserves owned generated asset GUIDs; actual project verification is still required.

The importer selects Generic / Create From This Model, retains the bone hierarchy and uses Root as the motion node. Prefab Animator root motion is disabled. No physics collider or native combat component is added. Models use metric units and the FBX workflow keeps scale1 with file-unit conversion. Check +Z facing, upright orientation and size in the actual scene; do not change engine distances to compensate for an art import error.

The support code uses URP Lit/Unlit materials and the authored palette. Verify the actual renderer can display lit 3D meshes; a minimal URP2D renderer is not automatically converted. Do not globally change pipeline settings just to silence an asset issue without checking the existing scene.

## 3. Attach a separate visual child

Keep each existing engine-backed actor root, immutable identity, authority, command controller, state and targeting representation. Instantiate the generated prefab as a **visual-only child** of that actor view. The game adapter supplies transform/path/visibility from authorized native observations. The model's Root/Hips animation is cosmetic, and its Animator must not write authoritative world position.

Attach no duplicated Simulation, character state, HP, AI, receipt store, collider-derived combat or selection authority to the visual child. Selection must continue distinguishing the selected portrait from the actor entitled to act. Two seated enemies becoming visible do not create new participants or change initiative.

Use the actual renderer hooks:

```csharp
// Presentation adapter only, after receiving the appropriate native cue.
visual.PlayVisual("SniperShot");
visual.SetMotion(moving: true, running: false, crouching: true);
```

Call SetMotion when locomotion state changes, not every frame during an attack/cast. PlayVisual returns false for a missing role clip; treat that as a presentation configuration issue and use the explicit manifest alias. Do not remove a legal gameplay action from the UI because its bespoke animation is absent.

## 4. Resolve the actual per-role map

Each manifest entry has `requested_visual_cue`, `resolved_animation_by_actor`, effects, overlays and source scope. Use the resolved actor entry. A requested Channel is not present on every model; a common gesture is an explicit placeholder, not a missing mechanic.

`activation_animation` can be null because an entry is passive or because a shared entry resolves differently for different actors. The per-actor map is decisive. Passive/training/progression rows have no fabricated activation event. Status overlays use current authorized native data.

Effect keys are semantic cues. Resolve `effect_bindings`, rather than assuming a prefab with the cue's name exists:

| Semantic cue | Actual support |
|---|---|
| Poison | PoisonPuff prefab, with appropriate cosmetic tint |
| SightPulse | DetectionRing prefab |
| BuffRing / SnareRing | Generic IllusionRing prefab with native status label |
| PushStreak | No dedicated asset; actual motion and optional direction overlay |
| MirrorGhost | PlaceholderGhost.Create static visible-mesh snapshot helper |

Other named effects bind directly to generated prefabs. The ghost helper does not copy Animator, AI, identity, authority or collider components. Arbitrary illusion images and disguise appearances still require the host's authorized visual template; the helper cannot invent an appearance, deception result or new character.

## 5. Present transactions without executing them again

The existing adapter submits a native command **once**. Presentation consumes its actual result/events and permitted observation updates. Do not submit from animation keyframes, animation completion, VFX Update, a projectile collider or a visual queue retry.

- Queue preparation/gesture from an actual accepted source event. Hit, miss, block, damage, healing, cure, push and condition results come from the resolved native event, never an assumed impact frame.
- Key one-shot visuals by actual receipt/action plus event/stage/recipient. Duplicate replies and retries must not create a new payment, shot or damage sequence.
- Interpolate only along actual movement paths. A Push effect never calculates displacement; root motion never spends or grants movement.
- Use actual endpoint, hit/miss and recipient information for projectiles. Cosmetic arc/duration does not determine range, cover, impact or ammunition use.
- HealingRing is only a cue. A zero-gain, failed cure, blocked target or stabilization has its distinct native result and readable label. Do not display HP gain that did not happen.
- Keep Paladin on-hit Smite distinct from Cleric Divine Smite. Paladin's Mercy rider and Cleric's Rite base/Ground/Radiance/Aura stages retain their own actual recipients and event order.
- Overwatch remains its amended d8 source operation; Sniper Shot its approved d12; the ordinary crossbow attack its actual weapon operation. Sharing a weapon model does not merge rules.
- Each actual reaction belongs to its native responding actor. Animation convenience must not reorder or auto-accept the player's pending choice.

A persistent aura, ward, image or terrain ring is rendered only while its current authorized source remains active. The host supplies center, radius, recipients, color/identity and removal. Local visual pulse timers never become gameplay deadlines, and a looping ring grants no periodic damage/healing.

## 6. Bind real equipment and visibility

Use SetHeldWeaponVisible, SetShieldVisible, SetStowedWeaponVisible and SetAlternateStowedWeaponVisible only from actual native equipment state. These are render toggles, not equip/stow/drop commands.

- C01 starts with longsword held and shield donned. Cast does not silently free its sword hand. The separate stowed-primary mesh may be shown only after the appropriate actual state.
- C02 starts mace stowed, shield donned and a free hand. The alternate held mace is initially hidden. Switch the correct held/stowed pair when the native item changes position.
- C03's Shield Trained does not grant a third hand or free reload. Drive the actual shield/hand/ammunition sequence; clip completion cannot refill a magazine. Thirty total bolts must remain one real stock allocation.
- C04's shortsword and separate stowed daggers are not mutually exclusive inventory. The alternate stowed primary belongs to the actual sword. Poison props begin uncoated; a green effect does not consume or apply a dose.
- Each Deep Dwarf uses its own actual warhammer. Disarm/lost-weapon handling cannot fall back to a generic Club rule merely to keep the animation available.

Enemy/friendly visibility remains per observer. A target ring, outline, projectile, floating text, shadow, sense pulse or image must not expose a withheld actor/effect/source. Vanish and Shadow Blend are distinct native sources; darkvision is not a world light. Sitting does not establish Prone, sleep, unarmed state or Surprise. Death is for actual Dead, not all zero-HP, surrender or withdrawal states.

## 7. Required integration observations and parity checks

These checks have **not** been performed by this document. Record actual results and artifacts on the final integrated source/build.

| Check | Required observation |
|---|---|
| Import and generator | No Unity C# or model import errors, no pink materials; second generation preserves references and controller states |
| Ten-actor view | All ten distinct intended models visible when authorized; four party roles readable at the tactical camera; no extra actor/collider/authority created |
| Movement | Walk/run/crouch follow the real path and speed; stop/turn/death/crouch poses remain legible; no new root-motion displacement |
| Melee and reactions | A real attack and Heavy Blow show actual hit/miss; real pending OA/response remains controlled by native owner and commits once |
| Soldier | Real shot, Overwatch/Sniper where available, and reload consume exactly native ammunition/resources; shield/hand visibility matches actual state |
| Healing and magic | Actual heal/cure/ward/consecration stages display correct recipients and values; no fake positive effect on failed/zero/withheld outcomes |
| Hidden state | An actual Hide/Vanish/Shadow Blend case and unauthorized observer do not leak through models, effects, shadows, markers or timing cues |
| Equipment | Real draw/stow/drop/retrieve and restored hands show exactly one intended held/stowed representation; no cloned item or phantom free hand |
| Save/load/retry | Save during a visual sequence or pending response; strict restore and exact retry preserve actual canonical bytes/outcome behavior; rebuild visuals without redispatch |
| Playback purity | Running/pausing/skipping/replaying cosmetic clips changes no native canonical state, receipts, RNG, resource balance or command count |
| Windows build | The actual Development executable displays 3D models, alpha effects, selection and camera correctly under the intended renderer |

Compare native state with visuals active versus the equivalent native command path without the new visuals. Do not normalize away an unexplained state or receipt difference. Current accepted engine qualification is not rerun merely because art exists, but any actual changed native seam requires its appropriate checks.

## 8. Explicit art limits

This package supplies procedural stylized placeholders and baked generic animation, not mocap, fingers, facial performance, lip sync, cloth dynamics, terrain foot IK or a unique animation per spell. Arm-grip corrections are baked art. No runtime constraint supplies a legal hand. Inspect two-handed contact, shield intersections, feet and ground penetration across every role clip, especially crouch/sit/death/reload.

Per-role aliases intentionally permit a usable prototype while bespoke choreography is unfinished. Soldier dagger and some tool/kneeling/throw actions remain general gestures/poses. Do not report these as finished dedicated attacks. Arbitrary illusion/disguise mesh production and final class VFX art remain visual follow-up, separate from native mechanical completeness.

Keep the package's generation/export reports separate from Unity import, Play Mode and Windows evidence. No report in this integration guide asserts those tests passed. Preserve TEST_ONLY/development gating, supported saves, native authority and the accepted source boundaries while adding these visuals.
