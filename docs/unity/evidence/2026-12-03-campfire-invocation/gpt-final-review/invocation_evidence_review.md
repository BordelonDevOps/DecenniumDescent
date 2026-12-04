# Invocation 121 — independent retained-evidence and test-source review

**Disposition: NO CONFIRMED EVIDENCE BLOCKER IN THE BOUNDED INCREMENT.**

Candidate: `ecb3c9d4388c726cd7ddb2cdc4b30cd4198ad439`. Published prerequisite: `8a2aa8118713e8e46afa915afef38e1334b7c194`. Final build: `run-20261204T032851601Z-fc5c49df`.

This review independently inspected retained documents, source tests/helpers, reports, incremental result records, compiler ZIP members, DLL bytes, save artifacts and their checksums. It did **not** execute supplied scripts, compile C#, load candidate assemblies, run gameplay/tests, or perform semantic native save restoration. The main reviewer separately owns Git/manifest/source-authority verification and the runtime-mechanics review. Results below are retained execution evidence, supplemented by fresh byte/structure checks; they are not fresh gameplay execution.

## Compiler and binary binding

The final compiler archive has **689 unique inputs**, all CRC-valid. Every member's length and SHA256 matches the final input inventory; the compilation, focused and both compatibility reports each bind the same 689 source hashes. Archive SHA256: `01441ee6e56f86247556d5066361b794a3d4c14bc4d18b7335a9bd2823c1ff29`.

Compared directly with the previously inspected 681-input Ground compiler archive, the candidate adds eight sources, removes none and changes sixteen existing sources. The added sources are the two Lab Invocation files, two Core Invocation files, Invocation codec and three Invocation test files. This comparison does not replace the main reviewer's committed-Git binding.

All four actual assemblies match their declared lengths and SHA256 values and the selected report bindings:

| Assembly | Bytes | SHA256 |
| --- | ---: | --- |
| Core | 1,836,032 | `84413c8e07813795764a0f3cc4b7dde8e375d45fae495962fb59c666508796b8` |
| Persistence | 347,136 | `e853014fc7255f63bbed6656608d5e053396666da43132c80d434fb1e15d9747` |
| LabModel | 4,334,592 | `e2be8474b26ca1f76950d9d4f322262454d45a7a4b8ebdaf80006ce3136eb9b0` |
| HeadlessTests | 4,548,608 | `43d46c339287ca7ed0c09630e967fd6a345c1d41201e94013c060863177a2a6c` |

The retained compilation is PASS. Core's compile log contains informational `CS9236` for an existing `SourceMeleeRecords` lambda; the other three logs are empty. This is not a compilation failure or a newly demonstrated performance result.

## Execution report reconciliation

| Selection | Retained results | Actual terminal evidence | Interpretation |
| --- | ---: | --- | --- |
| Direct compilation case | 1/1 PASS | chunk `d552b6`, exit 0 | Included in the six focused cases; not a seventh case |
| Focused | 6/6 PASS | session `36265`, chunk `0d2411`, exit 0 | Six unique Invocation cases |
| Compatibility shard 0 | 26/26 PASS | chunk `91b6ce`, exit 0 | Shard 0 of 2; selected total 51 |
| Compatibility shard 1 | 25/25 PASS | chunk `a5eeaa`, exit 0 | Shard 1 of 2; selected total 51 |
| Old-byte verification | 31/31 PASS | chunk `5f631b`, exit 0 | Retained old-input codec checks |
| Static package | PASS | chunk `107ba0`, exit 0 | Eighteen listed static checks pass |
| Source bindings | 34 PASS | chunk `ed2726`, exit 0 | Main reviewer independently owns raw Git authority checks |

The six focused names and fifty-one compatibility names are mutually disjoint: **57 distinct selected cases**. Each selected `results.json` agrees with its `started.json` selection and its `cases.jsonl` individual results. All selected runner hashes match the supplied `Run-Focused.ps1`, and all assemblies/source hashes agree across workers. The two compatibility reports finished at `03:45:28.5722900Z` and `03:40:38.5868598Z` respectively on December 4, 2026. Their completion is not inferred from an earlier running snapshot.

The compatibility selection includes prior source roster, melee, healing and Ground cases, relevant CHR-03/CHR-05 and Corrupted cases, and affected INT-05 cases. It is correctly described as affected compatibility, not a rerun of the full 1,813-case suite. Retained terminal objects are inspected captured execution observations; this reviewer did not personally witness their original processes.

## Five paths and saved artifacts

All **137 listed saved artifacts** exist and independently match their stated lengths and SHA256 hashes. Their distribution is 73 from compatibility shard 0, 57 from shard 1 and 7 from the focused selection. They include inherited-profile and negative/control outputs and do not represent 137 genuine histories.

