# Campfire Consecrate/Ground Core and persistence review

Runtime/evidence: `c5bb920d5edcafc000ba6b642ce4b7049c0e93a4`; packaging successor: `ecdac531c9` as identified by the parent review task. Prerequisite: published `0c7e1b22ff6c8d1597c7922dae88a673cdc1108d`.

**Disposition: NO_CONFIRMED_BLOCKER_IN_REVIEWED_CORE_PERSISTENCE_SCOPE.** This is an independent static review of the final raw source and relevant retained test implementation, not a fresh compilation, test execution, codec replay, Unity run, or complete-fight verdict. I made no implementation edits and contributed none of the reviewed implementation. Findings apply to the source hashes below.

## Scope and source/API compliance

Read the module definition, recorded response `e82e9e9b-26fc-5c49-97ce-2e5d3f51fd4f`, packet README, actual candidate diff, new Core records/profile/codec, changed predecessor checks, and the relevant existing strict-validation path. The allocation expressly permits mechanical Replacement/Undead controls while preserving older genuine115/116 witnesses under their own identities. No active Replacement may be accepted as a native120 campaign save.

## Inspected conclusions

1. **Additive120 envelope and previous profiles.** `Simulation.cs:401` selects wire120 before119/118/117. `SnapshotCodec.cs:217` appends the new marker/tail only when `CampfireConsecrationProfile.IsSelected`; decoding at480–498 reads the older source tails followed by the120 tail, enforces marker/trailing length, runs validation and verifies derived wire identity. The117–119 write branches acquire no extra bytes. `CampfireHealingProfile.cs:14` explicitly includes the new prefix so120 reuses source healing; old prefixes still follow their previous paths. `RpPaidBefore` returns0 for non120, and `ConsecrationRecords.cs:192` routes Ground predecessors to new logic only for120. No old source fingerprint is rewritten.

2. **Source lineage without legacy envelopes.** `CampfireConsecrationProfile.cs:51–59` requires the120 source envelope, TEST_ONLY/base61, actual ten-actor calendar and null legacy Consecration/Ferry flags. `Owns` at13 binds the actual Cleric chronological feature grant. A source zone references the immutable `cleric` source binding/revision and actual source character; no Bishop, Fear or Ferry acquisition is manufactured. The narrowly adjusted unselected Frightened validation (`FrightenedRecords.cs:176–180`) permits only the independently selected Consecrate recharge, not relationship journals, Fear rows or arbitrary ability counters. The new profile separately limits recharge to at most one valid owner/ability row.

3. **Actual payment and combined RP chronology.** Each zone is bound to its exact UseConsecrate receipt, actor, center payload, source revision and own turn (`CampfireConsecrationProfile.cs:60–80`). Its RP-before subtracts every earlier genuine Consecrate and Rite payment. Conversely, each Rite's RP-before and current pool balance now subtract prior Consecrate spending (`CampfireHealingProfile.cs:100–114`). Receipt count must equal zone count (`CampfireConsecrationProfile.cs:101`). This provides one finite combined timeline rather than parallel allowances or an inferred refill. Actual Action/RP payment remains in the native resolver (`SourceCampfireConsecration.cs:85–89`); canonical replay authenticates it.

4. **Original deadline and independently derived recharge.** Zone creation binds its original actual turn ordinal/calendar and deadline at `turn + 3 * calendar.Order.Count` (`CampfireConsecrationProfile.cs:64–79`). Current recharge is checked against the last paid zone and latest actual owner Start, including exact epoch, local start/time and `max(0,3-ticks)` (`:108–116`). The reused native named-recharge update (`SharedCharacterAdvancement.cs:246–277`) counts actual later owner Starts; incapacitation is not a reset or exemption. There is no replacement timer created by observation or restoration.

5. **Expiry and Replacement distinction.** Active zones cannot persist beyond their original deadline. A terminal120 zone must be Expiry at that exact time and bind an actual EndRegularTurn receipt whose resulting owner start is the third future Start (`CampfireConsecrationProfile.cs:86–98`). Later creation requires the previous same-owner zone to be expired and its original recharge interval completed (`:81–85`). Although the immutable zone type can represent a Replacement for the expressly allocated component control, the120 validator rejects it as an admitted campaign terminal. This is deliberate and matches the agreed allocation, not missing supported-save coverage.

6. **Ground causal predecessor.** `AfterGround` (`CampfireConsecrationProfile.cs:26–41`) requires the original retained positive Rite, same revision/time/actor/recipient, actual paid zone owner, zone present at that historical revision, owned Ground grant, source-qualified recipient, inclusive15ft membership and immediate `HpBefore == rite.HpAfter`. It does not inspect current creator consciousness or movement as a lifetime condition. `SourceConsecrationZone.PresentAtRevision` (`SourceConsecrationRecords.cs:46`) preserves historical before-end reads without making an expired zone currently present. Ground records are unique by Rite ID and ordered by revision (`:83–95`).

7. **Original healing meanings remain intact.** `CampfireHealingProfile.cs:120` still preserves `BaseHpAfter == rite.HpAfter`, but validates Radiance's actual immediate predecessor against `ConsecrationProfile.AfterGround`. Faith's fallback at144 and Mercy's fallback at171–172 likewise use the actual Ground predecessor when needed. The base positive-gain trigger and existing Radiance/Faith/Mercy records are not relabeled as a larger original heal. The normal capped Ground record is separate and bounded to S1; no second payment or additional gameplay RNG draw is introduced by record validation.

