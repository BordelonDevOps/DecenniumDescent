# DDJ1 encoder differential

The control is the 9d237f55d source. The reusable control build had 610 matching C# paths and matching UTF-8 source text after BOM and CRLF normalization. The 347 byte-level differences were limited to those two conversions. The source report and verify.py document this. The candidate replaced only the two Persistence files listed in summary.json. Both runs used the very same Core and LabModel assemblies. This isolates persistence from the HUD or gameplay changes.

The probe ran in PowerShell 7.6.9 on .NET 10.0.14, in separate below-normal priority processes. It compared baseline, candidate, candidate, baseline in that order with three warm-ups and twelve measured calls for each combination of save and operation per process. The summary pools the two runs per side. No measurements used forced garbage collection. Per-thread allocated bytes exclude the post-call comparison. GC count deltas and changes in total pause duration are process-wide and can include unrelated work. Elapsed time is sensitive to host contention. The same legacy save's canonical allocations were identical on both builds despite widely varying timings. These measurements describe the codec and cannot establish a Unity frame rate.

Each pass compared the original on-disk bytes against the round-trip and checked the returned bytes again on every measured call. Encode includes validation. EncodeCanonical is the lower-level write also used for already validated comparisons, timed here by a bound delegate after decoding. Pack starts with an extracted payload and ends at the framed byte array. The operations overlap and their durations must not be added. Legacy saves skip Pack.

The frame oracle independently constructs the header and all length, index, payload and digest fields using explicit little-endian host bytes, with the prior digest prepended to every digest input. It compares three backing capacities for every length and independently reads the output for lengths of 40 bytes or more. The shorter lengths exercise only Pack because the reader requires a minimum payload length of 40. Only the candidate has a used-count argument. The control received a copy of the written prefix in the capacity tests. Timed Pack used a prebound delegate and no test-harness copy. Nonzero spare bytes, source immutability, negative or overlong prefix counts, UTF-8 output and invalid inputs were checked. The 6 MiB + 1 case is a synthetic framing payload. The largest real save in this set is 337,664 bytes.

The two extended saves came from the repository's CampfireContinuationLongCases.cs with additional output hooks and progress logging in a transient test assembly. It performed the source case's real history creation, full replay restore, conflict, revoked grant and duplicate checks, and matching continued commit. The canonical saves at 513 and 514 starts were checked by both encoders. These are TEST_ONLY campaign fixtures.

## Reproduction

Use the engine directory, PowerShell 7.6 with its bundled Roslyn compiler, and Python 3.11+. Set $e to this evidence directory. Set $base to the engine directory of the control checkout. Compile there with tools/Compile-Foundation.ps1 and set $parent to that run's artifacts/compile-* directory. Set $q to a directory containing source.json with repository-relative engine file keys and SHA-256 values, together with the two candidate .cs files named by basename. The source hashes in summary.json must agree. Set $out to a fresh output directory.

```powershell
python "$e/verify.py" "$parent" 9d237f55d
pwsh -NoProfile -File "$e/build.ps1" -ParentRun "$parent" -SourceRoot "$base" -Snapshot "$q" -Out "$out/q3"
pwsh -NoProfile -File "$e/long.ps1" -Build "$out/q3" -Out "$out/seed9"
$saves="artifacts/strideTests/r3fight/opening.ddsave,artifacts/strideTests/r3fight/terminal.ddsave,artifacts/bastion/validation/FreshCombat/Stall/c2-14/seed14.terminal.ddsave,artifacts/continuity/proof9.ddsave,artifacts/continuity/historical9.ddsave,$out/seed9/long.ddsave,$out/seed9/next.ddsave"
foreach ($run in 'baseline1','optimized1','optimized2','baseline2') {
    $build=if ($run -like 'baseline*') { $parent } else { "$out/q3" }
    pwsh -NoProfile -File "$e/codec.ps1" -Build "$build" -Out "$out/$run" -Saves "$saves" -Repeats 12
    if ($LASTEXITCODE -ne 0) { throw "Failed $run" }
}
python "$e/summarize.py" "$out"
```

The first five save paths refer to pre-existing local development artifacts. Their hashes and revisions are in summary.json. On another machine, use those fixtures if available. With only the generated extended pair the same harness can run the full text, frame and malformed tests plus the long-history comparison. Such a subset cannot reproduce the seven-save report. Independent compiler runs can produce different assembly hashes. The comparison requires the same Core and LabModel binaries on each side of the test.

