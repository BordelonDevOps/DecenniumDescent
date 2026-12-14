# Campfire Ambush · round 7 through settlement

The seed-1 encounter ended in **Defeat** at revision 564. The last enemy action took place in round 20. The engine observed the next Start when it accepted the close, so the result screen shows round 21. Four Deep Dwarves survived.

## Playing the development build

Start a **New ambush** or restart at the menu to use TEST_ONLY profile 134. Leave automatic enemy turns enabled. A party turn offers **Finish fight** when the engine admits the exit. Resolve outstanding choices first. An enemy turn can submit the same exit through its own authority. A living companion at zero HP can still be dying or stable. The HUD reports the result only after native settlement.

The Windows player writes `campfire-finish-v1.ddsave` in its existing DecenniumTestOnly directory. If that slot is empty, Load can reopen an earlier save under its original profile, including its earlier limits. Opening an old save does not upgrade it. Starting fresh leaves it intact.

## What was exercised

| Evidence | Result |
| --- | --- |
| [Original refusal](SOURCE133_BASELINE.json) | Restoring the original 133 save and trying the Cleric's step from (3,9) to (3,8) produced `ContinuationCapacityReached` with unchanged bytes. The old reservation needed 65 move records and 547 receipts, above 64 and 512. |
| [Recorded fight](CAMPFIRE_FINISH_AUDIT.zip) | From new 134 genesis, 249 original commands and seats reproduced the 16 recorded gameplay payloads. Only the wire version, fingerprint, new marker and dependent checksum differ. The native step committed at revision 250. The 315 further commands include deliberate party movement around occupied squares. |
| [Final verification](REPLAY.json) | FullReplay reconstruction on the qualified assemblies checked the terminal state. The harness checked all 564 identities and grants and submitted the last ten commands again from a strict restore. All ten saved byte sequences matched. An exact retry returned Duplicate. A stale request and fresh attempts to continue a settled encounter were refused. |
| [Terminal integrity](TERMINAL_INTEGRITY.json) | Seven altered terminal states were rejected. The original save round-tripped exactly. |
| [Compilation and boundary](QUALIFICATION.json), [additional tests](FOCUSED.json), [package](STATIC_PACKAGE.json) | One compiled boundary case plus ten distinct focused regressions passed. The package report covers 19 static checks. The full engine regression suite was outside this run. |
| [Unity compilation](UNITY_COMPILATION.json), [movement](UNITY_MOVEMENT.json), [closure](UNITY_CLOSURE.json) | Play Mode restored actual checkpoints. Point-and-click controller movement and the automatic closing turn reproduced the corresponding headless bytes. The ending blocked navigation and New ambush restored fresh preparation. [Movement view](ROUND_7.png) and [result view](RESULT.png) are Editor captures. |
| [Windows build comparison](BUILD.json), [standalone smoke](PLAYER_SMOKE.json) | The Windows x64 Development player started in preparation. Menu → Load restored revision 562 from a temporary slot. The last enemy action and settlement ran automatically. New ambush returned to full-health preparation. The original user slot was unchanged. Explicit refresh and rebuild cleared the initial Unity warning. All deployed files matched except the build GUID in boot.config. |

### Limits and remaining work

The engine retains history and FullReplay. The successor bounds are 1,024 receipts, 512 moves, 256 offers, 256 melee attacks and 256 Starts. The shared 256-entry attack audit includes other attacks. A ten-actor step reserves 99 potential reactions, so an existing 158 audits can already prevent movement. A storage ceiling does not guarantee that many playable actions.

Ordinary work leaves seven receipts and two Starts for the closure sequence. The focused seed-19 test restored a genuine 254-Start prefix. A detached control then arranged eliminated opponents and padded receipts. The first End produced Start 255, requiring Mercy selection and stance. The second End closed at Start 256 and receipt 1,024. Only the separate seed-1 fight supplied a genuine played ending.

The observed result covers defeat. Victory and mutual destruction lack independently played examples. No withdrawal, loot or automatic recovery was added. Late turns are slow. [Measured headless continuation](FIGHT_METRICS.json) had a 2.06 s median and a 4.075 s 95th percentile. The final Editor checks recorded 4.943 s for movement and 9.498 s for automatic closure. The standalone encounter briefly displayed a companion selection hint during enemy settlement. No latency, balance, whole-engine or visual sign-off is claimed.

## Reproduction

From the repository root in PowerShell 7, extract the audit to a new directory. The commands below use the qualified source and the saved inputs in the archive. The [full runner](../../../../engine/tools/CampfireFinish/Test-CampfireFinish.ps1) also supports a fresh run from the [original evidence](../2026-12-13-campfire-fresh-fight/FRESH_FIGHT_AUDIT.zip).

```powershell
$root = Join-Path 'engine/artifacts' ('check-' + [guid]::NewGuid().ToString('N'))
$archive = 'docs/unity/evidence/2026-12-14-campfire-finish/CAMPFIRE_FINISH_AUDIT.zip'
Expand-Archive -LiteralPath $archive -DestinationPath $root
pwsh -NoProfile -File engine/tools/Test-Foundation.ps1 -CaseName campfire_completion_reserved_mercy_and_final_start -ResultsRoot "$root/compiled"
$compiled = (Get-ChildItem "$root/compiled" -Directory -Filter 'run-*').FullName
$run = Join-Path $root 'run-20261214T232712084Z'
pwsh -NoProfile -File engine/tools/CampfireFinish/Run-Focused.ps1 -CompiledRun $compiled
pwsh -NoProfile -File engine/tools/CampfireFinish/Confirm-CampfireFinish.ps1 -FightRun $run -CompiledRun $compiled
pwsh -NoProfile -File engine/tools/CampfireFinish/Test-CampfireExitIntegrity.ps1 -AssemblyDirectory $compiled -TerminalSave "$run/terminal.ddsave" -Output "$root/integrity.json"
pwsh -NoProfile -File engine/tools/Validate-Package.ps1 -ResultsRoot "$root/package"
```

To repeat the Editor checks, copy r249.ddsave, r250.ddsave, before-close.ddsave and terminal.ddsave from that run to `engine/artifacts/campfire-finish/proof-input`. Start the CampfireAmbush3D scene in fresh Play Mode and run the external CampfireFinishProbe Move and Close entries from UnityLaboratory/AgentScripts. Stop Play Mode before invoking CampfireFinishBuild.Run. Generated players remain local.

## Review and publication

[Scope](GPT_SCOPE.json), [exit reservation review](GPT_RESERVE_REVIEW.json) and [final disposition](GPT_ACCEPTANCE.json) document the review by Unity Rules Engine Development Part 3. The accepted scope covers source134 continuation and one earned defeat. The review used supplied excerpts and reports. [Publication inventory](PUBLICATION.json) joins these reports to the source and build in this commit.
