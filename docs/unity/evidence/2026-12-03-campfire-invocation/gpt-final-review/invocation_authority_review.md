# Campfire Invocation: command, authority and payment review

Candidate: `ecb3c9d4388c726cd7ddb2cdc4b30cd4198ad439`.
Published prerequisite: `8a2aa8118713e8e46afa915afef38e1334b7c194`.
Scope authority: retained source/API concurrence `488eb057-2866-538f-8090-2185723c990a` and `evidence/MODULE_DEFINITION.md`.

**Disposition: no confirmed blocker in the inspected native admission, query/discovery, current authority, payment, vent and source-qualified cure producer boundary.** This is a component review for the parent final reviewer, not standalone whole-module or Unity acceptance.

## Inspection and concrete findings

1. **Distinct source scope and actual grants.** `Laboratory/Model/SourceCampfireInvocation.cs:13` enables the feature only after a fresh source Consecration policy and binds a distinct wire121 fingerprint. `CampfireSourceScenario.cs:25`, `:78`, `:90` and `:173` add the new factory, source-owned envelope, one admitted command and discovery branch. `Runtime/Core/CampfireInvocationProfile.cs:13` requires actual source-valid Cleric Invocation, Attunement and Radiance grants. Its validation at `:63` rejects legacy Bishop entry, ConnectedClericCasting, CastingStrain and CastingActivities in this profile. This does not manufacture historical acquisition or a spell-casting capability.

2. **Request shape and recipient election are bounded.** `Runtime/Core/DivineInvocationRecords.cs:16` accepts one to three distinct valid recipient IDs, canonicalizes them by ordinal ID, and constrains an optional named Frightened/Poisoned cure to one of those recipients. `CampfireInvocationProfile.cs:20` binds this DTO to UseDivineInvocation and excludes unrelated payload families, outer targets and coordinates. The payload carries choices, not grants, payment or healing amounts.

3. **Actual own turn, Action and finite current resources precede resolution.** `SourceCampfireInvocation.cs:27–97` checks the real selected profile, source grants, actual calendar/encounter/current interval and processed owner start, Cleric4, pending decisions, condition boundaries, Action permission/unspent Action, stationary access, current RP and authored Conviction, named recharge and retained history capacity. Each recipient must be living, in the actual encounter and allied; range, perception, the accepted observation-enabled line-of-effect gate, and unsupported interactions are checked. No free resource funding or turn creation occurs.

4. **Payment and one shared actual roll match the source.** `SourceCampfireInvocation.cs:100–133` resolves only after the same native guard, derives the actual WIS modifier (four for this immutable source build), makes one d8 draw, pays one Action, 3 RP and 2 Conviction, and independently applies each recipient's normal healing potential and cap. It records the same draw/state transition for all recipients, then updates recharge and settles the separate cure/Mercy chain. `SourceInvocationRecords.cs:42–63` checks each retained use's actual costs, recipients and RNG provenance. This agrees with `authority/cleric/cleric.md:470–478` and the shared-pulse rule in `authority/class-rules/CLASS_PLAYTEST_RULES.md:33`.

5. **Vent is honest about its producer limit.** `SourceInvocationRecords.cs:29–31` retains before/after and actual floor-zero vent. `:70–92` explicitly starts source Dissonance at zero and derives it from paid Invocation history. The native guard rejects another Invocation in the same calendar/own turn (`SourceCampfireInvocation.cs:64`), and validation ties sequential balances, uses and actual recharge starts (`CampfireInvocationProfile.cs:73–117`). This is valid zero-floor evidence under the concurrence. It is not a newly established positive-Dissonance gameplay producer; detached 3-to-2 controls must retain that label. The class vent rule at `cleric.md:28` does not authorize creating legacy casting strain in this source profile.

6. **Cure remains Invocation's own independent consumer.** `SourceInvocationRules.cs:18–51` checks the staged paid use against source ownership, current Action/resources/RNG/recipient base outcomes and recharge. `:54–60` does not require positive HP gain for the optional cure. `:63–86` performs the named cure after all base recipient healing, then passes each original base gain to Mercy. `SourceQualifiedConditionCure.cs:54–59` creates an internal source-qualified cure context from the actual use; external payload cannot choose its authority or source. Ground and the Rite-only Radiance/Faith healing riders are not called. The detailed Mercy ledger and persistence replay receive separate review; this inspection confirms the native producer boundary feeding them.

7. **Current authority still precedes duplicate recognition.** `Runtime/Core/Simulation.cs:1396–1398` routes the source payload validation and checks control of every elected recipient. Actor control is also in the same preflight. `:1642–1657`, `:1667–1670` and `:1687–1691` apply that authority preflight before looking up a same-principal matching receipt and returning Duplicate. Revoked recipient rights therefore cannot be bypassed by an otherwise exact old request. No new observer grant is introduced by the Invocation dispatch.

