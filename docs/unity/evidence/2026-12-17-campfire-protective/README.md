# Campfire Ambush • Protective Stance

This is a bounded TEST_ONLY Windows development player. Fresh encounters select `p1`. Restoring a supported earlier save retains its original rules. No production authority, new enemy statistics, class selection, rest system, or general combat rewrite is claimed.

[Implementation](https://github.com/BordelonDevOps/DecenniumDescent/commit/08fcb55aeaac1be27c32ac9dc7ad65530a087310) on Engine follows [the Guardian increment](https://github.com/BordelonDevOps/DecenniumDescent/commit/168f6cf81c19adfd83127c40c9ac23d9eaccf988). The source is the pinned [Paladin card](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/classes/paladin.md#L169) with [shared playtest rules](https://github.com/BordelonDevOps/DecenniumDescent/blob/46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4/DescentReviewChanges/ReviewBible/docs/mechanics/CLASS_PLAYTEST_RULES.md). [Review record](ACCEPTANCE.json) includes the timing and AC integration decisions.

## Play the interception

On the Paladin's regular turn choose the **Protective Stance** class card, then **Enter stance**. Use it before spending the Bonus Action. Stay within 5 feet of a companion, including diagonally, with sight of the ally and attacker. Leave the Reaction available. **Interpose** spends it to accept the shown damage. **Decline** leaves the Reaction and the interception available. With Auto Party on, Esc takes over without answering. Auto Party prioritizes a threatened adjacent ally and declines a transfer that would put the Paladin at zero.

The automatic level-one feature has one short-rest use in the scenario and costs no RP. At level four the maximum transfer is 3. The +1 AC remains through an accepted response and ends at the next regular start or on loss of consciousness or death. Guarded takes equipped AC 19 to 20, then Protective Stance to 21. In p1 a qualifying +2 Blessing supersedes the class bonus for AC 22 with Guarded, regardless of activation. Previous profiles keep their earlier arithmetic. This does not implement a new rest loop or grant a fighting style.

## What happened in Unity

The [fresh field trace](FIELD.txt) follows scouting, 45 walking steps, the targeted Thief opener and Auto Party through revision 187. The [frames](frames.tsv) are a Unity Play Mode capture. The edited local highlight is silent and includes a labeled half-speed replay of the same interception. The gallery retains original stills. These timings do not measure interactive frame rates.

| Revision | Event |
| --- | --- |
| 127 | [Paladin braces](ProtectiveStance.jpg) and retains a Reaction. |
| 158 | [Deep Dwarf 3 rolls a critical 24](InterposeChoice.jpg). Thief and Paladin still have 35 and 40 HP. |
| 159 | [The shield comes up](ShieldExtension.jpg), then [the hit lands](Interpose.jpg). The Thief goes to 14 HP and the Paladin to 37. Declining from the same pending state instead gives 11 and 40. |
| 168 | [Bolstering Presence](BolsteringPresence.jpg) gives three recipients 2 temporary HP each. |
| 181 | [The Cleric heals](DivineInvocation.jpg) the Paladin for 3 and the Thief for 8. |

## Two fresh fights

Both use seed 1, the same four level-four heroes and six CR 2 Deep Dwarves, with Paladin (6,7), Cleric (8,5) and Soldier (12,2). The isolated Soldier opening is a separate branch. The full fights are runs of the rebuilt player's managed assemblies. Only the first part of the interception fight was rendered.

| Thief | Result | Evidence |
| --- | --- | --- |
| (5,8) | Interception, then defeat in round 9 at revision 397 | [Results](PROTECTIVE.json) and [trace](protective.tsv) |
| (5,9) | Victory in round 14 at revision 503. All four standing. Stance activated but no interception triggered. | [Results](VICTORY.json) and [trace](victory.tsv) |

These are distinct outcomes. The traces do not establish that activating the stance guarantees a win.

## Acceptance and verification

Unity Rules Engine Development Part 4 accepted the exact implementation after reviewing submitted source excerpts and reported checks, including the corrected AC calculation. GPT did not execute the unpublished candidate. Publication required successful completion of the additional Windows comparisons.

- [Source inventory](SOURCE.json), [Unity compilation](UNITY_COMPILATION.json), [headless report](FOUNDATION.json) and [static package validation](PACKAGE.json). All 561 common source hashes agree across 611 Unity and 806 headless entries. The temporary [batch driver](BatchRunner.cs.txt) was removed after the build.
- [26 additional headless checks](LEGACY.json) ran on the same four assemblies as the native stance case with no source or binary drift. The two new cases cover timing, costs and ownership, strict byte restore, the real opportunity attack, both shared Reaction clocks, suspended movement, both decisions, and idempotent retries. [Disposable boundary tests](../../../../engine/com.decennium.foundation/Tests/EditMode/CampfireProtectiveCases.cs) exercise blocked sight, downed allies, mitigation and cap arithmetic, temporary HP, zero HP, concentration and knockout ordering. The concentration slot, resistance, immunity and optional knockout are isolated controls. No spell or additional knockout behavior was added to the encounter.
- [42 Protective Stance checks](HUD_PROTECTIVE.txt) across 248 total HUD assertions. The [manual prompt](ProtectivePending1024.png) and other PNGs are offscreen UI checks with no battlefield. The JPEGs show Play Mode.
- [Windows development player](BUILD_RESULT.json) built with zero warnings and errors. [Player hashes](PLAYER_MANIFEST.json) exclude debug-only backups. [Launch verification](LAUNCH.txt) used the new executable in a 1600 × 900 window with fresh initialization and no load command. Tests use disposable files outside the user's saves.
- [Windows comparisons](COMPARISON.json) use [the managed assembly runner](WindowsChecks.ps1.txt). All nine checks passed. Eight traces matched reference files. [Poison verification](POISONS.json) compared two independent fresh runs per path, so its external baseline field is empty. The two p1 fresh traces match their replay and headless traces byte for byte. The interception route restores at ten checkpoints including the pending critical and the accepted response. The alternate decline is verified independently. [Fixture hashes](FIXTURES.json) identify the exact pre-activation and pending snapshots used for the HUD checks. [The baseline witness](Baseline.ps1.txt) reuses the Guardian formation under p1. Prior-profile checks cover Guardian, the exposed frontline, Feint, scouting, pincer, Auto Party and poisons. These targeted checks do not establish full engine regression coverage, exhaustive animation quality, standalone performance or production readiness.

The local executable, video, saves and raw capture frames are excluded from this evidence commit. The [field record](FIELD.txt) includes the local clip hash.
