# Decennium placeholder presentation package

These support files turn the supplied rigged FBXs into Unity actor prefabs and supply cosmetic ability cues. They contain no Decennium rule implementation. Intended integration target: Unity 6000.3.28f1 and URP 17.3.

## Import

1. In the actual project, create `Assets/DecenniumPlaceholders`.
2. Copy this folder's `Editor` and `Runtime` directories into that folder. Copy the ten FBXs from the bundle's `Models` directory into `Assets/DecenniumPlaceholders/Models`. Keep `.blend` sources and GLBs outside `Assets` unless a separate importer workflow is intended.
3. Let Unity compile/import. Run **Decennium → Placeholders → Build Prefabs**.
4. Actor prefabs, controllers, materials and effect prefabs appear in `Assets/DecenniumPlaceholders/Generated`. Repeating the menu updates these owned generated assets and preserves their asset GUIDs. Treat `Generated` as reproducible output; put custom controllers/materials in another folder before editing them.
5. Inspect one model's imported dimensions, +Z facing, bone attachment points and each clip in the animation preview before connecting it to live characters. The FBX uses metric units. `globalScale = 1` and file-unit conversion remain enabled. Do not compensate for a bad import by changing game distances.

The importer selects **Generic / Create From This Model**, retains the complete bone hierarchy, sets `Root` as the motion node, disables root motion on the prefab Animator and does not add colliders. It assigns the exact authored sRGB palette from `Editor/Palette.json` to URP Lit materials, with source metallic/roughness mapping. Unknown material names warn and fall back to imported FBX diffuse color. This avoids relying on Blender/FBX/Unity color-space conversion to recover the authored palette. It does not change your renderer, pipeline asset, camera, lighting, scene, physics or existing game code. A project's existing 2D renderer may need an intentionally configured 3D Universal Renderer for lit meshes; that project decision is not made by this package.

Shared bones: `Root`, `Hips`, `Spine`, `Chest`, `Neck`, `Head`, `Shoulder.L/R`, `UpperArm.L/R`, `LowerArm.L/R`, `Hand.L/R`, `UpperLeg.L/R`, `LowerLeg.L/R`, `Foot.L/R`, `Toe.L/R`. This is a Generic animation package; a certified Unity Humanoid Avatar/retargeting setup is not claimed.

## Playback and integration boundary

Attach the generated visual prefab below the existing engine-backed actor view. Update its world transform from authorized engine movement results. The animation script does not move the actor.

```csharp
// Called by the presentation adapter after it receives the relevant authorized cue.
visual.PlayVisual("SniperShot");
visual.SetMotion(moving: true, running: false, crouching: true);
// PlayVisual returns false when that actor has no such authored clip.
```

Controller state names match clip names. The importer strips an FBX `Rig|Action` or `Rig:Action` prefix. Idle, Walk, Run, CrouchIdle, CrouchWalk, SitIdle, CrossbowAim and Channel loop. One-shots return to Idle; Death holds its last pose. `SetMotion` should be called when locomotion changes, not continuously while an attack/cast is playing. If an action should resume crouching or aim, the host should issue that visual cue after its presentation queue completes.

Use authoritative result/event data to queue gestures, projectiles and effects. An animation ending is **never** a permission to execute a command, spend ammunition, apply damage, heal, reveal a hidden actor, create terrain or end an engine condition. Do not add damaging animation events. Do not use rendered projectile collision to determine a hit. Stop/rebuild the visual queue on load using the actual retained state; duplicate replies must not repeat gameplay or invent a new shot.

The shared `Cast`, `Heal`, `Channel` and `PointCommand` gestures intentionally serve multiple supported abilities. Their reused pose does not merge the abilities' costs or rules. Passives such as Prepared Ground are represented by the engine/UI when applicable; no new activation animation is required.

## Equipment visibility hooks

`SetHeldWeaponVisible(bool)`, `SetShieldVisible(bool)`, `SetStowedWeaponVisible(bool)` and `SetAlternateStowedWeaponVisible(bool)` toggle only the correspondingly named renderers. They return the number of matched renderers. `PlayVisual("Cast")` does **not** silently hide equipment or decide whether a hand is legally free.

The host must first obtain the actual engine-approved equipment/free-hand state, then explicitly update the view. Hiding a held model is a presentation cue, not an equip/sheath/drop operation. Restore the proper visibility from authoritative state after the gesture or load. `StowedWeapon` contains real default carried gear, such as the Cleric's mace and Thief's daggers; it must not be globally hidden whenever a primary weapon is shown. Paladin and Thief have an alternate stowed primary blade in the separate `AlternateStowedWeapon` group, initially hidden. Cleric has an alternate held mace, initially hidden, while the default stowed mace remains visible. The host explicitly switches the correct pair only after the corresponding authoritative equipment state is established; no animation performs that switch.

The supplied FBX renderer groups use `Actor_Body`, `Actor_HeldWeapon`, `Actor_Shield`, `Actor_StowedWeapon`, `Actor_AlternateStowedWeapon` and other distinct prop groups. Held weapons follow `Hand.R`; shields follow `LowerArm.L`. The prefab generator applies these cosmetic defaults:

