# Campfire source roster — provenance review

Candidate: `3fd1c0ffba1ee98252e05db264c7e4434e132918`. Reviewed the supplied final source, retained Campfire packet, source authority files and accepted genesis/ammunition/enemy dispositions. This is read-only source inspection, not compilation, gameplay execution or a whole-engine audit.

## Disposition

Two concrete source-record corrections are needed before claiming the exact training/provenance portion of the bounded roster complete. Neither requires new mechanics, a new class, additional equipment, a broader test gate, or reopening accepted Sniper/INT-05.

### 1. Cleric fixed Religious implements training is omitted

`Laboratory/Model/CampfireSourceRosterContent.cs:78` lists the Cleric's complete `TrainingIds` with healer's kit and herbalism kit but no Religious implements proficiency. No alternate declaration of that fixed first-class training appears elsewhere in the roster source.

The supplied authority `authority/character-foundations/CHARACTER_FOUNDATION_TABLES.md:60` grants Cleric **Religious implements**. Line 83 expressly preserves that proficiency label even while actual equipment procedures remain unfinished. `authority/cleric/cleric.md:18` independently states the same tool proficiency. It is not an optional selected card, an extra item, or an unresolved deity benefit.

Minimal correction: retain the existing fixed Religious implements training declaration in the Cleric genesis with its class/foundation source binding. Do not issue new equipment or claim an implemented religious-tool procedure. Add an exact genesis/restore assertion for that required training. `Tests/EditMode/CampfireSourceRosterCases.cs:59–99` currently tests abilities, origins, HP, RP and ammunition but not the complete required training set, so the passing case does not establish this missing declaration.

### 2. Automatic Sniper declaration cites the pre-amendment Campfire manifest

`CampfireSourceRosterContent.cs:284` emits `class.soldier.automatic-sniper-shot-soldier-base-sniper-shot` with `SourceBindingId="input-0"`. `input-0` is the original immutable `Campfire_Build_Manifest.json` at `1cf42894`, which does not contain Sniper Shot. The original build document (`input-1`) also predates it. The Soldier's per-build `SourceBindingIds` at line 84 references old `soldier` rules and the initial packet but not `input-3`/`input-9`.

The exact accepted amendment is already correctly retained globally as `input-3` at line 48. Its `SOLDIER_SNIPER_SHOT_RULE_DECISIONS.md:9,25–26,46` explicitly establishes the automatic Soldier-1 grant and says not to attribute it to the original source. Current Soldier data is also retained as `input-9` at line 52.

Minimal correction: bind the Sniper declaration directly to `input-3` (or the appropriately supported current amendment data) and include the amendment in the Soldier's per-build source IDs. Preserve the accepted runtime grant and mechanics unchanged. Verify the source attribution survives canonical restore. This is an incorrect provenance pointer, not a missing Sniper implementation.

## Confirmed source matches

- Four distinct level-4 PC builds have the correct pre-ASI and final arrays. Their level-by-level class/HP facts, selected grants, automatic grants and ASI transitions are separated (`CampfireSourceRosterContent.cs:64–90`). Every card ID in those rows exists in the supplied current class data; the non-card Divine Favor/Overwatch/Sneak Attack/Poisoncraft engines are named in their class rules. Paladin Aura Scaling is explicitly automatic at level 3 (`authority/paladin/paladin.md:276`), so its additional retained declaration is supported.
- Current HP 40/35/40/35, four unspent class-sized Hit Dice, RP 4/9/no Soldier pool/3, Lay on Hands 20 and Conviction 5 match the explicitly accepted genesis allocation. They are funded at revision zero rather than inferred from capacity (`CampfireSourceRosterContent.cs:495–523`). The guarded genesis producer requires revision zero, no receipts and the exact ten actor IDs (`:430–434`).
- The Cleric's fixed mundane mace designation is correctly isolated as `FixedFavoredWeapon` with the accepted genesis-concurrence source (`:275`). No deity or new item/bonus is created.
- Soldier has a real versioned Standard-ammunition lot of 30 and an empty crossbow magazine (`:302–304,510–512`). The actual gear accounting is consistent with 89.35 lb/8.935 Load. Source cards are the requested Tactical Reposition/Steady Aim choice path rather than the old fixed fixture selection.
- Thief has the actual issued poisoner's kit and three separate empty vials (`:171–174`), declaration of capacity 3, four known Tier-I formulas, and explicit zero prepared doses (`:309,336–340`). Its carried items total 23.50 lb before any real preparation. The later 23.56-lb figure is not used to create hidden dose stock.
- Physical item identities distinguish each owner/custodian, cached versus carried placement, explicit source versus estimated masses, and bundled cached counts. The equipment allocations follow the supplied packages and encounter-authoring choices (`:99–202,444–487`). Food/water are separate native resource lots; no claimed shop/rest/preparation receipts are produced.
- Six distinct creature origins use the actual Deep Dwarf source path/revision/hash and exact STR/DEX/CON/INT/WIS/CHA 12/14/13/12/12/11, AC 13, HP 68, Speed 40, Humanoid/living and no listed resistances/immunities (`:490–493`; `authority/deep-dwarf/deep-dwarf.md:43–67`). Each has its separately owned held two-hand warhammer and clothes (`:190–201`), per the explicit Campfire-only enemy completion; no PC dwarf traits or Club substitution is attached.
- Prepared Ground and unimplemented class/ancestry/spell capabilities remain declarations. The fixed fully exposed calibration order is labeled and is not presented as rolled initiative or an ambush. These are declared limits, not new defects discovered by this review.

## Limits

No build, DLL execution, five-path run or Unity action was performed by this reviewer. The report does not independently validate all 34 Git/hash bindings; the parent reviewer audits packet and source identities. Persistence, runtime authority/custody, strict replay and changed legacy behavior are separately assigned review surfaces. This review does not establish future poison/rest, melee/Heavy Blow, Prepared Ground, awareness, class, full-fight or Unity producers.
