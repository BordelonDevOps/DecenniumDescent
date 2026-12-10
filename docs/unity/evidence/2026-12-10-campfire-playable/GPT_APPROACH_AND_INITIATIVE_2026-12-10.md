# Campfire approach, opening intent and initiative
Date: 2026-12-10
Status: bounded source/API conference; no runtime or Unity acceptance.

## Direction and inspection limits

The Campfire scene should permit real preparation and individual positioning before tactical entry. The player can separate the Thief, choose a concealed approach, ready equipment and choose how to initiate contact. Do not start every new session by automatically calling BeginFixedEncounter.

This is part of the owner-authorized visible slice. Continue UI, camera, animations and actual playable controls while integrating this finite approach. It is not a new engine-completion prerequisite chain.

Inspected: retained source128 candidate27eac950b43d93c7982ba21b9ba5a9969cd31a59, pinned source authorities and accepted enemy/observation/entry decisions in that Git history. No current Unity source, source129 delta, native tests, Editor, player build or latest reported probe was executed or accepted here.

## Proposed concrete scene flow

| Stage | Player experience | Native state and transition |
|---|---|---|
| Secured preparation | Inspect four real characters; optionally complete the existing poison preparation and prepare actual equipment. | Preserve source125's single initial8h Watch, real work/kit/three vials/finite supplies fact and three doses. Six dwarf records exist but are nonlocal to this safe site. No free doses or unrelated recovery. |
| Approach | Select/ungroup four PCs; point-click ordinary routes; send the Thief to real cover; Hide/Search and prepare equipment where legal. | Enter a separate local-approach phase. Actual position, clock, inventory, action/Bonus Action availability, coating lifetime and perception advance. Ordinary route commands are required; TacticalStep cannot be made free by toggling InventoryCombat. |
| Detection or hostile declaration | A guard genuinely detects a threat, or the player chooses an opening attack/ability and target. | Stop at the actual event/clock/position. Capture the entry cause and per-observer threat-awareness facts. A player click is an intent, not damage or a reveal event. |
| Entry resolution | Show actual initiative and resolve tied PC order where required. | Record awareness/surprise, then actual initiative rolls/current legal modifiers, tie decisions, encounter epoch and carried expenditures. No free volley, spawn teleport, clock reset or free resource refill. |
| First and later turns | Execute the intended opener when that actor may legally act; continue through native prompts and combat. | Revalidate target/range/weapon/authority/resources. Pay once and execute once. Preserve actual OA/Press/Smite/Overwatch/etc. If circumstances invalidate the intent, report it and await a choice; do not silently retarget. |

The opening-intent transition is an explicit NEW bounded host/API completion proposed here, consistent with the recovered awareness-before-initiative procedure. It is not an existing Campfire command or a recovered entitlement to deal damage before initiative.

The initiating actor is not guaranteed to win initiative. A faster aware enemy may act first; a genuinely surprised enemy receives its real first-turn restrictions. If the owner wants a guaranteed resolved hit before initiative, that requires a separate explicit rule for payment, off-turn permissions and first-Start budget carry. No inspected source currently grants it.

## Why removing auto-entry is insufficient

Current source128 has only secured preparation and encounter, not an approach phase:
- SourceCampfirePoison.cs:36–45 blocks ordinary actions before entry except the admitted preparation/interruption/clock/entry operations.
- SourceCampfirePoison.cs:117–124 requires an actual encounter and acting turn for coating.
- CampfirePoisonProfile.cs:94–111 binds enemy locality to BeginFixedEncounter and validates the old no-encounter/no-coating/clock boundary.
- CampfireSourceScenario.cs:203–208 stops pre-entry discovery after preparation and entry options.

Therefore add a versioned, explicit secured-preparation → local-approach → tactical-encounter transition. Preserve125–128 factories and byte contracts; do not loosen their old validation globally or relabel an old combat save as an approach save.

Actual approach handling/reload/coating must use the existing physical custody/hand rules with real ordinary-world costs and elapsed time. The Soldier still starts with30Standard bolts and an empty magazine; lawful preparation yields5loaded/25reserve. The Thief still earns the three doses; an applied coating has its true attempts/expiry and may expire during approach. Leaving secured preparation closes that initial safe-rest opportunity; combat entry does not reopen it.

