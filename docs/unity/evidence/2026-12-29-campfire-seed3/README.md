# Campfire seed 3 | Auto Party and camera

The TEST_ONLY Unity player uses implementation `ab3e749f5eeb9dbf8ee574830cebe0332355d4fe` over `56e54a7bf3eef50cd0599acc783f31b5b6b2bd08`. This increment changes the Unity presentation and initial test seed selector only. Combat rules, rankings, the random generator and save format are unchanged.

## Why the scripted party lost

[The paired analysis](seed3.json) compares the [earlier run](../2026-12-28-campfire-party-readiness/traces/candidate-3.tsv) with the [accepted opening run](../2026-12-29-campfire-opening/traces/seed3.tsv). Both start from identical genesis and deployed saves. Their first different command is the Soldier's action at revision 128. Suppression Fire removed one HP each from dwarves 1, 3 and 4. Covering Fire hit dwarf 3 for 14 at a displayed 60% with pincer. The two actions consume random draws differently, so later outcomes cannot be attributed solely to the Soldier's choice.

| Recorded measure | Earlier run | Accepted opening |
| --- | ---: | ---: |
| Net enemy HP removed in round 1 | 26 | 54 |
| First enemy down | Round 3 | Round 2 |
| Round 2 enemy attacks that removed HP | 1 of 5 | 3 of 5 |
| Round 2 party HP removed by those attacks | 4 | 27 |
| Cleric RP left after round 4 | 4 | 0 |
| Result | Victory in 15 | Defeat in 19 |

Dwarf 3 finished the first turn before the Soldier or Thief acted, closing the planned Backstab window. The Thief used Feint and landed a 22-point melee hit with Sneak Attack. The Paladin spent both Merciful Smites by round 2. A natural 20 at revision 234 dealt 18 against 16 remaining HP in round 3. Divine Invocation restored 6 HP. Healing Rite, Invocation, Shield and another Rite cost 2 + 3 + 2 + 2 RP through revision 278. Shield had to be chosen before the roll. The eventual miss alone cannot establish a bad decision. The Paladin fell again in round 5 and the Cleric in round 7. The opening dealt more damage, but the party lost its line and its healing reserves.

## Controls and repeatability

Launch the built player with `-campfireSeed 3` for a fresh encounter. The initial selector accepts 1, 2, 3, 4, 9, 14, 19 and 816. Omission keeps the usual launch behavior. Malformed, unsupported and duplicate selections fail explicitly. Saved encounters retain their identity.

Auto Party stays available during command resolution. Off stops future automated party choices. A command already submitted still resolves once. Queued indicates a pending request to switch on after resolution and checks. Press again or use Escape to cancel. The battle camera keeps a wider group view during automation. Manual control and explicit camera input remain available. Poison status, responses, staging progress and the switch use the compact HUD.

## Evidence

- [Source](source.json) records the reviewed patch and seven exact Git blob hashes. [Static validation](package.json) and [Unity compilation](UNITY_COMPILATION.json) cover the package and six changed C# sources. [Player build](BUILD_RESULT.json) and [packaged hashes](packaged.json) identify the Windows Development build.
- The [Backstab case](backstab.json) and [11 more focused C# cases](cases.json) passed, as did [nine disclosure checks](DISCLOSURE.txt). No new global regression or eight-seed qualification was attempted.
- [Sight06](Sight06.txt) ran fresh through defeat at revision 670 in Unity Editor Play Mode, D3D11. The complete command trace and three canonical saves matched Sight01 byte for byte. See [hashes](reproduction.json), [verification](verification.json), [104 HUD control checks and 17 reticle probes](checks.json), and [driver](SightPick.cs.txt). Some target overlap tests use synthetic marker placement with actual eligibility.
- [Sight07](Sight07.txt) used a separate isolated Editor and [driver](SightAuto.cs.txt). It exercised stop during submission, queued enable and cancellation, Escape, attacks, movement, manual takeover and held reactions. The [82 consecutive unique commits](auto.json) match Sight01 through revision 208. This is a bounded control test. [Camera measurements](camera.json) covered 837 frames at 1280 × 720 and 3,126 at 1600 × 900. No sampled active foot position fell outside the viewport. The wide sample held the same center and orthographic size through attacks and movement. This measure does not establish that every label or figure stays unobstructed.
- Both isolated Editor logs included a pre-existing SearchDatabase startup exception. The separate Windows build reported zero errors and warnings. Raw local working copies, saves, screenshots and player binaries remain outside Git. The comparison script requires the local sealed Corrected and Sight01 runs under engine/artifacts/roles/FreshCombat. Run it from engine with Python 3 to regenerate seed3.json. Both original text traces are linked above.
- [Live play](LIVE.md) records separate Windows decisions. [Review](REVIEW.md) records the GPT disposition and limits.
