# Campfire cancellation fix and fresh-fight diagnosis

The cancellation wording and Soldier shot presentation are corrected and GPT accepted those bounded changes. A genuine fresh source 133 / seed 1 playthrough reached **round 7, revision 249**, where ordinary movement became unavailable because its reserved history space exceeded the current envelope. **Combat did not finish. This is not serviceable-demo or full-fight acceptance.**

`CampfirePointAndClick.OnNavigationCancelled` now distinguishes three cases. A queued route says “Route canceled.” A real ordinary step says it remains unfinished; a pending tactical response says to resolve that response. Cancel still clears presentation intent only. Native costs, work, movement, authority, rules, verification mode and save schema are unchanged.

## What was actually demonstrated

| Phase | Evidence |
| --- | --- |
| Fresh secured preparation | Actual revision 0; Soldier loads 5 bolts leaving 25 reserve after removing/dropping his shield; Cleric draws her mace; Thief Hides. No arranged checkpoint was installed. |
| Approach and contact | Native detection starts rolled initiative at revision 28; all six Deep Dwarves become visible through party sight by revision 35. |
| Mouse-driven combat | Through revision 129, all four companions use offensive commands: Thief melee, Cleric Divine Smite, Paladin sword/Merciful Smite, Soldier crossbow. Paladin pays 2 RP, dwarf 6 falls 68→55 HP, Thief heals 9→11 HP; later the Thief becomes living at 0 HP. |
| Logged API-assisted continuation | The same session continues after revision 129 through current admitted View commands and the existing enemy host. Thief and dwarf 6 subsequently die; Soldier is downed. Cleric exhausts Conviction and retrieves her carried mace. This portion is not mouse-only play. |
| Real stopping point | At revision 249, Cleric has 25 HP with 30 ft displayed but cannot make an ordinary step. Paladin has 40 HP, Soldier is living at 0 HP, Thief and dwarf 6 are Dead; five enemies remain. No forced terminal state or changed limit. |

The exact owning read-only movement query returned `ContinuationCapacityReached`; it never submitted the candidate or altered native bytes. With 10 actors, the guard reserves 11 move records and 298 receipts. Current 54+11 exceeds 64; 249+298 exceeds 512. The separately inspected 128-start cap was not reached. The separate legacy/public admission probe returned `UnsupportedOperation`, retained independently from the owning capacity query.

The Soldier committed five shots, consuming all five loaded bolts: four native misses and one noncritical hit causing 9 HP loss. His final state is living at 0 HP. The assistant continuation incorrectly advanced him toward enemies after firing, and the camera often framed another character. Those choices make this an unsuitable ranged-tactics or balance demonstration. Source inspection also confirmed that the original presentation had firing animation bindings but no launched bolt/tracer. See the [Soldier review](SOLDIER_REVIEW.md) for the exact ledger and subsequent native readback.

The separate presentation correction adds visible bolts for new disclosed Soldier ordinary/Sniper records, and actor-labelled hit/miss journal entries for all new disclosed ranged records. Native attack identity prevents duplicate bolts; load/replacement/disable clears active tracers. Automatic enemy work is paced by a 0.9-second real-time deadline set after completed work. Popup visual age advances by at most 0.05 seconds per presentation update, preserving its arc across a slow native operation; the full pool recycles the greatest age. These are cosmetic timing changes, not game-clock or rule changes. They are not retroactively attributed to the original playthrough.

## What still prevents a serviceable demo

1. **The full-fight history envelope:** this actual run lost ordinary movement mid-fight. It needs a supported solution that preserves older saves and replay, not a silent limit change.
2. **A truthful encounter ending:** the scene does not yet admit a native encounter-closing operation; current all-down/dead labels keep the encounter active.
3. **Responsive turns:** 62 measured enemy host calls took 3.08–5.88 seconds, median 4.30 seconds. The timer includes option discovery/assessment and command submission; it does not isolate their individual costs. Fifty party View executions had median 4.48 seconds. These are Unity Editor observations, not a standalone-player benchmark.
4. **Clearer action windows:** blocked actions give generic reasons; the Mercy confirmation can disappear into its scroll area. The HUD also fails to explain the actual capacity refusal beside its remaining-feet display.
5. **Remaining tactical/visual coverage:** greedy enemy detours, the missing live-Overwatch attack trigger, incomplete level 4 kits and owner visual approval remain open. The movement stop above was confirmed as capacity, not attributed to a routing algorithm.