For quick repeat play, a new genuinely produced prepared-approach checkpoint can be offered. Do not remove encounter history from an old in-combat prepared save or fabricate its resource state.

## Settled stealth and perception

Controlling source: COMBAT_ACTION_PLAYTEST.md:166–180, with OBSERVATION_RULE_DECISIONS.md and subsequent native ordinary-observation consumers.

- Keep sight, known location and line of effect separate.
- Hide requires the observer cannot see the actor clearly, or an actual feature permits attempting it.
- Roll DEX/Stealth once; compare its actual natural/total against each eligible observer's passive10+WIS/Perception, including applicable proficiency. Use the established four-degree/natural1/20 procedure; no invented passive±5.
- Hidden is per observer. It means that observer cannot see the character and does not know the location. One success is not universal invisibility.
- Movement can retain Hidden only while no real clear-sight/location-revealing event occurs. Do not roll Stealth every tile or allow unchanged retry fishing.
- Actual Search costs an Action and uses the recorded Stealth total. Revealing a location to one observer does not grant sight or telepathic sharing.
- Apply the actual party's armor, Load and condition modifiers. Do not copy the older helper that checks only Poisoned/Frightened and omit armor penalties.
- The actual Thief has Stealth+6 (DEX4+PB2), not invented Expertise. The adopted six-dwarf allocation gives WIS12, untrained Perception+1/passive11. Prepared Ground never modifies that passive score.

Nimble Escape's Bonus Action Hide is a real feature permission with an actual Bonus Action cost, not automatic success. Vanish, Shadow Blend and Hide remain distinct. Combat Opener is not a stealth permission.

Existing native ordinary Hide/Search are reusable but bounded: SharedExplorationHide.cs:51–105,206–237 pays a personal Action and a stationary interval, retaining completion/interruption/roll history. SharedConnectedExplorationObservation.cs:9–37 supplies a legacy Warned expedition, specific actors and anchors. Neither automatically admits this source-built Thief, six observers or the authored Campfire map. Bind the source-built ordinary producer and the actual Thief Bonus Action exception rather than fabricating legacy profile identities.

## Minimum actual approach geometry and awareness

Use a finite authored approach and camp with real support, occlusion, cover and observer records. The accepted content handoff already describes main/side approaches and a defensive camp layout; the old exposed5x5 calibration is not the final map contract.

A minimal visual approach can use real opaque stone/ruin cover. General hearing simulation, patrol schedules, day/night simulation, travel and a larger exploration system are not prerequisites. However:
- Unity darkness, sitting, looking away or a campfire do not themselves mean Hidden, Prone, asleep, unaware, cover or surprise.
- Current geometry has no general facing model. Walking behind a seated model is not automatically unseen.
- If dim/dark mechanics are not actually integrated, do not use art lighting to authorize Shadow Blend or give unsupported sight penalties.
- No imported PC-Dwarf Darkvision: these six individuals have only their adopted ordinary senses. Hearing anatomy is not a hearing evidence channel.
- Actual observer enrollment/update must respect locality. ObservationRules.Initialize/Refresh currently iterate all actors through DirectSightAt without the Campfire locality guard used by CanSee/LocationKnown. Do not seed enemy knowledge from future staging coordinates during secured preparation.

The new Campfire threat-awareness binding must be persisted separately from instantaneous visibility:
- A previous actual warning or supported detection of the opposing party can establish continuing threat awareness for that observer.
- Hiding again or breaking line of sight does not erase the fact that the observer already knows a threat is present.
- One Hidden Thief does not make an enemy surprised if that enemy is already aware of another threatening party member.
- Missing current sight is not itself proof of unawareness.
- Do not apply the global sensory/life ConditionView.Unaware merely because a dwarf has not yet detected this party.

Recommended finite first binding: use actual supported visual/known-threat evidence plus any explicitly authored warning facts; no inferred hearing or automatic all-camp alarm. Record the exact evidence and awareness result per participant at entry. This perception-to-threat/surprise mapping is a NEW Campfire integration completion; the older one-Hero/one-defender authored SurpriseAwarenessBinding does not prove it already exists.

