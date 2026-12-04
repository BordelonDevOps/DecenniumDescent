# Campfire Healing Core / Persistence review

Implementation: `1d9144ddef41a23f6eb5232e3068beebf651d05f`.
Review scope: independent static inspection of the final extracted compiler sources, their change diff, the module definition and recorded source/API concurrence. No authoring contribution to this increment. No compilation, runtime execution, Unity operation or fresh save replay performed.

**Disposition: NO_CONFIRMED_BLOCKER_IN_REVIEWED_CORE_PERSISTENCE_SCOPE.** This supports the parent's bounded review; it is not an independent whole-module or full-fight acceptance.

## Inspected conclusions

1. **Version and previous-byte isolation.** `Runtime/Core/Simulation.cs:399` selects119 before the included melee118 selector. `SourceMeleeRecords.cs:109` explicitly recognizes the healing successor as melee-capable. `SnapshotCodec.cs:214` writes the new marked healing tail only for this selected envelope; decode at476–490 reads the genesis and melee predecessors plus119 tail, validates, and compares the derived wire layout. Old117/118 receive no new tail. `ResonanceCodec.cs:37` is an exact extraction of the previous HealingRites write/read sequence; field widths and order are unchanged. Constructor-default new arrays are empty in older snapshots. New command kind is appended, preserving prior enum numeric identities.

2. **No fabricated legacy class lineage.** `CampfireHealingProfile.cs:90` rejects legacy ConnectedCleric/Bishop/Consecration state inside119. Its `Source` at47–52 checks actual chronological source build, bound source identity, feature grant and target existence. Genesis allows HealingRites only under the explicit successor; source lineage remains the accepted independently authored character state rather than prior companion milestones.

3. **Payment, RNG and original event.** `CampfireHealingProfile.cs:94` binds each Rite to exact command/revision, actual source Cleric4, fixed source revision, own turn/calendar interval, RP2 and cumulative initial funding minus real Rite payments. It recomputes the retained base d8 to verify `Die`, next RNG state and consumed words; this is validation rather than a second gameplay draw. Existing `HealingRiteRecord` constructor (`ResonanceRecords.cs:105`) validates RP before/after and positive payment, die bounds, potential and capped-delta shape. Receipt coverage and final RP balances are explicit at108–112. Native replay remains necessary to establish event-time conditions, exact initial RNG and actual admitted payment, rather than trusting a plausible standalone record.

4. **Healing chain retention.** `CampfireHealingProfile.cs:113` binds Radiance to positive original gain, exact request cure preference, source, actual own turn and current predecessor HP; `SourceRadianceUseRecord` preserves separate base HP and rider HP. Positive Rites require their selected Radiance occurrence and Faith record at132–135. Faith uses actual Radiance or original predecessor at137–143; Mercy uses Faith/Radiance/base at164–171. Ground is deliberately absent in119 and prohibited as an invented active zone; the no-Ground structural predecessor check is therefore appropriate for this bounded profile. A future real Ground successor will need its own corresponding predecessor binding.

5. **Mercy choice and allowances.** `Offer` at54–62 validates the actual Begin/End receipt, exact observed regular-start revision, turn time and `RoundAt`. Selection records bind the real pending offer and canonical chosen IDs; receipt count and unique offer ensure no hidden second selection. `Mercy` at64–76 binds the latest preceding selection, same source/target/calendar and event's actual round. Healing and necrotic histories have independent uniqueness checks at161–163. They do not use the new selection ID as a reset key. Actual event-time eligibility booleans/positions are retained, structurally checked and authenticated by replay rather than treated as caller authority.

6. **Unsupported necrotic histories cannot become supported saves.** `CampfireHealingProfile.cs:173` requires an actual matching native necrotic attack provenance for every retained Mercy necrotic consumption. No current admitted attack produces that type. Mechanical consumer controls may inspect their effects but cannot be imported as earned Campfire campaign history. This matches the expressly carried producer gap.

7. **Authority, payload and duplicates.** `Simulation.cs:1395` requires the selection payload only on the matching selected command, rejects unrelated payload families, and retains the existing explicit cure-target control check at1412. The existing actor authority is checked before duplicate lookup. `Execute` calls `AssessCommandAndAuthorityV1` before `AssessCommandAfterAuthorityV1` and early Duplicate return; the latter matches principal+ID+full fingerprint. `CommandHistory.cs:81` reconstructs only the exact selection wire and rejects missing/noncanonical selection payload; the final fingerprint check is preserved. `CampfireSourceScenario.cs:198` further rejects histories from unrecognized controller principals, wrong actor control or commands outside this profile.

8. **Strict restoration authenticates omissions as well as alterations.** Core/codec checks are structural and causal, not a replacement for full historical eligibility. `Simulation.cs:1274` defaults to full replay; `ValidateCandidate` at1346 calls the selected policy. `ValidateSourceCampfire` returns the actual history verifier. `TestOnlySharedWorldPolicy.cs:1517` reconstructs from exact factory genesis using all original receipts, then compares every encoded byte at1533. Thus omitted required Mercy offers/uses, changed factual qualifications, forged current HP/resources, source edits and principal relabeling are not legitimized merely because a constructor accepts them. The optimized verified-construction selector is unavailable for this Campfire profile (`VerifiedSharedWorldCheckpoint.cs:19` and63); it does not bypass this initial authentication.

