# Campfire healing effect review

Candidate: `1d9144ddef41a23f6eb5232e3068beebf651d05f`.
Review boundary: source effect settlement against source/API concurrence `78c09c58-dc5f-50e5-b4ab-2c8ea73acd4d`; this is a component of the root agent's final bounded review.

**Disposition: no confirmed blocker in the inspected effect-settlement scope.** No compilation, test, replay, Unity run or standalone execution was performed by this reviewer. No candidate implementation was modified. I independently read the raw extracted candidate sources and changed bridges, the module definition and retained concurrence, and the relevant rule cards. I did not author any candidate code.

## Confirmed source behavior

1. **Actual paid base Rite.** `SharedResonance.cs:169–188` performs the shared guard, draws exactly one d8 from the live stream, derives actual WIS modifier with the existing class-effect minimum, applies normal condition-adjusted healing, pays two RP and the real Action, updates the live RNG, and retains before/after payment, HP and RNG evidence in the original Rite record. Source-specific legality is selected at `SharedResonance.cs:116–122`; `SourceCampfireHealing.cs:27–68` binds the actual granted Cleric4, own turn, living allied target, range, perception, current Action and RP. It adds no free-hand, implement, Conviction, Oath or spell-component cost.

2. **Accepted chain and original trigger.** `SharedResonance.cs:191–196` preserves the existing Ground hook, then selects the new source aggregator instead of also running the legacy Radiance/Aura branch. `SourceHealingClassRules.cs:83–92` rejects unmatched staged base identity and returns on original `ActualGain <= 0`, then calls Radiance, Faith and Mercy in that exact order. Current wire119 explicitly forbids an active legacy Consecration envelope (`CampfireHealingProfile.cs:90–92`); retaining this hook is not a claim of a genuine Ground producer or Ground-stage qualification.

3. **Separate recoveries and caps.** Radiance (`SourceHealingClassRules.cs:103–106`), Faith (`:132–138`) and Mercy (`SourceMercyRules.cs:91–97`) each evaluate `HealingPotential` separately and pass through `PlaytestLife.Heal`. `ConditionLedger.cs:51–52` delegates Corrupted adjustment to the native healing rule; `PlaytestLife.cs:110–119` rejects dead recovery and clamps to the actual healing ceiling, preserving Wounds and temporary HP. Separate one-point riders therefore each become zero under Corrupted rather than first being summed into a larger packet. Mercy's zero-gain settlement is still recorded as consumed.

4. **Radiance cure is source-qualified and remains legal when its own gain is zero.** `SourceHealingClassRules.cs:63–80` binds the actual selected feature, own turn, unpaid-use history, staged original Rite, target, source revision, original positive gain, two RP, spent Action, live RNG and preceding HP. Recomputing the stored d8 verifies provenance without advancing the live stream. `:101–118` obtains the trusted cure invocation before the separate recovery and settles only the requested Frightened/Poisoned kind through `SourceQualifiedConditionCure`. Generic-cure protection and actual application identity are preserved. The cure is independent of Radiance's capped additional gain. The cure bridge chooses source-bound provenance only for the selected new profile (`SourceQualifiedConditionCure.cs:36–42`; `SharedRadiance.cs:61–65`).

5. **Faith's checkpoint is after Radiance.** `SourceHealingClassRules.cs:126–138` qualifies using the actual post-Radiance life/condition state. `SourceMeleeClassRules.cs:85–99` supplies the existing owned Faith aura and recipient-perception rules, including conscious owner, actual life and range facts. A previously downed recipient may consequently qualify after real positive healing. Faith's predicate is not reused for Mercy.

6. **Mercy matches the bounded ruling.** `SourceMercyRules.cs:11–48` checks the actual conscious source, living ally, owner perception, current range and applicable observation geometry. It does not require the recipient to be conscious. `:61–82` joins the latest actual selection and keeps independent source/recipient/calendar/round ledgers. `:84–97` requires original positive Rite gain and records consumption even at zero additional gain. `:100–118` operates on the same already-evaluated typed packet: independent effective zero consumes nothing; positive eligible damage competes with other flat DR through `max`, retains resistance/immunity metadata, and consumes even when competing DR adds no extra prevention or Mercy removes the last point. It draws no RNG and does not settle life twice.

