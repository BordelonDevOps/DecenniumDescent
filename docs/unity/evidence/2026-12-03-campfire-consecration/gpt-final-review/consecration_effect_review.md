# Campfire Consecrate/Ground effect review

Runtime/evidence candidate: `c5bb920d5edcafc000ba6b642ce4b7049c0e93a4`; packaging head supplied as `ecdac531c9…`; prerequisite `0c7e1b22ff6c8d1597c7922dae88a673cdc1108d`.

**Disposition: NO_CONFIRMED_BLOCKER_IN_REVIEWED_EFFECT_SCOPE.** This is an independent static source component of the root final review. I did not author or edit the candidate, compile or execute it, or replay saves. Scope is the new source-owned terrain and Ground settlement, shared hooks, fixed geometry/classification, original expiry and immediate healing predecessor chain. Broader authority/persistence/evidence integrity is separately reviewed by the root/team.

## Source and accepted allocation

I read the packet's module definition, retained source/API concurrence `e82e9e9b-26fc-5c49-97ce-2e5d3f51fd4f`, README, current raw source/diff, and the pinned Cleric Consecrate/Ground cards and shared class rules. The exact allocation permits current initiative-only genuine creation/Ground/expiry/recast and explicitly mechanical active replacement/Undead controls plus older separately identified witnesses. It does not require fabricating a current-profile producer for those two branches.

## Inspected implementation

- **Creation and payment:** `SourceCampfireConsecration.cs:27–68` requires the actual granted Cleric4, its live regular turn, no pending choices, action eligibility, remaining RP, recharge0, supported perceived center/range and applicable line of effect. `:71–90` calculates the original third-future-owner-start deadline before payment, records the source/calendar/center, pays one Action and2RP, and creates recharge3 without drawing RNG or granting a rest/refill. The resolver's replacement branch distinguishes already-expired zones from an active same-owner zone; it preserves the original old deadline.
- **Fixed geometry:** `SourceConsecrationRules.cs:15–34` uses actual supported floor and observation-enabled checks. Membership is inclusive Chebyshev3 cells/15ft around the immutable center, not the owner's current position. Existing exposed calibration remains exposed; the movement-blocked square is not silently made opaque. Perception is required to create terrain, but ongoing membership does not import an aura's conscious-owner restriction.
- **Ground source and paid trigger:** `SourceConsecrationRules.cs:65–104` requires positive original Rite gain, source-owned Ground grant, qualified living recipient and the creator's own active zone. The trigger validates the actual staged Rite's command/revision/time/actor/target, original source, Action and2RP, RNG and exact base HP before adding the separate S1 recovery. Current creator consciousness/death is intentionally absent from terrain/Ground ownership. This is not permission for a dead actor to initiate a Rite; that admission remains independently blocked.
- **Ordering, caps and causality:** unchanged `SharedResonance.cs:169–197` pays/records base Rite, calls Ground, then the source Radiance/Faith/Mercy aggregator. Ground applies shared `HealingPotential(1)` and `PlaytestLife.Heal` once, with no additional draw/payment or recursive trigger. `ConsecrationRecords.cs:189–207` now routes the selected120 intermediate lookup to `CampfireConsecrationProfile.AfterGround`. The latter (`:26–41`) binds the exact Rite, same-owner zone, active historical time, original baseHP, current selected grant and retained target position. Updated `CampfireHealingProfile.cs:117–144,169–173` uses this real intermediate for Radiance/Faith/Mercy predecessor validation. Original baseHP still retains its original meaning. The existing cure factory (`SourceHealingClassRules.cs:63–80`) validates actual HP against that Ground result before Radiance's separate recovery/cure; downstream zero-gain/cure and Corrupted behavior remains intact.
- **Expiry before admission/recharge:** `SourceConsecrationRules.cs:107–114` supplies the original active deadline and records Expiry at that exact time. Existing `TestOnlySharedWorldPolicy.cs:531,742–759` visits the deadline and expires terrain before regular-start refresh processing. `SharedCharacterAdvancement.cs:222–276` ticks named recharge from actual owner starts without a consciousness check. `CampfireConsecrationProfile.cs:60–98,108–116` validates original calendar/deadline and the real third future owner Start, enforces recharge cadence, and permits supported current-profile recast only after Expiry. It rejects invented current120 active replacement campaign histories.
- **Typed attacker contribution:** `SourceConsecrationRules.cs:37–55` requires known actual creature classification or the exact known source-PC origin; it never treats arbitrary missing classification as Humanoid. Undead receive one flat−1 only while in active terrain, with no summed overlap. Current four PCs and six Deep Dwarves correctly contribute0. Shared actual melee and ranged attack calculations already call the routed helper (`TestOnlyClubAttackPolicy.cs:405–415`; `SharedWorldRangedCombat.cs:837–838,927–932`), and retain their actual resulting modifier. `RecordAttack` deliberately does not manufacture a legacy Ferry-specific audit record. A distinct source terrain contribution audit is not present; current genuine actors only establish zero contribution, while the positive control is explicitly mechanical and not a new supported Undead campaign claim.
- **Old profile separation:** new shared routing branches are selected by `CampfireConsecrationProfile.IsSelected`. Existing legacy terrain fields and effect branches remain in place. The new healing predecessor lookup falls back to the prior base result for profiles without new Ground. This is a scoped source inspection, not a fresh execution claim that old save bytes round-trip.