8. **Strict restore catches omissions and forged facts.** The default Simulation constructor (`Simulation.cs:1278`) uses full replay. `ValidateCandidate` at1350 invokes selected policy validation. `CampfireSourceScenario.cs:204–216` retains exact fingerprint, fixed roster/order and controller-role/allowed-command history checks before the verifier. `TestOnlySharedWorldPolicy.cs:1517–1546` reconstructs from factory genesis and every original receipt, then compares all encoded bytes. Consequently constructors/codec are structural checks, not a license to import altered zone centers, sensory eligibility, recharge, omitted Ground or forged resource state. Existing command preflight/authority-before-duplicate ordering is unchanged in this delta.

9. **Immutable serialization and copy.** `SourceConsecrationRecord` clones source collections into read-only arrays; zones and healing entries expose getter-only fields (`SourceConsecrationRecords.cs:9–98`). Thus `Snapshot.Copy` can safely share that immutable aggregate (`Simulation.cs:562`). `SourceConsecrationCodec.cs:9–38` writes and reads fixed source/history/payment/deadline/termination fields, exact rational coordinates/times, and the shared recharge cursor with bounded counts. It does not export a new mutable authority or receipt type.

## Inspected negative-control coverage and limits

`CampfireConsecrationIntegrityCases.cs:64–84` uses encode/decode **and selected Simulation construction** to reject seven malformed negative inputs: removed paid zone/history, changed expiry, moved center, RP refund, early recharge reset, missing Ground predecessor and nonexistent referenced zone. Lines85–90 test old117/118/119 factory separation. These are appropriately labeled negative controls, not earned histories. I inspected their implementation; I did not execute them or independently re-encode the reported26 accepted older inputs.

The genuine incapacity case at30–57 uses actual Heavy Blow injuries, death-save processing, owner Starts and original expiry; this is not a dead caster illegally invoking Rite. Source-only mechanical controls still do not establish a genuine120 Undead attack, active Replacement, named-condition producer or outside-initiative path. Invocation's additional paid-healing provenance and RP consumer remain a separate successor. Complete fight, historical capacity, remaining selected mechanics and Unity remain open. No full prior regression was rerun by this reviewer.

## Raw source hashes

Paths relative to final `source/com.decennium.foundation`:

| File | SHA256 |
|---|---|
| `Runtime/Core/CampfireConsecrationProfile.cs` | `a10378c32cd2adb928a6d234436ead9b647ae806ccbc683dce66cd0b27ba798a` |
| `Runtime/Core/SourceConsecrationRecords.cs` | `4a995cf218f330450a3665750fca6d22ce02fe5090cfbc10044b395e403013fc` |
| `Runtime/Core/CampfireHealingProfile.cs` | `d2c684ffed447b58074079d3eef5f78804228805f55316afb25fae8dd9c82c06` |
| `Runtime/Core/ConsecrationRecords.cs` | `06e72b251184ff3fc239eb8d2c16fa6ddee21541d84d983bbb980670ed10da04` |
| `Runtime/Core/FrightenedRecords.cs` | `8d4e36894c0d8eb82338caa32b6bc9e8c9d1e398d4de2fc5590a492c36784520` |
| `Runtime/Core/Simulation.cs` | `38c5441e9b9a4f054daa0fbd73f297713e3f59eb3a89701ec27aa31fc96f1672` |
| `Runtime/Persistence/SourceConsecrationCodec.cs` | `6d0602ce01cade09bbdb4ca4b1e7e0bb98bcb1b9c5c1c93c4f71289c974e53bc` |
| `Runtime/Persistence/SnapshotCodec.cs` | `e4a296712aa8c7acc576c089ff6268304f1baddfc194ad62e6898700acfd35a4` |
| `Laboratory/Model/CampfireSourceScenario.cs` | `390fd54f8b73cc39a1d1ca022795ee88760f49bd8c5e68261da0952b8156c08e` |
| `Laboratory/Model/SourceCampfireConsecration.cs` | `def01ee97aaf95b8b412e5aa7314edebb43bd8b685d98ad06930bab435c70231` |
| `Laboratory/Model/SourceConsecrationRules.cs` | `38668b2a6631e433831b43560cc6bb4c14940aae9f672e8b7a101914ba1f629f` |
| `Laboratory/Model/SharedConsecration.cs` | `33099cd04343d6dcf3edd9ed63efd11a3101f09725984bbe81447a295adbf9e4` |
| `Laboratory/Model/SharedCharacterAdvancement.cs` | `e5b2125b6b4babebd3173185653b5419e95241ee5197c0b71067fc658b7928df` |
| `Laboratory/Model/TestOnlySharedWorldPolicy.cs` | `17bd65209642cb1aa19d12de707bd79e76e5431c5806342e5aff7ad08d97739f` |
| `Tests/EditMode/CampfireConsecrationIntegrityCases.cs` | `19e29578ab5ff3f06ad2bd08fd69381193cb94e7bd637ed60b7f8f0b055e87de` |
