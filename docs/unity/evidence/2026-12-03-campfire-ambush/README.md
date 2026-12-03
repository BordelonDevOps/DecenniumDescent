# Campfire Ambush — first Unity prototype

Owner authorization (2026-12-03): “Now confer with GPT and start the Campfire Ambush Unity proof of concept: four controllable characters against six enemies around a campfire.”

Baseline: Engine ac0f4d867fd1b22abf6c57676a7ae9dcc8ad7eac; accepted INT-05 runtime e04e161eaf47f543294329ddd89cc134f33ff895. INT-05 qualification stays accepted. This bounded authorization supersedes the previous Unity deferral without promoting TEST_ONLY content or closing the broader engine backlog.

GPT conference: existing Unity Rules Engine Development Part3, request e992e240-a32a-454f-8f2c-0f37c7313b2e, response ba10aa20-7c3d-520c-b715-df3a48eee681. Codex concurs with the following scope:

- First milestone: one complete solo four-versus-six fight in an observed Windows Development Build.
- Ten genuine simulation actors, four selected/controlled by the player, six controlled by a deterministic command producer with separate authority.
- Source-qualified movement, attacks, stances, responses, turn progression, life outcomes, readable UI and save/restore including a pending decision.
- Keep the existing 2D direction. A numerical melee-only bootstrap is permitted; it does not establish full class or bestiary coverage.
- First launchable movement/action build is an intermediate increment, not acceptance of the complete fight milestone.
- After the solo fight, perform host/guest network smoke testing before polish. Co-op 2+2 ownership, scouting/reporting, companion AI assistance and fuller ambush behavior remain later POC work.
- Campfire and seated appearance do not grant surprise, Prone, darkness penalties, damage or free attacks.

## Bootstrap choices

Use the existing five-by-five TEST_ONLY floor, numerical character/life profile, ordinary held Standard Club, thirty-foot walking fact and shared calendar. Ten identities are bound before Simulation construction; seven are additional unique IDs and the three existing identities remain unique actors in the new profile. A fixed resolved fixture order is authored input, not a claim of implemented initiative rolls. The fire at (3,3) is decorative and creates no new collision or damage rule. Schema29 stores the existing 21 TacticalAllyRecords without granting Soldier features. New content fingerprint prevents old-profile saves from becoming camp saves. No existing save is appended or migrated.

## Current status

The first movement/action increment is implemented and observed in a standalone Windows Development Build. Build `build_56f8ee227718` succeeded in 85,049ms with zero errors/warnings (178,751,559 reported bytes), using Unity6000.3.28f1 and Direct3D11 for the observed launch. The greybox has ten genuine actors, four selectable party members, six deterministic command-controlled enemies, native stance/move/club/response/turn choices, and Save/Load/Restart controls. The observed executable completed stance, movement, attack (a native miss), turn advancement, save and restoration. Aster's saved turn and position were restored after advancing to Bryn. The saved attack was independently decoded and accepted by the plain C# session at revision4 with ten actors and one actual attack record.

Five focused cases PASS on the reviewed compiler source: three campfire cases and two legacy checks. These cover ten-actor participation across75 committed commands; pending-OA save/restore and deterministic continuation; restoration, option identity and continued execution at the75-command endpoint; invalid state/principal rejection; controller separation; and both technical assessment failure statuses stopping the enemy strategy without resolution or mutation. Static package validation also PASS. These are focused checks, not a full legacy regression or Unity Edit Mode suite. Unity import/compilation, Editor Play Mode and standalone execution were observed separately.

GPT source review `9da1a122-d5cb-5c01-a541-b532312c150a` supports retaining this intermediate bootstrap; see [verbatim review](GPT_SOURCE_REVIEW.md). Codex concurs. Its confirmed technical-status handling defect was corrected and regression-tested. GPT did not execute the build. The complete solo-fight milestone is **not accepted or complete**.

Independent read-only review (audit_management) confirmed the shared initialization route and schema29 compatibility; identified the fixed single-opponent exit predicate (corrected for this profile) and existing conservative tactical continuation limits. At ten actors, ordinary movement reserves up to99 potential attack records, so a long battle can refuse movement after30 retained attacks. This remains an open completion issue, not a reason to raise global caps silently.

## Open acceptance work

1. Complete observed standalone combat coverage for all four actors, deterministic enemy turns, attack and required response flows. Basic movement/action/UI/save-load smoke is complete; headless ten-actor participation does not replace full standalone fight observation.
3. Resolve the bounded history-capacity issue sufficiently for a complete fight, with focused evidence and review.
4. Demonstrate victory/defeat and pending-decision save/restore plus deterministic replay.
5. Obtain GPT review and retain concise source/build/test/runtime evidence before claiming milestone acceptance.

## Run and reproduce

Local executable: `engine/artifacts/campfire-ambush/build-reviewed/CampfireAmbush.exe`. Keep its adjacent data/runtime folders. Launch windowed at1280x720 with `-force-d3d11` on this machine. The local build is intentionally not committed to Git or LFS.

Unity scene: `engine/UnityLaboratory/Assets/DecenniumTestOnly/CampfireAmbush.unity`. Open the existing project with its pinned Editor. `Decennium/TEST_ONLY/Create or open Campfire Ambush` creates/opens the scene. The Standalone `DECENNIUM_TEST_ONLY` symbol and Development Build gate remain required. Select party members using the four buttons; select a stance on the active actor, scroll the legal command list for moves/targets, and End Turn. Selection does not grant a turn. Save/Load use the separate `DecenniumTestOnly/campfire-v1.ddsave` slot under Application.persistentDataPath; Restart leaves the disk save intact. The current UI still needs clearer target identity/enemy HP, reaction ownership and denial explanations for full-fight qualification.

Run `pwsh -NoProfile -File engine/tools/Test-Foundation.ps1 -CaseName <case>` for any campfire case named in the retained reports; run `Validate-Package.ps1` for the static check. `REVIEWED_TEST_REPORT.json` binds the compiled C# inventory. `ADDITIONAL_CASES.json` binds the four further cases to those exact DLLs. `BUILD_AND_RUNTIME.json` records the build and observed checks; `RETAINED_ARTIFACTS.json` binds local raw reports, logs, DLLs and executable files. Earlier attempts remain retained locally, including the initial compile error, busy-compiler build refusal, Editor crash, missing panel reference and subsequent layout correction. The older focused report is pre-final evidence, not the final candidate report.

Unity integration adds the local Foundation reference and pipeline1.0.1 tooling. The current pinned Editor/URP import and build serialized the existing render settings and Standalone batching; their exact deltas are retained. The SharedRestDebt metadata fix preserves its GUID and restores its required final newline. No Unity Editor version, rules authority or accepted INT-05 qualification was changed.
