# Campfire UI reference and compact combat HUD

Owner direction: use BG3/ImprovedUI as the visual reference for both combat and character creation, combat HUD first. This is a bounded presentation pass; character creation and final visual acceptance remain open.

## Reference

The supplied ImpUI Patch 8 CC fixes ZIP contains one Larian LSPK v18 package with27 entries. Read-only inspection found character creation, appearance, level-up, respec, hireling and notification XAML, plus supporting metadata and one512x288 publishing logo. No combat hotbar or self-contained theme is included; BG3 Core assets/bindings are absent. Nothing from that package was installed, executed or copied into the game. The owner's earlier BG3 combat screenshot guides the combat arrangement. Archive SHA256: faa18a2213be706bd466f1c8da17919acaa8a0cb4820eedec4a977fa1e5414ce.

## Change

Four native-selected party cards now sit horizontally beside a compact, width-limited hotbar. Weapons, class abilities, common actions and equipment each have a distinct group. All owned cards remain inspectable, including unavailable cards and their existing explanations. Equipment commands remain explicit native payments. Hover details replace crushed captions. Original icons now distinguish standing, dropping prone, disengaging, weapon handling and equipping/removing a shield. The targeting prompt is smaller; Save/Load/Restart and camera help are behind Menu. Opening Menu cancels stale aim/routes without native mutation. File-operation feedback stays visible.

The four presentation files are the only gameplay-project source changes. All765 frozen source132 native compiler input hashes still match99ea180e3. No new source authority, ability, engine schema, persistence behavior, UI framework, package or art assets.

## Retained validation

- Actual Unity6000.3.28f1 compilation:9 assemblies /551 source paths; final inventory retained.
- Live Editor layout/menu probe:86 checks pass; four class card inventories, hit areas, horizontal party strip, compact targeting, unchanged state from selection/menu, Menu feedback, required Mercy and stance choices, and1024-logical-pixel panel layout. The narrow capture constrains the panel within the existing1918x709 Game view; it is not a standalone1024-resolution test. State restored; owner save files untouched by this probe. Input was temporarily disabled only for controlled aim/layout inspection, not claimed as a physical mouse witness.
- Existing source132 Smite presentation probe:54 checks pass, including actual native target/commit, hit/miss/critical feedback and byte-preserving save/load with file restoration. This was before the final icon/feedback-only corrections; no native change intervened.
- Existing target-intent probe:19 checks /28 actual frames pass on source128 compatibility; before final feedback-only correction, scope preserved.
- Required package validation passes. One focused headless authority/pure-read/atomic-refusal case passes; this is not a broad native rerun.
- First visual pass exposed excessive class-column expansion and clipped second rows. Second pass capped dock/column widths and corrected stylesheet specificity/padding. Final captures show the smaller dock, readable unclipped controls and no aiming-feedback overlap.
- Three initial layout-probe attempts retained: aim inspection was overwritten by live world pointer polling. The external probe was corrected to suspend CampfireTacticalWorld input for the arranged aim inspection; no gameplay fix was made for that probe artifact. Final86 checks pass.
- Independent static review found one menu-feedback issue, corrected and re-reviewed. Actual GPT scope guidance055d09cf-361c-5a78-a34b-ee81a21132d9 is retained; it is guidance, not final inspection/acceptance.

## Remaining

This is a layout/interaction improvement using existing placeholder crests and original line icons, not finished BG3-quality portraits/art or final owner visual acceptance. Character creation is authorized as the next visual area but not implemented by this pass. No replacement standalone Player was built here. Earlier source132 Player launch evidence does not validate this revised HUD; final standalone Smite/Conviction/save-load/continuation acceptance remains open. Thief Feint and other new rules have not begun. Existing full-class/full-fight/ambush-entry and engine completion gaps remain unchanged.
