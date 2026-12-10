# OW-CURE-01 correction evidence review

Candidate: `4f006f8a7e17ec1d6d822347a8f5f1bf8c01048e`; original reviewed candidate: `eadfabe2db11f4158a3b19ea2fa76e4bed817d72`.

**Component disposition: no confirmed correction-evidence blocker.** This is a bounded evidence review for the coordinating reviewer, not a separate whole-module verdict. The completed original review is carried forward; this review does not reopen its unchanged paths.

## Fresh checks and exact limits

I read correction qualification/terminal reports, actual direct and focused reports, the two-file patch, the detached-control script as text, its report and artifact records. I freshly checked all 91 retained-archive payload hashes/sizes/CRC, all 740 nested compiler inputs, source differences against the original supplied source, final DLL bytes, and the five final saves. Root separately handles outer manifest and Git bundle/committed-blob binding.

I did **not** compile, execute a DLL/native test, run the supplied PowerShell/Python scripts, decode/replay saves or run Unity. The terminal exits and gameplay PASS results below are retained execution evidence. Fresh reviewer checks are archive/source/hash comparisons only.

The immutable retained ZIP has 92 members, 91 manifested payloads, SHA256 `0dced8c218bfc836a29f4f1876c304c6fc484220bc0679299472ba6f3e43b1a7`; all checks passed. Detailed machine-readable checks are in `evidence_correction_checks.json`.

## Correct execution accounting

Final correction build: `run-20261210T150902236Z-b075e4a6`; frozen inputs `inputs-20261210T150849178699Z`.

| Execution | Retained result | Recorded terminal |
|---|---|---|
| Fresh compilation and direct five-path case | Compilation PASS; one direct case PASS | `7b43ed`, exit0 |
| Separate focused run | Seven other cases PASS, no duplicate direct case | `fbbc0d`, exit0 |
| Fresh static package | PASS | `3dbfa4`, exit0 |
| Separate detached component harness | Three PASS controls | `588330`, exit0 |

Thus there are **eight distinct source126 groups**, not eleven or a ninth group. The detached harness's three named controls supplement the eight and are not registered campaign tests. Direct and focused reports contain the same 740 input hashes as the frozen archive. The control report's four DLL identities equal those in the focused report, and I rehashed all four actual retained DLLs:

| DLL | Bytes | SHA256 |
|---|---:|---|
| Core | 1,997,824 | `dd3ae0133a2b5e46fcbe50c73ed21b656bf343117383ab2be9edca86b574f6d8` |
| Persistence | 368,128 | `8ef10e3839f4b7bb5b20ca02be5c03a039e56f5d8d465b17df249148322b0c39` |
| LabModel | 4,455,424 | `da60c3b913d5d3e30513b474641099bd8a1e5f6b17907d3862e2ce170b95f225` |
| HeadlessTests | 4,760,064 | `682e8269bd1ae766e2addb6d28223e7e1b22a98a894fdbf8ea2a53768d353024` |

The five actual retained final saves each have 134,265 bytes and SHA256 `6ef54ba61fe849b97785af5b68fbc690a2e763b897efc62b9f3746299b5b909c`. The route report retains 91 commands and the original five modes: fresh, restored zero-dose genesis, restored pending response, exact retry each command, restoration each command. Equality is freshly byte-verified; it is not a new reviewer replay. Their unchanged hash also agrees with the original qualified route, whose history did not exercise the corrected Corrupted-zero branch.

## Two-input delta and older-result reuse

Fresh comparison of every archived input against the original reviewed source finds exactly two changed paths:

1. `Laboratory/Model/SourceOverwatchEffects.cs`: three comment lines plus the source126-only guard changing `adjustedPotential<=0` to `rawPotential<=0`.
2. `Tests/EditMode/CampfireOverwatchEffectsCases.cs`: 44 new lines; the original positive healing route remains.

All Core/Persistence inputs, all callers, every older test body and the other 738 compiler inputs are unchanged. The additional runtime correction remains behind `CampfireOverwatchProfile.IsSelected(s)`; older profiles return before the changed raw threshold can affect them. This preserves the original review's finite reuse basis for candidate4's 20 compatibility cases and 56 older codec paths. Those executions remain specifically `run-20261210T143138587Z-fa0199d2`, not correction reruns. No claim of unchanged raw DLL bytes is made; the freshly compiled binaries have their own identities. The candidate4-to-original source proof is reused from the completed review, not independently expanded into a broad new audit here.

## New controls and honest provenance

The in-suite added Corrupted control uses a detached copy of the genuine two-rider/free-hand checkpoint, adds the condition through the existing mechanical helper, queries costs and invokes the actual one-point Lay on Hands resolver. Assertions cover real Action/pool payment, raw1/adjusted0/gain0, distinct Bloodleech and OW healing events, correct healer/recipient/source/amount, unchanged HP/RNG, no Mercy, Corrupted remaining, and untouched genuine original state. It explicitly claims no earned Corrupted producer or supported altered campaign save.

The in-suite cure-only negative is genuinely executed through `Simulation` from the unaltered saved checkpoint: five paid Lay on Hands points, no healing potential/gain, no healing cure event, both actual Bleeds remain, strict restore and exact retry, and current-target-authority rejection. This is distinct from raw-zero helper stimulation. The unchanged positive paid healing route remains meaningful genuine evidence.

The separate PowerShell script loads the same four compiled assemblies and uses native component seams. Its actual input save hash matches the retained genuine two-Bleed checkpoint (`70ff5ae2618e45352a98bb3a8ee11a8a03e8fb85f9043bad4a7432310cd09ad7`, 129,517 bytes). It explicitly redirects the OW recipient to the selected allied Cleric, adds unearned Corrupted and supplies a synthetic parent command/baseGain1. It then checks:

- Native Mercy creates a consumed raw1/adjusted0/gain0 row and cures the arranged OW record with the actual Paladin as healer, distinct from the Cleric command actor, with correct recipient/revision and no HP/RNG change.
- Direct raw-zero cure-helper input creates no cure or component-state change.
- Declared zero-gain Rite wrapper input creates neither Mercy nor cure.

Those are valid labeled component boundary controls, not a real paid parent action, source-earned Mercy-only cure, or strict replay of the arranged state. The script verifies the original genuine snapshot/file remains unchanged. Its reports and statements preserve these distinctions. Calling `DiceStream.Draw` only to construct an uninstalled zero-gain Rite component input is not claimed as a pure gameplay assessment or a committed cast. No supplied script was executed by this reviewer.

The original rejected review remains retained as rejection, the earlier adjusted-potential assertion remains verbatim with a correction addendum, and current operational wording is corrected. I found no evidence-accounting contradiction requiring an additional blocker or broad rerun.
