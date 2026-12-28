# Campfire level 4 capability addendum · 2026-12-28

This updates the Cleric entries for **Sacred Chant** and **Sermon of Purpose** in the [December 17 ledger](evidence/2026-12-17-campfire-scouted/LEVEL_FOUR.md). That report remains a record of the earlier build. All other class capabilities require their own assessment.

The [fixed Bishop build](../../engine/com.decennium.foundation/Laboratory/Model/CampfireSourceRosterContent.cs#L74) selects Sacred Chant at Cleric 2 and Sermon of Purpose at Cleric 4. The [class guide](../../DescentReviewChanges/ReviewBible/docs/mechanics/classes/cleric.md#campfire-sacred-chant-amendment) and [trial procedure](CAMPFIRE_SACRED_CHANT.md) describe the scope.

| Capability | Through j1 | k1 control | k2 healing trial |
|---|---|---|---|
| Sacred Chant | Roster only | Executable in combat. Start for one Action and 1 RP. Maintain for one Bonus Action on each of the next two regular Cleric turns. | Same commands and costs. Every pulse restores up to 1 HP to each eligible party member, including the Cleric. |
| Sermon of Purpose | Roster only | Passive. The one Conviction award moves to pulse two, capped at five. | Same passive. The third pulse has no further Conviction award. |

The player never needs a separate Sermon button. After maintaining, the Cleric retains the normal Action if still available. Concentration can end early. A pulse cannot revive a fallen companion, so urgent rescues still call for other abilities.

The [profile selector](../../engine/com.decennium.foundation/Runtime/Core/CampfireChantProfile.cs) identifies the trial and control separately. Loading an old save retains its original mechanics. This addendum records availability in the TEST_ONLY scene. It makes no claim about party survival, overall class balance, other Cleric levels or production readiness.
