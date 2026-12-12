# Campfire HUD artwork and targeting evidence — 2026-12-12

This is a bounded TEST_ONLY presentation delivery above accepted predecessor `7adc2f899aafbdf9f2e5442c84319e805ea0e24a`. It adds original companion portraits, illustrated ability tiles and clearer targeting feedback. It does not complete the engine, the Campfire slice, class capability coverage or production Unity integration.

The predecessor's GPT acceptance is retained in [GPT_PREDECESSOR_ACCEPTANCE.json](GPT_PREDECESSOR_ACCEPTANCE.json): UI-FEEDBACK-01 is closed at `7adc2f899aafbdf9f2e5442c84319e805ea0e24a`. The new Windows-player interactive smoke is now complete, with independent checkpoint verification passing 214 checks. Actual GPT message `eebabd4a-48f0-5289-b878-14a85b42f9df` now explicitly accepts this later increment and closes final bounded source132 acceptance at `482e52f0698426e9f9fc8d0854bb3c841b7ecaaa`; Codex concurs. See [FINAL_ACCEPTANCE.md](FINAL_ACCEPTANCE.md).

## Delivered presentation

- Four original portraits match the frozen roster ancestries: mountain-dwarf Paladin, nomadic-human Cleric, mountain-dwarf Soldier and shadow-goblin Thief. Appearance details remain provisional art, not new biography or rule authority.
- Four clickable party portraits and a larger selected-character portrait display current native HP and selection. The action bar retains every actually owned card, including inspectable unavailable abilities.
- One original 8 × 4 atlas supplies 32 illustrated cells. The 26 permanent presentation kinds map to distinct cells; contextual commands and a Thief weapon variant use additional cells. Art does not grant commands, equipment or features.
- Target cues distinguish a current admitted action, a conditional melee approach and an unavailable target. Repeated hover/aim updates are reduced while native revision changes still invalidate presentation caches. Confirmation continues to use a current admitted command.
- Menu, required Mercy/stance choices, cancellation and visible refusal feedback remain available. Inactive navigation cancellation no longer replaces unrelated menu/status feedback.

See [ART_NOTES.md](ART_NOTES.md), [ART_PROMPTS.json](ART_PROMPTS.json) and [INDEPENDENT_SOURCE_REVIEW.md](INDEPENDENT_SOURCE_REVIEW.md).

The exact predecessor [audit packet](GPT_PREDECESSOR_AUDIT.zip) and [review](GPT_PREDECESSOR_AUDIT.md) are retained; all four payload hashes match its manifest. [Build provenance](BUILD_SOURCE_BINDING.json) binds all 552 compiler inputs and five art textures to implementation commit `482e52f0698426e9f9fc8d0854bb3c841b7ecaaa`. The small [configuration snapshot](BUILD_CONFIGURATION.zip) retains the actual local settings separately, including preexisting dirty/untracked settings; clean-commit-only build reproducibility is not claimed.

## Retained validation

These are separate kinds of evidence; arranged Editor invocations are not physical mouse-input or standalone-player proof.

| Evidence | Actual result | Retained source |
|---|---|---|
| HUD artwork/layout | PASS, 313 checks; owner state restored and all three save families unchanged; rendered viewport 1918 × 709; constrained HUD width 1024 is explicitly not a window resize | `engine/artifacts/campfire-ui/art-20261212T211623699Z/report.json` |
| Targeting polish | PASS, 27 checks; arranged hover/aim/reticle calls and exact native-command comparison; owner state/saves restored | `engine/artifacts/campfire-ui/targeting-polish-20261212T211620554Z/report.json` |
| Route stop/refusal feedback | PASS, 40 checks; enabled-world route spent its final available step, stopped truthfully, and remained inactive afterward; no physical mouse claim | `engine/artifacts/campfire-ui/route-stop-20261212T211709720Z/report.json` |
| Divine Smite presentation regression | PASS, 54 checks; actual public View aim/confirm and save/load, genuine native setup, one Conviction cost, hit/miss/critical feedback and duplicate protection; no mouse-input claim | `engine/artifacts/campfire-playable/divine-smite-presentation-20261212T211713249Z.json` |
| Unity compilation | 9 assemblies, 552 source entries; Unity 6000.3.28f1; not compiling and no compilation failure at capture | [UNITY_COMPILATION.json](UNITY_COMPILATION.json) |
| Package structure | PASS, 19 static checks; 801 package assets / unique GUIDs; scope is structure only | `engine/artifacts/campfire-hud-art/static-20261212T211752585Z-7bdc36c3/results.json` |
| Focused shared-source regression | PASS, 1 case, 0 failures: `campfire_divine_smite_current_authority_pure_reads_and_atomic_refusals`; four C# assemblies compiled; 765 input hashes recorded | `engine/artifacts/campfire-hud-art/run-20261212T211752504Z-7f4fa39d/results.json` |
| Windows development build | Succeeded, 0 errors, 0 warnings; 199,826,371 reported bytes; scene `Assets/DecenniumTestOnly/CampfireAmbush3D.unity` | `engine/artifacts/campfire-divine-smite/player-20261212T211808Z/BUILD_RESULT.json` |
| Actual Windows-player interaction | Completed by actual mouse input at 1600 × 900 in new player PID 70164: Smite, save/load, all six enemy turns, round-2 Invocation and continued Soldier play | [WINDOWS_PLAYER_SMOKE.md](WINDOWS_PLAYER_SMOKE.md) |
| Independent player checkpoint analysis | PASS, 214 checks; 40 new actual command receipts replayed twice to exact player native bytes and RNG; original input files unchanged | [PLAYER_SMOKE_REVIEW.json](PLAYER_SMOKE_REVIEW.json) |
| Owner-file restoration | PASS: all six save/backup paths match original presence and bytes; Editor scene restored to original revision 1 without writing owner saves | `engine/artifacts/campfire-hud-art/player-smoke-20261212T211902Z/OWNER_SAVE_RESTORED.json` |

