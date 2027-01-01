# Campfire Ambush | Build11 infiltration

This TEST_ONLY slice starts the party outside the firelight with the Thief selected. The owner requested immediate positioning without an Enter campsite prompt or an eight-hour preparation step. GPT checked the Thief rules and approved a separate starting loadout for the demo. The source sheet establishes rest-based preparation and a carried limit of three at level 4. It supplies no shorter field-crafting duration. The existing recipe effects, costs, attacks, life totals and scouted staging rules stay in force.

## What the player can do

- Click the ground straight away to position any party member. **Wait + Hide** on the Thief's action bar or header explicitly waits 1.8 game seconds for the Thief's first lawful start, then attempts Hide as a six-second Action. Escape during the first submission keeps the paid wait and drops the follow-up. Interrupting Hide keeps its paid cost. The command checks the current session, receipt, selection, phase and options before continuing. An attempted Hide is shown to the player without revealing which dwarf detected it.
- Open **Apply poison** and choose a coating when an eligible weapon and Bonus Action are available. At the first frame the optional picker offers **Wait · 1.8s** and **Keep doses**. Application takes six game seconds and uses one dose. A coating lasts 60 game seconds or two attempts including misses. Keep the doses until close to the target to avoid wasting that interval.
- Set a pincer or an Overwatch position before declaring the opening. The existing scouted profile allows positioning as a group. Direct sight, concealment and the outcome of an opening are distinct. The HUD gives no automatic Stealth, Backstab or surprise success.

## Rules, provenance and compatibility

The new profile descends from Bastion and has its own content fingerprint. A new simulation issues Bloodleech, Crippler and Venombite in that order in the Thief's three existing numbered glass vials. Each dose contributes its existing physical mass. The combination of revision zero, time zero, fixed actor, identifiers, vial and recipe, and empty crafting references denotes starting stock. The validator requires the complete ordered issue in that profile, checks the original allocations and rejects preparation attempts. The existing record fields and wire format suffice. The older profiles keep their own Watch and completed-rest validation.

Fresh Unity startup submits the admitted BeginCampfireApproach once at time zero before publishing the first HUD. That native transition still owns observations and awareness. Load, resume, HUD re-enable and combat continuation do not run it again. Repeating an older profile keeps its prior rules. A new ambush uses the new version. The [runtime inventory](runtime.json) identifies the 13 compiled C# edits and the new profile metadata. Tests are included in the [complete patch inventory](source.json).

## Unity opening

[Initial unmodified test](arrival/pilot10/play.txt) reproduced a timeout during the Hide animation in an unfocused batch Editor. Absolute paths in its trace have been shortened. Both early probes used the Build10 candidate. The [second probe](arrival/pilot10b/play.txt) observed an armed, unpaused action with no focus and zero elapsed animation after 1.55 seconds. The [test overlay](arrival/installFocus10.py) models focused playback only after testing that background hold. The overlay is separate from the player. All 29 assertions then passed, including actual UI Toolkit pointer actions, both Hide buttons, Auto handoff, cancellation, three coating choices, strict reload and expiry. [Checkpoints](arrival/pilot10b/scenario.tsv) show identical state after both Hide paths. The nine-step route reached the chosen ground during staging. The trace recorded `exposed=False`, so that route by itself supplies no exposure evidence.

## Movement

The rendered body takes a short, speed-limited backward or side step along the already paid edge while the hips turn. The turn eases back to the usual rate as the destination comes forward. The boots use measured displacement in local coordinates and shorten the sideways reach. During a sharp turn the footfall cycle also includes the arc of the stepping leg. The free foot opens into the turn, and landing recovery uses the displayed ankle targets. The existing path, cell boundaries, reaction stops, motion ownership and continued-stride logic remain in effect. These adjustments affect presentation across character rigs, including older saves.

### Measured starts and foot placement

