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

## Gameplay video study — 2026-12-12

The owner requested actual gameplay-video references for both BG3 and Owlcat. Codex inspected the following player-rendered segments in the in-app browser, including successive frames of selection, movement, hotbar changes and combat. This is a sampled visual study, not a full viewing of every video or an audio review. Timestamps identify inspected moments; chapter titles alone are not visual evidence.

| Footage and inspected moments | Direct visual observations | Campfire application |
|---|---|---|
| Lucky Ghost, [Baldur's Gate 3 Complete Beginner's Guide — 29:57–30:35](https://www.youtube.com/watch?v=GNaVaHBFqX4&t=1797s) | Party portraits remain at the left; the selected portrait, grouped action icons, resource indicators and round End Turn control occupy a stable bottom strip. At 30:14 an Inflict Wounds hover card separates name, effect/damage and cost. | Preserve the existing grouped Campfire bar. Give every supported action a consistent, readable effect / target / cost / availability tooltip rather than making players infer its use from an icon. Display Decennium costs and permitted information. |
| Same video, [32:25–33:38](https://www.youtube.com/watch?v=GNaVaHBFqX4&t=1945s) | Hide has an anchored tooltip at 32:30. At 33:12 a curved white route leads to a destination marker; a sun indicator is beside the destination. Party positions change while the HUD remains in place. | Show native preparation state and an unambiguous movement destination close to the cursor. The sun indicator is a reference for contextual communication, not authority to implement illumination rules. No vision-cone overlay was observed in these sampled moments. |
| Same video, [46:40–47:16](https://www.youtube.com/watch?v=GNaVaHBFqX4&t=2800s) | Common, class, item, passive and custom categories sit beneath the bar. A lock control is hovered; additional rows expand upward while the surrounding portrait/turn controls remain anchored. | Keep stable action locations and readable icons. Secondary choices may expand locally without shifting the whole HUD. A customizable bar is a later option, not a new requirement for this bounded demo. |
| GameZine, [Pathfinder: Wrath of the Righteous Gameplay (PC) — 27:41–28:10](https://www.youtube.com/watch?v=HYcJC62oFmI&t=1661s) | A small loot panel and then equipment choices appear above the bottom HUD. Three party portraits retain their locations, selected units have ground rings, and a compact lower-right log records combat starting and the Giant Fly's defeat. The cave uses localized warm torchlight and cool glowing mushrooms around a readable passage. | Keep selection and persistent history readable throughout approach and resolution. Put secondary equipment choices near their originating controls. Use deliberate terrain, prop and lighting composition to make the camp recognizable while preserving authoritative geometry and visibility. |
| Mortismal Gaming, [Wrath of the Righteous New Player's Guide — 59:51 and 1:15:34](https://www.youtube.com/watch?v=EYbOgmZmjKc&t=3591s) | Bottom party portraits, ground rings and a separate combat log are visible during combat excerpts. The 59:51 excerpt has a TEST build watermark. | Secondary corroboration only. Do not treat that excerpt as evidence of the current release UI or use the guide's mechanics as Decennium authority. |

Mortismal's BG3 Combat Basics opening was also inspected, but its EARLY ACCESS watermark makes it a historical secondary reference; the release-era Lucky Ghost footage above supplies the BG3 design reference. No third-party video or game assets were downloaded or imported into the repository.

### Concrete comparison with the current Windows demo

Compared against `evidence/2026-12-12-campfire-approach/screenshots/final-windows-preparation.png`. The current demo already has original portraits, grouped icons, resource indicators, a selected-character ring and preparation controls. Preserve those accepted behaviors; this study does not reopen source133 qualification.

1. **Scene composition and camera:** the current frame has a long repeated faceted-rock barrier, broad sparse ground and small character silhouettes. Refine the campsite's prop arrangement, material variation, lighting contrast and camera framing so party, approach and fire read immediately. Keep the accepted collision/line-of-sight footprint; decorative work must not imply unsupported cover or detection behavior.
2. **HUD hierarchy and legibility:** consolidate the competing upper-left title/preparation boxes, strengthen selected-versus-acting character emphasis and improve small text readability. Keep action groups anchored when availability, selection or preparation state changes. Verify at the demo's supported window sizes with no clipped tooltips or scrolling required for ordinary targeting.
3. **Targeting sequence:** visibly connect action selection → legal target or destination preview → confirmation → movement/animation → native outcome. Cancelling or switching actions must clear the prior preview. An unavailable action must explain its actual cost or blocker without revealing hidden state. Verify weapon attack, Smite and ground-targeted Consecration in the actual player.
4. **Preparation and feedback:** show which character is selected, what is queued/completed and how to proceed, using native readiness, Hide/Search, reload and equipment state. Keep the owner's elemental damage colors and larger orange criticals; test feedback legibility and overlap during real resolution. These color/arc requirements come from the owner, not an inferred observation of every elemental effect in these videos.

Presentation acceptance requires an observed playable sequence and screenshots, followed by owner visual review. This research is not implementation completion. Do not import BG3 surprise/action-economy rules or Owlcat combat rules; source133 does not establish night, darkvision, facing or hearing simulation. No Feint, successor engine module or new gameplay capability is authorized by this reference study.

### GPT concurrence and refinement order

[Unity Rules Engine Development Part 3](https://chatgpt.com/g/g-p-67f17555a8dc8191a2b5b81e6d8adc12-dungeon-crawler/c/6afc835f-7e18-83e9-abab-c586b2dcc107) reviewed Codex's sampled findings on 2026-12-12. Its reply was read in the existing in-app browser chat. GPT agreed with the priorities and corrected the order: **camera/character readability → action flow and readiness → environmental detailing**. This is feedback on Codex's observations, not a claim that GPT independently watched the footage.

Codex concurs. Distinguish selected character, acting character and required responder; make Reload and ammunition immediately visible; put interruption/blocker explanations close to the action; retain damage-type text alongside elemental color; separate persistent statuses from transient numbers. Vary rock silhouettes/materials within the accepted obstacle footprint after readability and interaction are clear. Source133 remains accepted and owner visual approval remains open. No implementation or qualification restart was performed for this study.
