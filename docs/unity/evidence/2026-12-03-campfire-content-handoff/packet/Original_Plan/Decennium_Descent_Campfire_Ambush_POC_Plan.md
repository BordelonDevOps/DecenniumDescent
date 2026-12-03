# Decennium Descent — Campfire Ambush PC Proof of Concept

Planning draft · December 2, 2026

## 1. Purpose and phase boundary

Build a rough, playable Windows PC prototype: four controllable party members approach six enemies gathered around a campfire, scout and position, initiate or suffer detection, fight, then inspect the outcome and save.

The goal is to test whether the existing simulation supports a clear, enjoyable party RPG with solo AI companions and optional co-op. This is a development prototype, not a release candidate, a complete campaign, or proof that every engine workstream is finished.

Owner-selected scope: four controllable characters, six enemies, campfire ambush. Other choices below are proposed implementation defaults, not additions to game canon.

Sequence: finish INT-05 qualification, actual acceptance and accepted push first. This planning request does not declare that acceptance complete. Record the revised development sequencing in the project plan before successor implementation: the complete 49-workstream backlog remains, but its completion is no longer the proposed prerequisite for this bounded Unity prototype. Preserve all accepted source rules, evidence and supported saves. No existing repository file was changed in preparing this plan.

## 2. Player experience

Target one compact 10–15-minute session, adjusted after playtesting rather than enforced by simulation time.

1. Start with four premade party members on an approach trail outside enemy observation.
2. Select characters through portraits or number keys; move an individual or order the party to follow.
3. Give one companion a scouting assignment to a reachable observation point. The companion travels using legal movement, observes through its own permitted view, and reports what it actually learned.
4. Place characters on the main approach or a side approach. Use available Hide and movement commands to attempt an unseen opening.
5. Start a legal attack, or allow the enemies to detect the party. Existing encounter, initiative and surprise rules determine the outcome.
6. Fight six enemies. Switch between manual and AI assistance for party members. A player selecting a different character does not change whose turn it is or grant an extra action.
7. Resolve victory or defeat, show a short result summary, and allow save/load or an explicit new attempt from the starting scenario.

An optional post-combat interaction can use an existing lawful item/container operation. It is not a prerequisite to proving the combat loop, and it must not invent an enemy loot-generation system.

## 3. Scene and roster

### One compact greybox location

- One approach trail, one side approach, a camp clearing, a campfire, simple tents/crates and boundary scenery.
- All six enemies begin around the fire; no extra sentries, reinforcements, patrol network or second encounter in this prototype.
- Rocks or tent walls provide source-bound movement and sight/effect obstruction. A cover bonus exists only where supported by the selected combat rules.
- Flat navigable ground initially. Decorative height must not imply unsupported climbing, falling or elevated attack bonuses.
- Campfire particles, sound and warm light communicate the scene. They do not automatically create fire damage, smoke, vision penalties or a simulation of darkness.
- Visual appearance and authoritative geometry must agree: a visible solid obstacle cannot be a freely traversable engine cell.

### Four distinct party members

Proposed functional roles: two close-combat characters, one ranged character and one Cleric/support character. Bind each to already accepted character origins, equipment, actions and abilities where available. A role label does not grant a new class, power or level.

All four have distinct identities, life records, inventory custody, turns and control assignments. Do not duplicate an existing Hero/Companion snapshot with conflicting IDs. Shared party pools must follow their actual source rules; character-specific resources remain character-specific.

### Six distinct enemies

Use existing source-qualified humanoid combat profiles suitable for a camp. Proposed mix: four close-combat and two ranged opponents, only if those profiles and loadouts already have accepted bindings. Otherwise use the closest supported six-enemy roster and document the difference. No new creature statistics, spells or boss mechanics are required merely to populate the camp.

The number advantage is a playtest question, not a guarantee of difficulty. Tune authorized encounter composition, layout and starting resources; do not secretly change attack rolls, HP, damage or AI knowledge to force a win.

## 4. Control, companion tasks and AI

### Solo

The local player has party command authority over all four characters. Camera selection and control ownership are separate. Selecting a portrait changes focus; it does not automatically cancel another companion's assignment.

Allow manual control of all four turns. Offer simple per-companion AI assistance. Explicit manual takeover interrupts the AI command producer at a safe command boundary, without resetting an action, erasing paid work or executing two commands at once.

### One delegated task: scout and report

Implement a small explicit workflow: Assigned → Traveling → Observing → Reported, with Interrupted/Blocked outcomes. This is proposed new companion behavior, not a claim that general delegation already exists.

