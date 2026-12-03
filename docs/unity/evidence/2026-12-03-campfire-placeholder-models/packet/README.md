# Decennium Descent — Campfire placeholder character assets

Original procedural, rigged placeholder art for the Campfire Ambush proof of concept: **four level-4 player characters and six individual CR-2 Deep Dwarves**. These assets replace anonymous tokens visually. They do not replace character rules, accepted native actors, combat calculations, save data or authority.

## What is supplied

| Component | Purpose |
|---|---|
| Ten FBX models under `Assets/DecenniumPlaceholders/Models` | Primary Unity import format; skeleton, skinned meshes, materials and named clips |
| Matching `PortableGLB` files | Portable inspection/preview format; not required by the Unity FBX workflow |
| Matching `.blend` files under `Source` | Editable original model and animation sources |
| `build_assets.py` and `animation.py` | Reproducible original procedural geometry and baked-animation generators |
| `Previews` | Rendered model inspection images; not Unity screenshots |
| Per-model JSON in `Docs` | Authored dimensions, mesh groups and clip metadata |
| Unity `Editor` and `Runtime` support | Prefab/controller/material generation and presentation-only playback/effects |
| `ability_visuals.json` and `ABILITY_COVERAGE.md` | Complete selected-build presentation mapping, explicit generic aliases and limitations |
| `CODEX_INTEGRATION.md` | Integration sequence and checks required in the actual game project |

The authored animation configuration has **31 distinct clip names**, **75 role-template clip entries** including repeated common motions, and **135 clip instances across ten models**. These are configuration counts, not 135 different motion designs or a Unity validation claim. Each rig has 22 bones. The package uses Generic rigs and in-place motion; a certified Unity Humanoid Avatar is not supplied.

## Model identity and visible equipment

| Handoff/content ID | Model | Representation |
|---|---|---|
| C01 | Paladin | Mountain Dwarf Paladin/Mercy; chain, longsword, shield, amulet and javelin stock props |
| C02 | Cleric | Nomadic Human Cleric/Bishop/Radiance; scale, shield, amulet, normally stowed mace and medic details |
| C03 | Soldier | Mountain Dwarf Soldier/Commander; chain, repeating heavy crossbow, strapped shield and sidearm |
| C04 | Thief | Shadow Goblin Thief/Rake; leather, cloak, shortsword, stowed daggers and poison/tool props |
| camp.deep-dwarf.01–06 | DeepDwarf01–06 | Six distinguishable bestiary individuals, common clothes and actual two-handed warhammer presentation; no invented armor or PC dwarf racial package |

C01–C04 and camp.deep-dwarf.01–06 are **handoff/content identifiers**, not a claim about actor IDs already present in the current runtime. Codex must bind these assets to the actual native actor identities and preserve existing receipt/save history; do not rename historical actors to match an art label. Model filenames are descriptive asset names.

Colors, faces, hair, cloth detailing and proportions are **provisional art choices**. They establish neither a canonical uniform/deity/faction nor mechanical body dimensions, equipment grade, natural armor or additional inventory. All enemy statistics still come from the exact Deep Dwarf profile. CR 2 is not character level 2. Decorative stock props are not ammunition/resource counters.

The class loadout and current amendments remain controlling: Soldier Overwatch keeps its source d8 basis, approved Sniper Shot uses d12, and the Soldier has 30 total bolts under the current allocation. The mesh and animation never calculate those values.

## Animation coverage

Every model includes Idle, Walk, Run, CrouchIdle, CrouchWalk, HitReact, Death, SitIdle and StandUp. Additional role clips are:

| Role | Additional clips |
|---|---|
| Paladin | MeleeSlash, Smite, Thrust, ShieldBlock, Cast, Heal, Taunt |
| Cleric | MeleeSlash, ShieldBlock, Cast, Heal, Channel, Consecrate, Invocation |
| Soldier | CrossbowAim, CrossbowFire, SniperShot, Reload, SuppressionFire, PointCommand |
| Thief | MeleeSlash, Stab, Feint, ApplyPoison, Cast, Interact, Kneel |
| Each Deep Dwarf | HeavyBlow, PointCommand, Interact |

The **314 ability/state/training presentation bindings** include all selected class cards, 20 known-spell entries across the three casting characters, ancestry/background grants and all six enemies. This is coverage of presentation intent, not 314 active abilities or unique animations. Passives and training explicitly have no activation animation.

The mapping resolves each actor to clips that actually exist in its role set. Shared gestures deliberately cover several abilities. For example, Paladin Channel requests resolve to Cast, several tool actions reuse a general gesture, and some kneeling tasks reuse CrouchIdle. Soldier dagger actions have a generic PointCommand gesture rather than a finished dagger strike. Throws likewise use a generic motion. These are disclosed placeholder compromises, not new combat rules.

## Effects and equipment hooks

The Unity menu generates RadiantBurst, HealingRing, ConsecrationRing, WardSphere, PoisonPuff, VanishPuff, DetectionRing, IllusionRing and Bolt. The ability manifest contains explicit aliases to these assets. Buff/Snare rings reuse a cosmetic ring; no special status implementation is implied. PushStreak is overlay-only, with no dedicated streak prefab. MirrorGhost uses a static visible-mesh snapshot helper, not an animated or controllable actor clone.

Held, stowed, alternate-stowed and shield mesh groups are separate. Cleric starts with the mace stowed and an alternate held mace hidden. Paladin and Thief have separate initially hidden stowed-primary alternatives. The host changes those renderers **after** actual native equipment state changes. Calling Cast does not automatically stow a weapon, grant a free hand, unequip a shield or delete an item.

## First import

Target: **Unity 6000.3.28f1, URP 17.3**.

1. Copy the package's `Assets/DecenniumPlaceholders` subtree into the existing project. If support files are delivered separately, put their `Editor` and `Runtime` folders beside `Models` under that same asset root.
2. Keep `.blend` sources and GLBs outside `Assets` for this FBX workflow.
3. Let Unity compile and import. Run **Decennium → Placeholders → Build Prefabs**.
4. Inspect generated models/controllers/materials in `Assets/DecenniumPlaceholders/Generated`. Run the menu again to check repeat generation before attaching the visuals to live actor views.
5. Follow `CODEX_INTEGRATION.md` and the support package's `README_UNITY.md`.

A minimal URP2D project may need an intentionally configured 3D Universal Renderer for lit meshes. The package does not rewrite the renderer, scene, camera or lighting setup. Do not repair a scale/facing import issue by altering engine movement distances.

## Limits and evidence

This is stylized placeholder art: no motion capture, facial rig, finger rig, lip sync, cloth simulation, terrain foot IK or finished per-spell choreography. Generic joints, contact, shields, two-handed grips, feet and weapon intersections need inspection from the actual tactical camera. The generator includes baked arm-grip adjustment; it is not a runtime constraint or game mechanic.

Blender renders and model/export reports are separate from Unity evidence. Use the final delivery inventory and reports for their exact checked artifacts and limitations. **Unity import, C# compilation with Unity assemblies, Play Mode, shader appearance and Windows build acceptance are not claimed by this README.** Those checks must be performed in the actual project. No previous INT-05 or bootstrap acceptance is promoted to these assets.

Animations and effects only present authorized native facts. They cannot execute commands, choose enemies, roll damage, spend ammunition, grant actions, apply conditions or move the authoritative actor. Rejected/duplicate commands, hidden targets, pending reactions and restore remain native concerns. Integration must prove one execution and unchanged save semantics before treating the encounter visuals as accepted.
