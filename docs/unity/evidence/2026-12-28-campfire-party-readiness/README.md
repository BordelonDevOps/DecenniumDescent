# Campfire Ambush • party tactics and combat HUD

This is a **TEST_ONLY d1** playtest on Engine based on `96968db0c`. The party consists of the level 4 Paladin, Cleric, Soldier and Thief against six CR 2 Deep Dwarves. The scope is Auto Party decisions and player feedback. The roll rules, enemies, spell access, class progression, persistence format and RNG remain unchanged. This pass cannot establish full level 4 coverage, general encounter balance or production readiness.

## What to look for

- **Cleric.** In Auto Party, discretionary Shield and Sanctuary leave enough RP for two Healing Rites or, with at least two Conviction, Invocation and a Rite. A target at 5 HP or less can override the reserve if the quoted cost is affordable and AC improves. No attack roll is available at decision time. A useful group Chant can take priority over self-Sanctuary. An already spent Action no longer prompts an unnecessary mace retrieval. Manual reactions remain available.
- **Paladin.** With Interpose available for an ally against the current target, Auto Party favors the admitted sword strike in place over an optional flanking step. In seed 19 at revisions 510–511 the Paladin entered Protective Stance and struck dwarf 6 for 8 without leaving (10,8). The later target decision avoided the protected ally. This is evidence of positioning, not a damage transfer.
- **Soldier and Thief.** The Soldier considers a visible target of an active Backstab plan, without consulting hidden detection outcomes. Auto Party prefers an alternate legal shot or an optional Overwatch decline. A sole shot remains possible. Manual Suppression Fire prefers a legal group clear of the mark. You can edit the targets to include it. The warning describes the consequence of firing, without promising a hit or revealing who detected the Thief. The Hide hint distinguishes an attempt that was already made.
- **HUD.** Arched portraits, a contoured rail, round ability icons and a smaller Shield prompt reduce panel borders. More opens the grouped actions. Hover or focus an icon to see its terms and the reason it is unavailable. Shield shows HP, effective AC before and after for a visible attacker, reaction price and remaining RP. The Soldier's watch area has a non-interactive owner label where space permits.

## Eight paired Unity encounters

The two columns in each pair show the previous d1 behavior followed by the candidate. Every run began in a separate Editor process with empty save and cache locations, disabled preferences, no encounter, no receipts and initial RNG equal to the seed. Each played the same preparation inputs from revision zero. The genesis and opening save bytes matched within each pair. The driver paused at the scene for UI checks and selected legal Auto Party and enemy commands until the terminal outcome. No saved fight supplied a starting position.

| Seed | Outcome | Rounds | Standing | Cleric HP restored | Soldier hits / shots | Backstabs |
| ---: | :--- | :--- | :--- | :--- | :--- | :--- |
| 1 | Loss → win | 17 → 16 | 0 → 4 | 44 → 75 | 9/16 → 14/18 | 0 → 0 |
| 2 | Win → win | 16 → 13 | 3 → 4 | 30 → 38 | 12/16 → 13/15 | 1 → 1 |
| 3 | Win → win | 15 → 15 | 3 → 3 | 51 → 51 | 16/18 → 16/18 | 0 → 0 |
| 4 | Win → win | 13 → 13 | 4 → 4 | 46 → 46 | 15/18 → 15/18 | 1 → 1 |
| 9 | Win → win | 16 → 16 | 3 → 3 | 50 → 50 | 14/18 → 14/18 | 0 → 0 |
| 14 | Win → win | 14 → 15 | 4 → 3 | 47 → 49 | 11/16 → 14/17 | 0 → 1 |
| 19 | Win → win | 12 → 12 | 4 → 4 | 51 → 51 | 10/14 → 10/14 | 1 → 1 |
| 816 | Win → win | 12 → 15 | 4 → 4 | 22 → 46 | 10/14 → 15/17 | 0 → 1 |

The candidate won 8/8 versus 7/8, with 29 versus 25 of 32 party members standing. The Cleric restored 406 versus 341 HP and the Paladin restored 119 versus 71 HP on their respective commands. Mercy can overlap these figures. Enemy rolls against the Paladin rose from 150 to 160. The Soldier hit 111/135 against 103.65 expected from previews, versus 97/130 against 96.86 expected. Disadvantaged shots fell from five to zero. Overwatch accounted for 51/60 hits in the candidate. Changed choices can change the subsequent sequence of rolls. These eight results cannot attribute all improvement to tactics.

## Limits and negative results

- The Cleric died on 3 and 9. The Thief died on 14 despite landing an 18 damage Backstab. Seed 816 took three more rounds. Sneak Attack count stayed at 68. A planned strike may expire, be detected or miss. The seed 3 early volley occurred after the plan expired.
- Auto Party declined all 153 Shield offers, used no Sanctuary, cast Arcane Ward 13 times and used Spare the Dying three times. Live Cleric turns ending with an unspent Action increased from 7 to 14. This remains a conservative resource policy. Acceptance of an affordable emergency or reserve-preserving Shield is covered by focused selector inputs, including constructed boundary states. A real pending offer was separately accepted and declined in the response test. The same 16 + 5 hit AC 19 and missed AC 23, as quoted. No RNG was consumed answering.
- No natural Interpose or Vanish occurred in the eight candidate fights. The [separate seed 9 positioning trial](RESCUE.md) did transfer damage after a manual step, but the party lost in round 21. That step is excluded from Auto Party. A small sample cannot establish readiness for every route or a specific win rate.
- [Verification](VERIFICATION.md) distinguishes the paired trials, supplementary HUD checks, offline replays and Windows build. [Baseline](baseline.json) and [candidate](final.json) include detailed role counts. The local capture hashes and per-seed results are in [evidence.json](evidence.json).
