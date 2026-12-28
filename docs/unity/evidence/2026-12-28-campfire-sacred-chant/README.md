# Sacred Chant and Sermon of Purpose · Campfire

**The level 4 Bishop can now sustain a three-pulse prayer.** It restored 36 HP directly in eight matched fights. The Cleric still died in three of them. The [healing and defense assessment](HEALING_DEFENSE.md) covers recipients, defensive spell access, seed 9 and a separate formation experiment.

## Playing the trial

Start a fresh Campfire encounter. On the Cleric’s regular combat turn, hover **Chant** to see its 15-foot footprint and eligible companions. Starting costs one Action and 1 RP. **Sustain** costs one Bonus Action on each of the next two turns. You can still use a normal Action such as Healing Rite. **Stop chant** releases Concentration during the Cleric’s turn without a refund or extra pulse. Missing maintenance ends the prayer. **Sermon of Purpose** grants 1 Conviction automatically on pulse two, up to the five-point cap.

- [Trial procedure](../../CAMPFIRE_SACRED_CHANT.md), [level 4 addendum](../../CAMPFIRE_LEVEL_FOUR_2026-12-28.md) and [structured class amendment](../../../../DescentReviewChanges/ReviewBible/data/public/class_playtests/cleric.json). The owner approved 1 HP per eligible recipient per pulse for this TEST_ONLY build. No revival, cures or secondary healing. The original class texts remain in the [guide](../../../../DescentReviewChanges/ReviewBible/docs/mechanics/classes/cleric.md#L318).
- j1 and older saves retain their profiles. k1 tests the original Conviction-only prayer. Fresh Unity play selects k2. Each new profile uses a separate save filename. No user save was opened. [Historical inputs](authority.txt) reference the five files pinned at the [prior Engine revision](https://github.com/BordelonDevOps/DecenniumDescent/tree/9ed429d5ec16c531e15ef6aa559b7db57de78866/DescentReviewChanges/ReviewBible). The trial document has a separate SHA-256 binding.
- The same Auto Party logic in both profiles maintains a legal chant and looks for a turn to start below maximum Conviction after checking urgent needs. It preserves RP for a Rite where possible. Enemy behavior, other spells, hit chances, class grants and production rules remain unchanged.

## Qualification

[Implementation, source hashes, compilation and tests](VERIFICATION.json) cover three commits from 22db687a6 through 4c211f528 on top of 9ed429d5e. The headless run matched 853 source entries. All 47 focused cases passed. They cover admission, costs, active and completed replay, duplicates, invalid requests, voluntary release, missed and zero-RP maintenance, capped Sermon and a Rite after sustaining. Disposable copies cover distance, hearing, healing restrictions, incapacity and one fire hit absorbed entirely by temporary HP. Those copies never enter the actual scenarios. The full repository regression suite was outside this run.

| Check | Observed result |
|---|---|
| [Three profiles](SUSTAINABILITY.json) | Prior [j1](../2026-12-22-campfire-party-support/CANDIDATE.json), [control](CONTROL.json) and [trial](HEALING.json) each won all eight examples. The party finished with 654, 680 and 718 total HP respectively. |
| [Native replay](STRICT_REPLAY.tsv) | 54 generated saves restored byte-for-byte using the final native assemblies. 6,554 trace rows matched receipt actor, kind and target. Both seed 9 trials ran 375 paired commands from revision 300 to victory, comparing bytes after each command. |
| [Older saves](HISTORICAL_REPLAY.json) | 15 earlier generated saves preserved bytes and identity, including seed 9 checkpoints, pending choices and the eight prior terminal battles. |
| [Concentration](traces/concentration.tsv) | Separate seed 1 attacks. At revision 192 the Cleric absorbed 2 damage and lost 9 HP. A roll of 3 + 4 failed DC 10. At 294 she took 8 damage and 17 + 4 passed DC 10. Both restored exactly. |
| [Unity Editor](PLAY_MODE.txt) | Batch Play Mode in the 3D scene passed 133 checks. An early prayer tested voluntary release and a separate interruption. The main fight used three manual HUD pulse commands, active file save and restore, 12 Auto Party HUD decisions and a command driver for other steps. Victory came at revision 561 in round 15. [Capture hashes](CAPTURES.json) include stills and saves. |
| [Windows development build](WINDOWS.json) | Unity 6000.3.28f1 succeeded with zero errors and warnings. Ten focused checks and [five fresh fights](PACKAGED_COMPARISON.json) used the packaged managed assemblies. OS input and a manual playthrough of the executable remain untested. |

The [Unity trace](PLAY_MODE.txt) matched the [native battle](traces/healing1.tsv) across 434 rows on the nine shared columns after sorting simultaneous HP messages only. Revisions 233, 262, 298 and 299 differed in message order following restore. Active and terminal bytes matched exactly. The healing trial produced 11 starts, 20 sustains, 10 awards, 10 third pulses and one early encounter closure. It saw two successful concentration saves and no failures. The interruption exercise supplied separate failure coverage.

## Reproduction and limits

The first k1 and k2 sweeps preceded stricter receipt validation, additional tests and voluntary release. [Fresh comparisons](FRESH_COMPARISON.json) checked all eight k2 fights on final code using the packaged assemblies for 1, 9, 14, 19 and 816 and the headless build for 2, 3 and 4. A fresh k1 fight on seed 1 also matched. Each comparison checks all numeric trace rows and opening and terminal bytes. The [formation trial](POSITION.json) used the final headless build and strictly replayed all eight terminal saves. The results describe these fixed openings, seeds and controllers only.

The first opening comparison used inconsistent actor ordering between a live object and a decoded save. Both sides now use decoded snapshots. An early package check overlapped a temporary Unity runner before metadata existed. The retained check ran after runner removal. A later Unity test caught attack presentation clearing interruption text. The fix restores the message at impact. The rerun verifies the roll both on screen and in the journal.

Restore [probe files](probes/) under engine/artifacts/chant, removing the outer .txt suffix from scripts and the case list. Keep the .cs.txt suffix on C# inputs. From engine, compile with tools/Test-Foundation.ps1 using campfire_chant_native. Pass its run directory as CompiledRun to focus.ps1, run.ps1, concentration.ps1, final-replay.ps1 and preserve.ps1 in fresh PowerShell processes. Use final02 for the selected cases. Use run.ps1 with Full and Control for control01 and Full alone for candidate01. Run position.ps1 with Full using the two seed groups in POSITION.json. The drivers consume the earlier [staging commands](../2026-12-17-campfire-commander/victory.tsv). Historical checks require the original generated files under engine/artifacts/party and continuity. Run compare.py with control01 and candidate01, then position-summary.py.

Use unity.ps1 in a disposable laboratory worktree with distinct names for Play Mode and Build, then packaged.ps1 and verify.py. Run tools/Validate-Package.ps1 after temporary runner cleanup. Generated saves, images, caches and player binaries stay out of Git.
