# Bounded bolt presentation static review

Status: no confirmed blocker in the final inspected timing correction. The pool-eviction consistency item below is resolved. **Final runtime validation remains pending**; the coordinator will retain the actual automatic-enemy rendered-progress probe and build separately. This review ran no Unity calls, compilation, gameplay, or tests.

## Initial candidate versus final timing correction

The initial candidate added tracers only for newly retained Soldier ordinary/Sniper ranged records, using the actual `Attack.Hit` result. It checked current disclosed endpoints before creation and during flight, cleared tracers on replacement/disable, bounded the pool at four, and began cosmetic lifetimes in the first update after synchronous work. That static review found no confirmed blocker. Initial reviewed hashes were World `84500794fc0f487efe671c7535dac95b3c1e8bbde21fbb7bcd56d8c23d114484` and Feedback `6bd16c83a81a91a66156eebb968723ef0e0c03b0d756536aff7bb097e1921ac8`.

The subsequent timing issue was distinct: assigning the automatic-enemy deadline before blocking work allowed that deadline to expire before the shot cue had useful rendered time. First-update birth alone did not prevent the next blocking operation from consuming a popup's remaining wall-clock lifetime.

## Current checks

- [Player submission](../../../../engine/com.decennium.foundation/Laboratory/Unity/CampfireAmbushView.cs#L367) sets the presentation deadline to `Time.realtimeSinceStartup + .9f` only after a committed player's synchronous work and `Refresh`. Rejected options do not acquire the successful-command delay.
- [Automatic enemy processing](../../../../engine/com.decennium.foundation/Laboratory/Unity/CampfireAmbushView.cs#L400) checks the same real-time clock. Its `finally` sets the next deadline after `StepEnemy` and refresh complete, including null/rejected outcomes. The existing toggle, unavailable-command handling and exception disable remain. This changes when the host next requests work; it does not create a native clock command or reorder initiative.
- [Popup update](../../../../engine/com.decennium.foundation/Laboratory/Unity/CampfireCombatFeedback.cs#L203) keeps explicit cosmetic age. Birth resets age to zero; subsequent updates add at most .05 seconds and expire at age 1.6. A long synchronous native call therefore cannot consume the entire remaining popup in one update. Under stalls, visual lifetime can exceed 1.6 wall-clock seconds by design.
- Ranged journal entries use the newly retained current-revision record and current visibility for both actor and target; hit/miss is read from native evidence. The added log does not grant knowledge or mutate the snapshot.
- The inspected changes introduce no native RNG draws, damage, resource expenditure, authority, movement, or simulation-clock writes. Existing state-replacement cleanup remains in place.

## Resolved review item

The initial age-based update repurposed `Born` as the last-update timestamp while exhausted-pool selection still sorted by `Born`. The final source now uses `pool.OrderByDescending(x=>x.Age).First()`, so it recycles the greatest visual age when all 24 slots are active. The exact corrected bytes were inspected; no execution is claimed. This is presentation-only pool ordering.

## Inspected current identities

- View: `21c0d40728a0e6101a1394c979bc3ccefc486567932ff7b46ae6266e60c1b079`
- Final Feedback: `b133066a0afd63f836bbe66b28f7a4dce9ed4bd7528ae03f974d2a23534c3ff5` (supersedes the inspected pre-eviction-correction `f9a276b1a6c05d50a7c085a6af6b24516000ab02ab845846bbd84f28bbb991b9`)
- World: `ce80030a3e556532cc492868eccf99027713fb1164abb3c4f9d8444d9cb7df26`

The original fresh-fight diagnostic remains bound to its separately preserved pre-bolt compilation archive. Neither the initial candidate nor these later timing changes are retroactively attributed to that gameplay.