The HUD report includes captures for every class, aiming with visible feedback, the menu, constrained layout, required Mercy and required stance. Smite retains before/after saves and captures for its hit, miss and critical cases. Raw paths above identify the repository-relative artifact entries retained with reports, probes and supporting captures/saves in [UI_EVIDENCE.zip](UI_EVIDENCE.zip). The original source132 build and its earlier Editor evidence retain their original attribution.

## Failed attempts retained

1. `engine/artifacts/campfire-ui/targeting-polish-20261212T211207985Z/report.json` failed after 14 checks at “Conditional approach reticle is amber.” The LineRenderer's returned color channels were quantized to 8-bit values. The probe now permits one 8-bit channel step plus a small epsilon and records actual amber/red/green readbacks. This corrected the assertion; it did not change combat rules or replace the retained failed report. The later 27-check report passes.
2. `engine/artifacts/campfire-ui/art-20261212T211423323Z/report.json` failed after 285 checks at “Closing menu preserves status feedback.” This was a real presentation regression: an inactive navigation cancellation reposted “Movement cancelled.” The correction uses `Cancel(Active ? "Movement cancelled." : "")` for the navigation-cancel event, while explicit refusal reasons still always refresh feedback. The later 313-check report passes. Both attempts report restored owner state and unchanged saves.

Earlier accepted failure evidence, including the predecessor's unsupported hot-recompilation behavior, remains in its original evidence set and is not rewritten by this delivery.

## Completed Windows-player smoke

The actual executable was `engine/artifacts/campfire-divine-smite/player-20261212T211808Z/CampfireAmbush.exe`, new process PID 70164, rendered at 1600 × 900. Actual mouse interaction selected the Cleric's Guarded stance and targeted Deep Dwarf 5 with Divine Smite. The native checkpoint confirms one paid action, target HP 68 → 63 and shared Conviction 5 → 4. HP, pool and outcome text were observed; the transient standalone Smite popup was not captured and is not claimed as screenshot evidence.

Menu Save → End Turn to Soldier → Load → re-save restored the exact post-Smite file: both checkpoints hash to `d02b2053fb0c58840f56ad5ba7ed088c0f4b05f386b81483d9cd8a57ee66b14c`. No duplicate Smite or pool payment appeared. Play then continued through all six enemy turns; conversation captures include a floating `−7 HP BLUDGEONING` on the Thief and `MISS`. In round 2, Paladin Mercy was skipped and Guarded chosen, then Cleric Guarded and Divine Invocation healed the Thief 28 → 35 with visible green `+7 HP RECOVERED`. Conviction changed 4 → 2 and RP 9 → 6. The player continued to Soldier, chose Guarded and saved.

The independent native analysis reports 214 passing checks. It replays all 40 new actual receipts twice; both replays exactly match the player continuation bytes and RNG. Final native SHA-256 is `4b363ed0e1121e67d997450cdfa3341233b6e759bad0764618cc31c8ba7c8372`, with RNG state `2916098932`. This is independent native verification of the actual player checkpoints, not a second GUI run. All six owner save/backup paths were restored to their original byte content or absence; the Editor's original revision-1 scene was restored without owner save writes.

## Acceptance and remaining scope

GPT review and final bounded source132 acceptance are complete. Owner final visual acceptance, unfinished class capabilities and full-fight/encounter-closure qualification remain open. Thief Feint has not started; this delivery stops here. The smoke demonstrates a bounded connected continuation, not a completed fight or engine. No successor gameplay module is authorized by these supporting checks.