7. **Retained decomposition and isolation.** `SourceHealingRecords.cs` retains original base HP separately from actual Radiance predecessor and final HP, and separate Faith qualification/HP. `CampfireHealingProfile.cs:94–143,164–171` binds selected-source payment/RNG/turn and each immediate predecessor. Historical truth additionally depends on the owning policy's existing exact command replay; this effect review is not an independent exhaustive persistence audit. All changed legacy effect bridges inspected are conditional on `CampfireHealingProfile.IsSelected`; existing nonselected branches remain in place.

## Evidence limits and carried work

The named-cure/Corrupted/necrotic tests inspected in `CampfireHealingMechanicalCases.cs` openly construct component inputs and label them unearned, not supported campaigns. Their assertions cover cap-compatible cures, preserved unrelated/protected conditions, independent Corrupted rounding, zero-effect Mercy use, competing DR and resistance rounding. I inspected those assertions but did not run them. This does not close genuine Poisoned, Frightened, Corrupted or necrotic producer coverage.

No new beyond-30-foot target, second same-turn paid Rite, active Ground or additional Oath consumer is established by this review. The current one-caster/fixed-floor limits remain explicit. No full-fight, encounter closure, ambush, Unity or whole-engine completion is implied. Future admission of Ground, multiple paid healing sources or necrotic producers must extend their actual source/record joins rather than infer qualification from these controls.

## Raw source pins inspected

Paths below are relative to `source/com.decennium.foundation/` in the review packet. Hashes are SHA256 of raw extracted bytes, without line-ending normalization.

| File | SHA256 |
|---|---|
| `Laboratory/Model/SourceHealingClassRules.cs` | `32db51b338d74f073ac11366e29c0ebec3230bd2a5e3791a22e0755a36b8da11` |
| `Laboratory/Model/SourceMercyRules.cs` | `cfb0019a707fd3c54db0694a4e050ae641d6600de27ac2e07fd0fd6c5cdd09df` |
| `Laboratory/Model/SourceCampfireHealing.cs` | `f5d105c43563a32ca38983e253c08f8cc3e69316fe34927ee8ede0007b144421` |
| `Laboratory/Model/SharedResonance.cs` | `60b0a277087213f9ae2606621a5ed9e252a3219c4a234dcfa066d4548f2e97ef` |
| `Laboratory/Model/SharedRadiance.cs` | `11f9d46fa30ea5998e980702b4c310b467398efe64cf3901688eaebe787e733b` |
| `Laboratory/Model/SharedAuraOfFaith.cs` | `52087b57277f04c75fc45d54f85d076e899b3faa4937929423e66462f8265284` |
| `Laboratory/Model/SourceQualifiedConditionCure.cs` | `41f094f619216017af0499c38e792266c82fc9a8b3371255540c69967d4fb1db` |
| `Laboratory/Model/SourceMeleeClassRules.cs` | `4d43dd50a20560a07c343d792bfced77f7d05ed55439e8a28fc8afe1c8c39908` |
| `Laboratory/Model/SharedConsecration.cs` | `178f7036d0dd46957e827209e33b5c80d16e391e8b7ba6fe26391069d0a0bfdf` |
| `Laboratory/Model/ConditionLedger.cs` | `4ebc469701d3e11ec9e27ab52a14f3b06ee8f655b1bb44338b4f6aeeb15520e5` |
| `Laboratory/Model/PlaytestLife.cs` | `2657098b9c3590409e113b9f46510d9ca13611bab353e2f390dc0a81f9c10dfe` |
| `Runtime/Core/SourceHealingRecords.cs` | `2f4613563fe14acf7cbd63b00740116ac7ef039a780d347a336832b4be0e5f57` |
| `Runtime/Core/CampfireHealingProfile.cs` | `99024750049a96cf9027037d52b55ee66c580171d357d79322a5acdcc46e72c3` |
| `Tests/EditMode/CampfireHealingMechanicalCases.cs` | `b6b76745dcac3d5a97817bc4bfa9cff455913df3595611699512f642beffd7d0` |

Authority read: `authority/cleric/cleric.md` (Rite/Radiance/Faith), `authority/paladin/paladin.md` (Mercy), shared class rules as reproduced in retained concurrence/module. The source/API decision supplies the explicitly new Mercy ordering and consumption rulings.