8. **Query, native assessment and discovery share the selected rules.** `SharedDivineInvocation.cs:34–36` routes source eligibility to the new guard, and `:83–85` routes actual resolution separately. `SharedWorldRangedCombat.cs:330–334` exposes Action 1/RP 3/Conviction 2 costs. `CampfireSourceScenario.cs:173–174` and `SourceCampfireInvocation.cs:137–157` enumerate all fourteen nonempty subsets of at most three members of the actual four-person party, with optional per-recipient cure elections, using the same pure eligibility function. IDs are deterministic within a revision. These paths have no payment, resolver, reservation, RNG mutation or fabricated receipt; final authority checks remain in the owning Core query path. This is bounded source-profile discovery, not a claim of new generic INT-05 catalog coverage.

## Limits retained

This was static inspection of extracted actual source and selected evidence. No compiler, test executable, Unity Editor, player, save replay or submitted reproduction script was run by this reviewer. The final packet's reported focused/compatibility/five-path results are not fresh execution claims here. Hashes below identify the bytes read; this component report does not independently certify every packet member, all compiler inputs or the entire Git bundle.

No whole-class, full fight, production, broader engine or Unity completion follows. Positive named cure, positive vent, arranged Corrupted and same-turn cross-producer controls remain component evidence where declared; genuine Thief preparation → poison → actual Cleric cure is still required before full-fight qualification. The current floor does not establish a genuine beyond-30ft route. Previous accepted melee, Sniper, TAC-10, INT-05 and source profiles remain accepted within their original scopes. Next Paladin selection/source work was outside this delegated inspection.

## Raw SHA256 pins

Paths are relative to the extracted packet. Hashes cover complete raw bytes, without newline normalization.

| Inspected input | SHA256 |
| --- | --- |
| `evidence/MODULE_DEFINITION.md` | `a2de73de3dc2ad95e4806c571f3a85f0c42f67e9b89c902c4f4ebafd2ec531a9` |
| `evidence/GPT_SOURCE_API_CONCURRENCE.json` | `14728c8147d63da03f22d4c4cbc0e4dcaccc2e153c9eb05a3fa26a7ebafdac25` |
| `evidence/README.md` | `bb21e92b45bc7ff24b7327d5ee8c0708ca8166c4393f4cc67bb781aa674974c1` |
| `authority/cleric/cleric.md` | `c64b2ca4db24a79d4f6e65f131cd99f8fb33a69d7b3e4008c51e32b014b249d9` |
| `authority/class-rules/CLASS_PLAYTEST_RULES.md` | `adb2f4752b45dc70ce792a675bb30dda362aab5056588061bcde3ba31c4c8a81` |
| `source/com.decennium.foundation/Laboratory/Model/SourceCampfireInvocation.cs` | `3c3c6febd0853d19c72224b08c6401c3ae5e1cd952b0fd8f0181b0749588dedb` |
| `source/com.decennium.foundation/Laboratory/Model/SourceInvocationRules.cs` | `1e54cd09e240951c55178916e95b833aff8dcdf67a4afb5b11fd3d242108f8a0` |
| `source/com.decennium.foundation/Laboratory/Model/SourceQualifiedConditionCure.cs` | `c14268b05364107c6652402ce782612f067f3930de4e37c31ae59cd62f4093ce` |
| `source/com.decennium.foundation/Laboratory/Model/CampfireSourceScenario.cs` | `2a5aeec705f360e12ca41654685dd6b1046b86e7233ba68ea37e3f03c1addbf9` |
| `source/com.decennium.foundation/Laboratory/Model/SharedDivineInvocation.cs` | `f0269f9edee1c2bb62a0b0ae5e0a58b1754ce96b3f2d43d65453835e8246e0f9` |
| `source/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs` | `2db8ee7c68a0cbdb3829f4a6e242049c635e77ee09e1e0fd3915444913ee109a` |
| `source/com.decennium.foundation/Laboratory/Model/SharedCommandAssessmentV1.cs` | `5102466ac4efc2329c25de1521be32a55003982d02bfb816989e48d1dc31fca6` |
| `source/com.decennium.foundation/Runtime/Core/CampfireInvocationProfile.cs` | `f16044adc4dd7fed4ce48caf157eb9cc667e1194c1af593ccce01cf7911cdd97` |
| `source/com.decennium.foundation/Runtime/Core/SourceInvocationRecords.cs` | `2c4896ac7d179b7b673ccf7999471330018e4559b3c32ca73a67373495cbdcb8` |
| `source/com.decennium.foundation/Runtime/Core/DivineInvocationRecords.cs` | `ab736b10acaf4eed2cf704fa44ed49b0a3111d23691608d064a124560a46d7ae` |
| `source/com.decennium.foundation/Runtime/Core/Simulation.cs` | `511d1ba0cb42801443034190f3e12a2067673ce264d81443ffa8ebfb94931662` |
