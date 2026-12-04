# Campfire actual-weapon melee and Heavy Blow

This increment connects the accepted source-built roster to actual melee, physical handling, required selected effects, and persisted combat choices. It follows accepted roster implementation `9ec40e1d1` and acceptance/publication `680643d9e`. Actual GPT runtime review is still pending; local qualification is not acceptance of the complete Campfire slice or engine.

`CampfireSourceScenario.CreateMeleePolicy` explicitly selects TEST_ONLY wire 118 over shared runtime schema 61. Accepted `CreatePolicy`, wire 117, older factories, and their saved bytes remain supported. The calibration retains its existing five-by-five floor with blocked cell `(2,1)`, fixed calendar, and exposed actors. This is not the final campfire scene, initiative, scouting, or ambush procedure.

## Implemented behavior

- Actual PC longsword, mace, dagger, shortsword, and javelin melee uses the owned physical item, lawful STR/DEX choice, source training, current hands, reach, damage type, and paid Action. Versatile use requires an actually available second hand.
- Each of the six Deep Dwarves uses its own issued warhammer for Heavy Blow: printed +5 and 1d10+2, or 2d10+2 critical. Active general modifiers remain separate. Heavy Blow grants no Press, Multiattack, or knockdown.
- Body draw/stow and whole-item drop/pickup pay ordinary interaction costs. A second interaction spends the Action. Support-grip release is free. Real shield doff/don costs an Action. Actual crossbow drop/pickup supports the Soldier's dagger; crossbow body storage stays unavailable.
- Current held, stowed, and ground readiness persists with item ownership/custody. Genuine knockout/death drops held weapons and crossbow while retaining worn shields. Current authority is checked before matching receipts.
- Source Thief finesse hits apply qualifying own-turn 2d6 Sneak Attack and selected ignore-one flat DR. Raw disadvantage prevents Sneak even if canceled. Critical doubles eligible dice only.
- Source Cleric Aura retains actual owner, qualification, Wound roll and RNG evidence, including zero contribution. Pending knockout uses the original qualification. Ranged Wound causes refer to actual attack identity.
- Source Soldier stationary Shield Trained DR follows actual movement and regular starts. Source-selected level-four Command Step remains an optional explicit offer; only a genuinely paid Action receipt can support it. The first free handling receipt cannot acquire that status from a later paid Action.
- Paladin's armored Defense remains in the existing armor projection. Successful direct melee, including lawful opportunity attacks, retains the next-turn Oath entitlement. No unimplemented spell consumer or discount is invented.
- Native discovery includes actual crossbow handling and explicit knockout/Press variants. New-profile movement queries disclose the costs that native execution pays. Read operations retain authoritative bytes.

## Qualification and retained evidence

The final candidate is `run-20261204T003940873Z-85ac645e`, with 662 exact compiler inputs and four compiled assemblies. Seventeen distinct new-profile cases pass, including the direct Command Step regression. The five complete modes of the same 49-command route use all ten actual attackers: fresh, restored genesis, restored paid Soldier preparation, exact retries after every command, and restoration after every command. All five final saves match.

`QUALIFICATION_SUMMARY.json` records exact affected-regression results, binary hashes, saved-artifact hashes, and source-archive identities. Eleven actual accepted older saves, including five wire-117 saves, re-encode without byte changes. Static package validation and 34 exact raw-Git source-binding checks pass. `TERMINAL_EVIDENCE.json` distinguishes observed process exits from retained reports. The prior full 1,813-case qualification was not restarted.

Earlier candidates are preserved separately: the first test compilation rejected internal helper access; the next tests exposed invalid routes through the inherited blocked square, a stale worn-shield assertion and missing entry assessment; the following candidate reproduced Core's obsolete level-three-only Command Step gate. The diagnostic candidate was explicitly uncommitted and is not represented as gameplay. No pass is transferred across changed source inventories.

`INDEPENDENT_REVIEW.json` states the independent reviewer's actual source/report inspection and limits. The review packet supplies raw compiler archives, DLLs, actual saves and a Git bundle separately; generated binaries and model ZIPs are not repository additions.

## Carried boundaries

The scene's complete fight, encounter closure, history bounds, initiative/ambush producers, Unity models/camera/UI and observed Unity runtime remain open. The model packet is preserved outside the repository. No Unity Editor, Play Mode, player build, production authority, storage cleanup, Support request, or main merge is claimed.

Selected optional spells, Smite, poison and other unfinished active abilities remain unavailable. This exact level-four Thief has no admitted ranged, poison or Crippled producer. Oath has retained entitlement reads but no admitted spell consumer. Body armor is fixed in this composition. These limits do not become implemented mechanics merely because their source declarations or test scaffolding exist.
