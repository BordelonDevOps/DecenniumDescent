# Campfire source roster composition — corrected candidate

Actual GPT review `208b9b1b-fab6-562b-82a0-4d82c61fc8ec` required three corrections to original candidate `3fd1c0ffba1ee98252e05db264c7e4434e132918`; its [full audit](gpt-review-candidate01/FINAL_REVIEW.md) and original evidence remain retained. The [corrected candidate](correction-01/README.md) explicitly refuses unsupported encounter closure, adds Cleric Religious implements training, and binds the Soldier's automatic Sniper declaration to the accepted amendment. All six distinct Campfire checks, the five execution modes, ten compatibility checks, six old saved-byte checks and static validation pass on the corrected source. Actual corrected-candidate GPT acceptance is pending. Prior bounded Sniper acceptance at `1cf42894bb48cf39acaf8a6553c6ca612b65387e` remains intact; no full-fight or Unity completion is claimed.

The shared simulation now holds four distinct source-built level-4 PCs (Paladin/Mercy, Cleric/Bishop, Soldier/Commander, Thief/Rake) and six distinct CR2 Deep Dwarf creature origins. It retains chronological source selections, physical possessions, explicit initial HP/Hit Dice/resources, separate player/enemy authority and a new wire117 envelope over the existing base61 state. Older profiles retain their original save layout.

The runnable boundary uses an explicitly authored, fully exposed calibration arena and fixed calendar. It does not claim rolled initiative, stealth, scouting or an ambush procedure. All ten actors execute native movement/turn commands. The actual Soldier must pay to doff his shield, drop it, reload from his actual30-bolt lot, pick up and don the same shield, then spend an Action, Bonus Action and loaded bolt on Sniper Shot against an actual dwarf. Current hand occupancy, shield contribution and Strength/size-based carrying use native state. No generic Club attack, invented preparation history or fake Ferry declaration is used.

## Retained original qualification at 3fd1c0ffb

| Evidence | Result |
|---|---|
| `CURRENT_BUILD.json` | Same649C# source inputs compile; one genesis/strict-restore case passes |
| `FOCUSED_RESULTS.json` | Five focused cases pass, including ten-actor turns, actual preparation/shot, authority, tamper rejection and five complete paths |
| `FIVE_PATHS.txt` / `QUALIFICATION_SUMMARY.json` |72 genuine commands; fresh, genesis-restored, preparation-restored, exact retries, and restoration after every command end in identical125250-byte saves |
| `COMPATIBILITY_RESULTS.json` | Ten selected existing cases pass across Ferry origins, old ranged encoding, grants/advancement/HD/RP, shield/focus and canonical validation |
| `LEGACY_SAVE_BYTE_COMPATIBILITY.json` | Six actual saves retained from accepted1cf decode and re-encode byte for byte under the new codec; codec-only check, not a new gameplay replay claim |
| `STATIC_PACKAGE.json` | Static package structure passes; not Unity compilation |
| `SOURCE_BINDING_VERIFICATION.json` | All34 compiled source bindings independently match exact raw files at their recorded Git revisions |
| `INDEPENDENT_REVIEW.json` | Separate source/report inspection found no confirmed blocker in this boundary; reviewer ran no tests |

The five final saves share SHA256 `c72837d591368f7d2b9da330f30bbe68e3cac2d8a7bbbd26e513dbad5ab4a2fa`. Final results are from `run-20261203T231900490Z-0b8742b5`. The compilation report runs one case; the separately retained focused report runs five and the compatibility report runs ten. These counts are not added into a fabricated full-suite result. The accepted predecessor's1813-case qualification was not restarted.

`retained-attempts/` preserves the original inaccessible-ground-helper compilation failure, initial skill-profile validation failure, and intermediate successful run. `retained-inputs/` binds each attempted compiler input archive. The collection helper's first Windows long-path read failed on an existing evidence file; the corrected helper uses extended filesystem paths. That collection-only correction changed no C# source, test execution or result.

## Capability limits

- The exact selected spells are retained as immutable acquisition declarations; this profile does not yet populate the existing casting/repertoire ledgers or execute them.
- Selected class cards, ancestry traits and limited-use balances retain ownership/source information. Missing active producers, resets and ongoing effects remain unavailable. Paladin aura scaling is ownership, not an active aura. The ordinary physical melee attacks, Heavy Blow, reactions and Prepared Ground encounter/use lifecycle remain unfinished. Movement requiring those missing reactions explicitly rejects.
- Cached mundane bundles retain their actual count and aggregate mass under distinct bundle identities. Splitting/consuming them is not admitted. Food/water and ammunition use existing native lots; empty poison vials are actual possessions, but poison preparation is not implemented here.
- Background standings and PC language subcompetencies remain in the bound source documents rather than new executable ledgers. Enemy language competencies and declared sensory/body facts are explicit source allocations; no hearing-evidence channel or creature Darkvision is invented.
- The Cleric's redundant fixed mace designation and explicit initial resource allocations have their own GPT/Codex concurrence. They are not general-rule changes or repeatable refills. Soldier ammunition is30 total and initially unloaded; Thief prepared poison stock is zero.
- The public Sniper read/assessment/discovery surface operates on the actual Soldier and six actual enemy identities. This is not full operation coverage for the source roster, a complete class implementation, or final INT-05/engine qualification.
- No Unity import, Editor compilation, Play Mode, player build, model integration or observed fight was performed. Placeholder pack intake remains a separate retained result.
- Encounter closure is explicitly unavailable in the corrected composition profile. Query returns `UnsupportedOperation`; native assessment/execution refuse with `SourceCampfireCapabilityUnavailable` before the historical fixed-actor helper. A complete fight/withdrawal and its lawful closure remain later work.

Continue only after actual GPT review resolves concrete blockers and confirms this boundary and the successor order. Next work remains the selected native mechanics and real encounter interactions before Unity presentation.

## Reproduction

From the repository root, run `pwsh -NoProfile -File engine/tools/Test-Foundation.ps1 -CaseName campfire_source_real_reload_sniper_and_five_execution_paths_agree` for the complete native route, or select any focused name in `FOCUSED_RESULTS.json`. Run `pwsh -NoProfile -File engine/tools/Validate-Package.ps1` for static validation. The retained evidence helpers were executed from `engine/artifacts/campfire-source-roster/`; copies here preserve the executed collection workflow and its historical run paths. Restore that original location before reusing them. New runs create new evidence and do not replace these retained results.
