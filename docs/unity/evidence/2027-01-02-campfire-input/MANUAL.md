# Seed 1, live Windows player

I played all four characters by mouse from fresh infiltration to Victory with Auto Party off. No saved encounter, automation of party decisions, reload of game state or reroll. The development player ran windowed at 1280 by 720 on D3D11 with campfire timing enabled. The first launch was minimized before gameplay and is excluded. The next launch supplied the entire trace. The input tool timed out during round eight. On reconnection the same fight was still awaiting my attack after Feint. There was no restart. The interruption between decisions is not a measured Unity command stall.

The Cleric killed the last dwarf by mace in round 14. After Finish fight the Victory card showed round 15, seed 1. Paladin 6/40, Cleric 22/35, Soldier 40/40, Thief 1/35. The card and interactions here are observations. The accompanying instrumentation independently records one fresh opening, 526 successive commits from revision 1 through 527 and no logged exceptions. It does not record a video or prove the state of every control.

## Interaction checks

* I hid and staged the Thief, placed the Soldier and his Overwatch zone, moved the Cleric and Paladin and applied Bloodleech to the shortsword. The first Paladin portrait press during the Cleric's last step did not change actor. A fresh press worked. The early HUD sample at frame 2787 is busy on the same frame as revision 82. No delayed order appeared. I cannot verify the notice was readable on that press. A stance selection also needed a retry when the title bar looked inactive. The trace does not establish why.
* The opening Thief attack withheld private odds and missed. Vanish and a world order beneath the upper left information display worked. In round two the Thief hit for 18 and the dwarf subsequently lost 3 to bleeding. The Soldier switched aim between two dwarves at 65%, cancelled by right click and retained his action and ten bolts. A new aim and confirmation on dwarf 3 spent one bolt and dealt 16.
* A 5-foot Thief approach to dwarf 5 stopped at 25 feet remaining with 75% displayed including pincer. Cancel over the battlefield left the attack unspent and the dwarf at 68 HP. A separate click into the fire warned of 1d4. Cancelling retained 35 HP and the remaining movement. DEX Feint then changed the forecast to 93.75% before the confirmed hit for 14. In round six the Soldier showed 85% including pincer and hit for 17.
* Approaches around fire stopped without auto-spending the attack. With the target still under the pointer a second press confirmed. With a camera shift in rounds six and eleven I had to point back at the defender to get a fresh forecast. The transient arrival hint can still say to confirm while the actual targeting bar asks for a target. The forecast can overlap the health banner near the top edge. Neither observation granted a stale attack. The bottom resource bar still protects its area. A ground press on its edge did nothing and a press above it moved the Cleric.
* In round eleven the Thief took a 30-foot route around fire, paused for a reaction and finished at 1 HP with his action intact. The fresh 65% strike did 21 Sneak Attack damage. Cunning Movement let him withdraw. Dwarf 6 pursued and missed. The Soldier reloaded from 0/10 to 5/10 with 15 in reserve. His next turn's Sniper Shot at 75% crit for 17 against dwarf 4, removed 11 actual HP and left 4 loaded.
* Lay on Hands via portrait with sword and shield equipped restored 5 including Mercy. The Cleric used Trauma Response via portrait after dwarf 6 downed the Thief. In round thirteen he stood up, picked up his shortsword, hit for 9 and withdrew. The dwarf attacked the Cleric. The Paladin confirmed an 80% strike at the ring for 11. Divine Smite showed 64% with disadvantage within 5 feet and did 11. In round fourteen Feint failed, an 80% Thief attack missed, the dwarf missed the Paladin, Sniper Shot missed on 4 + 5 against AC 11, the Paladin did 7 and the Cleric took the last HP.

## Timing

Milliseconds as median / p95 / maximum. See manual-summary.json, the retained rows and validation/measure.py. Comparisons are descriptive. These were different manual fights with different actions and system load. Counts are commands, not turns.

| Sample | Build14 | Build15 |
| --- | --- | --- |
| Player total | 220.35 / 340.9 / 616.2 (342) | 202.1 / 328.1 / 734.8 (345) |
| Enemy total | 210.35 / 361.9 / 462.9 (174) | 173.3 / 298.3 / 430.6 (181) |
| Player UI | 7.7 / 15 / 121.3 | 6.7 / 19.5 / 94.2 |
| Enemy UI | 7.7 / 14.2 / 18.7 | 7.4 / 17.3 / 24.7 |
| Player dispatch to frame end | 17.1 / 31 / 69.9 | 15.9 / 30.1 / 86.2 |
| Enemy dispatch to frame end | 14.8 / 22.5 / 41.5 | 13.1 / 17.3 / 30.8 |
| Last 100, player total | 294.15 / 379.5 / 410.3 (70) | 263.7 / 338 / 394.9 (66) |
| Last 100, enemy total | 265.3 / 415.1 / 462.9 (30) | 223.6 / 379.3 / 400.3 (34) |
| Last 100, player UI | 9.9 / 16.3 / 21 | 11.9 / 23.3 / 29.3 |
| Last 100, enemy UI | 11.1 / 17.8 / 18.7 | 12.75 / 23.6 / 24.5 |

The first commit (1 to 2) took 734.8 ms including 537.4 ms command time. All others were under 500 ms. The live result supports reduced typical waits and leaves real hitches. Late UI time increased. Of 526 commits, 523 had a matched dispatch and end of frame. Three player commits had no dispatch match. Across 271 observed primary press frames there were 271 frame-end samples, 18.1 / 42.5 / 261.3 ms. The largest was frame 5777, also a synchronous 123 to 124 transition with 94.2 ms UI. Two press frames were marked busy. A frame-end sample does not imply the button accepted an order or that all physical clicks reached Unity.

In the separate late replay window from revision 518 the two ABBA sets matched ordered options, commands, RNG and save checks. Current-thread option allocation was about 13% lower overall and 20.7% lower for Soldier samples. The first set overlapped compilation. The second set ran after compilation with idle players minimized. In the second set Soldier option time was 20.51% lower while overall option time rose 32.13% and submission time rose 8.28%. The two candidate option totals were 370.5 and 193.4 ms. These small mixed samples do not demonstrate a general CPU speedup. No claim of zero lag, full keyboard coverage or production readiness.
