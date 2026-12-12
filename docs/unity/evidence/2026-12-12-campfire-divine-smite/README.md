# Source132 — Cleric Divine Smite review candidate

Status: implemented and qualified in native C# and the actual Unity Editor. The original Windows build and bounded GPT code/evidence review remain retained below. A newer HUD/art Windows build has now completed actual mouse-driven Smite, exact save/load and connected continuation; independent player-checkpoint analysis passed 214 checks. Actual GPT message `eebabd4a-48f0-5289-b878-14a85b42f9df` approved final bounded source132 closure at `482e52f0698426e9f9fc8d0854bb3c841b7ecaaa`; Codex concurs. See [final acceptance](../2026-12-12-campfire-hud-art/FINAL_ACCEPTANCE.md). No successor has started. See the [current HUD/player evidence](../2026-12-12-campfire-hud-art/README.md).

## Delivered behavior

The owned level 4 Cleric can select the new Smite icon and click one legal enemy. This is the agreed ranged nonweapon divine technique, costing one Action and one point from the existing shared Conviction pool even on a committed miss. The supplied Cleric uses PB+WIS (+6), a 60 ft hard cap, and 1d8+4 radiant; criticals roll 2d8+4. It does not become a weapon attack, an ordinary spell, or Paladin Smite. Native conditions, defenses, life consequences, authority, command idempotency and deterministic RNG remain authoritative.

The UI shows current/max Conviction, cancels stale aim and navigation, and submits the currently admitted target command. Actual HP/TEMP changes drive radiant-colored arcing feedback; actual criticals enlarge the orange header/number while retaining the radiant caption color. New encounters select source132 and a distinct save name; supported older encounters retain their original profile. Source129/130 remain inactive.

## Evidence and disposition

| Gate | Observed result |
|---|---|
| Source agreement | Actual GPT messages eac2502e-65ea-59f2-bca5-6a17ab05732c and 87125da6-ace5-5cae-8df5-b1abc5c8472f retained in GPT_SCOPE_CONCURRENCE.md; exact contract ZIP and bindings retained |
| Native compilation | Four initial C# assemblies compiled; corrected tests rebuilt against three byte-identical native assemblies |
| Final source freeze | All 765 input path/hash entries match the integrated Engine checkout |
| New native groups | 7/7 PASS, including hit/miss/critical, real stances, close-hostile/Prone, authority/purity, finite exhaustion, actual earned zeroHP/Wound and labeled component/invalid-save controls |
| Connected continuation | Two 93-command sequences (Invocationâ†’Smite and Smiteâ†’Invocation), each passing fresh, restored genesis, earned intermediate restore, retry every command, and restore every command modes |
| Affected native groups | 10/10 PASS: fire, Healing Rite, Invocation, genuine roster melee, Reposition and Sniper coverage |
| Retained saves | Three actual prior source131 saves round-trip and strictly restore unchanged; actual retained source128 checkpoint also loads in the live target-intent probe |
| Static package | PASS on final inputs |
| Actual Unity compilation | 9 assemblies, 551 source entries, compilation clean; this is separate from native test compilation |
| Actual Unity View | 54 checks PASS: off-turn, legal/invalid target, switch/cancel, paid hit/miss/critical, exact native equality, exhaustion, restore and actual fixed-seed save/load |
| Actual inherited fire View | 101 checks PASS on source132, including movement-fire damage, red popup, strict restore and retry |
| Existing target-intent View | 19 checks PASS across 27 actual frames using the retained source128 checkpoint |
| Actual Editor mouse | Physically clicked Smite then Deep Dwarf 1: exactly one native UseDivineSmite, hit 5 HP, Conviction 5â†’4; readback equals independent same-command execution |
| Original Windows Development build | Succeeded; 0 errors, 0 warnings; 191,948,099 reported bytes; original binary inventory retained. This remains evidence for the earlier build, not the newer HUD/art player |
| New standalone interactive smoke | Completed in the newer HUD/art player: actual mouse-driven Smite, one Conviction cost, exact save/load and continued round-2 Invocation/Soldier play. Independent checkpoint analysis PASS 214; 40 actual receipts replayed twice to exact native bytes/RNG. [New player evidence](../2026-12-12-campfire-hud-art/README.md) |
| Actual GPT review | Original bounded code/evidence review complete: no additional blocker (message f94b4595-aa69-55e0-b337-ea6bfefcee5b). UI-FEEDBACK-01 was subsequently closed at accepted predecessor 7adc2f899. Final bounded source132/current HUD-player acceptance is CLOSED by actual GPT message eebabd4a-48f0-5289-b878-14a85b42f9df at 482e52f0698426e9f9fc8d0854bb3c841b7ecaaa; source/report/hash review, not fresh reviewer execution |

