# Merciful Smite effect audit

Candidate: `c31870916b2f1aba9b601805fe55840341edb688`.

Disposition for this delegated scope: **no concrete effect/composition blocker found**. This is independent source and retained-evidence inspection, not fresh execution and not the overall module verdict. I did not modify implementation, execute C#, invoke native gameplay tests, run Unity, or reproduce the reported build.

The controlling bounded completion is the packet's `GPT_COMPOSITION_CONCURRENCE.json` (`c0238e2e-a8f1-580f-a6c8-5274090da19c`) and `MODULE_DEFINITION.md`. Weapon-first component allocation and mandatory full positive-pool allocation are explicit completions, not claims that the older class text specified those details. Earlier accepted healing, melee, TAC-10 and INT-05 qualification is not reopened by this audit.

## Inspected implementation

All C# locations below are relative to `source/com.decennium.foundation/` in this exact packet.

| Obligation | Actual inspected implementation | Finding |
| --- | --- | --- |
| Actual hit before the elective resource expenditure | `Laboratory/Model/TestOnlyClubAttackPolicy.cs:392–419` computes the hit once and creates the offer before damage dice. `SourceCampfireSmite.cs:26–35,65–94` restricts the offer to the actual owner, current regular turn, funding and unused actual round, then records and pays the elected amount. | No fabricated second attack, early damage, additional Action/Reaction or off-turn level-7 permission found. |
| Retained weapon and target checkpoint | `TestOnlyClubAttackPolicy.cs:424–444` joins the actual physical source, custody/grip, target life and RNG before resuming. `SourceSmiteDamageRules.cs:14–25` requires actual offer membership, source ownership, turn/calendar/time, same candidate election, payment and pre-event HP/tempHP. | The attack is resumed, not freshly selected or rerolled. |
| Correct Smite dice | `SourceSmiteDamageRules.cs:26–31` uses 1d6 for 1 RP, 2d8 for 2 RP, and doubles only the number of dice on the retained critical. `SourceSmiteRecords.cs:129–148` validates count/range and the exact retained dice stream. | Dice are separate from the existing physical weapon provenance and retained after the weapon draw. |
| One generic flat-DR budget | `SourceSmiteDamageRules.cs:32–44` obtains the actual applicable generic reduction once, spends it weapon first, and passes already-reduced components to the typed resolver. `SourceSmiteRecords.cs:141–145` enforces `min(raw,max(genericRemaining,typeDR))`, decrementing the generic budget once. | No summing of overlapping generic/type DR, no per-component refresh, and no reallocation after immunity. The actual roster has no type-specific physical/radiant DR; live records use 0/0 and `CampfireSmiteProfile.cs:121` rejects invented nonzero type DR. |
| Independent typed resistance/immunity | `SharedTypedDamage.cs:41–57` retains each component's actual creature/condition provenance. `TypedDamageRecords.cs:30–31` applies immunity, otherwise one resistance halving, after flat reduction. | Defenses remain per type; the generic budget has already been consumed regardless of the later immunity result. |
| One combined life event | `TestOnlyClubAttackPolicy.cs:483–503` supplies the full sum of post-defense weapon and radiant damage to one `AuraOfFaithRules.Damage` call. `:561–579` reuses the same retained damage and effect seed for actual pending KO resolution. | No intermediate weapon-only death, second Wound save, second attack or pre-KO allocation found. Full uncapped combined damage remains available for native Instant Death/Wound determination. |
| Finalized actual radiant credit | `SourceSmiteDamageRules.cs:47–54` waits for the completed event and takes `TemporaryAbsorbed` plus `NormalHpLost`. `SourceSmiteRecords.cs:112–123` gives weapon the first finite actual credit, radiant only the remainder, and sets `min(3,actualRadiant/2)`. `PlaytestLife.cs:135–152,163–182` calculates normal HP loss before fatal-Wound state assignment. | Neither raw overkill nor final HP state assignment inflates healing. Actual temporary HP absorbed is included. Pending KO remains unsettled and has no pool. |
| Full elected finite pool | `SourceSmiteRecords.cs:16–34` limits distinct, positive, whole shares to at most three recipients. `SourceSmiteHealingRules.cs:34–44` requires a nonempty election totaling the exact actual pool and actual current recipient eligibility. | No partial/empty voluntary allocation, automatic redistribution or RP refund. Full-HP caps may waste shares. |
| Actual recipient evaluation | `SourceSmiteHealingRules.cs:12–28` checks actual living classification, ally relationship, exact 10-foot geometry and the existing observer gate. Missing required classification throws. `SourceCampfireSmite.cs:126–135` recognizes the no-recipient completion only from actual eligibility across the actor set, not an authority-filtered list. | Missing authority or a technical read/classification error does not silently become no legal recipient. Zero budget has no pending allocation through `CampfireSmiteProfile.cs:21–24`. |
| Primary healing and separate Mercy | `SourceSmiteHealingRules.cs:45–56` settles each elected primary amount through current healing restrictions/caps, records it, then calls Mercy for the actual recipient rows. `:60–74` validates the producer/recipient/paid-damage join. `SourceMercyRules.cs:109–128` requires original positive actual gain and the existing shared allowance, then separately resolves fixed 1. | Corrupted/caps apply independently. Zero primary gain does not trigger Mercy. A qualified fixed Mercy rider consumes the allowance even when its own gain is zero. No Rite/Ground/Radiance/Faith healing rider or recursive Mercy producer is invoked. |
| Shared allowance and persisted producer | `SourceMercyRules.cs:74–79` keys the same existing owner/source/recipient/calendar/round allowance. `CampfireSmiteProfile.cs:40–47` checks exact actual allocation revision/time/recipient original gain and the primary-to-Mercy HP boundary. | Smite does not obtain a separate same-round allowance, and the contribution is not relabeled as another healing family. |

