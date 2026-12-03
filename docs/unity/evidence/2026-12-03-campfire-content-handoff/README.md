# Campfire content handoff intake

Status: design packet imported and source bytes verified; no new runtime acceptance. The owner directed Codex to finish this review and then hold before implementation while the owner double-checks math and dynamics (2026-12-03).

The owner supplied `Decennium_Descent_Campfire_Codex_Handoff.zip` on 2026-12-03. The seven files under [packet](packet/README.md) are retained byte-for-byte. The corrected [character and enemy builds](packet/Decennium_Descent_Campfire_Character_and_Enemy_Builds.md) describe the intended encounter; the original plan inside that packet is historical where superseded. Neither the manifest nor its arithmetic checks are an engine import format or gameplay evidence.

## Owner decisions

- Four directly controllable characters: Paladin, Cleric, Soldier and Thief, all level 4.
- The owner explicitly confirmed **six CR 2 Deep Dwarves** during intake: “Use the six CR 2 Deep Dwarves.” This resolves the earlier level-2 wording without claiming CR equals character level.
- Established Decennium lore and mechanics govern gameplay. The tactical presentation should follow the requested Owlcat/recent-XCOM direction.
- The corrected packet proposes Mountain Dwarf Mercy Paladin, Nomadic Human Radiance Cleric/Bishop, Mountain Dwarf Soldier/Commander and Shadow Goblin Thief/Rake. Ancestries, background selections, equipment allocation, waystation, supply-recovery premise and local enemy roles remain labeled authored scenario choices.

The generic numerical-club scene at `f94a9b584ff2b29f9ef5f04acda1abbe2abf0167` is retained technical history, not the intended game. Its profile and supported saves must not be relabeled as these builds.

## Verification and review

[IMPORT_VERIFICATION.json](IMPORT_VERIFICATION.json) records the archive SHA256, six indexed member size/hash matches, and all 24 source size/Git-blob/SHA256 matches against pinned content commit `46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4`. The seven extracted files also remain byte-identical to the archive. These are integrity checks, not compilation, gameplay, Unity, save/replay, balance or performance tests.

An independent read-only agent review confirmed the roster/presentation alignment after the owner's CR2 decision and the three disclosed enemy procedure gaps. It independently verified all 24 source hashes. The bestiary 108/109 reviews do not grant general operational approval.

The separate [native support map](NATIVE_SUPPORT_MAP.md) identifies reusable procedures, fixed-profile restrictions, missing selected class procedures and the current fixed size/STR carrying calculation. The rulebook hash listed as an external attachment in the source index was not independently checked; the rulebook itself is not in this seven-file archive.

## Decisions to reconcile before affected implementation

1. **Heavy Blow:** source-bound activation, reach and action category.
2. **Prepared Ground:** eligible check, fortified occupied-lair predicate, first use and reset.
3. **Individual enemies:** senses, languages and actual equipment. Neither PC dwarf traits nor Club inventory/attack riders may be inferred.
4. **Overwatch conflict:** packet section 5 specifies `1d10+3`, but [the accepted Overwatch decision](../../OVERWATCH_RULE_DECISIONS.md) and [implementation gates](../../OVERWATCH_IMPLEMENTATION_GATES.md) retain `1d8+DEX` replacing ordinary crossbow damage for that action. `SharedOverwatchExecution.cs` currently rolls d8. Ordinary crossbow attacks remain d10. Reconcile explicitly with GPT; preserve accepted behavior and supported saves unless a separately recorded, versioned change is agreed.

The unchanged packet is evidence of what was received; it does not override accepted rule decisions by being imported. Corrections and consensus are recorded separately.

## Current implementation boundary

The first dependency is exact content/source identity, chronological character creation and advancement, real inventory/resource provenance, and a mapping to the available native procedures. Selected mechanics, awareness/initiative/surprise, presentation and full solo encounter qualification follow in the packet's documented order. The known ten-actor retained-history reservation limit must be resolved before claiming complete combat. Companion automation and co-op remain later work.

Requests were sent to the existing **Unity Rules Engine Development Part 3** chat (`6afc835f-7e18-83e9-abab-c586b2dcc107`) for the three enemy bindings, the Overwatch conflict and the first bounded increment's acceptance criteria. Actual GPT disposition and Codex agreement remain pending at intake. No new module acceptance, C# changes or Unity changes are implied.

## Review close and owner hold

The independent final document review passed: the intake records preserve source, authored-design, static-inspection and runtime-acceptance distinctions and do not resolve the pending procedures by assumption. No tests were run for this documentation-only intake.

GPT's visible interim response acknowledged the Overwatch conflict and said it would retain `1d8+3` if the cited accepted decision/runtime matched, leaving ordinary crossbow attacks at `1d10+3`. This was an interim acknowledgment, not a final new policy or implementation acceptance. The owner subsequently began a Soldier-bolt discussion in that same GPT chat. Codex did not interrupt that discussion to obtain a final disposition.

The owner's latest direction is: “hold off when you finish this before you implement things. I am double checking some math and dynamics”. Intake review is complete; **implementation is on hold**. Preserve the three enemy bindings, ammunition/dynamics review and Overwatch reconciliation as pending. No content/chronology implementation, combat changes or Unity changes should begin until the owner resumes.
