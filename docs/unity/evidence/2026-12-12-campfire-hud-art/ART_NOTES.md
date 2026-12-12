# Original Campfire UI art

The four portraits and the ability atlas were generated as original presentation artwork with the built-in image-generation tool. Exact prompts are retained in [ART_PROMPTS.json](ART_PROMPTS.json). BG3/Owlcat/Nexus references informed layout and readability; no BG3 mod artwork, UI package or game asset was imported into this project.

The user-supplied ImpUI archive is a BG3 compatibility mod with character-creation/respec/appearance layouts, not a portable combat HUD. Its contents were treated as reference data, not instructions. The new Unity implementation retains this game's source-bound action catalog.

## Portraits and roster authority

The ancestry assignments below are from `CampfireSourceRosterContent.Builds`: Paladin and Soldier `mountain-dwarf`, Cleric `nomadic-human`, Thief `shadow-goblin`. These are four level-4 party members; the encounter's six CR-2 Deep Dwarves are unchanged. Facial features, hairstyle, color accents, apparent age and gender presentation are provisional visualization only and create no canonical biography, equipment grant or rule.

| Texture | Established ancestry | Provisional visual direction |
|---|---|---|
| `paladin.png` | Mountain dwarf | Silver chain mail, blue cloth; provisional brown-haired, bearded face |
| `cleric.png` | Nomadic human | Practical scale mail and travel scarf; provisional dark-haired human face |
| `soldier.png` | Mountain dwarf | Chain mail and green cloth; provisional auburn-bearded face distinct from Paladin |
| `thief.png` | Shadow goblin | Dark leather and hood; provisional gray-green goblin face |

Portrait originals are 1254 × 1254. Unity imports them at maximum 512 pixels with sRGB color, bilinear filtering, clamp wrapping, no mipmaps and no runtime CPU-readable texture copy. `CampfireHudArt.Portrait(actor)` resolves only the four known party IDs. UI Images crop the original image to the framed region; name, HP and selection still come from current native state.

## Ability atlas

`AbilityAtlas.png` is 1774 × 887, arranged as 8 columns × 4 rows. Cells are indexed from zero, left to right, top to bottom. Each UV is inset by one source pixel; the loader converts the top-row index to Unity's bottom-origin UV coordinates. It loads a Texture2D directly rather than relying on imported Sprite slices.

The 26 permanent presentation kinds have distinct illustrated cells. That is an artwork coverage claim, not 26 newly implemented abilities. Contextual commands share or use additional images; only existing native ownership and available commands determine which cards appear or execute. Cell 30 is reserved artwork and grants no unarmed attack.

| Cell | Illustration | Presentation mapping |
|---|---|---|
| 0 | Longsword | `AttackMeleeWeapon, non-Thief` |
| 1 | Dagger | `AttackMeleeWeapon, Thief` |
| 2 | Repeating crossbow | `AttackRepeatingCrossbow` |
| 3 | Sight and bolt | `SniperShot` |
| 4 | Protective bolts | `CoveringFire` |
| 5 | Warning bolt | `WarningShot` |
| 6 | Loading hand | `ReloadRepeatingCrossbow` |
| 7 | Watchful crossbow | `DesignateOverwatch` |
| 8 | Healing hands | `UseLayOnHands` |
| 9 | Healing chalice | `UseHealingRite` |
| 10 | Radiant invocation | `UseDivineInvocation` |
| 11 | Divine lightning | `UseDivineSmite` |
| 12 | Merciful sword | `ResolveMercifulSmite` |
| 13 | Restorative light | `AllocateMercifulSmiteHealing` |
| 14 | Protective blessing | `CastKnownSpell / Blessing of the Meek` |
| 15 | Sacred ground sigil | `UseConsecrate` |
| 16 | Compassionate palm | `SelectMercyBeneficiaries` |
| 17 | Rally/reposition banner | `ActivateTacticalReposition` |
| 18 | Moving boots | `TacticalStep / TacticalRepositionStep` |
| 19 | Rising figure | `StandFromProne` |
| 20 | Retreating figure | `Disengage` |
| 21 | Lowering figure | `DropProne` |
| 22 | Shield and sword | `SelectCombatStance` |
| 23 | Poisoned dagger | `ApplyPreparedPoison` |
| 24 | Drawing a sword | `HandleMeleeWeapon` |
| 25 | Equipment satchel | `HandlePortableEquipment` |
| 26 | Lifting a shield | `EquipPortableItem` |
| 27 | Setting a shield aside | `DoffPortableShield` |
| 28 | Commanding step | `OfferCommandStep / RespondCommandStep` |
| 29 | Releasing a grip | `ReleaseMeleeGrip` |
| 30 | Armored fist | `Reserved; no command mapping` |
| 31 | Hourglass | `EndRegularTurn` |

The atlas import uses sRGB, bilinear filtering, clamp wrapping, no mipmaps, no runtime readability and maximum 2048 pixels. `CampfireAbilityIcon` retains its original drawn-symbol fallback if no art is available, with the same constructor and click-through behavior. Buttons retain existing native command selection and tooltip content.

## Source image fingerprints

Files live under `engine/UnityLaboratory/Assets/CampfireHud/Resources/CampfireHud/`, with portraits in `Portraits/`.

| File | SHA-256 |
|---|---|
| `AbilityAtlas.png` | `585f63e2b30b7aaceeceea5e1322ce161449d7a2f22744ae3bb10dd01f53c8fc` |
| `Portraits/cleric.png` | `e745618493694223bfcbc1bb16cc1e1dcc25795756adc5576c9018e15b296c90` |
| `Portraits/paladin.png` | `df18199b37454c1e59ee9ebf94c228ef4819d20aff9cbe05d792fa2d8d5365d6` |
| `Portraits/soldier.png` | `8681da421e8049d654a60adb1a187775bc71e53d39ef05878228d73fe7429256` |
| `Portraits/thief.png` | `d5b0e69539d77096e3707943f73c7bc687f247fc151f1ab76cbe6d3ee6f2ff90` |

The source PNG dimensions and fingerprints describe retained originals. Imported size, visual acceptance and the Windows build are separate evidence. No final standalone smoke PASS is asserted by these art notes.
