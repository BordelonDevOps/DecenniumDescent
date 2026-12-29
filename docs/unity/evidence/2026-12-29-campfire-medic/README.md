# Campfire Cleric review

Engine base `3c75bdc753d85a8a491afbfa0a4c226fea7a8ff3`. TEST_ONLY Campfire candidate, Unity 6000.3.28f1. The reviewed owner is the level 4 Cleric with the Battlefield Medic background. The kit effect comes from her background and an actual equipped asset. Other Clerics gain nothing by default.

## What changed

1. With one downed patient and no second urgent patient, favor an effective Healing Rite over the more expensive group Invocation when both qualify. Consider Chant at full Conviction if at least two injured recipients qualify now. Avoid unnecessary one-recipient spending.
2. After urgent support, consider a single admitted movement step for safer coverage around the Paladin. Preserve existing recipients, avoid fire and adjacent visible threats, and avoid drawing opportunity attacks. Emergency movement for the kit is separate. If a legal Spare target is one step away from treatment range, consider a paid step and assess the options afresh. A healthy, unengaged Cleric can enter reach of at most one new perceived enemy for this rescue.
3. The Aid button uses Trauma Response on a dying living ally within 5 feet with a clear path. An Action, an available hand and one charge from the accessible ten-charge healer's kit are required. Stabilize with the standard recovery d4, then grant 1 direct HP. Keep injuries and prone status. No spell bonuses, RP or Conviction cost. Spare the Dying still only stabilizes. No class grants, enemy AI, dice, spell values or production rule changes.
4. Review correction. The revised Auto Party priorities and support movement are restricted to m1. Original d1 saves keep d1 automatic choices. The d1 experimental policies exist only as test controls. Also reject a forged but individually plausible recorded HP gain under strict replay.

## Fixed comparison

Every arm used the same seeds and opening inputs. The starting control is the retained accepted Unity series. Spending and the Medic candidate each ran in eight new, independent Unity Editor Play Mode processes with empty save/cache scopes and preferences disabled. The intermediate positioning comparison ran in eight fresh C# processes. Each started at revision zero. No old encounter was used to start a comparison. The d1 arms have identical starting and opening bytes per seed. The m1 profile changes serialization, with matching opening keys at revision 124.

| Arm | Wins | Party above 0 HP | Cleric above 0 HP | End HP | HP restored | Of which Paladin | Revivals from zero | Spare | Kit | Cleric steps | Unspent Actions |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Prior Unity d1 | 7/8 | 26/32 | 6/8 | 661 | 357 | 258 | 2 | 1 | 0 | 0 | 17 |
| Spending only, Unity d1 | 6/8 | 22/32 | 5/8 | 532 | 373 | 269 | 2 | 7 | 0 | 5 | 16 |
| Spending and positioning, C# d1 | 7/8 | 26/32 | 7/8 | 750 | 374 | 337 | 4 | 6 | 0 | 20 | 5 |
| Plus Trauma Response, Unity m1 | 7/8 | 27/32 | 7/8 | 769 | 379 | 342 | 8 | 3 | 4 | 17 | 5 |

HP restored counts positive party HP changes on Cleric commands including applicable riders. Recoveries count transitions from zero to positive HP, potentially more than once for one patient. Unspent counts regular turn ends at positive HP with the Action unspent. Steps include ordinary combat movement. All arms spent 72 total Cleric RP with median exhaustion in round 6. Conviction spent and gained respectively were 44/4, 42/2, 45/8 and 45/8. No Cleric ended a conscious turn with both an unspent Action and RP or Conviction remaining.

| Seed | Result | Round | Above 0 HP | Cleric HP | Cleric healing | First zero RP | Unspent Actions | Kit uses |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | Win | 12 | 4 | 35 | 50 | 6 | 0 | 0 |
| 2 | Win | 12 | 4 | 35 | 54 | 8 | 1 | 0 |
| 3 | Loss | 22 | 0 | 0 | 41 | 5 | 0 | 0 |
| 4 | Win | 12 | 4 | 35 | 55 | 6 | 0 | 0 |
| 9 | Win | 14 | 4 | 35 | 38 | 6 | 0 | 4 |
| 14 | Win | 14 | 4 | 35 | 53 | 5 | 4 | 0 |
| 19 | Win | 13 | 4 | 35 | 37 | 9 | 0 | 0 |
| 816 | Win | 15 | 3 | 29 | 51 | 5 | 0 | 0 |

- Only seed 9 diverged from the positioning control. At revision 384 the Cleric stepped closer instead of stabilizing from range. At revisions 385, 450, 478 and 590 she brought the Paladin from 0 to 1 HP using kit charges at zero RP. He stood each time. After the fourth rescue he finished dwarf 06 and ended the encounter at 1 HP. The positioning control also won, with the Paladin still at zero. The difference includes subsequent decisions and rolls.
- Seed 3 still lost. The Cleric stabilized the Paladin from range twice in rounds 6 and 7. Seed 816 went from four characters above zero in the baseline to three, losing the Paladin despite a successful round 8 Spare. The positioning control and m1 had identical command rows on both seeds. Spending alone also lost seed 2 in round 37. These results show a tradeoff over a small fixed sample. No win-rate gain or universal balance claim.
- Scripted Unity HUD drills used separate legal seed 14 setups. The manual drill checked body picking, preview, cancellation with unchanged bytes, then portrait selection. Auto Party was switched on with 1 RP. Both rescued the Thief, spent one charge, preserved two wounds and prone, and replayed exactly. They are separate from the eight trials. The UI was exercised programmatically, without physical pointer capture.

## Review boundaries

The eight m1 Play Mode processes used the 25-file matrix source. A subsequent camera-only correction passed the repeated manual rescue with identical save bytes. GPT's initial review of the 26-file source requested d1 policy isolation. The final source changes just the two party decision files and adds the forged gain test relative to that review. All eight fresh m1 fights were repeated in C# on the corrected source, matching Unity genesis, opening and terminal save bytes and all command rows. A further fresh seed 9 Play Mode run on the corrected source verified the four actual rescues again. Separately, each prior d1 opening was loaded and continued by Auto Party to the exact original terminal bytes. The legacy trace check ignores the roster-dependent opening text and orders simultaneous HP fields by actor after decoding. All command rows otherwise match.

Thirteen focused tests and static package validation passed. A separate full replay of 24 old saves, 24 m1 saves and two rescue saves verified byte equality on the corrected simulation. This is focused coverage. The broad HP-gain prohibition is a component control because the encounter contains no live producer. Separate injury identification, general kit transfers/refills, other classes and production canon are outside this change. Rescue movement considers the first legal Spare target. Isolated Editor startup logs include a SearchDatabase indexing exception, occasional certificate errors and two spending-control IL postprocessor cleanup exceptions. Trial completion, output seals and replay were verified independently.

## Evidence index

- `source.json`, `authority.json`, `tests.json`, `package.json` and `pre-gate-tests.json` identify reviewed sources, rules, focused checks and static validation.
- `runs.json` records all 32 runs, assemblies and sealed hashes. `Sight01.json`, `Spend.json`, `Position.json`, `Final.json` and `resource-use.json` give per-seed metrics and rollups.
- `gated.json` and `gate9.txt` document the corrected source comparison. `legacy/continued.json` contains the prior-profile automatic continuation checks. `replay/` contains the corrected-source strict replay checks. `hud/` contains the separate manual and automatic UI records.
- The review archive also contains the full staged diff, source files, control sources, trace files, screenshots and compilation reports. Generated game binaries, user saves and review archives are kept out of Git.
