# Campfire Pincer Â· Unity qualification

The candidate is limited to the TEST_ONLY Campfire encounter on Engine. The initial implementation is `4459bd1e0865d2996ed10be585647fabd7a8e2b3`. Review fixes are in `62198759ed395f9caec7158a2a9d29aee992622e`. The published starting point was `8e9f4a716fe9cdabf46a105f9778dbc337d29149`. The successor reuses the Commander wire format with a distinct `w1-` content tag and manifest binding. Fresh Unity sessions use it. Old profiles select their own behavior on restore. No production grants, AI difficulty adjustments, cover rules, ability changes, stat changes, saves or Auto Party changes are part of this increment.

## Playing the opening

This example uses seed 14 for repeatability. The ordinary demo keeps its default seed. Initiative, perception, saves and hits are rolled. Repeating these tactics in a different encounter can give a different result.

1. Use Hide during preparation. Approach the side watch with the Thief. Keep a finesse weapon ready, and apply Bloodleech if desired. Put the Paladin in front of the Cleric. Position the Soldier on the other approach.
2. Declare the Thiefâ€™s melee attack against dwarf 03. Here the Soldier acts first, with initiative 25 against 23. Shoot a different dwarf to preserve the Thiefâ€™s opportunity. To reproduce the winning input choose 02, the main watch.
3. Take the declared strike on the Thiefâ€™s first turn while 03 remains surprised. Changing position, disturbing 03 with another attack or spending the opening on another action can remove the advantage. Nobody stays invisible automatically. A miss consumes the opportunity.

## What happened

[Foreground Unity Play Mode](PLAY_MODE.txt) started from a fresh profile and used the sceneâ€™s command queue with a scripted operator. The automated demonstration chose 01 for the opening shot. The first 110 inputs come from the preparation portion of the [accepted Commander trace](../2026-12-17-campfire-commander/victory.tsv). They are rediscovered from current options. No previously played encounter is loaded. The operator declares an attack on 03, chooses stances, shoots 01 and uses the pending opening. Normal party suggestions and the enemy policy then drive decisions. The operator disables automatic scheduling to sequence the same admitted orders. These are scripted decisions, not a test of every pointer or keyboard gesture.

The Soldier rolled a natural 20 against AC 13, dealing 10 + 6 + 7 = 23. His next shot rolled 3 + 5 against AC 11 and missed. The Thief rolled 1 and 15, used 15 + 6 against AC 13, and dealt 3 shortsword + 3 and 6 Sneak Attack + 6 modifiers = 18. The [Commander control](commander-opening.tsv) missed on the first die. Pincer preserves earned advantage on the Thiefâ€™s own first turn. Damage still uses the same weapon and Sneak Attack rules.

| Defender | Soldier on east flank (12,2) | Soldier grouped west (5,6) |
|---|---|---|
| 01 Â· Watch leader | Hit Cleric | Hit Cleric |
| 02 Â· Main passage | Closed to (12,3) and attacked Soldier | Closed to (9,6) and attacked Cleric |
| 03 Â· Side passage | Hit Paladin | Hit Paladin |
| 04 Â· Provisions | Reinforced the breached side passage and attacked Thief | Reinforced the breached side passage and attacked Thief |
| 05 Â· Relief | Attacked Paladin | Attacked Paladin |
| 06 Â· Cargo | Guarded supplies at (10,9) | Guarded supplies at (10,9) |

The [grouped comparison](grouped.tsv) shares the seed, party, loadouts, initiative, other positions, declared attack and first shot. The Soldier takes a different route with a different number of clock steps. Positions are observed outcomes. No quota spreads the targets. The first reviewed version allowed 06 to chase across camp, visible in [the superseded run](superseded-play-mode.txt). The corrected policy allows keepers to hold or return to unthreatened stores, answer an immediate contact and reinforce a breach within melee distance of the paired post. The Cleric healed the Paladin 28 â†’ 34 and herself 30 â†’ 35. The Paladinâ€™s later Challenge was resisted on 14 + 1 against DC 12. Both successful and resisted control cases are also checked separately.

## Opposite outcomes on the same seed

| First Soldier target | Complete fight | Result |
|---|---|---|
| 01 Â· Leader | [Detailed actions](leader-first.tsv) | Defeat in round 23 at revision 620 |
| 02 Â· Main passage | [Detailed actions](passage-first.tsv) | Victory in round 22 at revision 620 |

Only the first shot target differs in the two scripted policies. Subsequent choices adapt to the new state. In the victory the Soldier finished 06 with Covering Fire. Both runs use native saves and full replay checks. The two-round live demonstration stopped at revision 181, before the outcome. The full runs use the simulation directly. This pair does not measure general balance or prove that one strategy always wins.

## Evidence boundaries

