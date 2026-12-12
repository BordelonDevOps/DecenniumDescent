# Bounded source review — HUD art and feedback

Reviewer: `ui_reference_audit`. Baseline: accepted `7adc2f899aafbdf9f2e5442c84319e805ea0e24a`; current uncommitted presentation candidate. This is a read-only source/retained-report review, not GPT acceptance or a Unity/player execution claim.

Independence disclosure: this reviewer implemented the portrait View/USS layout and authored the external HudArt probe. The loader, illustrated-icon integration, targeting polish and inactive-navigation fix were authored by other agents and were independently inspected here. This is not an independent audit of the reviewer's own layout implementation or an exhaustive transitive engine audit.

## Findings

No confirmed blocker was found in the inspected loader/icon/cancellation boundaries.

- `CampfireHudArt` only resolves known portrait IDs and static atlas cell mappings. It does not write native state, grant equipment/features or submit commands. Resource loading and texture caching remain presentation behavior inside the existing TEST_ONLY guard.
- The 8 × 4 mapping converts row-major top-origin indices to bottom-origin UVs correctly. A one-pixel inset avoids sampling the cell boundary. The 1774 × 887 source aspect ratio yields square atlas cells; images use a Texture2D and UV rectangle directly, so unused Sprite metadata does not choose the image region.
- `CampfireAbilityIcon` preserves its public constructor and PickingMode.Ignore. It adds an illustrated child when available and retains the existing procedural fallback otherwise. Card ownership is still projected by the established action catalog.
- New targeting hints describe a melee approach as conditional. `AimCommand()` still searches current admitted options, and `ConfirmAbilityTarget()` still executes that existing command. Aim caching includes native revision changes. Color and wording do not make an unavailable attack executable.
- A reason-bearing route stop clears active approach intent before publishing its reason. Successful arrival still uses the reasonless route cancellation path, preserving the information required by `TryFinishTargetedApproach`.
- The new navigation-event guard reports cancellation only when `Active` was true. All event callers also clear ability targeting. Inactive cancellation still clears route fields but preserves unrelated menu/status text. Explicit refusal cancellation and unconditional `Hint` refresh remain intact, so repeated identical refusals still display.
- No changed paths were observed under `Runtime/` or `Laboratory/Model/` against the baseline. Existing native qualification is retained; this inspection does not replace that qualification.

## Retained-report assessment

The final reports record 313 HUD checks, 27 targeting checks, 40 route-stop checks and 54 Smite presentation checks passing with their stated preservation guarantees. Their scopes distinguish arranged API/reticle invocation from physical mouse use. The focused headless result covers one named current-authority/pure-read/atomic-refusal case, not the whole regression suite. Static validation covers package structure. Unity compilation records 9 assemblies/552 source entries. The Windows development build succeeded with zero reported errors and warnings.

Two failed attempts remain meaningful evidence: the targeting color assertion was corrected for actual 8-bit channel quantization, while the HUD menu assertion exposed and led to a real inactive-cancellation feedback fix. Neither failed report should be deleted or relabeled as passing.

Final player interaction, Smite/Conviction/save-load continuation, owner visual acceptance and current GPT acceptance remain outside this review's completion claim.

## Reviewed source fingerprints

These SHA-256 values bind this review to the files inspected; any later code change requires scope reconsideration.

| File under `engine/com.decennium.foundation/Laboratory/Unity/` | SHA-256 |
|---|---|
| `CampfireHudArt.cs` | `718d70e7a025433cf0b8ca8633dbec7dda83014a8fc92a5e418c6ab07ddb5f17` |
| `CampfireAbilityIcon.cs` | `d2a4f09300833db0060ad166f9e60c39632d836dc48470de30862f5d5ed82b2e` |
| `CampfireAbilityTargeting.cs` | `fc16b4794213881856da00d4f181fea7121a08493deb62d10d2ea4ea121a9797` |
| `CampfirePointAndClick.cs` | `8ee7126659a5c564b4b9a157c2440951c71c00e1f12e5b01495abcf9766ec7f5` |
| `CampfireTacticalWorld.cs` | `8e4bc796cc7c5d2d4f4985744e9a8023e247e1b0fa899fefb154ec3abdc37421` |
| `CampfireAmbushView.cs` | `54de68dcbaa5ea65a17abff8d935ed19f3ce1cc1402d921ca000222fa3ff89d6` |
| `CampfireAmbush.uss` | `c5e5111a1ad78da01a87ef48c80ef0336ddf1502152a6a1d399c7597d971a17c` |
