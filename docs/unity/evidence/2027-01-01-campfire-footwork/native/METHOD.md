# K2 native command differential

This diagnostic uses the Build10 TEST_ONLY seed 1 opening and terminal from the same Unity run. No output here is a Unity timing claim. The control uses the existing Build10 r3 assembly set. The trial uses the changed Core and LabModel sources with the same Persistence source. The LabModel assembly was compiled in an earlier isolated pass from byte-identical LabModel sources against an API-compatible Core. The trial Core was separately recompiled from the final source. Unselected experimental edits are absent.

The harness first reconstructs a prefix using the ordinary policy receipt replay on a detached snapshot, then loads its encoded form through the normal validating session constructor before measurement. In the paired process, the same starting bytes load directly. No debug command enters the session. Every measured submission uses the public session, including the ordinary AI for enemy turns. Both arms must match the complete ordered menu, card fields, command fingerprints, actual committed receipts, RNG, history status, outcome and save SHA at every revision. The diagnostic calls the extra save and status checks outside the stopwatch windows. The first repetition contributes to equality only.

The microbenchmark calls the private post-authority receipt lookup directly on a diagnostic instance to isolate one operation. It never uses that lookup to execute a command. It reports elapsed time and current-thread allocation for five sets of 15,000 absent-key lookups. Its adversarial checks include empty and null arrays, null rows before and after a match, first-match conflict, wrong principal, duplicate retry, revoked grant, and real session immutability. The separate authority probe applies incorrect principals to detached data. Its clock fixture uses a non-Thief actor because the Thief belongs to both clock grants. The original pilot used the Thief and incorrectly expected denial. The corrected control and trial use identical actors. The UTF-16 probe checks all code units in five contexts, followed by 30 boundary cases. The deployed ID validator is unchanged.

Elapsed times in each TSV use Stopwatch wall time, in microseconds. Allocations are per-thread bytes. The programs run below normal priority in separate PowerShell processes. Both system contention and JIT state can change the timings. Treat elapsed comparisons conservatively. The equality and allocation tests are the primary evidence.

To reproduce, copy the drivers to an empty writable directory, load their paths into PowerShell, and use the matching Build10 and trial compilation directories and original K2 save paths.

```powershell
pwsh -NoProfile -File "$base/prefix.ps1" -Build $control -Out "$base/start"
pwsh -NoProfile -File "$base/run-all.ps1" -Control $control -Candidate $candidate -Base $base -Opening $opening -Terminal $terminal -Label final -Repeats 4
pwsh -NoProfile -File "$base/lookup.ps1" -Build $control -Save "$base/finalA-late/start.ddsave" -Output "$base/lookup-control.json"
pwsh -NoProfile -File "$base/lookup.ps1" -Build $candidate -Save "$base/finalA-late/start.ddsave" -Output "$base/lookup-candidate.json"
pwsh -NoProfile -File "$base/verify.ps1" -Build $control -Save $terminal -Output "$base/verify-control.json"
pwsh -NoProfile -File "$base/verify.ps1" -Build $candidate -Save $terminal -Output "$base/verify-candidate.json"
```

The controls use PowerShell 7 on .NET, plus Python for exact trace comparison. The initial run of lookup.ps1 used the same r609 bytes from the preceding paired run. No files from the scratch-only diagnostic assembly are required.
