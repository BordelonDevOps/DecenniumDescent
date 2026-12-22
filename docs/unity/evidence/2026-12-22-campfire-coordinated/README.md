# Campfire • Coordinated Ambush

**TEST_ONLY Stage 9** on Engine. Base `fad00f9b28432caee7e4a9b0b52b7980e5018614`, reviewed candidate `dce35f57491893e1beb6175844ffa22ad88cd4bb`. Four level 4 adventurers face six CR 2 Deep Dwarves. The prior tactical encounter remains a distinct profile. This changes neither enemy stats nor general hit chances, damage or encounter capacity.

## Play the ambush

1. Scout and choose your lanes. Move the Soldier into position before clicking **Overwatch**. Aim the 15 ft square with a ready crossbow. Adjust it or cancel freely. Moving the Soldier clears the plan.
2. Use **Hide** with the Thief, approach one dwarf and select **Backstab** within 5 ft. Choose the actual weapon and attack variant. Keep both participants in place and leave that dwarf alone. A plan records intent. Success against each observer stays private.
3. Bring the Cleric within support distance behind the Paladin. Declare the Paladin's opening against a different dwarf. Initiative still decides who acts first. In a valid reaction window, **Fire** spends a bolt and Reaction. **Hold** gives up the interval's shot. The first Bonus Action pays for preparation at entry, even when nobody triggers it.
4. On the Thief's first turn use the matching strike while the mark remains surprised. Try **Cunning** to slip through an occupied tile to a legal endpoint without an opportunity attack. Break sight and use **Hide** with an Action. **Vanish** spends its own Bonus Action and use. It makes the Thief invisible and does not erase known locations. **Feint** can set up another strike.
5. Keep the Paladin in contact, guard allies, and use equipped **Lay on Hands** when needed. Heal from the Cleric's portrait targets. Keep the Soldier clear of melee when possible. A guard can still choose to engage a flanker.

## Four fresh games

The driver reused the four Stage 8 seeds in the same order. Each run starts at revision zero. The earlier demonstration supplies player commands for scouting, preparation and positioning only. The driver then puts the Soldier at (9,4) covering the square starting at (9,6), puts the Thief at (5,9) with a Dexterity shortsword plan against dwarf 3, and holds the Cleric at (8,5) behind the Paladin at (7,7). The Paladin declares a melee opening against dwarf 1. The driver prefers Guarded and the declared attack on that turn if legal, then uses the actual role guide and enemy policy. Units roll initiative normally. No save from a previous fight, roll substitutions or outcome filters enter these runs.

| Seed | Outcome | Round | Combat seconds¹ | Dwarf attacks on Paladin / Cleric / Soldier / Thief | Idle slots² | Unchanged life slots |
| --- | --- | ---: | ---: | --- | ---: | ---: |
| 14 | Victory | 15 | 85.2 | 24 / 0 / 7 / 1 | 16 of 101 | 51 |
| 19 | Victory | 13 | 72.6 | 21 / 0 / 7 / 2 | 11 of 87 | 39 |
| 816 | Victory | 18 | 102 | 28 / 14 / 1 / 0 | 17 of 123 | 64 |
| 9 | Unresolved at r769 | 26 | 151.8 | 27 / 11 / 12 / 7 | 21 of 141 | 77 |

¹ Simulation clock. [Traces](traces/) also give machine timings under concurrent development load. They are unsuitable as a frame rate or input latency benchmark.

² A completed living, unsurprised slot with no substantive action by its actor and no HP, temporary HP or death change. The last column also counts unchanged-life slots with activity such as misses or movement. A sentry holding its post can count as idle. Seed 9 remained live at the native history limit on the relief watch’s turn. The sample contains three wins, no confirmed losses and one unresolved run. It does not establish a win rate.

| Seed | Paladin hits taken / HP lost³ | Challenge save | Protective Stance | Lay on Hands uses / points | Cleric HP to Paladin / others | Cleric RP / Conviction spent |
| --- | --- | --- | --- | --- | --- | --- |
| 14 | 6 / 47 | Passed | No | 0 / 0 | 27 / 0 | 6 / 5 |
| 19 | 6 / 70 | Failed | Yes | 0 / 0 | 50 / 0 | 8 / 5 |
| 816 | 10 / 97 | Passed | Yes | 5 / 20 | 45 / 0 | 8 / 5 |
| 9 | 12 / 91 | Failed | No | 2 / 8 | 41 / 8 | 9 / 5 |

³ Cumulative HP loss from all causes. Healing includes riders. Bolstering Presence and two Merciful Smites occurred in each run. No Interpose decisions arose in these four formations. The separate native `campfire_watch_interpose` fight places an ally at risk, resolves Interpose before offering Overwatch, and strictly restores the pending choice and completed response. Seed 816 uses equipped Lay on Hands at r333, r423, r447, r579 and r603. [Full measurements](ENCOUNTERS.json) include incoming attacks by dwarf, protection, healing costs and offensive support.

| Seed | Soldier hits / shots | Disadvantage | Overwatch fires from attack / inside move / entry | Earned Backstab damage | Combat Hides / Cunning | Sneak Attacks | Thief strike damage + poison |
| --- | --- | ---: | --- | --- | --- | ---: | --- |
| 14 | 13 / 18 | 8 | 4 / 3 / 0 | 18 | 5 / 5 | 9 | 146 + 7 |
| 19 | 14 / 16 | 10 | 6 / 2 / 0 | 15 | 4 / 4 | 8 | 129 + 0 |
| 816 | 10 / 16 | 0 | 2 / 0 / 0 | 19 | 4 / 6 | 11 | 206 + 9 |
| 9 | 11 / 20 | 6 | 2 / 2 / 1 | Miss, no earned advantage | 6 / 7 | 7 | 145 + 8 |

