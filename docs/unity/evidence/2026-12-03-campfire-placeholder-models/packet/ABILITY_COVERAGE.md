# Campfire ability presentation coverage

This is an animation/effect binding manifest for the selected four characters and six individual Deep Dwarves. It contains no gameplay code, damage calculator, AI policy, authority grant or claim that these mechanics already execute. Native shared-C# outcomes remain controlling.

## Exact coverage

| Actor | Build | Manifest bindings |
|---|---|---:|
| C01 | Paladin 4 / Mercy | 78 |
| C02 | Cleric 4 / Bishop / Radiance | 78 |
| C03 | Soldier 4 / Commander | 71 |
| C04 | Thief 4 / Rake | 82 |
| camp.deep-dwarf.01 | Deep Dwarf CR2 | 16 |
| camp.deep-dwarf.02 | Deep Dwarf CR2 | 16 |
| camp.deep-dwarf.03 | Deep Dwarf CR2 | 16 |
| camp.deep-dwarf.04 | Deep Dwarf CR2 | 16 |
| camp.deep-dwarf.05 | Deep Dwarf CR2 | 16 |
| camp.deep-dwarf.06 | Deep Dwarf CR2 | 16 |

The JSON contains **314 distinct presentation bindings**, including shared entries expanded to their explicit actor list. Counts include passive/readout/training coverage; they are not a count of castable abilities.

## Selected content

- **C01:** all L1–4 Paladin/Mercy grants, normal longsword/javelin attacks, separate Smite and actual Mercy-heal stages; six known spell entries. Divine Strike is retained as superseded progression, not duplicate damage.
- **C02:** Divine Favor, the nine selected cards, Radiance/Bishop grants, mace, actual staged Rite/cures/Invocation, Chant/Sermon and Consecrate; all nine known spells.
- **C03:** all nine selected Soldier cards plus automatic Overwatch, three source rider visuals, reload/actual ammo, ordinary attacks and the separately approved Sniper Shot extension. Passive stationary DR, cover and awareness are readouts.
- **C04:** all nine selected Thief cards, baseline Sneak Attack/recipe knowledge, actual three prepared poisons, ancestry actions, normal weapons and all five known spells. Mindburn is known but explicitly not prepared/executable in this loadout.
- **Enemies:** each of the six has its own Heavy Blow and Prepared Ground binding, ordinary-sense and language allocation and distinct pose/role. No PC dwarf traits, generic Club rule, ranged attack or multiattack is imported.
- **All party members:** exact chosen ancestry/background features, individual skill/save/tool/language/equipment training, progression and real resource/life/inventory readouts. Weapon stow/retrieve, rest, stabilization, movement and pending choices are represented without inventing class abilities.

## Corrections retained

- Original handbook Overwatch wording is superseded by the current **1d8 source basis**. A crossbow animation does not select its damage formula.
- Soldier has **30 total bolts** under the later amendment; magazine/reserve are still separate actual stock. No extra bolts appear during Reload.
- Approved **Sniper Shot uses 1d12**; presentation does not decide its costs, acquisition or legal targets.
- Enemy senses/languages and actual held warhammer remain explicit per-instance authored bindings. Printed AC13 and Heavy Blow values are not recalculated as PC equipment statistics.

## Animation and effect limits

Generic shared clips are reused deliberately. Thrust is currently a generic launch placeholder for thrown javelins/daggers; it is not a claim of finished throw choreography. Heavy Blow uses the supplied two-hand HeavyBlow clip. Spell variants use Cast/Heal/Channel and primitive overlays, not a separately authored animation for every spell. MirrorGhost supplies a temporary visual proxy: arbitrary chosen illusion geometry and disguise templates still require their actual renderer assets.

Passive abilities, training and progression have **no activation clip**. A status/readout or optional qualified-resolution emphasis does not emit a native effect. Prepared Ground does not pulse an invented aura; darkvision does not illuminate the world; Guidance cannot reveal protected Hide consumption through FX or availability.

Radiant/healing/cure/status effects appear only for actual authorized native outcomes. Aura/zone positions, recipient subsets, duration, image count, suppression and expiry come from native data. Animation markers cannot roll, spend, move, heal, damage, apply conditions, create ammunition or pick targets. Keyed events deduplicate on receipt/event/stage/recipient, preserving retry/save behavior.

## Validation performed

- JSON parsed, IDs unique, ten actor IDs present.
- Every resolved per-actor clip checked against the actual animation.py role list. Every semantic effect is bound to a generated prefab, the static ghost helper, or an explicit overlay-only fallback.
- Every entry has actor scope, kind, trigger, source reference and presentation-only designation.
- Source handbook read in full; selected spells/cards/training checked against that document and the current owner corrections.
- No Blender/Unity playback, animation quality, native-mechanics runtime or end-to-end encounter execution is asserted by these two files. Actual clip export/prefab availability must be reconciled with the asset producer.

## Source authority

Source pin: `46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4`. The full exact source URLs and original handbook Library ID are in `ability_visuals.json.sources`. Current owner amendments take precedence over the original handbook’s Overwatch/ammunition text. These files are presentation deliverables, not edits to those sources.

## Actual asset reconciliation

The current module has **31 distinct clip names**, **75 role-template entries** including repeated common clips, and **135 ten-model clip instances**. These are authored configuration counts, not 135 distinct motions or Unity-import results. Use each entry’s `resolved_animation_by_actor`, not its optional requested cue. Missing role-specific gestures have explicit generic aliases; e.g. Paladin Channel uses Cast, Soldier sidearm uses PointCommand, and several kneeling tasks use CrouchIdle. Dedicated choreography for those aliases is not claimed.

Effect aliases resolve Poison→PoisonPuff, SightPulse→DetectionRing and BuffRing/SnareRing→a generic IllusionRing. PushStreak is explicitly overlay-only because no dedicated streak prefab exists. MirrorGhost uses the static-pose helper, not an animated clone. All exact paths and limitations are in `effect_bindings`.
