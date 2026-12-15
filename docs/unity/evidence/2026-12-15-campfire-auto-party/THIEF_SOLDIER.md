# Campfire level 4 · Thief and Soldier

**Scope**  Engine `1ba3b2f33`, TEST_ONLY source134. Both are already level 4. Each has 11 class grants (4 + 2 + 2 + 1 selections and 2 automatic grants). The open work is executing the selected abilities. Granting every alternative card would change both builds.

**Sources**  File names below use `engine/com.decennium.foundation/Laboratory/Model/` for C#, `DescentReviewChanges/ReviewBible/docs/mechanics/` for rules and `docs/unity/evidence/` for evidence. R = `CampfireSourceRosterContent.cs`. T = `classes/thief.md`. S = `classes/soldier.md` with the authorized Sniper Shot amendment (S 9 and `docs/unity/SOLDIER_SNIPER_SHOT_RULE_DECISIONS.md`). The books, operational playtest and later owner amendments have distinct authority. Use the operational card text and the fixed build. R 20–54 and `2026-12-10-campfire-playable/LEVEL4_CAPABILITY_AUDIT.md` 111–116 bind original sources at `46a4d527`, amended packet at `1cf42894`, accepted genesis at `3d340e79`. The companion JSON preserves card and spell pointers. The old audit describes source128. Check current policy in `CampfireSourceSession.cs` 29–39, `CampfireSourceScenario.cs` 120–143 and `CampfireActionPresentationCatalog.cs` 59–95.

## Thief · Shadow Goblin, Small, Underworld Escapee, Rake

R 85–90, 161–174, 306–339, 416–427. T 20–43. Level 4 raises DEX to 18 and CON to 16. 35 HP, 3 RP. Leather, held shortsword, two stowed daggers, thieves’ tools, poisoner's kit and vials. Proficiency alone supplies no additional weapon.

| Level | Selected and automatic features | Actual scope |
|---|---|---|
| 1 + 2 | Sneak Attack and upgrade | Automatic finesse melee hit once on own regular turn with no raw disadvantage. Needs advantage, an ally threatening the target within 5 ft, or the Thief's active Poisoned, Crippled or Bleed on that target. +2d6, 4d6 critical, ignores 1 flat DR. No separate backstab or rear-facing test. Ranged delivery unverified. T 20,84. `SourceMeleeClassRules.cs` 32–60, `TestOnlyClubAttackPolicy.cs` 470–479. |
| 1 | Poisoncraft and Apply Poison | Initial secured Watch, three real doses, Bonus Action melee coating. Bloodleech, Crippler, Venombite work. Mindburn known but excluded. No projectile coating. T 22–26, `SourceCampfirePoison.cs` 14–24,101, `2026-12-04-campfire-poison/FINAL_ACCEPTANCE.md` 5. |
| 1 | Feint | Missing. Bonus Action, Recharge 2, perceiving enemy within 10 ft. CHA or DEX + PB Deception vs passive Insight. Success grants advantage on next weapon attack against that target by turn end. T 210–212. |
| 1 + 2 | Disable Device, Lockpick Mastery, Trap Intuition | No admitted device, lock or trap interactions. T 100,148,194–196. |
| 3 | Combat Opener, Vanish | +5 initiative works. Vanish has one use recorded but no activation, invisibility or termination flow. Bonus Action, once per short rest, through next turn or earlier after attack, damage or forcing a save. T 246,340–342, `SourceCampfireApproachEntry.cs` 43–56. |
| 4 | Cunning Movement | Missing. Bonus Action, Recharge 2, half Speed without opportunity attacks. Can pass through hostile squares, cannot end there. T 178–180. |

**Spells**  Rank 0 Minor Illusion and Spare the Dying (level 1), rank 1 Disguise Self and Mirror Image (level 3), Silent Image (level 4). All five are declared. Campfire only offers CastKnownSpell through Paladin Blessing. Hidden Weave Refrain reduction needs an eligible spell path. R 324–328, T 30–36, `CampfireActionPresentationCatalog.cs` 91.

**Stealth**  Ordinary Hide requires a free Action at own Start, stationary and out of clear sight. Six seconds, one Dexterity (Stealth) check against observers' individual passive Perception. Secured preparation can consume the action with no eligible observers. Direct sight defeats Hidden. Combat rejects ordinary Hide and Search. `SourceCampfireApproachActivities.cs` 17–19,47–54, `SourceCampfireApproachObservation.cs` 64–85, `SharedObservationActions.cs` 270–302, `ObservationRules.cs` 129–154, `SourceCampfireApproachPhase.cs` 21–30.