The five Invocation final saves are mutually byte-identical: **136,107 bytes**, SHA256 `70fb76ca7cf58caa10d2ab5bdc45134ba4e5b8812197a37703dd0b6a1b0462f1`. An independent binary header/receipt parser verifies, for each file, DDF1/wire121, ten actors, revision98, exactly98 receipts with contiguous revisions1–98, the party/enemy principals, and a valid trailing SHA256 payload checksum. This is bounded structural verification, not a native decoder or reachability replay.

The actual test source implements the five stated modes: fresh genesis; strict-restored genesis; strict-restored actual pending Mercy checkpoint; exact retry after every recorded command; and strict restore after every command. The checkpoint is taken after two actual Heavy Blow injuries with active Ground and an actual pending Paladin-start choice. Every route command is first earned through the native transaction; duplicate mode asserts no changed canonical bytes. All modes compare against the original completed route bytes before writing their final saves.

The **31 retained accepted input saves** match their recorded original lengths/hashes and current-codec output hashes. Their wire distribution is: 105×1, 114×1, 29×4, 117×5, 118×5, 119×10, 120×5. The source tests additionally keep the117–120 factories separate and reject adoption of a121 history by those older policies. The reported old-byte re-encoding checks are not newly executed full prior campaigns.

## Meaning and limitations of the six focused cases

1. **Genuine shared roll/caps/Mercy/recharge/five paths:** source seed selection chooses only the initial deterministic RNG input; actual native Heavy Blows earn both injuries. The paid Invocation assertions check shared d8/WIS4 and exact RNG state, capped/open/zero-gain recipient differences, Action/payment provenance, finite RP7→4 and Conviction5→3 with active Ground, zero-floor Dissonance, no Rite/Radiance/Faith/Ground healing record, two typed Mercy rows including a consumed capped-zero benefit, three actual owner starts, second paid use and natural Ground expiry. The test does not arrange HP or add synthetic combat history.
2. **Legal subsets/authority/pure reads:** actual source genesis yields all14 distinct one-to-three party subsets; query and native assessment agree without changing canonical bytes. Malformed cardinality, enemy/unknown targets, missing current recipient authority, revoked current caster authority, exact retry and same-ID conflict are exercised. Missing recipient authority is checked both before fresh execution and matching retry, with explicit unchanged RNG and canonical bytes.
3. **Finite resources/combined chronology:** two genuinely paid Invocations consume the initial finite pools. After actual recharge and available Action with sufficient RP, insufficient Conviction still rejects. A later actual full-HP Rite shares the remaining RP and creates no fictitious HP gain.
4. **Mechanical full-HP named cure/Corrupted:** these deliberately create condition journals in a copied snapshot and call the component resolver. They prove allocated full-HP cure behavior, eligible/suppressed/protected component distinctions, no illicit riders, and independently adjusted Mercy. They are expressly not genuine condition producers, supported campaigns or paid-history replay witnesses.
5. **Mechanical cross-producer/positive vent:** the test supplies an unearned second Action in a copy to expose same-round Invocation→Rite allowance reuse. Positive Dissonance3→2 is only a `SourceDivineInvocationUse` record arithmetic assertion. The source and report accurately distinguish both from actual paid121 history, whose Dissonance remains zero.
6. **Integrity controls:** eight altered histories/records test removal of paid Invocation or Mercy history, resource refunds, wrong WIS, invented positive Dissonance, overmaximum recipient healing and early recharge reset. Encode/decode plus actual `Simulation` construction must reject while the genuine baseline remains unchanged. These are negative inputs, not extra producer histories.

The shared successful-command helper performs query plus native assessment and compares canonical state before every earned transaction; rejection helpers assert actual rejection and unchanged bytes. This supports the specified read-purity/atomic-denial claims. It is not an exhaustive transitive purity or all-observer noninterference audit.

## Static review limits and source agreement

The supplied concurrence explicitly allows actual source Invocation, recipient-specific typed Mercy without a new round allowance, cure before Mercy independent of positive base healing, separate successor recharge cursors, genuine zero-floor vent and labeled mechanical positive-vent/cure controls. The tests and evidence descriptions follow those distinctions.

The three supplied static reviews disclose division of authorship: Core/Persistence reviewer authored excluded Lab effect helpers; effect reviewer authored excluded Core context; root-integration reviewer authored tests and did not independently review those tests. Their conclusions do not purport to be unaffiliated end-to-end module review or fresh execution. This evidence review independently read all three new test files and inherited route/read/reject helpers. All 28 source-file occurrences directly available in the extracted compiler tree match their static-review pins. Metadata and external accepted-review pins are left to the main reviewer's complete Git/manifest checks; absence from the compiler-only extracted tree is not a missing packet input.

## Carried limits

No concrete contradiction was found between this bounded evidence and its stated claims. The five-by-five fixture does not demonstrate a beyond30ft route. Genuine named-condition production and the required Thief poison→positive Cleric cure witness, source-built positive Dissonance, same-round genuine extra-Action cross-producer healing, outside-initiative transitions and broader condition/profile behavior remain unproved here. No full fight, whole class/engine, Unity, production, exhaustive performance or full-regression completion is inferred. Accepted prior qualification remains separate.
