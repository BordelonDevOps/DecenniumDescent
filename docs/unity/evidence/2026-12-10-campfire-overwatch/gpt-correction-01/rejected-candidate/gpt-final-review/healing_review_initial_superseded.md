# Source126 damage, riders and healing subreview

Candidate: `eadfabe2db11f4158a3b19ea2fa76e4bed817d72`.

Disposition within this assigned component scope: **NO_CONFIRMED_BLOCKER**. This is a source and test-body subreview, not the overall verdict, a new gameplay agreement, or a claim of fresh test execution.

## Inspection limits

I inspected the extracted submitted source, relevant candidate diff, operational decisions, existing pinned Overwatch decisions and custom-condition bindings, and the actual focused test bodies. I did not compile, execute assemblies, execute tests, run a supplied script, open Unity, or independently reproduce the retained native results. Packet-wide manifest/Git/report verification is handled by the primary review. Test assertions below describe submitted executable evidence, not a fresh PASS generated in this subreview.

## Findings

1. **Actual damage and ranged identity.** `Laboratory/Model/SharedOverwatchExecution.cs:220–265` creates a distinct `ranged.ow.<revision>` attack identity, consumes the current real loaded lot, spends the tactical and world Reaction, and resolves the immutable prepared shot only in execution. A hit rolls one d8, a critical two d8; actual DEX, real ammunition modifier, and active Aggressive are added once. `RangedDamageAmendment` explicitly retains the d8 profile and separate flat contributions. The source126 life call receives the actual ranged attack ID, `melee:false`, and OrdinaryOutcome. It does not manufacture a melee knockout election. Historical profiles retain their original command-ID behavior. The focused damage test checks actual Standard +2, DEX +3, d8/2d8, bolt/reaction costs, misses, declines and later interval refresh. The source126 zero-HP case additionally checks the Wound/Aura cause equals the actual ranged attack ID rather than the response ID.

2. **Snare retains the existing duration rather than a new timer.** `SharedOverwatchExecution.cs:290–297` uses the target's strictly future scheduled Start slot. `TestOnlyClubAttackPolicy.cs:118–121` applies a single 10-foot reduction while a resolved Snare is active; this is an `Any` test, not stacking each record. `SharedWorldCombatPolicy.cs:620` expires it at that target's matching End before advancing time, using `SharedOverwatchExecution.cs:383–386`. The submitted genuine route applies Snare and continues through later turns, with strict restore in the five modes. I did not find a new source126 test directly asserting every speed value before/current/future End; source linkage and the retained route support the bounded duration behavior, not an exhaustive independent Snare matrix.

3. **Overwatch Bleed is not poison or ammunition Bleed.** `SharedOverwatchExecution.cs:357–381` retains the exact Overwatch profile/source/family, one piercing d4 at the target's next future Start, and its applying DC. Reapplication of the same present owner/target/profile refreshes the due marker without replacing its original application order or DC. Explicit family immunity prevents the new ongoing application. `SourceOverwatchEffects.cs:12–14` recognizes only the exact Overwatch profile/source/family triple. There is no relabeling of Bloodleech or the Soldier's fixed one-point ammunition effect.

4. **Due-marker arbitration and Medicine preserve separate records.** `SharedPeriodicRider.cs:134–180` selects the greatest unmitigated expected damage, then older application order and ID; suppressed and immune records do not win. All due records consume their scheduled tick, and losing records do not draw a damage die. This is correct for the admitted Bleeding profiles; I do not extend it to arbitrary distinct periodic families because the implementation groups by target and the current whitelist supplies the family restriction. `SharedPeriodicRider.cs:189–240` validates and cures only the specifically selected present eligible record through a real Action, reachable target, free hand, actual WIS/Medicine roll and its recorded DC. The genuine two-rider test earns Bloodleech and an Overwatch rider on one enemy, checks their distinct source/DC, branches through actual Medicine ending only Overwatch, and separately shows the older equal-strength Bloodleech wins while the Overwatch tick is consumed without RNG.

5. **The healing-admission correction is narrow and the endpoint is truthful.** Source126 additions to the healing whitelists admit the exact existing Overwatch rider, gated by the source126 profile, instead of opening arbitrary periodic effects. The new hook in `SourceOverwatchEffects.cs:17–40` requires a living target and positive adjusted magical potential before cap/prohibition, ends all present eligible Overwatch records including suppressed/immune ones, and retains actual producer/recipient/revision/raw amount/gain without RNG. It is reached after actual native healing in Rite, Invocation, Lay on Hands, Blessing, allocated Smite healing, and qualifying Mercy. Existing Bloodleech's separate raw-positive hook remains separate. `SourcePoisonRules.AssessHealingCapacity` accounts for the distinct event, and `SourcePoisonValidation.cs` binds the shared source-healing events to the actual paid history and amount/gain/recipient. No effect is obtained from a mere read or retry.

