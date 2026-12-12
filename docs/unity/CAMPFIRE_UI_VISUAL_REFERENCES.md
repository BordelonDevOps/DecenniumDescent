# Campfire UI and character visual references

2026-12-12 — The owner authorized Nexus Mods research and chose **combat HUD first, character creation afterward**. These references guide original Unity presentation; they are not Unity dependencies, copied assets, new gameplay authority, or a declaration of visual completion.

The scenario remains four level 4 characters—Paladin, Cleric, Soldier and Thief—against six CR 2 Deep Dwarves. Equipment, abilities, resources, target information and outcomes must follow Decennium's established lore, source-bound mechanics and actual simulation state.

## Verified references

| Reference | Observed material and useful direction |
|---|---|
| [Better Hotbar 2](https://www.nexusmods.com/baldursgate3/mods/2417) | Actual “glossary I” gallery inspected: prominent circular portrait, adjacent equipment, grouped common/class/item/passive actions, resources above and end turn on the right. Use restrained gold framing and a clear hierarchy. |
| [Better Character and Party Panels](https://www.nexusmods.com/baldursgate3/mods/1580) | Actual six-panel gallery inspected: full character paperdolls, equipped slots separated from inventory and clear tabs. Use this organization for character inspection and later creation. |
| [Better Target Info](https://www.nexusmods.com/baldursgate3/mods/3269) and [Damage Preview 2](https://www.nexusmods.com/baldursgate3/mods/4137) | Category descriptions inspected, not enlarged galleries: contextual target details and cursor-adjacent damage/type information. Show only facts the engine permits the player to know; never invent probabilities or reveal protected state. |
| [Extra Gear](https://www.nexusmods.com/baldursgate3/mods/3483) | Indexed primary description, not gallery inspection: layered plate, scale, chain, robes, leather and hoods; some dwarf-compatible outfits. Study equipment silhouettes. Its permissions prohibit conversion to other games; do not import or convert its assets. |
| [Tav's Hair Salon](https://www.nexusmods.com/baldursgate3/mods/213) and [Faces of Faerun](https://www.nexusmods.com/baldursgate3/mods/429) | Indexed primary descriptions, not gallery inspection: additional hairstyle and head choices. Useful for distinct portraits and appearance selection. Hair support is largely humanlike; dwarf compatibility is not established. |

## Implementation priorities

1. **Combat identity and hierarchy:** replace placeholder crests with original character portraits; make selected character, acting character, HP, conditions and resources immediately distinct. Keep the battlefield visible and retain readable icon hit areas.
2. **Actions and targeting:** organize weapon, class, common and equipment choices consistently. Keep owned but unavailable abilities inspectable with truthful costs/reasons. Use concise target feedback, rich hover details, native-driven elemental colors and larger orange critical text. Menu and ability changes must clear stale targeting and movement intent.
3. **Equipment and characters:** show actual held/worn gear, including the Paladin's sword and shield. Distinguish the party through approved equipment silhouettes and portraits. Vary the six Deep Dwarves cosmetically while preserving bestiary identity and equipment. Appearance must not grant free equipment changes or new mechanics.
4. **Character creation later:** use a large original character preview, clear appearance/class tabs and visible choice summaries. Offer only supported, source-authorized options; record unresolved capabilities rather than inventing them.

Validate these changes in the actual Unity scene at supported window sizes. This note sets design priorities; final artwork, interactions, character creation and owner visual acceptance remain open.