The record validators also join the original hit to the actual command, source weapon, calendar/round and target (`CampfireSmiteProfile.cs:80–124`), enforce one paid election per round (`:126–129`), full pool and completed damage (`:130–158`). These checks are not represented here as a substitute for the parent's full persistence/replay audit.

## Retained tests inspected

I read all four new Smite test files. Their assertions substantiate the bounded claims rather than merely checking constructor acceptance.

- `CampfireSmiteCases.cs:87–112` exercises actual normal/critical hits and decline/1-RP/2-RP elections, exact weapon and radiant dice, prior Action payment, finite RP, unchanged other pools, full-HP zero primary healing, and exact retry.
- `CampfireSmiteCases.cs:115–144` checks native query/assessment/discovery parity, actor/inventory and recipient authorization, rejected empty/partial/enemy allocation, complete distinct full-pool discovery, retry/conflict and strict restore.
- `CampfireSmiteContinuationCases.cs:29–82` earns injury, spends a total three-point pool across three recipients, distinguishes a zero-gain full-HP recipient, observes two separate fixed Mercy gains, then uses a genuine later Cleric Rite without refreshing the already-used round allowance. A later critical creates a capped positive primary and a separately capped-zero consumed Mercy. The same actual command list is used for five complete modes and later unfunded combat.
- `CampfireSmiteContinuationCases.cs:84–118` establishes that the physical weapon component alone does not cross zero, then produces a genuine combined pending KO, strict restoration, both native Stable/Dead outcomes, unchanged dice and the actual dropped hammer, followed by full allocation.
- `CampfireSmiteContinuationCases.cs:120–138` earns a one-radiant zero-pool hit and a genuine off-turn OA exclusion, without claiming another eligible same-round Action.
- `CampfireSmiteMechanicalCases.cs:14–53` explicitly labels constructor-level generic/type-DR overlap, cross-component generic budget, resistance/immunity, tempHP, overkill/prevention counters and arranged Corrupted as mechanical controls. It verifies the exact max-not-sum DR interpretation and separate halving of primary versus fixed Mercy. This is not newly earned creature defense or condition gameplay.
- `CampfireSmiteIntegrityCases.cs:14–64` contains actual-state-derived negative controls for removed offer, changed round, missing/refunded/wrong RP payment, duplicate election, deletion of the actual nested radiant record, partial/removed allocation, erased Mercy and producer relabeling. Its helper rejects no-op mutations. The actual older factory loops remain separately identified.

The retained `README.md` and `QUALIFICATION_SUMMARY.json` report seven focused and twenty disjoint affected compatibility passes on `run-20261204T050633808Z-7546f5e1`, plus five complete 80-command paths and byte-equal older saves. I inspected their relationship to these assertions but did not execute them or independently count every raw terminal/artifact in this delegated audit.

## Inspection limits and carried gaps

No positive live source-123 physical/radiant type-defense, tempHP or Corrupted producer is established by the inspected controls. Fatal-Wound assignment exclusion is source-inspected through the native counters, not a newly executed Smite fatal-Wound witness. The source supports the genuinely-no-legal-recipient completion, but the inspected focused cases do not earn that branch; the current conscious Paladin can generally select self. The actual fixed roster does not supply a second eligible same-round Paladin attack, so once-round evidence remains exact ledger/negative controls plus real consumed-offer and off-turn exclusions. These are limits, not grounds to invent new actors, defenses, Actions or conditions for this increment.

