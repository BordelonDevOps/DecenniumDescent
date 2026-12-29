# Campfire Ambush · Thief

This is the TEST_ONLY level-four Rake in the Campfire development player. Start a fresh encounter for x1. An earlier save retains its original rules and automatic decisions. This review is limited to the Thief in the existing six Deep Dwarf encounter.

## What changed

The Thief can follow a prepared Backstab even when someone else opens the encounter. The automatic guide preserves the player's legal strike. It looks for living, visible targets away from the Paladin's melee reach and favors nearby threats to companions if the Paladin is down or at half strength or less. Presence next to a companion is only a planning hint. Native weapon threat and advantage checks decide whether Sneak Attack applies.

A lone Thief keeps a safe Cunning Movement exit in preference to a discretionary Feint or new coating. When exposed between attacks, he can use Vanish and then spend an Action to Hide before approaching a new target. The two commands each have to be available and paid. He also uses ordinary cover. Vanishing on a known square can leave the location known. An attempt to hide can fail, movement can reveal him and later damage from his own poison can break Vanish. The guide never reads individual Hide outcomes. It uses a legal shortsword attack, favors Venombite for a new dose when available, and checks the actual equipped weapon. Supplies, action costs, recharge, creature statistics, damage and reaction rules are unchanged.

The combat bar exposes the prepared poisons, gives the current coating and spare count, and distinguishes a planned strike, a Hide attempt, Vanish and Cunning Movement recharge. No forecast discloses a dwarf's private detection result. The new save slot is named `campfire-shade-v1.ddsave`.

## Eight matched fights

The previous r1 arm was re-run from revision zero with the previous build's compiled C# simulation in eight separate processes. Its 24 genesis, opening and terminal saves equal the prior accepted Unity files byte for byte. The x1 arm used eight fresh Unity Editor Play Mode processes on Windows. The runners stage the same legal setup through revision 124, then use the actual automatic party and defender command selection. Both use isolated storage. The eight opening comparison keys agree. Different decisions after the opening change subsequent rolls, so the results describe this fixed set of fights.

| Whole fights | Previous r1 | Thief x1 |
| --- | ---: | ---: |
| Wins / rounds / heroes standing | 8 / 124 / 30 | 8 / 122 / 28 |
| Thief standing / drops / HP lost / restored | 7 / 1 / 145 / 54 | 8 / 0 / 190 / 40 |
| Incoming rolls at Thief / hits / opportunity rolls | 26 / 17 / 0 | 36 / 20 / 0 |
| Living turn ends / unused Actions / adjacent to several enemies | 116 / 0 / 2 | 117 / 2 / 1 |
| Ended adjacent / adjacent without Vanish | 66 / 66 | 53 / 51 |
| Prepared / attempted as planned / qualified / resolved Backstab | 8 / 7 / 6 / 5 | 8 / 7 / 6 / 5 |
| Thief strikes / hits / direct HP removed | 103 / 93 / 1290 | 112 / 100 / 1281 |
| Sneak hits / after round one | 79 / 73 | 68 / 62 |
| Unseen attacks / hits / unseen follow-up Sneaks | 0 / 0 / 0 | 7 / 7 / 5 |
| Attacks while Hidden from victim / hits | 0 / 0 | 2 / 2 |
| Combat Hides / established against at least one observer | 18 / 16 | 6 / 2 |
| Cunning Movement / Vanish / steps under Vanish / Feint | 23 / 0 / 0 / 51 | 58 / 7 / 8 / 12 |
| Provision, relief and cargo watch attacks / hits / direct HP | 64 / 57 / 739 | 75 / 69 / 866 |
| Against those three with no adjacent companion / hits / HP | 20 / 16 / 154 | 36 / 32 / 376 |
| Targets away from a standing Paladin / hits / HP | 18 / 15 / 163 | 25 / 22 / 285 |
| Paladin / Cleric / Soldier standing | 7 / 8 / 8 | 4 / 8 / 8 |
| Party HP lost / restored / at end | 912 / 570 / 858 | 906 / 417 / 711 |

The six enemies have watch assignments. The last three assignments identify the original back line for analysis. Isolation is measured again at each attack, using the three companions' actual positions. These measures overlap. Neither grants a combat bonus. A Sneak hit includes the native damage group and can also be a Backstab. Unseen follow-up Sneaks exclude Backstab and downed targets. An unseen attack alone does not establish why the hit qualified. HP is actual loss, capped by the victim's remaining HP.

| Seed | r1 rounds | x1 outcome | x1 rounds | Standing / 4 | Thief HP | Backstab | Later unseen Sneaks | In-fight coatings | Isolated post hits | Thief direct HP |
| --- | ---: | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 20 | Victory | 17 | 3 | 2 | 0 | 0 | 2 | 2 | 146 |
| 2 | 13 | Victory | 12 | 4 | 12 | 1 | 1 | 2 | 6 | 147 |
| 3 | 16 | Victory | 16 | 4 | 33 | 0 | 1 | 2 | 3 | 116 |
| 4 | 14 | Victory | 14 | 3 | 4 | 1 | 0 | 2 | 6 | 149 |
| 9 | 12 | Victory | 14 | 4 | 3 | 0 | 1 | 2 | 3 | 154 |
| 14 | 19 | Victory | 18 | 3 | 10 | 1 | 1 | 2 | 5 | 193 |
| 19 | 17 | Victory | 17 | 3 | 31 | 1 | 1 | 2 | 5 | 194 |
| 816 | 13 | Victory | 14 | 4 | 35 | 1 | 0 | 2 | 2 | 182 |

## Poison