This was one scouting approach followed by a selected continuation strategy, not a balance qualification. The Thief advanced ahead of the party. Passing checks and retained fixtures do not establish game completion.

## Verification and review

- Cancellation probe: 13 PASS checks, with exact native-byte preservation for queued, moving and suspended-step cancellation. The pending tactical-response branch is source-inspected only.
- Diagnostic compilation: 9 Decennium assemblies, 572 source entries; exact source and DLL hashes retained separately from the subsequent visible-shot correction.
- Fresh trace replay: PASS. One independent genesis replay reproduced all 249 actual commands and captured checkpoints exactly; codec restore at revision 247 plus the final two commands reproduced revision 249. Input captures remained unchanged. Actual, replayed and continued final SHA256: `96a57a571ea9e328036a8ee047b8e9fe32ec78557d4f7bd63635fac9ab616583`. No redundant second complete replay was performed.
- Initial visible-shot probe: 42 PASS checks for genuine ordinary and Sniper miss records, long-frame birth, disclosure, duplicate suppression, load cleanup and native-byte preservation. GPT then identified the separate automatic-enemy timing gap; this initial report alone did not qualify it.
- Final timing probe: 31 PASS checks, with 61 actual camera-render samples and 10 distinct visible bolt positions before two natural automatic enemy commits. The blocking enemy frames measured 3.497 and 3.653 seconds; those are frame intervals, not isolated Core execution timings. A genuine enemy melee hit produced a 13 HP bludgeoning popup. Eleven unchanged historical commands (receipts 203–213, from baseline 202) reconstructed the real revision-213 Sniper hit; it displayed 9 piercing HP loss, with no MISS or critical claim. The report's 13 explicit commands comprise two actual View submissions and eleven replayed receipts; the two natural automatic enemy commits are additional. These were separate arranged temporary-session witnesses, not another fresh mouse playthrough. Owner bytes/session and input files were restored unchanged.
- Updated Windows Development Player: build succeeded with zero errors and warnings; 200,143,243 reported bytes. Local folder: `engine/artifacts/campfire-fresh-fight/player-20261213T151715380Z`. Startup was visually checked in the actual player: fresh preparation at 00:00:00, four companions, Soldier selection and equipment/preparation window. No gameplay command or save was issued during that startup check. The player remains open for the owner. Exact output hashes are retained in `PLAYER_FILES.json`.
- [GPT cancellation acceptance](GPT_CANCELLATION_REVIEW.md): `ACCEPTED_BOUNDED_CANCELLATION_WORDING`, response `24c316ff-0f83-5035-aa2e-721ce289e5ec`.
- [GPT endpoint acknowledgement](GPT_DIAGNOSTIC_ACKNOWLEDGEMENT.md): stopping at the actual capacity boundary was appropriate; full-fight/serviceable completion remains OPEN.
- [Final GPT disposition](GPT_FINAL_REVIEW.json): `ACCEPTED_BOUNDED_CANCELLATION_AND_SOLDIER_SHOT_PRESENTATION`; `BOLT-TIMING-01` closed within that scope. Response `d104eca0-dfdd-52a7-b173-eb59f96dc927`. GPT reviewed the supplied deltas/report excerpt; it did not independently execute Unity, inspect screenshots or verify full-file hashes. Codex concurs and separately completed the Windows startup observation.
- [Detailed observed and source-confirmed gaps](OBSERVED_GAPS.md).

No successor module, Feint, capacity expansion or verification-mode change was started. The pre-run owner encounter was preserved separately; these diagnostics do not overwrite the owner's save slot.

`FRESH_FIGHT_AUDIT.zip` contains the actual trace, helper code, reports, presentation witnesses and changed compiled payloads. Its source bindings reference the separate, hash-verified `DIAGNOSTIC_COMPILED_SOURCE.zip` beside it; the older build is stored once. Artifact links in the detailed notes identify the original local files, whose copies are retained under matching `artifacts/` paths in the audit ZIP. Editor startup was interrupted by a corrupted generated `Library/ArtifactDB`; that cache was backed up and rebuilt through Unity before the final probe/build. No game source or retained save was removed during recovery.
