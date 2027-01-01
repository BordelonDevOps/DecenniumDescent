# Combined Build09 checks

The control and checked2 candidate are the full headless builds identified in inventory.json. Their 886 source inventories differ only in CommandHistory.cs, Simulation.cs, CampfireApproachProfile.cs and SnapshotCodec.cs. The compiled test assembly is unchanged at source level. This compares the native simulation and persistence together. Unity presentation requires separate evidence.

## Source inspection

- CommandReceipt is sealed. Copy creates a fresh object with all four existing instance fields. The text fields are immutable. CopyRows allocates a fresh array and copies each pre-existing row, even if multiple positions refer to the same row. Its optional append intentionally takes ownership of the just-created submitted receipt, as in the former Concat. The owning simulation gives copies to the checkpoint and commits a separate candidate copy.
- The initial CopyRows draft changed the exception for an invalid null array. The final checked2 source explicitly checks for null and throws ArgumentNullException with parameter source, matching the prior LINQ behavior. The probe also exercises a null row, empty history, a repeated source row and mutations before and after an append.
- The new command-kind membership set derives its values from the current enum. The None branch of the Overwatch rider constructor is a declared constant. Undefined nonzero values still take the existing enum check. The probe covers every declared value plus neighboring invalid integers and extremes, compares classifications to Enum.IsDefined, and hashes the detailed parser outcomes. A defined kind can still require additional payload to parse.
- Approach validation proves every dense slot has the expected revision before direct indexing. Other layouts retain the original lookup. ID and revision checks precede command reconstruction. The validation-local reader checks principal, ID, fingerprint and revision against its prior copy, so changing a row requires reparsing. Tests prime the reader before modifying the exact row or collection and compare both validators.
- The private canonical writer is separately tested on reversed and tied revisions in the isolated codec comparison. These extra combined checks compare direct validation and public serialization of altered histories. The wire cases reorder rows or alter fields, regenerate the DDJ1 envelope using the existing encoder and require the public decoder to reject them. This distinguishes frame integrity from receipt and order validation.

## Reproduction

Use the engine directory with PowerShell 7.6 and all four scripts plus both C# text files together. Set $e to their location, $control and $candidate to the corresponding checked run directories, $out to a fresh output path, and $older to the directory containing the two previously validated seed 9 saves. The operational runner uses a Windows affinity mask of 8 for the fourth logical processor. Adjust the mask if the host differs.

```powershell
pwsh -NoProfile -File "$e/run.ps1" -Control "$control" -Candidate "$candidate" -Fixture "artifacts/strideTests/r3fight/opening.ddsave" -Out "$out" -Older "$older"
```

The opening fixture is identified by SHA-256 in the report. The long-history command runs the original CampfireContinuationLongCases.cs case with progress and save-output hooks. It creates the real encounter history, restores with full replay, tests authorization, conflicts and duplicate identity and compares the next turn from the restored and original states. The older byte pair supplies an independent cross-build comparison.

The claims harness uses the real current policy on a fresh encounter plus a deliberately mutating, unmarked provider on a real committed snapshot. It compares the existing host read bridge and the specialized options bridge, including authority and error ordering. These inspection hooks and malformed inputs are tests, with no new gameplay authority.

