# P15-W02 — displacement during a declared Thief opening

**Finding.** Every displacement available in the current TEST_ONLY Pincer encounter either records a completed tactical move or requires an earlier attack against the same defender. Both remove the earned advantage. No rule, save format or AI change is required.

This is a source audit. Paths below are relative to `engine/com.decennium.foundation/`. The audit covers the interval after the opening declaration through the attempt to execute the same pending strike. It does not claim a scripted forced displacement during surprise.

## What the rule checks

`Laboratory/Model/SourceMeleeClassRules.cs` lines 46–69 and 73–95 bind the window to the Thief's first regular turn and the defender's unexpired surprise. Lines 53–54 check completed `TacticalMoves` for either participant after the declaration, regardless of the initiating command's actor. Lines 58–61 independently check attacks against the declared target, including all ranged attempts. A return to the original cell cannot erase these records. This affects only the special advantage. Ordinary legality and the player's choice to execute or discard remain separate in `Laboratory/Model/SourceCampfireApproachOpening.cs` lines 61–91.

## Position and command boundaries

- `Runtime/Core/WorldPositionResolver.cs` lines 12–29 resolve an actor from a traversal, an attached route pose or the integer actor coordinates. The audit followed each source, including direct coordinate writes.
- `Laboratory/Model/CampfireSourceScenario.cs` lines 134–161 list the admitted command families. `Laboratory/Model/SharedCommandAssessmentV1.cs` lines 740–741 reject other families. `CampfireSourceScenario.cs` lines 357–365 also check the authorized receipt history. Expedition travel, expedition pressure and mining are outside this command set. Their writes in `SharedExpeditionRouteTravel.cs` lines 542–557 and 642, `SharedExpeditionPressure.cs` line 450 and `SharedMining.cs` line 572 cannot relocate this cast. The Campfire starting anchors are assigned once at initialization in `SourceCampfireApproach.cs` lines 68–77.
- `Laboratory/Model/SourceCampfireApproachEntry.cs` lines 106–108 require zero world traversals at declaration. Lines 129–131 store the opening and start initiative on that command. `SourceCampfireApproachPhase.cs` lines 19–30 permit only tie resolution while initiative is pending and reject world steps, suspension, resumption and clock advance in combat. The world-step completion write in `TestOnlySharedWorldPolicy.cs` lines 686–695 is therefore unavailable in this window. No pre-declaration tactical move can finish after the declaration.

## Combat displacement producers

| Producer | Write and retained evidence | Consequence |
| --- | --- | --- |
| Tactical step, reposition, Command Step, Press | `Laboratory/Model/TacticalMovementPolicy.cs` lines 140, 170, 222, 341 and 425 call `BeginStep`. Lines 263–279 append the move with its actual mover and start revision. Lines 296–329 handle pending reactions, interruption, coordinate assignment at 315 and completion at 327. The shared defensive formation shift also uses this path at 250, although the Campfire command set does not expose it. | A completed move by either participant closes the advantage window, including a move started by another actor's ability. A pending or interrupted step alone does not count as displacement. |
| Soldier Overwatch Push | `Laboratory/Model/SharedOverwatchExecution.cs` lines 261–273 append the ranged attack and create a rider only on a hit against a surviving target. Lines 282–289 bind the rider to that target. Lines 333–355 write the coordinates directly on failed save and clear destination, then retain the resolution. | No tactical move record is needed. The earlier shot against the same defender already invalidated the advantage, even if the save succeeds, the destination is blocked or the defender later returns. A shot against a different dwarf cannot push the declared defender. |

### Why Push cannot bypass the check

1. `Laboratory/Model/SourceCampfireOverwatch.cs` lines 39–42 and 131–134 require a hostile enemy target, the owning Soldier and actual combat. `Runtime/Core/CampfireOverwatchProfile.cs` lines 17–25 bind the owner and creature roster. The Thief cannot be pushed by this producer. The opening starts combat, so a qualifying shot necessarily has a later revision than the declaration.
2. `Runtime/Core/CampfireOverwatchProfile.cs` lines 124–131 require the same attack ID, target ID, hit and Overwatch provenance for the rider. Lines 137–142 require a preceding hit and the Push save evidence. A rider cannot substitute another recipient.
3. `Laboratory/Model/SourceMeleeClassRules.cs` line 59 checks the post-declaration ranged attack by target ID without requiring damage, a failed save or any particular rider. The check survives save and replay through the existing retained attack history.

## Limits of the executable evidence

`Tests/EditMode/CampfirePincerCases.cs` lines 119–131 use detached out-and-back movement records to isolate the defender check. Lines 145–150 exercise an actual Thief move, and lines 163–177 contrast an unrelated shot, a targeted miss and a successful Suppression Fire save. `Laboratory/Model/SharedSurpriseEntry.cs` lines 80–86 restrict voluntary movement during the surprised first turn. The detached control is not a live Push. A separate existing Push path is exercised in `Tests/EditMode/CampfireHazardCases.cs` lines 129–148. This audit did not run tests or treat that earlier profile as a Pincer gameplay demonstration.