[Unity route comparison](movement/comparison-k2.json) covers one trial on each version using the same seed, start cells and destinations. J1 was Build09. K1 was the first infiltration build. K2 was the final revised gait. The staging driver changed to start from the new inventory, clock and approach. The three trials each passed 30 checks. No rendered translation occurred before a committed step. Every ordinary corner was reached in order and no new stationary gaps were observed. The Paladin stopped at (6, 9) for the mandatory reaction. The K1 and K2 checkpoints, including the opening, agree byte for byte across ten files. Photos of the turn were taken after the timed route.

| Measurement | J1 | K1 | K2 |
| --- | ---: | ---: | ---: |
| Median foot start, six staging routes, ms | 99.87 | 102.68 | 116.75 |
| Median translation, six staging routes, ms | 204.09 | 216.69 | 213.93 |
| Median first HUD cell, six staging routes, ms | 226.50 | 251.57 | 242.73 |
| First tactical translation, ms | 147.11 | 132.80 | 111.96 |
| Thief reversal to first translation, ms | 370.70 | 231.56 | 217.14 |
| Reversal to within 5 degrees of destination, ms | 564.89 | 547.27 | 535.63 |
| Near-ground ankle travel through alignment, world units | 0.348 | 0.490 | 0.257 |
| Peak lower ankle travel per moving frame, world units | 0.03335 | 0.07721 | 0.02590 |
| Total lower ankle travel on moving frames, world units | 0.11563 | 0.36499 | 0.13758 |
| Fast lower ankle motion, moving frames, ms | 44.38 | 141.73 | 73.83 |

[Translation measurements](movement/routes.json) use displacement above 0.01 world units. The [pivot analysis](movement/reverse.json) begins at the first observed yaw change above 0.5 degrees, including planted turns, and uses the smaller travel of ankles within 0.003 world units of minimum height at both ends of a frame interval. The last three rows use the [moving-frame method](movement/movement-k2.json), which requires displacement and accepts a foot within 0.01 world units of initial ankle height. Fast means over one world unit per second. A cell spans 2.15 world units. These are pose proxies, not sole contact or a subjective smoothness score.

The first pass shortened the stationary portion but dragged the supporting boot too far. K2 improved the reversal start and reduced peak moving-frame ankle displacement below Build09. Over the full moving portion, cumulative lower ankle travel and fast motion still exceed J1. Ordinary staging medians also increased. Neither a universal motion improvement nor a complete fix for frame hitches is established. A low-priority CPU regression suite overlapped part of the movement tests. Absolute times vary with host load.

## Independent tests

[Final validation](validation.json) records 19 package checks on 1,893 paths and the final native run with 888 source hashes. Five new tests cover profiles, record integrity, coating, stealth and declaration. The earlier run used for 67 legacy checks differs from the final shared inventory only in two test files, with the declaration check added later. The runtime inputs match. In the new profile the Thief's first Hide succeeded on seed 1 and failed on seed 9 under the normal observer checks. On seed 53 a failed attempt and a legal approach led to a declaration which restored sight to dwarf 03 before resolving initiative. All six were surprised. The player had an outstanding order choice. No attack was given for free.


## Final opening and combat

The [Unity inventory](unity-runs-k2.json) records isolated Unity 6000.3.28f1 D3D11 Play Mode runs. The [final pointer and attack test](arrival/k2focus/play.txt) passed 37 checks with the same focus overlay after verifying the hold. Its [checkpoints](arrival/k2focus/scenario.tsv) start at revision 1, zero time, immediately awaiting the player. Both Hide controls converge. Each coating choice leaves two carried doses at 7.8 seconds when chosen first. The full pincer exposed the Thief on declaration, and six dwarves were surprised in that opening.

The [seed 1 full run](combat/k2fight/play.txt) had **one failed assertion and a nonzero exit**. Its driver required a Backstab hit as well as a Bloodleech attempt. A prepared attack can miss. The original [report](combat/k2fight/summary.json) retains complete=false, the assertion, exit exception and raw hashes. The trace shortens the local path in the exception. The timed route and combat trial used the unmodified runtime with a separate driver, without the focus overlay. No dice, HP, seeds, or expected game outcomes were changed to make the check pass.

