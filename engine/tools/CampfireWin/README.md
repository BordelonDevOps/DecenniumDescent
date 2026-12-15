# Campfire Ambush • seed 1 victory

One reproducible route through the source134 TEST_ONLY encounter. Start from **New ambush** on seed 1. The four level 4 heroes face the six unchanged CR 2 Deep Dwarves. This win costs the Thief's life. The Cleric goes down on the last enemy turn.

## Preparation and contact

1. With the **Thief**, prepare poison at the secured site, finish the watch, then apply Bloodleech to the shortsword.
2. With the **Soldier**, remove the shield, drop it and reload five bolts. Keep the Paladin's shield equipped.
3. With the **Cleric**, retrieve the mace. Let each task finish. Use **Continue time** when the next action is waiting on the clock. The full sequence, including fractional boundaries, is in `player.tsv`.
4. With the **Thief**, leave safety. Move one cell east at a time in the order **Thief, Cleric, Soldier, Paladin**. Complete three passes in that order. East increases the first coordinate. The front pair are now at (7,2) and (7,1), the rear pair at (6,2) and (6,1).
5. Send the Thief one cell farther east. Contact interrupts this step. Complete it to (8,2) on the first combat turn.

## Combat

Use **Guarded** for the Thief, Cleric and Paladin, **Focused** for the Soldier. For melee choose **1h**, **Ordinary outcome** and **Keep current Press**. Use DEX for the Thief and STR for the Cleric and Paladin. Use **Sniper Shot** on the Soldier's attack turns. End each regular turn after the listed inputs. When someone cannot act, advance their turn if prompted.

At the Paladin's Mercy prompt choose the Paladin and Soldier in round 1. Add the Cleric for rounds 2–6. Use Cleric, Paladin and Thief for rounds 7–11, then Cleric and Paladin. On rounds 2 and 3, choose **Merciful Smite · 2 RP** on the Paladin's hit and assign all 3 points of healing to the Cleric.

Numbers in the table identify Deep Dwarves. An unqualified melee target uses **Weapon attack**. Walk the listed cells in sequence. The line holds while the first three dwarves fall, then the front line moves around the bodies on the east side to engage the remaining three.

| Round | Thief | Cleric | Paladin | Soldier |
|---|---|---|---|---|
| 1 | (8,2) → (9,3) → (10,3) | (8,2), Divine Smite 02, then (9,3) → (10,2) → (11,3) | (7,2) → (8,3) → (9,3) | (7,2) → (8,2), shoot 02 |
| 2 | 02 | Healing Rite on self | 02 + Smite | Shoot 02, move to (9,2) |
| 3 | 02 | Healing Rite on self | 01 + Smite | Shoot 01 |
| 4–5 | 01 | Healing Rite on self | 01 | Shoot 01 |
| 6 | 01 | Divine Smite 04 | (10,2) → (11,2) → (12,3), attack 04 | Reload |
| 7–8 | 04 | Divine Smite 04 | 04 | Shoot 04 |
| 9 | (11,2) → (12,2) → (13,3) → (12,4) → (11,5), attack 05 | Divine Smite 05, then (12,4) → (12,5) | (12,4) → (13,5) → (12,6), attack 06 | Shoot 05 |
| 10 | 05 | 06 | 06 | Shoot 05 |
| 11–14 | Down, then fallen | 06 | 06 | Shoot 05 except reload on 12 |
| 15–20 | Fallen | Move to (13,6) on 15, attack 03 each turn | 03 | Shoot 03 except reload on 18 |
| 21 | Fallen | Down | Attack 03, then finish the encounter | — |

**Last turn.** The Paladin stands at (12,6) and the last dwarf, 03, has 1 HP at (12,7). The one-handed longsword attack takes it down. The encounter closes at revision 568 with the Paladin at 31 HP and the Soldier at 40 HP. Across the fight the Soldier takes 17 shots and reloads three times after preparation.

## Reproducing the result

From the repository root run `pwsh -NoProfile -File engine/tools/CampfireWin/Test-CampfireWin.ps1`. The script writes a new directory under `engine/artifacts/campfire-win/`. It lists the directory at startup.

- `player.tsv` records all party and clock selections, cells and HP changes. `trace.jsonl` adds the enemies, principals and exact command fingerprints.
- `r44.ddsave` starts round 1, `r545.ddsave` resumes round 20 and `r566.ddsave` is ready for the last swing. `r567.ddsave` awaits encounter closure. `r568.ddsave` has the final result.
- `compilation.json` records inputs and assembly hashes. `victory.json` requires a closed victory, strict external restore and a byte-identical 23-command continuation from r545.

This script drives the C# session from fresh preparation. Every player command comes from the current actor's **Options** and goes through **SubmitPlayer**. Every enemy command uses **StepEnemy**. The script checks attack visibility and exact weapon variants. The preparation window, stance prompts, Mercy picker, movement and ability targeting are the corresponding Unity controls. The script exercises the host directly. It does not click the Unity interface or measure rendering speed. Other routes can produce different initiative, rolls, casualties and outcomes.
