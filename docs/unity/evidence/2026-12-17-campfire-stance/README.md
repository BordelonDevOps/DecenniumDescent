# Campfire Ambush · remembered stances and blocked actions

This Source134 TEST_ONLY Unity presentation update follows [Part 12](../2026-12-16-campfire-motion/README.md). [Implementation e0fcf1c59](https://github.com/BordelonDevOps/DecenniumDescent/commit/e0fcf1c59bef25c7f82681ae263aeb7e2c332e5e) · [review and scope](ACCEPTANCE.json) · [source bindings](SOURCE.json).

## Playing the change

Select a stance once for each companion. The HUD remembers each successful manual choice. On later manual turns, it submits that companion's matching new offer. Movement and action controls unlock when the command settles. The movement readout shows the **current** stance. Click **Next** to change the default, or **Ask next** to clear it until your next selection. Changing the preference costs nothing. The current turn keeps its stance.

- The Unity player stores individual choices in local PlayerPrefs. Stances themselves remain native records under [the combat playtest rules](../../../../DescentReviewChanges/ReviewBible/docs/mechanics/COMBAT_ACTION_PLAYTEST.md). Replay consumes recorded commands. Local preferences never enter encounter bytes.
- No preference is inferred from Auto Party, prior history or a save. A loaded encounter's current turn requires manual resolution of any pending stance. Busy workers, unresolved responses, the menu, inspection of a different companion and Auto Party have priority. The automatic attempt is limited to the actor's current turn and revision. A missing, stale or rejected choice leaves the manual path available.
- A blocked [Hide](BlockedHide1280.png) explains the pre-initiative restriction. A blocked [Divine Smite](BlockedSmite1280.png) no longer offers unrelated gear commands. Actual equipment actions remain under Gear. A second handling interaction says **Costs Action**, so the Cleric can see the cost before stowing a mace.
- An [empty magazine](Empty1280.png) still exposes the relevant preparation steps. After the Soldier reloads, the [spent Action](Loaded1280.png) explains why Sniper Shot must wait. There is no extra reload prompt for a full magazine. This increment keeps the five-bolt baseline. The owner-directed two-handed ten-shot loadout needs separate versioning and qualification.

## Checks

[Registered control and worker probe](HUD_STANCE.txt) · [first selection](Choice1280.png) · [future preference](Preference1280.png) · [compact layout](Preference1024.png) · [capture log](PLAYMODE.txt).

| Companion | Initial stance | First settlement in ms | Next turn | Remembered settlement in ms |
| --- | --- | ---: | --- | ---: |
| Thief | Guarded | 120.91 | Focused | 109.88 |
| Soldier | Aggressive | 208.25 | Aggressive | 102.99 |
| Paladin | Guarded | 90.44 | Guarded | 99.23 |
| Cleric | Focused | 286.07 | Focused | 190.94 |

Four stance clicks became zero in the second cycle. Each choice generated exactly one native receipt. Timings are one Editor sample per actor from dispatch through availability of world input, including native execution. The turns differ, so this comparison cannot establish a processing speedup.

The probe used fresh ordinary preparation, attempted Hide, took steps to detection, handled two Mercy choices, checked manual takeover, inspection, unavailable Mobile and stale command fallback, submitted actual shield removal and reload, and verified the blocked Hide, Smite and Sniper panels did not mutate saved bytes. It restored only bytes produced in the same isolated run. A worker rejection was not injected. The same pre-dispatch turn latch remains in place across rejection. PlayerPrefs reads and writes are disabled in Editor, timing and batch runs. Interactive persistence across process restarts has not been tested. At 1024×640 the Soldier's status row slightly overhangs the bar in [the compact view](Loaded1024.png). All action text is visible.

[Poison HUD](HUD_POISON.txt) · [party HUD](HUD_CHECK.txt) · [fresh poison paths](POISONS.json) · [fresh and replayed fight](AUTO.json). The two 530-command traces matched the retained victory. All 47 prior HUD assertions passed. [Static package](PACKAGE.json) · [focused foundation case](FOUNDATION.json) · [Unity sources](UNITY_COMPILATION.json) · [build runner](BatchRunner.cs.txt) · [Windows development build](BUILD_RESULT.json) · [player manifest](PLAYER_MANIFEST.json).

For an isolated rerun, use Unity 6000.3.28f1 with batch mode, D3D11, the laboratory project and `-executeMethod CampfireStanceProbe.Verify -quit`. This probe exercises real controls and worker publication in a transient document, without physical mouse input. The Windows build is separate from the owner's session. Detection, AI, attack costs, grants, initiative, game saves and native outcomes are unchanged.
