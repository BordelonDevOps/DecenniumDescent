# Campfire healing authority and command integration review

Candidate: `1d9144ddef41a23f6eb5232e3068beebf651d05f`.
Review scope: independent read-only inspection of the extracted exact source and its supplied source/API concurrence. No compiler, native gameplay, test suite, saved-state decoder, Unity process or supplied reproduction script was executed. No implementation edits.

**Disposition: no confirmed source/authority/command-integration blocker in this bounded scope.** This is a component review for the root's final disposition, not standalone acceptance of the whole increment.

## Inspected findings

1. **Opt-in admission is bounded.** `CampfireSourceScenario.cs:22` adds `CreateHealingPolicy` only after actual source melee selection. `SourceCampfireHealing.cs:13–21` requires a fresh source melee policy and creates the distinct wire119 fingerprint. `CampfireSourceScenario.cs:76–88` adds only `UseHealingRite` and `SelectMercyBeneficiaries` for this flag. `SharedCommandAssessmentV1.cs:711–718` enforces source allowlist and pending Mercy before native branch eligibility. No previously unavailable closure or unrelated divine consumer is admitted.

2. **Real subject, grants, payment and target gates.** `SourceCampfireHealing.cs:27–70` requires the actual source Cleric, current own regular turn, actual Healing Rite grant and Cleric4, native capability/Action, stationary access, living allied current encounter target, at most30ft, perception and applicable observation-map LoE, owned pool and2RP. It introduces no spell components/hand/implement, Conviction, Oath-entitlement or fabricated Bishop-history requirement. `SharedResonance.cs:167–197` performs the existing one-d8+actualWIS payment/life/RNG transaction, then selected source riders rather than legacy settlement. This review checked the bridge and guards, not all effects internals.

3. **Query/assessment/execution follow the same guards.** `SharedWorldRangedCombat.cs:312–343` invokes the source query constraint and reports Action+2RP for available Rite, zero added costs for selection. `SharedCommandAssessmentV1.cs:253–300` follows opening/pending/physical selection and calls the same Rite/selection constraints. Native execution dispatches selection at `TestOnlySharedWorldPolicy.cs:933` and Rite through its shared resolver. Discovery is actor-controlled at `SharedWorldRangedCombat.cs:155–158`; `SourceCampfireHealing.cs:126–153` emits canonical subsets and three explicit cure choices without inventing pending identities. `Simulation.cs:1750–1765` assesses returned candidates and retains supported denied options.

4. **Authority precedes matching receipts.** `Simulation.cs:1395–1403` checks the exact Mercy payload/selected profile; `1412–1413` independently requires recipient control for an explicit Radiance cure; `1485–1490` requires actor control. `1635–1646` and `1675–1684` perform those checks before principal-scoped ID/fingerprint lookup, so revoking current authority cannot be bypassed by an old matching command. Pure healing and passive beneficiary selection do not add an unprinted requirement to control each allied recipient; actual caster/aura-owner authority and source targeting remain mandatory. Cure target control preserves the existing explicit named-cure boundary.

5. **Payload and receipt identity are explicit.** `Simulation.cs:1395–1403` excludes other payloads from Mercy. `SourceCampfireHealing.cs:89–124` binds actor, pending offer, actual turn/calendar/round/time and qualifying beneficiary IDs. `SourceMercyRecords.cs:7–10` uses the bounded distinct canonical ID validator. `CommandHistory.cs:81–88` decodes only the exact selection marker on its appended command kind, requires selection presence, and retains Healing Rite's existing marker. Shared Rite payload shape is checked before source dispatch (`SharedResonance.cs:114–122`); Core checks incompatible command families.

6. **Start choice is genuine, no genesis or recovery fabrication.** `SharedWorldCombatPolicy.cs:283–293` creates the first offer after actual encounter entry; `611–623` advances mandatory start processing before later offers. `SourceCampfireHealing.cs:73–87` requires the actual conscious Paladin/current encounter, prevents replacement and duplicate start settlement, and binds the actual initiating command. It explicitly does not manufacture another start when healing an unconscious owner during that owner's turn. `PendingCalendarChoiceAfterSanctuaryV1` includes Mercy (`SharedWorldCombatPolicy.cs:299`), and zero beneficiaries can resolve a legitimate offer. Broader future mandatory effects that suspend an incoming start would need their own integration review; they are not claimed here.

