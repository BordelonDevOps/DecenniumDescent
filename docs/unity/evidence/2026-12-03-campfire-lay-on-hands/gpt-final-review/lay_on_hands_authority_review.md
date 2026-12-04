# Campfire Lay on Hands: native admission and authority review

Candidate: `56b1207120a2ab95647406ce339bbb467d756b9a`.
Published prerequisite: `211501602a37cbb6254b6c1e28435fd70eefb642`.
Source/API concurrence: `d87e935d-d6dd-577c-a9a3-335d3b59ac40`.
Physical-touch concurrence: `fa469cc9-05aa-5ea3-a29d-90f7a3e2bec3`.

**Disposition: no confirmed blocker in the inspected native admission, actual body/free-hand/touch, current authority, payment, query/discovery, living-creature eligibility and unavailable-disease boundary.** This component report feeds the parent final review; it does not independently accept full Campfire, Unity or every persistence/effect implementation.

## Source and implementation findings

1. **Source scope remains bounded to the actual grant and finite pool.** `Runtime/Core/CampfireLayOnHandsProfile.cs:13–16` requires the selected profile and actual source-valid automatic Paladin Lay on Hands grant. Validation at `:41–58` requires actual Paladin4, source binding, separate authored pool maximum/initial20 and the exact revision-zero funding allocation. `Laboratory/Model/SourceCampfireLayOnHands.cs:14–22` uses a fresh Invocation successor with a distinct wire122 fingerprint; `CampfireSourceScenario.cs:27–28`, `:82` and `:95` add the new factory/envelope/command without enabling other selected Paladin mechanics. This matches `authority/paladin/paladin.md:22`, `:98–106` and the supplemental resource reference's ordinary versus cleansing cost distinction.

2. **Body and free equipment hand are checked separately, before payment.** The native guard at `SourceCampfireLayOnHands.cs:45–51` requires processed condition boundaries, `CapableWorker`, actual Action permissions, unspent Action and `SourceMeleeFreeHands >= 1`. `TestOnlySharedWorldPolicy.cs:345–351` derives condition/life/strain/surprise permissions; `:362–368` excludes incapable life, strain incapacitation, Unaware, Incapacitated and Immobile bodies. `SourceMeleeWeaponHandling.cs:42–54` separately subtracts actually held melee grips, crossbow grips, other held equipment and worn shields. It does not add the Shield Trained crossbow exception back as a healing hand. Thus the new guard does not mistake vacant equipment space alone for bodily eligibility. No automatic stow, focus, spell component or added Action is introduced.

3. **The same actual touch gate applies to healing and cleansing.** `SourceCampfireLayOnHands.cs:52–70` checks stationary actor/target and contact within5ft, with self allowed, existing perception and observation-enabled line of effect. Both ordinary and5-point modes pass through this shared gate before any resolver mutation. The existing exposed-calibration distinction is preserved; no unconditional new wall/obstruction predicate is substituted. Equipment state is established by existing native handling, not altered by this ability.

4. **Living creature is not silently narrowed to ally.** `SourceCampfireLayOnHands.cs:60–70` checks actual target actor/life, not Dead, encounter membership and source creature living classification; it does not call `IsAlly`. Mercy eligibility remains its separately accepted ally/owner predicate (`SourceMercyRules.cs:13–25`). The retained native test `CampfireLayOnHandsCases.cs:133–149` explicitly constructs host authority for the actual living enemy, queries/discovers/commits healing, restores and revokes recipient control for retry; I inspected that test code but did not execute it. This agrees with the source/API concurrence, rather than importing Rite's ally-only restriction.

5. **Current caster and target authority precede receipt recognition.** `Runtime/Core/Simulation.cs:1373–1376` validates the new payload and requires current authority over its target. Caster control remains in the same authority preflight at `:1501`. The preflight is called before same-principal receipt lookup/duplicate return (`:1650–1666`, `:1696–1700`); recipient rights cannot be regained merely by replaying a paid command. No new public observing grant or source-declared authority is minted. Historical actor-role validation remains separate from current recipient authorization.