## Initiative and Combat Opener

COMBAT_ACTION_PLAYTEST.md:27–39 settles terrain/light → awareness → d20+DEX+legal bonuses, descending initiative. Player/player ties are chosen by players; ties involving NPCs are resolved by the Director.

| Actor | Base initiative total modifier before current additional effects |
|---|---:|
| Paladin4/Mercy | +0 |
| Cleric4/Bishop | +2 |
| Soldier4/Commander | +5: DEX3 + Tactical Awareness2 |
| Thief4/Rake | +9: DEX4 + Combat Opener5 |
| Each of the six Deep Dwarves | +2 |

Use actual injuries/conditions and other qualified effects at the checkpoint. A declaration field is not sufficient evidence the roll consumed that feature. Combat Opener explicitly grants no surprise round, extra Action or automatic advantage (thief.md:238–250).

Roll events use the shared deterministic RNG in a fixed documented actor order independent of Unity click/frame order. Retain natural dice, modifiers, benefit consumption and result. One initiative event may contain multiple dice when actual advantage/disadvantage applies.

For a concrete reproducible Campfire Director policy, proposed here: at equal totals, defending NPCs precede PCs; tied NPCs use stable actor ID; tied PCs retain the player's explicit relative-order choice. This is an authored scene tie policy, not a universal rule inferred from the older two-actor fixture. Save pending tied-order choices without redrawing.

Existing reusable precedent:
- SharedLaterEncounter.cs:136–151,197–226 genuinely rolls two participants, records the authored defender-first tie decision, creates a current-clock encounter epoch and carries actual expenditure.
- Its exact roll helper handles DEX/injury only; it is not already the10actor source-feature procedure.
- The later entry envelope requires exactly two actors. Do not manufacture that old defender declaration/history.
- Current Campfire BeginFixedEncounter in SharedWorldCombatPolicy.cs:256–295 instead retains the fixed calendar/order/cursor and does not replay Start.

For the new entry, preserve actual RuleClock and prior histories. Start the new encounter epoch at the actual transition time; do not reset the world to0 or synthesize48000 combat receipts after an8h Watch. Ten actual regular slots use the adopted six-second round, hence3/5-second spacing. Carry existing expenditures as required by the owning transition; process only genuine regular Starts. Existing absolute deadlines, periodic cursors, coating times, cooldowns and virtual markers must not refresh or double-tick because a UI phase changed.

## Surprise and the opening strike

A surprised creature's first regular turn prohibits voluntary movement, Action and Bonus Action. Reaction is prohibited until that turn ends. Its slot, timed events, passive effects, concentration, periodic damage and recharge still process. Surprise is not Incapacitated or Unconscious.

Surprise does not itself grant attack advantage, a critical, a free strike or a whole-party round. A legally unseen attacker may have its separately qualified attack benefit. The Thief still needs its actual own-turn Sneak conditions; the Soldier's Sniper still pays Action+Bonus Action+one loaded projectile. Merciful Smite still needs its real own-turn hit/paid choice. No new precombat exception is granted.

Capture actual pre-attack knowledge for attack modifiers/approved Sniper concealment eligibility. Preserve the accepted firing-time per-observer visual evidence checkpoint where applicable; disclose only supported evidence. Do not reveal the shooter to every enemy, make blind/unaware targets omniscient or latch Invisible from an unsupported channel. The current accepted firing code explicitly carries a genuine hidden-shooter evidence gap; this opening adapter needs that real producer/binding, not a renderer callback. No new hearing/trail rule is implied.

Entry from detection can occur before the player declares an attack. Pause the actual route/advance at its supported trigger, retaining real position and spent movement. Do not allow unlimited scouting after an actual threat has been detected merely because the player has not pressed Attack.

## Deep Dwarf Prepared Ground is already decided

Accepted GPT_ENEMY_PROCEDURE_BINDINGS.json (source roster input-4) preserves:
- Advantage on the first actual qualifying attack or ability check, including active Search or initiative.
- Actual intact fortified position inside the occupied lair, with recorded familiarity.
- One use per actor+camp encounter instance across approach, scouting, combat, withdrawal and reentry.
- Passive scores, saves, damage and previews excluded.
- Miss/failure/disadvantage cancellation consume the qualifying use; rejection/rollback/duplicate do not.
- No turn, relocation or restore reset.

