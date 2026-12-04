# Campfire melee — handling, custody and pending-response review

Reviewed the supplied final 662-source candidate and its delta from the accepted roster, including `SourceMeleeWeaponHandling.cs`, `SourceMeleeWeaponRules.cs`, relevant Core authority/command shape changes, portable/condition/life hooks, tactical opportunity forwarding, and the handling/continuation test bodies.

**Disposition: no confirmed blocker found in this inspected boundary.** This is static source/test-body inspection, not independent native execution or the combined module verdict.

## Current custody, hands and actual handling

- `SourceMeleeWeaponRules.cs:60–100` resolves the actual issued portable weapon, owner/custodian, current top-level carried placement, held readiness and life-held identity. PCs must choose a legal STR/DEX and one-/two-hand use; DEX requires Finesse, two hands require the actual Versatile property. Heavy Blow resolves each creature's immutable issued hammer identity, requires it currently held, and requires the actual second hand. It preserves fixed creature +5/d10+2 and does not recalculate it from PC proficiency/ability.
- `SourceMeleeWeaponHandling.cs:18–38` creates readiness only at fresh versioned genesis and reconciles it with existing physical allocations and held items. Draw/stow/ground are current state, not a later inference from immutable initial labels.
- `:41–63` counts actual ready weapon grips, crossbow grips, other held portable items and worn shields. It does not clamp the existing Shield Trained exception into a fabricated free ordinary hand. Regrip requires an available supporting hand; releasing only that support grip preserves the item as held.
- `:122–204` requires a current capable actor, actual encounter/current turn, no pending choice, matching interaction ledger, legal current owner/custodian/placement, reach and no pending item claim. Only the issued crossbow's drop/pickup is added; body crossbow storage remains unavailable. Only the actual issued shield profiles can be donned/doffed through this branch; it does not silently generalize body armor.
- `:207–225` exposes and pays one Action for shield don/doff, one interaction for whole-item handling, and the existing second-interaction Action. `WorldScheduleRecord.cs:81–88` actually sets ActionSpent on the second interaction and refuses a spent Action. Grip release costs neither Action nor interaction. The current state changes remain inside the candidate transaction.
- `:229–260` keeps real identity, ownership, custody, loaded crossbow lots, physical location, readiness and life-held membership synchronized. Body-stowed melee remains carried mass. Grounding removes held/readiness state without transferring title. Successful attack use applies any legal supporting regrip to that actual item (`TestOnlyClubAttackPolicy.cs:416`).

## Authority, retries and pending flow

- Core checks actor/current inventory authority before `AssessCommandAfterAuthorityV1` recognizes a matching receipt (`Simulation.cs:1658–1669`). Actual melee weapon owners and immutable linked Heavy Blow weapon owners are checked in the new `:1552–1560` branch. Handling, including crossbow handling, supplies its actual current owner through `SharedToolRepair.cs:40–43` / `SourceMeleeHandlingOwners` to the existing Core inventory-claims check. Thus a current inventory revocation cannot become an authorized retry merely because the prior request committed.
- Opportunity forwarding preserves exact requested physical weapon, selected ability/grip, creature feature, knockout and Press choice (`TacticalMovementPolicy.cs:329–340`). Existing actual reactor identity/eligibility checks still precede Reaction spending; the actual selected weapon is checked again before resolving the attack. An invalid candidate transaction rolls back Reaction/index changes.
- Pending knockout retains attack, damage provenance and event-time Wound/Aura evidence; the final response uses the original pending result, then applies the life/equipment consequence. Existing actor-role checks are not replaced with party-wide response control.

## Forced equipment consequences

- `TestOnlyClubAttackPolicy.cs:532–553` preserves current held identities until the new profile's actual drop function runs on newly unconscious/dead outcomes. It does not clear worn shields accidentally before processing physical items.
- `ConditionCombatPolicy.cs:57–74` similarly preserves those identities for the new profile, then applies the actual onset drop. `DropSourceMeleeEquipment` (`SourceMeleeWeaponHandling.cs:84–104`) grounds held readiness weapons, held portable items and crossbows at the actor's current location while retaining worn shields/armor. Body-stowed weapons are not falsely dropped. Crossbow ammunition/title stay with the actual item.
- No new restore-time consequence reapplication was added. The profile's supported restoration still derives state through its trusted native history rather than calling this drop function merely because a decoded state is unconscious.

## Inspected tests and limits

`CampfireMeleeHandlingCases.cs` contains genuine paid Paladin shield/two-hand/release behavior, Soldier crossbow-drop/dagger draw/stow/pickup, and enemy lost/recovered hammer attacks. It checks explicit costs, canonical nonmutation on reads/rejections, current inventory revocation before matching retry, strict restore and the original physical identities.

`CampfireMeleeContinuationCases.cs` earns Paladin/Soldier HP loss through actual Heavy Blows, saves at actual pending knockout, checks wrong/rescoped controllers and blocked turn advance, completes both outcome elections, preserves prior Wound/RNG/source facts, grounds the real longsword/crossbow while retaining the worn shield, and checks duplicate/conflict/strict-restore behavior.

These are statements about actual assertions present in the final source; I did not run the test assemblies. Evidence hashes, final reports, complete damage/class semantics and persistence encoding have separate assigned reviews. This report does not claim all future weapons, conditions, handovers, full-fight capacity, initiative, ambush or Unity coverage.