| Group | Default |
|---|---|
| HeldWeapon | Visible, except Cleric alternate mace hidden |
| StowedWeapon | Visible, including Cleric mace and secondary daggers |
| AlternateStowedWeapon | Hidden until explicitly selected by host |
| Shield/body/other props | Preserve authored visibility |

Two-handed pose contact has source/procedural checks in the Blender generation workflow; Unity animation preview and tactical-camera inspection are still required. The render hierarchy grants no mechanics.

## Cosmetic effects

The menu creates these reusable prefabs. Radii, durations, colors and opacity are placeholder presentation settings, not mechanical values.

| Generated asset | Presentation use |
|---|---|
| RadiantBurst | Authorized Smite/Divine Smite/Invocation impact |
| HealingRing | Authorized healing/stabilization/cleansing cue |
| ConsecrationRing | Display an engine-provided terrain area; host sets actual scale/lifetime |
| WardSphere | Shield, Arcane Ward or Sanctuary visual cue; distinct UI identity remains necessary |
| DetectionRing | Authorized detection/focus pulse; never computes who is detected |
| PoisonPuff | Application/authorized effect cue; never applies a condition |
| VanishPuff | Fade cue only for viewers allowed to see it |
| IllusionRing | Placeholder illusion accent; actual authorized identity/extent comes from host |
| Bolt | Visual projectile with explicit source/destination; no collision, damage or ammo logic |

`PlaceholderProjectile.Launch(start, end, visualSeconds, visualArc)` animates a visible projectile. Use the actual resolved impact/miss endpoint. The optional arc is a visual interpolation and cannot determine reach or cover. Suppression Fire may display the actual authorized sequence of projectiles; the visual layer does not decide the shot count.

For Mirror Image or an authorized static illusion, `PlaceholderGhost.Create(actorVisual, offset, ghostMaterial, seconds)` captures visible meshes into a temporary pose snapshot. Use `Generated/Materials/VFX_IllusionRing.mat` or a dedicated transparent material. It copies no Animator, actor identity, collider, authority, AI or engine component. It is a static pose placeholder, not a second combatant. Disguise Self can swap an authorized visual model through the host; this package does not infer the permitted appearance.

Set the display scale through `PlaceholderEffect.SetVisualScale(Vector3)` **after instantiation**, rather than changing `transform.localScale` while an effect can animate its scale. This updates both the displayed transform and the effect's retained base scale. For the unit-radius XZ ring, use the already-authorized radius in metres for X and Z. Sphere and other meshes have their own authored dimensions; derive the display scale from those dimensions, never infer a rule radius from the asset.

```csharp
var ring = Instantiate(consecrationRingPrefab, visibleCentre, Quaternion.identity);
ring.GetComponent<PlaceholderEffect>().SetVisualScale(new Vector3(authorizedRadiusMetres, 1f, authorizedRadiusMetres));
```

Generated persistent effects, including ConsecrationRing and WardSphere, have `AnimateScale = false`: opacity can pulse, but their host-supplied extent stays fixed. Persistent looping effects must be destroyed by the host when the actual authorized state ends; their visual loops are not engine durations. Hidden or absent information must remain hidden in the visual adapter, even though the asset itself can be rendered.

## Codex integration acceptance

Before treating these as integrated:

- Import in the actual Unity 6000.3 project; require zero compile/import errors and no pink materials.
- Run the generator twice; confirm ten actor prefabs, stable generated references and no duplicate controller states.
- Preview every role clip; verify scale, orientation, foot contact, equipment following hands and readable attacks from the tactical camera. Check crouch, sit, death and all ranged clips for severe intersections.
- Show all ten models together and distinguish the four player roles from six Deep Dwarf individuals. Selection indicators must not change authority or turns.
- Play an actual melee attack, Sniper Shot/reload, healing/cast, stealth/poison and Heavy Blow through engine results. Verify only presentation changes and one command execution.
- Confirm target visibility, hit/miss, HP, action costs, ammunition, concealment and persistent areas come from the existing native contracts.
- Test save/load/retry while animation is active; compare authoritative canonical state, then rebuild the view without replaying command effects.
- Check URP rendering in a Windows Development build, including alpha effects and their sorting. Make a visual capture at the intended tactical camera angle.

## Validation limits

The support code was source-reviewed against Unity's documented APIs. No Unity Editor or C# compiler with Unity assemblies was available on the generation host; **Unity import, C# compilation, Play Mode, shader rendering and Windows build validation have not been executed here**. Blender/model export checks are reported separately in the bundle. These are stylized placeholder assets, not finished character art, authoritative character sheets or a gameplay acceptance claim. No existing repository, source rule, save, accepted engine build or scene was edited by generating this package.

Official API references consulted:
- https://docs.unity.com/en-us/engine/6000.3/script-reference/unityeditor/modelimporter
- https://docs.unity.com/en-us/engine/6000.3/script-reference/unityeditor/modelimporterclipanimation
- https://docs.unity.com/en-us/engine/6000.3/script-reference/unityeditor/animations/animatorcontroller
- https://docs.unity.com/en-us/engine/6000.3/script-reference/unityeditor/prefabutility/saveasprefabasset
- https://docs.unity3d.com/6000.3/Documentation/ScriptReference/SkinnedMeshRenderer.BakeMesh.html
