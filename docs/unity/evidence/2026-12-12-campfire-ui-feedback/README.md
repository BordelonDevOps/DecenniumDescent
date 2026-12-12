# UI-FEEDBACK-01 correction

This follows compact HUD candidate `0a1fe3c0b9060400d752236dd4bfa6f9cd305dcb`. GPT's actual review in Unity Rules Engine Development Part 3 (message `d078fa30-fa53-58a8-9c87-d8d30e13a96c`) approved scope but required visible movement-stop/refusal feedback and removal of stale Approaching status. Its complete retrieved response is retained here. This is a presentation correction, not a native mechanic or engine-completion claim.

## Change

Only three Unity presentation sources changed: CampfireAbilityTargeting.cs, CampfirePointAndClick.cs and CampfireAmbush.uss. Feedback is visible while aiming and positioned above the actual targeting panel. Reason-bearing routing cancellation clears stale targeted approach intent before displaying its reason. Successful arrival retains the existing completion path. Repeated identical refusals refresh the notice after a fresh aim clears old text. No command predicates, native authority, source132 mechanics, schemas or saves changed.

## Evidence

- Actual Unity 6000.3.28f1 recompilation succeeded; final inventory records 9 assemblies and 551 source entries.
- Final live Editor probe: **40 checks pass**, frames 340–418. Six genuine source132 setup commands choose empty Mercy, Aggressive stance and spend 20 of 25 feet in four lawful steps. The actual route commits its final 5-foot step, remains out of range, stops, removes stale aim and visibly explains unavailable movement. Twelve subsequent frames submit nothing and preserve exact state/RNG bytes. A repeated refused approach also publishes the same reason without commands or state changes.
- Invalid-target refusal remains visible above the aim panel. This part uses arranged UI invocation with live pointer sampling temporarily suspended; it is not a physical mouse witness. Actual route updates run with the world enabled.
- The original active snapshot was restored byte-for-byte. All six existing/absent owner save-family files remained unchanged. No save migration or repair.
- All 765 native inputs still match the retained source132 baseline. Required static package validation and one headless authority/pure-read/atomic-refusal case pass. No broad native regression rerun.
- Independent static review found no remaining confirmed blocker; it did not run Unity.

## Retained failed attempt and reload limitation

The first probe attempt failed before any route step: recompiling during active Play Mode had cleared the nonserialized visualSettled delegate. Readback showed 10 bodies and an enabled navigation component, but no delegate. The retained console records 397 NullReferenceException entries from CampfirePointAndClick.Update during this failed attempt (20:44:35–20:44:47 UTC). Owner state and saves were restored despite failure. This was not called a pass or hidden by clearing logs.

The owner snapshot was then preserved outside owner saves, Play Mode stopped, final code compiled, a fresh Play Mode started and the exact snapshot restored. The final probe passed. Its explicit preflight now rejects an uninitialized presenter. Hot recompilation inside a running encounter remains unsupported by this correction; use a fresh Play Mode entry after code compilation. Final console ground truth reports 0 errors/0 warnings; historical buffer entries are retained.

## Limits and review

Earlier HUD86, Smite54 and compatibility19 results remain attributed to their original source versions. This check does not replace standalone Player testing, full-fight or source132 final acceptance. No new Player built here. Finished portraits/icons, final owner visual acceptance and character creation remain open. Nexus references are recorded in [the design note](../../CAMPFIRE_UI_VISUAL_REFERENCES.md); no mod was installed or copied into Unity. GPT review of this correction is pending submission of the exact pushed commit.
