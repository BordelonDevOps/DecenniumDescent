# Native composition review — source inspection

Candidate: `3fd1c0ffba1ee98252e05db264c7e4434e132918` against published prerequisite `72190fd0bd51984adfddc60931968aaf31a2faf1`, with source-definition parent `3d340e792492b8d4963215f0798e877d4c8dbddf`.

Review basis: exact extracted final source, `git-inspection` candidate/prerequisite diff, `README_FOR_GPT.md`, `evidence/MODULE_DEFINITION.md`, `evidence/README.md`, and all five `CampfireSourceRosterCases` test bodies. Paths below are relative to `engine/com.decennium.foundation/`; line numbers are current physical lines in the final source, not embedded historical diagnostic coordinates.

This is an independent static inspection. I did not compile or execute the supplied assemblies, run the tests, or reproduce a failure at runtime. Reported producer passes remain the producer's retained execution evidence.

## Confirmed blocker: admitted EndFixedEncounter follows an absent legacy opponent

`Laboratory/Model/CampfireSourceScenario.cs:59–63` advertises `EndFixedEncounter` as supported by the new source-built profile. `SharedWorldRangedCombat.cs:81` directly exposes that list through `SupportsCommand`. The profile's query dispatcher at `CampfireSourceScenario.cs:65–71` sends a well-shaped current-turn end command to `BasicCalendarActionConstraintV1`, which forwards it to `CalendarEndConstraintV1` (`SharedWorldCombatPolicy.cs:399–405`).

The end guard evaluates `ResolvedConflict` before its stance check (`SharedWorldCombatPolicy.cs:376–385`). That helper recognizes only the former numerical bootstrap prefix `TEST_ONLY.campfire-v1-` (`SharedWorldCombatPolicy.cs:307–313`). The source-built profile instead has `TEST_ONLY.campfire-source-v1-` (`Runtime/Core/CampfireGenesisRecords.cs:159`). It has no Ferry, post-recovery or later-encounter declaration. Consequently the helper selects `AdditionalTacticalActor.Id`, which is absent from the source-built ten-actor roster, and `.Single(...)` throws `InvalidOperationException`.

This does not depend on winning a fight or constructing invalid state. The opening/current-turn command can reach it immediately in the qualified arena:

```csharp
var policy = CampfireSourceScenario.CreatePolicy();
var simulation = new Simulation(policy, policy.Initial(), ExecutionProfile.Laboratory);
var player = CampfireSourceScenario.PlayerAuthority();
var begin = new Command("review.begin", CampfireSourceScenario.Party[0], 0,
    CommandKind.BeginFixedEncounter);
var admitted = simulation.Execute(player, begin); // existing genuine tested producer
var snapshot = simulation.Capture();
var end = new Command("review.end", snapshot.Encounter.CurrentActor,
    snapshot.Revision, CommandKind.EndFixedEncounter,
    snapshot.Encounter.CurrentTurnId);
var query = simulation.QueryCommand(player, end);
```

The normal authority is sufficient: `CampfireSourceScenario.cs:19` grants the party's own actors and `CanModifyWorld=true`; the `Authority` parameter order is established at `Runtime/Core/Simulation.cs:839–850`. Core preflight accepts an owned actor with world-modification rights for this command (`Simulation.cs:1448–1452`). No inventory is claimed for this request. `WorldOpeningConstraintV1` accepts the listed kind and known actor, and its movement-specific gate is irrelevant (`SharedCommandAssessmentV1.cs:703–721`). The genuine fresh encounter has no pending choice. There is no prior stance prerequisite blocking the problematic expression, because conflict evaluation is earlier.

Public `Simulation.QueryCommand` catches this `InvalidOperationException` and returns `PolicyFailure` (`Simulation.cs:1686–1705`); it does not throw out of that public query. The equivalent native assessment is a technical-unavailability path, and native execution likewise reaches a policy exception rather than an intentional bounded capability refusal. I have not executed these outcomes myself.

The scoped correction is to remove `EndFixedEncounter` from the new profile's admitted kind list, or return the established explicit source-profile capability-unavailable result before the legacy conflict helper. Full source-built victory/withdrawal implementation is outside this increment and is not necessary to repair this blocker. The new regression should use a genuine begun encounter, check query/native assessment/direct execution as applicable, verify the intentional refusal and unchanged canonical bytes, and cover restore. Existing legacy end-encounter behavior should remain unchanged.