7. **Cure producer is not caller-created authority.** `SourceQualifiedConditionCure.cs:37–45` invokes source-aware staged paid-trigger validation before creating the internal invocation; `SourceHealingClassRules.cs:62–84` checks own-turn/source grants, actual staged original Rite, positive actual base gain, payment, Action and recorded RNG/HP. Core cure-recipient control occurs before that transaction. Detached cure factory stays separate and labeled. None of this makes synthetic condition inputs genuine producers.

8. **Observation-disabled calibration remains explicit.** The Rite's conditional LoE check at `SourceCampfireHealing.cs:53–55` follows the already-exposed calibration; enabled observation still uses actual map LoE and actor perception. It does not assert that the existing movement-blocked square has authored opacity. Exact scene visibility/scouting is still outside this increment.

## Next dependency recommendation

The already selected source grants are concrete (`CampfireSourceRosterContent.cs:67–77`, `227–232`, `247–257`): Cleric Consecrate, Consecrated Ground, Divine Invocation; Paladin Lay on Hands, Merciful Smite, Blessing of the Meek and the other recorded selections. The smallest direct continuation of this healing chain is actual source-built **Consecrate + Consecrated Ground**, then selected **Divine Invocation**, with real grant/resource/recharge, target/zone/time and healing predicates rather than inherited legacy acquisitions. That closes the currently omitted Ground producer and multi-recipient paid healing consumer before broad spell enablement. Paladin's qualifying Oath-spell consumer must bind an actually selected Oath spell (here Blessing of the Meek), not generic spell casting or Lay on Hands/Smite; its precise consumer/source mapping remains a separate implementation obligation. This is a dependency recommendation, not a finding that those mechanics already run or authorization to skip other selected features.

Thief's real selected poison preparation/application and genuine poison-to-Radiance cure witness remain mandatory before full-fight qualification. The current mechanical cure controls do not close that obligation. No new spell choices, rest refill, stock, hidden-state producer or expanded host roster is implied.

## Limits

This review is static and bounded. It does not independently certify final test results, all transitive Core/Persistence validators, full purity/noninterference, full fight, encounter closure, initiative/awareness/Prepared Ground, Unity or production. Other team reviewers own effect arithmetic, ledger persistence and evidence verification. Old117/118 acceptance is preserved; no fresh runtime acceptance is inferred from this document.

## Raw inspected source hashes

| Path under `source/com.decennium.foundation` | SHA256 |
|---|---|
| `Laboratory/Model/SourceCampfireHealing.cs` | `f5d105c43563a32ca38983e253c08f8cc3e69316fe34927ee8ede0007b144421` |
| `Laboratory/Model/CampfireSourceScenario.cs` | `32f684fab3b3a20137396c14474b54d667171b0ad0353a176047fe8b9f946858` |
| `Laboratory/Model/SharedCommandAssessmentV1.cs` | `c51c844664fa3866a6dde4ae0735f695627a7f918e16224b7faae8044b46548b` |
| `Laboratory/Model/SharedWorldRangedCombat.cs` | `4c1d868e9570c4fa928256a0231c531454593f694cb495eb5259f5922ea1de54` |
| `Laboratory/Model/SharedWorldCombatPolicy.cs` | `70ded4d210ea0830eb5c8aea584aa43b566825b160c905395882d5e568b89ce6` |
| `Laboratory/Model/SharedResonance.cs` | `60b0a277087213f9ae2606621a5ed9e252a3219c4a234dcfa066d4548f2e97ef` |
| `Laboratory/Model/SourceQualifiedConditionCure.cs` | `41f094f619216017af0499c38e792266c82fc9a8b3371255540c69967d4fb1db` |
| `Laboratory/Model/SourceHealingClassRules.cs` | `32db51b338d74f073ac11366e29c0ebec3230bd2a5e3791a22e0755a36b8da11` |
| `Laboratory/Model/CampfireSourceRosterContent.cs` | `d530d07ed0f132ec7f9fc38637990b765329cff40af67706196fbd63e08a6b52` |
| `Runtime/Core/Simulation.cs` | `43d9e08ecfcca69c54ecb5b95fa80eb503fff3f2fc409a1577e65a32a290b57c` |
| `Runtime/Core/CommandHistory.cs` | `2e468d87e7420ae88cc09bf06292f165c19db2e7324836090c5202c35baf8f74` |
| `Runtime/Core/SourceMercyRecords.cs` | `ae9bc62b058214f592b588ee26e021ee9790358590e9ec22ed3c804db5f84e6f` |
