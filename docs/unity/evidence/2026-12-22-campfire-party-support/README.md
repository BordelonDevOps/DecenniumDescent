# Campfire Ambush • Auto Party support

[Implementation 374f59966](https://github.com/BordelonDevOps/DecenniumDescent/commit/374f5996669ffad322d520fc1a3e6aa9e1df5b3c) on top of [028f674e5](https://github.com/BordelonDevOps/DecenniumDescent/commit/028f674e59f71a74a7826b6d99795d352d77a920). Limited to automatic party choices in the j1 TEST_ONLY demonstration. The existing four level 4 classes and six CR 2 Deep Dwarves retain all stats, costs, rules, geometry, initiative and RNG. The player controls staging and the declared opening. The guide offers a command only from the current list. The engine continues to decide legality and results.

## Why seed 9 lost

The original pincer put the Paladin between multiple attackers. The first Thief attack legitimately missed with 4 + 8 against AC 13. The Soldier withdrew from the front, then spent rounds 5–9 firing at the cargo watch while other dwarves were attacking the party. The Paladin paid for two early Merciful Smites that dealt real damage but healed only 1 HP in total. The Cleric used all 9 RP by round 6. Two self-heals bought the Paladin 9 HP at the cost of two Actions. He fell in round 8. Later the isolated Soldier missed five consecutive disadvantaged shots. The party lost in round 27.

| Seed 9 observation | [Previous tactics](traces/base9.tsv) | [Revised tactics](traces/candidate9.tsv) |
|---|---:|---:|
| Enemy attacks on Paladin through round 8 | 26 of 28 | 16 of 24 |
| Actual Paladin HP lost through round 8, including hits after healing | 91 | 43 |
| First dwarf at 0 HP | Round 4 | Round 3 |
| Soldier hit rolls that landed | 11 of 20 | 14 of 22 |
| Soldier disadvantaged shots | 6 | 3 |
| Thief direct HP removed | 123 | 170 |
| Party actual HP restored | 59 | 63 |
| Conscious turns ended with an unspent Action | 6 | 2 |
| Outcome | Defeat in 27 | Victory in 21 |

The revised party still missed the opening strike. The Thief held an assisted flank, the Soldier spent three bolts on a legal grouped Suppression Fire and then finished the watch leader via Overwatch. The Paladin declined a second payment in round 2 and spent it in round 3, restoring 3 HP across the front. The Cleric healed both the Paladin and herself. Incoming critical hits still mattered. The Cleric fell in round 7 and the Paladin in round 12. A Sniper Shot ended the fight at revision 675. The Soldier stood at 30/40 and the Thief at 2/35.

## Tactical preferences

- **Paladin** keeps opening burst and protection, defers a later Smite when healing would be largely wasted on a healthy party and the target is healthy, and favors a melee attack over low-value self-healing above quarter HP. An available legal pickup can restore a companion's own weapon after revival. See seed 816 at revision 308.
- **Cleric** leaves more room for a Healing Rite on the frontline, favors multiple meaningful patients for Radiance and retains downed-ally priority. Resource exhaustion is still possible.
- **Soldier** keeps a firing lane on visible melee pressure when retreating, considers grouped Suppression Fire, marks visible targets for adjacent allies when a Bonus Action remains and no watch is set, and uses an available reload before an otherwise idle end.
- **Thief** can hold an assisted flank while healthy against a single adjacent foe. A nearby visible threat to a companion can justify closing instead of taking another Hide Action. The exact player-planned attack, observer-specific concealment and native checks still decide Backstab.
- **Party** favors finishable or engaged opponents when ranking martial choices. When contact is lost, companions can rally on known teammates. The pursuit path avoids returning immediately to cells just vacated on that turn. These thresholds express preferences. They confer no modifiers or free actions.

The current [authority manifest](authority.txt) matches the previously accepted class and shared combat sources. The game-side changes are four guide files. No enemy decisions, command handlers, save schema, dice or lore files changed.

## Fixed comparison panel

The plan and positions are identical at the start of each before/after pair. Seeds 9, 14, 19 and 816 were the existing comparisons. Seeds 1 through 4 were chosen before tuning. Each pair has a byte-identical post-declaration save at revision 127. The same predetermined formation is a favorable coordinated opening. These eight trials do not estimate the win rate for arbitrary players, layouts or seeds.

| Seed | Previous outcome and round | New victory round | Standing before → after | HP restored before → after | Disadvantaged shots before → after | Unspent Actions before → after |
|---:|---|---:|---:|---:|---:|---:|
| 1 | Unresolved at 60 | 13 | — → 4 | 91 → 78 | 10 → 0 | 44 → 4 |
| 2 | Defeat 24 | 18 | 0 → 3 | 57 → 61 | 11 → 0 | 0 → 0 |
| 3 | Victory 25 | 15 | 2 → 3 | 79 → 61 | 0 → 1 | 1 → 1 |
| 4 | Victory 12 | 13 | 4 → 3 | 51 → 46 | 1 → 0 | 5 → 0 |
| 9 | Defeat 27 | 21 | 0 → 2 | 59 → 63 | 6 → 3 | 6 → 2 |
| 14 | Victory 15 | 16 | 4 → 4 | 30 → 65 | 8 → 0 | 6 → 0 |
| 19 | Victory 13 | 12 | 4 → 4 | 54 → 56 | 10 → 0 | 3 → 2 |
| 816 | Victory 18 | 14 | 4 → 3 | 73 → 53 | 0 → 0 | 5 → 0 |

The experimental first pass won seed 9 but lost 19. The retained version narrowed the volley choice, improved rescue and recovery decisions and won both. A separate experiment moving the Cleric closer to the Paladin produced no improvement in the four established outcomes and was omitted. The old seed 1 automation cycled between cells. Its figures cover only the observed prefix through the offline round 60 watchdog. No gameplay ceiling was introduced. Unspent Actions include legitimate waits. On seed 4 the Cleric died. On seed 816 the Cleric survived at zero HP. Both previously ended with all four standing. Seeds 4 and 14 took an extra round.

See the [before](BASELINE.json) and [after](CANDIDATE.json) measurements for round-by-round knockout events, class actions, hits, resource balances, actual healing and terminal HP. Different commands can consume different amounts of randomness. No outcome used a forced roll, restored favorable branch, scripted rescue or seed-specific tactical branch.

## Verification and reproduction

- [Source and test inventory](VERIFICATION.json) covers the seven committed files, scoped tests and compilation. The new case checks current options, stale, wrong-actor and hidden input rejection, manual opening and shot choice, actual three-bolt payment, purity and legacy behavior.
- [Historical replay](HISTORICAL_REPLAY.json) records six independent strict replays of previously generated saves, including pending Overwatch, the a9 boundary, the j1 continuation and both original defeats. Future Auto Party decisions may change after restoring. The same command history still reconstructs the same state.
- [Unity Play Mode](PLAY_MODE.txt) ran the entire battle from fresh preparation in the Editor. The probe drove 11 representative decisions through the Auto Party HUD across all four roles, returning control after each. The other transitions used the session commands and the same guide. All 548 combat rows matched the corresponding native columns. The final save matched byte for byte after strict file restore. This is an accelerated batch run.
- [Windows build](WINDOWS.json) and [comparison](PACKAGED_COMPARISON.json) use the shipped managed assemblies for the four established seeds. Compare [Windows seed 9](traces/windows9.tsv) with the candidate. The Windows executable was built locally. Manual OS input, production readiness and the full repository suite were outside this verification.
- To reproduce, copy the [probes](probes/) into `engine/artifacts/party`, removing the final `.txt` on PowerShell, Python and list files. From `engine`, compile the foundation on each revision. Run `run.ps1` with `-CompiledRun` pointing at the corresponding assemblies, `-Name base` for the prior build and `-Name candidate -Full` for the candidate. Run `metrics.py` on each output directory. The candidate verifies all terminal replays and compares a second seed 9 session restored at revision 140 for 535 successive transitions. The separate historical checks use the generated files from the [continuation probes](../2026-12-22-campfire-continuation/). The Unity driver uses a local Windows Editor. Generated saves, players and screenshots remain outside Git.