The five new cases currently have no `EndFixedEncounter` check. Their unsupported-attack case covers `AttackClub`, not this mistakenly admitted caller (`Tests/EditMode/CampfireSourceRosterCases.cs:224–236`). The retained successful preparation/shot path therefore does not refute this finding.

## Bounded implementation observations

- **Isolation and real subjects:** `CampfireSourceScenario.cs:26–55` creates a fresh source-built snapshot and ten independent actors, life/condition/movement/bonus-action records, a fixed ten-member calendar and exactly 21 within-side ally pairs. It does not initialize old Club fixture bodies then relabel them. `TestOnlySharedWorldPolicy.cs:163` selects this initialization only under `sourceCampfire`; `SharedCraftingConsequences.cs:91` selects schema61 for this profile. The content fingerprint is distinct. I found no evidence of an intentional old-profile replacement in these branches.
- **Authority:** Player and enemy principals are distinct and control disjoint roster subsets. Native Core preflight remains responsible for actor and inventory authority. The source profile's receipt validation uses the exact principal-to-side role mapping and rejects unknown principals or out-of-role actors (`CampfireSourceScenario.cs:156–171`). This is an intentionally fully exposed local calibration arena, not proof of multiplayer/session security or hidden-state presentation.
- **Actual carrying:** `PortableEquipment.cs:156–171,289–291` uses actual source-built STR and Small/Medium size only when the new profile is selected; older profiles retain their previous Medium/STR10 rule. The new source inventory carries actual quantities/masses rather than replacing the Soldier's 89.35lb burden with a fixture convenience. Wider generalized carrying qualification remains outside this bounded inspection.
- **Physical reload sequence:** `SharedPortableEquipment.cs:120–136,227–246,337–348,405–449` limits the new equipment capability to the actual Soldier's originally issued shield, tracks current owner/custodian/placement, charges Actions for doff/don, applies existing interaction payment for pickup/drop and synchronizes the life-held-item list. Shield Trained allows attacking, not an invented loading hand. `CampfireSourceScenario.cs:90–104` counts actual crossbow grip, worn shield, carried held items and source-authored held equipment without clamping negative occupancy into a free hand.
- **Real ranged execution:** `SharedWorldRangedCombat.cs:736–825` keeps native Action/Bonus/loaded projectile resolution, changes the selected real weapon identity and six-target membership only for the source profile, uses actual actor and target positions/stats, and retains actual custody/held-item checks. The fully exposed no-cover calibration geometry is explicit; it is not stealth, scouting, perception or rolled initiative qualification.
- **No silent Club substitute:** Unsupported kinds are rejected by `WorldOpeningConstraintV1`; movement that would require an unfinished melee/OA producer is explicitly refused by `SourceCampfireMovementConstraint` (`CampfireSourceScenario.cs:106–121`). That conservative refusal is consistent with the declared first-composition boundary. It does not qualify melee, Heavy Blow, general reactions or a complete fight.
- **Test meaning:** The preparation test actually rejects shield-worn loading, performs paid doff/drop/later loading/pickup/don/later Sniper, verifies actual DEX3/Standard+2 and resource consumption, checks narrowed current inventory authority on matching retry, and replays the exact command list in five modes (`CampfireSourceRosterCases.cs:147–221`). The direct test checks support the claimed narrow route. They are not a complete-fight path, typed/console equivalence matrix, full-regression run or Unity qualification.

## Disposition and limits

One confirmed blocker in this native-scope review: the mistakenly admitted source-profile `EndFixedEncounter` caller. No other confirmed native authority/custody/carrying defect was found in the inspected paths. This conclusion does not adjudicate all content-source provenance or every persistence invariant; those are separate review areas. It does not promote declared class/ancestry/spell/Prepared Ground resources into implemented mechanics.

After the narrow correction is qualified, the next native dependency remains real reusable melee weapon and exact bestiary Heavy Blow execution on these actual subjects, including Action/attack/damage provenance, ownership/custody, reach and pending reaction/knockout restore. Preserve explicit unsupported selected mechanics until their real producers exist; do not use generic Club resolution as a replacement. Full fight/history limits, remaining selected features, encounter entry and Unity presentation follow in the agreed order.