Damage counts post-defense packets, which can exceed remaining HP. Every run used one staging Hide and planned one strike. The Soldier fired on all 22 offers. **24 of 70 shots** had disadvantage, including 10 of 16 in seed 19. The earlier 31 of 38 report used different tactics. Remaining adjacent threats still impose the accepted penalty. The JSON Soldier field `prepared` counts the separate positional modifier, not the staging reservation. Event totals archive transitions before live Overwatch records expire. These traces supersede the initial candidate. Corrected Hide availability changed some later turns, including the capped run. Each trace was verified against the corrected implementation.

## Changes after the first review

The initial submission received a hold for two corrections. In `campfire_hide_changed_sight`, the Thief at (3,9) spends one Action and rolls once. Dwarves 1 and 3 are screened by slate. Dwarves 2, 4, 5 and 6 retain clear sight. The same-position retry is denied after success in seed 1 and failure in seed 224. Dwarf 2 then moves from (10,7) to (10,6) and loses sight. Only that newly screened dwarf can face the next check. Another unchanged retry is denied. Both sequences strictly restore. The HUD communicates an attempt without identifying who was fooled.

The Vanish case now checks that assessment quotes both one Bonus Action and one short-rest use of the Vanish resource, then verifies actual payment and duplicate submission. The packaged checks include these corrected paths.

## What the tests demonstrate

- [Seed 14](traces/seed14.tsv) starts with the Soldier before the Thief. The Paladin's declaration leaves dwarf 3 undisturbed. At r133 the Thief rolls 1 and 15, hits with +8 against AC 13 and deals 18. Cunning Movement at r134 leads to Hide at r165. The Soldier fires at r169. At r193 the Cleric heals the Paladin from 28 to 36 from (8,5). After returning, Feint and a 15-damage hit follow at r214–215. That later hit does not establish uninterrupted concealment through clear sight.
- None of the four full fights triggered a shot before the Soldier's first Start. The [separate Unity exercise](PLAY_MODE.txt) repeats the native seed 9 retreat from fresh commands. Dwarf 2 attacks the departing Paladin. At r67 the HUD offers Fire at 60% or Hold. Firing at r68 spends one bolt and one Reaction before first Start. Snare resolves at r69. Native checks cover cancellation, movement, retries, Hold, restoration, the ordinary first-Start Reaction refresh and second-Start expiration. This timing exercise differs from the full seed 9 formation.
- Independent Backstab checks compare earned and failed concealment, a discarded plan, movement and an intervening attack. Legitimate observation can end ordinary concealment. The exact pre-revelation benefit has its own conditions. No extra opening +2 stacks on it. Vanish was exercised separately in Unity and native tests. The full runs did not spend it. These dwarves have no Hide or Vanish action, so an isolated non-movement enemy reveal remains unexercised in this roster.
- 161 exact attack previews matched modifier, AC and one or two dice at resolution. 22 private forecasts withheld odds. Focused checks separately exercise percentage math, cover, pincer, suppression, native rolls, pending responses and reloads. Four strict checkpoints at r140 continued byte-for-byte through r147. Each final save passed strict replay, including the capped fight. Repeating Stage 8 seed 14 reproduced the prior r497 save hash.
- [Class checks](CLASS_CHECKS.txt) cover the four amended drafts and regenerated public and mechanics records. The index retains 17 classes and 1,224 cards. The sorted [authority manifest](authority.txt) binds the four public records and shared combat rules to the new a9 profile. Source changes give role guidance separately from costs and permissions. Earlier profiles retain their own behavior.
- [Verification](VERIFICATION.json) records 56 focused native cases, static package checks, source hashes and Unity compilation. [Play Mode](PLAY_MODE.txt) includes 106 assertions across the new and prior profiles. The instrumented Editor invokes real controls and target handlers. The capture sequence shows selected actions from separate runs with intervening turns omitted. [Media hashes](CAPTURES.json) refer to local files outside Git. [Windows](WINDOWS.json) covers the Development build, 21 checks against the packaged assemblies and the same r553 final save as native seed 14. No owner player was launched, interrupted or given a historical save. This is focused qualification. Full repository regression, manual Windows input and production authority remain outside the claim.

## Reproduction

From `engine`, copy the [probe files](probes/) to a fresh directory under `artifacts` and strip the final .txt from PowerShell and list filenames. Keep C# probe names unchanged. Use PowerShell 7 and run `tools/Test-Foundation.ps1 -CaseName campfire_hide_changed_sight -ResultsRoot artifacts/coordinated/native03`, then pass the resulting run directory as `-CompiledRun` to `focus.ps1 -Name final03` and each separate `run.ps1 -Name correctedN -Seed N`. The script reads the tracked Commander trace for player inputs. Use unique output names. Run `tools/Validate-Package.ps1` without temporary drivers. With the Editor closed, the local Windows harness uses Unity 6000.3.28f1 for `unity.ps1 -Name hud03` and `unity.ps1 -Name build02 -Build`. Its build destination is under `artifacts/coordinated`. Use `packaged.ps1 -Name packaged02 -Player <new build folder> -CompiledRun <run directory>` in a fresh process. Reuse the [Stage 8 probes](../2026-12-22-campfire-tactical/probes/) for the compatibility trace.