- [HEADLESS.json](HEADLESS.json) records shared-source compilation and the stores case. [FOCUSED.json](FOCUSED.json) records eleven cases on those DLLs, including that same case. [STATIC.json](STATIC.json) is the separate package check. The complete regression suite was outside this focused run.
- [Movement audit](DISPLACEMENT.md) identifies position changes and the prior attack required for Overwatch Push. [PUSH.json](PUSH.json) is a separate execution of the retained hazard Push case. The detached defender movement and hidden-contact controls are isolated policy tests. They are not played encounters.
- [Unity compilation](UNITY_COMPILATION.json) lists nine Editor assemblies and 625 sources including three disposable Editor probes. All recorded hashes were checked against the build inputs. The [Windows build result](BUILD_RESULT.json) retains the executable basename in place of its machine-specific path.
- [Unity group](unity-group.tsv) is the Edit Mode simulation comparison. [Headless group](grouped.tsv) matches it. The [HUD probe](UNITY_FEEDBACK.txt) used the actual journal and popup events for the Backstab and for a 7-damage attack with 2 temporary HP absorbed and 5 HP lost. It used the retained Protective fixture in a separate isolated test for a 24-damage critical with Interpose accepted and declined. No saved encounter was loaded into the interactive demo.
- [Windows verification](windows.json) compares the packaged managed assemblies with both Unity cases, the original Commander opening and both complete fights. Full comparison includes the ordered actions and byte-by-byte terminal save equality after strict restore. The binary saves stay local. They include canonical command principals, fingerprints, roll histories and RNG state.
- [Historical behavior comparison](BEHAVIOR_PARITY.json) retains the original strict comparison failure on changed DLL hashes. The independent comparison verifies current DLL hashes separately, ignores only elapsed timing and binary identity for gameplay comparison and checks four behavior reports, twelve checkpoint hashes, seven traces, two complete replays and eight shot branches.

## Reproduction notes

The [probes](probes) directory retains test source as text. From a clean checkout with the Unity Laboratory fixtures installed, copy those files to `engine/artifacts/pincer` and remove the final `.txt` from PowerShell filenames. Run scripts from `engine`. Use separate empty output names for each attempt. The tests use the accepted route at its tracked path. The retained historical comparison script names the local compiled run and must point to the equivalent rebuilt DLL directory.

Use `tools/Test-Foundation.ps1 -CaseName campfire_warden_stores` and run `focus.ps1 -CompiledRun <compiled-directory>`. Use `audit.ps1 -CompiledRun <compiled-directory> -Name repeat2 -Rounds 26` and `east.ps1` with the same arguments and `-Name east`. Copy `commander-opening.tsv` to `before.tsv`. Run `live.ps1 -Name live3 -TimeoutSeconds 740` for a dedicated visible Editor session, then `build.ps1 -Name player02` and `windows.ps1 -Player <built-directory>`. The foreground test and build each require a separate Editor session. Their disposable C# files are excluded from player execution. The build probe reads the historical Protective pending and Scouted capacity fixtures from the local lab artifacts.

The live launch used the same Unity arguments as the retained launcher. An external watcher waited for the Editor to exit before removing the temporary source and starting the isolated build. The Windows development player opened at 1600 × 900 with no save argument and logged successful 3D initialization. Runtime DLLs, user saves and the executable remain outside Git.

The raw Windows comparison refers to local run labels. `repeat2.tsv` is retained as `leader-first.tsv`, `east.tsv` as `passage-first.tsv`, `before.tsv` as `commander-opening.tsv` and the live `EXTRAS.txt` as `PLAY_MODE.txt`. The original comparator output is in [stock-comparator.txt](stock-comparator.txt). The supplemental comparator and current legacy JSON reports are retained under `probes` and `legacy`.

## Independent review and publication

[Unity Rules Engine Development Part 4](https://chatgpt.com/g/g-p-67f17555a8dc8191a2b5b81e6d8adc12-dungeon-crawler/c/6b208bf0-9720-83e9-8539-f15169e5a97b) reviewed the supplied local source and evidence in two passes.

The first pass accepted the Thief opening in principle and held publication. It identified pursuit beyond an unthreatened objective, requested a displacement audit and required proof of actual HP loss on mitigation and Interpose. The earlier live run at r188 has the obsolete manifest and the original 06 pursuit. That candidate’s separate headless leader-first victory at r517 does not qualify the corrected policy. The final rules produced a loss with the same tactic. The corrected run uses this fingerprint.

`TEST_ONLY.campfire-finish-v1-w1-e4f2852c62c2a1f352ee222b0c8eb5e1d13c39fb193d198465fe11adb14e8f28`

The second review closed W01, W02 and W03 for the corrected sequence and the subsequent evidence-only commit. GPT’s disposition was “ACCEPT — Approved for normal fast-forward publication to Engine.” Codex concurs for this bounded Campfire TEST_ONLY increment. GPT reviewed supplied artifacts and did not independently execute the local build. Neither the two runs nor the Windows managed-assembly checks constitute full physical gameplay qualification or a production readiness decision.

| Review attachment | SHA-256 |
|---|---|
| PincerReview.txt | `21bb45ae6457cfb18ab36348f108006306aca5f43b69240430cf9cb69ec7bda2` |
| PincerFinal.txt | `b496c35f369c8e76b87e934062c95ae4a9cf3e0dc2777358f14a3302c4363c33` |
