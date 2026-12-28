# Reproducing the isolated comparison

Work in a clean test checkout on the implementation commit from the [report](README.md). Use Unity 6000.3.28f1 with Windows build support, PowerShell 7 and Python 3.10 or newer. Keep the interactive Editor closed for batch runs. Probes in this directory are archived text. Place copies in a new `engine/artifacts/ward` directory and remove the final .txt from PowerShell and Python filenames only. Keep the .cs.txt templates, .tsv inputs and .list files as supplied.

## Compile and test

From the repository root the following commands create a fresh compilation directory. The reported run was `native04/run-20261228T143323323Z-5ac3066e`. Pass the corresponding new run directory when repeating the tests. Use fresh empty output directories to avoid mixing evidence.

```powershell
$a = 'engine/artifacts/ward'
pwsh -NoProfile -File engine/tools/Test-Foundation.ps1 -ResultsRoot "$a/native04" -CaseName campfire_ward_native
$d = (Get-ChildItem "$a/native04/run-*" -Directory).FullName
pwsh -NoProfile -File "$a/focus.ps1" -CompiledRun $d -Name focus04
pwsh -NoProfile -File "$a/expiry.ps1" -CompiledRun $d
pwsh -NoProfile -File engine/tools/Validate-Package.ps1 -ResultsRoot "$a/static01"
```

The packaged comparison requires the matching Windows development build's managed directory. The [report](WINDOWS.json) identifies the executable and assemblies. The temporary builder is in [build.cs.txt](probes/build.cs.txt). This builder writes under the prior Chant artifact directory. [BUILD_LOCATION.json](BUILD_LOCATION.json) gives the new output location used for this run. Building and Play Mode validation use separate Editor invocations.

## Run fresh campaigns

The following assumes the artifact directory as working directory with the fresh native run in `$d` and the rebuilt managed DLL directory in `$managed`. The PowerShell launcher creates a child process per variant and seed. Each verifies its starting state against the policy built from its own seed, plays from revision zero and seals its results before exit. The comparator only reads outputs after the processes finish. The preparation source is [108 command inputs](probes/cold-stage.tsv) without serialized states or outcomes.

```powershell
pwsh -NoProfile -File ./cold.ps1 -CompiledRun $d -Campaign Native -Workers 2
pwsh -NoProfile -File ./cold.ps1 -CompiledRun $d -Campaign Reverse -Workers 2
pwsh -NoProfile -File ./cold.ps1 -CompiledRun $managed -Campaign Packaged -Workers 1
python ./cold-final.py
pwsh -NoProfile -File ./defenders.ps1 -CompiledRun $d
python ./support.py
python ./ranged-analysis.py
```

The native comparison uses seed order 1, 2, 3, 4, 9, 14, 19, 816. The reverse run starts at 816. The packaged run uses the same input-only driver. Worker campaigns can overlap when the machine has capacity. Update artifact-only references to the new run directory if it differs from the recorded name.

## Run Unity

The two project copies can reuse imported assets and compiler caches. The launcher changes the product ID and temporary paths for each new process. The trial verifies empty per-application save and cache paths, disables preferences, binds one fresh session before view startup and checks the scene at the start, staging, opening, round boundaries and terminal. Auto Party in the HUD is off to keep the scripted controller the sole input source.

```powershell
python ./assemble-cold.py
pwsh -NoProfile -File ./prepare-unity-trial.ps1 -Lane A
pwsh -NoProfile -File ./prepare-unity-trial.ps1 -Lane B
pwsh -NoProfile -File ./fresh-unity.ps1 -Lane A
pwsh -NoProfile -File ./fresh-unity.ps1 -Lane B
python ./verify-cold-unity.py
python ./unity-diagnostics.py
```

Run the two launchers in separate terminals for parallel execution. Each executes one side of each seed pair. Verification requires the complete sealed native panel. Use [the cross-check](FreshCombat/CROSSCHECK.json) for expected per-seed hashes, outcomes and command counts.

## Other evidence

Historical files, pending-response continuation, corruption controls and synthetic UI exercises require their own inputs. These suites use their own working directories. The repository retains probes, results, code and hashes. Generated binary fixtures, captures, build folders and caches stay out of Git. The review archive includes generated state files for independent examination. The optional post-run historical comparison reads previously sealed files outside the game process.
