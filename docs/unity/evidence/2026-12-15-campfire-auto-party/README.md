# Campfire Ambush • Auto Party and the Thief’s approach

This TEST_ONLY source134 increment runs on top of Engine `b9a133856`. [Implementation 1d5bb3353](https://github.com/BordelonDevOps/DecenniumDescent/commit/1d5bb33536153069b644e7e5e0eb1a66eeb66a64) changes the laboratory command selector, presentation and checks. Core rules, enemy behavior, the roster, persistence and history limits are unchanged.

## Play from a fresh campsite

1. **Manual stealth** — Enter the campsite, select the Thief, choose **Wait for next action** if necessary, then **Hide**. Let the six-second action complete. Click the ground to move under cover. Crossing into sight can trigger initiative during a step. The HUD reports the attempt without revealing which observers saw it.
2. **Auto Party** — Alternatively, switch **Auto Party** on before entering. To prepare the Soldier, choose **Set down shield & load**. This leaves the shield behind and advances time, closing the initial poison preparation window. **Keep gear** skips equipment preparation. Auto Party starts off and operates independently of Auto enemies.
3. **Choose the approach** — Enter manually after preparation. Auto Party tries Hide once. You position companions, resolve ties and choose when to declare the ambush. A declared opening still needs a legal attack on the rolled turn. Resume Auto Party after taking over an opening.
4. **Take control** — Press Escape to stop future party decisions. An already submitted action can finish. Pending preparations can then be resumed or cancelled separately at their normal cost. Restarting, restoring, disabling the HUD or completing the fight clears automation. No automation preference is stored in the save.

The Thief’s Sneak Attack uses ordinary finesse attacks. A qualifying hit earns bonus damage through the existing rules. The floating label reads the committed damage features. Moving behind an opponent alone grants no bonus. [Earlier fresh Hide and movement check](../2026-12-15-campfire-character-motion/STEALTH.json) and [approach recording](../2026-12-15-campfire-character-motion/Thief-approach.mp4) predate this switch.

## Demonstrated outcome

On seed 1 all four companions survived. The last Deep Dwarf fell to the Thief in round 18 at revision 529. The actual end command at revision 530 produced Victory. The test chose shield preparation, campsite entry and one-cell eastward steps in repeating Thief, Cleric, Soldier, Paladin order until detection at revision 43. This route belongs to the test harness. The controller has no route script, seed or roll lookup. Different approaches may change the outcome.

| Level 4 companion | Recorded actions on this route |
|---|---|
| Shadow Goblin Thief, Rake | One Hide attempt, 18 melee actions and 9 provenance-confirmed Sneak Attacks including the last hit |
| Mountain Dwarf Soldier, Commander | Five bolts loaded in preparation, two subsequent reloads, 8 Covering Fire, 6 Warning Shot, 4 Overwatch declarations and one Overwatch response and rider |
| Mountain Dwarf Paladin, Mercy | 16 Mercy selections, 5 melee actions, two Merciful Smites costing 2 RP each, two healing allocations and 5 uses of Lay on Hands |
| Nomadic Human Cleric, Bishop | 10 melee actions, 3 Divine Smites, one Divine Invocation and 3 Healing Rites, including the Paladin from 0 to 12 HP at revision 272 |

The [Thief and Soldier audit](THIEF_SOLDIER.md) and [Paladin and Cleric audit](PALADIN_CLERIC.md) describe the underlying level 4 selections and unsupported mechanics. All four builds are level 4. Nineteen of the twenty recorded spell allocations still lack a normal Campfire cast. Sniper Shot was not exercised on this winning route. Feint, Vanish, Shadow Blend, Suppression Fire and the broader remaining class work are outside this increment.

## Verification and limits

- [HUD check](HUD_CHECK.txt) passed 20 assertions in a transient Unity Edit Mode HUD. It tested independent toggles, consent and skip, prevention of duplicate dispatch, busy takeover, resuming the same paid preparation, the actual Hide control and manual positioning. The real HUD worker reached Victory with the same final byte digest. The test drove callbacks directly and skipped wall-clock pacing. It did not enter Play Mode, open a Windows player or load any saved encounter.
- [Managed check](AUTO.json) reselected the commands independently twice using the built Windows Core, Persistence and LabModel DLLs. The probe compared the ordered receipt principal, ID, fingerprint, revision and post-command RNG at every step, then the entire in-memory canonical byte arrays. The [command trace](fresh.tsv) also matches the earlier Roslyn-compiled run. These are independent fresh runs. No historical replay or save migration ran here. The 568-command [Part 7 baseline](../2026-12-15-campfire-character-motion/EQUIVALENCE.json) remains separate.
- Each run included 436 detached comparisons with the same admitted offers and same observed facts. The chosen command object stayed identical for 62 unseen HP comparisons, 61 hidden position changes, 50 identity swaps between concealed positions and 263 RNG changes. This bounds the evidence to those samples and the selector. It does not audit every possible option producer or encounter.
- The first run’s 263 combat selector calls took 0.1453 ms median, 0.9991 ms p95 and 23.3856 ms maximum, including PowerShell invocation. These exclude option production, submission and rendering. Windows click-through, visual quality, frame times, load times and late-game responsiveness remain unqualified.
- An [earlier strategy](STALLED.json) stopped in round 26 at 254 turn starts with a surviving opponent. [Prior commands](STALLED.tsv) and [source hashes](STALLED_COMPILATION.json) are retained. The final strategy favors control when facing a group or protecting an injured ally. No cap was raised and no victory was synthesized. A different strategy or approach can still exhaust capacity. The player selector stayed within its guards on the successful route. Recovery from every stalled enemy turn remains unverified.
- [Source](SOURCE.json), [Roslyn](COMPILATION.json), [static package](PACKAGE.json), [Unity compilation](UNITY_COMPILATION.json), [Windows build](BUILD_RESULT.json) and [artifact hashes](PLAYER_MANIFEST.json) bind the result. All 551 shared C# hashes agree across both compilers. All 576 shared and HUD source hashes agree with the candidate. The Editor compilation inventory includes a transient Editor-only build wrapper. The extended Editor-only HUD probe was compiled and run afterwards against unchanged runtime sources. The Windows player is a local development artifact.

## Reproduction

From the repository root, use PowerShell 7 and the managed folder of the Windows development build. The following command creates fresh sessions and retains the trace and comparison summary.

```powershell
pwsh -NoProfile -File engine/UnityLaboratory/AgentScripts/Check-CampfireParty.ps1 -CompiledRun engine/artifacts/campfire-finish/player-20261215T214429420Z/CampfireAmbush_Data/Managed -OutputDirectory engine/artifacts/campfire-party/recheck -Replay
```

With the project closed, Unity 6000.3.28f1 can run the Editor-only probe using `-batchmode -nographics -quit -projectPath <absolute UnityLaboratory path> -executeMethod CampfirePartyHudProbe.Verify`. Its result goes to `engine/artifacts/campfire-party/HUD_CHECK.txt`. The focused probe is bound to the seed-1 route above.

The [review exchange](ACCEPTANCE.json) records the external review and its limits.
