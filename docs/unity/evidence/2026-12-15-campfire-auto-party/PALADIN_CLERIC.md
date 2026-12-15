# Campfire level 4 • Paladin and Cleric

**Engine at `1ba3b2f33b10`, TEST_ONLY.** Both characters already have four levels. Their recorded grants exceed the available commands. This audit distinguishes existing handlers from allocations and from effects that need a specific trigger. It does not qualify the Unity player.

## Sources and runtime boundary

All paths are repository-relative. **Packet** means `docs/unity/evidence/2026-12-03-campfire-content-handoff/packet/Decennium_Descent_Campfire_Character_and_Enemy_Builds.md`, lines 7–41, 43–97 and 99–150. **P** and **C** mean `DescentReviewChanges/ReviewBible/docs/mechanics/classes/paladin.md` and `cleric.md`. **Model**, **Core** and **Unity** mean `engine/com.decennium.foundation/` subdirectories `Laboratory/Model`, `Runtime/Core` and `Laboratory/Unity`. **Roster** means `Model/CampfireSourceRosterContent.cs`. Its lines 21–38 bind the provisional rules to `46a4d527`. Local P, C and spell-catalog hashes match those bindings. Packet selections govern these two characters. Neither selected a feat.

The completion profile composes earlier handlers in `Model/CampfireSourceScenario.cs:19–48,120–143,247–267`. Compare its command gate with `Model/CampfireActionPresentationCatalog.cs:59–95,217–222` and `Unity/CampfireAbilityTargeting.cs:82–111,199–200,282–287`. A reaction, passive or pending choice need not be a freely castable action.

## Paladin 4 • Mountain Dwarf, Aethel City Guard Veteran, Mercy

40 HP, AC 19, 25 ft, RP 4, Lay on Hands 20. STR 18, CHA 14. **Roster 57–72,100–108,218–241,405–424,495–520.**

| Level | Playable or applied | Missing or conditional |
|---|---|---|
| 1 | Martial Proficiency. Lay on Hands spends 1–4 points for touch healing or 5 to cure Poisoned, with a free hand. Divine Strike advances into the single Smite choice. | Divine Sense lacks an action (2/long rest, 60 ft, celestials, fiends and undead only). Protective Stance needs its bonus action, +1 AC and optional adjacent interception reaction (1/short rest, S+M redirection). Sacred Touch needs separate stabilization and 1 RP, one-minute curse/disease examination. Disease-save Lay on Hands is explicitly blocked pending a valid disease and save. **P 98–124,134–178,224–232. Model/SourceCampfireLayOnHands.cs:32–51.** |
| 2 | Defense is included in armored AC. Shield removal changes AC. Smite uses actual RP. | Righteous Challenge (bonus action, once/encounter, WIS save, perceived target 30 ft) and Bolstering Presence (bonus action, once/short rest, up to three allies within 15 ft, temporary HP and next fear/charm save) lack handlers. **P 24–28,188–214. Model/SharedCharacterAdvancement.cs:290–294.** |
| 3 | Eligible own-turn melee hit offers decline or Merciful Smite, 1 RP for 1d6 or 2 RP for 2d8 radiant, one paid per round. Split half actual radiant damage rounded down, capped at 3. Conscious Aura of Mercy chooses 0–3 in 10 ft at turn start, with separate healing and necrotic allowances. Blessing of the Meek is the one enabled spell, 2 RP, 30 ft, 2d6+2 healing, conditional +2 AC. | Divine Health needs advantage on eligible disease saves. No immunity, second Smite or alternate Oath. **P 26–34,425,457–459,484–490. Model/SourceCampfireSmite.cs:26–35,77–80.** |
| 4 | STR +1, CON +1. | Ordinary repertoire below. No Extra Attack until 5. **P 26,60–63.** |

Longsword starts held with shield worn. Five stowed javelins have melee profiles. The packet’s 30/120 ft throw lacks an admitted thrown attack and physical landing/recovery path. Stow the sword or lawfully free a hand for somatic casting. **Packet 50–55,89–97. Model/SourceMeleeWeaponRules.cs:16–25,53, SourceMeleeDiscovery.cs:72–76, SourceCampfireBlessing.cs:53–65.**