**Ancestry**  Stealth proficiency works. Superior Darkvision 120 ft recorded. Missing Bonus Action Nimble Escape (Hide or Disengage), Shadow Stealth dim/dark Bonus Action Hide, Fury of the Small (+4 to one eligible packet against a larger creature), Shadow Blend activation and endings. Fury and Blend each have one recorded use. Criminal Network has no scene interaction. The map explicitly sets normal light and no partial cover. `ANCESTRY_BACKGROUND_SOURCE_BINDINGS.md` 432–434,473–475,995, `ANCESTRY_BACKGROUND_PLAYTEST.md` 85,91, `Runtime/Core/CampfireApproachProfile.cs` 27.

## Soldier · Mountain Dwarf, Medium, Aethel City Guard Veteran, Commander

R 79–84, 143–146, 277–305,416. S 24–32,44–48. Level 4 raises DEX to 16 and WIS to 13. 40 HP. No ordinary spellcasting or RP. Chain mail, strapped shield, dagger, repeating heavy crossbow with 0/5 loaded and 30 standard bolts in reserve.

| Level | Selected and automatic features | Actual scope |
|---|---|---|
| 1 | Sniper Shot, Overwatch | Sniper Shot uses Action + Bonus Action + one loaded bolt. Overwatch uses its own reaction shot and rider after designation. Movement triggers supported. Attack-from-zone and reveal remain incomplete. S 24,89–108. `SourceCampfireOverwatch.cs` 58–90. |
| 1 | Covering Fire, Warning Shot | Real shots with different on-hit effects, one Action and bolt each, independent Recharge 2. S 198–200,230–232. |
| 1 | Shield Trained, Tactical Awareness | Shield handling and stationary 1 flat DR supported. Loading still requires a free hand. +2 initiative active. No separate +2 Perception consumer found. S 136,152. `SharedCharacterAdvancement.cs` 317–351, `SourceCampfireApproachEntry.cs` 43–56. |
| 2 | Tactical Reposition, Steady Aim | Bonus Action half-Speed movement without opportunity attacks, Recharge 2. Ignoring half-cover AC has no qualifying map case. S 184,246–248. |
| 3 | Tactical Assessment | Missing from source134. Prior source129 scope requires paid armor and cover read, chosen ally +1 next attack, Bonus Action, Recharge 3. S 376–378, `2026-12-10-campfire-assessment/MODULE_DEFINITION.md` 5–9. |
| 3 | Suppression Fire | Missing. Resolve S d6 (1d6 at 4) vs older level-based scaling before implementing. Also bind zone, saves, multiple targets and three ammunition without multiplying shot modifiers. S 408–410,960. `CLASS_PLAYTEST_RULES.md` 7, `2026-12-10-campfire-playable/LEVEL4_CAPABILITY_AUDIT.md` 59. |
| 4 | Command Step | After actual eligible Action, offer willing adjacent ally 5 ft movement, once per round. S 280–282, `CampfireSourceScenario.cs` 143. |

**Exclusions and ancestry**  Palisade Deployment starts at 5. Optional Overwatch upgrade and low cover card unselected. S 26,112–124,208–216,322–330. Dwarven poison save advantage is checked in `SourcePoisonApplications.cs` 27–38. Poison damage resistance needs separate evidence. Darkvision 60 ft, weapon, mason's tool and armor training, heavy armor speed rule recorded. No demonstrated scene use for Stonecunning, Mountain Born, Mountaineer or Watchman's Eye. R 84,293–301,416, `ANCESTRY_BACKGROUND_SOURCE_BINDINGS.md` 219–238,790. Prior Soldier mechanics evidence in `2026-12-10-campfire-playable/LEVEL4_CAPABILITY_AUDIT.md` 50–55 and the Overwatch, techniques and reposition acceptance records.

## Direct checks

In-memory checks on existing `engine/artifacts/latency7/core` DLLs with fresh `CampfireSourceSession`, seed 1, finish enabled. No Unity run. Each path started separately.

- Thief enters camp, waits 1.8 world seconds to own Start, hides and advances 6 seconds. At (4,2), 9 + 6 = 15 vs DC 11 established Hidden against all six. Before entering, Hide yielded NoEligibleObservers.
- Thief starts preparation at time zero, advances 28,800 seconds, waits 1.8 seconds. Three coating choices appeared. The first settled on the shortsword after 6 seconds and spent one Bonus Action. The blocked message immediately after the Watch misleadingly suggested a dose or weapon problem.
- Soldier waits 1.2 seconds, removes shield over 6 seconds, drops it over 1 second, waits 5 seconds to own Start, reloads over 6 seconds. Five bolts loaded. Both builds returned all 11 grants. These checks establish individual paths only.