6. **The nonally Lay on Hands witness uses explicit real authority and finite resources.** `SourceCampfireLayOnHands.cs` continues to enforce living touch, actual free hand, Action, finite elected pool payment and the current target grant. The source126 whitelist permits the actual OW rider without imposing a new ally restriction. `CampfireOverwatchEffectsCases.cs:131–150` physically moves the Paladin adjacent, stows the weapon, rejects the ordinary party grant for the enemy, then explicitly uses the established host grant including that exact nonally recipient. The submitted test checks pool 20 to 19, one actual HP gain, two separate real cure events, both actual present records ended before their tick, unchanged RNG, strict restore, exact duplicate stability, and denial when the narrower current authority is used for retry. This does not change alliance or prove ordinary party authority can heal arbitrary enemies.

7. **The genuine life tests keep causes and choices separate.** `CampfireOverwatchLifeCases.cs` earns the actual enemy's injuries with prior native Sniper attacks, then uses the real Overwatch shot at zero HP. It verifies the actual ranged cause and no invented melee attack record. Its separate Paladin predeparture OA route retains the actual melee KO choice and prevented movement, without an Overwatch offer for a step that never completed. This is a genuine ordered interaction; it is not evidence of an elective KO on the ranged shot.

## Carried evidence limits

- The source126 genuine magical-healing witness is positive paid Lay on Hands on an expressly authorized nonally. It does not independently qualify every newly admitted source healing producer against an OW rider in every profile/authority combination.
- The OW endpoint intentionally uses positive **adjusted** potential; the accepted source125 Bloodleech endpoint uses its separately adopted raw-positive semantics. The packet explicitly states this distinction and retains older capped/adjusted-zero controls under their original identity. No supplied source establishes that those two producer predicates must be silently unified here. I found no confirmed blocker on this point, and make no new rule decision.
- Suppressed/immune/capped/Corrupted, dead-target and malformed-history controls must keep their actual mechanical or negative-control labels. I did not convert those into source126 earned histories.
- This review does not qualify all periodic families, arbitrary special ammunition issuance, all defenses, ally-attack/reveal channels, Staggered displacement, full-fight closure, or Unity. Other reviewers inspect authority/persistence and Push geometry more broadly.
- Source and report inspection is not a replacement for the parent review's compatibility-reuse decision. Candidate4 evidence remains candidate4 evidence.

## Locally rehashed inspected source pins

These hashes identify the extracted files actually inspected; they are not an assertion that this subreview independently reconstructed the whole Git bundle.

| File | SHA256 |
| --- | --- |
| `source/com.decennium.foundation/Laboratory/Model/SourceOverwatchEffects.cs` | `6d50e5ee6cc452292a98a86c638322707d679b9ba93b029b540096a2c83be0b5` |
| `source/com.decennium.foundation/Laboratory/Model/SharedOverwatchExecution.cs` | `2bc827c0a615e20eed500a88d4d161c0303b3f61da3d1ddc26c0b762a07e534f` |
| `source/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs` | `87483cf5a1fcc866c9e4bae491d17311ee254e1cb8f64287aa7b46bc799ada0f` |
| `source/com.decennium.foundation/Laboratory/Model/SourceCampfireLayOnHands.cs` | `511470d3b9ae3f6163cee63ae46ec3d21da5c85b43d0a86cd531811b110607bf` |
| `source/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs` | `af5db09dd331d5c4c30c8a26d196596e4c4ca63f5e8426f859cdc36b991a3fdb` |
| `source/com.decennium.foundation/Runtime/Core/CampfireOverwatchProfile.cs` | `17a57b5e74adaebae63757d183c8501ea24acd0a486c9d4e4fc176b8882968d4` |
| `source/com.decennium.foundation/Runtime/Core/SourcePoisonValidation.cs` | `947e28dccc82ea3b4eaea6c7d4a6e3bd7670730de31a24885d3d010f425c276c` |
| `source/com.decennium.foundation/Tests/EditMode/CampfireOverwatchEffectsCases.cs` | `054de5c76ec5c5a49ab0e7b0303f060e4a5633f123664cd89db9d0d64b6f3d02` |
| `source/com.decennium.foundation/Tests/EditMode/CampfireOverwatchLifeCases.cs` | `aac85f355a758ce9641903016e0097cd90d06646a7f79facaf20dc4397c546fd` |
| `source/com.decennium.foundation/Tests/EditMode/CampfireOverwatchContinuationCases.cs` | `441ab67fab74174f6bf915e3c2b59b3da279cdcede64168400f93a083ce1e664` |
