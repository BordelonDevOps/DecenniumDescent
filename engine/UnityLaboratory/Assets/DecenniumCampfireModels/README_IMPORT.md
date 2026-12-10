# Campfire model import copy

The owner-delivered ten FBX models and presentation support originate from
`Decennium_Campfire_Placeholder_Models_V1.zip`, SHA256
`c9654d2fa61d4f18d68570b9122ab04990edc20b55f669133d324d9cbb580737`.
Original files remain outside this repository under
`C:/Users/cbord/Documents/ChatGPT/Decennium Descent/campfire-models-c9654d2f/Decennium_Campfire_Placeholders`.
See `ART_NOTES.md` for the supplied original-art use permission and limitations.

Run `Decennium.Placeholders.Editor.DecenniumPlaceholderImporter.BuildPrefabs`
(or **Decennium > Placeholders > Build Prefabs**) after Unity finishes importing.
It generates ten visual prefabs under `Generated/Prefabs`, with per-model Generic
rigs and named animation controllers. Root motion is disabled. Re-running updates
owned materials/controllers/prefabs without replacing their asset GUIDs.

This integration copy changes only the import root and renderer-compatible color
properties: built-in rendering uses Standard actor materials and Sprites/Default
cosmetic effects; an active URP renderer uses the authored URP Lit/Unlit path.
The importer does not change project pipeline settings, scenes, or engine rules.
PlaceholderEffect also supports instance-only SetTint without overwriting the
shared material or the authored fade opacity. All ten FBX bytes are unchanged.

Use generated prefabs as visual children of actual native actor views. Bind
Paladin/Cleric/Soldier/Thief and DeepDwarf01 through DeepDwarf06 individually.
Call PlaceholderActorVisual.PlayVisual and SetMotion from authorized presentation
cues only; render toggles never equip items, spend ammunition, resolve hits, apply
conditions, create authority, or dispatch engine commands.

The supplied Generic22-bone models have135 configured clip instances and31
distinct names; prior retained GLB structure evidence verified these counts.
FBX Animator import, appearance, repeats, actual playback and Player build remain
Editor/runtime checks for the coordinator. Generic aliases, grip/contact,
feet/shields, no facial/finger rig and provisional palette are placeholder limits.

Current equipment presentation follows actual native held/custodied/readiness and
shield placement records. Dropped primary weapons and shields are hidden on the
body; held/stowed primary alternatives follow the same actual item. The Soldier
model has no separate held dagger; its crossbow is never used as a dagger proxy.
The Thief has no separate held dagger mesh, and its combined two-dagger stowed
renderer appears only while both actual daggers are stowed. A single remaining
stowed dagger and dropped ground gear currently lack dedicated visual meshes.
Decorative stock props are not native ammunition or inventory counters.
