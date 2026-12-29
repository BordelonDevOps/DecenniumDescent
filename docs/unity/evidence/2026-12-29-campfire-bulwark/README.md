# Campfire Paladin shield and Guard

This is a TEST_ONLY level 4 Paladin playtest on Engine, based on `049cd2674`. The only opponents in this exercise are the six CR 2 Deep Dwarves. Use a fresh encounter to get b1. Existing supported encounters retain their rules.

## Playing the defense

- The Paladin begins at AC 19 wearing his current equipment, including the shield's +2 and his Defense style. Guarded stance raises this to 20. Press **Guard** on his turn to spend an Action and raise it to 22 against the first incoming attack before his next regular turn. A hit, a miss or a stronger magical defense all use that first roll. Previewing the attack, offering a reaction and choosing a response consume no Guard bonus.
- While Guard remains active the bonus can already be spent. Protective Stance is a separate ability. Its existing transfer of a hit on an adjacent ally still requires its own eligibility and Reaction. Ordinary Guard's separate pre-roll Interpose redirect is unsupported. This demo has no incoming ranged attacks or live Staggered producer. Staggered cancellation has component coverage only.
- The HUD shows the current defense and the combat log separates **GUARD**, **BLOCK** and an ordinary miss. On a visible miss, recompute the same selected die without the effective Guard bonus. If that alone changes the result to a hit, credit Guard. Otherwise if removing the actual shield alone would allow a hit, credit the shield and play the shield contact animation. Count one prevention at most. The shield percentage measures its marginal contribution to the miss probability. There is no extra die. Natural 20 still hits.
- Position matters through the existing attack, cover, sight and pincer rules. The shield has no invented facing arc. Auto Party can step to avoid a pincer or help screen an exposed ally, preserving nearby allies and a clear route to healing when available. With a strike available, spending an Action on Guard requires at least two engaged enemies, half HP or less, and no preferred finishing blow, Smite or repeat Guard. Reevaluate after movement. These tactical priorities only run on b1.

## Authority and boundaries