## Evidence inspected and limits

I read the finite genuine-path assertions in `CampfireConsecrationCases.cs`, including actual positive/capped/zero-base healing, fixed15ft/20ft membership, creator movement, non-Undead attacks, recharge3→2→1→0 and tied expiry/recast. I read the mechanical replacement/Undead and capped-cure/Corrupted assertions in `CampfireConsecrationMechanicalCases.cs`. They explicitly override component inputs without claiming supported120 save histories. I did not execute any of those tests, verify their terminal reports, or independently replay the older115/116 witnesses.

Current source-built outside-initiative creation, active replacement campaign, genuine Undead attacker, genuine named-condition producer/cure, Invocation, Paladin consumers, complete fight and Unity remain open. No source or qualification waiver is inferred. The README has visible arrow/dash encoding damage; this does not change the inspected native semantics or constitute a runtime blocker.

## Raw inspected source pins

SHA256 below is over raw extracted bytes without normalization; paths are relative to `source/com.decennium.foundation`.

| File | SHA256 |
|---|---|
| `Laboratory/Model/SourceConsecrationRules.cs` | `38668b2a6631e433831b43560cc6bb4c14940aae9f672e8b7a101914ba1f629f` |
| `Laboratory/Model/SourceCampfireConsecration.cs` | `def01ee97aaf95b8b412e5aa7314edebb43bd8b685d98ad06930bab435c70231` |
| `Laboratory/Model/SharedConsecration.cs` | `33099cd04343d6dcf3edd9ed63efd11a3101f09725984bbe81447a295adbf9e4` |
| `Laboratory/Model/SharedResonance.cs` | `60b0a277087213f9ae2606621a5ed9e252a3219c4a234dcfa066d4548f2e97ef` |
| `Laboratory/Model/SourceHealingClassRules.cs` | `32db51b338d74f073ac11366e29c0ebec3230bd2a5e3791a22e0755a36b8da11` |
| `Laboratory/Model/SourceCampfireHealing.cs` | `cff2e550adb8cec2de187456c5ba6c772e4ab285565a9701e88989065208d2fa` |
| `Laboratory/Model/SharedCharacterAdvancement.cs` | `e5b2125b6b4babebd3173185653b5419e95241ee5197c0b71067fc658b7928df` |
| `Laboratory/Model/TestOnlySharedWorldPolicy.cs` | `17bd65209642cb1aa19d12de707bd79e76e5431c5806342e5aff7ad08d97739f` |
| `Laboratory/Model/TestOnlyClubAttackPolicy.cs` | `57dd7e7b6a32ea3cb5debf5383f6e471c138edb296af5480da0ef6faaa79da39` |
| `Laboratory/Model/SharedWorldRangedCombat.cs` | `1faa22060329a388fd710b283bda523166012e770aa0c342aa6e3d2241dbd194` |
| `Laboratory/Model/SharedDeclaredGeometry.cs` | `67c2073e9807247bf1fefdcf80f47e05b5387a1876ba34e26633a2a4a631ded1` |
| `Runtime/Core/ConsecrationRecords.cs` | `06e72b251184ff3fc239eb8d2c16fa6ddee21541d84d983bbb980670ed10da04` |
| `Runtime/Core/CampfireConsecrationProfile.cs` | `a10378c32cd2adb928a6d234436ead9b647ae806ccbc683dce66cd0b27ba798a` |
| `Runtime/Core/CampfireHealingProfile.cs` | `d2c684ffed447b58074079d3eef5f78804228805f55316afb25fae8dd9c82c06` |
| `Runtime/Core/SourceConsecrationRecords.cs` | `4a995cf218f330450a3665750fca6d22ce02fe5090cfbc10044b395e403013fc` |
| `Tests/EditMode/CampfireConsecrationCases.cs` | `b6836f01a2bd76fa32586f4e676defd58bd0dc09f7486744e8b44a18fdaadcaa` |
| `Tests/EditMode/CampfireConsecrationMechanicalCases.cs` | `5a723c6919b4cbe89174d69aa37531e3c9d5e0336b2b4783153a4baea3f49860` |