- The player chooses a point from an authorized reachable map domain.
- The companion follows legal steps toward it, then uses existing perception/search operations as required by the underlying rule.
- The report includes only observations the companion is permitted to share. Six enemies may be reported only after all six are genuinely observed.
- Reports use short templates such as “Reached the overlook,” “Enemy spotted,” or “Route blocked.” No generative dialogue service is required.
- Reports distinguish current sight from a last-known observation. Do not fabricate precision or automatically reveal everything around the camp.
- Detection or combat interrupts the task cleanly and transfers the character to its normal encounter behavior.
- Assignment identity, progress and delivered-report state survive save/load; restoring does not duplicate reports or grants.

This proves one real assignment and report loop. Recruitment, autonomous multi-day projects, unrestricted planning and additional task families remain outside this prototype.

### Combat AI

Use simple deterministic priorities over authorized choices: honor Hold/manual control; respond to required owned decisions; select a legal useful attack or limited support action; otherwise make a legal move or end the turn. The exact policy is implementation work and must respect the existing source.

Enemy AI uses its own permitted knowledge. It does not receive the party's hidden positions or scouting report. Human and AI commands use the same authoritative submission API and costs. A rejected candidate must lead to a bounded fallback, not an endless per-frame retry loop.

## 5. Combat and ambush rules

Default: existing exploration timing and turn-based tactical combat. The Dragon Age comparison supplies the party/control concept; it does not silently replace the existing timing system with real-time-with-pause combat.

Use existing rules for observation, hiding, encounter admission, initiative, attacks, saves, reactions, healing, incapacitation and ending combat. Derive a concrete ambush example from those sources before implementing presentation. Seated enemies are a visual pose, not an automatic Prone, surprised or helpless condition. A coordinated opening is not four free attacks.

Test both an unseen approach and an exposed approach. Earlier detection changes what actually happens; the scene must not force a scripted ambush success. If a necessary ambush/roster transition has no accepted implementation, implement that bounded shared-engine capability rather than scripting a substitute in Unity.

## 6. Optional co-op in this prototype

Support offline solo and a listen host plus one guest over a direct local connection. The party stays at four characters: demonstrate a 2+2 ownership split and a different allocation, with AI available for unassisted characters. Four characters do not mean four players are required. This does not change any longer-term player-count goal.

Prototype proposed control policy: the host assigns party ownership; guests command only their assigned actors. A control handoff transfers permission at a command boundary and leaves the actor's state, turn, costs and tasks intact. Disconnected guest actors enter a safe Hold state until the host takes control or assigns AI. Host migration, public matchmaking, internet relay and platform accounts are deferred.

The host owns the simulation and RNG. Clients send requests and receive only authorized observations/results. Network object ownership is not a substitute for gameplay permission. Use a small two-client connectivity test early, before building a polished solo scenario.

## 7. UI and presentation

- Angled overhead camera, pan/zoom, optional rotation and selected-character follow.
- Four portraits with names, HP, active controller and basic task/condition indicators.
- Click-to-move/target, selection keys 1–4, and a readable action bar drawn from authorized command descriptions.
- Explicit End Turn and required-choice panels. No silent AI choice on a character currently under manual control.
- Legal movement/path preview and action costs from the engine; any preview must respect information permissions.
- A short combat log and companion report feed, including intelligible denials.
- Simple attack/hit/heal/death feedback driven by committed results. Animation events never calculate damage or trigger a second submission.
- Basic menu: Solo, Host, Join, Load, Restart Scenario, Quit. Save at supported stable or pending states only; disclose any prototype limitation.

Placeholder characters, colored silhouettes, labels and inexpensive effects are enough. No voice acting, cinematics, custom character creator or extensive inventory UI.

## 8. Architecture and actual engine gaps

Keep the reusable C# simulation authoritative. Unity handles input, camera, UI, rendering/audio and transport integration. AI selects commands through authorized views. The simulation alone owns rules, time, RNG, life, resources, decisions and persisted outcomes.

Movement animation interpolates authoritative positions. NavMesh or other visual path tools, if used, cannot independently decide legality, distance costs or arrival. One host clock driver translates the agreed simulation timing into play; render frame rate never grants extra turns or advances background work by itself.

Likely bounded additions to verify against the final accepted INT-05 build:

1. A lawful authored host/profile with four party members and six enemy actors, without Hero/Companion or opponent-seat assumptions leaking into general operations.
2. Observation/command grants and controller assignment for each party member and the enemy side.
3. Actual geometry, enemy perception and encounter admission for this camp.
4. Reusable companion/enemy command selection and the single scouting/report workflow.
5. A Unity adapter and Windows build that reuse the public APIs without a second rules engine.
6. A minimal authoritative network session and reconnect/control behavior.
7. Save definitions for the new supported roster, controller policy and task state, preserving previously supported profiles.

