# Campfire presentation — bounded correction review

**Verdict: ACCEPTED_BOUNDED_INCREMENT.** UI-RESTORE-01, UI-CHOICE-01 and UI-HOST-01 are closed. No concrete remaining blocker was found within these three corrections. This closes the three blockers from the original bounded presentation review; its scope and other limits remain unchanged.

Reviewed on December 10, 2026. Acceptance binds the exact correction packet and included source bytes:

- `Campfire_UI_Corrections_2026-12-10.zip`: 2,189,216 bytes; SHA256 `8ee4d3260c0522711086b17a304a22c4baef85e030e49ed1458a79565021f30f`.
- 57 manifested payloads plus `MANIFEST.json`: 58 entries. CRC, every payload size/hash and absence of unlisted payloads independently checked.
- Declared delta base: `1ac08e268113c189bb040515ef67847898607638`. No new correction commit SHA was supplied or inferred. All five patch file old/new Git blob prefixes match the original packet and corrected full files.
- Original reviewed packet remains `cafac2dfaa82d3a26e234f484d718b89d03c32bfe053cc5234c80add07dbcda3`.

## Findings closed

| Finding | Source disposition | Retained focused evidence |
|---|---|---|
| UI-RESTORE-01 | Successful Load/Restart emits `StateReplaced` after refresh. World reconciliation bypasses revision/selection caching, snaps positions, resets transient movement/action/animation, refreshes equipment/life/labels/markers and clears active cosmetics without recording a combat event. | Genuine different-history revision-4 loads verify exact native bytes, all ten world positions/labels, selection and legal markers. Replacement notifications do not emit ordinary commits or add popups. |
| UI-CHOICE-01 | Command Step identifies decline, responding character and accepted coordinates. Reposition tooltip explicitly separates its choices from ordinary ground routing. | Screenshot visibly contains decline and two different destinations. Two actual `View.SubmitOption` accept/decline submissions each commit once and match the same command in a separately restored native session byte-for-byte. |
| UI-HOST-01 | Downed/dead summaries explicitly say the encounter remains active. Both presentation-based execution gates are removed. Actual native authority/options continue to govern progression; no closure or life rule is added. | Detached classifier controls are labeled accurately. A genuine 50-command first-downed route reaches a living-zero-HP Thief; strict restore and matching subsequent native enemy continuation pass. |

Source references and old/new byte identities are retained in `CLOSURE_FINDINGS.json` and `SOURCE_DELTA_BINDINGS.json`.

## Evidence and inspection limits

I inspected the correction patch, complete changed source, focused test/probe source, reports and pending-choice screenshot. I independently performed archive/manifest/reference hashing. I did **not** compile C#, run native gameplay, execute Unity tests or Play Mode, launch the Windows player, or execute supplied scripts. The execution results below are inspected retained coordinator evidence.

- Three focused Edit Mode cases passed.
- Presentation regression V2 passed 265 checks with 13 genuine setup commands and two View commits. This is API-driven Play Mode evidence, not mouse evidence.
- Repeated visible smoke passed 82 checks, 39 commands and 25 enemy commands. Static, compilation, console and the selected native check reports pass.
- Corrected Windows Development build reports 191,845,879 bytes, zero errors and zero warnings. Standalone observation is startup-only; no corrected-player response/restore mouse execution is inferred. The compact supplement does not include the executable for independent binary inspection.
- Active-old-popup clearing is source-inspected. All focused replacement observations began with zero active popups, so this is not an executed active-bubble witness. Every damaged/equipment/dead reset combination is not separately claimed.
- `REVIEW_FIXES_FINAL_DELIVERY_VERIFICATION.json` independently matches SHA256 `fe0f2087158eb00fbefe8d4106740edaeaa7b0bd436d2c17b3ab99624436b026`. Its current guide binding matches. Historical executable hashes were not captured; the corrected guide no longer claims otherwise. The earlier record remains historical.

## Carried issue and unchanged boundary

The original 400-transition attempt remains **Failed: Rejected/PolicyFailure**, at 135.3602021 seconds, with no localized failing command. The separate 100-transition continuation from revision 51 to 151 did not reach an all-down living side and does not disprove that failure. Retain it as an open broader-history issue requiring diagnosis before a complete-fight claim. It is not converted into a pass by this review.

Source128 remains selected. Compiled, inactive source129 remains unaccepted. Missing class abilities, ambush approach/rolled entry, full fight, encounter closure, production and whole-engine completion remain outside this acceptance. No new module, broad regression restart or native prerequisite is imposed by closing these presentation findings.

The reviewed presentation plus this exact correction may proceed through the existing retention/publication flow. This review does not itself attest a Git commit, push or remote verification that has not yet been supplied.