6. **Payments and healing are exactly separated.** `SourceLayOnHandsRecords.cs:15–18` restricts Heal to elected1–4 points and either alternate election to exactly5. Native resolution at `SourceCampfireLayOnHands.cs:91–113` repeats eligibility, pays one Action and the full elected pool amount, then only the Heal branch applies normal condition-adjusted healing and native life recovery. Payment is independent of cap/actual gain; there is no RP charge, RNG draw, spell Dissonance, refill, Wound removal or resurrection. `SourceLayOnHandsUse` explicitly retains unchanged RNG/zero consumed words (`SourceLayOnHandsRecords.cs:37–49`). Pool chronology and exact receipt coverage are checked by `CampfireLayOnHandsProfile.cs:59–87`.

7. **Poison cleansing has its own paid producer, no HP/Mercy side effect.** `SourceLayOnHandsRules.cs:18–39` checks actual source owner, command/target/time/turn, paid Action/pool, unchanged RNG and base effect checkpoint. `:49–75` permits only the actual5-point Poisoned producer and present generic-curable components. `SourceQualifiedConditionCure.cs:62–67` supplies the internal source-qualified context. Only Heal calls `SourceMercyRules.HealAfterLayOnHands`; cure-only execution never supplies an HP-healing trigger (`SourceLayOnHandsRules.cs:57–64`). Mercy still requires original positive actual recovery, then its independent eligibility; the shared ledger receives the new typed producer without a new allowance. The detailed ledger/replay audit is handled separately.

8. **Unsupported disease remains explicit and non-executing.** A DiseaseSave choice can be represented, but `SourceCampfireLayOnHands.cs:34–35` returns `LayOnHandsDiseaseSaveSourceUnavailable` before turn/payment/effect resolution. `SourceLayOnHandsRecords.cs:59` forbids a committed DiseaseSave use record. There is no invented disease application, DC, save roll or Poisoned substitute. Discovery intentionally emits supported Heal amounts and the separate Poisoned election, not an executable DiseaseSave option.

9. **Read surfaces use the actual guard and real cost.** The native assessment switch selects `SourceLayOnHandsConstraintV1` (`SharedCommandAssessmentV1.cs:301`); source Query goes through its existing opening and selected-initial gates (`CampfireSourceScenario.cs:102–110`) and adds exactly Action1 plus the elected points (`SharedWorldRangedCombat.cs:335–337`). Direct query reports the same cost (`SourceCampfireLayOnHands.cs:116–120`). Discovery first requires control of the requesting actor, then enumerates actual currently controlled actors in ordinal order and supported elections with the same pure guard (`SharedWorldRangedCombat.cs:155–158`, `SourceCampfireLayOnHands.cs:123–135`). This covers independently authorized nonallies rather than hardcoding party recipients. These functions do not resolve, spend, alter equipment, draw RNG or create receipts. Finite retained-record/condition/Mercy capacity refusals remain explicit.

## Inspection limits

This was static inspection of the extracted actual candidate diff/source, the source/API and touch decisions, selected original authority and retained tests/evidence. No C# compilation, game execution, Unity operation, submitted script, save decode/replay or regression test was run by this reviewer. Retained test results are reported evidence, not fresh execution here. The parent reviewer separately handles command wire/parser correctness, complete packet/source binding verification and the integrated final verdict; this component report does not claim exhaustive review of all698 source inputs.

The described no-blocker finding is limited to this native scope. Mechanical Poisoned/Corrupted/Dead controls remain unearned component evidence. Genuine Thief preparation → poison → actual Cleric cure remains required before full-fight qualification; Paladin cleansing cannot replace that witness. Unsupported disease, remaining selected Paladin mechanics, encounter/initiative/awareness/Prepared Ground/history/outcome/full-fight and Unity remain open as declared. Existing accepted source, melee, TAC-10, Sniper and INT-05 qualifications are not reopened or promoted by this review.

