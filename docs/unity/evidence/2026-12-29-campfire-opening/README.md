# Campfire Ambush opening and presentation

This is a TEST_ONLY Campfire playtest on Engine. Source commit `02f33c68681cefe4555bb172b4ef02c467b9a0a7` follows `3d569c280752590987e6d2db7a410399bd3f5e3e`. See [the review decision](REVIEW.md) and [live play notes](LIVE.md).

## Why the opening sometimes felt weak

Repeated starts formerly replayed the same seed. On seed 1, the Thief rolled 3 and 2. Even the higher roll plus 8 failed against 13. The Soldier then spread three points of suppression across three dwarves including the Paladin's intended target. That attack spent the target's prepared opportunity. The Paladin rolled 4, low enough to miss even with the extra 2. A prepared strike still depends on initiative, target state and the roll.

The party guide now considers a companion's still-available, visible opening before firing, choosing another legal attack when possible. The Thief's viable Backstab takes priority if marks conflict. A manual player can choose differently. On the same seed and deployment the Thief still missed. The Soldier then hit dwarf 3 for 14 with Covering Fire, the Paladin kept the prepared forecast against dwarf 1 and dealt 21 with Smite, and the Cleric dealt 5. Changing the actions changed later rolls. No damage formula, enemy statistics, random stream implementation or combat rules changed.

Interactive fresh starts vary among the eight supported d1 fixtures. Repeat seed resets the current fixture. Loading resolves the recorded fingerprint and still runs the existing validation. The Opening tab keeps publicly reported round-one rolls from the current session. It cannot reconstruct events before a load. A numerical defense and miss margin require a matching public forecast.

## Eight paired Unity Editor fights

Each side started fresh, with identical genesis and staged revision 124 bytes per seed. The reference is the prior accepted Corrected trial. Sight01 is the frozen trial with this update's model. Values below are the **net loss of dwarf HP during round one** from command deltas. Standing counts party members with positive HP at the end. V means victory and D means defeat, followed by round.

| Seed | Previous HP lost | Updated HP lost | Previous | Updated | Standing now |
|---|---:|---:|---:|---:|---:|
| 1 | 10 | 40 | V16 | V14 | 4 |
| 2 | 68 | 68 | V13 | V13 | 4 |
| 3 | 26 | 54 | V15 | D19 | 0 |
| 4 | 56 | 56 | V13 | V13 | 4 |
| 9 | 34 | 34 | V16 | V16 | 3 |
| 14 | 60 | 60 | V15 | V15 | 3 |
| 19 | 36 | 36 | V12 | V12 | 4 |
| 816 | 23 | 23 | V15 | V15 | 4 |

Round-one totals rose from 313 to 371 (+18.5%). Only two seeds changed. Victories fell from eight to seven and survivors fell from 29 to 26. These eight fixed deployments cannot establish a general improvement in balance. On [seed 3](traces/seed3.tsv), dwarf 3 had already taken its first turn before the Soldier could act. The changed sequence gave a stronger first round but a critical hit dropped the Paladin in round 3. Invocation brought the Paladin back to 6 HP. The Paladin fell again in round 5 and the Cleric in round 7. The fight ended in defeat in round 19. The comparison cannot isolate the cause of every later roll. Seeds 9 and 14 still lost the Cleric and Thief respectively.

## Checks and reproducibility

- [Source inventory](source.json) identifies the 17 committed files by SHA-256. [Scope](scope.json) separates the test, compiler, package and playtest inventories. [Unity compilation](UNITY_COMPILATION.json) covers 14 changed runtime C# files. [Static package validation](package.json) covers all 17. [Windows build](BUILD_RESULT.json) and [packaged hashes](packaged.json) identify the Unity 6000.3.28f1 development player. The build reported zero warnings and errors.
- [Backstab](backstab.json) and [11 other focused cases](cases.json) passed. These include current and legacy save handling. [Nine disclosure checks](DISCLOSURE.txt) passed. This was focused testing. The global engine suite was not run. A pre-existing Editor SearchDatabase.IndexationOnStartup exception occurred separately from the fight checks.
- [Paired metrics](openings.json) include both opening sequences and trace hashes. [Traces](traces/) retain the eight updated fights. [Strict replay](strict.tsv) matched all 48 save round trips at genesis, deployment and the end of each fight, including the defeat. The terminal replays checked receipts for 3,534 prior and 3,527 updated post-deployment commands. [Replay assembly hashes](replay-dlls.json) identify the verifier inputs.
- [Sight01 control results](picks.json) cover 839 center and bounds probes in the eight runs. Of 1,831 package files, only nine Unity presentation files differed between Sight01 and the final player. The model was unchanged. [Final fresh Editor seed 816](verification816.json) reproduced the full trace and all three save hashes, with 105 control checks and [17 targeted checks](RETPASS.txt). The latter exercised the actual picker using Shoot and Arcane Ward with controlled presentation positions and eligibility. The two builds did not both run eight fresh fights.
- The retained probes are archived from the test workspace. `openings.py` ran in `engine/artifacts/sight` and `sight-replay.ps1` in `engine/artifacts/roles` with local FreshCombat/Corrected and FreshCombat/Sight01 trial folders and saves. `SightPick.cs.txt` and `DisclosureProbe.cs.txt` document the isolated probes. [Supplement](SUPPLEMENT.md) describes the review archive's paths, including screenshots, original [seal](sealed.json) and [result](finished.json). The player, original saves, raw logs and review ZIP are local artifacts and were excluded from Git.
