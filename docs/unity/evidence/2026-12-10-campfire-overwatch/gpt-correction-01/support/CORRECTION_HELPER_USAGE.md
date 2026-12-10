# Correction01 evidence helper

`Correction-Evidence.py` is a separate, dry-run-default helper. It does not execute tests, change engine code, stage, commit, accept, or push. Preparation only parsed Python syntax; no retention or packet command was executed by its author.

It binds rejected candidate `eadfabe2db11f4158a3b19ea2fa76e4bed817d72` and the original submitted packet SHA256 `56f2e0eac965b47d496df7233376160d57716aa1e5cbd77bbab512b79ac0be64`. It reads the committed prior qualification summary/input inventory, not the original1003-payload packet. Original reports/archives remain unchanged. New outputs are immutable and refused if already present.

## Actual rejected review

The exact completed rejection is response `2cf9cbfe-3839-5b61-8a3c-f7e99516dab8` in request turn `4c153c96-bf15-4900-a945-e8d4d8153d9f`. Actual disposition is `BLOCKED_PENDING_CORRECTION`; `accepted` is false, blocker `OW-CURE-01`.

Use the retained `GPT_REVIEW_OW_CURE_01_READ_THREAD.json` and actual returned `C:/Users/cbord/Downloads/Campfire_Overwatch_Bounded_Review_eadfabe2d.zip` (204,563 bytes, SHA256 `13d5baea0fd7059c7d26ba6f8da4a4fac7af37c84e6078d0a9a8ac529edc6729`). The full candidate binds through the actual request and returned `VERDICT.json`; the exact reply binds through request turn/response ID and archive hash. The helper verifies all16 manifest payloads and preserves all17 files verbatim under `gpt-correction-01/rejected-candidate/gpt-final-review/`. No acceptance schema or supplied script is invoked.

## Retain after all selected executions finish

Root owns all executions and their observed terminals. Required new build/input identity:

- Frozen inputs: `inputs-20261210T150849178699Z` (740 inputs).
- Build/direct five-path case: `run-20261210T150902236Z-b075e4a6`.
- Seven other groups: `run-20261210T150902236Z-b075e4a6/focused-20261210T151052135Z/results.json`.
- Actual five-path report: `run-20261210T150902236Z-b075e4a6/saves/campfire-overwatch-five-paths.txt`.
- Current static: `static-20261210T150921734Z-a4c0b384/results.json`.
- Observed terminal rows: `OW_CURE_01_TERMINAL_EVIDENCE.json`.

The exact engine delta must be only `SourceOverwatchEffects.cs` and `CampfireOverwatchEffectsCases.cs`. All frozen/raw compiler inputs and selected report/DLL identities must match. Core/Persistence inputs must be identical to the original candidate. The eight distinct group names must match the prior eight; retries or the separate control are not extra groups. All five actual new saves are verified equal. Earlier20 compatibility cases and56 older-save paths retain their original build/source identity; the explicit reuse flag does not claim they ran on corrected DLLs.

The optional standalone mechanical report uses this schema (real values only):

```json
{"status":"PASS","build":"run-20261210T150902236Z-b075e4a6","classification":"DETACHED_MECHANICAL_CONTROL","script":{"path":"ARTIFACT_RELATIVE_SCRIPT","sha256":"ACTUAL_RAW_HASH"},"binaryHashes":[{"path":"DLL_FILENAME_RELATIVE_TO_RUN","sha256":"ACTUAL_HASH"}],"controls":[{"name":"ACTUAL_CONTROL","passed":true}],"artifacts":[{"path":"ARTIFACT_RELATIVE_RAW_LOG","sha256":"ACTUAL_HASH"}]}
```

Bind all four real DLLs in `binaryHashes`. `artifacts` is optional. The terminal file must have a separate `control` row for the report with observed `chunk_id` and `exit_code:0`. The script, raw report and listed logs are retained separately and marked detached/mechanical, never a ninth focused group or campaign history. The actual root-executed report is `run-20261210T150902236Z-b075e4a6/ow-cure-01-component-controls/OW_CURE_01_COMPONENT_CONTROLS.json` (29,640 bytes; SHA256 `0e36e417cc8fefab850e675be234d8a0d0c991a7d126ab0797261820c31c6a49`), with three mechanical controls and observed terminal `588330` exit0. This identity is supplied by root; the helper author did not execute the harness. Its aligned report also retains richer original fields.

