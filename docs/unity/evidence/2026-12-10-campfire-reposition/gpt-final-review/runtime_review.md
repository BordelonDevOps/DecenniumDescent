# Source128 Tactical Reposition runtime/source review

Exact candidate: `27eac950b43d93c7982ba21b9ba5a9969cd31a59`; predecessor `cee0996b269d785b341a587c3779119c5e914e09`.

**Component disposition: no confirmed runtime, source-grant, cost, route, authority or pending-flow blocker in this bounded increment.** The parent reviewer owns the overall verdict and Git/archive/evidence reconciliation.

## Method and limits

I inspected the extracted exact compiler source, changed runtime files against source127, inherited native movement/turn/authority handlers and new test bodies. I did not compile, execute native tests or DLLs, run supplied scripts, decode/replay saves or run Unity. Test results remain retained evidence; descriptions below concern inspected source and assertions. I authored none of the candidate implementation or tests. References are current submitted file coordinates relative to `source/com.decennium.foundation/`.

## Actual source owner, scope and cost

`Runtime/Core/CampfireRepositionProfile.cs:14–20` requires the selected profile, actual Soldier owner, exact Tactical Reposition ID, Soldier class level2, `SourceBuildSelection` and a valid immutable genesis grant. `Laboratory/Model/SourceCampfireReposition.cs:10–22` requires a fresh selected source127 policy, introduces a distinct fingerprint and binds the already-adopted movement procedure. `CampfireSourceScenario.cs:39–40,118–121` adds only the new factory and activation/step command pair. Old factories retain their prior boundary; no legacy advancement milestone, extra actor or feature grant is manufactured.

The only ownership change to the existing activation guard is the source128-specific exact grant check (`SharedCharacterAdvancement.cs:375–377`). Its existing full prefix (`:368–388`) still checks combat, exact current turn, actual body/life/movement eligibility, current walking Speed, shared Bonus Action, Recharge2 and capacity. `SharedWorldCombatPolicy.cs:445–455,641–643` retains actual calendar/pending-choice priority before activation. The source opening/phase/Smite/Mercy constraints remain (`SharedCommandAssessmentV1.cs:726–748`).

Actual activation at `SharedCharacterAdvancement.cs:394–401` spends the shared Bonus Action and records `speed/2` in the existing runtime. No Action, Reaction, RP, projectile, hand tax or inventory permission is added. The pinned class rounding rule agrees with integer floor-half for this actual nonnegative walking Speed. `CharacterAdvancementRecords.cs:69–89` independently preserves other feature counters; own Starts reduce recharge, and End clears the active allowance without refunding recharge. `SharedCharacterAdvancement.cs:364–366` wires the actual own-End lifetime.

## Movement, no-OA and Press remain native

`TacticalMovementPolicy.cs:47–81` revalidates actual body/awareness/movement permission, unchanged origin, tether/pressure, supported ground, occupancy, fear, walking Speed and terrain/posture cost. A Reposition step uses the separate remaining special budget at `:80`, rather than the ordinary ledger. It still requires the owner's regular turn. `:177–195` preserves pending KO/movement/Press and exact turn identity. It does not turn no-OA into an exception from the other conditions or terrain rules.

`EligibleOpportunity` at `:83–103` explicitly classifies Reposition as exempt, so `BeginStep` at `:258–264` captures no OA reactors. The completed movement pipeline at `:281–324` revalidates before payment, charges special allowance only at `:298`, moves the actual body, refreshes observation only where the existing observation system is enabled, marks actual movement-dependent shield state, updates held weapon/crossbow coordinates, then records completion and queues Press. Ordinary movement is charged only for Ordinary moves at `:295–296`. Portable held/custodied items retain their actor-relative location representation; no free manipulation is introduced.

`QueuePress`, `PressLegal` and the pending flow at `:266–278,310–324` remain applicable. Earlier post-step choices retain their existing priority at `:284`. The new special step does not spend an enemy Reaction or suppress every later response. Capacity guards remain the existing bounded guards, not silently enlarged limits.

