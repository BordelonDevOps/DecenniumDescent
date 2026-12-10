# Source125 poison effects review

Candidate: `67dc37f96fe6411e09d69b0e12a4dbd72bfb0ae8`.

Disposition within this source-review scope: **no confirmed blocking defect found**. This is a component finding for the consolidated bounded review, not independent acceptance of the entire module or complete encounter.

## Method and limits

I inspected the supplied raw candidate source, the retained exact effects concurrence `709837b8-e564-515e-8858-985735fae1b5`, operational decisions, recovered condition bindings and selected test implementations. I computed fresh SHA256 values for the files listed below. I did not execute the engine, compiler, tests, bundled programs or supplied scripts. Test descriptions below identify what the inspected tests assert; they do not claim fresh execution. Artifact-manifest verification, full persistence validation, preparation and all module evidence reconciliation are separate review scopes.

All source references below are relative to the packet's `source/com.decennium.foundation/` directory unless stated otherwise.

## Findings

### One original attack and the actual living-target checkpoint

`Laboratory/Model/TestOnlyClubAttackPolicy.cs:383,410–418` checks poison capacity and includes the existing Crippler penalty in the actual attack calculation. `SourcePoisonRules.cs:101–113` captures one coating attempt against that original attack ID, real weapon, dose, owner, wielder, target, time, hit and critical result. It consumes a remaining attempt on a legal miss as well as a hit; it ends the coating after the second attempt. The continuation does not perform another capture.

The ordinary path completes weapon and Sneak damage, typed defenses and the existing Wound/KO procedure before appending the completed melee attack and calling `SourcePoisonRules.ResolveAfterMelee` (`TestOnlyClubAttackPolicy.cs:450–511`). Pending KO does not enter the poison save at this point. In the KO response, lines 572–586 reconstruct the original retained damage/RNG continuation, verify it, complete the actual life outcome, replace the pending attack with its completed form and only then resolve poison.

`SourcePoisonApplications.cs:12–19` requires the exact original attack's attacker, target, weapon, hit and critical result and requires a completed attack actually present in the current history. A miss becomes `Missed`; an actually dead target becomes `TargetDead`; living zero-HP targets still enter the poison save. The save and terminal attempt retain the actual settlement command and revision, while the attack/dose identity remains the original one. This matches the agreed deferred consequence rather than a new attack or reroll.

**Coverage limit:** I did not find a newly executed poison-specific pending-KO -> Stable/Dead test in the new recipe/mechanical cases inspected. The source continuation is present and was inspected, but a generic older melee KO test does not itself prove this new poison branch. Carry the original-attempt/pending-poison restore witness into the later native encounter qualification; do not describe it as newly earned here.

### Actual save provenance, defenses and Wound ordering

`SourcePoisonApplications.cs:22–47` derives the applying DC from the actual source owner (`8 + proficiency + DEX`), uses the target's CON and actual save proficiency, post-weapon Wounds, current strain, previously armed Venombite and event-time Aura. Dwarf advantage is admitted only by the actual party ancestry allocation and its source binding; no player-dwarf trait is inferred for a Deep Dwarf creature. The separate poison and Aura rows retain the same roll/RNG and DC/outcome.

The new poison is applied after this save. Thus it cannot qualify Sneak on the creating attack or penalize that attack's preceding Wound save. An existing Venombite penalty can affect the Wound save first: `SourceMeleeClassRules.cs:123–141` consumes it only if an actual Wound roll occurs. KO reconstruction obtains that already-consumed penalty using the original cause/application (`SourcePoisonRules.cs:59–64`), verifies the original Wound result and does not append or consume it again. If there was no Wound save, the prior penalty remains available for the subsequent poison save.

The poison save is rolled before component prevention and the printed recipe cap (`SourcePoisonApplications.cs:31–51,60–70`). Initial immunity therefore does not masquerade as a successful save or skip the prescribed draw. `AssessAttackCapacity` and mutation-time checks retain technical-history exhaustion as an error/atomic-failure issue, not a fabricated `recipe-cap` result. I found no newly invented source immunity or additional saving-throw draw.

The only new generic saving-throw modifier consumers found in this increment are actual Wound and poison saves. Ordinary death-save paths do not call `SavePenalty` or `ConsumeSavePenalty`; the death save neither receives nor consumes this rider. This is bounded to the admitted current consumers, not proof of every future save-producing ability.

### Component occupancy, refresh and expiry

`SourcePoisonRules.cs:34–58` selects the latest normal and critical applications independently, filtering out absent component IDs before selecting the latest row. Consequently a later normal-only application does not erase the earlier critical component. Presence and consumption are separate; Venombite normal presence follows the actual owning condition application, while critical presence follows its retained expiry and consumption.

`SourcePoisonApplications.cs:57–68` counts the owner's distinct recipes with either component still present. The printed two-recipe cap creates no new ongoing components, evicts no existing component and refunds nothing. The separate instantaneous Bloodleech recovery is still reached after a failed-save critical. Suppressed-but-present records occupy the slot through their presence rather than current damage eligibility.

Normal refresh retains the later legal endpoint; critical refresh occurs only for a new qualifying critical. Ordinary hits cannot extend or rearm a critical rider. A recipe whose components ended requires a new actual qualifying application. No numerical stacking was found. The active Crippler penalty and half-Speed effect are independently consumed/expired, and the Thief qualification uses those actual source-owned components.

`SourcePoisonRules.cs:28–32` begins the next-start calculation strictly after the current processed slot. Crippler/Venombite expiry is the End following that next future target Start. An OA application on the target's current turn therefore skips the current End, matching the explicit completion. The inspected Venombite test exercises this with an actual OA, old penalty consumption and next-future expiry.

