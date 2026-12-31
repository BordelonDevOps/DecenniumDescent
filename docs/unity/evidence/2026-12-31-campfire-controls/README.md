# Campfire Ambush | Player control and targeting

This is a TEST_ONLY presentation change for Engine, based on `874ee9fb1764d706aa0918b2923c074a647efa8e`. The [11 UI files](source.json) leave commands, costs, AI, rules, save formats and production authority unchanged.

## Try it on seed 1

1. Click Auto Party at the Watch. The header explains the choice and the switch stays off. Skip or prepare the doses. Enter the campsite, wait for the next action and Hide.
2. Move the Thief to the near side of Deep Dwarf 1. Arm Backstab. Cancel, Escape and right-click dismiss the aim. Plan the strike and bring the Soldier around the rocks. Declare Sniper Shot against Deep Dwarf 2 and enable Auto Party.
3. On the Soldier’s turn, **Your opening** hands control back. A fixed opening retains its target. An unbound one offers a target choice. Choose a stance explicitly, then execute or discard. **Resume Auto** is a separate decision. A required reaction stays available.
4. Escape or right-click during movement stops the remaining route. An issued step can still require Finish current step or Pause movement. The switch alone withdraws queued automation. A committed preparation stays paid and pending until resumed or explicitly cancelled.

## What was exercised

- [Package and 38 focused cases](validation.json) cover the shared C# code. The [Unity compilation](windows/UNITY_COMPILATION.json) and [Windows build](windows/BUILD_RESULT.json) cover the actual UI. Unity 6000.3.28f1 built a Windows x64 development player with zero build errors or warnings.
- [Foreground Editor, c3](live/cover-c3.json) starts fresh. Hide settled once, waited at revision 3, then advanced on Resume. At revision 24 the Thief targeted dwarf 1, switched to the Soldier and back through distinct snapshots, then inspected dwarves 1, 3 and 1. The Thief returned behind cover. At revision 44 the unseen dwarf could not be selected or confirmed. These checks use the live HUD through the Unity CLI, with panel checks and public movement and aiming methods.
- [Foreground Editor, c2](live/editor.json) covers the Soldier branch before the final feedback and preview improvements. After Backstab setup, the switch stopped on the Soldier with 10 bolts. Focused showed 75% and Prepared +2. Cancelling **Clear & aim** while its discard was in flight kept the discard, closed the panel and spent no bolt. A new basic shot showed 65% on exposed dwarves and rejected self. Auto resumed by explicit input. Hidden labels can retain historical text after dismissal.
- [Desktop player](live/desktop-c3.json) covers a fresh Windows interaction separate from Unity input injection. The desktop driver used keyboard and mouse events on the foreground window. [Earlier desktop pilot](live/desktop-c2.json) exposed the stale Watch toast after Skip. 
- [Regression runs](windows/recent/summary.json) checked 31 current-profile saves on the final packaged DLLs, including all eight seeds and seed 14 continuation branches, plus [four HUD saves](windows/hud.json). The [277-save replay](windows/replay/summary.json) covered 70,008 receipts and 43,541 rows, with [seven additional per-command controls](windows/per-command/summary.json). These ran on Build02 in a separate process using the packaged assemblies. [Assembly hashes](windows/windows.json) tie those results to identical Core, LabModel and Persistence on Build03. Only UnityLaboratory changed. The strict table is byte-identical to the published Bastion table. The eight seeds were checked through replay.

## Input checks

On Build03 the desktop test used a fresh seed 1. Auto Party explained the Watch restriction. Skip replaced that message with "Watch skipped. Enter the campsite when ready." After Hide, the Thief went around the southern rocks to stand beside a dwarf. Three consecutive Backstab aims ended with Escape, right-click directly on the dwarf, then the Cancel button. Each displayed "Targeting cancelled." Staging remained at 17 seconds with 10 ft, 3 RP, 35/35 HP and the Action available. The log shows 24 commits with matching render acknowledgments and no extra strike. The desktop observations are separate from the automated save-byte comparisons.

The [repeated Play Mode tests](play-mode/seriesComparison.json) recorded 148 passing and 30 failing assertions on the parent. [The final run](play-mode/seriesC3/play.txt) passed 194 of 194 including 16 extra post-timing checks. Counts include repeats. The probes cover cancelling during a pending command, stopping queued movement, the two opening types, explicit handoff and mandatory response. Reopening All actions at revision 142 preserved the response. Ordinary damage advanced it exactly once. A second capture at the same revision, actor and target switches and an artificially substituted unseen snapshot challenged the preview cache. The natural withdrawal behind cover is in the separate foreground Editor check.

## Responsiveness

Each side ran one warmup and four measured Play Mode samples on the same seed. Times in ms show the median and nearest-rank p95. With four and twelve observations the p95 is the maximum. The control overlapped an incremental Windows build and the final run followed startup checks. Host load varied, so these observations cannot isolate the effect of the UI changes.

| Measurement | Samples per side | Parent median / p95 | Final median / p95 |
| --- | ---: | ---: | ---: |
| Aiming frame interval | 1,200 | 29.70 / 79.18 | 29.73 / 34.34 |
| First preview | 40 | 1.55 / 4.63 | 1.48 / 3.00 |
| Repeated preview | 1,200 | 0.642 / 1.993 | 0.305 / 0.886 |
| Three commands pooled | 12 | 335.78 / 1089.78 | 229.59 / 533.81 |
| Backstab confirmation | 4 | 284.08 / 461.87 | 169.25 / 176.84 |
| Stance | 4 | 425.82 / 1089.78 | 321.33 / 533.81 |
| Execute opening | 4 | 315.82 / 338.94 | 288.53 / 392.30 |

The typical aiming frame stayed near 30 ms. Repeated previews took less time. The slowest Execute got worse. Action commits can still take over half a second. The [separate hidden Windows idle run](windows/timing.json) also varied. Seed 1 p95 rose from 7.92 to 22.87 ms and seed 14 fell from 22.49 to 8.13 ms. These are idle frame intervals. The foreground Windows staging sample includes movement and time spent waiting for desktop input.

Both Play Mode processes reported a UnityEditor.Search.SearchDatabase indexing exception at startup. The game probes finished with zero probe errors. A [cleanup watchdog](windows/smoke-cleanup.json) expired after the seed 1 Windows startup pass. Both test processes were confirmed gone before independent checks resumed.