These are concrete development tasks, not capabilities proven merely by INT-05's 80-command or 145-description counts. A new bounded TEST_ONLY development scenario is appropriate; fabricating settled history, unsupported grants or passing evidence is not.

## 9. Milestones and usable deliverables

| Milestone | Work | Exit evidence |
| --- | --- | --- |
| 0. Close INT-05 and bind scope | Final acceptance/push; retain baseline; record prototype-only sequencing change and exact selected actor/content/rule bindings. | One identified baseline and finite prototype backlog; no whole-engine completion claim. |
| 1. First Windows build and network smoke | Pin compatible Unity/editor/package versions; import simulation; render simple scene; one real movement/action; connect host and guest with actual permissions. | Launchable Windows build; displayed result comes from the simulation; unauthorized client command rejected. |
| 2. Four-versus-six loop | Distinct actors, camp geometry, manual party control, source-bound admission, turns, enemy decisions and outcome. | Full solo fight completes without test harness commands or scripted damage. |
| 3. Companion delegation and switching | AI assistance, Hold/manual takeover, scout task, restricted reports, interruption and saved task lifecycle. | One companion completes and reports a real assignment; switching never duplicates costs or commands. |
| 4. Ambush and co-op integration | Hidden/exposed approaches, party positioning, two-player ownership, guest disconnect and continued host play. | Same scenario playable solo and in two-player co-op with correct visibility and outcomes. |
| 5. Persistence and playtest build | Before-combat, mid-combat/pending-choice and task save/load; readable UI; performance measurements; short onboarding. | Reproducible Windows build, controls guide, known limitations and completed acceptance checklist. |

Each milestone produces something usable. Routine implementation proceeds within the agreed prototype scope; only concrete source conflicts or material scope changes need a separate decision. Do not impose a new whole-module approval for every button or small code change.

Estimate development effort after milestones 0–1 reveal the actual adapter/roster/network gaps. No reliable calendar promise follows from existing test counts.

## 10. Prototype acceptance

- Exactly four party members and six enemies start the scenario; all identities remain distinct.
- The player can control each party member and complete the encounter manually.
- AI assistance works through the same lawful commands; manual takeover cannot race AI submission.
- Scout assignment travels, observes and reports; blocked/detected cases are truthful and do not leak hidden information.
- Hidden and exposed approaches produce source-consistent encounter behavior, without automatic free attacks from presentation.
- Solo and two-player co-op work in standalone Windows builds. A guest cannot command another owner's character or receive protected state.
- Duplicate/rejected/stale requests do not repeat damage, movement, healing, task effects or rewards.
- Save/load preserves actual life, resources, turn/pending choices, control assignment and task/report state. Prior accepted supported saves remain supported according to their contracts.
- Win, defeat and explicit restart behave clearly; restart is a new attempt, not a mutation of prior evidence or history.
- Measure rendering responsiveness and simulation costs with all ten actors on a named test PC. Set an agreed prototype target after the initial build; do not claim full 10,000-receipt or 49-workstream performance qualification.
- A new tester can select a character, move, initiate combat, use an action, end a turn and understand a companion report without developer commands.

Retain focused engine regression for changed shared behavior, Unity integration tests, genuine standalone solo/co-op runs and relevant old-save checks. Match validation breadth to actual impact; preserve failures and build identity. Do not replace necessary engine correctness with visual success, or require completion of unrelated content families before testing this scene.

## 11. Deferred scope

Full character creation; all ancestry/class/feat/spell families; unrestricted dialogue and faction systems; a complete campaign; additional dungeon areas; vehicles/mounts; broad crafting/economy/agriculture; general autonomous multi-day management; internet matchmaking/host migration; console ports; final art/audio/accessibility polish; production content promotion and whole-engine completion.

Narrative is a short provisional objective and aftermath message for the camp. Specific faction names, motivations and canon outcomes require existing story authority; this plan invents none.

## 12. Guidance consulted

- Existing project implementation map and pre-Unity contract: https://github.com/BordelonDevOps/DecenniumDescent/blob/eded3e696ff3c32925afa31c85f933fe2a52b3af/docs/unity/PRE_UNITY_COMPLETION_CONTRACT.md
- Unity greybox/prototype guidance: https://learn.unity.com/project/creative-core-prototyping
- Unity network ownership and authority overview: https://mp-docs.dl.it.unity3d.com/netcode/current/basics/networkobject/index.html

Package/version selection must be verified when implementation begins. These references inform development structure; they do not supply Decennium Descent mechanics or certify this prototype.