| x1 recipe | Doses | Applied coats | Attempts | Hits | Saves passed | Saves failed | Applications | Normal components consumed | Tick HP |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| poison.bloodleech | 8 | 8 | 16 | 13 | 6 | 7 | 7 | 0 | 36 |
| poison.crippler | 8 | 8 | 16 | 14 | 6 | 7 | 7 | 5 | 0 |
| poison.venombite | 8 | 8 | 16 | 15 | 8 | 6 | 6 | 0 | 0 |

The prior Thief used 8 coatings with 0 in combat. He left 16 doses unused. The revised Thief applied 8 before contact and 16 during the fights. He left 0 unused. The native rule allows two attempts per coating, including misses, within 60 seconds. Of these coatings 24 exhausted their attempts, 0 expired and 0 remained. There were 0 unresolved attempts at the end. A hit that kills its target can end without a poison save. Bloodleech tick loss is reported separately from weapon damage. Venombite and Crippler are control effects. Application and consumption are counted separately in the audit.

## Reading the fights

Seed 3 best illustrates the change. In round 8 the Thief at (11,11) spent Vanish and Hide at revisions 433 and 434. In round 9 he stepped to (10,10), applied Crippler to the shortsword and struck the cargo watch at revision 472. He was still Hidden from this target, did 16 HP of direct damage including Sneak Attack, and the dwarf failed the DC 14 save. No facing bonus is inferred from the position.

The opening remained specific to dwarf 3. On seed 1 an eligible attack missed. On seed 3 the intended defender had taken its first turn. On seed 9 the preparation Hide failed against that defender. The same five opening Backstabs resolved in both arms. For later attacks the two Hidden hits on seeds 2 and 3 are the clearest concealment evidence. The unseen hits on seeds 9, 14 and 19 included a Sneak group but do not establish that invisibility granted advantage. Seeds 1 and 4 show unseen hits without a Sneak group. The public HUD never uses these audit fields to advise the player.

Across these fights the Thief reached isolated watch assignments more often, retained all eight victories and ended every fight standing. He faced more incoming rolls and lost more HP in total. Two fewer heroes ended above zero. He made fewer Sneak Attacks and removed slightly less direct HP overall. The two unused Actions followed movement on seed 4 at revision 559 and seed 19 at revision 586. Neither turn ended next to a living enemy. No optimal path or unavoidable loss of an Action is inferred. These results support a distinct flanking role in this encounter. They do not establish general balance or a higher win probability.

## Iteration and limits

The pilot notes retain outcomes and trace hashes for the development comparisons, including failures. In one earlier approach the Thief Hid too often, lost cover before attacking and stranded the party on seed 1. A second approach illustrated the value of pairing Hide with Vanish, but using that sequence too early cost pressure on the front. One exploratory Unity run ended in defeat on seed 3 and another reached the test watchdog on seed 19 with a lone Soldier. The watchdog at round 61 is a harness guard. The final comparison starts all eight fresh again with a single guide and no seed-specific branches. The candidate's independent C# fights matched all 24 final Unity checkpoints. These are repeated experiments on the same eight seeds.

No general fix to the Soldier's or enemy's search behavior is claimed. The earlier late-fight standstill can remain relevant to other party compositions or manual play. No class selection, dice, hit chance, basic poison rule, defender behavior or live production authority changed.

## Verification and reproduction

- `authority.json` identifies the Thief class text, poison and combat procedures, previous roster decisions and implemented roster. `source.json` binds the 14 staged files on top of `f0b68d5f8c70d7a8a959ae5e22d20d4b1975f91d`. The comparison uses the previously retained Soldier build at that base.
- `Slip.json` records C# compilation from an isolated source copy and the native test. All 871 source hashes were rechecked against the implementation tree. `tests.json` adds the 26 cases listed in `drivers/verified04.list` from those same assemblies. The package report is static. The Unity runs and Windows build provide separate runtime evidence.
- `runs.json` and `traces` cover all 16 runs. Each Unity Editor used a fresh process, empty independent save and cache paths, a single session and the real Campfire scene. The test driver uses the simulation to apply commands and the scene to check selected frames, status and HUD bounds. The full fights used automated Play Mode. Editor logs and screenshots are retained locally by hash. Published Play Mode logs replace local paths and omit trailing padding. `editor-diagnostics.json` records search indexing and compiler cleanup exceptions and Unity network diagnostics where present. The player build report counts zero build warnings or errors.
- To recompute the comparison in this directory use `python drivers/metric/thief_metrics.py Prior=traces/Prior Unity=traces/Unity -o comparison.json`. The additional per-command Thief measurements are offline observations after commitment. No private game facts are sent into Auto Party. The driver sources are retained for provenance and assume the engine workspace layout and prior local fixtures.
- `hud/play.txt` records a separate seed 2 run in the Unity scene using UI Toolkit center hit tests and NavigationSubmit. A fresh replay reached the prepared turn. The six relevant action buttons were accessible. Recoating was disabled with an active coating. A prepared attack on dwarf 3 removed 18 HP and triggered a failed Bloodleech save. The test opened the journal and spent Vanish with the attack already paid. Native tests and the eight fights cover reapplication. This HUD test did not click through every dose choice.
- `legacy` covers four profiles, d1, m1, b1 and r1. Each regenerated eight continuations from the original opening at revision 124. Opening and terminal save bytes match. All 14,452 continued decisions agree. In 13 rows the comparison normalized only the order of simultaneous HP changes in one text column. `replay` records the Windows assemblies checking 122 saves, including the exact 98-row predecessor record. Four additional strict HUD checks use the same packaged assemblies.
- The Windows development player and large binary saves remain local. `BUILD_RESULT.json`, `UNITY_COMPILATION.json`, `windows.json`, `player02-smoke.json` and `hud02-packaged.json` bind the build and D3D11 startup to the checked sources. The smoke used a separate timing slot. It did not restore the player's encounter.