## Raw inspected-input SHA256 pins

Complete raw bytes, without newline normalization. Paths are relative to the extracted packet.

| Input | SHA256 |
| --- | --- |
| `evidence/MODULE_DEFINITION.md` | `79f275f35ac87744f0cbbde6c4e63a1f73c39caa48aaa7aa1b268477e34b4186` |
| `evidence/GPT_SOURCE_API_CONCURRENCE.json` | `406e007c11cfd1914ca88ac9272aa31dbbd4df06d915e50b8df8f756e655d04a` |
| `evidence/GPT_TOUCH_CONCURRENCE.json` | `9e6440c7ea7e365572a002e55c71d97adabfd015b8566d3f46c5e09590cd3bac` |
| `evidence/README.md` | `e541c5f67ddc3fcec07c4ef46385a40ca849f0170206870cbddef5d29bfbf520` |
| `authority/paladin/paladin.md` | `8a38c2bcbf982575ea7e7464794b7fcd8be5caa3b732f56d7cda4b8b2ed3825c` |
| `supplemental-authority/class-resource-reference/CLASS_RESOURCE_REFERENCE.md` | `9b926a9e07c60ba579edb6b1ffbbbcbeac969e93fb4f8e446621544e988e4b9e` |
| `source/com.decennium.foundation/Laboratory/Model/SourceCampfireLayOnHands.cs` | `abf096950ffc9449ccb09e36a185835a58edbb59892c7393c647f3ac52a680f6` |
| `source/com.decennium.foundation/Laboratory/Model/SourceLayOnHandsRules.cs` | `ee401315d31ec0745749d30ee389080877310cbb0c648fc80c83b8dfe599c0da` |
| `source/com.decennium.foundation/Laboratory/Model/SourceQualifiedConditionCure.cs` | `b7c9d47ae0c6d9d226ddf2f984b48a34752b81a8381744f04790e2cf201a5b61` |
| `source/com.decennium.foundation/Laboratory/Model/SourceMercyRules.cs` | `11ee92057876118e06ade6d2033530dbadd6e87288b6cd3e81eb9a6e1513eadf` |
| `source/com.decennium.foundation/Laboratory/Model/SourceMeleeWeaponHandling.cs` | `8304946ab3c9b8df3715268fc85c8baf0e9e4e7c3551412f86269f9c141efa60` |
| `source/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs` | `41b7f84262a87f57e61667b08517761c130c3f15b9c681c48829efb5bd09ea18` |
| `source/com.decennium.foundation/Laboratory/Model/CampfireSourceScenario.cs` | `3c4f7c92a1c35e83eea53c77a33eb5d893379cba4eca673ddaeb78b5e3eafa8d` |
| `source/com.decennium.foundation/Laboratory/Model/SharedWorldRangedCombat.cs` | `71f851c0f58a3e0e6d06a2631533414844df36ae780d59492849dd14623f5cc1` |
| `source/com.decennium.foundation/Laboratory/Model/SharedCommandAssessmentV1.cs` | `20c4db36033268aee6eefa12f89a6218e35bf87a4420c879c46e971a8750069e` |
| `source/com.decennium.foundation/Runtime/Core/CampfireLayOnHandsProfile.cs` | `aa15160c437b46db91e674f1f004e54b4f7fcb203ac3a8a27117ccaf3f4a4e2d` |
| `source/com.decennium.foundation/Runtime/Core/SourceLayOnHandsRecords.cs` | `ca71e2f9146d15589bb7e45ffb39d73b6970a9b2a138c62817d293779406b6bf` |
| `source/com.decennium.foundation/Runtime/Core/Simulation.cs` | `872a6bb5ec8f0968b0b92a33e723733f8b78dcb21541253c0bb238ed90f2891f` |
| `source/com.decennium.foundation/Tests/EditMode/CampfireLayOnHandsCases.cs` | `dead2206437c435df76753d63c9879b08e79aa849783b236ade4f88bd891db97` |
