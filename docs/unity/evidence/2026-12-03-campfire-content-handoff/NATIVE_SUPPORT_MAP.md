# Native support for the corrected Campfire party

Static inspection against Engine `f94a9b584ff2b29f9ef5f04acda1abbe2abf0167`, 2026-12-03. No new runtime execution or tests. The map was independently prepared by the `campfire_native_map` review agent; it is an implementation starting point, not exhaustive capability qualification.

All named C# files below are in `engine/com.decennium.foundation/Laboratory/Model/`; explicit `Laboratory/Model/` prefixes refer to that same directory. Catalog presence does not establish executable mechanics or applicability to the proposed actors.

| Area | Existing support | Work required for this packet |
|---|---|---|
| Character arithmetic | `PlaytestCharacters.cs`, `PlaytestCharacterBuild.cs` and `CharacterProfiles.cs` provide HP, ability, proficiency, class and RP calculations. | General source-bound creation of four distinct level-4 pregens, including the selected ancestry/background grants and chronological choices. |
| Advancement content | `ClassAdvancementScheduleCatalog.cs` is pinned to the packet's source revision; `ClassAdvancementOptionCatalog.cs` supplies feature identities and source pointers. | Apply actual grants rather than infer mechanics from catalog rows. Paladin's `NarrativeException` schedule needs its own chronology. |
| Soldier | Native repeating-crossbow handling/reload, Overwatch, Warning Shot, Covering Fire, Tactical Reposition, Tactical Assessment, Suppression Fire, Command Step and shield machinery exist. | `Laboratory/Model/SharedCharacterAdvancement.cs` initializes a fixed Soldier with all abilities 10 and fixed initial cards. Its level-2 path requires Defensive Positioning + Tactical Reposition; this packet selects Tactical Reposition + Steady Aim. Introduce the selected path while retaining the supported old one. Reconcile Overwatch damage separately. |
| Cleric/Bishop | RP, Conviction, spell knowledge, Healing Rite, Radiance Invocation, Aura of Faith, Consecration and casting machinery exist. | `SharedClericSettlement.cs` and `SharedBishopEntry.cs` require a fixed Cleric with abilities `[10,10,10,10,14,10]`; the latter admits level 2 to 3. `SharedSpellCasting.cs` also restricts actor/class applicability. The new Human level-4 build is not covered by relabeling that actor. |
| Paladin/Mercy and Thief/Rake | Class/HP/RP catalogs and feature identities exist. | No noncatalog native implementation of the selected Paladin/Mercy/Lay on Hands or Thief/Rake/Sneak Attack procedures was found in the bounded inspection of 465 non-test C# files. These remain implementation work. |
| Equipment and Load | `PortableEquipment.cs` provides physical mass/container and loaded-ammunition accounting. | Existing carrying queries use `CarrierSize.Medium, 10` rather than the actual actor's size and STR. Bind the STR-15 Soldier and Small STR-8 Thief correctly. Packet weight arithmetic cannot substitute for native capacity. |
| Six Deep Dwarves | Shared life, turn, condition, movement, authority and damage machinery can be reused. | Add actual bestiary-backed actor producers and resolve the three source bindings retained in the intake README. Do not grant PC dwarf traits or substitute Club fixtures. |

## First content increment

Before changing actors in the playable scene, bind each character's creation and level-by-level abilities, grants, selections, spells and items to exact source identities. Distinguish automatic grants, selected choices and authored possessions. Establish genuine actor genesis; do not fabricate historical advancement, purchase, poison-preparation or loading receipts. Keep current resources separate from maxima and preserve physical item, lot and container identities.

Classify each selected capability as native and applicable, native but profile-restricted, catalog-only, or unresolved. Include actual size/STR, the Soldier's alternate choices and Cleric level 4 explicitly. Keep each of the six enemies' identity and state separate.

The existing `Laboratory/Model/CampfireAmbushScenario.cs` uses `TEST_ONLY.campfire-ambush-v1`, schema 29 and cloned numerical Club actors. The corrected content requires a distinct profile/fingerprint and supported-save behavior; it must not reinterpret the old profile's history. The first increment's precise contract remains subject to actual GPT/Codex agreement.

This content work supports the real solo encounter. It does not complete the encounter, selected class mechanics, awareness/entry, Unity presentation, history-bound correction, or connected save/replay qualification.
