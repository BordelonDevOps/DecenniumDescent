# Seed 1 · Paladin death on the z1 guide

The Paladin died at the beginning of his fourth turn. The Cleric had no turn between his first drop and death.

* At revision 252 the Cleric spent 2 RP on Healing Rite. It restored the Paladin from 5 to 15 HP and left 1 RP.
* At 268 dwarf 05 rolled a natural 20. A 16-point critical hit reduced the Paladin to 0 HP. He was dying with zero failed saves.
* At 276 dwarf 04 attacked the downed Paladin. The dice were 20 and 4. The critical dealt 11 damage at zero HP and added two failures. A log based on HP changes alone cannot show this damage.
* At 277 dwarf 04 ended its turn. The next regular turn started with the Paladin's only death save, a natural 2. The third failure killed him. His turn ended at 278. The Cleric next acted at 286.

## Controlled alternatives

Each alternative loaded an in-memory checkpoint of the same native baseline, substituted the listed offered command or commands, then used the unchanged guide. No outcomes were forced. Different choices can shift later die rolls. HP columns list Paladin, Cleric, Soldier and Thief.

| Revision | Choice | First drop | Death | Result | Last revision | Final HP |
| --- | --- | ---: | ---: | --- | ---: | --- |
| — | [Unchanged z1](baseline.tsv) | 268 | 277 | Victory | 612 | 0,13,29,2 |
| 190 | [Protective Stance instead of Righteous Challenge](stance-190.tsv) | 401 | 584 | Defeat | 811 | 0,0,0,0 |
| 191 | [Lay on Hands on self, 18 to 23 HP](self-heal-191.tsv) | 552 | 695 | Defeat | 1037 | 0,0,0,0 |
| 191 | [Guard instead of attacking](guard-191.tsv) | 276 | 387 | Victory | 724 | 0,0,22,15 |
| 191 | [Disengage only](disengage-191.tsv) | 276 | 387 | Victory | 724 | 0,0,22,15 |
| 191 | [Disengage, then step to (7,6)](shift-191.tsv) | 415 | 449 | Defeat | 896 | 0,0,0,0 |
| 239 | [Disengage instead of healing, followed by automatic step to (6,6)](disengage-239.tsv) | 293 | 465 | Defeat | 672 | 0,0,0,0 |
| 264 | [Warning Shot against 05 instead of 03](warning-264.tsv) | 273 | 277 | Victory | 787 | 0,0,27,0 |

None of the alternatives kept the Paladin alive through the fight. Early Protective Stance delayed the first drop to revision 401. Five Trauma Responses and a natural 20 brought him back six times. He died at revision 584 following a death save of 8. The party lost in round 24. Changing Warning Shot to dwarf 05 imposed disadvantage but transferred the drop to dwarf 03's attack at revision 273.

## Verification

The C# continuation used the accepted z1 Unity opening save at revision 124 and the matching release assemblies. All 488 commands matched the accepted Unity trace on actor, command, target, position, HP changes, attack rolls, reason, round, revision and RNG state. The terminal save matched byte for byte. [The verification record](cause.json) contains source hashes, decoded native life events and the controlled comparison results. The alternatives ran separately in the C# simulation. Repeating the automatic step at revision 240 by hand yielded the same 434 decisions and results as the revision 239 Disengage trial.

The existing rules appear in PlaytestLife.DamageAt, PlaytestLife.DeathSaveAt and ActorLifeRules.SaveAtMarker. The terminal snapshot records the death save and both attacks. The continuation records failure counts after each command.