```powershell
python engine/artifacts/campfire-overwatch/Correction-Evidence.py retain --run run-20261210T150902236Z-b075e4a6 --inputs inputs-20261210T150849178699Z --focused run-20261210T150902236Z-b075e4a6/focused-20261210T151052135Z/results.json --five-path-report run-20261210T150902236Z-b075e4a6/saves/campfire-overwatch-five-paths.txt --static static-20261210T150921734Z-a4c0b384/results.json --terminals OW_CURE_01_TERMINAL_EVIDENCE.json --rejection-response engine/artifacts/campfire-overwatch/GPT_REVIEW_OW_CURE_01_READ_THREAD.json --rejection-id 2cf9cbfe-3839-5b61-8a3c-f7e99516dab8 --rejection-disposition BLOCKED_PENDING_CORRECTION --rejection-archive C:/Users/cbord/Downloads/Campfire_Overwatch_Bounded_Review_eadfabe2d.zip --rejection-sha256 13d5baea0fd7059c7d26ba6f8da4a4fac7af37c84e6078d0a9a8ac529edc6729 --control-report run-20261210T150902236Z-b075e4a6/ow-cure-01-component-controls/OW_CURE_01_COMPONENT_CONTROLS.json --reuse-prior-compatibility-and-legacy
```

Run from repository root. Default is read-only validation and an in-memory archive plan. Append `--write` once root is ready to retain the validated result. If a current static check was not actually run, omit `--static`; output explicitly says it was not run for this correction. `--focused` and `--driver` are repeatable for actual same-build reports.

Write outputs:

- `engine/artifacts/campfire-overwatch/retained-correction-01-RUN.zip`: complete new source archive, run reports/logs, four DLLs, actual saves, changed/before source, standalone control evidence, actual rejection archive and files, plus exact manifest.
- `docs/unity/evidence/2026-12-10-campfire-overwatch/gpt-correction-01/`: correction summary/readme, raw selected reports, source inventory, terminal evidence, separately labeled rejection and control, helper source.

Raw reads, existence/stat checks, output creation and recursive run/static traversal use Windows extended-length paths while archive metadata retains ordinary logical relative paths. The exact independent correction review, Record-Correction-Status.py, this usage file, helper and original submitted request are retained as separate support evidence.

The six root-authored status documents are hash-bound as context: module README/OPERATIONAL_DECISIONS plus current IMPLEMENTATION_MAP/IMPLEMENTATION_STATUS/DEVELOPMENT_BRIEF/DEVELOPMENT_HANDOFF. Finish their actual-control wording before retention. They are not rewritten by this helper.

## Package the committed correction

Root reviews/stages/commits the two C# files, isolated correction evidence and exact six status documents. Prior report/archive bytes must remain unchanged. This helper never commits.

```powershell
python engine/artifacts/campfire-overwatch/Correction-Evidence.py packet --commit FULL_CORRECTION_COMMIT
python engine/artifacts/campfire-overwatch/Correction-Evidence.py packet --commit FULL_CORRECTION_COMMIT --write
```

The committed delta must contain only the two engine files, the exact six status documents and the new `gpt-correction-01/` subtree. The helper verifies committed tested source hashes and retained-archive hash, then creates a Git bundle with prerequisite `eadfabe2db11f4158a3b19ea2fa76e4bed817d72`, exact C# patch, committed correction evidence/current status documents, two changed source files and the new retained archive in `Campfire_Overwatch_Correction_01_COMMIT9.zip`, with a manifest and receipt. It binds the original packet hash instead of copying or rehashing its1003 payloads. Returned review limits and the earlier compatibility/legacy distinction remain explicit.

Submit this correction packet for actual new review. No acceptance, normal push or successor begins from local correction qualification alone. The earlier acceptance helper was prepared for the original now-rejected candidate and must not be used to declare this correction accepted; any later acceptance must bind the actual corrected commit and actual new reply.