## Cleric 4 • Nomadic Human, Battlefield Medic, Bishop, Radiance

35 HP, AC 18, 30 ft, WIS 18, RP 9 and Conviction 5. The initial 5 is an authored balance. Conviction Pool raises capacity only. **Roster 73–78,124–129,260–275,486–487,495–520. C 20–28,36–42,52–55,96.**

| Level | Playable or applied | Missing or conditional |
|---|---|---|
| 1 | Divine Favor engine, Conviction Pool, Healing Rite (2 RP, 30 ft, 1d8+4), Consecrate (2 RP, center within 30 ft, 15-ft radius, three rounds, recharge 3), Divine Smite (Action, 60 ft, +6, 1d8+4 radiant, 1 Conviction even on miss). | Consecrate’s Undead penalty does not affect the six Humanoids. **C 276–300,324–332.** |
| 2 | Consecrated Ground adds 1 qualifying Rite HP. Invocation Attunement selects Radiance only, with its conditional Rite bonus and cure. | Sacred Chant needs 1 RP, concentration, initial pulse and later bonus-action maintenance for up to three turns. **C 104–112,152–178,308–316.** |
| 3 | Bishop. Aura of Faith conditionally adds +1 saves and own-Rite healing. Radiance Invocation spends 2 Conviction and 3 RP for 1–3 eligible allies within 30 ft, one shared 1d8+4, one optional Frightened/Poisoned cure, recharge 3. | Preserve separate Rite and Invocation triggers and actual Dissonance vent. Other paths were never selected. **C 28–36,358–366,470–478.** See also `docs/unity/evidence/2026-12-03-campfire-invocation/README.md:7–9`. |
| 4 | WIS +1, CHA +1. | Sermon of Purpose moves Chant’s single +1 Conviction event to pulse two in a real encounter. No second gain at pulse three. **C 374–382.** |

The favored mace starts stowed, shield worn, amulet visible, one hand free. Draw before melee. Ten healer’s-kit charges exist. Trauma Response needs a real spent charge and successful stabilization before granting 1 HP. Neither that path nor its injury inspection is exposed. Herbalism training gives no kit. **Packet 101–114,131,144–150.**

## Spell and ancestry gaps

* **Paladin** at 2 knows Arcane Ward, Guidance, Sanctuary and Detect Magic. At 3 add Blessing, at 4 Purify Food and Drink. Only Blessing runs. **Roster 227–232.**
* **Cleric** at 1 knows Arcane Ward, Guidance, Spare the Dying, Sanctuary and Purify Food and Drink. Add Detect Magic at 2, Dispel Magic (Lesser) at 3, Sense Magic and Shield at 4. None has an ordinary Campfire cast. **Roster 260–268.**
* **Blocker** — `Core/CampfireBlessingProfile.cs:11–17,40–43,82` accepts only Blessing. `Core/SpellCastingProfile.cs:53–54` separately admits six shared spells and Bishop Dispel. Bridge real ownership, legal targets, hands, focus, RP, concentration, strain and persistence. Sense Magic and the pre-resolution Shield reaction fall outside that list. Use the exact `operational` entries in `DescentReviewChanges/ReviewBible/data/public/spell_playtests/catalog.json` starting at lines 226, 780, 3396, 4485, 5171, 7798, 41141, 101539, 129969.
* **Ancestry** — Dwarf speed, darkvision 60 ft, smith tools and armor/weapon training are recorded. Poison-save advantage has a source hook (`Model/SourcePoisonApplications.cs:26–37`). General poison damage resistance and lighting integration were not established. Stonecunning, Mountain Born, Mountaineer and city-scoped Watchman’s Eye need relevant contexts. Human Perception, Dwarvish and Survival are selected, with no darkvision. Extreme temperature adaptation, Wayfinder and veteran standing confer no generic combat bonus. See **Roster 233–241,269–275,416–417** and `DescentReviewChanges/ReviewBible/docs/mechanics/ANCESTRY_BACKGROUND_SOURCE_BINDINGS.md:209–239,478–510,790,925`.