- Seed 1, revision 124. The prepared attack on dwarf 03 rolled 3 and 2, kept 3, and reached 11 against AC 13. One Bloodleech attempt was spent. The target stayed at 68 HP. The follow-up checked both retained battles and reproduced the K2 weapon, target and RNG on a fresh session.
- Seed 14, revision 127. With the same [formation](combat/k2fight/formation.tsv) the Soldier acted first. After Covering Fire and the Thief's stance selection, Backstab rolled 1 and 15, kept 15 and reached 23 against AC 13. The shortsword rolled 3, Sneak Attack rolled 3 and 6, and the fixed bonus was 6. The attack dealt 18 piercing, lowering dwarf 03 to 50 HP. The dwarf rolled 13 + 1 against DC 14 and saved against Bloodleech. The Unity test strictly replayed that opening. Only seed 1 was taken through the entire fight.
- [Independent native results](native/result.json) reproduce both strikes, including restore just before submitting and strict replay afterward. With the compiled assemblies, run `pwsh -NoProfile -File native/backstab.ps1 -CompiledRun <compiled-run> -Formation combat/k2fight/formation.tsv -Out <empty-folder>`.

Seed 1 finished in 343.90 seconds with a round 16 victory. The Paladin fell at revision 442 and the Cleric's Trauma Response brought him to 1 HP at revision 453. Final HP was 16/25/40/35 and all six dwarves were dead. FullReplay restored the terminal state. An independent fresh run reproduced the opening and terminal save byte for byte from the player commands and new enemy decisions. SHA-256 was `2560e5763f6af994246e77d792bad7a6c22fa253f01bf9d3d9646ce759c34896`.

[Combat comparison](combat/comparison.json) found the same round, actor, action kind, pending flag, RNG, party cells and HP in all 508 combat rows. The earlier profile used 124 staging revisions and K2 used 122. The 35 differing target strings refer to Overwatch, Mercy or attacks. The cross-version saves and IDs differ.

| Single seed 1 trial | Build09 | Build11 |
| --- | ---: | ---: |
| Three Thief reversals, notification to translation, ms | 301 / 291 / 301 | 28 / 26 / 32 |
| 32 tactical steps, request to translation median / p95, ms | 284 / 579 | 280 / 456 |
| 32 tactical steps, request to first foot motion median, ms | 264 | 280 |
| 211 enemy commands, total median / p95 / worst, ms | 169 / 339 / 539 | 165 / 291 / 586 |
| Last 203 commands, UI median / p95, ms | 6.7 / 11.8 | 7.2 / 12.3 |
| Publication frames over 50 ms | 18 | 10 |
| Other frames over 50 ms | 49 | 8 |

Long waits persist before some commands commit. The worst request to translation took 695 ms. The enemy tail and UI figures vary and do not establish a general speedup. Recalculate the tables from the retained traces with Python 3 using [recalculate.py](movement/recalculate.py), [pivot.py](movement/pivot.py) and [compare.py](combat/compare.py). Full logs, frames, images, binaries and binary saves remain outside Git.

## Windows player

[Build11](windows/windows.json) compiled 671 source inputs with zero warnings or errors. Both [fresh](windows/smoke-1.json) [starts](windows/smoke.json) reached the Thief with three doses and no restore marker. [Packaged DLL checks](windows/infiltration.json) covered six checkpoints for each of seeds 1, 2, 3, 4, 9, 14, 19 and 816. [Build comparison](K1-K2-comparison.json) covers the two infiltration builds, 31 historical strict loads with 8,343 receipts and 5,099 inspected rows, four older HUD saves including three Watches, and nine disclosure checks. Only the motion C# and presentation assembly changed between these player builds. The full combat timing data comes from the Editor. These results carry no production or canon promotion.
