# Ambush setup: source findings

Recorded 2026-12-10. Read-only investigation responding to the owner's request for pre-initiative ambush setup and a Thief sneaking into position. **Precombat setup is not implemented in the current playable scene.** GPT concurrence on the new operational bindings is pending. This document neither starts a native module nor claims acceptance, execution, or new test results.

The inspected checkout HEAD was `39c5d457604c96494e3d7969c554c3c0c8b3e7b1`; the Unity source session deliberately uses the accepted source128 factory. Unaccepted source129 work present in the checkout is not promoted by this investigation.

## Verified source authority

The following three working files were compared with Git objects at the roster's pinned source commit `46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4`. Each working Git blob exactly matched that commit. SHA-256 values below describe the inspected raw file bytes.

| Pinned path | Relevant lines | Raw SHA-256 |
|---|---|---|
| `DescentReviewChanges/ReviewBible/docs/mechanics/COMBAT_ACTION_PLAYTEST.md` | 29-39: awareness, initiative, ties, resources and surprise; 47: preserved duration markers; 172-180: Hide, Search, unseen attacks and disclosure | `f90d039142145fbd31c37992ebece70d7926dc4b6081e340f9a2fd9dc7237bc6` |
| `DescentReviewChanges/ReviewBible/docs/mechanics/classes/thief.md` | 238-246: Combat Opener; 254-262: Ambush Focus; 334-346: Vanish | `e5e6d7ee2f3daf7219365aad56f4c824fcfed8f35344d6f9f290df3f7b459d35` |
| `DescentReviewChanges/ReviewBible/data/public/class_playtests/thief.json` | 313-326: Combat Opener identifier and operative effect | `9c2896fbf19bd3f1138707db2545b19156341c0a6e9be6a15192b19582068400` |

These retained decision/packet files also exactly matched their Git blobs at the inspected checkout HEAD. The packet contains proposed completions as well as source material; its unresolved proposals are not treated as accepted rules.

| Retained path | Relevant lines | Raw SHA-256 |
|---|---|---|
| `docs/unity/evidence/2026-12-03-campfire-content-handoff/packet/Original_Plan/Decennium_Descent_Campfire_Ambush_POC_Plan.md` | 11: proposals are not canon; 22-23, 84-86: legal approach, entry and no free volley | `c515f6054c9ddf01d67c8fd8a6ed3fff11f90b0f6ae90ca3a6655028badd87de` |
| `docs/unity/evidence/2026-12-03-campfire-content-handoff/packet/Campfire_Build_Manifest.json` | 825-834: Prepared Ground and senses binding limits; 883-893: waystation premise, poses and initiative | `a5f58ef774330d83eacafcf5bc7399004182bf2303b134ef3e1d6f9273e0a1c6` |
| `docs/unity/OBSERVATION_RULE_DECISIONS.md` | 19-26: geometry, authored sight ranges, observer knowledge, Hide/Search and attack evidence | `cce424cf5783fd3669e741cd0a3e9351a9b55cf14a80d1c7c22eda2dc9685178` |

## What the sources establish

Determine awareness, then roll d20 + DEX modifier + legal bonuses. Player/player initiative ties require player choice; ties involving NPCs require Director adjudication. Surprise removes voluntary movement, Action and Bonus Action on the first regular turn and reactions until that turn ends. The turn and its periodic, recharge and duration processing still occur.

Hide requires an observer unable to see clearly or an express feature. One Stealth roll is compared against each eligible observer's passive Perception using the established task degrees. Hidden and location knowledge are observer-specific; unchanged failed attempts cannot be freely repeated. Attacks use pre-attack knowledge, then reveal location only to observers able to perceive their evidence. Geometry does not invent hearing, light, cover or special senses.

The selected Thief's Combat Opener supplies +5 initiative, **not a surprise round, extra Action or automatic advantage**. Vanish is selected and has a retained resource pool, but lacks an executable producer in the current source profile. Its operative source is a Bonus Action/short-rest-use Invisible effect with explicit attack/damage/save termination. Ambush Focus is not selected and must not be granted. The packet expressly states: “A coordinated opening is not four free attacks.” Sitting around the fire does not automatically make enemies prone, helpless or surprised.

## Current runtime and reusable seams

All implementation paths below are under `engine/com.decennium.foundation/`.

| Inspected seam | Current fact / reusable part |
|---|---|
| `Laboratory/Model/CampfireSourceSession.cs:21-33` | A fresh session immediately submits `BeginFixedEncounter`; it has no playable approach phase. |
| `Laboratory/Model/CampfireSourceScenario.cs:109-129,248` | The source command allowlist excludes Hide, Search and BeginWorldStep. Outside combat, ordinary discovery offers encounter entry. Existing bounded poison preparation is not general stealth exploration. |
| `Laboratory/Model/CampfireSourceRosterContent.cs:62-63,88,425-427` | Authored base initiative values are not actual encounter rolls. Thief Vanish/Combat Opener selections and Vanish/Shadow Blend pools are retained declarations, not proof of executable stealth features. |
| `Laboratory/Model/ObservationRules.cs`, `SharedObservationActions.cs`, `ObservationGeometry.cs` | Reusable observer knowledge, Hide/Search, sight/effect channels and movement disclosure; require actual Campfire actor and geometry bindings. |
| `Laboratory/Model/SharedWorldCommandQueries.cs:34-138` | Existing BeginWorldStep admission and timed traversal machinery; not currently admitted for these Campfire actors. |
| `Laboratory/Model/SharedExplorationHide.cs:54-79`; `SharedConnectedExplorationObservation.cs:11-37` | Paid timed Hide and connected observation exist, but are bound to older authored actors, anchors and profiles. Reusing their fixture identities would not implement the Campfire party. |
| `Laboratory/Model/SharedLaterEncounter.cs:136-150,203` | Actual initiative RNG/history and transition machinery exist, but roll only the definition's Hero and Defender. Ten-actor bonuses/ties need a source-bound adapter. |
| `Laboratory/Model/SharedSurpriseEntry.cs:14-24`; `Runtime/Core/SurpriseEntryRecords.cs` | Existing authored Warned/Surprised evidence and first-turn restrictions are reusable; they do not yet derive this roster's awareness from its approach. |

## Operational bindings still requiring agreement

1. Author the actual approach terrain, sight/concealment/light and each enemy's observation capabilities. Do not infer mechanics from art or import PC dwarf senses into the Deep Dwarf statblock.
2. Define the hostile-intent/opening-attack transition into initiative. A retained paid attack intent is a candidate design, not an accepted rule; no pre-initiative free volley is authorized.
3. Bind individual observation results to surprise, warnings and communication. Unsupported hearing or knowledge propagation must remain explicit.
4. Bind four-PC exploration movement/action scheduling, actual elapsed time, initiative bonuses/ties and saved transition choices. Preserve resources, partial movement and existing duration markers rather than resetting them at combat entry.
5. Decide whether this first approach supports ordinary legal Hide only or also the selected Vanish/Shadow Blend consumers. Establish Prepared Ground's fortified-lair applicability before using it; the current roster explicitly implies neither that benefit nor an initiative roll.

These are source/API decisions for the pending GPT discussion. The owner's intent to play an actual ambush is clear; this inventory does not substitute another documentation milestone for implementing that scene after the bindings are settled.