9. **Immutable copy and bounded codec.** All added record fields have getters only; enumerable inputs become copied read-only arrays, and `Snapshot.Copy` copies the containing arrays (`Simulation.cs:559`). `SourceHealingCodec.cs:41` bounds all array counts, reconstructs typed records and reads flags strictly as0/1. It serializes both allowance histories, actual start offers, selection, condition-cure IDs, source/calendar/round and intermediate HP. New schema markers and exact trailing-length checks remain in the enclosing codec.

## Evidence inspection and limitations

- `CampfireHealingIntegrityCases.cs:20` explicitly performs encode, decode **and new Simulation construction** for malformed negative inputs. Its seven controls are changed Rite die, RP refund, removed Mercy use, changed consumption round, removed pending offer, invented start receipt and changed offer round. These are not alleged supported saves. I inspected the test implementation, not a fresh execution.
- The same case's reentry path uses five actual tactical steps and real OA decline, preserves the consumed record and strictly restores the final state. It does not pretend to execute a second same-turn Rite.
- No exhaustive transitive authority audit, broad regression or independent compatibility re-encoding was run by this reviewer. The parent must reconcile retained execution reports/binaries/hash identities separately.
- No beyond30ft route, genuine Poisoned/Frightened/necrotic producer, Ground zone, extra Oath consumer, full fight, release authority or Unity result is established by this review. Existing accepted117/118 and older qualification remains separate.
- Structural decode alone is not certified as historical authentication; the supported strict construction path is essential and was inspected.

## Raw inspected file hashes

Paths below are relative to the extracted `source/com.decennium.foundation` compiler tree.

| File | SHA256 |
|---|---|
| `Runtime/Core/CampfireHealingProfile.cs` | `99024750049a96cf9027037d52b55ee66c580171d357d79322a5acdcc46e72c3` |
| `Runtime/Core/SourceHealingRecords.cs` | `2f4613563fe14acf7cbd63b00740116ac7ef039a780d347a336832b4be0e5f57` |
| `Runtime/Core/SourceMercyRecords.cs` | `ae9bc62b058214f592b588ee26e021ee9790358590e9ec22ed3c804db5f84e6f` |
| `Runtime/Core/Simulation.cs` | `43d9e08ecfcca69c54ecb5b95fa80eb503fff3f2fc409a1577e65a32a290b57c` |
| `Runtime/Core/CommandHistory.cs` | `2e468d87e7420ae88cc09bf06292f165c19db2e7324836090c5202c35baf8f74` |
| `Runtime/Core/ResonanceRecords.cs` | `2e3f98ae11863937a8601cfa473a8445083a7f71132c1d8c03fee25ad6043b41` |
| `Runtime/Core/CampfireGenesisRecords.cs` | `a4d7e8540d021d0974bd5ff4ee98280fcf445315de9cf8190d294dfda9dec705` |
| `Runtime/Core/SourceMeleeRecords.cs` | `3ef640f61e5d6a65865123991aac17bd9e1065218df6560dd713e8bba41df13d` |
| `Runtime/Core/ClericSettlementValidation.cs` | `acf2f08e05d2ee2c5521e86e7b64fbb784c35f5408fb3f15d1fe86fa9ed7efb4` |
| `Runtime/Persistence/SourceHealingCodec.cs` | `1955b581640c90cfc8de4815ce01ef73f100ec640e1291f188d2f45143ec3bb6` |
| `Runtime/Persistence/SnapshotCodec.cs` | `fa317c86c59ade009620a3fe7801816b0da28d5bdaa0605e6b1d2db1a56374c9` |
| `Runtime/Persistence/ResonanceCodec.cs` | `13afcc0ae931aff88f8e897bc76c6651016f2c58b105318080c0c2f695789236` |
| `Laboratory/Model/CampfireSourceScenario.cs` | `32f684fab3b3a20137396c14474b54d667171b0ad0353a176047fe8b9f946858` |
| `Laboratory/Model/SourceCampfireHealing.cs` | `f5d105c43563a32ca38983e253c08f8cc3e69316fe34927ee8ede0007b144421` |
| `Laboratory/Model/TestOnlySharedWorldPolicy.cs` | `17bd65209642cb1aa19d12de707bd79e76e5431c5806342e5aff7ad08d97739f` |
| `Laboratory/Model/VerifiedSharedWorldCheckpoint.cs` | `ecbd3dfaf45ea568a14b61c9d306e4e33107d60989b3c90c848c24f0dcf77a4d` |
| `Tests/EditMode/CampfireHealingIntegrityCases.cs` | `08e28293664405c7a4d321016ae9ed5aa2a0154a9b9590d5e8949538edda1a4d` |
