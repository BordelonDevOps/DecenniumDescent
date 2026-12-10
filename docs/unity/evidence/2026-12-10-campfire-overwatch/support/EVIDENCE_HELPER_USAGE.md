# Overwatch evidence helpers

Prepared for baseline `31609f830063bcea1bb65451e97edeb481f8a8da` and `docs/unity/evidence/2026-12-10-campfire-overwatch`. Authoring and syntax inspection do not execute collection, tests, staging, or packaging.

The explicit module allowlist is24 changed tracked package files (including FoundationCases, the corrected OverwatchRecords and the two additional healing admission files),8 new C# files and8 new metadata files:40 total. Unity ProjectSettings and unrelated caches are excluded. Existing Freeze-Inputs.py, Run-Focused.ps1, Run-Overwatch-Driver.ps1, Check-LegacySaves.ps1 and compatibility selection are not modified by these helpers.

## Collection, only after final results

Run from repository root; arguments below are placeholders except current authored expectations740 inputs,8 distinct focused cases and56 distinct older input paths. Verify those expectations against final scope before invocation.

```powershell
python engine/artifacts/campfire-overwatch/Collect-Evidence.py --build RUN --inputs INPUTS --static STATIC --focused RUN/focused-STAMP/results.json --compatibility RUN/compatibility-STAMP/results.json --legacy RUN/legacy-save-byte-compatibility.json --five-path-report RUN/driver-STAMP/saves/campfire_overwatch_actual_two_targets_and_five_paths/five-paths.txt --driver RUN/driver-STAMP/results.json --expected-inputs 740 --expected-focused 8 --expected-legacy 56
```

All paths are relative to `engine/artifacts/campfire-overwatch`. Repeat focused/compatibility/driver arguments as needed. Driver is optional when actual five-path output belongs to the direct or focused passing run. Compatibility identities come from COMPATIBILITY_SELECTION.json, not a copied prior count. Direct/driver overlaps are counted once.

Prerequisites: final passing raw reports, all compiler archives, source and supplemental verification, GPT_SCOPE_ACKNOWLEDGEMENT.json, scope/operational documents, independent reviews, and TERMINAL_EVIDENCE.json. Its `executions` rows must record actual `role`, artifact-relative `artifact`, observed `chunk_id`, integer `exit_code`; each `build` row also names its actual `inputs` directory. Roles are `freeze` (artifact=inputs directory), `build` (run/results.json), `focused`, `driver`, `compatibility`, `legacy`, `static`, and `source` (SOURCE_BINDING_VERIFICATION.json). Earlier failed build terminal rows remain included with their observed nonzero exit.

Collector preserves every run and static report, emitted DLL/save/log, compiler archive, original older input file and top-level diagnostic/review/support script. BUILD_INPUT_RACE.json identifies candidate2; it is retained with separately identified archived and reported source inventories, excluded from all selected qualification credit. A final raced build or any undisclosed archive/report mismatch is refused. The original first failed genesis candidate is required. The collector refuses to overwrite an existing retention archive.

## Staging, separately controlled

```powershell
python engine/artifacts/campfire-overwatch/Stage-Evidence.py
python engine/artifacts/campfire-overwatch/Stage-Evidence.py --stage
```

The first invocation validates and writes a reviewable staging plan. Only explicit `--stage` changes the index. It requires an empty index, exact source hashes, all40 engine files, this module's evidence the four explicitly authored docs/unity implementation map/status and development brief/handoff files, and the prior poison PUBLICATION_CONFIRMATION.json plus GPT_PUBLICATION_ACKNOWLEDGEMENT.json; raw index bytes are verified afterward. No commit occurs.

## Review packet, after exact candidate commit

```powershell
python engine/artifacts/campfire-overwatch/Build-Review-Packet.py
```

This requires committed qualification/evidence matching actual bytes. It includes all final compiler sources, the exact raw changed engine files, all retained candidate archives/binaries/results/saves,56 original older save paths, every actual final five-path save, committed evidence, compiled and supplemental pinned authorities, and a Git bundle. Counts derive from verified final reports/selection, not prior module totals. The Git bundle starts at accepted poison implementation `67dc37f96fe6411e09d69b0e12a4dbd72bfb0ae8` so the later poison acceptance/publication documentation is retained; runtime diff base remains the published31609f predecessor. No Git ref/index changes, tests or supplied-script execution occur.

Final source/runtime qualification, static/source review, mechanical controls, input-race/failure history, GPT acceptance and publication remain distinct. Helpers do not create acceptance or imply any unexecuted checks passed.