It is declaration-only in128: the missing conditional native consumer is an implementation gap, not a need to renegotiate the trait. Initiative or an earlier Search can consume it before Heavy Blow. If the authored scene does not satisfy the entire predicate, retain the trait with false qualification. Do not add fortifications merely to force it or award it for campfire seating.

## Finite completion and evidence

The work is limited to:
1. Distinct preparation/approach/encounter phases and actual local enrollment.
2. Ordinary source-built positioning/handling/coating/Hide/Search with actual permissions/costs.
3. This map's sight/occlusion/cover facts and per-observer threat-awareness/entry binding.
4. Ten-participant initiative, actual selected modifiers, conditional Prepared Ground, ties, pending opening intent and correct budget/time transition.
5. Source-supported opening attack/evidence and normal continuation through the already playable UI.

Genuine demonstrations should include:
- Real initial preparation and approach, with no free reload/doses/refill.
- Thief hiding successfully and being detected/exposed through actual predicates; observer-specific outcomes and armored-party penalties.
- A spotted approach entering combat without waiting for the player's Attack click.
- A concealed opening intent yielding actual initiative, surprise restrictions and one correctly paid attack; a case where the initiator is not first.
- Combat Opener/Tactical Awareness actually contributing; Prepared Ground only when its full authored predicate is true.
- Mid-approach, pending Hide/initiative tie/opening intent and first-turn save/restore with unchanged outcomes, resource costs and RNG.
- No knowledge from nonlocal staging; no global reveal, doubled action, duration reset or retry roll.
- Actual Unity targeting/route interruption/selection and a standalone run on the submitted source identity.

These are focused checks of this visible encounter change. No TAC10/INT05/full1813 restart, source129 acceptance, unrelated class progression or whole-engine/Unity completion claim follows from this conference.

## Exact source anchors

All paths below are relative to retained source128 revision27eac950b43d93c7982ba21b9ba5a9969cd31a59 unless an embedded source binding names its earlier authority:
- DescentReviewChanges/ReviewBible/docs/mechanics/COMBAT_ACTION_PLAYTEST.md:27–39 (entry/resources/surprise),44–70 (timing),166–180 (sight/Hide/Search/unseen attacks).
- docs/unity/OBSERVATION_RULE_DECISIONS.md and SHARED_WORLD_RULE_DECISIONS.md (bounded observation and calendar decisions).
- DescentReviewChanges/ReviewBible/docs/mechanics/classes/thief.md:238–250 (Combat Opener); soldier.md:113 (Tactical Awareness).
- engine/com.decennium.foundation/Laboratory/Model/CampfireSourceRosterContent.cs:62–63 (source initiative values).
- engine/com.decennium.foundation/Laboratory/Model/SourceCampfirePoison.cs:36–45,117–124.
- engine/com.decennium.foundation/Runtime/Core/CampfirePoisonProfile.cs:94–111.
- engine/com.decennium.foundation/Laboratory/Model/CampfireSourceScenario.cs:9–16,64–65,107–126,203–208.
- engine/com.decennium.foundation/Laboratory/Model/SharedLaterEncounter.cs:136–151,197–226.
- engine/com.decennium.foundation/Laboratory/Model/SharedSurpriseEntry.cs and Runtime/Core/SurpriseEntryRecords.cs (actual bounded authored awareness/surprise records).
- engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs:256–295.
- engine/com.decennium.foundation/Laboratory/Model/SharedExplorationHide.cs:51–105,206–237; SharedConnectedExplorationObservation.cs:9–37.
- engine/com.decennium.foundation/Laboratory/Model/ObservationRules.cs:52–95,118–135,191–199.
- engine/com.decennium.foundation/Laboratory/Model/SharedObservationActions.cs:273–274,383–386.
- engine/com.decennium.foundation/Laboratory/Model/SoldierSniperShot.cs:100–115.
- docs/unity/evidence/2026-12-03-campfire-content-handoff/GPT_ENEMY_PROCEDURE_BINDINGS.json: exact prior adopted Heavy Blow/Prepared Ground/senses allocation.

