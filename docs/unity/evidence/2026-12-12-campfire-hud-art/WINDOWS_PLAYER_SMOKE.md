# Updated Windows player: actual interaction and checkpoint verification

Status: **PASS for the bounded source132 smoke**. This does not complete the Campfire encounter, remaining class capabilities, final artwork, or engine qualification. Feint has not started. Current GPT review is recorded separately from execution.

The tested executable is `engine/artifacts/campfire-divine-smite/player-20261212T211808Z/CampfireAmbush.exe`, launched as PID 70164 with a 1600 × 900 client area. [Build result](PLAYER_BUILD_RESULT.json) and [binary inventory](PLAYER_BUILD_MANIFEST.json) identify it. Unity reports 199,826,371 build bytes; the inventoried directory, including debug files and the build report, is 200,066,889 bytes. The older running player was not used.

## Actual desktop interaction

Codex used the native computer-use API to physically click the running player, observing screenshots after actions. No player eval, runtime Pipeline, direct snapshot replacement, or test-only command injection drove these steps. Runtime Pipeline was disabled. A Windows security window existed separately but did not block the player; no firewall/network permission was granted.

1. In the fresh encounter, skip the Paladin's optional Mercy selection, choose Guarded, end the Paladin turn and choose Cleric Guarded. Save through Menu. This produces `before-smite.ddsave` at revision 5.
2. Click the illustrated Cleric Divine Smite tile and Deep Dwarf 5 in the scene. The result is one committed Smite at revision 6: enemy HP 68 → 63, Conviction 5 → 4, Action spent, and a visible completion notice naming Smite and its one-Conviction cost. Save through Menu as the `after-smite.ddsave` checkpoint.
3. End the turn to the Soldier, then use Menu → Load. Observe the Cleric turn, spent Action and Conviction 4/5 restored. Save again. `after-load.ddsave` and `after-smite.ddsave` have identical bytes and SHA256 `d02b2053fb0c58840f56ad5ba7ed088c0f4b05f386b81483d9cd8a57ee66b14c`.
4. Continue the Soldier and Thief turns using their required stance choices, then let all six enemy turns run. Screenshots visibly show movement, floating `−7 HP / BLUDGEONING` above the injured Thief, and `MISS`. The round advances normally.
5. In round 2, resolve Paladin Mercy/stance and continue to Cleric Guarded. Choose the existing Divine Invocation option for the injured Thief. The player visibly shows green `+7 HP / RECOVERED`, Thief HP 28 → 35, Conviction 4 → 2 and RP 9 → 6. Save as `after-invocation.ddsave`, revision 43.
6. End the Cleric turn, choose Soldier Guarded and save `continuation.ddsave`, revision 45, turn ordinal 12. This is continued gameplay from the restored encounter, not a reset.

The displayed standalone Smite HP/resource/completion result was observed. Its short-lived radiant popup was not captured in the desktop observations, so no standalone capture claim is made for that popup. Actual hit/miss/heal desktop screenshots are in the execution conversation. The retained 54-check Editor presentation report separately verifies Smite hit, miss, critical and color/arc behavior; those arranged Editor checks are not relabeled as standalone input.

## Read-only verification of actual player saves

[PLAYER_SMOKE_REVIEW.json](PLAYER_SMOKE_REVIEW.json) records **214 passing checks and 40 new actual player/enemy command receipts**. The external `CampfirePlayerSmokeReview.cs` helper loads the copied player files, verifies source132/TEST_ONLY and the chronological finite shared Conviction ledger, and replays every new receipt under its matching player or enemy authority. It does not modify the player, Editor scene or owner saves.

Both independent native replays equal every corresponding complete player checkpoint and produce the same final canonical SHA256 `4b363ed0e1121e67d997450cdfa3341233b6e759bad0764618cc31c8ba7c8372` and RNG state `2916098932`. Invocation requested 8 healing but actually restored 7 because the Thief reached maximum HP; feedback reports the actual gain.

[UI_EVIDENCE.zip](UI_EVIDENCE.zip) retains the five player saves, readbacks, helper, owner backup/restoration reports, and the separate Editor tests, captures and compilation artifacts. [UI_EVIDENCE_MANIFEST.json](UI_EVIDENCE_MANIFEST.json) binds every archived payload. The runtime log is retained in a redacted copy with its original local hash; only network/host identifiers are redacted.

## Preservation and limits

All six owner save/backup paths match their pre-smoke presence and bytes, including the original legacy save. Generated source132 smoke saves were moved into evidence. The Editor's invocation-time revision-1 snapshot was restored byte-for-byte without writing owner saves. The updated player remains open at the continuation point.

No new Editor errors or warnings appeared after cursor 632; final ground truth reports zero errors/warnings. Historical retained errors remain disclosed in [CONSOLE_STATUS.json](CONSOLE_STATUS.json). The player log has no exception/error match and contains one rendering warning about reducing additional-light shadow resolution to fit its existing atlas. This is not a zero-warning runtime claim or a measured performance pass.

The full-fight/history-bound issue, pre-initiative stealth, unfinished class capabilities, character creation and owner visual acceptance remain open. No broad engine, production-authority or final-game acceptance is inferred.