**Future-consumer boundary:** component queries use the current clock at the endpoint. This review did not identify an admitted source125 End-timed saving-throw producer sharing that exact expiry. The agreed rule that eligible due End saves resolve before End expiry remains controlling when such a producer is admitted; this increment is not evidence for that unexercised phase-order interaction.

### Bloodleech periodic profile, healing and cures

`SharedPeriodicRider.cs:130–179` includes the actual Bloodleech profile in the existing family arbitration. Due riders compete by expected unmitigated damage and stable application order; suppressed/immune/dead/losing riders consume their due tick without a damage roll. The winner draws the printed d4, applies its physical damage type through typed defenses, records the actual tick defense result, and uses the existing life/Aura pipeline. This is not a poison-damage packet and is not relabeled ammunition Bleed.

`SharedTypedDamage.cs:18–31` retains the owning event-time condition prefix on source125 ticks. This is the relevant correction for the reported earlier missing-prefix failure. Wound/Aura evidence remains part of the actual tick's life consequence rather than a fabricated melee attack. The registered Medicine Action retains actual hand/action eligibility, source DC and one selected present rider (`SharedPeriodicRider.cs:189–230`).

`SourcePoisonHealing.cs` implements the printed critical d4 recovery once per original dose. Its base is nonmagical and does not call magical Bleed cure. Positive actual base gain may invoke independently qualified Mercy. The magical-healing cure helper tests legal raw positive potential and existing rider presence, including suppressed records, rather than requiring positive adjusted/capped HP gain. This preserves the recovered pre-cap/pre-prohibition Bloodleech rule and does not turn ordinary healing into a Poisoned cure.

The source tests distinguish genuine recipe histories from detached controls. They include actual Venombite poisoned attacks and failed-save critical/refresh, party dwarf advantage plus Aura, actual Bloodleech ticks and once-dose critical healing, actual Crippler attack consumption and speed expiry, actual Medicine, and the full-HP/Corrupted cure and condition-immunity controls explicitly labeled mechanical. Those labels must survive publication. Neither a detached immunity condition nor an arranged Corrupted state proves a new campaign producer.

## Remaining bounded limits

- No fresh execution was performed by this reviewer.
- No new poison-specific pending-KO restore witness was found in the inspected tests; source inspection is not a substitute for that later execution claim.
- Third-recipe capacity, broader immunity/defense combinations and generic future save/check consumers are not promoted to genuine campaign coverage by this source inspection.
- Projectile poison, general rest/reagents, outside-initiative effect transitions, full fight, broader enemy interactions and Unity are outside this component review.
- Existing accepted source124 and older behavior must continue to be judged by the separately retained compatibility results; this component review does not restart or replace their qualification.

## Fresh file pins

| Packet-relative file | SHA256 |
| --- | --- |
| `evidence/OPERATIONAL_DECISIONS.md` | `8f7454e9d626e68ea3ee9c7fa2c4b11efe194b1772e06fea3fbfff0832cce45d` |
| `evidence/support/EFFECT_CONCURRENCE.json` | `2f7c28de39272244c0992b9f5a8808371e1fe3d1f452173a5fc5dd9f9f8be301` |
| `supplemental-authority/custom-condition-bindings/CUSTOM_CONDITION_BINDINGS.md` | `745cbd788c454e4a9a77ce30eb7ba62f27b2a84dc20b2a870ff4ca2482356830` |
| `authority/thief/thief.md` | `e5e6d7ee2f3daf7219365aad56f4c824fcfed8f35344d6f9f290df3f7b459d35` |
| `source/com.decennium.foundation/Laboratory/Model/SourcePoisonRules.cs` | `b8282baf288d50733e6e258e1e451833dc96c01bbaff3a41db0f28c38ec36a9b` |
| `source/com.decennium.foundation/Laboratory/Model/SourcePoisonApplications.cs` | `8727eec75a40c825eb34675c9f13f7bd5b0ed22615dbc991ce38a3dca399dcdd` |
| `source/com.decennium.foundation/Laboratory/Model/SourcePoisonHealing.cs` | `60838d9ef194093a27537ff27882d5004b416cd70858516ddd75418c5993586b` |
| `source/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs` | `af5db09dd331d5c4c30c8a26d196596e4c4ca63f5e8426f859cdc36b991a3fdb` |
| `source/com.decennium.foundation/Laboratory/Model/SourceMeleeClassRules.cs` | `914f45483b086bf973d1834a779cdd109d5d80d71dcecf848e64d80f954dd224` |
| `source/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs` | `f6e9feba92ff47f8e4960b0e10604002b44020a32d8a3a45782868babf03219e` |
| `source/com.decennium.foundation/Laboratory/Model/SharedTypedDamage.cs` | `c8b946e7c6c3a421d33b9b31fc2deeed7ec147e84c0bb26a69271084e2f9131c` |
| `source/com.decennium.foundation/Runtime/Core/SourcePoisonEffectRecords.cs` | `e5e4cb7a46fc03138a9b060a252b15dea1600258047f66d02dc4de95a07aa947` |
| `source/com.decennium.foundation/Tests/EditMode/CampfirePoisonRecipeCases.cs` | `0e18f1211fb451f3a07c16ff8d2d73c548f2568fba214765aa62e690cd568570` |
| `source/com.decennium.foundation/Tests/EditMode/CampfirePoisonMechanicalCases.cs` | `b6d0ed322e1c575e426fd044c9f43d935cd62298a8fdfcf269f75ef71bb8e990` |
