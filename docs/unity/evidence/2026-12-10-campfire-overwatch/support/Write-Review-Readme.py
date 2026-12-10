import json, pathlib
root=pathlib.Path(__file__).resolve().parents[3]
evidence=root/'docs/unity/evidence/2026-12-10-campfire-overwatch'
s=json.loads((evidence/'QUALIFICATION_SUMMARY.json').read_text())
assert s['status']=='PASS_LOCAL_QUALIFICATION_GPT_REVIEW_PENDING'
route=s['completePaths'][0]
text=f"""# Campfire source126 movement Overwatch review

Local qualification is complete for this bounded TEST_ONLY increment. Actual GPT acceptance and Engine publication of this increment remain pending. The prerequisite poison acceptance remains published at31609f830063bcea1bb65451e97edeb481f8a8da.

The actual level4 Soldier/Commander can designate an exposed supported15ft zone, react once to completed entry/inside movement with the issued crossbow and finite Standard bolts, and elect Snare, registered Bleed or Push. Shared hands, current authority, Bonus Action, Reaction, calendar, RNG, conditions and saved history govern the transaction. No fixture target is relabeled as a game creature.

## Observed qualification

- {s['compilerInputs']} exact frozen C# inputs compiled into four assemblies; {s['focused']['passed']} distinct focused groups passed on the final build, including the direct connected case counted once.
- {s['compatibility']['passed']} distinct affected compatibility cases passed. Each report retains its actual build/source inventory and any difference from the final candidate; it is not relabeled as a different execution.
- {len(s['legacySavedBytes'])} distinct original accepted save paths decode/reencode byte-for-byte. This is a bounded codec compatibility check, not fresh replay of all historical gameplay.
- Five complete {route['commands']}-command modes produce identical {route['bytes']}-byte saves: fresh execution, restored genesis, restored pending response, exact retry per command and restore after every command. Pending rider continuation is included. Saved bytes and hashes are in QUALIFICATION_SUMMARY.json.
- Static package validation and34 compiled source-binding checks pass. Thirteen supplemental labels comprise three compiled overlaps and ten additional pinned references; they do not grant extra mechanics.

The focused routes use actual preparation, shield handling, loading, two different enemy subjects, paid hits/critical/miss/decline, expiry, current-authority retries, empty-magazine refusal, actual Wound cause and separate predeparture melee KO restoration. Real dagger OA demonstrates shared Reaction expenditure and simultaneous hand unavailability. A declined/invalidated occurrence is retained truthfully rather than erased.

Actual Push routes distinguish open/blocked destinations, successful/failed STR saves, passable allied side occupants and two impassable hostile sides. Real Bloodleech and Overwatch riders arbitrate at the same target Start. Actual paid Medicine selects only the Overwatch record. An expressly authorized nonally Lay on Hands continuation pays from the original finite pool and cures both eligible riders through distinct source hooks, with restoration and current-authority retry checks.

## Evidence boundaries

Staggered has no current source126 producer or closed-journal representation. Its unsupported identity is rejected; its defensive Push clause is static/source coverage, not an earned campaign witness. Deliberately detached dead-target and malformed-history controls remain negative controls. Extra positive/capped/immunity healing combinations are not inferred from the genuine one-point cure route.

Earlier candidates retain failures: automatic-engine versus legacy-card identity, prohibited RNG during assessment, healing whitelist reachability and incorrect test assumptions. Candidate2 also retains a disclosed one-file capture race and is excluded from final qualification credit. A later source-only corner correction handles genuine hostile occupancy without changing the historical shared provider. Independent static reviews acknowledge their earlier misses; their addenda bind exact corrected bytes. Diagnostic executions and source inspections are separate from the counted tests.

The retention archive contains original reports, source captures, assemblies and saves. Repository evidence commits text reports and exact source files; generated binaries/archives remain outside the committed source tree and are supplied in the review packet. QUALIFICATION_SUMMARY.json and support/TERMINAL_EVIDENCE.json connect every selected result to its observed execution. The standalone driver wrapper invokes the same native case and is not an extra test or Unity evidence.

## Remaining scope

Ally-attack and reveal trigger producers, Staggered forced-movement accounting and complete Overwatch remain open. The narrow prepayment ally-attack refusal only applies to a genuinely available potential shot; spent, forfeited, expired or otherwise unavailable intervals cannot protect allies.

This is the source calibration arena, not the authored camp approach, awareness or rolled initiative. Remaining fixed class/spell selections, source-aware encounter entry and settled Prepared Ground, objective/withdrawal/history bounds and complete native fight still precede models/camera/UI and an observed standalone Unity build. No whole-class, full-fight, production or whole-engine acceptance is claimed.

Review MODULE_DEFINITION.md, OPERATIONAL_DECISIONS.md, exact GPT source/API messages, QUALIFICATION_SUMMARY.json and the independent review/addendum files under support/. Preserve source125 acceptance; review this exact increment and its concrete limits without restarting accepted TAC10/INT05 qualification.
"""
(evidence/'README.md').write_text(text,encoding='utf-8')
print('Wrote review README from actual retained qualification summary.')
