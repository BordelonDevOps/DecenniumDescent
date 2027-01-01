# DDJ1 read and comparison probes

The control build is the retained Build07 headless regression from d80d87bd0, in engine/artifacts/rapids/checked/run-20270101T064747899Z-2fb0fee0. The isolated candidate reused its Core and LabModel assemblies. The compile script verified the original Core and remaining Persistence sources against the control inventory. Only SnapshotCodec.cs changed in this test. The source manifest in summary.json is the isolated one-file overlay. Its .cs hash should equal the corresponding file in the parent candidate.

The comparison uses fresh below-normal priority PowerShell 7.6.9 processes on .NET 10.0.14 in control, candidate, candidate, control order. Each fixture and operation receives two warm-ups and six measured calls per process. Summary medians pool the two runs on each side. The codec is timed with Stopwatch, GC.GetAllocatedBytesForCurrentThread, generation collection counts, and GC.GetTotalPauseDuration differences, with equality checks outside the interval. GC pauses and collection counts are process-wide. Elapsed measurements include effects of other work on the host. They cannot establish a Unity frame rate.

The fixtures are the same seven original byte streams as Build07. The first five are prior local campaign saves. The two extended saves were produced by the source seed 9 continuation case during Build07, after 513 and 514 starts. This comparison reuses those bytes to isolate the codec. It does not claim another long-history simulation. The older DDF1 save provides a control for the legacy path. All fixtures remain TEST_ONLY.

- Encode runs the public validating encoder with no size hint.
- Decode reads the complete input, validates the snapshot and, for DDJ1, performs the existing canonical re-encoding and comparison. For each measured output the harness additionally compares its canonical bytes against the original outside timing.
- MatchesValidatedPredecessor times the actual internal method through a bound delegate on each DDJ1 fixture. In addition, it must reject null, modified, truncated, undersized and oversized expectations.
- The candidate encoder must produce identical bytes at seven explicit capacity hints from long.MinValue to long.MaxValue. A bound on initial capacity must never cap the output or prevent growth.
- An independent DDJ1 framing oracle checks empty, partial, full and multiple segments through 6 MiB + 1 synthetic payload bytes. Each uses three backing capacities with non-zero spare bytes. The reader checks payload lengths of at least 40 bytes. The larger synthetic case is a frame test, not a save of that size.
- Both readers must return the exact same strict UTF-8 text or exception types. Direct tests limit each source read to three bytes, cross frame boundaries in five positions, alternate long, short and empty values, reject negative and oversized counts and malformed or truncated sequences. The full codec also receives 28 corrupted, reordered, reframed or truncated save variants.

## Reproduction

From engine set $e to the directory containing these scripts and $base to the control checkout's engine directory. Set $parent to a successful headless compile at the control revision with results.json, and $out to a new writable directory. Set $q to an overlay containing only SnapshotCodec.cs and source.json, a mapping of its engine-relative path to the candidate SHA-256. Use Python 3.11 or newer.

```powershell
pwsh -NoProfile -File "$e/build.ps1" -ParentRun "$parent" -SourceRoot "$base" -Snapshot "$q" -Out "$out/q3"
$extended="artifacts/rapidsCodec/seed9"
$saves="artifacts/strideTests/r3fight/opening.ddsave,artifacts/strideTests/r3fight/terminal.ddsave,artifacts/bastion/validation/FreshCombat/Stall/c2-14/seed14.terminal.ddsave,artifacts/continuity/proof9.ddsave,artifacts/continuity/historical9.ddsave,$extended/long.ddsave,$extended/next.ddsave"
foreach ($run in 'baseline1','optimized1','optimized2','baseline2') {
    $build=if ($run -like 'baseline*') { $parent } else { "$out/q3" }
    pwsh -NoProfile -File "$e/codec.ps1" -Build "$build" -Out "$out/$run" -Saves "$saves" -Repeats 6
    if ($LASTEXITCODE -ne 0) { throw "Failed $run" }
}
python "$e/summarize.py" "$out"
```

On another machine supply identical saves by SHA-256. If the extended pair is absent, long.ps1 can generate them from the repository's continuation test with save hooks in a scratch assembly. Running only that pair still exercises the text, framing and damaged-input probes, but cannot reproduce the seven-save report.

## Previous attribution correction

The optional corrected-profile.json refers to the original pre-Build07 investigation only. The first attribution script exhausted a Python generator for stage counts before it summed elapsed microseconds and bytes. Materializing it once corrected only the preflight and validationWindows duration and allocation totals. The stage counts, individual measurements and all other entries are unchanged. This correction has no effect on the paired Build07 or Build08 codec comparisons.

## Additional S1 probes

The complete S1 headless assemblies came from the checked run for source manifest 6ac26f8dbf343e42294d7f16b0b39ffd3b7088bf30f1ef18fa27678842f70497. These runs are separate from the isolated codec measurement above.

Run `pwsh -NoProfile -File "$e/claims.ps1" -Build "$s1" -Out "$out/claims"` and `pwsh -NoProfile -File "$e/long.ps1" -Build "$s1" -Out "$out/extended"`, where $s1 contains the three compiled assemblies. The latter adds two output hooks and progress logging to the repository's real seed 9 continuation case. It independently reran the full simulation test through restore, access revocation, duplicate, conflict and the continued commit. The two output SHA-256 values matched long.ddsave and next.ddsave in summary.json.

The authority test compared the two internal read bridges on the same S1 simulation. All nine groups preserved owning canonical bytes after each bridge. A real Paladin/Cleric claim pair reached the existing gameplay refusal when both grants were present. Missing either grant failed at inventory authorization. A separate synthetic unmarked provider intentionally altered its detached state, including its receipt, and threw on selected requests. Its 34 calls received separate views across both paths. This probe tested access checks ahead of duplicates, conflicts and stale revisions. No synthetic command was committed. The only actual commit in the authority harness was a legal approach start.

Early harness failures were test setup errors. The first two attempts omitted the required approach scene target. The third supplied a handling command without the required inventory payload. The final probes used the actual scene target and a properly shaped grip-release request. No gameplay code was changed to resolve those errors.