The controlled-party Press route is source-permitted as described: `TestOnlyClubAttackPolicy.cs:346–400` retains actual legal melee target/body/weapon checks without a hostile-only target qualifier, and `:500–502` arms Press after the real own-turn weapon hit. Actual source creature Heavy Blow is excluded from that Press branch. The test therefore supplies a paid Thief shortsword hit on the controlled Soldier, not a fabricated enemy Press entitlement or hostile-discovery option. This is a qualification route, not intended party AI behavior.

## Pure reads and current authority

`SharedWorldRangedCombat.cs:312–367` enters existing source initial constraints, returning a single Bonus Action quote for activation or the actual special route cost only after successful movement admission. The reused step assessment does not resolve movement or draw RNG. `CampfireSourceScenario.cs:254–260` generates the owned activation and adjacent step candidates when the remaining allowance is positive. Existing discovery keeps annotated refusals, including the unaffordable remaining2ft case; it does not need to erase denied candidates to remain truthful.

`Simulation.cs:1394–1395` applies source-specific payload shape before execution; `CampfireRepositionProfile.cs:21–33` excludes unrelated payload families and wrong source owner. Core actor authority at `Simulation.cs:1566–1571` remains before receipt lookup (`:1761–1765`). No new inventory claim is imposed for moving an actor's body with its already-carried items. Existing `QueryCommand` at `:1812–1827` preserves preflight and pure policy quotation. Old matching retries reuse the receipt instead of reapplying current turn/budget eligibility.

## Inspected genuine and component tests

- `CampfireRepositionCases.cs:11–18` checks each route command's native query/assessment, unchanged canonical bytes, exact activation or step cost, then actual commitment. The original Watch, entry, positions and stance are established by commands (`:22–31`); original30stock remains and no load/Speed edit supplies the baseline.
- `:43–81` asserts Aggressive burdened15→7→2, special completed movement/body/crossbow position and movement-sensitive shield state, no ordinary debit, unaffordable second step, lawful ordinary movement through the actual WorldIntervals ledger, own-End loss, real recharge2→1→0 and refreshed activation. A separate real Guarded stance supplies10→5→0. Legacy ActorMovement remaining unchanged is correct in this owning calendar profile.
- `:83–101` earns actual Overwatch/Sniper shared-Bonus-Action conflicts and actual independent Warning/Covering/Reposition counters with paid handling/reload and finite stock. Rejected activation does not start recharge; refused Sniper requests do not consume ammo.
- `CampfireRepositionContinuationCases.cs:46–64` compares the same genuine native threat state: ordinary movement first captures an actual dwarf OA, while paid Reposition completes without the offer, attack, RNG or enemy Reaction spend. Ordinary pending restore/decline is retained.
- `:66–95` earns the explicit controlled-party Press, saves actual active allowance and pending Press, follows into the vacated cell with the Thief's own separate budget, then continues ordinary movement, real Starts and a later refreshed special step. Its five complete modes at `:24–42` include pending restoration, retries and restoration each command.
- `CampfireRepositionIntegrityCases.cs:13–54` checks actor authority before both fresh use and retries, legal operation without invented inventory authority, conflicts/stale commands, blocked/occupied/outside/nonneighbor and unaffordable routes, consistent annotated discovery and historical retry after End. Actual Prone/crawl refusal at `:55–58` is genuine. The detached Restrained and two-wall pure geometry checks at `:59–69` remain component controls, not supported campaign producers.

No unburdened path, new enemy ranged/Overwatch, encounter exit, hidden-world observation or unsupported hostile Press grant is inferred. The parent persistence/evidence review controls the malformed-history and exact source/build qualification conclusions. Earlier source127/source126 and broader accepted qualifications remain intact; this review does not complete the fight, Commander or Unity.
