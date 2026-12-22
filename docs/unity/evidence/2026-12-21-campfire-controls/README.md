# Campfire controls and equipped Lay on Hands

Implementation [6196ea44](https://github.com/BordelonDevOps/DecenniumDescent/commit/6196ea44b8b1f769f389256227c2398584e9b95d) follows the accepted Pincer build on Engine. Scope is the TEST_ONLY Campfire demo and the owner's amendment to the Paladin source cards. No new production grant or random modifier is included.

## Owner decision and scope

On December 21 the owner rejected weapon stowing for Lay on Hands. [Unity Rules Engine Development Part 4](https://chatgpt.com/g/g-p-67f17555a8dc8191a2b5b81e6d8adc12-dungeon-crawler/c/6b208bf0-9720-83e9-8539-f15169e5a97b) recorded the amendment. The ReviewBible Paladin source draft, Markdown and public JSON now state how restorative contact works through held equipment. The generator recognizes “gauntlet” as a single word. The original book and the historical class and roster pins remain unchanged.

New games and restarts use the h1- profile, derived from Pincer with the amended source hashes. Healing and the supported Poisoned cure require no free hand. They retain touch range, eligibility, Action cost, separate healing pool and Mercy. A level 4 Paladin has a 20-point pool, spends 1–4 points on ordinary healing or 5 on the cure. The earlier w1- profile still checks for a free hand. Strict restore uses the saved profile. Wire schema 134 is unchanged.

## Playing the revised turn

During preparation select any party portrait. In combat the acting hero keeps the controls while you inspect another companion. Pick Heal, choose the effect or points where applicable, then click the target or portrait. The primary row shows class actions. More opens the full catalog. Stand and Rearm are contextual and retain their costs. The weapon choices distinguish coatings and group duplicates without spending an interaction. A single eligible Mercy recipient has one button and a separate Skip. Multiple recipients still require an explicit selection. Execute opening uses the existing admitted opening. The normal click guard and stance preferences remain. Overwatch still requires the Soldier's combat turn. No precombat reaction, flanking bonus, distraction, Hide rule, enemy stats or damage formula changed.

## Evidence

- [Native and source checks](NATIVE.json) include 30 focused cases, static package checks, source hashes for the exact 21 changed files and six isolated save checkpoints. The new case checks real fire injury, healing, range, payment, legacy denial, replay and a detached Poisoned control. No Poisoned condition was fabricated in a saved run.
- [Unity Play Mode](PLAY_MODE.txt) used the CampfireAmbush3D scene in 6000.3.28f1. A batch Editor dispatched UI Toolkit navigation submits and tested panel picks at 1600×900 and 1024×640. Separate fresh setups used seeds 210 and 14. The Paladin recovered from 36 to 40 with three pool points and one Mercy. The Soldier selected and canceled a legal Overwatch zone, then aimed Sniper Shot. The Thief committed an earned Backstab. Clicking the Paladin preserved the Cleric's controls and Healing Rite then healed him from 28 to 36. The test drives admitted commands between observations. This is not an unattended mouse playthrough.
- [Windows](WINDOWS.json) records the x64 development build and a [separate seed 14 run](combat.tsv) using its managed DLLs, with strict restore at revision 176, an equipped heal from 34 to 38, then round three and replay at revision 178. The player executable was not launched over the owner's session. The prior run, personal save slots and preferences were untouched.
- Earlier test runs caught a long versus int mistake in the probe, a check for combat-only Assessment in preparation and a Cleric check that stopped before the Paladin was wounded. The final probe verifies the combat phase, a wounded legal recipient and End Turn before exercising the interaction. A narrow caption wrap and a portrait decoration overlapping the name were corrected. The full regression suite, a second full fight to victory and manual Stand and Rearm clicks were outside this run.

## Reproduction

Run from engine on Windows with PowerShell 7 and the project Editor closed. Copy the files under probes to artifacts/simple and remove only the .txt suffix from PowerShell scripts. Use distinct output names. The Editor scripts temporarily install their own probes and remove matching files on exit.

1. Run tools/Test-Foundation.ps1 -CaseName campfire_equipped_touch -ResultsRoot artifacts/simple/native and pass the resulting compiled directory to artifacts/simple/focus.ps1 -CompiledRun <directory> -Name run01.
2. Run tools/Validate-Package.ps1 -ResultsRoot artifacts/simple/static.
3. Run artifacts/simple/unity.ps1 -Name hud06 then artifacts/simple/unity.ps1 -Name build01 -Build. Use separate processes. The compilation report includes the temporary builder. The Play Mode probe is absent from the player build.
4. Run artifacts/simple/packaged.ps1 -Player <built-directory> -CompiledRun <directory> -Name pack01 in a fresh pwsh. The driver reads the earlier Commander trace only for player inputs.

## Supplemental recovery check

After review, a separate scripted [Play Mode check](RECOVERY.txt) exercised the same implementation with no code changes. A first test expected Rearm when the Thief had spent his Action and his equipment interaction. A second tried to stand before resolving the stance. The final test discarded the proposed opening, selected a stance and kept an Action available. On the Thief's own turn, standing cost 15 feet. Dropping the shortsword spent an interaction. Rearm listed the coated sword and one expandable dagger group. Inspecting cost nothing. Selecting the sword spent the remaining Action and returned the chosen item to hand. This was voluntary prone and drop, not a new test of knockout or revival. The long equipment popover can still cover part of its redundant hint. The actionable choices were visible.

To reproduce, put the recovery probe under the name play.cs.txt beside a separate copy of unity.ps1 in artifacts/simple/recovery, then run that copy with -Name probe03.