This audit does not claim all-profile qualification, all public surfaces, full encounter, Blessing, poison-to-cure producer, initiative/ambush, history capacity, Unity or whole-class completion. It does not independently certify archive/Git/source-DLL publication binding; parent reviewers handle those scopes. No concrete source/effect defect requiring a correction was found in the inspected bounded implementation.

## Raw-byte pins

SHA256 values below were freshly calculated from the packet files as read. They identify this audit's inputs; they do not assert a new build or execution.

| Packet path | SHA256 |
| --- | --- |
| `evidence/MODULE_DEFINITION.md` | `dc1ccb01aca06c1eab7dc4071779f2ce802c61f22697c4867d8c587573414d4e` |
| `evidence/GPT_COMPOSITION_CONCURRENCE.json` | `c7e709e7f596b37eb4c098a6bc1482dd0f2d40b57844fa95e3716ede5be324bf` |
| `evidence/README.md` | `5955e28faa81436d604f40cd5130b0fa0e29cec164c50e37442aa80b70348137` |
| `evidence/QUALIFICATION_SUMMARY.json` | `c433058aa385b062756ea58d39b77034679f2a93d82cf51c2b4ae1a864b6d5af` |
| `source/com.decennium.foundation/Laboratory/Model/SourceSmiteDamageRules.cs` | `5d2393f3f5cab20202a6a015f8898cf9afef619cc88967381e7ca942aeeddb5a` |
| `source/com.decennium.foundation/Laboratory/Model/SourceSmiteHealingRules.cs` | `ee01e8f51336989e50ca9cff32cb2a31e0d5a8287d15c3a572454b4f21f409bc` |
| `source/com.decennium.foundation/Laboratory/Model/SourceCampfireSmite.cs` | `61e5838a00227e35e9d7d6a7e745b5716ce2096cf5e88b1de7ec03dbb98aeead` |
| `source/com.decennium.foundation/Laboratory/Model/SourceMercyRules.cs` | `32ab688c04e3116aa72b17a61136108e693f6dacc01515201c796882a9aa6a9e` |
| `source/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs` | `25ac7ac66872d3b73ff500b4aee85fafa06d6d74eead7156e83094d54a4e9e0e` |
| `source/com.decennium.foundation/Laboratory/Model/PlaytestLife.cs` | `2657098b9c3590409e113b9f46510d9ca13611bab353e2f390dc0a81f9c10dfe` |
| `source/com.decennium.foundation/Laboratory/Model/SharedTypedDamage.cs` | `1f93df0145e69706ef7f6c7a0b93319551b00c34b1835ab9e7180b3c24cfe7ae` |
| `source/com.decennium.foundation/Laboratory/Model/SharedCharacterAdvancement.cs` | `e5b2125b6b4babebd3173185653b5419e95241ee5197c0b71067fc658b7928df` |
| `source/com.decennium.foundation/Runtime/Core/SourceSmiteRecords.cs` | `31c4e9ef14b183fe168cef0fd9bad327ad39f6b281691c984dfe4462d8384383` |
| `source/com.decennium.foundation/Runtime/Core/CampfireSmiteProfile.cs` | `e9a98b0021f77903182a6a8e1ff0bbf35076642dfbb839473e93b20494f29df7` |
| `source/com.decennium.foundation/Runtime/Core/TypedDamageRecords.cs` | `c3d2dcb6c9e2e98eb3e9b9e7b10fea7999bebdc5a00fb6095f9b059603b2a4ce` |
| `source/com.decennium.foundation/Tests/EditMode/CampfireSmiteCases.cs` | `f4d0e26fc89cee446da03a4bc87167f03d626cb01b0a3a39d70fcc98426e4472` |
| `source/com.decennium.foundation/Tests/EditMode/CampfireSmiteContinuationCases.cs` | `605f222195b349e83c78b8acc6048df57094e867c6dd8453a9d3b1636338b355` |
| `source/com.decennium.foundation/Tests/EditMode/CampfireSmiteMechanicalCases.cs` | `7a874ee3bb8d2a041997b5737d2cca2d4af86c1f3aea4cc5e635e6d3583b2607` |
| `source/com.decennium.foundation/Tests/EditMode/CampfireSmiteIntegrityCases.cs` | `aec4d00a8d45ff833e22ede9073c2b8339da143c5056dc53286f8ce1b21cd971` |