The [Guard and Guarded rules](../../../../DescentReviewChanges/ReviewBible/docs/mechanics/COMBAT_ACTION_PLAYTEST.md#L81), [Staggered](../../../../DescentReviewChanges/ReviewBible/docs/mechanics/CONDITIONS_PLAYTEST.md#L673) and [Paladin rules](../../../../DescentReviewChanges/ReviewBible/docs/mechanics/classes/paladin.md#L184) govern the exercise. See [source hashes](authority.json). For this playtest only, apply base including equipment and style, stance penalty and cover. Add the greater of the applicable magical defense or the following sum.

1. Greater of Guarded and Defensive Positioning.
2. Unspent Guard bonus.
3. Greater of Protective Stance and Blessing.

The Cleric's stronger Shield spell can mask the paid bonus. Attack outcome and defense attribution share the actual roll and the original defense snapshot. No production promotion, new enemy rules or canonical numerical changes are claimed.

## Matched fights

Seeds 1, 2, 3, 4, 9, 14, 19 and 816 each used a fresh session, the same opening commands and matching revision 124 opening keys. Prior reruns m1 in C# and matches all 24 retained Unity checkpoint saves byte for byte. Position runs b1 in C# with only TakeGuard removed from Auto Party options. Unity runs full b1 in eight independent Editor Play Mode processes in 6000.3.28f1, starting at revision zero with empty save and cache locations. Position and Unity have identical genesis and opening bytes per seed. Test drivers use admitted commands and policy decisions. The two separate HUD examples below use controlled branches and do not count as wins or automated uses.

| Run | Wins | Party up /32 | End party HP | Paladin up /8 | HP lost | Cleric HP lost | Incoming | Hits | BLOCK | Paid | GUARD | Sword attacks | Pincer geometry |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Prior | 7 | 27 | 769 | 6 | 683 | 49 | 188 | 75 | 14 | 0 | 0 | 65 | 148 |
| Position | 7 | 27 | 770 | 6 | 644 | 49 | 188 | 71 | 13 | 0 | 0 | 71 | 143 |
| Unity | 7 | 27 | 770 | 6 | 651 | 49 | 189 | 71 | 13 | 1 | 0 | 71 | 143 |

HP lost sums actual decreases, including repeated damage after healing. Incoming counts recorded rolls against the Paladin, including 6 at zero HP in Unity. Pincer geometry counts an opposed pair at the attack position before eligibility modifiers. Hits include criticals. Up means above zero HP at the end. Sword attacks count AttackMeleeWeapon commands. See [full totals and breakdowns](summary.json), [individual traces](traces/) and [process records and artifact hashes](runs.json).

| Seed | Result | Rounds | Paladin HP | HP lost | Cleric HP | Incoming | Hits | Other misses | BLOCK | Paid | GUARD | Sword attacks |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | Victory | 12 | 12 | 89 | 35 | 24 | 9 | 13 | 2 | 0 | 0 | 9 |
| 2 | Victory | 12 | 17 | 76 | 35 | 25 | 8 | 16 | 1 | 0 | 0 | 11 |
| 3 | Defeat | 21 | 0 | 90 | 0 | 22 | 10 | 11 | 1 | 1 | 0 | 4 |
| 4 | Victory | 13 | 17 | 58 | 35 | 18 | 6 | 12 | 0 | 0 | 0 | 13 |
| 9 | Victory | 14 | 1 | 100 | 35 | 30 | 13 | 13 | 4 | 0 | 0 | 7 |
| 14 | Victory | 14 | 20 | 72 | 35 | 24 | 9 | 13 | 2 | 0 | 0 | 12 |
| 19 | Victory | 13 | 15 | 72 | 35 | 24 | 7 | 16 | 1 | 0 | 0 | 10 |
| 816 | Victory | 15 | 0 | 94 | 29 | 22 | 9 | 11 | 2 | 0 | 0 | 5 |

The earlier shield already contributed to defense. This increment changes positioning, adds the paid Guard option and separates the outcomes. Relative to m1, the party won the same seven fights. The Paladin finished above zero in six. Seed 3 was a defeat and in 816 the party won with the Paladin at zero. In seed 9 he blocked four attacks and finished at 1 HP. The Cleric lost 49 HP in each series and finished above zero in seven. There were no post-hit Interposes in the automated fights, no incoming opportunity rolls against the Paladin and no measured cover bonuses there. There is no demonstrated increase in Cleric protection.

Only seeds 1 and 4 diverged between the m1 and positioning-only command series. Seed 4 first changed at revision 164 when the Paladin stepped from (7,7) to (7,6) instead of ending his turn. Across that fight, pincer geometry fell from 14 to 9 rolls, hits from 10 to 6 and Paladin HP lost from 97 to 58. Total terminal party HP there fell from 109 to 103. Seed 1 supplied the offsetting seven party HP. Subsequent decisions and rolls can diverge, so these are differences across whole fights.

Guard was paid once in the automated series. Seven terminal saves were identical to Position. In seed 3 round 5 at revision 311, the Paladin traded a sword attack for Guard. In the matched control that attack dealt 12 damage to Deep Dwarf 4. The next incoming roll in the Guard branch was 12 + 5 against 22, already a miss against 20. It used the bonus and correctly earned no prevention credit. The Paladin lost 90 HP there compared with 83 in Position and the party lost in round 21 instead of 22. Total sword attacks over the fight were unchanged. The net improvement of 32 less HP lost across eight fights came from movement despite a worse Guard trade in one fight. The current evidence supports offering the defensive choice. It does not establish an automatic Guard advantage.

## Controlled defense demonstrations

Both [Guard](hud/Guard01.txt) and [physical shield](hud/Physical01.txt) start from the same legally constructed seed 3 prefix, revision 91. They diverge by commands, position and attacker. In the first, the harness verified the center of the real Guard button and sent one navigation submit. The Paladin moved, the Cleric declined Shield, and the dwarf's opportunity attack rolled 13 + 7 against AC 22. Unity showed GUARD once. In the other, an ordinary Heavy Blow rolled 13 + 5 against AC 20, enough to hit AC 18 without the shield. Unity showed BLOCK once with wind-up, raised shield and contact. Both ended at 40 HP. The matched native roll test also checks that 20 hits AC 20 without payment. The two HUD branches are demonstrations of real defenses, separate from the positioning comparison.

## Verification

The [22 focused cases](tests.json) include payment, forged history, ready and spent restoration, expiry, a pending magical Shield, criticals, roll modes, cover and existing healing and combat controls. The [shared-source compilation](Focused.json) and [static package checks](package.json) are separate from [Unity compilation](UNITY_COMPILATION.json). The earlier [control build](Beta.json) has the same non-test shared sources. It predates the new test registrations. [The build report](BUILD_RESULT.json), [disclosure checks](DISCLOSURE.txt), [fresh Windows startup](player-smoke.json) and [packaged replay](replay/packaged01/summary.json) cover the Windows Development Player. The Windows smoke checks fresh seed 9 startup. All eight full fights ran in the Editor.

Two independent [legacy continuation series](legacy/) load d1 and m1 openings and choose actions anew through the terminal states. [Strict replay](replay/packaged01/strict.tsv) also checks 74 saves with the shipped assemblies, including 50 prior saves and 24 b1 saves. [Seven additional HUD snapshots](hud-packaged.json) check the paid state before and after consumption. No user slot was loaded.

[Drivers](drivers/) reflect the local artifacts and isolated project layout. The review archive retains original driver bytes. Where Git copies omit trailing padding, `drivers/raw-format.json` records the original lines and hashes. Save files, captures, build binaries and raw logs remain local. [Editor diagnostics](editor-diagnostics.json) records startup and indexing issues separately. Run `pwsh -NoProfile -File tools/Test-Foundation.ps1 -CaseName campfire_bulwark_native` from the engine directory, and repeat with `campfire_bulwark_controls`.