NATIVE_EVIDENCE.zip retains initial and final frozen inputs, compiled binaries, reports, saves, helper scripts, independent reviews and all failures/corrections. UNITY_EVIDENCE.zip retains public-View reports, snapshots, screenshots, owner-state preservation and the separate actual-mouse witness. CHANGED_AND_PRESENTATION_SOURCE.zip supplies changed source plus presentation context. Direct JSON copies make the main results inspectable without extracting the archives. PLAYER_BINARY_INVENTORY.json identifies the local build; the large player/cache is not committed.

## Limits preserved

- TEST_ONLY, source-bound bounded scenario; no production or complete-engine promotion.
- The shared pool is chronological and finite. No refill, rest producer, generator or new recharge was added.
- Smite retains a MagicalClassAbility activity for its actual owning turn, including a paid miss. The accepted Cleric has no reachable positive Dissonance producer. Zeroâ†’zero End/persistence evidence does not prove positive-strain cooling suppression; that remains future work when such a producer becomes reachable.
- Detached range/cover/condition/defense controls are labeled components, not reachable encounter history. Constructor/encoder rejection does not imply exhaustive decoder fuzzing.
- Nondefault RNG seeds in the View probe are explicit native test controls with explicit-seed restore. The actual scene's public Save/Load proof uses its fixed seed 1. No seed-picker feature was added.
- Public View calls and actual physical mouse input are separately identified. Unity NUnit Edit Mode was not run; native headless tests and live Play Mode evidence are not relabeled as that gate.
- Independent reviewers disclose their authored components and static/report-only limits. The two initial test mistakes and a pre-build struct-initialization correction are retained, not erased.
- Full class coverage, pre-initiative approach/stealth, complete fight/encounter closure and final Campfire presentation acceptance remain open. Thief Feint has not started.

## Owner state

The pre-update source131 scene at revision 7, selected Soldier, was preserved under engine/artifacts/campfire-playable/owner-before-divine-smite-20261212T173259615Z.*. Actual View probes restore their invocation-time session and save/backup bytes or absence. Mouse setup/restore does not write owner saves. Existing unrelated documentation and Unity settings edits remain outside this change.

## Actual GPT disposition retained

[GPT bounded review](GPT_BOUNDED_REVIEW.md), its exact [downloaded packet](GPT_BOUNDED_REVIEW.zip), [message identity](GPT_BOUNDED_REVIEW_MESSAGE.json), and [verdict](GPT_BOUNDED_VERDICT.json) are retained. All four packet payload hashes were verified. Codex concurs with the bounded disposition. The native and earlier Editor reports retain their original source/build attribution. The newer HUD/art player has now completed the requested standalone interaction and continuation; its separate [214-check checkpoint report and mouse witness](../2026-12-12-campfire-hud-art/README.md) are retained and accepted in the [final GPT review](../2026-12-12-campfire-hud-art/GPT_FINAL_REVIEW.md). The Smite transient popup was not captured in the standalone run: observed target HP, pool and outcome text plus retained native checkpoints support that claim. Conversation captures separately show floating enemy damage, MISS and green Invocation healing. Owner final visual acceptance, full-fight qualification and unfinished capabilities remain open; Thief Feint remains held.
